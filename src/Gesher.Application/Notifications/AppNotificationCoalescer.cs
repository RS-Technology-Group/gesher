namespace Gesher.Application.Notifications;

public sealed class AppNotificationCoalescer
{
    private readonly Dictionary<string, Slot> _slots = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public PublishPlan Plan(string appIdentifier, string appDisplayName, string title, string message)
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
            return new PublishPlan(
                appId,
                replacesId,
                count,
                appName,
                FormatBody(count, cleanTitle, cleanBody));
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

    public static string FormatBody(int count, string title, string message)
    {
        string latest = ComposeLatest(title, message);
        if (count <= 1)
        {
            return latest;
        }

        string label = count == 2 ? "2 new" : $"{count} new";
        return string.IsNullOrWhiteSpace(latest) ? label : $"{label}\n{latest}";
    }

    private static string ComposeLatest(string title, string message)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return message;
        }

        if (string.IsNullOrWhiteSpace(message) ||
            string.Equals(title, message, StringComparison.Ordinal))
        {
            return title;
        }

        return $"{title}\n{message}";
    }

    private sealed record Slot(uint NotificationId, int Count, string LastTitle, string LastBody);

    public sealed record PublishPlan(
        string AppIdentifier,
        uint ReplacesId,
        int Count,
        string Summary,
        string Body);
}
