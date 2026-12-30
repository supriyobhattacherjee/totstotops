namespace TotsToTops.Application.Services;

using TotsToTops.Application.Dtos;

public interface IStudentLearningService
{
    Task<IReadOnlyList<StudentCatalogItemDto>> GetCatalogAsync(
        Guid? boardId,
        Guid? classLevelId,
        Guid? subjectId,
        Guid? studentId,
        CancellationToken ct);

    Task<StudentSurveyDto> GetSurveyAsync(Guid questionSetId, Guid? studentId, CancellationToken ct);

    Task<AttemptResultDto> SubmitAttemptAsync(SubmitStudentAttemptRequest request, CancellationToken ct);

    Task<AttemptResultDto> GetAttemptAsync(Guid attemptId, CancellationToken ct);

    Task<IReadOnlyList<StudentAttemptSummaryDto>> GetStudentAttemptsAsync(Guid studentId, CancellationToken ct);

    Task<AttemptAttachmentDto> UploadAttachmentAsync(
        Guid attemptId,
        Guid? questionId,
        Stream content,
        string originalFileName,
        string contentType,
        CancellationToken ct);

    Task<IReadOnlyList<AttemptAttachmentDto>> GetAttachmentsAsync(Guid attemptId, CancellationToken ct);

    Task<(Stream Stream, string ContentType, string FileName)> DownloadAttachmentAsync(
        Guid attemptId,
        Guid attachmentId,
        CancellationToken ct);

    Task DeleteAttachmentAsync(Guid attemptId, Guid attachmentId, CancellationToken ct);

    Task<StudentAnalyticsSummaryDto> GetStudentSummaryAsync(Guid studentId, CancellationToken ct);
}
