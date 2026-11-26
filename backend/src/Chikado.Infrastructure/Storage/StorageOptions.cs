namespace Chikado.Infrastructure.Storage;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string LocalPath { get; set; } = Path.Combine(AppContext.BaseDirectory, "uploads");
}
