using Gesher.App.Startup;

namespace Gesher.App.Tests.Startup;

public sealed class AppSettingsTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("gesher-settings-").FullName;

    private string SettingsPath => Path.Combine(_directory, "gesher", "app-settings.json");

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void Save_PersistsEveryPreferencePrivately()
    {
        AppSettingsStore store = new(SettingsPath);
        Assert.Equal(new AppSettings(true, true, true), store.Current);

        AppSettings changed = new(ShowTrayIcon: false, MinimizeToTray: false, StartInBackground: false);
        store.Save(changed);

        Assert.Equal(changed, new AppSettingsStore(SettingsPath).Current);
        Assert.Equal([SettingsPath], Directory.GetFiles(Path.GetDirectoryName(SettingsPath)!));
        if (OperatingSystem.IsLinux())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(SettingsPath));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("{\"ShowTrayIcon\":")]
    [InlineData("null")]
    public void Load_DamagedFile_UsesDefaults(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, content);

        Assert.Equal(new AppSettings(), new AppSettingsStore(SettingsPath).Current);
    }

    [Theory]
    [InlineData(new string[0], true, true)]
    [InlineData(new[] { "--autostart" }, true, false)]
    [InlineData(new[] { "--autostart" }, false, true)]
    [InlineData(new[] { "--autostart", "--show-window" }, true, true)]
    [InlineData(new[] { "--background" }, false, false)]
    public void ShouldShowWindow_FollowsPreferenceOnlyAtLogin(string[] args, bool startInBackground, bool expected) =>
        Assert.Equal(
            expected,
            AppStartupOptions.Parse(args).ShouldShowWindow(new AppSettings(StartInBackground: startInBackground)));
}
