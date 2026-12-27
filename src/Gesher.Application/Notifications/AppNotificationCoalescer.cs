using Gesher.Application.Localization;

namespace Gesher.Application.Notifications;

public sealed class AppNotificationCoalescer
{
    private readonly Dictionary<string, Slot> _slots = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public PublishPlan Plan(string appIdentifier, string appDisplayName, string title, string message, bool showPreview = true)
    {
        string appId = string.IsNullOrWhiteSpace(appIdentifier) ? "app" : appIdentifier.Trim();
        string appName = string.IsNullOrWhiteSpace(appDisplayName) ? appId : appDisplayName.Trim();
        string cleanTitle = (title ?? string.Empty).Trim();
        string cleanBody = (message ?? string.Empty).Trim();

        lock (_gate)
        {
            _slots.TryGetValue(appId, out Slot? existing);
            int count = (existing?.Count ?? 0) + 1;
            uint replacesId = existing?.NotificationId ?? 0;
            _slots[appId] = new Slot(replacesId, count, cleanTitle, cleanBody);
            (string summary, string body) = showPreview
                ? FormatLatest(count, appName, cleanTitle, cleanBody)
                : (appName, BannerText.NewNotifications(count));
            return new PublishPlan(appId, replacesId, count, summary, body);
        }
    }

    public void Remember(string appIdentifier, uint notificationId)
    {
        if (notificationId == 0)
        {
            return;
        }

        string appId = string.IsNullOrWhiteSpace(appIdentifier) ? "app" : appIdentifier.Trim();
        lock (_gate)
        {
            if (_slots.TryGetValue(appId, out Slot? existing))
            {
                _slots[appId] = existing with { NotificationId = notificationId };
            }
            else
            {
                _slots[appId] = new Slot(notificationId, 1, string.Empty, string.Empty);
            }
        }
    }

    public void ForgetByNotificationId(uint notificationId)
    {
        if (notificationId == 0)
        {
            return;
        }

        lock (_gate)
        {
            foreach ((string key, Slot slot) in _slots)
            {
                if (slot.NotificationId == notificationId)
                {
                    _slots.Remove(key);
                    return;
                }
            }
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _slots.Clear();
        }
    }

    /// <summary>Stops grouping with the current banner and returns its identifier, or zero.</summary>
    public uint Forget(string appIdentifier)
    {
        lock (_gate)
        {
            return _slots.Remove(appIdentifier.Trim(), out Slot? slot) ? slot.NotificationId : 0;
        }
    }

    /// <summary>The first line has the sender or title. The second line has the message.</summary>
    public static (string Summary, string Body) FormatLatest(int count, string appName, string title, string message)
    {
        string summary = string.IsNullOrWhiteSpace(title) ? appName : title;
        string body = string.Equals(title, message, StringComparison.Ordinal) ? string.Empty : message;
        return (count <= 1 ? summary : BannerText.WithNewCount(summary, count), body);
    }

    private sealed record Slot(uint NotificationId, int Count, string LastTitle, string LastBody);

    public sealed record PublishPlan(
        string AppIdentifier,
        uint ReplacesId,
        int Count,
        string Summary,
        string Body);
}
