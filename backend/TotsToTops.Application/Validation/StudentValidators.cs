namespace TotsToTops.Application.Validation;

using FluentValidation;
using System.Text.Json;
using TotsToTops.Application.Dtos;

public sealed class SubmitStudentAttemptValidator : AbstractValidator<SubmitStudentAttemptRequest>
{
    public SubmitStudentAttemptValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.QuestionSetId).NotEmpty();
        RuleFor(x => x.StudentDisplayName).MaximumLength(150);
        RuleFor(x => x.Answers).Cascade(CascadeMode.Stop).NotNull().NotEmpty()
            .Must(answers => answers.Select(x => x.QuestionId).Distinct().Count() == answers.Count)
            .WithMessage("A question can only be answered once per attempt.");
        RuleForEach(x => x.Answers).ChildRules(answer =>
        {
            answer.RuleFor(x => x.QuestionId).NotEmpty();
            answer.RuleFor(x => x.TimeSpentMs).GreaterThanOrEqualTo(0);
            answer.RuleFor(x => x.Answer.ValueKind).NotEqual(JsonValueKind.Undefined);
        });
    }
}
