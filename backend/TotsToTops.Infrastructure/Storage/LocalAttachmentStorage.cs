namespace TotsToTops.Infrastructure.Storage;

using Microsoft.Extensions.Configuration;
using TotsToTops.Application.Abstractions;
using TotsToTops.Application.Common;

public sealed class LocalAttachmentStorage : IAttachmentStorage
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".webp", ".doc", ".docx", ".txt"
    };

    private readonly string _rootPath;

    public LocalAttachmentStorage(IConfiguration configuration)
    {
        var configured = configuration["FileStorage:RootPath"];
        _rootPath = Path.GetFullPath(string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "uploads")
            : configured);
    }

    public async Task<StoredAttachmentResult> SaveAsync(
        Stream content,
        string originalFileName,
        string contentType,
        CancellationToken ct)
    {
        var safeOriginal = Path.GetFileName(originalFileName ?? string.Empty);
        var ext = Path.GetExtension(safeOriginal);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
        {
            throw new ConflictException(
                $"File type '{ext}' is not supported. Allowed types: {string.Join(", ", AllowedExtensions.OrderBy(x => x))}.");
        }

        var dateFolder = DateTimeOffset.UtcNow.ToString("yyyyMM");
        var storedFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var relativePath = Path.Combine(dateFolder, storedFileName);
        var fullPath = ResolveSafePath(relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        long totalBytes = 0;
        try
        {
            await using var fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            var buffer = new byte[81920];
            int bytesRead;
            while ((bytesRead = await content.ReadAsync(buffer, ct)) > 0)
            {
                totalBytes += bytesRead;
                if (totalBytes > MaxFileSizeBytes)
                {
                    throw new ConflictException($"File exceeds the maximum allowed size of {MaxFileSizeBytes / (1024 * 1024)} MB.");
                }
                await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
            }
        }
        catch
        {
            if (File.Exists(fullPath)) File.Delete(fullPath);
            throw;
        }

        if (totalBytes == 0)
        {
            if (File.Exists(fullPath)) File.Delete(fullPath);
            throw new ConflictException("Uploaded file is empty.");
        }

        return new StoredAttachmentResult(storedFileName, relativePath.Replace('\\', '/'), totalBytes);
    }

    public Task<Stream> OpenReadAsync(string storagePath, CancellationToken ct)
    {
        var fullPath = ResolveSafePath(storagePath);
        if (!File.Exists(fullPath))
            throw new NotFoundException($"Attachment file '{storagePath}' was not found.");

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storagePath, CancellationToken ct)
    {
        var fullPath = ResolveSafePath(storagePath);
        if (File.Exists(fullPath))
            File.Delete(fullPath);
        return Task.CompletedTask;
    }

    private string ResolveSafePath(string relativePath)
    {
        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, normalized));
        if (!fullPath.StartsWith(_rootPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ConflictException("Invalid attachment storage path.");
        return fullPath;
    }
}
