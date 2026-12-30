namespace TotsToTops.Application.Services;

using TotsToTops.Application.Dtos;

public interface IStudentAccountService
{
    // Admin management
    Task<IReadOnlyList<StudentDto>> GetStudentsAsync(string? search, CancellationToken ct = default);
    Task<StudentDto> GetStudentAsync(Guid id, CancellationToken ct = default);
    Task<CreateStudentResultDto> CreateStudentAsync(CreateStudentRequest request, CancellationToken ct = default);
    Task<StudentDto> UpdateStudentAsync(Guid id, UpdateStudentByAdminRequest request, CancellationToken ct = default);
    Task<ResetStudentPasswordResultDto> ResetPasswordAsync(Guid id, ResetStudentPasswordRequest request, CancellationToken ct = default);
    Task DeleteStudentAsync(Guid id, CancellationToken ct = default);

    // Student authentication & onboarding
    Task<StudentLoginResponse> LoginAsync(StudentLoginRequest request, CancellationToken ct = default);
    Task<StudentDto> GetCurrentStudentAsync(Guid studentId, CancellationToken ct = default);
    Task<StudentLoginResponse> CompleteFirstLoginAsync(Guid studentId, CompleteFirstLoginRequest request, CancellationToken ct = default);
    Task<StudentDto> UpdateProfileAsync(Guid studentId, UpdateStudentProfileRequest request, CancellationToken ct = default);
}
