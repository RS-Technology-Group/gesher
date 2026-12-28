using System.Text.Json;
using Gesher.Core.Notifications;

namespace Gesher.Application.Persistence;

public sealed class FileAppCatalogStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private readonly string _filePath;

    public FileAppCatalogStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    public async Task LoadIntoAsync(AppCatalog catalog, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (!File.Exists(_filePath))
        {
            return;
        }

        await using FileStream stream = File.OpenRead(_filePath);
        StoredApps? stored = await JsonSerializer.DeserializeAsync<StoredApps>(stream, JsonOptions, cancellationToken);
        if (stored is null)
        {
            return;
        }

        catalog.Banners = stored.Banners ?? new();
        if (stored.Names is { Count: > 0 })
        {
            catalog.MergeNames(stored.Names);
        }

        if (stored.Blocked is not null)
        {
            catalog.ReplaceBlocked(stored.Blocked);
        }
    }

    public async Task SaveAsync(AppCatalog catalog, CancellationToken cancellationToken, DesktopBanners? banners = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        StoredApps stored = new()
        {
            Banners = banners ?? catalog.Banners,
            Names = new Dictionary<string, string>(catalog.NamesSnapshot, StringComparer.OrdinalIgnoreCase),
            Blocked = catalog.BlockedSnapshot.ToList()
        };

        string temp = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (FileStream stream = new(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(stream, stored, JsonOptions, cancellationToken);
            }

            File.Move(temp, _filePath, overwrite: true);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    private sealed class StoredApps
    {
        public DesktopBanners? Banners { get; set; }

        public Dictionary<string, string>? Names { get; set; }

        public List<string>? Blocked { get; set; }
    }
}
