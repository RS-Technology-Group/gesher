namespace Gesher.Core.Notifications;

public sealed class NotificationInbox
{
    public const int DefaultMaxNotifications = 200;

    private readonly int _max;
    private readonly List<AncsNotification> _items = [];
    private readonly HashSet<uint> _uids = [];

    public NotificationInbox(int maxNotifications = DefaultMaxNotifications)
    {
        if (maxNotifications < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxNotifications));
        }

        _max = maxNotifications;
    }

    public int Count => _items.Count;

    public IReadOnlyList<AncsNotification> Snapshot => _items.ToArray();

    public bool TryAdd(AncsNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);
        if (!_uids.Add(notification.Uid))
        {
            int index = _items.FindIndex(n => n.Uid == notification.Uid);
            if (index < 0)
            {
                _uids.Remove(notification.Uid);
                return false;
            }

            _items[index] = notification;
            return true;
        }

        _items.Add(notification);
        while (_items.Count > _max)
        {
            AncsNotification oldest = _items[0];
            _items.RemoveAt(0);
            _uids.Remove(oldest.Uid);
        }

        return true;
    }

    public void Remove(uint uid)
    {
        if (!_uids.Remove(uid))
        {
            return;
        }

        _items.RemoveAll(n => n.Uid == uid);
    }

    public void Clear()
    {
        _items.Clear();
        _uids.Clear();
    }
}
