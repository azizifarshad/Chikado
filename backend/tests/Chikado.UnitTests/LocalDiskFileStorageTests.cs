using Chikado.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using Xunit;

namespace Chikado.UnitTests;

public sealed class LocalDiskFileStorageTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"chikado_storage_{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task SaveImageAsync_SavesValidPngAndReturnsRelativeUrl()
    {
        var service = new LocalDiskFileStorageService(Options.Create(new StorageOptions { LocalPath = _tempDir }));
        var pngHeader = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00 };
        await using var stream = new MemoryStream(pngHeader);

        var result = await service.SaveImageAsync(stream, "avatar.png", "image/png", "avatars");

        Assert.StartsWith("/uploads/avatars/", result.RelativeUrl);
        Assert.EndsWith(".png", result.RelativeUrl);
        Assert.Equal(pngHeader.Length, result.SizeBytes);
    }

    [Fact]
    public async Task SaveImageAsync_RejectsDisallowedContentTypeAndSpoofedBytes()
    {
        var service = new LocalDiskFileStorageService(Options.Create(new StorageOptions { LocalPath = _tempDir }));

        await using var textStream = new MemoryStream("hello"u8.ToArray());
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.SaveImageAsync(textStream, "file.txt", "text/plain", "avatars"));

        await using var spoofedStream = new MemoryStream("not-really-png"u8.ToArray());
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.SaveImageAsync(spoofedStream, "fake.png", "image/png", "avatars"));
    }
}
