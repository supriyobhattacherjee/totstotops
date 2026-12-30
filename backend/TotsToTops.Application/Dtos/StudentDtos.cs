namespace TotsToTops.Application.Dtos;

using System.Text.Json;
using TotsToTops.Domain.Enums;

public sealed record StudentCatalogItemDto(
    Guid Id,
    string Title,
    string? Description,
    DifficultyLevel Difficulty,
    QuestionSetType Type,
    int? TimeLimitMinutes,
    int PassingThresholdPercent,
    int QuestionCount,
    int ObjectiveQuestionCount,
    int TheoreticalQuestionCount,
    bool AllowsFileUpload,
    Guid BoardId,
    string BoardCode,
    string BoardName,
    Guid ClassLevelId,
    string ClassName,
    int Grade,
    Guid SubjectId,
    string SubjectCode,
    string SubjectName);

public sealed record StudentSurveyQuestionDto(
    Guid Id,
    Guid SkillTagId,
    string SkillTagCode,
    string SkillTagName,
    string? HintText,
    string SurveyElementName,
    QuestionType Type,
    string PromptText,
    int Points,
    int DisplayOrder,
    string? ImageUrl,
    string? AudioUrl);

public sealed record StudentSurveyDto(
    Guid QuestionSetId,
    string Title,
    string? Description,
    int? TimeLimitMinutes,
    int PassingThresholdPercent,
    bool AllowsFileUpload,
    bool HasTheoreticalQuestions,
    int ObjectiveQuestionCount,
    int TheoreticalQuestionCount,
    JsonElement Survey,
    IReadOnlyList<StudentSurveyQuestionDto> Questions,
    Guid BoardId,
    string BoardCode,
    string BoardName,
    Guid ClassLevelId,
    string ClassName,
    int Grade,
    Guid SubjectId,
    string SubjectCode,
    string SubjectName);

public sealed record StudentAnswerSubmissionDto(
    Guid QuestionId,
    JsonElement Answer,
    int TimeSpentMs,
    bool HintUsed);

public sealed record SubmitStudentAttemptRequest(
    Guid StudentId,
    string? StudentDisplayName,
    Guid QuestionSetId,
    IReadOnlyList<StudentAnswerSubmissionDto> Answers);

public sealed record AttemptAttachmentDto(
    Guid Id,
    Guid StudentAttemptId,
    Guid? QuestionId,
    string? QuestionPrompt,
    string OriginalFileName,
    string ContentType,
    long FileSizeBytes,
    DateTimeOffset UploadedAt,
    string DownloadUrl);

public sealed record SkillMasteryDto(
    Guid SkillTagId,
    string SkillTagCode,
    string SkillTagName,
    int CorrectCount,
    int QuestionCount,
    int MissCount,
    decimal AccuracyPercent,
    int AverageTimeSpentMs);

public sealed record AttemptAnswerResultDto(
    Guid QuestionId,
    QuestionType QuestionType,
    bool IsCorrect,
    bool RequiresManualReview,
    int TimeSpentMs,
    bool HintUsed,
    AnswerFlag Flag,
    string PromptText,
    string? Explanation,
    JsonElement SubmittedAnswer,
    JsonElement CorrectAnswer);

public sealed record AttemptResultDto(
    Guid AttemptId,
    Guid StudentId,
    string? StudentDisplayName,
    Guid QuestionSetId,
    string QuestionSetTitle,
    string SubjectName,
    string ClassName,
    string BoardName,
    bool AllowsFileUpload,
    bool RequiresManualReview,
    int PendingReviewCount,
    int AutoGradedQuestionCount,
    int TheoreticalQuestionCount,
    decimal ScorePercent,
    bool IsPassed,
    int EarnedPoints,
    int TotalPoints,
    int AverageTimePerQuestionMs,
    DateTimeOffset CompletedAt,
    IReadOnlyList<SkillMasteryDto> MasteryBreakdown,
    IReadOnlyList<AttemptAnswerResultDto> Answers,
    IReadOnlyList<AttemptAttachmentDto> Attachments,
    string? RecommendedNextNodeId,
    string? Recommendation,
    Guid? RecommendedQuestionSetId);

public sealed record StudentAttemptSummaryDto(
    Guid AttemptId,
    Guid QuestionSetId,
    string QuestionSetTitle,
    string SubjectName,
    string ClassName,
    string BoardName,
    decimal ScorePercent,
    bool? IsPassed,
    bool RequiresManualReview,
    int PendingReviewCount,
    int AttachmentCount,
    DateTimeOffset CompletedAt);

public sealed record WorksheetQuestionDto(
    string SubjectName,
    string SkillTagName,
    string PromptText,
    JsonElement CorrectAnswer,
    string? Explanation,
    string? Hint);

public sealed record StudentSkillSummaryDto(
    Guid SubjectId,
    string SubjectName,
    Guid SkillTagId,
    string SkillTagCode,
    string SkillTagName,
    int CorrectCount,
    int QuestionCount,
    int MissCount,
    decimal AccuracyPercent,
    int AverageTimeSpentMs);

public sealed record StudentAnalyticsSummaryDto(
    Guid StudentId,
    DateTimeOffset GeneratedAt,
    int AttemptCount,
    decimal OverallAccuracyPercent,
    IReadOnlyList<StudentSkillSummaryDto> MasteryMatrix,
    IReadOnlyList<StudentSkillSummaryDto> Strengths,
    IReadOnlyList<StudentSkillSummaryDto> WeakAreas,
    IReadOnlyList<WorksheetQuestionDto> PrintableWorksheet);
