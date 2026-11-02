using Gesher.Application.Authorization;
using Gesher.Application.Persistence;
using Gesher.Application.Calls;
using Gesher.Application.Contacts;
using Gesher.Application.Enrollment;
using Gesher.Application.Messages;
using Gesher.Application.Notifications;
using Gesher.Application.Session;
using Gesher.Core.Contacts;
using Gesher.Core.Devices;
using Gesher.Core.Enrollment;
using Gesher.Core.Messages;
using Gesher.Core.Notifications;
using Gesher.TestSupport;

namespace Gesher.Application.Tests.Security;

public sealed class SecurityAttackRegressionTests
{
    [Fact]
    public async Task UnregisteredPhone_CannotMarkSessionConnected()
    {
        AttackFixture fixture = await AttackFixture.CreateRegisteredAsync();
        DeviceEvent foreign = new(
            DeviceEventKind.Connected,
            "02:00:00:00:00:02",
            "AttackerPhone",
            DateTimeOffset.Parse("2026-10-24T12:00:00Z"));

        await fixture.Processor.ProcessAsync(foreign, CancellationToken.None);

        Assert.False(fixture.Session.PhoneConnected);
        Assert.Equal(EnrollmentState.Registered, fixture.Enrollment.State);
        Assert.Equal(0, fixture.Controller.ContactCount);
        Assert.Equal(0, fixture.Controller.NotificationCount);
    }

    [Fact]
    public async Task PairingOutsideEnrollmentWindow_IsRejected()
    {
        AttackFixture fixture = AttackFixture.CreateIdle();
        DeviceId attacker = DeviceId.FromBondKey("02:00:00:00:00:03");

        Assert.False(await fixture.Enrollment.CompletePairingAsync(attacker, "Clone", CancellationToken.None));
        Assert.Equal(EnrollmentState.Idle, fixture.Enrollment.State);
        Assert.Null(await fixture.Store.LoadAsync(CancellationToken.None));
        Assert.False(fixture.Registry.Accepts(attacker));
    }

    [Fact]
    public async Task CancelEnrollment_RestoresAdapterName_AndLeavesNoRegistration()
    {
        AttackFixture fixture = AttackFixture.CreateIdle();
        Assert.True(await fixture.Enrollment.RequestConnectAsync(CancellationToken.None));
        Assert.True(await fixture.Enrollment.AcceptConsentAndOpenWindowAsync(CancellationToken.None));
        Assert.Equal("Gesher-7K4Q", fixture.Naming.Alias);

        Assert.True(await fixture.Enrollment.CancelAsync(CancellationToken.None));

        Assert.Equal(EnrollmentState.Idle, fixture.Enrollment.State);
        Assert.Equal("Notebook", fixture.Naming.Alias);
        Assert.False(fixture.Window.IsOpen);
        Assert.Null(await fixture.Store.LoadAsync(CancellationToken.None));
    }

    [Fact]
    public async Task NameCloneWithoutConfirm_DoesNotRegisterDevice()
    {
        AttackFixture fixture = AttackFixture.CreateIdle();
        await fixture.Enrollment.RequestConnectAsync(CancellationToken.None);
        await fixture.Enrollment.AcceptConsentAndOpenWindowAsync(CancellationToken.None);
        DeviceId clone = DeviceId.FromBondKey("02:00:00:00:00:04");

        Assert.True(await fixture.Enrollment.CompletePairingAsync(clone, "Gesher-7K4Q", CancellationToken.None));
        Assert.Equal(EnrollmentState.AwaitingConfirmation, fixture.Enrollment.State);
        Assert.False(fixture.Registry.Accepts(clone));
        Assert.Null(await fixture.Store.LoadAsync(CancellationToken.None));
        Assert.Equal("Gesher-7K4Q", fixture.Naming.Alias);
    }

    [Fact]
    public async Task ExpireWindow_RestoresAlias_AndBlocksLatePairing()
    {
        AttackFixture fixture = AttackFixture.CreateIdle();
        await fixture.Enrollment.RequestConnectAsync(CancellationToken.None);
        await fixture.Enrollment.AcceptConsentAndOpenWindowAsync(CancellationToken.None);
        fixture.Clock.Advance(TimeSpan.FromSeconds(121));

        Assert.True(await fixture.Enrollment.ExpireIfDueAsync(CancellationToken.None));
        Assert.Equal("Notebook", fixture.Naming.Alias);

        DeviceId late = DeviceId.FromBondKey("02:00:00:00:00:05");
        Assert.False(await fixture.Enrollment.CompletePairingAsync(late, "Late", CancellationToken.None));
        Assert.False(fixture.Registry.Accepts(late));
    }

    [Fact]
    public async Task Disconnect_KeepsRegistration_ClearsSessionMemory()
    {
        AttackFixture fixture = await AttackFixture.CreateRegisteredAsync();
        fixture.Session.SetConnected(true);
        fixture.Contacts.Book.ReplaceAll([new Contact("Ada", ["+15551212"])]);
        Assert.True(fixture.Notifications.TryAdd(new AncsNotification(
            1,
            0,
            "com.example",
            "Title",
            "Body",
            DateTimeOffset.Parse("2026-10-24T12:00:00Z"))));
        Assert.Equal(1, fixture.Controller.ContactCount);
        Assert.Equal(1, fixture.Controller.NotificationCount);

        Assert.True(await fixture.Controller.DisconnectAsync(CancellationToken.None));

        Assert.Equal(EnrollmentState.Registered, fixture.Enrollment.State);
        Assert.NotNull(fixture.Enrollment.Registration);
        Assert.False(fixture.Session.PhoneConnected);
        Assert.Equal(0, fixture.Controller.ContactCount);
        Assert.Equal(0, fixture.Controller.NotificationCount);
    }

    [Fact]
    public async Task ForgetPhone_ClearsRegistration_RequiresNewEnrollment()
    {
        AttackFixture fixture = await AttackFixture.CreateRegisteredAsync();
        DeviceId previous = fixture.Enrollment.Registration!.DeviceId;

        Assert.True(await fixture.Controller.ForgetPhoneAsync(CancellationToken.None));

        Assert.Equal(EnrollmentState.Idle, fixture.Enrollment.State);
        Assert.Null(await fixture.Store.LoadAsync(CancellationToken.None));
        Assert.False(fixture.Registry.Accepts(previous));
        Assert.True(await fixture.Enrollment.RequestConnectAsync(CancellationToken.None));
    }

    private sealed class AttackFixture
    {
        private AttackFixture(
            SessionController controller,
            DeviceEventProcessor processor,
            EnrollmentService enrollment,
            PhoneSessionState session,
            ExclusivePhoneRegistry registry,
            InMemoryAdapterNaming naming,
            InMemoryEnrollmentWindow window,
            InMemoryPhoneRegistrationStore store,
            FakeClock clock,
            ContactSyncService contacts,
            AncsNotificationService notifications)
        {
            Controller = controller;
            Processor = processor;
            Enrollment = enrollment;
            Session = session;
            Registry = registry;
            Naming = naming;
            Window = window;
            Store = store;
            Clock = clock;
            Contacts = contacts;
            Notifications = notifications;
        }

        public SessionController Controller { get; }
        public DeviceEventProcessor Processor { get; }
        public EnrollmentService Enrollment { get; }
        public PhoneSessionState Session { get; }
        public ExclusivePhoneRegistry Registry { get; }
        public InMemoryAdapterNaming Naming { get; }
        public InMemoryEnrollmentWindow Window { get; }
        public InMemoryPhoneRegistrationStore Store { get; }
        public FakeClock Clock { get; }
        public ContactSyncService Contacts { get; }
        public AncsNotificationService Notifications { get; }

        public static AttackFixture CreateIdle()
        {
            ExclusivePhoneRegistry registry = new();
            EnrollmentMachine machine = new(registry);
            FakeClock clock = new(DateTimeOffset.Parse("2026-10-24T12:00:00Z"));
            FakeSessionMaterialFactory materials = new();
            materials.Enqueue(new SessionCode("482916"), new TemporaryAdapterName("Gesher-7K4Q"));
            InMemoryAdapterNaming naming = new("Notebook");
            InMemoryEnrollmentWindow window = new();
            InMemoryPhoneRegistrationStore store = new();
            EnrollmentService enrollment = new(
                machine,
                registry,
                naming,
                window,
                materials,
                store,
                new InMemoryEnrollmentRecoveryStore(),
                new NullBondManager(),
                clock);
            PhoneSessionState session = new();
            InMemoryDeviceInventory inventory = new();
            ResourceAuthorizationService authorization = new([]);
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
            DeviceEventProcessor processor = new(registry, enrollment, controller);
            return new AttackFixture(
                controller,
                processor,
                enrollment,
                session,
                registry,
                naming,
                window,
                store,
                clock,
                contacts,
                notifications);
        }

        public static async Task<AttackFixture> CreateRegisteredAsync()
        {
            AttackFixture fixture = CreateIdle();
            const string bondKey = "02:00:00:00:00:01";
            await fixture.Enrollment.RequestConnectAsync(CancellationToken.None);
            await fixture.Enrollment.AcceptConsentAndOpenWindowAsync(CancellationToken.None);
            await fixture.Enrollment.CompletePairingAsync(DeviceId.FromBondKey(bondKey), "iPhone", CancellationToken.None);
            await fixture.Enrollment.ConfirmDeviceAsync(CancellationToken.None);
            return fixture;
        }
    }
}
