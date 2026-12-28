using Gesher.Core.Notifications;

namespace Gesher.Application.Notifications;

public sealed class AncsNotificationService
{
    private readonly NotificationInbox _inbox;
    private readonly AppCatalog _apps;

    public AncsNotificationService(NotificationInbox inbox, AppCatalog apps)
    {
        _inbox = inbox ?? throw new ArgumentNullException(nameof(inbox));
        _apps = apps ?? throw new ArgumentNullException(nameof(apps));
    }

    public NotificationInbox Inbox => _inbox;

    public AppCatalog Apps => _apps;

    public event Action? Changed;

    public event Action<AncsNotification>? NotificationAdded;

    /// <summary>One notification was read or dismissed. Losing the connection does not raise it.</summary>
    public event Action<uint>? NotificationRemoved;

    public bool TryAdd(AncsNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);
        _apps.MarkSeen(notification.AppIdentifier, notification.CategoryId);
        if (_apps.IsBlocked(notification.AppIdentifier))
        {
            return false;
        }

        // The iPhone sends the same notification again after a new subscription or a minor update.
        if (_inbox.Snapshot.Any(item => item.HasSameContent(notification)))
        {
            return true;
        }

        if (!_inbox.TryAdd(notification))
        {
            return false;
        }

        NotificationAdded?.Invoke(notification);
        Changed?.Invoke();
        return true;
    }

    public string ResolveAppDisplayName(string appIdentifier) =>
        _apps.ResolveDisplayName(appIdentifier);

    public void Remove(uint uid)
    {
        int before = _inbox.Count;
        _inbox.Remove(uid);
        if (_inbox.Count != before)
        {
            NotificationRemoved?.Invoke(uid);
            Changed?.Invoke();
        }
    }

    public void Clear()
    {
        if (_inbox.Count == 0)
        {
            return;
        }

        _inbox.Clear();
        Changed?.Invoke();
    }
}
