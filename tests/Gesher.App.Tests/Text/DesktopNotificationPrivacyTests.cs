using Gesher.Contracts.Text;

namespace Gesher.App.Tests.Text;

public sealed class DesktopNotificationPrivacyTests
{
    [Fact]
    public void ForApp_WhenLocked_HidesContent()
    {
        (string summary, string body) = DesktopNotificationPrivacy.ForApp(
            screenLocked: true,
            "WhatsApp",
            "Alice",
            "Secret code 1234");

        Assert.Equal("WhatsApp", summary);
        Assert.Equal(DesktopNotificationPrivacy.LockedAppBody, body);
    }

    [Fact]
    public void ForApp_WhenUnlocked_KeepsSanitizedContent()
    {
        (string summary, string body) = DesktopNotificationPrivacy.ForApp(
            screenLocked: false,
            "Mail",
            "<b>Subject</b>",
            "Hello <i>world</i>");

        Assert.Equal("Subject", summary);
        Assert.Equal("Hello world", body);
    }

    [Fact]
    public void ForCall_WhenLocked_HidesCaller()
    {
        (string summary, string body) = DesktopNotificationPrivacy.ForCall(
            screenLocked: true,
            "+15551212",
            "Incoming call");

        Assert.Equal(DesktopNotificationPrivacy.LockedCallSummary, summary);
        Assert.Equal("Incoming call", body);
    }
}
