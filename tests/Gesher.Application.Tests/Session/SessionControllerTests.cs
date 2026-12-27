using Gesher.Application.Authorization;
using Gesher.Application.Persistence;
using Gesher.Application.Calls;
using Gesher.Application.Contacts;
using Gesher.Application.Enrollment;
using Gesher.Application.Messages;
using Gesher.Application.Notifications;
using Gesher.Application.Ports;
using Gesher.Application.Session;
using Gesher.Core.Authorization;
using Gesher.Core.Contacts;
using Gesher.Core.Devices;
using Gesher.Core.Enrollment;
using Gesher.Core.Messages;
using Gesher.Core.Notifications;
using Gesher.TestSupport;

namespace Gesher.Application.Tests.Session;

public sealed class SessionControllerTests
{
    [Fact]
    public async Task SyncRegisteredConnection_SetsConnected_WhenInventoryMatches()
    {
        string bondKey = "02:00:00:00:00:01";
        DeviceId deviceId = DeviceId.FromBondKey(bondKey);
        Fixture fixture = await Fixture.CreateRegisteredAsync(bondKey);
        fixture.Inventory.Set(new DiscoveredDevice(deviceId, "iPhone", paired: true, connected: true));

        await fixture.Controller.SyncRegisteredConnectionAsync(CancellationToken.None);

        Assert.True(fixture.Session.PhoneConnected);
    }

    [Fact]
    public async Task SyncRegisteredConnection_IgnoresUnmatchedDevices()
    {
        string bondKey = "02:00:00:00:00:01";
        Fixture fixture = await Fixture.CreateRegisteredAsync(bondKey);
        fixture.Inventory.Set(
            new DiscoveredDevice(DeviceId.FromBondKey("02:00:00:00:00:02"), "Other", paired: true, connected: true));

        await fixture.Controller.SyncRegisteredConnectionAsync(CancellationToken.None);

        Assert.False(fixture.Session.PhoneConnected);
    }

    [Fact]
    public async Task Disconnect_ClearsSession_KeepsRegistration()
    {
        Fixture fixture = await Fixture.CreateRegisteredAsync("02:00:00:00:00:01");
        fixture.Session.SetConnected(true);

        bool accepted = await fixture.Controller.DisconnectAsync(CancellationToken.None);

        Assert.True(accepted);
        Assert.False(fixture.Session.PhoneConnected);
        Assert.True(fixture.Session.UserSuspended);
        Assert.Equal(EnrollmentState.Registered, fixture.Enrollment.State);
        Assert.NotNull(fixture.Enrollment.Registration);
    }

    [Fact]
    public async Task EnsureSessionHealth_DoesNotAutoReconnect_WhenUserSuspended()
    {
        string bondKey = "02:00:00:00:00:01";
        DeviceId deviceId = DeviceId.FromBondKey(bondKey);
        Fixture fixture = await Fixture.CreateRegisteredAsync(bondKey);
        fixture.Inventory.Set(new DiscoveredDevice(deviceId, "iPhone", paired: true, connected: true));
        fixture.Session.SetConnected(true);

        Assert.True(await fixture.Controller.DisconnectAsync(CancellationToken.None));
        await fixture.Controller.EnsureSessionHealthAsync(CancellationToken.None);

        Assert.False(fixture.Session.PhoneConnected);
        Assert.True(fixture.Session.UserSuspended);
        Assert.NotNull(fixture.Bonds.LastDisconnected);
        Assert.False(fixture.Bonds.LastTrustedValue);
    }

    [Fact]
    public async Task Reconnect_ClearsSuspend_AndHydratesWhenLinkUp()
    {
        string bondKey = "02:00:00:00:00:01";
        DeviceId deviceId = DeviceId.FromBondKey(bondKey);
        Fixture fixture = await Fixture.CreateRegisteredAsync(bondKey);
        fixture.Inventory.Set(new DiscoveredDevice(deviceId, "iPhone", paired: true, connected: true));
        Assert.True(await fixture.Controller.DisconnectAsync(CancellationToken.None));

        bool accepted = await fixture.Controller.ReconnectAsync(CancellationToken.None);

        Assert.True(accepted);
        Assert.True(fixture.Session.PhoneConnected);
        Assert.False(fixture.Session.UserSuspended);
    }

    [Theory]
    [InlineData("disconnect")]
    [InlineData("forget")]
    [InlineData("quit")]
    public async Task ManualReconnect_IsCancelledByLaterAction(string action)
    {
        Fixture fixture = await Fixture.CreateRegisteredAsync("02:00:00:00:00:01");
        fixture.Bonds.PendingSoftReconnect = new TaskCompletionSource();
        Task<bool> reconnect = fixture.Controller.ReconnectAsync(CancellationToken.None);
        Assert.False(reconnect.IsCompleted);

        await (action switch
        {
            "disconnect" => fixture.Controller.DisconnectAsync(CancellationToken.None),
            "forget" => fixture.Controller.ForgetPhoneAsync(CancellationToken.None),
            _ => fixture.Controller.SetReconnectPausedAsync(true)
        });

        Assert.False(await reconnect.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.False(fixture.Session.PhoneConnected);
    }

    [Fact]
    public async Task EnsureSessionHealth_KeepsWorkingSubscription_AndRestoresBrokenOne()
    {
        string bondKey = "02:00:00:00:00:01";
        RecordingAncsClient ancs = new();
        Fixture fixture = await Fixture.CreateRegisteredAsync(
            bondKey, ancs, new FixedResourceProbe(ResourceKind.Notifications, AuthorizationStatus.Authorized));
        fixture.Inventory.Set(new DiscoveredDevice(DeviceId.FromBondKey(bondKey), "iPhone", paired: true, connected: true));
        fixture.Session.SetConnected(true);
        await ancs.StartAsync(CancellationToken.None);

        // The first check refreshes the permissions. That must not subscribe again.
        await fixture.Controller.EnsureSessionHealthAsync(CancellationToken.None);
        Assert.Equal(1, ancs.StartCount);

        await ancs.StopAsync(CancellationToken.None);
        await fixture.Controller.EnsureSessionHealthAsync(CancellationToken.None);
        Assert.Equal(2, ancs.StartCount);
    }

    [Fact]
    public async Task ClearNotifications_ClearsOnPhone_ButNeverRejectsARingingCall()
    {
        RecordingAncsClient ancs = new();
        Fixture fixture = await Fixture.CreateRegisteredAsync("02:00:00:00:00:01", ancs);
        AncsNotificationService notifications = fixture.Controller.Notifications;
        void Add(uint uid, byte category, string message) => Assert.True(notifications.TryAdd(
            new(uid, category, "test.app", "Ada", message, DateTimeOffset.UtcNow)));
        Add(1, AncsCategories.Other, "one");
        Add(2, AncsCategories.IncomingCall, "Incoming Call");
        Add(3, AncsCategories.Other, "not selected");
        Add(4, AncsCategories.Email, "four");

        await fixture.Controller.ClearNotificationsAsync([1, 2, 4, 99], CancellationToken.None);

        Assert.Equal([(1u, false), (4u, false)], ancs.Actions);
        Assert.Equal([2u, 3u], notifications.Inbox.Snapshot.Select(item => item.Uid));
    }

    [Fact]
    public async Task EnsureSessionHealth_ClearsConnected_WhenInventorySaysDisconnected()
    {
        string bondKey = "02:00:00:00:00:01";
        DeviceId deviceId = DeviceId.FromBondKey(bondKey);
        Fixture fixture = await Fixture.CreateRegisteredAsync(bondKey);
        fixture.Inventory.Set(new DiscoveredDevice(deviceId, "iPhone", paired: true, connected: false));
        fixture.Session.SetConnected(true);

        await fixture.Controller.EnsureSessionHealthAsync(CancellationToken.None);

        Assert.False(fixture.Session.PhoneConnected);
    }

    [Fact]
    public async Task HandleRegisteredLinkDown_CancelsInFlightHydrate()
    {
        string bondKey = "02:00:00:00:00:01";
        SlowAncsClient ancs = new(TimeSpan.FromSeconds(5));
        Fixture fixture = await Fixture.CreateRegisteredAsync(
            bondKey,
            ancs,
            new FixedResourceProbe(ResourceKind.Notifications, AuthorizationStatus.Authorized));
        fixture.Inventory.Set(
            new DiscoveredDevice(DeviceId.FromBondKey(bondKey), "iPhone", paired: true, connected: true));
        ancs.DelayEnabled = true;
        ancs.IsStarted = false;

        await fixture.Controller.HandleRegisteredLinkUpAsync(CancellationToken.None);
        await Task.Delay(50);
        await fixture.Controller.HandleRegisteredLinkDownAsync(CancellationToken.None);
        await Task.Delay(50);

        Assert.False(fixture.Session.PhoneConnected);
        Assert.False(ancs.IsStarted);
        Assert.True(ancs.StopCount >= 1);
    }

    private sealed class Fixture
    {
        private Fixture(
            SessionController controller,
            EnrollmentService enrollment,
            PhoneSessionState session,
            InMemoryDeviceInventory inventory,
            NullBondManager bonds)
        {
            Controller = controller;
            Enrollment = enrollment;
            Session = session;
            Inventory = inventory;
            Bonds = bonds;
        }

        public SessionController Controller { get; }

        public EnrollmentService Enrollment { get; }

        public PhoneSessionState Session { get; }

        public InMemoryDeviceInventory Inventory { get; }

        public NullBondManager Bonds { get; }

        public static Task<Fixture> CreateRegisteredAsync(string bondKey) =>
            CreateRegisteredAsync(bondKey, new NullAncsClient());

        public static Task<Fixture> CreateRegisteredAsync(string bondKey, IAncsClient ancs) =>
            CreateRegisteredAsync(bondKey, ancs, probes: null);

        public static async Task<Fixture> CreateRegisteredAsync(
            string bondKey,
            IAncsClient ancs,
            params IResourceProbe[]? probes)
        {
            ExclusivePhoneRegistry registry = new();
            EnrollmentMachine machine = new(registry);
            FakeClock clock = new(DateTimeOffset.Parse("2026-10-23T12:00:00Z"));
            FakeSessionMaterialFactory materials = new();
            materials.Enqueue(new SessionCode("482916"), new TemporaryAdapterName("Gesher-7K4Q"));
            InMemoryAdapterNaming naming = new("Notebook");
            InMemoryEnrollmentWindow window = new();
            InMemoryPhoneRegistrationStore store = new();
            NullBondManager bonds = new();
            EnrollmentService enrollment = new(machine, registry, naming, window, materials, store, new InMemoryEnrollmentRecoveryStore(), bonds, clock);
            PhoneSessionState session = new();
            InMemoryDeviceInventory inventory = new();
            ResourceAuthorizationService authorization = new(probes ?? []);
            ContactSyncService contacts = new(new FixedPhonebookClient(), new ContactBook());
            MessageSyncService messages = new(new FixedMessageClient(), new MessageInbox());
            AncsNotificationService notifications = new(new NotificationInbox(), new AppCatalog());
            FakeClock callClock = new(DateTimeOffset.Parse("2026-10-23T12:00:00Z"));
            CallEventService calls = new(notifications, contacts, callClock);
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
                ancs,
                new NullCallAudioRouter(),
                clock,
                new FileAppCatalogStore(Path.Combine(Path.GetTempPath(), "gesher-apps-test.json")),
                bonds);

            await enrollment.RequestConnectAsync(CancellationToken.None);
            await enrollment.AcceptConsentAndOpenWindowAsync(CancellationToken.None);
            await enrollment.CompletePairingAsync(DeviceId.FromBondKey(bondKey), "iPhone", CancellationToken.None);
            await enrollment.ConfirmDeviceAsync(CancellationToken.None);
            return new Fixture(controller, enrollment, session, inventory, bonds);
        }
    }
}
