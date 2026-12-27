using Gesher.Daemon.IntegrationTests.FakeBluez;
using Gesher.Daemon.Session;

namespace Gesher.Daemon.IntegrationTests;

public sealed class ScreenLockTests
{
    [Fact]
    public async Task MissingLoginService_HidesPreviews()
    {
        await using PrivateDBusDaemon bus = await PrivateDBusDaemon.StartAsync(CancellationToken.None);
        Login1ScreenLockProbe probe = new(bus.Address);
        Assert.True(await probe.IsLockedAsync(CancellationToken.None));
        Assert.True(await new NullScreenLockProbe().IsLockedAsync(CancellationToken.None));
    }
}
