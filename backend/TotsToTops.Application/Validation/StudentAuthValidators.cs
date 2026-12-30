namespace TotsToTops.Application.Validation;

using System.Text.RegularExpressions;
using FluentValidation;
using TotsToTops.Application.Dtos;
using TotsToTops.Domain.Enums;

public sealed class CreateStudentValidator : AbstractValidator<CreateStudentRequest>
{
    public CreateStudentValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Username)
            .Matches("^[a-zA-Z0-9._-]+$")
            .WithMessage("Username may only contain letters, numbers, dots, underscores, and hyphens.")
            .MinimumLength(3)
            .MaximumLength(80)
            .When(x => !string.IsNullOrWhiteSpace(x.Username));
        RuleFor(x => x.Password)
            .MinimumLength(8)
            .MaximumLength(128)
            .When(x => !string.IsNullOrWhiteSpace(x.Password));
    }
}

public sealed class UpdateStudentByAdminValidator : AbstractValidator<UpdateStudentByAdminRequest>
{
    public UpdateStudentByAdminValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}

public sealed class ResetStudentPasswordValidator : AbstractValidator<ResetStudentPasswordRequest>
{
    public ResetStudentPasswordValidator()
    {
        RuleFor(x => x.NewPassword)
            .MinimumLength(8)
            .MaximumLength(128)
            .When(x => !string.IsNullOrWhiteSpace(x.NewPassword));
    }
}

public sealed class StudentLoginValidator : AbstractValidator<StudentLoginRequest>
{
    public StudentLoginValidator()
    {
        RuleFor(x => x.UsernameOrEmail).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class CompleteFirstLoginValidator : AbstractValidator<CompleteFirstLoginRequest>
{
    private static readonly Regex PhonePattern = new(@"^[+\d\s\-()]{7,20}$", RegexOptions.Compiled);

    public CompleteFirstLoginValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty();
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .NotEqual(x => x.CurrentPassword)
            .WithMessage("New password must be different from your temporary password.");
        RuleFor(x => x.ConfirmNewPassword)
            .Equal(x => x.NewPassword)
            .WithMessage("Passwords do not match.");
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .Must(p => PhonePattern.IsMatch(p.Trim()))
            .WithMessage("Enter a valid phone number (7 to 20 digits).");
        RuleFor(x => x.Gender)
            .IsInEnum()
            .NotEqual(Gender.Unspecified)
            .WithMessage("Please select a gender.");
        RuleFor(x => x.ParentName).MaximumLength(150);
        RuleFor(x => x.Address).MaximumLength(300);
    }
}

public sealed class UpdateStudentProfileValidator : AbstractValidator<UpdateStudentProfileRequest>
{
    private static readonly Regex PhonePattern = new(@"^[+\d\s\-()]{7,20}$", RegexOptions.Compiled);

    public UpdateStudentProfileValidator()
    {
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .Must(p => PhonePattern.IsMatch(p.Trim()))
            .WithMessage("Enter a valid phone number (7 to 20 digits).");
        RuleFor(x => x.Gender)
            .IsInEnum()
            .NotEqual(Gender.Unspecified)
            .WithMessage("Please select a gender.");
        RuleFor(x => x.ParentName).MaximumLength(150);
        RuleFor(x => x.Address).MaximumLength(300);
    }
}
