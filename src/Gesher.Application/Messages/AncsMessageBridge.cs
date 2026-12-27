using Gesher.Application.Localization;
using Gesher.Application.Notifications;
using Gesher.Core.Devices;
using Gesher.Core.Messages;
using Gesher.Core.Notifications;

namespace Gesher.Application.Messages;

public sealed class AncsMessageBridge
{
    private static readonly HashSet<string> MessagingApps = new(StringComparer.OrdinalIgnoreCase)
    {
        "com.apple.MobileSMS",
        "net.whatsapp.WhatsApp",
        "com.apple.mobilephone",
        "ph.telegra.Telegraph",
        "org.telegram.Telegram",
        "com.facebook.Messenger",
        "com.google.android.apps.messaging",
        "com.apple.iMessage"
    };

    private readonly AncsNotificationService _notifications;
    private readonly MessageSyncService _messages;
    private readonly ExclusivePhoneRegistry _registry;

    public AncsMessageBridge(
        AncsNotificationService notifications,
        MessageSyncService messages,
        ExclusivePhoneRegistry registry)
    {
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _notifications.NotificationAdded += OnNotificationAdded;
    }

    private void OnNotificationAdded(AncsNotification notification)
    {
        if (!IsMessagingNotification(notification))
        {
            return;
        }

        if (string.Equals(notification.AppIdentifier, "com.apple.mobilephone", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return;
        }

        string sender = string.IsNullOrWhiteSpace(notification.Title)
            ? BannerText.UnknownSender
            : notification.Title.Trim();
        string body = string.IsNullOrWhiteSpace(notification.Message)
            ? string.Empty
            : notification.Message.Trim();
        if (body.Length == 0)
        {
            body = string.IsNullOrWhiteSpace(notification.Title) ? BannerText.NewMessage : sender;
        }

        IncomingMessage message = new(
            registration.DeviceId,
            $"ancs:{notification.Uid}",
            sender,
            body,
            notification.ReceivedAt,
            isGroupUnknown: false);
        _ = _messages.TryUpsertLocal(message);
    }

    private static bool IsMessagingNotification(AncsNotification notification) =>
        !string.IsNullOrWhiteSpace(notification.AppIdentifier) &&
        MessagingApps.Contains(notification.AppIdentifier.Trim());
}
