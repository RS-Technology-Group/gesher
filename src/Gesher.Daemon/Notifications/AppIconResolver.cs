using Gesher.Core.Notifications;

namespace Gesher.Daemon.Notifications;

/// <summary>Picks the icon of the same app on Linux, then one for its category.</summary>
public sealed class AppIconResolver
{
    private static readonly string[] Sizes =
        ["scalable", "512x512", "256x256", "128x128", "96x96", "64x64", "48x48"];

    private readonly string[] _dataDirectories;

    public AppIconResolver(IEnumerable<string>? dataDirectories = null)
    {
        _dataDirectories = (dataDirectories ?? DefaultDataDirectories()).Distinct(StringComparer.Ordinal).ToArray();
    }

    /// <summary>Returns a theme icon name.</summary>
    public string Resolve(AppCatalog apps, string appIdentifier)
    {
        ArgumentNullException.ThrowIfNull(apps);
        return AppIcons.ThemeCandidates(appIdentifier).FirstOrDefault(IsInstalled) ??
               AppIcons.ForCategory(appIdentifier, apps.LastCategory(appIdentifier));
    }

    private bool IsInstalled(string name) => _dataDirectories.Any(root =>
        File.Exists(Path.Combine(root, "pixmaps", name + ".png")) ||
        Sizes.Any(size =>
            File.Exists(Path.Combine(root, "icons/hicolor", size, "apps", name + ".svg")) ||
            File.Exists(Path.Combine(root, "icons/hicolor", size, "apps", name + ".png"))));

    private static IEnumerable<string> DefaultDataDirectories() =>
        ["/usr/share", "/usr/local/share", "/var/lib/flatpak/exports/share"];
}
