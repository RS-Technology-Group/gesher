using System.Collections.Concurrent;
using System.Globalization;
using Gesher.App.Localization;
using Gesher.App.Startup;
using Gesher.App.Tray;
using Gesher.Contracts.V1;
using Gesher.Daemon.IntegrationTests.FakeBluez;
using Tmds.DBus.Protocol;

namespace Gesher.App.Tests.Tray;

public sealed class TrayTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public TrayTests() => UiText.UseEnglish();

    [Fact]
    public void Catalogs_HaveTheSameKeys() =>
        Assert.Equal(Catalogs.English.Keys.Order(), Catalogs.Portuguese.Keys.Order());

    [Theory]
    [InlineData("en", true, "Connected|Open Gesher|Disconnect|Settings|Quit Gesher")]
    [InlineData("en", false, "Disconnected|Open Gesher|Connect|Settings|Quit Gesher")]
    [InlineData("pt-BR", true, "Conectado|Abrir Gesher|Desconectar|Configurações|Sair do Gesher")]
    [InlineData("pt-BR", false, "Desconectado|Abrir Gesher|Conectar|Configurações|Sair do Gesher")]
    public void Menu_FollowsStateAndLanguageWithoutPhoneName(string culture, bool connected, string expected)
    {
        try
        {
            UiText.UseCulture(CultureInfo.GetCultureInfo(culture));
            IEnumerable<string> labels = TrayMenu.Build(State(connected))
                .Where(item => !item.IsSeparator).Select(item => item.Label);
            Assert.Equal(expected, string.Join('|', labels));
        }
        finally
        {
            UiText.UseEnglish();
        }
    }

    [Fact]
    public async Task Tray_ServesMenuAndDoesNotRepeatUnchangedState()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        await using PrivateDBusDaemon bus = await PrivateDBusDaemon.StartAsync(CancellationToken.None);
        await using StatusNotifierTray tray = new(bus.Address);
        ConcurrentQueue<TrayCommand> commands = new();
        tray.CommandRequested += commands.Enqueue;

        await tray.StartAsync(CancellationToken.None);
        Assert.False(tray.IsAvailable);

        // The tray host appears later, as it can at login, and then restarts.
        FakeWatcher first = await FakeWatcher.StartAsync(bus.Address);
        await WaitForAsync(() => tray.IsAvailable);
        Assert.Equal(1, first.Registrations);
        first.Dispose();
        await WaitForAsync(() => !tray.IsAvailable);
        using FakeWatcher host = await FakeWatcher.StartAsync(bus.Address);
        await WaitForAsync(() => tray.IsAvailable);
        Assert.Equal(1, host.Registrations);

        string service = $"org.freedesktop.StatusNotifierItem-{Environment.ProcessId}-1";
        Assert.Equal(service, host.RegisteredService);
        int layoutUpdates = 0;
        int titleUpdates = 0;
        using IDisposable layout = await host.WatchAsync("/MenuBar", "LayoutUpdated", () => layoutUpdates++);
        using IDisposable title = await host.WatchAsync("/StatusNotifierItem", "NewTitle", () => titleUpdates++);
        for (int i = 0; i < 20; i++)
        {
            tray.UpdateState(State(connected: true));
        }

        tray.UpdateState(State(connected: false));
        await WaitForAsync(() => layoutUpdates == 2 && titleUpdates == 2);
        Assert.Equal(1, host.Registrations);

        VariantValue menuPath = await host.CallAsync(service, "/StatusNotifierItem", "org.freedesktop.DBus.Properties",
            "Get", "ss", static (ref MessageWriter writer) =>
            {
                writer.WriteString("org.kde.StatusNotifierItem");
                writer.WriteString("Menu");
            }, static (Message message, object? _) => message.GetBodyReader().ReadVariantValue());
        Assert.Equal("/MenuBar", menuPath.GetObjectPathAsString());

        List<string> labels = await host.CallAsync(service, "/MenuBar", "com.canonical.dbusmenu", "GetLayout", "iias",
            static (ref MessageWriter writer) =>
            {
                writer.WriteInt32(0);
                writer.WriteInt32(-1);
                writer.WriteArray(Array.Empty<string>());
            }, static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                Assert.Equal("u(ia{sv}av)", message.SignatureAsString);
                _ = reader.ReadUInt32();
                reader.AlignStruct();
                Assert.Equal(0, reader.ReadInt32());
                Assert.Equal("submenu", reader.ReadDictionaryOfStringToVariantValue()["children-display"].GetString());
                List<string> result = [];
                foreach (VariantValue child in reader.ReadArrayOfVariantValue())
                {
                    Dictionary<string, VariantValue> item = child.GetItem(1).GetDictionary<string, VariantValue>();
                    result.Add(item.TryGetValue("label", out VariantValue label) ? label.GetString() : "-");
                }

                return result;
            });
        Assert.Equal(["Disconnected", "-", "Open Gesher", "Connect", "Settings", "-", "Quit Gesher"], labels);

        foreach ((int id, string kind) in new[] { (1, "clicked"), (3, "hovered"), (3, "clicked"), (4, "clicked"), (5, "clicked"), (7, "clicked"), (99, "clicked") })
        {
            _ = await host.CallAsync(service, "/MenuBar", "com.canonical.dbusmenu", "Event", "isvu",
                (ref MessageWriter writer) =>
                {
                    writer.WriteInt32(id);
                    writer.WriteString(kind);
                    writer.WriteVariantInt32(0);
                    writer.WriteUInt32(0);
                }, static (Message _, object? _) => true);
        }

        Assert.Equal([TrayCommand.Open, TrayCommand.TogglePhone, TrayCommand.Settings, TrayCommand.Quit], commands);
    }

    [Fact]
    public async Task Autostart_ReadsAndChangesRealUnitState()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        await using PrivateDBusDaemon bus = await PrivateDBusDaemon.StartAsync(CancellationToken.None);
        using FakeSystemd systemd = await FakeSystemd.StartAsync(bus.Address);
        await using AutostartService autostart = new(bus.Address);

        Assert.Equal(AutostartState.Off, await autostart.GetAsync());
        await autostart.SetAsync(true);
        Assert.Equal(AutostartState.On, await autostart.GetAsync());
        Assert.Equal(["gesher-app.service", "gesher.service"], systemd.Enabled.Order());

        systemd.Enabled.Remove("gesher-app.service");
        Assert.Equal(AutostartState.DaemonOnly, await autostart.GetAsync());

        systemd.Fail = true;
        await Assert.ThrowsAnyAsync<Exception>(() => autostart.SetAsync(true));
        systemd.Fail = false;
        await autostart.SetAsync(false);
        Assert.Equal(AutostartState.Off, await autostart.GetAsync());
        Assert.Equal(2, systemd.Reloads);
    }

    private static SessionStateDto State(bool connected) =>
        new()
        {
            EnrollmentState = "Registered",
            RegisteredDisplayName = "Synthetic private name",
            PhoneConnected = connected
        };

    private static async Task WaitForAsync(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow + Timeout;
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "Condition not reached.");
            await Task.Delay(10);
        }
    }
}
