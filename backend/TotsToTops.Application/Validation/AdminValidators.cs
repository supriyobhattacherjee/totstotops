namespace TotsToTops.Application.Validation;

using FluentValidation;
using TotsToTops.Application.Dtos;

internal static class Rules
{
    public static IRuleBuilderOptions<T, string> Code<T>(IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(100).Matches("^[A-Za-z0-9][A-Za-z0-9\\-_]*$").WithMessage("Code must be alphanumeric with - or _ separators.");
}

public sealed class CreateBoardValidator : AbstractValidator<CreateBoardRequest>
{
    public CreateBoardValidator() { Rules.Code(RuleFor(x => x.Code)).MaximumLength(16); RuleFor(x => x.Name).NotEmpty().MaximumLength(100); RuleFor(x => x.Description).MaximumLength(500); }
}
public sealed class UpdateBoardValidator : AbstractValidator<UpdateBoardRequest>
{
    public UpdateBoardValidator() { Rules.Code(RuleFor(x => x.Code)).MaximumLength(16); RuleFor(x => x.Name).NotEmpty().MaximumLength(100); RuleFor(x => x.Description).MaximumLength(500); RuleFor(x => x.Status).IsInEnum(); }
}
public sealed class CreateClassLevelValidator : AbstractValidator<CreateClassLevelRequest>
{
    public CreateClassLevelValidator() { RuleFor(x => x.Name).NotEmpty().MaximumLength(50); RuleFor(x => x.Grade).InclusiveBetween(1, 12); }
}
public sealed class UpdateClassLevelValidator : AbstractValidator<UpdateClassLevelRequest>
{
    public UpdateClassLevelValidator() { RuleFor(x => x.Name).NotEmpty().MaximumLength(50); RuleFor(x => x.Grade).InclusiveBetween(1, 12); RuleFor(x => x.Status).IsInEnum(); }
}
public sealed class CreateSubjectValidator : AbstractValidator<CreateSubjectRequest>
{
    public CreateSubjectValidator()
    {
        RuleFor(x => x.BoardId).NotEmpty(); RuleFor(x => x.ClassLevelId).NotEmpty();
        Rules.Code(RuleFor(x => x.Code)).MaximumLength(32); RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
public sealed class UpdateSubjectValidator : AbstractValidator<UpdateSubjectRequest>
{
    public UpdateSubjectValidator()
    {
        RuleFor(x => x.BoardId).NotEmpty(); RuleFor(x => x.ClassLevelId).NotEmpty();
        Rules.Code(RuleFor(x => x.Code)).MaximumLength(32); RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500); RuleFor(x => x.Status).IsInEnum();
    }
}
public sealed class CreateSkillTagValidator : AbstractValidator<CreateSkillTagRequest>
{
    public CreateSkillTagValidator() { RuleFor(x => x.SubjectId).NotEmpty(); Rules.Code(RuleFor(x => x.Code)); RuleFor(x => x.Name).NotEmpty().MaximumLength(150); RuleFor(x => x.Description).MaximumLength(500); }
}
public sealed class UpdateSkillTagValidator : AbstractValidator<UpdateSkillTagRequest>
{
    public UpdateSkillTagValidator() { RuleFor(x => x.SubjectId).NotEmpty(); Rules.Code(RuleFor(x => x.Code)); RuleFor(x => x.Name).NotEmpty().MaximumLength(150); RuleFor(x => x.Description).MaximumLength(500); RuleFor(x => x.Status).IsInEnum(); }
}

public sealed class CreateQuestionSetValidator : AbstractValidator<CreateQuestionSetRequest>
{
    public CreateQuestionSetValidator()
    {
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PassingThresholdPercent).InclusiveBetween(0, 100);
        RuleFor(x => x.TimeLimitMinutes).InclusiveBetween(1, 180).When(x => x.TimeLimitMinutes.HasValue);
        RuleFor(x => x.Difficulty).IsInEnum(); RuleFor(x => x.Type).IsInEnum();
    }
}
public sealed class UpdateQuestionSetValidator : AbstractValidator<UpdateQuestionSetRequest>
{
    public UpdateQuestionSetValidator()
    {
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PassingThresholdPercent).InclusiveBetween(0, 100);
        RuleFor(x => x.TimeLimitMinutes).InclusiveBetween(1, 180).When(x => x.TimeLimitMinutes.HasValue);
        RuleFor(x => x.Difficulty).IsInEnum(); RuleFor(x => x.Type).IsInEnum(); RuleFor(x => x.Status).IsInEnum();
    }
}

internal static class QuestionRules
{
    public static void Apply<T>(AbstractValidator<T> v,
        Func<T, Guid> setId,
        Func<T, string> prompt,
        Func<T, IReadOnlyList<QuestionOptionDto>> options,
        Func<T, TotsToTops.Domain.Enums.QuestionType> type)
    {
        v.RuleFor(x => setId(x)).NotEmpty();
        v.RuleFor(x => prompt(x)).NotEmpty().MaximumLength(2000);
        v.RuleFor(x => options(x)).NotNull()
            .Must(o => o is { Count: >= 2 })
            .When(x => type(x) == TotsToTops.Domain.Enums.QuestionType.MultipleChoice)
            .WithMessage("At least 2 options are required for multiple choice questions.");
        v.RuleForEach(x => options(x)).ChildRules(o =>
        {
            o.RuleFor(y => y.Value).NotEmpty().MaximumLength(100);
            o.RuleFor(y => y.Text).NotEmpty().MaximumLength(500);
        });
    }
}

public sealed class CreateQuestionValidator : AbstractValidator<CreateQuestionRequest>
{
    public CreateQuestionValidator()
    {
        QuestionRules.Apply(this, x => x.QuestionSetId, x => x.PromptText, x => x.Options, x => x.Type);
        RuleFor(x => x.SkillTagId).NotEmpty();
        RuleFor(x => x.CorrectAnswer.ValueKind)
            .Must(kind => kind is not System.Text.Json.JsonValueKind.Undefined and not System.Text.Json.JsonValueKind.Null)
            .When(x => x.Type == TotsToTops.Domain.Enums.QuestionType.MultipleChoice)
            .WithMessage("CorrectAnswer is required for multiple choice questions.");
        RuleFor(x => x.Points).InclusiveBetween(1, 100);
        RuleFor(x => x.HintText).MaximumLength(1000);
        RuleFor(x => x.ExplanationText).MaximumLength(2000);
        RuleFor(x => x.Difficulty).IsInEnum();
        RuleFor(x => x.Type).IsInEnum();
    }
}
public sealed class UpdateQuestionValidator : AbstractValidator<UpdateQuestionRequest>
{
    public UpdateQuestionValidator()
    {
        QuestionRules.Apply(this, x => x.QuestionSetId, x => x.PromptText, x => x.Options, x => x.Type);
        RuleFor(x => x.SkillTagId).NotEmpty();
        RuleFor(x => x.Points).InclusiveBetween(1, 100);
        RuleFor(x => x.CorrectAnswer.ValueKind)
            .Must(kind => kind is not System.Text.Json.JsonValueKind.Undefined and not System.Text.Json.JsonValueKind.Null)
            .When(x => x.Type == TotsToTops.Domain.Enums.QuestionType.MultipleChoice)
            .WithMessage("CorrectAnswer is required for multiple choice questions.");
        RuleFor(x => x.HintText).MaximumLength(1000);
        RuleFor(x => x.ExplanationText).MaximumLength(2000);
        RuleFor(x => x.Difficulty).IsInEnum();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Status).IsInEnum();
    }
}

public sealed class BulkImportValidator : AbstractValidator<BulkImportRequest>
{
    public BulkImportValidator()
    {
        RuleFor(x => x.QuestionSetId).NotEmpty();
        RuleFor(x => x.Items).NotNull().Must(i => i is { Count: >= 1 and <= 500 }).WithMessage("Items must contain 1-500 questions.");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.PromptText).NotEmpty().MaximumLength(2000);
            item.RuleFor(i => i.SkillTagCode).NotEmpty().MaximumLength(100);
            item.RuleFor(i => i.SkillTagCode).Matches("^[A-Za-z0-9][A-Za-z0-9\\-_]*$").When(i => !string.IsNullOrWhiteSpace(i.SkillTagCode));
            item.RuleFor(i => i.Type).IsInEnum();
            item.RuleFor(i => i.Options).Must(o => o is { Count: >= 2 })
                .When(i => i.Type == TotsToTops.Domain.Enums.QuestionType.MultipleChoice)
                .WithMessage("At least 2 options are required for multiple choice questions.");
            item.RuleForEach(i => i.Options).ChildRules(option =>
            {
                option.RuleFor(o => o.Value).NotEmpty().MaximumLength(100);
                option.RuleFor(o => o.Text).NotEmpty().MaximumLength(500);
            });
            item.RuleFor(i => i.Points).InclusiveBetween(1, 100);
            item.RuleFor(i => i.Difficulty).IsInEnum();
            item.RuleFor(i => i.HintText).MaximumLength(1000);
            item.RuleFor(i => i.ExplanationText).MaximumLength(2000);
            item.RuleFor(i => i.CorrectAnswer.ValueKind)
                .Must(kind => kind is not System.Text.Json.JsonValueKind.Undefined and not System.Text.Json.JsonValueKind.Null)
                .When(i => i.Type == TotsToTops.Domain.Enums.QuestionType.MultipleChoice)
                .WithMessage("CorrectAnswer is required for multiple choice questions.");
        });
    }
}

public sealed class CreateWorkflowValidator : AbstractValidator<CreateWorkflowRequest>
{
    public CreateWorkflowValidator()
    {
        RuleFor(x => x.BoardId).NotEmpty(); RuleFor(x => x.ClassLevelId).NotEmpty(); RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Nodes.ValueKind).Equal(System.Text.Json.JsonValueKind.Array).WithMessage("Nodes must be a JSON array.");
        RuleFor(x => x.Edges.ValueKind).Equal(System.Text.Json.JsonValueKind.Array).WithMessage("Edges must be a JSON array.");
    }
}
public sealed class UpdateWorkflowValidator : AbstractValidator<UpdateWorkflowRequest>
{
    public UpdateWorkflowValidator()
    {
        RuleFor(x => x.BoardId).NotEmpty(); RuleFor(x => x.ClassLevelId).NotEmpty(); RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000); RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Nodes.ValueKind).Equal(System.Text.Json.JsonValueKind.Array).WithMessage("Nodes must be a JSON array.");
        RuleFor(x => x.Edges.ValueKind).Equal(System.Text.Json.JsonValueKind.Array).WithMessage("Edges must be a JSON array.");
    }
}
