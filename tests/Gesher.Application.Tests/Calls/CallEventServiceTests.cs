using Gesher.Application.Calls;
using Gesher.Application.Contacts;
using Gesher.Application.Notifications;
using Gesher.Core.Calls;
using Gesher.Core.Contacts;
using Gesher.Core.Notifications;
using Gesher.TestSupport;

namespace Gesher.Application.Tests.Calls;

public sealed class CallEventServiceTests
{
    [Theory]
    [InlineData(AncsCategories.MissedCall, "Missed Call", CallPhase.Idle)]
    [InlineData(AncsCategories.IncomingCall, "Incoming Call", CallPhase.Ringing)]
    public void PreExisting_IgnoresOldMissedCallButKeepsRingingCall(byte category, string message, CallPhase expected)
    {
        Fixture fixture = Fixture.Create();

        Assert.True(fixture.Notifications.TryAdd(new(
            111, category, AncsCategories.MobilePhoneAppId, "Ada", message, DateTimeOffset.UtcNow, preExisting: true)));

        Assert.Equal(expected, fixture.Calls.Current.Phase);
    }

    [Fact]
    public void IncomingCall_SetsRinging()
    {
        Fixture fixture = Fixture.Create();
        List<CallPhase> phases = [];
        fixture.Calls.CallChanged += call => phases.Add(call.Phase);

        Assert.True(fixture.Notifications.TryAdd(Incoming(111, "Ada")));

        Assert.Equal(CallPhase.Ringing, fixture.Calls.Current.Phase);
        Assert.Equal(111u, fixture.Calls.Current.AncsUid);
        Assert.Equal("Ada", fixture.Calls.Current.RemoteLabel);
        Assert.Equal([CallPhase.Ringing], phases);
    }

    [Fact]
    public void ActiveCall_FollowsRinging_WithNewUid()
    {
        Fixture fixture = Fixture.Create();
        Assert.True(fixture.Notifications.TryAdd(Incoming(111, "Ada")));
        Assert.True(fixture.Notifications.TryAdd(Active(112, "Ada")));

        Assert.Equal(CallPhase.Active, fixture.Calls.Current.Phase);
        Assert.Equal(112u, fixture.Calls.Current.AncsUid);
    }

    [Fact]
    public void Active_IgnoresSecondRinging()
    {
        Fixture fixture = Fixture.Create();
        Assert.True(fixture.Notifications.TryAdd(Incoming(111, "Ada")));
        Assert.True(fixture.Notifications.TryAdd(Active(112, "Ada")));
        Assert.True(fixture.Notifications.TryAdd(Incoming(113, "Other")));

        Assert.Equal(CallPhase.Active, fixture.Calls.Current.Phase);
        Assert.Equal(112u, fixture.Calls.Current.AncsUid);
    }

    [Fact]
    public void MissedCall_SetsMissed()
    {
        Fixture fixture = Fixture.Create();
        Assert.True(fixture.Notifications.TryAdd(Incoming(111, "Ada")));
        Assert.True(fixture.Notifications.TryAdd(Missed(114, "Ada")));

        Assert.Equal(CallPhase.Missed, fixture.Calls.Current.Phase);
        Assert.Equal(114u, fixture.Calls.Current.AncsUid);
    }

    [Fact]
    public void RemoveIncoming_WhileActivePending_DoesNotEndImmediately()
    {
        Fixture fixture = Fixture.Create();
        Assert.True(fixture.Notifications.TryAdd(Incoming(111, "Ada")));
        fixture.Notifications.Remove(111);
        Assert.True(fixture.Notifications.TryAdd(Active(112, "Ada")));

        Assert.Equal(CallPhase.Active, fixture.Calls.Current.Phase);
        Assert.Equal(112u, fixture.Calls.Current.AncsUid);
    }

    [Fact]
    public async Task RemoveIncoming_WithoutReplacement_EndsAfterDebounce()
    {
        Fixture fixture = Fixture.Create();
        Assert.True(fixture.Notifications.TryAdd(Incoming(111, "Ada")));
        fixture.Notifications.Remove(111);

        Assert.Equal(CallPhase.Ringing, fixture.Calls.Current.Phase);
        // A busy machine can run the timer late, so wait for the result instead of a fixed time.
        for (int i = 0; i < 200 && fixture.Calls.Current.Phase == CallPhase.Ringing; i++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(50));
        }

        Assert.Equal(CallPhase.Ended, fixture.Calls.Current.Phase);
        Assert.Equal(111u, fixture.Calls.Current.AncsUid);
    }

    [Fact]
    public void Clear_ReturnsIdle()
    {
        Fixture fixture = Fixture.Create();
        Assert.True(fixture.Notifications.TryAdd(Incoming(111, "Ada")));
        fixture.Calls.Clear();

        Assert.Equal(CallPhase.Idle, fixture.Calls.Current.Phase);
        Assert.Null(fixture.Calls.Current.AncsUid);
    }

    [Fact]
    public void ResolvesDisplayName_FromContactBook()
    {
        Fixture fixture = Fixture.Create();
        fixture.Contacts.Book.ReplaceAll(
        [
            new Contact("Ada Lovelace", ["+15551212"])
        ]);

        Assert.True(fixture.Notifications.TryAdd(Incoming(111, "+1 (555) 1212")));

        Assert.Equal(CallPhase.Ringing, fixture.Calls.Current.Phase);
        Assert.Equal("Ada Lovelace", fixture.Calls.Current.DisplayName);
    }

    [Fact]
    public void NonCallNotification_Ignored()
    {
        Fixture fixture = Fixture.Create();
        Assert.True(fixture.Notifications.TryAdd(new AncsNotification(
            50,
            AncsCategories.Social,
            "com.apple.MobileSMS",
            "Ada",
            "hi",
            fixture.Clock.UtcNow)));

        Assert.Equal(CallPhase.Idle, fixture.Calls.Current.Phase);
    }

    private static AncsNotification Incoming(uint uid, string title) =>
        new(uid, AncsCategories.IncomingCall, AncsCategories.MobilePhoneAppId, title, "Incoming Call", DateTimeOffset.Parse("2026-10-23T12:00:00Z"));

    private static AncsNotification Active(uint uid, string title) =>
        new(uid, AncsCategories.IncomingCall, AncsCategories.MobilePhoneAppId, title, "Active Call", DateTimeOffset.Parse("2026-10-23T12:00:01Z"));

    private static AncsNotification Missed(uint uid, string title) =>
        new(uid, AncsCategories.MissedCall, AncsCategories.MobilePhoneAppId, title, "Missed Call", DateTimeOffset.Parse("2026-10-23T12:00:02Z"));

    private sealed class Fixture
    {
        private Fixture(
            CallEventService calls,
            AncsNotificationService notifications,
            ContactSyncService contacts,
            FakeClock clock)
        {
            Calls = calls;
            Notifications = notifications;
            Contacts = contacts;
            Clock = clock;
        }

        public CallEventService Calls { get; }

        public AncsNotificationService Notifications { get; }

        public ContactSyncService Contacts { get; }

        public FakeClock Clock { get; }

        public static Fixture Create()
        {
            FakeClock clock = new(DateTimeOffset.Parse("2026-10-23T12:00:00Z"));
            ContactSyncService contacts = new(new FixedPhonebookClient(), new ContactBook());
            AncsNotificationService notifications = new(new NotificationInbox(), new AppCatalog());
            CallEventService calls = new(notifications, contacts, clock);
            return new Fixture(calls, notifications, contacts, clock);
        }
    }
}
