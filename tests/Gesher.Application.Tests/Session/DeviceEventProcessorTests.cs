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

namespace Gesher.Application.Tests.Session;

public sealed class DeviceEventProcessorTests
{
    [Fact]
    public async Task IgnoresEvents_FromUnregisteredPhones()
    {
        ProcessorFixture fixture = await ProcessorFixture.CreateRegisteredAsync();
        DeviceEvent foreign = new(
            DeviceEventKind.Connected,
            "02:00:00:00:00:02",
            "Other",
            DateTimeOffset.Parse("2026-10-23T12:00:00Z"));

        await fixture.Processor.ProcessAsync(foreign, CancellationToken.None);

        Assert.False(fixture.Session.PhoneConnected);
    }

    [Fact]
    public async Task Connected_OfRegisteredPhone_MarksSessionConnected()
    {
        ProcessorFixture fixture = await ProcessorFixture.CreateRegisteredAsync();
        DeviceEvent connected = new(
            DeviceEventKind.Connected,
            fixture.BondKey,
            "iPhone",
            DateTimeOffset.Parse("2026-10-23T12:00:00Z"));

        await fixture.Processor.ProcessAsync(connected, CancellationToken.None);

        Assert.True(fixture.Session.PhoneConnected);
    }

    [Fact]
    public async Task Unpaired_OfRegisteredPhone_ForgetsRegistration()
    {
        ProcessorFixture fixture = await ProcessorFixture.CreateRegisteredAsync();
        DeviceEvent unpaired = new(
            DeviceEventKind.Unpaired,
            fixture.BondKey,
            "iPhone",
            DateTimeOffset.Parse("2026-10-23T12:00:00Z"));

        await fixture.Processor.ProcessAsync(unpaired, CancellationToken.None);

        Assert.Equal(EnrollmentState.Idle, fixture.Enrollment.State);
        Assert.Null(await fixture.Store.LoadAsync(CancellationToken.None));
        Assert.False(fixture.Session.PhoneConnected);
    }

    [Fact]
    public async Task Paired_DuringWindow_CompletesEnrollmentPairing()
    {
        ProcessorFixture fixture = ProcessorFixture.CreateIdle();
        await fixture.Enrollment.RequestConnectAsync(CancellationToken.None);
        await fixture.Enrollment.AcceptConsentAndOpenWindowAsync(CancellationToken.None);

        DeviceEvent paired = new(
            DeviceEventKind.Paired,
            "02:00:00:00:00:03",
            "TestPhone",
            DateTimeOffset.Parse("2026-10-23T12:00:00Z"));

        await fixture.Processor.ProcessAsync(paired, CancellationToken.None);

        Assert.Equal(EnrollmentState.AwaitingConfirmation, fixture.Enrollment.State);
        Assert.Equal("TestPhone", fixture.Enrollment.PendingDisplayName);
        Assert.Equal("Gesher-7K4Q", fixture.Naming.Alias);
    }

    private sealed class ProcessorFixture
    {
        private ProcessorFixture(
            DeviceEventProcessor processor,
            EnrollmentService enrollment,
            PhoneSessionState session,
            InMemoryPhoneRegistrationStore store,
            InMemoryAdapterNaming naming,
            string bondKey)
        {
            Processor = processor;
            Enrollment = enrollment;
            Session = session;
            Store = store;
            Naming = naming;
            BondKey = bondKey;
        }

        public DeviceEventProcessor Processor { get; }

        public EnrollmentService Enrollment { get; }

        public PhoneSessionState Session { get; }

        public InMemoryPhoneRegistrationStore Store { get; }

        public InMemoryAdapterNaming Naming { get; }

        public string BondKey { get; }

        public static ProcessorFixture CreateIdle()
        {
            ExclusivePhoneRegistry registry = new();
            EnrollmentMachine machine = new(registry);
            FakeClock clock = new(DateTimeOffset.Parse("2026-10-23T12:00:00Z"));
            FakeSessionMaterialFactory materials = new();
            materials.Enqueue(new SessionCode("482916"), new TemporaryAdapterName("Gesher-7K4Q"));
            InMemoryAdapterNaming naming = new("Test-Laptop");
            InMemoryEnrollmentWindow window = new();
            InMemoryPhoneRegistrationStore store = new();
            EnrollmentService enrollment = new(machine, registry, naming, window, materials, store, new InMemoryEnrollmentRecoveryStore(), new NullBondManager(), clock);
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
            return new ProcessorFixture(processor, enrollment, session, store, naming, "02:00:00:00:00:01");
        }

        public static async Task<ProcessorFixture> CreateRegisteredAsync()
        {
            ProcessorFixture fixture = CreateIdle();
            const string bondKey = "02:00:00:00:00:01";
            await fixture.Enrollment.RequestConnectAsync(CancellationToken.None);
            await fixture.Enrollment.AcceptConsentAndOpenWindowAsync(CancellationToken.None);
            await fixture.Enrollment.CompletePairingAsync(DeviceId.FromBondKey(bondKey), "iPhone", CancellationToken.None);
            await fixture.Enrollment.ConfirmDeviceAsync(CancellationToken.None);
            return new ProcessorFixture(
                fixture.Processor,
                fixture.Enrollment,
                fixture.Session,
                fixture.Store,
                fixture.Naming,
                bondKey);
        }
    }
}
