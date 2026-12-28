using Gesher.Application.Persistence;
using Gesher.Core.Devices;
using Gesher.Core.Notifications;

namespace Gesher.Application.Tests.Persistence;

public sealed class DamagedStateFileTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("gesher-state-").FullName;

    private string StatePath => Path.Combine(_directory, "state.json");

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Theory]
    [InlineData("")]
    [InlineData("{\"Names\":{\"a\"")]
    [InlineData("\0\0\0\0")]
    [InlineData("[]")]
    public async Task Load_DamagedFile_UsesDefaultsAndCanSaveAgain(string content)
    {
        await File.WriteAllTextAsync(StatePath, content);
        FilePhoneRegistrationStore registrations = new(StatePath);
        AppCatalog catalog = new();
        DesktopBanners defaults = catalog.Banners;

        await new FileAppCatalogStore(StatePath).LoadIntoAsync(catalog, CancellationToken.None);

        Assert.Equal(defaults, catalog.Banners);
        Assert.Null(await registrations.LoadAsync(CancellationToken.None));
        Assert.Null(await new FileEnrollmentRecoveryStore(StatePath).LoadAsync(CancellationToken.None));

        await registrations.SaveAsync(
            new PhoneRegistration(DeviceId.FromBondKey("bond-key"), "iPhone"), CancellationToken.None);
        Assert.NotNull(await registrations.LoadAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Save_KeepsFilePrivateAndLeavesNoTemporaryFile()
    {
        FileEnrollmentRecoveryStore store = new(StatePath);

        await store.SaveAsync("original", "temporary", CancellationToken.None);
        await store.SaveAsync("original", "second", CancellationToken.None);

        Assert.Equal("second", (await store.LoadAsync(CancellationToken.None))?.TemporaryAlias);
        Assert.Equal([StatePath], Directory.GetFiles(_directory));
        if (OperatingSystem.IsLinux())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(StatePath));
        }
    }
}
