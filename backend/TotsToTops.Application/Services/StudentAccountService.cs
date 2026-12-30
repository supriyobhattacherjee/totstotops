namespace TotsToTops.Application.Services;

using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TotsToTops.Application.Abstractions;
using TotsToTops.Application.Common;
using TotsToTops.Application.Dtos;
using TotsToTops.Domain.Entities;
using TotsToTops.Domain.Enums;

public sealed class StudentAccountService : IStudentAccountService
{
    private static readonly Regex UsernameSanitizer = new("[^a-z0-9._-]", RegexOptions.Compiled);

    private readonly ITotsToTopsDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IEmailSender _emailSender;

    public StudentAccountService(
        ITotsToTopsDbContext db,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IEmailSender emailSender)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _emailSender = emailSender;
    }

    public async Task<IReadOnlyList<StudentDto>> GetStudentsAsync(string? search, CancellationToken ct = default)
    {
        var query = _db.Students
            .AsNoTracking()
            .Include(x => x.Board)
            .Include(x => x.ClassLevel)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.FullName.ToLower().Contains(term) ||
                x.Email.ToLower().Contains(term) ||
                x.Username.ToLower().Contains(term));
        }

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);

        return items.Select(MapDto).ToList();
    }

    public async Task<StudentDto> GetStudentAsync(Guid id, CancellationToken ct = default)
    {
        var student = await LoadStudentWithRefsAsync(id, tracking: false, ct);
        return MapDto(student);
    }

    public async Task<CreateStudentResultDto> CreateStudentAsync(CreateStudentRequest request, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _db.Students.AnyAsync(x => x.Email == normalizedEmail, ct))
            throw new ConflictException($"A student with email '{normalizedEmail}' already exists.");

        if (request.BoardId.HasValue && !await _db.Boards.AnyAsync(x => x.Id == request.BoardId.Value, ct))
            throw new NotFoundException("Board", request.BoardId.Value);

        if (request.ClassLevelId.HasValue && !await _db.ClassLevels.AnyAsync(x => x.Id == request.ClassLevelId.Value, ct))
            throw new NotFoundException("Class level", request.ClassLevelId.Value);

        var username = string.IsNullOrWhiteSpace(request.Username)
            ? await GenerateUniqueUsernameAsync(request.FullName, normalizedEmail, ct)
            : request.Username.Trim().ToLowerInvariant();

        if (await _db.Students.AnyAsync(x => x.Username == username, ct))
            throw new ConflictException($"Username '{username}' is already taken.");

        var tempPassword = string.IsNullOrWhiteSpace(request.Password)
            ? GenerateTemporaryPassword()
            : request.Password;

        var student = new Student
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            Username = username,
            BoardId = request.BoardId,
            ClassLevelId = request.ClassLevelId,
            PasswordHash = _passwordHasher.HashPassword(tempPassword),
            MustChangePassword = true,
            OnboardingCompleted = false,
            IsActive = true,
            Status = EntityStatus.Published,
            Gender = Gender.Unspecified
        };

        var emailResult = new EmailSendResult(false, "Email skipped — share credentials manually.");
        if (request.SendEmail)
        {
            emailResult = await _emailSender.SendStudentCredentialsAsync(
                student.Email, student.FullName, student.Username, tempPassword, isPasswordReset: false, ct);
            if (emailResult.Sent)
                student.CredentialsSentAt = DateTimeOffset.UtcNow;
        }
        student.CredentialsDeliveryStatus = emailResult.StatusMessage;

        _db.Students.Add(student);
        await _db.SaveChangesAsync(ct);

        var created = await LoadStudentWithRefsAsync(student.Id, tracking: false, ct);
        return new CreateStudentResultDto(
            MapDto(created),
            student.Username,
            tempPassword,
            emailResult.Sent,
            emailResult.StatusMessage);
    }

    public async Task<StudentDto> UpdateStudentAsync(Guid id, UpdateStudentByAdminRequest request, CancellationToken ct = default)
    {
        var student = await LoadStudentWithRefsAsync(id, tracking: true, ct);
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        if (normalizedEmail != student.Email && await _db.Students.AnyAsync(x => x.Email == normalizedEmail && x.Id != id, ct))
            throw new ConflictException($"A student with email '{normalizedEmail}' already exists.");

        if (request.BoardId.HasValue && !await _db.Boards.AnyAsync(x => x.Id == request.BoardId.Value, ct))
            throw new NotFoundException("Board", request.BoardId.Value);

        if (request.ClassLevelId.HasValue && !await _db.ClassLevels.AnyAsync(x => x.Id == request.ClassLevelId.Value, ct))
            throw new NotFoundException("Class level", request.ClassLevelId.Value);

        student.FullName = request.FullName.Trim();
        student.Email = normalizedEmail;
        student.BoardId = request.BoardId;
        student.ClassLevelId = request.ClassLevelId;
        student.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);
        var updated = await LoadStudentWithRefsAsync(id, tracking: false, ct);
        return MapDto(updated);
    }

    public async Task<ResetStudentPasswordResultDto> ResetPasswordAsync(Guid id, ResetStudentPasswordRequest request, CancellationToken ct = default)
    {
        var student = await LoadStudentWithRefsAsync(id, tracking: true, ct);
        var tempPassword = string.IsNullOrWhiteSpace(request.NewPassword)
            ? GenerateTemporaryPassword()
            : request.NewPassword;

        student.PasswordHash = _passwordHasher.HashPassword(tempPassword);
        student.MustChangePassword = true;

        var emailResult = new EmailSendResult(false, "Email skipped — share new password manually.");
        if (request.SendEmail)
        {
            emailResult = await _emailSender.SendStudentCredentialsAsync(
                student.Email, student.FullName, student.Username, tempPassword, isPasswordReset: true, ct);
            if (emailResult.Sent)
                student.CredentialsSentAt = DateTimeOffset.UtcNow;
        }
        student.CredentialsDeliveryStatus = emailResult.StatusMessage;

        await _db.SaveChangesAsync(ct);
        return new ResetStudentPasswordResultDto(
            student.Id,
            student.Username,
            tempPassword,
            emailResult.Sent,
            emailResult.StatusMessage);
    }

    public async Task DeleteStudentAsync(Guid id, CancellationToken ct = default)
    {
        var student = await _db.Students.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Student", id);

        if (await _db.StudentAttempts.AnyAsync(x => x.StudentId == id, ct))
            throw new ConflictException("This student has practice attempts and cannot be deleted. Deactivate the account instead.");

        _db.Students.Remove(student);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<StudentLoginResponse> LoginAsync(StudentLoginRequest request, CancellationToken ct = default)
    {
        var identifier = request.UsernameOrEmail.Trim().ToLowerInvariant();
        var student = await _db.Students
            .Include(x => x.Board)
            .Include(x => x.ClassLevel)
            .FirstOrDefaultAsync(x => x.Username == identifier || x.Email == identifier, ct);

        if (student is null || !_passwordHasher.VerifyPassword(request.Password, student.PasswordHash))
            throw new UnauthorizedException("Invalid username/email or password.");

        if (!student.IsActive)
            throw new UnauthorizedException("This student account is inactive. Please contact your administrator.");

        student.LastLoginAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        var tokenResult = _tokenService.CreateStudentToken(student);
        return new StudentLoginResponse(tokenResult.Token, tokenResult.ExpiresAt, MapDto(student));
    }

    public async Task<StudentDto> GetCurrentStudentAsync(Guid studentId, CancellationToken ct = default)
    {
        var student = await LoadStudentWithRefsAsync(studentId, tracking: false, ct);
        return MapDto(student);
    }

    public async Task<StudentLoginResponse> CompleteFirstLoginAsync(Guid studentId, CompleteFirstLoginRequest request, CancellationToken ct = default)
    {
        var student = await LoadStudentWithRefsAsync(studentId, tracking: true, ct);
        if (!student.IsActive)
            throw new UnauthorizedException("This student account is inactive.");

        if (!_passwordHasher.VerifyPassword(request.CurrentPassword, student.PasswordHash))
            throw new UnauthorizedException("Current temporary password is incorrect.");

        student.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        student.MustChangePassword = false;
        student.PasswordChangedAt = DateTimeOffset.UtcNow;
        student.PhoneNumber = request.PhoneNumber.Trim();
        student.Gender = request.Gender;
        student.DateOfBirth = request.DateOfBirth;
        student.ParentName = string.IsNullOrWhiteSpace(request.ParentName) ? null : request.ParentName.Trim();
        student.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        student.OnboardingCompleted = true;

        await _db.SaveChangesAsync(ct);

        var tokenResult = _tokenService.CreateStudentToken(student);
        return new StudentLoginResponse(tokenResult.Token, tokenResult.ExpiresAt, MapDto(student));
    }

    public async Task<StudentDto> UpdateProfileAsync(Guid studentId, UpdateStudentProfileRequest request, CancellationToken ct = default)
    {
        var student = await LoadStudentWithRefsAsync(studentId, tracking: true, ct);
        student.PhoneNumber = request.PhoneNumber.Trim();
        student.Gender = request.Gender;
        student.DateOfBirth = request.DateOfBirth;
        student.ParentName = string.IsNullOrWhiteSpace(request.ParentName) ? null : request.ParentName.Trim();
        student.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        if (!student.MustChangePassword)
            student.OnboardingCompleted = true;

        await _db.SaveChangesAsync(ct);
        return MapDto(student);
    }

    private async Task<Student> LoadStudentWithRefsAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = _db.Students
            .Include(x => x.Board)
            .Include(x => x.ClassLevel)
            .AsQueryable();
        if (!tracking) query = query.AsNoTracking();

        return await query.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Student", id);
    }

    private async Task<string> GenerateUniqueUsernameAsync(string fullName, string email, CancellationToken ct)
    {
        var raw = fullName.Trim().ToLowerInvariant().Replace(' ', '.');
        var baseName = UsernameSanitizer.Replace(raw, string.Empty).Trim('.', '-', '_');
        if (baseName.Length < 3)
        {
            var localPart = email.Split('@')[0];
            baseName = UsernameSanitizer.Replace(localPart, string.Empty).Trim('.', '-', '_');
        }
        if (baseName.Length < 3) baseName = "student";
        if (baseName.Length > 60) baseName = baseName[..60];

        if (!await _db.Students.AnyAsync(x => x.Username == baseName, ct))
            return baseName;

        for (var i = 1; i <= 99; i++)
        {
            var candidate = $"{baseName}{i}";
            if (!await _db.Students.AnyAsync(x => x.Username == candidate, ct))
                return candidate;
        }

        return $"{baseName}.{RandomNumberGenerator.GetInt32(1000, 9999)}";
    }

    private static string GenerateTemporaryPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "@#$%!";
        const string all = upper + lower + digits + symbols;

        Span<char> chars = stackalloc char[10];
        chars[0] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
        chars[1] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
        chars[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        chars[3] = symbols[RandomNumberGenerator.GetInt32(symbols.Length)];
        for (var i = 4; i < chars.Length; i++)
            chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];

        // Fisher-Yates shuffle
        for (var i = chars.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars);
    }

    private static StudentDto MapDto(Student s) => new(
        s.Id,
        s.FullName,
        s.Email,
        s.Username,
        s.BoardId,
        s.Board?.Name,
        s.ClassLevelId,
        s.ClassLevel?.Name,
        s.PhoneNumber,
        s.Gender,
        s.DateOfBirth,
        s.ParentName,
        s.Address,
        s.IsActive,
        s.MustChangePassword,
        s.OnboardingCompleted,
        s.PasswordChangedAt,
        s.LastLoginAt,
        s.CredentialsSentAt,
        s.CredentialsDeliveryStatus,
        s.Status,
        s.CreatedAt,
        s.UpdatedAt);
}
