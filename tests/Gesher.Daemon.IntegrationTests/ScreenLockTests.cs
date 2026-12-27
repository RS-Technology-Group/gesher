using Tmds.DBus.Protocol;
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

    [Theory]
    [InlineData(true, false, false, false)]
    [InlineData(true, true, false, true)]
    [InlineData(false, false, false, true)]
    [InlineData(true, false, true, true)]
    public async Task OnlyStableActiveUnlockedSession_AllowsPreview(bool active, bool locked, bool changed, bool hide)
    {
        await using PrivateDBusDaemon bus = await PrivateDBusDaemon.StartAsync(CancellationToken.None);
        using DBusConnection service = new(bus.Address);
        await service.ConnectAsync();
        service.AddMethodHandler(new LoginService(active, locked, changed));
        await service.RequestNameAsync("org.freedesktop.login1", RequestNameOptions.Default);
        Login1ScreenLockProbe probe = new(bus.Address);
        Assert.Equal(hide, await probe.IsLockedAsync(CancellationToken.None));
    }

    [Theory]
    [InlineData("tty", false)]
    [InlineData("wayland", true)]
    [InlineData("timeout", false)]
    public async Task UntrustedOrUnresponsiveSession_HidesPreview(string type, bool remote)
    {
        await using PrivateDBusDaemon bus = await PrivateDBusDaemon.StartAsync(CancellationToken.None);
        using DBusConnection service = new(bus.Address);
        await service.ConnectAsync();
        service.AddMethodHandler(new LoginService(true, false, false, type, remote));
        await service.RequestNameAsync("org.freedesktop.login1", RequestNameOptions.Default);
        Login1ScreenLockProbe probe = new(bus.Address);
        Assert.True(await probe.IsLockedAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5)));
    }

    private sealed class LoginService(bool active, bool locked, bool changed, string type = "wayland", bool remote = false) : IPathMethodHandler
    {
        private int _queries;
        public string Path => "/org/freedesktop/login1";
        public bool HandlesChildPaths => true;

        public ValueTask HandleMethodAsync(MethodContext context)
        {
            if (type == "timeout")
            {
                context.DisposesAsynchronously = true;
                return new ValueTask(DelayReplyAsync(context));
            }

            if (context.Request.MemberAsString == "GetSessionByPID")
            {
                using MessageWriter writer = context.CreateReplyWriter("o");
                writer.WriteObjectPath(changed && ++_queries > 1 ? Path + "/session/two" : Path + "/session/one");
                context.Reply(writer.CreateMessage());
            }
            else
            {
                Reader reader = context.Request.GetBodyReader();
                _ = reader.ReadString();
                string property = reader.ReadString();
                using MessageWriter writer = context.CreateReplyWriter("v");
                writer.WriteVariant(property switch
                {
                    "Type" => VariantValue.String(type),
                    "Remote" => VariantValue.Bool(remote),
                    "Active" => VariantValue.Bool(active),
                    "LockedHint" => VariantValue.Bool(locked),
                    _ => throw new InvalidOperationException()
                });
                context.Reply(writer.CreateMessage());
            }
            return ValueTask.CompletedTask;
        }

        private static async Task DelayReplyAsync(MethodContext context)
        {
            using (context)
            {
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }
    }
}
