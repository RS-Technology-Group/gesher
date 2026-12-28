namespace Gesher.Application.Notifications;

public readonly record struct NotificationAppEntry(string AppIdentifier, string DisplayName, bool Blocked);

public sealed record NotificationAppSettings(
    string AppIdentifier,
    string DisplayName,
    bool Muted,
    Gesher.Core.Notifications.AppPreferences Preferences);
