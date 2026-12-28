using System.Text.Json;

namespace Gesher.App.Startup;

public sealed record AppSettings(
    bool ShowTrayIcon = true,
    bool MinimizeToTray = true,
    bool StartInBackground = true);

/// <summary>Window and tray preferences. A missing or damaged file means the defaults.</summary>
public sealed class AppSettingsStore
{
    private readonly string _path;

    public AppSettingsStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
        Current = Load(path);
    }

    public AppSettings Current { get; private set; }

    /// <summary>Images the user chose for iPhone apps. The daemon reads them from here.</summary>
    public string IconDirectory => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(_path))!, "app-icons");

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "gesher", "app-settings.json");

    /// <summary>Keeps the previous settings when the file cannot be written.</summary>
    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        const UnixFileMode privateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        string directory = Path.GetDirectoryName(Path.GetFullPath(_path))!;
        string temp = $"{_path}.{Guid.NewGuid():N}.tmp";
        FileStreamOptions options = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None
        };
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(directory);
        }
        else
        {
            Directory.CreateDirectory(directory, privateFile | UnixFileMode.UserExecute);
            options.UnixCreateMode = privateFile;
        }

        try
        {
            using (FileStream stream = new(temp, options))
            {
                JsonSerializer.Serialize(stream, settings);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temp, _path, overwrite: true);
            Current = settings;
        }
        finally
        {
            File.Delete(temp);
        }
    }

    private static AppSettings Load(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllBytes(path)) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }
}
