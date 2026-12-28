namespace Gesher.Core.Notifications;

/// <summary>Icon names for iPhone apps. Gesher ships no third-party logos.</summary>
public static class AppIcons
{
    public const string Fallback = "gesher";

    // Names used by the Linux version of the same app, when it is installed.
    private static readonly Dictionary<string, string[]> ThemeNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["net.whatsapp.WhatsApp"] = ["whatsapp", "whatsapp-desktop", "com.rtosta.zapzap", "io.github.mimbrero.WhatsAppDesktop"],
        ["ph.telegra.Telegraph"] = ["org.telegram.desktop", "telegram"],
        ["org.telegram.Telegram"] = ["org.telegram.desktop", "telegram"],
        ["org.whispersystems.signal"] = ["signal-desktop", "org.signal.Signal"],
        ["com.hammerandchisel.discord"] = ["discord", "com.discordapp.Discord"],
        ["com.tinyspeck.chatlyio"] = ["slack", "com.slack.Slack"],
        ["com.microsoft.skype.teams"] = ["teams", "teams-for-linux", "com.github.IsmaelMartinez.teams_for_linux"],
        ["com.spotify.client"] = ["spotify-client", "com.spotify.Client"],
        ["us.zoom.videomeetings"] = ["Zoom", "us.zoom.Zoom"],
        ["com.google.chrome.ios"] = ["google-chrome", "com.google.Chrome"],
        ["org.mozilla.ios.Firefox"] = ["firefox", "org.mozilla.firefox"]
    };

    private static readonly Dictionary<string, string> AppChoices = new(StringComparer.OrdinalIgnoreCase)
    {
        ["com.apple.MobileSMS"] = "chat-message-new-symbolic",
        ["net.whatsapp.WhatsApp"] = "chat-message-new-symbolic",
        ["ph.telegra.Telegraph"] = "chat-message-new-symbolic",
        ["org.telegram.Telegram"] = "chat-message-new-symbolic",
        ["org.whispersystems.signal"] = "chat-message-new-symbolic",
        ["com.facebook.Messenger"] = "chat-message-new-symbolic",
        ["com.apple.mobilephone"] = "call-start-symbolic",
        ["com.apple.FaceTime"] = "camera-video-symbolic",
        ["com.apple.mobilemail"] = "mail-unread-symbolic",
        ["com.google.Gmail"] = "mail-unread-symbolic",
        ["com.microsoft.Office.Outlook"] = "mail-unread-symbolic",
        ["com.apple.mobilecal"] = "x-office-calendar-symbolic",
        ["com.apple.reminders"] = "alarm-symbolic",
        ["com.apple.mobilenotes"] = "x-office-document-symbolic"
    };

    public static IReadOnlyList<string> ThemeCandidates(string appIdentifier) =>
        ThemeNames.GetValueOrDefault(appIdentifier?.Trim() ?? string.Empty) ?? [];

    public static string ForCategory(string appIdentifier, byte category) =>
        AppChoices.GetValueOrDefault(appIdentifier?.Trim() ?? string.Empty) ?? category switch
        {
            AncsCategories.IncomingCall or AncsCategories.MissedCall or AncsCategories.Voicemail => "call-start-symbolic",
            AncsCategories.Social => "chat-message-new-symbolic",
            AncsCategories.Schedule => "x-office-calendar-symbolic",
            AncsCategories.Email => "mail-unread-symbolic",
            AncsCategories.Location => "mark-location-symbolic",
            AncsCategories.Entertainment => "applications-multimedia-symbolic",
            _ => Fallback
        };
}
