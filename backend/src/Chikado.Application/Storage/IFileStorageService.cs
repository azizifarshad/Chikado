namespace Chikado.Application.Storage;

public sealed record StoredFileResult(string RelativeUrl, long SizeBytes);

public interface IFileStorageService
{
    Task<StoredFileResult> SaveImageAsync(
        Stream content,
        string originalFileName,
        string contentType,
        string folder,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(string? relativeUrl, CancellationToken cancellationToken = default);
}
