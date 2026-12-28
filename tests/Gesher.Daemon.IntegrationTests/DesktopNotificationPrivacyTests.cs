using System.Globalization;
using Gesher.Application.Localization;
using Gesher.Daemon.Notifications;

namespace Gesher.Daemon.IntegrationTests;

[CollectionDefinition("Banner language", DisableParallelization = true)]
public sealed class BannerLanguageCollection;

[Collection("Banner language")]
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
        Assert.Equal("New notification", body);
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

        Assert.Equal("Phone", summary);
        Assert.Equal("Incoming call", body);
    }

    [Theory]
    [InlineData("pt-BR", "Nova notificação", "Telefone", "Recebendo chamada")]
    [InlineData("en", "New notification", "Phone", "Incoming call")]
    public void LockedCopyUsesServiceLanguageWithoutPrivateDetails(
        string culture, string notification, string phone, string incoming)
    {
        try
        {
            BannerText.UseCulture(CultureInfo.GetCultureInfo(culture));
            Assert.Equal(("Mail", notification),
                DesktopNotificationPrivacy.ForApp(true, "Mail", "Private sender", "Private text"));
            Assert.Equal((phone, incoming),
                DesktopNotificationPrivacy.ForCall(true, "Private caller", ""));
            Assert.Equal((phone, BannerText.MissedCall),
                DesktopNotificationPrivacy.ForCall(true, "Private caller", BannerText.MissedCall));
        }
        finally
        {
            BannerText.UseCulture(CultureInfo.GetCultureInfo("en"));
        }
    }
}
