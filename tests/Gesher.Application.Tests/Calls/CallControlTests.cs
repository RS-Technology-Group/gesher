using Gesher.Application.Authorization;
using Gesher.Application.Calls;
using Gesher.Application.Contacts;
using Gesher.Application.Enrollment;
using Gesher.Application.Messages;
using Gesher.Application.Notifications;
using Gesher.Application.Persistence;
using Gesher.Application.Ports;
using Gesher.Application.Session;
using Gesher.Core.Calls;
using Gesher.Core.Contacts;
using Gesher.Core.Devices;
using Gesher.Core.Enrollment;
using Gesher.Core.Messages;
using Gesher.Core.Notifications;
using Gesher.TestSupport;

namespace Gesher.Application.Tests.Calls;

public sealed class CallControlTests
{
    [Fact]
    public async Task AnswerCall_PrefersHandsfreeRouter()
    {
        Fixture fixture = await Fixture.CreateRingingAsync();
        fixture.Audio.AnswerResult = true;

        bool accepted = await fixture.Controller.AnswerCallAsync(CancellationToken.None);

        Assert.True(accepted);
        Assert.Equal(1, fixture.Audio.AnswerCount);
        Assert.Empty(fixture.Ancs.Actions);
    }

    [Fact]
    public async Task AnswerCall_FallsBackToAncs_WhenHandsfreeFails()
    {
        Fixture fixture = await Fixture.CreateRingingAsync();
        fixture.Audio.AnswerResult = false;
        fixture.Ancs.PerformResult = true;

        bool accepted = await fixture.Controller.AnswerCallAsync(CancellationToken.None);

        Assert.True(accepted);
        Assert.Equal(1, fixture.Audio.AnswerCount);
        Assert.Equal([(111u, true)], fixture.Ancs.Actions);
    }

    [Fact]
    public async Task AnswerCall_Rejected_WhenNotRinging()
    {
        Fixture fixture = await Fixture.CreateRegisteredAsync();
        fixture.Audio.AnswerResult = true;

        bool accepted = await fixture.Controller.AnswerCallAsync(CancellationToken.None);

        Assert.False(accepted);
        Assert.Equal(0, fixture.Audio.AnswerCount);
        Assert.Empty(fixture.Ancs.Actions);
    }

    [Fact]
    public async Task RejectCall_PrefersHandsfreeRouter_WhileRinging()
    {
        Fixture fixture = await Fixture.CreateRingingAsync();
        fixture.Audio.RejectResult = true;

        bool accepted = await fixture.Controller.RejectCallAsync(CancellationToken.None);

        Assert.True(accepted);
        Assert.Equal(1, fixture.Audio.RejectCount);
        Assert.Empty(fixture.Ancs.Actions);
    }

    [Fact]
    public async Task RejectCall_FallsBackToAncs_WhileActive()
    {
        Fixture fixture = await Fixture.CreateRingingAsync();
        Assert.True(fixture.Notifications.TryAdd(new AncsNotification(
            112,
            AncsCategories.IncomingCall,
            AncsCategories.MobilePhoneAppId,
            "Ada",
            "Active Call",
            fixture.Clock.UtcNow)));
        Assert.Equal(CallPhase.Active, fixture.Calls.Current.Phase);

        fixture.Audio.RejectResult = false;
        fixture.Ancs.PerformResult = true;

        bool accepted = await fixture.Controller.RejectCallAsync(CancellationToken.None);

        Assert.True(accepted);
        Assert.Equal(1, fixture.Audio.RejectCount);
        Assert.Equal([(112u, false)], fixture.Ancs.Actions);
    }

    [Fact]
    public async Task SyncRegisteredConnection_EnsuresHandsfreeLink_WhenConnected()
    {
        Fixture fixture = await Fixture.CreateRegisteredAsync();
        fixture.Inventory.Set(
            new DiscoveredDevice(DeviceId.FromBondKey(fixture.BondKey), "iPhone", paired: true, connected: true));

        await fixture.Controller.SyncRegisteredConnectionAsync(CancellationToken.None);

        Assert.True(fixture.Audio.EnsureLinkCount >= 1);
    }

    private sealed class Fixture
    {
        private Fixture(
            string bondKey,
            SessionController controller,
            CallEventService calls,
            AncsNotificationService notifications,
            RecordingAncsClient ancs,
            RecordingCallAudioRouter audio,
            InMemoryDeviceInventory inventory,
            FakeClock clock)
        {
            BondKey = bondKey;
            Controller = controller;
            Calls = calls;
            Notifications = notifications;
            Ancs = ancs;
            Audio = audio;
            Inventory = inventory;
            Clock = clock;
        }

        public string BondKey { get; }

        public SessionController Controller { get; }

        public CallEventService Calls { get; }

        public AncsNotificationService Notifications { get; }

        public RecordingAncsClient Ancs { get; }

        public RecordingCallAudioRouter Audio { get; }

        public InMemoryDeviceInventory Inventory { get; }

        public FakeClock Clock { get; }

        public static async Task<Fixture> CreateRegisteredAsync()
        {
            const string bondKey = "02:00:00:00:00:01";
            ExclusivePhoneRegistry registry = new();
            EnrollmentMachine machine = new(registry);
            FakeClock clock = new(DateTimeOffset.Parse("2026-10-23T12:00:00Z"));
            FakeSessionMaterialFactory materials = new();
            materials.Enqueue(new SessionCode("482916"), new TemporaryAdapterName("Gesher-7K4Q"));
            EnrollmentService enrollment = new(
                machine,
                registry,
                new InMemoryAdapterNaming("Notebook"),
                new InMemoryEnrollmentWindow(),
                materials,
                new InMemoryPhoneRegistrationStore(),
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
            RecordingAncsClient ancs = new();
            RecordingCallAudioRouter audio = new();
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
                audio,
                clock,
                new FileAppCatalogStore(Path.Combine(Path.GetTempPath(), "gesher-apps-test.json")),
                new NullBondManager());

            await enrollment.RequestConnectAsync(CancellationToken.None);
            await enrollment.AcceptConsentAndOpenWindowAsync(CancellationToken.None);
            await enrollment.CompletePairingAsync(DeviceId.FromBondKey(bondKey), "iPhone", CancellationToken.None);
            await enrollment.ConfirmDeviceAsync(CancellationToken.None);
            return new Fixture(bondKey, controller, calls, notifications, ancs, audio, inventory, clock);
        }

        public static async Task<Fixture> CreateRingingAsync()
        {
            Fixture fixture = await CreateRegisteredAsync();
            Assert.True(fixture.Notifications.TryAdd(new AncsNotification(
                111,
                AncsCategories.IncomingCall,
                AncsCategories.MobilePhoneAppId,
                "Ada",
                "Incoming Call",
                fixture.Clock.UtcNow)));
            Assert.Equal(CallPhase.Ringing, fixture.Calls.Current.Phase);
            return fixture;
        }
    }
}
