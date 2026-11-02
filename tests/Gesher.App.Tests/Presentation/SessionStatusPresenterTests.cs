using Gesher.App.Presentation;
using Gesher.Contracts.V1;

namespace Gesher.App.Tests.Presentation;

public sealed class SessionStatusPresenterTests
{
    [Fact]
    public void Title_UsesRegisteredDisplayName()
    {
        SessionStateDto state = Registered(connected: true, name: "TestPhone");
        Assert.Equal("TestPhone", SessionStatusPresenter.Title(state));
    }

    [Fact]
    public void Title_Waiting_WhenNotRegistered()
    {
        SessionStateDto state = new()
        {
            EnrollmentState = "Idle",
            PhoneConnected = false
        };
        Assert.Equal("Waiting for iPhone", SessionStatusPresenter.Title(state));
    }

    [Fact]
    public void Description_ShowsConnectionAndCounts()
    {
        SessionStateDto state = Registered(connected: true, name: "iPhone");
        string text = SessionStatusPresenter.Description(state);

        Assert.Contains("Connected", text, StringComparison.Ordinal);
        Assert.Contains("Contacts: Ready · 145", text, StringComparison.Ordinal);
        Assert.Contains("Notifications: Ready · 3", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Description_IncludesActiveCall()
    {
        SessionStateDto state = Registered(connected: true, name: "iPhone");
        CallStateDto call = new()
        {
            Phase = "Ringing",
            RemoteLabel = "+1555",
            DisplayName = "Ada",
            AncsUid = 11,
            UpdatedAt = DateTimeOffset.UnixEpoch
        };

        string text = SessionStatusPresenter.Description(state, call);

        Assert.Contains("Call: Ringing - Ada", text, StringComparison.Ordinal);
    }

    [Fact]
    public void IconName_DependsOnConnection()
    {
        Assert.Equal(
            "network-wireless-signal-excellent-symbolic",
            SessionStatusPresenter.IconName(Registered(connected: true, name: "iPhone")));
        Assert.Equal(
            "network-wireless-offline-symbolic",
            SessionStatusPresenter.IconName(Registered(connected: false, name: "iPhone")));
    }

    [Fact]
    public void ConnectionLabel_IsConnected_WhenPhoneLinked()
    {
        SessionStateDto state = new()
        {
            EnrollmentState = "Registered",
            RegisteredDisplayName = "TestPhone",
            PhoneConnected = true,
            ContactsAuthorization = "Authorized",
            MessagesAuthorization = "Authorized",
            NotificationsAuthorization = "Authorized",
            ContactCount = 145,
            AdapterClassIsComputer = true
        };

        Assert.Equal("Connected", SessionStatusPresenter.ConnectionLabel(state));
        Assert.Equal("145 synced", SessionStatusPresenter.ContactsSubtitle(state));
        Assert.Equal("0 in this session", SessionStatusPresenter.MessagesSubtitle(state));
        Assert.Equal("0 live alerts", SessionStatusPresenter.NotificationsSubtitle(state));
    }

    [Fact]
    public void Guidance_ListsNeedsAuthAndAdapterClass()
    {
        SessionStateDto state = new()
        {
            EnrollmentState = "Registered",
            RegisteredDisplayName = "iPhone",
            PhoneConnected = true,
            ContactsAuthorization = "NeedsAuthorization",
            MessagesAuthorization = "Authorized",
            NotificationsAuthorization = "NeedsAuthorization",
            ContactCount = 0,
            MessageCount = 0,
            NotificationCount = 0,
            AdapterClassIsComputer = false
        };

        string? guidance = SessionStatusPresenter.Guidance(state);
        Assert.NotNull(guidance);
        Assert.Contains("Device class", guidance, StringComparison.Ordinal);
        Assert.Contains("Sync Contacts", guidance, StringComparison.Ordinal);
        Assert.Contains("Share System Notifications", guidance, StringComparison.Ordinal);
        Assert.DoesNotContain("Show Message Notifications", guidance, StringComparison.Ordinal);
    }

    [Fact]
    public void Guidance_SkipsIphoneAuthTips_WhenDisconnected()
    {
        SessionStateDto state = new()
        {
            EnrollmentState = "Registered",
            RegisteredDisplayName = "iPhone",
            PhoneConnected = false,
            ContactsAuthorization = "NeedsAuthorization",
            MessagesAuthorization = "NeedsAuthorization",
            NotificationsAuthorization = "NeedsAuthorization",
            AdapterClassIsComputer = true
        };

        Assert.Null(SessionStatusPresenter.Guidance(state));
    }

    [Fact]
    public void Description_AppendsGuidance()
    {
        SessionStateDto state = Registered(connected: true, name: "iPhone");
        string text = SessionStatusPresenter.Description(state);
        Assert.Contains("Show Message Notifications", text, StringComparison.Ordinal);
    }

    private static SessionStateDto Registered(bool connected, string name) => new()
    {
        EnrollmentState = "Registered",
        RegisteredDisplayName = name,
        PhoneConnected = connected,
        ContactsAuthorization = "Authorized",
        MessagesAuthorization = "NeedsAuthorization",
        NotificationsAuthorization = "Authorized",
        ContactCount = 145,
        MessageCount = 0,
        NotificationCount = 3,
        AdapterClassIsComputer = true
    };
}
