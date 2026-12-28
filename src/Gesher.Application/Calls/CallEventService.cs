using Gesher.Application.Contacts;
using Gesher.Application.Notifications;
using Gesher.Application.Ports;
using Gesher.Core.Calls;
using Gesher.Core.Notifications;

namespace Gesher.Application.Calls;

public sealed class CallEventService
{
    private static readonly TimeSpan EndDebounce = TimeSpan.FromMilliseconds(1800);

    private readonly AncsNotificationService _notifications;
    private readonly ContactSyncService _contacts;
    private readonly IClock _clock;
    private readonly object _gate = new();
    private PhoneCall _current;
    private CancellationTokenSource? _endDebounceCts;
    private int _endDebounceGeneration;

    public CallEventService(
        AncsNotificationService notifications,
        ContactSyncService contacts,
        IClock clock)
    {
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _contacts = contacts ?? throw new ArgumentNullException(nameof(contacts));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _current = PhoneCall.Idle(_clock.UtcNow);
        _notifications.NotificationAdded += OnNotificationAdded;
        _notifications.Changed += OnNotificationsChanged;
    }

    public PhoneCall Current
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    public event Action<PhoneCall>? CallChanged;

    public void Clear()
    {
        CancelEndDebounce();
        Set(PhoneCall.Idle(_clock.UtcNow));
    }

    public void NotifyOutbound(string remoteLabel)
    {
        string label = (remoteLabel ?? string.Empty).Trim();
        string displayName = ResolveDisplayName(label);
        CancelEndDebounce();
        Set(new PhoneCall(CallPhase.Active, null, label, displayName, _clock.UtcNow));
    }

    public void NotifyIncoming(string remoteLabel)
    {
        string label = (remoteLabel ?? string.Empty).Trim();
        string displayName = ResolveDisplayName(label);
        PhoneCall next = new(CallPhase.Ringing, null, label, displayName, _clock.UtcNow);
        if (!ShouldAccept(next))
        {
            return;
        }

        CancelEndDebounce();
        Set(next);
    }

    public void NotifyHangup()
    {
        PhoneCall snapshot;
        lock (_gate)
        {
            snapshot = _current;
        }

        if (snapshot.Phase is not (CallPhase.Ringing or CallPhase.Active or CallPhase.Ended))
        {
            return;
        }

        CancelEndDebounce();
        Set(PhoneCall.Idle(_clock.UtcNow));
    }

    private void OnNotificationAdded(AncsNotification notification)
    {
        if (!TryMap(notification, out CallPhase phase, out string remoteLabel) ||
            (notification.PreExisting && phase == CallPhase.Missed))
        {
            return;
        }

        string displayName = ResolveDisplayName(remoteLabel);
        PhoneCall next = new(phase, notification.Uid, remoteLabel, displayName, _clock.UtcNow);
        if (!ShouldAccept(next))
        {
            return;
        }

        CancelEndDebounce();
        Set(next);
    }

    private bool ShouldAccept(PhoneCall next)
    {
        lock (_gate)
        {
            CallPhase current = _current.Phase;
            if (current is CallPhase.Idle or CallPhase.Missed or CallPhase.Ended)
            {
                return true;
            }

            if (current == CallPhase.Ringing)
            {
                return next.Phase is CallPhase.Ringing or CallPhase.Active or CallPhase.Missed or CallPhase.Ended;
            }

            if (current == CallPhase.Active)
            {
                if (next.Phase is CallPhase.Missed or CallPhase.Ended or CallPhase.Active)
                {
                    return true;
                }

                return false;
            }

            return true;
        }
    }

    private void OnNotificationsChanged()
    {
        PhoneCall snapshot;
        lock (_gate)
        {
            snapshot = _current;
        }

        if (snapshot.Phase is not (CallPhase.Ringing or CallPhase.Active) ||
            snapshot.AncsUid is null)
        {
            return;
        }

        bool stillPresent = false;
        bool otherCallPresent = false;
        foreach (AncsNotification item in _notifications.Inbox.Snapshot)
        {
            if (item.Uid == snapshot.AncsUid.Value)
            {
                stillPresent = true;
                break;
            }

            if (TryMap(item, out _, out _))
            {
                otherCallPresent = true;
            }
        }

        if (stillPresent)
        {
            CancelEndDebounce();
            return;
        }

        if (otherCallPresent)
        {
            CancelEndDebounce();
            return;
        }

        if (snapshot.Phase == CallPhase.Ringing)
        {
            ScheduleEndDebounce(snapshot);
            return;
        }

        Set(new PhoneCall(
            CallPhase.Ended,
            snapshot.AncsUid,
            snapshot.RemoteLabel,
            snapshot.DisplayName,
            _clock.UtcNow));
    }

    private void ScheduleEndDebounce(PhoneCall snapshot)
    {
        CancelEndDebounce();
        int generation = Interlocked.Increment(ref _endDebounceGeneration);
        CancellationTokenSource cts = new();
        _endDebounceCts = cts;
        _ = DebounceEndAsync(snapshot, generation, cts.Token);
    }

    private async Task DebounceEndAsync(PhoneCall snapshot, int generation, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(EndDebounce, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        if (generation != Volatile.Read(ref _endDebounceGeneration))
        {
            return;
        }

        PhoneCall current;
        lock (_gate)
        {
            current = _current;
        }

        if (current.Phase != CallPhase.Ringing ||
            current.AncsUid != snapshot.AncsUid ||
            snapshot.AncsUid is null)
        {
            return;
        }

        uint endedUid = snapshot.AncsUid.Value;
        foreach (AncsNotification item in _notifications.Inbox.Snapshot)
        {
            if (item.Uid == endedUid || TryMap(item, out _, out _))
            {
                return;
            }
        }

        Set(new PhoneCall(
            CallPhase.Ended,
            snapshot.AncsUid,
            snapshot.RemoteLabel,
            snapshot.DisplayName,
            _clock.UtcNow));
    }

    private void CancelEndDebounce()
    {
        Interlocked.Increment(ref _endDebounceGeneration);
        CancellationTokenSource? cts = Interlocked.Exchange(ref _endDebounceCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }

    private static bool TryMap(
        AncsNotification notification,
        out CallPhase phase,
        out string remoteLabel)
    {
        phase = CallPhase.Idle;
        remoteLabel = notification.Title?.Trim() ?? string.Empty;
        string message = notification.Message?.Trim() ?? string.Empty;
        bool phoneApp = string.Equals(
            notification.AppIdentifier,
            AncsCategories.MobilePhoneAppId,
            StringComparison.OrdinalIgnoreCase);

        if (notification.CategoryId == AncsCategories.MissedCall ||
            (phoneApp && message.Contains("Missed", StringComparison.OrdinalIgnoreCase)))
        {
            phase = CallPhase.Missed;
            return true;
        }

        if (notification.CategoryId == AncsCategories.IncomingCall || phoneApp)
        {
            if (message.Contains("Active", StringComparison.OrdinalIgnoreCase))
            {
                phase = CallPhase.Active;
                return true;
            }

            if (message.Contains("Incoming", StringComparison.OrdinalIgnoreCase) ||
                notification.CategoryId == AncsCategories.IncomingCall)
            {
                phase = CallPhase.Ringing;
                return true;
            }
        }

        return false;
    }

    private string ResolveDisplayName(string remoteLabel)
    {
        if (string.IsNullOrWhiteSpace(remoteLabel))
        {
            return string.Empty;
        }

        string? resolved = _contacts.Book.ResolveDisplayName(remoteLabel);
        return string.IsNullOrWhiteSpace(resolved) ? remoteLabel : resolved;
    }

    private void Set(PhoneCall call)
    {
        lock (_gate)
        {
            if (_current.Phase == call.Phase &&
                _current.AncsUid == call.AncsUid &&
                string.Equals(_current.RemoteLabel, call.RemoteLabel, StringComparison.Ordinal) &&
                string.Equals(_current.DisplayName, call.DisplayName, StringComparison.Ordinal))
            {
                return;
            }

            _current = call;
        }

        CallChanged?.Invoke(call);
    }
}
