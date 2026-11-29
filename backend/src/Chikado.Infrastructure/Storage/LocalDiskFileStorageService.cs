using Chikado.Application.Storage;
using Microsoft.Extensions.Options;

namespace Chikado.Infrastructure.Storage;

public sealed class LocalDiskFileStorageService(IOptions<StorageOptions> options) : IFileStorageService
{
    public const long MaxImageBytes = 10 * 1024 * 1024;

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp",
        "image/gif"
    };

    public async Task<StoredFileResult> SaveImageAsync(
        Stream content,
        string originalFileName,
        string contentType,
        string folder,
        CancellationToken cancellationToken = default)
    {
        if (!AllowedContentTypes.Contains(contentType))
        {
            throw new ArgumentException("فرمت تصویر پشتیبانی نمی‌شود (فقط JPG، PNG، WebP یا GIF مجاز است).", nameof(contentType));
        }

        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        if (buffer.Length == 0 || buffer.Length > MaxImageBytes)
        {
            throw new ArgumentException("حجم تصویر باید بین ۱ بایت تا ۱۰ مگابایت باشد.", nameof(content));
        }

        var bytes = buffer.GetBuffer();
        var detectedExtension = DetectImageExtension(bytes, (int)buffer.Length)
            ?? throw new ArgumentException("فایل انتخاب‌شده یک تصویر معتبر نیست.", nameof(content));

        var safeFolder = SanitizeFolder(folder);
        var rootPath = options.Value.LocalPath;
        var targetDirectory = Path.Combine(rootPath, safeFolder);
        Directory.CreateDirectory(targetDirectory);

        var fileName = $"{Guid.CreateVersion7():N}{detectedExtension}";
        var fullPath = Path.Combine(targetDirectory, fileName);

        buffer.Position = 0;
        await using var fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await buffer.CopyToAsync(fileStream, cancellationToken);

        return new StoredFileResult($"/uploads/{safeFolder}/{fileName}", buffer.Length);
    }

    public Task DeleteAsync(string? relativeUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(relativeUrl) || !relativeUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        var relativeSubPath = relativeUrl["/uploads/".Length..].TrimStart('/');
        if (string.IsNullOrWhiteSpace(relativeSubPath))
        {
            return Task.CompletedTask;
        }

        var rootFullPath = Path.GetFullPath(options.Value.LocalPath);
        if (!rootFullPath.EndsWith(Path.DirectorySeparatorChar))
        {
            rootFullPath += Path.DirectorySeparatorChar;
        }

        var candidateFullPath = Path.GetFullPath(Path.Combine(rootFullPath, relativeSubPath));
        if (candidateFullPath.StartsWith(rootFullPath, StringComparison.OrdinalIgnoreCase) && File.Exists(candidateFullPath))
        {
            File.Delete(candidateFullPath);
        }

        return Task.CompletedTask;
    }

    private static string SanitizeFolder(string folder)
    {
        var cleaned = new string(folder.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "misc" : cleaned.ToLowerInvariant();
    }

    private static string? DetectImageExtension(byte[] bytes, int length)
    {
        if (length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return ".jpg";
        }

        if (length >= 8
            && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
            && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            return ".png";
        }

        if (length >= 6 && bytes[0] == 'G' && bytes[1] == 'I' && bytes[2] == 'F' && bytes[3] == '8')
        {
            return ".gif";
        }

        if (length >= 12
            && bytes[0] == 'R' && bytes[1] == 'I' && bytes[2] == 'F' && bytes[3] == 'F'
            && bytes[8] == 'W' && bytes[9] == 'E' && bytes[10] == 'B' && bytes[11] == 'P')
        {
            return ".webp";
        }

        return null;
    }
}
