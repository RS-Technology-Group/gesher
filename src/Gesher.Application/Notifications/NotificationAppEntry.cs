namespace Gesher.Application.Notifications;

public readonly record struct NotificationAppEntry(string AppIdentifier, string DisplayName, bool Blocked);
