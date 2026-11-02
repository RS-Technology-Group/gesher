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

        if (stored.Names is { Count: > 0 })
        {
            catalog.MergeNames(stored.Names);
        }

        if (stored.Blocked is not null)
        {
            catalog.ReplaceBlocked(stored.Blocked);
        }
    }

    public async Task SaveAsync(AppCatalog catalog, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        StoredApps stored = new()
        {
            Names = new Dictionary<string, string>(catalog.NamesSnapshot, StringComparer.OrdinalIgnoreCase),
            Blocked = catalog.BlockedSnapshot.ToList()
        };

        await using FileStream stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, stored, JsonOptions, cancellationToken);
    }

    private sealed class StoredApps
    {
        public Dictionary<string, string>? Names { get; set; }

        public List<string>? Blocked { get; set; }
    }
}
