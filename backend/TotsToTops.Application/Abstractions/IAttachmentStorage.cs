namespace TotsToTops.Application.Abstractions;

public sealed record StoredAttachmentResult(
    string StoredFileName,
    string StoragePath,
    long FileSizeBytes);

public interface IAttachmentStorage
{
    Task<StoredAttachmentResult> SaveAsync(
        Stream content,
        string originalFileName,
        string contentType,
        CancellationToken ct);

    Task<Stream> OpenReadAsync(string storagePath, CancellationToken ct);

    Task DeleteAsync(string storagePath, CancellationToken ct);
}
