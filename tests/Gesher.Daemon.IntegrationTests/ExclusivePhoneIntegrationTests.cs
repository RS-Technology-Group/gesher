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

        public static async Task<IntegrationFixture> CreateAsync()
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
            MessageSyncService messages = new(new FixedMessageClient(), new MessageInbox());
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
                new FileAppCatalogStore(Path.Combine(Path.GetTempPath(), "gesher-apps-test.json")),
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
