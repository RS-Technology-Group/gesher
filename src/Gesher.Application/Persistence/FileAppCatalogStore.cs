using Gesher.Core.Notifications;

namespace Gesher.Application.Persistence;

public sealed class FileAppCatalogStore
{
    private readonly string _filePath;

    public FileAppCatalogStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    public async Task LoadIntoAsync(AppCatalog catalog, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        StoredApps? stored = await JsonStateFile.LoadAsync<StoredApps>(_filePath, cancellationToken);
        if (stored is null)
        {
            return;
        }

        catalog.Banners = stored.Banners ?? new();
        foreach ((string id, AppPreferences? preferences) in stored.Apps ?? [])
        {
            if (preferences is not null)
            {
                catalog.SetPreferences(id, preferences);
            }
        }

        if (stored.Names is { Count: > 0 })
        {
            catalog.ImportLegacyNames(stored.Names);
        }

        if (stored.Blocked is not null)
        {
            catalog.ReplaceBlocked(stored.Blocked);
        }
    }

    public async Task SaveAsync(AppCatalog catalog, CancellationToken cancellationToken, DesktopBanners? banners = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        StoredApps stored = new()
        {
            Banners = banners ?? catalog.Banners,
            Apps = new Dictionary<string, AppPreferences?>(
                catalog.PreferencesSnapshot.Select(pair => KeyValuePair.Create(pair.Key, (AppPreferences?)pair.Value))),
            Blocked = catalog.BlockedSnapshot.ToList()
        };

        await JsonStateFile.SaveAsync(_filePath, stored, cancellationToken);
    }

    private sealed class StoredApps
    {
        public DesktopBanners? Banners { get; set; }

        public Dictionary<string, AppPreferences?>? Apps { get; set; }

        /// <summary>Read from earlier versions. No longer written.</summary>
        public Dictionary<string, string>? Names { get; set; }

        public List<string>? Blocked { get; set; }
    }
}
