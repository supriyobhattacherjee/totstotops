namespace TotsToTops.Application.Dtos;

using System.Text.Json;
using TotsToTops.Domain.Enums;

// ---------- Boards ----------
public sealed record BoardDto(Guid Id, string Code, string Name, string? Description, EntityStatus Status, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt);
public sealed record CreateBoardRequest(string Code, string Name, string? Description);
public sealed record UpdateBoardRequest(string Code, string Name, string? Description, EntityStatus Status);

// ---------- Class levels ----------
public sealed record ClassLevelDto(Guid Id, string Name, int Grade, EntityStatus Status, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt);
public sealed record CreateClassLevelRequest(string Name, int Grade);
public sealed record UpdateClassLevelRequest(string Name, int Grade, EntityStatus Status);

// ---------- Subjects ----------
public sealed record SubjectDto(Guid Id, Guid BoardId, Guid ClassLevelId, string Code, string Name, string? Description, int DisplayOrder, EntityStatus Status, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt);
public sealed record CreateSubjectRequest(Guid BoardId, Guid ClassLevelId, string Code, string Name, string? Description, int DisplayOrder);
public sealed record UpdateSubjectRequest(Guid BoardId, Guid ClassLevelId, string Code, string Name, string? Description, int DisplayOrder, EntityStatus Status);

// ---------- Skill tags ----------
public sealed record SkillTagDto(Guid Id, Guid SubjectId, string Code, string Name, string? Description, EntityStatus Status, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt);
public sealed record CreateSkillTagRequest(Guid SubjectId, string Code, string Name, string? Description);
public sealed record UpdateSkillTagRequest(Guid SubjectId, string Code, string Name, string? Description, EntityStatus Status);

// ---------- Question sets ----------
public sealed record QuestionSetDto(
    Guid Id, Guid SubjectId, string Title, string? Description, DifficultyLevel Difficulty, QuestionSetType Type,
    JsonElement? SurveyJsSchema, int? TimeLimitMinutes, int PassingThresholdPercent, bool AllowsFileUpload, EntityStatus Status,
    int QuestionCount, int AssignedStudentCount, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt);

public sealed record QuestionSetAssignmentDto(
    Guid Id,
    Guid QuestionSetId,
    string QuestionSetTitle,
    Guid StudentId,
    string StudentFullName,
    string StudentUsername,
    string StudentEmail,
    string? BoardName,
    string? ClassName,
    DateTimeOffset AssignedAt);

public sealed record AssignQuestionSetStudentsRequest(IReadOnlyList<Guid> StudentIds);

public sealed record CreateQuestionSetRequest(
    Guid SubjectId, string Title, string? Description, DifficultyLevel Difficulty, QuestionSetType Type,
    JsonElement? SurveyJsSchema, int? TimeLimitMinutes, int PassingThresholdPercent, bool AllowsFileUpload = false);

public sealed record UpdateQuestionSetRequest(
    Guid SubjectId, string Title, string? Description, DifficultyLevel Difficulty, QuestionSetType Type,
    JsonElement? SurveyJsSchema, int? TimeLimitMinutes, int PassingThresholdPercent, EntityStatus Status, bool AllowsFileUpload = false);

// ---------- Questions ----------
public sealed record QuestionOptionDto(string Value, string Text);

public sealed record QuestionDto(
    Guid Id, Guid QuestionSetId, Guid SkillTagId, string PromptText, string? ImageUrl, string? AudioUrl,
    JsonElement SurveyJsQuestion, string? HintText, string? ExplanationText,
    IReadOnlyList<QuestionOptionDto> Options, JsonElement CorrectAnswer,
    DifficultyLevel Difficulty, QuestionType Type, int DisplayOrder, int Points, EntityStatus Status,
    DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt);

public sealed record CreateQuestionRequest(
    Guid QuestionSetId, Guid SkillTagId, string PromptText, string? ImageUrl, string? AudioUrl,
    JsonElement? SurveyJsQuestion, string? HintText, string? ExplanationText,
    IReadOnlyList<QuestionOptionDto> Options, JsonElement CorrectAnswer,
    DifficultyLevel Difficulty, int DisplayOrder, int Points, QuestionType Type = QuestionType.MultipleChoice);

public sealed record UpdateQuestionRequest(
    Guid QuestionSetId, Guid SkillTagId, string PromptText, string? ImageUrl, string? AudioUrl,
    JsonElement? SurveyJsQuestion, string? HintText, string? ExplanationText,
    IReadOnlyList<QuestionOptionDto> Options, JsonElement CorrectAnswer,
    DifficultyLevel Difficulty, int DisplayOrder, int Points, EntityStatus Status, QuestionType Type = QuestionType.MultipleChoice);

// ---------- Bulk import ----------
public sealed record BulkImportQuestionItem(
    string PromptText, string SkillTagCode, string? SkillTagName,
    IReadOnlyList<QuestionOptionDto> Options, JsonElement CorrectAnswer,
    string? HintText, string? ExplanationText, string? ImageUrl, string? AudioUrl,
    DifficultyLevel Difficulty, int DisplayOrder, int Points, QuestionType Type = QuestionType.MultipleChoice);

public sealed record BulkImportRequest(Guid QuestionSetId, IReadOnlyList<BulkImportQuestionItem> Items);
public sealed record BulkImportResult(Guid QuestionSetId, int CreatedQuestions, int CreatedSkillTags, IReadOnlyList<Guid> QuestionIds);

// ---------- Workflows ----------
public sealed record WorkflowGraphDto(
    Guid Id, Guid BoardId, Guid ClassLevelId, Guid SubjectId, string Title, string? Description,
    JsonElement Nodes, JsonElement Edges, int Version, EntityStatus Status,
    DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt);

public sealed record CreateWorkflowRequest(Guid BoardId, Guid ClassLevelId, Guid SubjectId, string Title, string? Description, JsonElement Nodes, JsonElement Edges);
public sealed record UpdateWorkflowRequest(Guid BoardId, Guid ClassLevelId, Guid SubjectId, string Title, string? Description, JsonElement Nodes, JsonElement Edges, EntityStatus Status);
