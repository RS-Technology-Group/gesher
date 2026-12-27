using Gesher.Contracts.V1;
using Gesher.Daemon.DBus;
using Gesher.Daemon.Session;
using Tmds.DBus.Protocol;
using Gesher.Application.Authorization;
using Gesher.Application.Persistence;
using Gesher.Application.Calls;
using Gesher.Application.Contacts;
using Gesher.Application.Enrollment;
using Gesher.Application.Messages;
using Gesher.Application.Notifications;
using Gesher.Application.Ports;
using Gesher.Application.Session;
using Gesher.Bluetooth;
using Gesher.Core.Authorization;
using Gesher.Core.Contacts;
using Gesher.Core.Devices;
using Gesher.Core.Enrollment;
using Gesher.Core.Messages;
using Gesher.Core.Notifications;
using Gesher.Daemon.IntegrationTests.FakeBluez;
using Gesher.TestSupport;

namespace Gesher.Daemon.IntegrationTests;

public sealed class ExclusivePhoneIntegrationTests
{
    private const string RegisteredAddress = "02:00:00:00:00:01";
    private const string ForeignAddress = "02:00:00:00:00:02";

    [Fact]
    public async Task RegisteredPhone_Connected_UpdatesSession_ForeignIgnored()
    {
        await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync();
        await fixture.EnrollRegisteredAsync(RegisteredAddress, "iPhone");

        fixture.Bluez.EmitConnected(ForeignAddress, true);
        await Task.Delay(200);
        Assert.False(fixture.Session.PhoneConnected);

        fixture.Bluez.EmitConnected(RegisteredAddress, true);
        await fixture.WaitForAsync(() => fixture.Session.PhoneConnected);

        Assert.True(fixture.Session.PhoneConnected);
        Assert.Equal(EnrollmentState.Registered, fixture.Enrollment.State);
    }

    [Fact]
    public async Task Disconnect_ClearsSession_KeepsRegistration()
    {
        await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync();
        await fixture.EnrollRegisteredAsync(RegisteredAddress, "iPhone");
        fixture.Bluez.EmitConnected(RegisteredAddress, true);
        await fixture.WaitForAsync(() => fixture.Session.PhoneConnected);

        fixture.Controller.Disconnect();

        Assert.False(fixture.Session.PhoneConnected);
        Assert.Equal(EnrollmentState.Registered, fixture.Enrollment.State);
        Assert.NotNull(fixture.Enrollment.Registration);
    }

    [Fact]
    public async Task ForgetPhone_ClearsRegistration_AndRemovesBond()
    {
        await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync();
        await fixture.EnrollRegisteredAsync(RegisteredAddress, "iPhone");

        Assert.True(await fixture.Controller.ForgetPhoneAsync(CancellationToken.None));

        Assert.Equal(EnrollmentState.Idle, fixture.Enrollment.State);
        Assert.Null(await fixture.Store.LoadAsync(CancellationToken.None));
        IReadOnlyList<DiscoveredDevice> devices = await fixture.Inventory.ListAsync(CancellationToken.None);
        Assert.DoesNotContain(devices, device => device.DeviceId.Equals(DeviceId.FromBondKey(RegisteredAddress)));
    }

    [Fact]
    public async Task BurstOfEvents_DoesNotDeadlockQueue()
    {
        await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync();
        await fixture.EnrollRegisteredAsync(RegisteredAddress, "iPhone");

        for (int i = 0; i < 40; i++)
        {
            fixture.Bluez.EmitConnected(RegisteredAddress, i % 2 == 0);
            fixture.Bluez.EmitConnected(ForeignAddress, true);
        }

        fixture.Bluez.EmitConnected(RegisteredAddress, true);
        await fixture.WaitForAsync(() => fixture.Session.PhoneConnected, TimeSpan.FromSeconds(5));
        Assert.True(fixture.Session.PhoneConnected);
    }

    [Fact]
    public async Task Unpaired_ForgetsRegistration()
    {
        await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync();
        await fixture.EnrollRegisteredAsync(RegisteredAddress, "iPhone");
        fixture.Bluez.EmitConnected(RegisteredAddress, true);
        await fixture.WaitForAsync(() => fixture.Session.PhoneConnected);

        fixture.Bluez.EmitPaired(RegisteredAddress, false);
        await fixture.WaitForAsync(() => fixture.Enrollment.State == EnrollmentState.Idle);

        Assert.Equal(EnrollmentState.Idle, fixture.Enrollment.State);
        Assert.False(fixture.Session.PhoneConnected);
    }

    [Fact]
    public async Task SessionBus_SentSmsAppearsInGetMessages()
    {
        await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync(sendResult: true);
        await fixture.EnrollRegisteredAsync(RegisteredAddress, "Test");
        fixture.Session.SetConnected(true);
        SessionController controller = fixture.Controller;
        controller.Contacts.Book.ReplaceAll([new Contact("Test", ["5550100"])]);
        SessionStateMapper mapper = new(controller.Enrollment, controller.SessionState,
            controller.Authorization, controller.Contacts.Book, controller.Messages.Inbox,
            controller.Notifications, new FixedAdapterClassReader(new Gesher.Core.Adapters.AdapterClass(0)));
        await using GesherSessionDBusHost host = new(controller, mapper, fixture.Daemon.Address);
        await host.StartAsync(CancellationToken.None);
        using DBusConnection client = new(fixture.Daemon.Address);
        await client.ConnectAsync();
        MessageBuffer send;
        {
            using MessageWriter writer = client.GetMessageWriter();
            writer.WriteMethodCallHeader(destination: SessionDBusNames.Service, path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface, member: "SendSms", signature: "ss");
            writer.WriteString("555-0100");
            writer.WriteString("Test 🙂");
            send = writer.CreateMessage();
        }

        Assert.True(await client.CallMethodAsync(send,
            static (Message message, object? _) => message.GetBodyReader().ReadBool(), null));
        MessageBuffer read;
        {
            using MessageWriter writer = client.GetMessageWriter();
            writer.WriteMethodCallHeader(destination: SessionDBusNames.Service, path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface, member: "GetMessages");
            read = writer.CreateMessage();
        }

        var item = await client.CallMethodAsync(read, static (Message message, object? _) =>
        {
            Reader reader = message.GetBodyReader();
            ArrayEnd end = reader.ReadArrayStart(DBusType.Struct);
            Assert.True(reader.HasNext(end));
            reader.AlignStruct();
            return new MessageDto
            {
                Handle = reader.ReadString(),
                SenderAddress = reader.ReadString(),
                DisplayName = reader.ReadString(),
                Body = reader.ReadString()
            };
        }, null);
        Assert.True(item.IsOutgoing);
        Assert.Equal("5550100", item.SenderAddress);
        Assert.Equal("Test", item.DisplayName);
        Assert.Equal("Test 🙂", item.Body);
    }

    [Fact]
    public async Task SessionBus_SecondClientCanReadAndClearSyntheticSession()
    {
        await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync();
        SessionController controller = fixture.Controller;
        controller.Contacts.Book.ReplaceAll([new Contact("Test", ["5550100"])]);
        SessionStateMapper mapper = new(controller.Enrollment, controller.SessionState,
            controller.Authorization, controller.Contacts.Book, controller.Messages.Inbox,
            controller.Notifications, new FixedAdapterClassReader(new Gesher.Core.Adapters.AdapterClass(0)));
        await using GesherSessionDBusHost host = new(controller, mapper, fixture.Daemon.Address);
        await host.StartAsync(CancellationToken.None);
        using DBusConnection client = new(fixture.Daemon.Address);
        await client.ConnectAsync();

        MessageBuffer Request(string member)
        {
            using MessageWriter writer = client.GetMessageWriter();
            writer.WriteMethodCallHeader(destination: SessionDBusNames.Service, path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface, member: member);
            return writer.CreateMessage();
        }

        Assert.Equal(1, await client.CallMethodAsync(Request("GetContactCount"),
            static (Message message, object? _) => message.GetBodyReader().ReadInt32(), null));
        await Assert.ThrowsAnyAsync<DBusExceptionBase>(async () =>
            await client.CallMethodAsync(Request("SendSms")));
        Assert.True(await client.CallMethodAsync(Request("ClearMemory"),
            static (Message message, object? _) => message.GetBodyReader().ReadBool(), null));
        Assert.Empty(controller.ContactsSnapshot);
    }

    [Fact]
    public async Task DesktopBanners_PersistIndependentlyAndLeaveInAppEventsIntact()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string path = Path.Combine(root.FullName, "catalog.json");
            await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync(catalogPath: path);
            SessionController session = fixture.Controller;
            using DBusConnection desktop = new(fixture.Daemon.Address);
            await desktop.ConnectAsync();
            FakeDesktop notifications = new();
            desktop.AddMethodHandler(notifications);
            await desktop.RequestNameAsync("org.freedesktop.Notifications", RequestNameOptions.Default);
            await using Gesher.Daemon.Notifications.FreedesktopNotificationPublisher publisher = new(
                session.Notifications, session.Calls, session, new FixedScreenLockProbe(false), fixture.Daemon.Address);
            await publisher.StartAsync(CancellationToken.None);
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(8));

            await session.SetDesktopBannersAsync(true, false, timeout.Token);
            AppCatalog restored = new();
            await new FileAppCatalogStore(path).LoadIntoAsync(restored, timeout.Token);
            Assert.Equal(new DesktopBanners(true, false), restored.Banners);
            session.Calls.NotifyIncoming("Caller");
            Assert.False(notifications.Bodies.Reader.TryRead(out _));
            Assert.True(session.Notifications.TryAdd(new(1, 0, "test.app", "Test", "Visible", DateTimeOffset.UtcNow)));
            Assert.Contains("Visible", (await notifications.Bodies.Reader.ReadAsync(timeout.Token)).Body);
            await session.SetDesktopBannersAsync(false, false, timeout.Token);
            Assert.Equal(123u, await notifications.Closed.Task.WaitAsync(timeout.Token));
            Assert.True(session.Notifications.TryAdd(new(2, 0, "test.app", "Test", "Silent", DateTimeOffset.UtcNow)));
            Assert.Equal(2, session.NotificationCount);
            Assert.False(notifications.Bodies.Reader.TryRead(out _));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ConnectionBanners_DefaultOffAndPersistAcrossLegacyBannerUpdates()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string path = Path.Combine(root.FullName, "catalog.json");
            await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync(catalogPath: path);
            SessionController session = fixture.Controller;
            SessionStateMapper mapper = new(session.Enrollment, session.SessionState,
                session.Authorization, session.Contacts.Book, session.Messages.Inbox,
                session.Notifications, new FixedAdapterClassReader(new Gesher.Core.Adapters.AdapterClass(0)));
            await using GesherSessionDBusHost host = new(session, mapper, fixture.Daemon.Address);
            await host.StartAsync(CancellationToken.None);
            using DBusConnection client = new(fixture.Daemon.Address);
            await client.ConnectAsync();

            Task<bool> CallAsync(string method, params bool[] args)
            {
                using MessageWriter writer = client.GetMessageWriter();
                writer.WriteMethodCallHeader(destination: SessionDBusNames.Service, path: SessionDBusNames.Path,
                    @interface: SessionDBusNames.Interface, member: method, signature: new string('b', args.Length));
                foreach (bool value in args)
                {
                    writer.WriteBool(value);
                }

                return client.CallMethodAsync(writer.CreateMessage(),
                    static (Message message, object? _) => message.GetBodyReader().ReadBool(), null);
            }

            Assert.False(await CallAsync("GetConnectionBanners"));
            Assert.True(await CallAsync("SetConnectionBanners", true));
            Assert.True(await CallAsync("SetDesktopBanners", true, false));
            Assert.True(await CallAsync("GetConnectionBanners"));
            AppCatalog restored = new();
            await new FileAppCatalogStore(path).LoadIntoAsync(restored, CancellationToken.None);
            Assert.Equal(new DesktopBanners(true, false, true), restored.Banners);
            Assert.True(await CallAsync("SetConnectionBanners", false));
            Assert.Equal(new DesktopBanners(true, false), session.Notifications.Apps.Banners);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ConnectionBanners_OnlyStableChangesOpenStatusAndManualActionsStaySilent()
    {
        await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync();
        await fixture.EnrollRegisteredAsync(RegisteredAddress, "Test");
        SessionController session = fixture.Controller;
        fixture.Session.SetConnected(false);
        using DBusConnection desktop = new(fixture.Daemon.Address);
        await desktop.ConnectAsync();
        FakeDesktop banners = new();
        FakeApp app = new();
        desktop.AddMethodHandler(banners);
        desktop.AddMethodHandler(app);
        await desktop.RequestNameAsync("org.freedesktop.Notifications", RequestNameOptions.Default);
        await desktop.RequestNameAsync("org.gnome.ScreenSaver", RequestNameOptions.Default);
        await desktop.RequestNameAsync("dev.gesher.App", RequestNameOptions.Default);
        await using Gesher.Daemon.Notifications.FreedesktopNotificationPublisher publisher = new(
            session.Notifications, session.Calls, session, new FixedScreenLockProbe(false), fixture.Daemon.Address,
            connectionDelay: TimeSpan.FromMilliseconds(50));
        await publisher.StartAsync(CancellationToken.None);
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(8));

        async Task ExpectSilentAsync()
        {
            await Task.Delay(150, timeout.Token);
            Assert.False(banners.Bodies.Reader.TryRead(out _));
        }

        async Task ClickStatusAsync(string title)
        {
            Assert.Equal(title, (await banners.Bodies.Reader.ReadAsync(timeout.Token)).Summary);
            Assert.Equal("default", (await banners.Actions.Reader.ReadAsync(timeout.Token))[0]);
            await Task.Delay(100, timeout.Token);
            FakeDesktop.Click(desktop);
            var (_, code, _) = await app.Opened.Reader.ReadAsync(timeout.Token);
            Assert.Equal((AppActivation.Status, ""), await publisher.ResolveActivationAsync(code));
        }

        fixture.Session.SetConnected(true);
        await ExpectSilentAsync();
        session.Notifications.Apps.Banners = new(false, false, true);
        fixture.Session.SetConnected(false);
        fixture.Session.SetConnected(true);
        await ExpectSilentAsync();
        fixture.Session.SetConnected(false);
        fixture.Session.SetConnected(false);
        await ClickStatusAsync("iPhone disconnected");
        fixture.Session.SetConnected(true);
        await ClickStatusAsync("iPhone connected");
        Assert.True(await session.DisconnectAsync(timeout.Token));
        await ExpectSilentAsync();
        fixture.Session.SetConnected(true);
        Assert.True(await session.ForgetPhoneAsync(timeout.Token));
        await ExpectSilentAsync();

        await fixture.EnrollRegisteredAsync(RegisteredAddress, "Test");
        fixture.Session.SetConnected(true);
        _ = await banners.Bodies.Reader.ReadAsync(timeout.Token);
        FakeDesktop.Lock(desktop);
        await banners.Closed.Task.WaitAsync(timeout.Token);
        FakeDesktop.Click(desktop);
        fixture.Session.SetConnected(false);
        await ExpectSilentAsync();
        Assert.False(app.Opened.Reader.TryRead(out _));
    }

    [Fact]
    public async Task ScreenActivation_ClosesExistingPreviewAndMasksNextOne()
    {
        await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync();
        using DBusConnection desktop = new(fixture.Daemon.Address);
        await desktop.ConnectAsync();
        FakeDesktop notifications = new();
        desktop.AddMethodHandler(notifications);
        await desktop.RequestNameAsync("org.freedesktop.Notifications", RequestNameOptions.Default);
        await desktop.RequestNameAsync("org.gnome.ScreenSaver", RequestNameOptions.Default);
        SessionController session = fixture.Controller;
        await using Gesher.Daemon.Notifications.FreedesktopNotificationPublisher publisher = new(
            session.Notifications, session.Calls, session, new FixedScreenLockProbe(false), fixture.Daemon.Address);
        await publisher.StartAsync(CancellationToken.None);
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(8));
        Assert.False(session.Notifications.Apps.Banners.Apps);
        Assert.True(session.Notifications.Apps.Banners.Calls);
        Assert.True(session.Notifications.TryAdd(new(10, 0, "test.app", "Title", "Silent", DateTimeOffset.UtcNow)));
        Assert.Equal(1, session.NotificationCount);
        Assert.False(notifications.Bodies.Reader.TryRead(out _));
        session.Notifications.Apps.Banners = new(true, true);
        Assert.True(session.Notifications.TryAdd(new(11, 0, "test.app", "Title", "Synthetic", DateTimeOffset.UtcNow)));
        Assert.Contains("Synthetic", (await notifications.Bodies.Reader.ReadAsync(timeout.Token)).ToString());
        FakeDesktop.Lock(desktop);
        Assert.Equal(123u, await notifications.Closed.Task.WaitAsync(timeout.Token));
        Assert.True(session.Notifications.TryAdd(new(12, 0, "test.app", "Title", "Private", DateTimeOffset.UtcNow)));
        var preview = await notifications.Bodies.Reader.ReadAsync(timeout.Token);
        Assert.DoesNotContain("Title", preview.Summary);
        Assert.Equal("New notification", preview.Body);
    }

    [Fact]
    public async Task NotificationClick_OpensMatchingTargetOnceAndNeverActsOnCalls()
    {
        await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync();
        await fixture.EnrollRegisteredAsync(RegisteredAddress, "iPhone");
        SessionController session = fixture.Controller;
        fixture.Session.SetConnected(true);
        session.Notifications.Apps.Banners = new(true, true);
        ExclusivePhoneRegistry registry = new();
        Assert.True(registry.TryRegister(DeviceId.FromBondKey(RegisteredAddress), "iPhone"));
        _ = new AncsMessageBridge(session.Notifications, session.Messages, registry);
        using DBusConnection desktop = new(fixture.Daemon.Address);
        await desktop.ConnectAsync();
        FakeDesktop banners = new();
        FakeApp app = new();
        desktop.AddMethodHandler(banners);
        desktop.AddMethodHandler(app);
        await desktop.RequestNameAsync("org.freedesktop.Notifications", RequestNameOptions.Default);
        await desktop.RequestNameAsync("org.gnome.ScreenSaver", RequestNameOptions.Default);
        await desktop.RequestNameAsync("dev.gesher.App", RequestNameOptions.Default);
        await using Gesher.Daemon.Notifications.FreedesktopNotificationPublisher publisher = new(
            session.Notifications, session.Calls, session, new FixedScreenLockProbe(false), fixture.Daemon.Address);
        await publisher.StartAsync(CancellationToken.None);
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(8));

        async Task<string> ClickAsync()
        {
            Assert.Equal("default", (await banners.Actions.Reader.ReadAsync(timeout.Token))[0]);
            await Task.Delay(100, timeout.Token);
            FakeDesktop.Click(desktop);
            (string action, string code, string token) = await app.Opened.Reader.ReadAsync(timeout.Token);
            Assert.Equal(("open-target", "synthetic-window-token"), (action, token));
            Assert.Matches("^[0-9A-F]{32}$", code);
            return code;
        }

        // Notifications already on the phone are listed without a banner.
        Assert.True(session.Notifications.TryAdd(
            new(90, 0, "test.app", "Synthetic", "Old", DateTimeOffset.UtcNow, preExisting: true)));
        await Task.Delay(200, timeout.Token);
        Assert.False(banners.Bodies.Reader.TryRead(out _));
        Assert.Equal(1, session.Notifications.Inbox.Count);

        // SMS opens its conversation. A code works once.
        Assert.True(session.Notifications.TryAdd(
            new(1, 0, "com.apple.MobileSMS", "Synthetic", "Hello", DateTimeOffset.UtcNow)));
        string sms = await ClickAsync();
        Assert.Equal(("message", "ancs:1"), await publisher.ResolveActivationAsync(sms));
        Assert.Equal(("status", ""), await publisher.ResolveActivationAsync(sms));

        // Other apps, including WhatsApp, open Notifications.
        Assert.True(session.Notifications.TryAdd(
            new(2, 0, "net.whatsapp.WhatsApp", "Synthetic", "Hello", DateTimeOffset.UtcNow)));
        Assert.Equal(("notification", "2"), await publisher.ResolveActivationAsync(await ClickAsync()));

        // A removed item, and an identifier reused after a reconnect, open Status.
        Assert.True(session.Notifications.TryAdd(new(3, 0, "test.app", "A", "Old", DateTimeOffset.UtcNow)));
        string removed = await ClickAsync();
        session.Notifications.Remove(3);
        Assert.Equal(("status", ""), await publisher.ResolveActivationAsync(removed));
        Assert.True(session.Notifications.TryAdd(new(4, 0, "test.app", "A", "Before", DateTimeOffset.UtcNow)));
        string stale = await ClickAsync();
        fixture.Session.SetConnected(false);
        fixture.Session.SetConnected(true);
        Assert.Equal(("status", ""), await publisher.ResolveActivationAsync(stale));

        // Clicking the body of a call shows the call and does not answer or reject it.
        session.Calls.NotifyIncoming("Synthetic caller");
        string call = await ClickAsync();
        Assert.Equal(Gesher.Core.Calls.CallPhase.Ringing, session.CurrentCall.Phase);
        Assert.Equal(("call", ""), await publisher.ResolveActivationAsync(call));

        // The same code must not open the next call.
        session.Calls.NotifyHangup();
        session.Calls.NotifyIncoming("First");
        string first = await ClickAsync();
        session.Calls.NotifyHangup();
        session.Calls.NotifyIncoming("Second");
        Assert.Equal(("status", ""), await publisher.ResolveActivationAsync(first));
        _ = await ClickAsync();
        session.Calls.NotifyHangup();

        // Turning banners off after the click opens nothing.
        Assert.True(session.Notifications.TryAdd(new(5, 0, "test.app", "A", "Muted", DateTimeOffset.UtcNow)));
        string disabled = await ClickAsync();
        session.Notifications.Apps.Banners = new(false, true);
        Assert.Equal(("", ""), await publisher.ResolveActivationAsync(disabled));
        session.Notifications.Apps.Banners = new(true, true);

        // Locking cancels pending clicks, and a masked banner has no click target.
        Assert.True(session.Notifications.TryAdd(new(6, 0, "test.app", "A", "Private", DateTimeOffset.UtcNow)));
        string locked = await ClickAsync();
        FakeDesktop.Lock(desktop);
        await Task.Delay(100, timeout.Token);
        Assert.Equal(("", ""), await publisher.ResolveActivationAsync(locked));
        Assert.True(session.Notifications.TryAdd(new(7, 0, "test.app", "A", "Private", DateTimeOffset.UtcNow)));
        Assert.Empty(await banners.Actions.Reader.ReadAsync(timeout.Token));
        FakeDesktop.Click(desktop);
        await Task.Delay(100, timeout.Token);
        Assert.False(app.Opened.Reader.TryRead(out _));
    }

    [Fact]
    public async Task RemovedOnPhone_ClosesBannerOnlyAfterAllItsNotificationsAreGone()
    {
        await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync();
        SessionController session = fixture.Controller;
        fixture.Session.SetConnected(true);
        session.Notifications.Apps.Banners = new(true, true);
        using DBusConnection desktop = new(fixture.Daemon.Address);
        await desktop.ConnectAsync();
        FakeDesktop banners = new();
        desktop.AddMethodHandler(banners);
        await desktop.RequestNameAsync("org.freedesktop.Notifications", RequestNameOptions.Default);
        await using Gesher.Daemon.Notifications.FreedesktopNotificationPublisher publisher = new(
            session.Notifications, session.Calls, session, new FixedScreenLockProbe(false), fixture.Daemon.Address);
        await publisher.StartAsync(CancellationToken.None);
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(8));

        async Task ShowAsync(uint uid, byte category = 0, string app = "test.app")
        {
            Assert.True(session.Notifications.TryAdd(
                new(uid, category, app, "Synthetic", $"Item {uid}", DateTimeOffset.UtcNow)));
            _ = await banners.Bodies.Reader.ReadAsync(timeout.Token);
            await Task.Delay(100, timeout.Token);
        }

        async Task AssertStaysOpenAsync()
        {
            await Task.Delay(200, timeout.Token);
            Assert.False(banners.ClosedIds.Reader.TryRead(out _));
        }

        // Two notifications share one banner.
        await ShowAsync(1);
        await ShowAsync(2);
        session.Notifications.Remove(2);
        await AssertStaysOpenAsync();
        session.Notifications.Remove(1);
        Assert.Equal(123u, await banners.ClosedIds.Reader.ReadAsync(timeout.Token));

        // The next banner starts a new count.
        Assert.True(session.Notifications.TryAdd(new(3, 0, "test.app", "Synthetic", "Item 3", DateTimeOffset.UtcNow)));
        Assert.DoesNotContain("new", (await banners.Bodies.Reader.ReadAsync(timeout.Token)).Summary);
        await Task.Delay(100, timeout.Token);

        // Losing the connection keeps the banner, even if its identifier is used again.
        fixture.Session.SetConnected(false);
        session.Notifications.Clear();
        fixture.Session.SetConnected(true);
        Assert.True(session.Notifications.TryAdd(
            new(3, 0, "other.app", "Synthetic", "Other", DateTimeOffset.UtcNow, preExisting: true)));
        session.Notifications.Remove(3);
        await AssertStaysOpenAsync();

        // A missed call closes too.
        await ShowAsync(4, AncsCategories.MissedCall, AncsCategories.MobilePhoneAppId);
        session.Notifications.Remove(4);
        Assert.Equal(123u, await banners.ClosedIds.Reader.ReadAsync(timeout.Token));

        // Removed before the desktop finished showing it.
        Assert.True(session.Notifications.TryAdd(new(5, 0, "fast.app", "Synthetic", "Fast", DateTimeOffset.UtcNow)));
        session.Notifications.Remove(5);
        Assert.Equal(123u, await banners.ClosedIds.Reader.ReadAsync(timeout.Token));
    }

    [Fact]
    public async Task AppPreferences_ChangeBannersAndSurviveRestart()
    {
        string folder = Directory.CreateTempSubdirectory("gesher-apps-").FullName;
        try
        {
            string path = Path.Combine(folder, "apps.json");
            await using IntegrationFixture fixture = await IntegrationFixture.CreateAsync(catalogPath: path);
            SessionController session = fixture.Controller;
            session.Notifications.Apps.Banners = new(true, true);
            using DBusConnection desktop = new(fixture.Daemon.Address);
            await desktop.ConnectAsync();
            FakeDesktop banners = new();
            desktop.AddMethodHandler(banners);
            await desktop.RequestNameAsync("org.freedesktop.Notifications", RequestNameOptions.Default);

            Directory.CreateDirectory(Path.Combine(folder, "icons/hicolor/scalable/apps"));
            await File.WriteAllBytesAsync(Path.Combine(folder, "icons/hicolor/scalable/apps/whatsapp.svg"), [1]);
            Gesher.Daemon.Notifications.AppIconResolver icons = new([folder]);
            await using Gesher.Daemon.Notifications.FreedesktopNotificationPublisher publisher = new(
                session.Notifications, session.Calls, session, new FixedScreenLockProbe(false),
                fixture.Daemon.Address, icons);
            await publisher.StartAsync(CancellationToken.None);
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(8));
            uint uid = 0;

            async Task<((string App, string Icon) Header, (string Summary, string Body) Text)> ShowAsync(string app, byte category = 0)
            {
                Assert.True(session.Notifications.TryAdd(
                    new(++uid, category, app, "Ada", $"Secret {uid}", DateTimeOffset.UtcNow)));
                var result = (await banners.Headers.Reader.ReadAsync(timeout.Token),
                    await banners.Bodies.Reader.ReadAsync(timeout.Token));
                await Task.Delay(100, timeout.Token);
                return result;
            }

            Task<bool> SetAsync(string app, AppPreferences preferences) =>
                session.SetNotificationAppPreferencesAsync(app, preferences, timeout.Token);

            // The icon of the Linux app, one for the category, then Gesher's own.
            Assert.Equal((("WhatsApp · Gesher", "whatsapp"), ("Ada", "Secret 1")), await ShowAsync("net.whatsapp.WhatsApp"));
            Assert.Equal("mail-unread-symbolic", (await ShowAsync("a.mail", AncsCategories.Email)).Header.Icon);
            Assert.Equal(("unknown · Gesher", "gesher"), (await ShowAsync("some.unknown")).Header);

            // Two apps with the same name stay separate.
            Assert.True(await SetAsync("net.whatsapp.WhatsApp", new(Name: "Same")));
            Assert.Equal(123u, await banners.ClosedIds.Reader.ReadAsync(timeout.Token));
            Assert.True(await SetAsync("some.unknown", new(Name: "Same")));
            var first = await ShowAsync("net.whatsapp.WhatsApp");
            Assert.Equal((("Same · Gesher", "whatsapp"), "Ada"), (first.Header, first.Text.Summary));
            var second = await ShowAsync("some.unknown");
            Assert.Equal((("Same · Gesher", "gesher"), "Ada"), (second.Header, second.Text.Summary));

            // Without preview the text stays out of the desktop.
            Assert.True(await SetAsync("some.unknown", new(ShowPreview: false)));
            Assert.Equal(("unknown", "New notification"), (await ShowAsync("some.unknown")).Text);

            // Without banners it is still listed.
            Assert.True(await SetAsync("some.unknown", new(ShowBanners: false)));
            int listed = session.Notifications.Inbox.Count;
            Assert.True(session.Notifications.TryAdd(new(++uid, 0, "some.unknown", "Ada", "Quiet", DateTimeOffset.UtcNow)));
            Assert.Equal(listed + 1, session.Notifications.Inbox.Count);
            await session.SetNotificationAppBlockedAsync("a.mail", true, timeout.Token);
            Assert.False(session.Notifications.TryAdd(new(++uid, 6, "a.mail", "Ada", "Muted", DateTimeOffset.UtcNow)));
            await Task.Delay(200, timeout.Token);
            Assert.False(banners.Bodies.Reader.TryRead(out _));

            Assert.Equal("chat-message-new-symbolic", new Gesher.Daemon.Notifications.AppIconResolver([]).Resolve(
                session.Notifications.Apps, "net.whatsapp.WhatsApp"));

            AppCatalog restored = new();
            await new FileAppCatalogStore(path).LoadIntoAsync(restored, timeout.Token);
            Assert.Equal(new AppPreferences(Name: "Same"), restored.GetPreferences("net.whatsapp.WhatsApp"));
            Assert.False(restored.GetPreferences("some.unknown").ShowBanners);
            Assert.True(restored.IsBlocked("a.mail"));
            Assert.DoesNotContain("Secret", await File.ReadAllTextAsync(path));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private sealed class IntegrationFixture : IAsyncDisposable
    {
        private readonly CancellationTokenSource _cts;
        private readonly Task _worker;

        private IntegrationFixture(
            PrivateDBusDaemon daemon,
            FakeBluezService bluez,
            BluezSystemConnection connection,
            EnrollmentService enrollment,
            PhoneSessionState session,
            SessionController controller,
            InMemoryPhoneRegistrationStore store,
            BluezDeviceInventory inventory,
            BluezDeviceEventWatcher watcher,
            CancellationTokenSource cts,
            Task worker)
        {
            Daemon = daemon;
            Bluez = bluez;
            Connection = connection;
            Enrollment = enrollment;
            Session = session;
            Controller = controller;
            Store = store;
            Inventory = inventory;
            Watcher = watcher;
            _cts = cts;
            _worker = worker;
        }

        public PrivateDBusDaemon Daemon { get; }

        public FakeBluezService Bluez { get; }

        public BluezSystemConnection Connection { get; }

        public EnrollmentService Enrollment { get; }

        public PhoneSessionState Session { get; }

        public SessionController Controller { get; }

        public InMemoryPhoneRegistrationStore Store { get; }

        public BluezDeviceInventory Inventory { get; }

        public BluezDeviceEventWatcher Watcher { get; }

        public static async Task<IntegrationFixture> CreateAsync(bool sendResult = false, string? catalogPath = null)
        {
            PrivateDBusDaemon daemon = await PrivateDBusDaemon.StartAsync(CancellationToken.None);
            FakeBluezService bluez = new(daemon.Address);
            await bluez.StartAsync(CancellationToken.None);
            bluez.AddOrUpdateDevice(RegisteredAddress, "iPhone", paired: true, connected: false);
            bluez.AddOrUpdateDevice(ForeignAddress, "Other", paired: true, connected: false);

            BluezSystemConnection connection = new(daemon.Address);
            await connection.ConnectAsync();

            ExclusivePhoneRegistry registry = new();
            EnrollmentMachine machine = new(registry);
            FakeClock clock = new(DateTimeOffset.Parse("2026-10-23T12:00:00Z"));
            FakeSessionMaterialFactory materials = new();
            materials.Enqueue(new SessionCode("482916"), new TemporaryAdapterName("Gesher-7K4Q"));
            materials.Enqueue(new SessionCode("571824"), new TemporaryAdapterName("Gesher-8A2B"));
            BluezAdapterNaming naming = new(connection);
            BluezPairingAgent pairingAgent = new(connection);
            BluezEnrollmentWindow window = new(connection, pairingAgent);
            InMemoryPhoneRegistrationStore store = new();
            InMemoryEnrollmentRecoveryStore recovery = new();
            BluezBondManager bonds = new(connection);
            BluezDeviceInventory inventory = new(connection);
            EnrollmentService enrollment = new(
                machine,
                registry,
                naming,
                window,
                materials,
                store,
                recovery,
                bonds,
                clock);
            PhoneSessionState session = new();
            ResourceAuthorizationService authorization = new(
            [
                new FixedResourceProbe(ResourceKind.Contacts, AuthorizationStatus.NeedsAuthorization),
                new FixedResourceProbe(ResourceKind.Messages, AuthorizationStatus.NeedsAuthorization),
                new FixedResourceProbe(ResourceKind.Notifications, AuthorizationStatus.Unavailable)
            ]);
            ContactSyncService contacts = new(new FixedPhonebookClient(), new ContactBook());
            MessageSyncService messages = new(new FixedMessageClient { SendResult = sendResult }, new MessageInbox());
            AncsNotificationService notifications = new(new NotificationInbox(), new AppCatalog());
            CallEventService calls = new(notifications, contacts, clock);
            SessionController controller = new(
                enrollment,
                session,
                registry,
                inventory,
                authorization,
                contacts,
                messages,
                notifications,
                calls,
                new NullAncsClient(),
                new NullCallAudioRouter(),
                clock,
                new FileAppCatalogStore(catalogPath ?? Path.Combine(Path.GetTempPath(), "gesher-apps-test.json")),
                new NullBondManager());
            DeviceEventQueue queue = new();
            DeviceEventProcessor processor = new(registry, enrollment, controller);
            BluezDeviceEventWatcher watcher = new(connection, queue, clock);
            await watcher.StartAsync(CancellationToken.None);

            CancellationTokenSource cts = new();
            Task worker = Task.Run(async () =>
            {
                while (!cts.Token.IsCancellationRequested)
                {
                    try
                    {
                        DeviceEvent deviceEvent = await queue.DequeueAsync(cts.Token);
                        await processor.ProcessAsync(deviceEvent, cts.Token);
                    }
                    catch (OperationCanceledException) when (cts.Token.IsCancellationRequested)
                    {
                        break;
                    }
                }
            }, cts.Token);

            return new IntegrationFixture(
                daemon,
                bluez,
                connection,
                enrollment,
                session,
                controller,
                store,
                inventory,
                watcher,
                cts,
                worker);
        }

        public async Task EnrollRegisteredAsync(string address, string displayName)
        {
            await Enrollment.RequestConnectAsync(CancellationToken.None);
            await Enrollment.AcceptConsentAndOpenWindowAsync(CancellationToken.None);
            await Enrollment.CompletePairingAsync(DeviceId.FromBondKey(address), displayName, CancellationToken.None);
            await Enrollment.ConfirmDeviceAsync(CancellationToken.None);
        }

        public async Task WaitForAsync(Func<bool> condition, TimeSpan? timeout = null)
        {
            TimeSpan limit = timeout ?? TimeSpan.FromSeconds(3);
            DateTimeOffset deadline = DateTimeOffset.UtcNow.Add(limit);
            while (DateTimeOffset.UtcNow < deadline)
            {
                if (condition())
                {
                    return;
                }

                await Task.Delay(50);
            }

            Assert.Fail($"Condition not met within {limit.TotalSeconds:0.#}s.");
        }

        public async ValueTask DisposeAsync()
        {
            await _cts.CancelAsync();
            try
            {
                await _worker.WaitAsync(TimeSpan.FromSeconds(2));
            }
            catch
            {
            }

            await Watcher.DisposeAsync();
            await Connection.DisposeAsync();
            await Bluez.DisposeAsync();
            await Daemon.DisposeAsync();
            _cts.Dispose();
        }
    }
}
