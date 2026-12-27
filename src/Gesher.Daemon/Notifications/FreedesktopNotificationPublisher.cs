using Gesher.Application.Calls;
using Gesher.Application.Notifications;
using Gesher.Application.Ports;
using Gesher.Application.Session;
using Gesher.Contracts.Text;
using Gesher.Core.Calls;
using Gesher.Core.Notifications;
using Tmds.DBus.Protocol;

namespace Gesher.Daemon.Notifications;

public sealed class FreedesktopNotificationPublisher : IAsyncDisposable
{
    private const string Service = "org.freedesktop.Notifications";
    private const string ObjectPath = "/org/freedesktop/Notifications";
    private const string Interface = "org.freedesktop.Notifications";

    private readonly AncsNotificationService _notifications;
    private readonly CallEventService _calls;
    private readonly SessionController _session;
    private readonly IScreenLockProbe _screenLock;
    private readonly AppNotificationCoalescer _coalescer;
    private readonly DBusConnection _connection;
    private readonly object _gate = new();
    private IDisposable? _actionSubscription;
    private IDisposable? _closedSubscription;
    private IDisposable? _screenSubscription;
    private readonly Dictionary<uint, bool> _bannerCalls = [];
    private readonly HashSet<uint> _previews = [];
    private long _lockGeneration;
    private bool _screenSaverActive;
    private uint _callNotificationId;
    private bool _started;

    public FreedesktopNotificationPublisher(
        AncsNotificationService notifications,
        CallEventService calls,
        SessionController session,
        IScreenLockProbe screenLock)
        : this(notifications, calls, session, screenLock, DBusAddress.Session!) { }

    internal FreedesktopNotificationPublisher(
        AncsNotificationService notifications,
        CallEventService calls,
        SessionController session,
        IScreenLockProbe screenLock,
        string address)
    {
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _calls = calls ?? throw new ArgumentNullException(nameof(calls));
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _screenLock = screenLock ?? throw new ArgumentNullException(nameof(screenLock));
        _coalescer = new AppNotificationCoalescer();
        _connection = new DBusConnection(address);
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_started)
        {
            return;
        }

        await _connection.ConnectAsync();
        MatchRule actionRule = new()
        {
            Type = MessageType.Signal,
            Sender = Service,
            Interface = Interface,
            Member = "ActionInvoked",
            Path = ObjectPath
        };
        _actionSubscription = await _connection.AddMatchAsync(
            actionRule,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                uint id = reader.ReadUInt32();
                string key = reader.ReadString();
                return (id, key);
            },
            notification =>
            {
                if (notification.HasValue)
                {
                    _ = OnActionInvokedAsync(notification.Value.id, notification.Value.key);
                }
            },
            false,
            ObserverFlags.None,
            null);

        MatchRule closedRule = new()
        {
            Type = MessageType.Signal,
            Sender = Service,
            Interface = Interface,
            Member = "NotificationClosed",
            Path = ObjectPath
        };
        _closedSubscription = await _connection.AddMatchAsync(
            closedRule,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                uint id = reader.ReadUInt32();
                _ = reader.ReadUInt32();
                return id;
            },
            id =>
            {
                if (id.HasValue)
                {
                    OnNotificationClosed(id.Value);
                }
            },
            false,
            ObserverFlags.None,
            null);

        _screenSubscription = await _connection.AddMatchAsync(
            new MatchRule
            {
                Type = MessageType.Signal,
                Sender = "org.gnome.ScreenSaver",
                Interface = "org.gnome.ScreenSaver",
                Path = "/org/gnome/ScreenSaver",
                Member = "ActiveChanged"
            },
            static (Message message, object? _) => message.GetBodyReader().ReadBool(),
            active =>
            {
                if (active.HasValue)
                {
                    OnScreenChanged(active.Value);
                }
            },
            false, ObserverFlags.None, null);

        _session.DesktopBannersChanged += OnBannersChanged;
        _notifications.NotificationAdded += OnNotificationAdded;
        _calls.CallChanged += OnCallChanged;
        _started = true;
    }

    public ValueTask DisposeAsync()
    {
        if (_started)
        {
            _session.DesktopBannersChanged -= OnBannersChanged;
            _notifications.NotificationAdded -= OnNotificationAdded;
            _calls.CallChanged -= OnCallChanged;
        }

        _actionSubscription?.Dispose();
        _closedSubscription?.Dispose();
        _screenSubscription?.Dispose();
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }

    private bool BannersEnabled(bool call) =>
        call ? _notifications.Apps.Banners.Calls : _notifications.Apps.Banners.Apps;

    private void OnBannersChanged()
    {
        uint[] ids;
        lock (_gate)
        {
            ids = _bannerCalls.Where(pair => !BannersEnabled(pair.Value)).Select(pair => pair.Key).ToArray();
            foreach (uint id in ids)
            {
                _bannerCalls.Remove(id);
                _previews.Remove(id);
            }

            if (!BannersEnabled(true))
            {
                _callNotificationId = 0;
            }
        }

        if (!BannersEnabled(false))
        {
            _coalescer.Clear();
        }

        foreach (uint id in ids)
        {
            _ = CloseNotificationAsync(id);
        }
    }

    private void OnNotificationAdded(AncsNotification notification)
    {
        if (!BannersEnabled(false) || IsCallNotification(notification))
        {
            return;
        }

        _ = PublishCoalescedAsync(notification);
    }

    private void OnCallChanged(PhoneCall call)
    {
        if (BannersEnabled(true))
        {
            _ = HandleCallChangedAsync(call);
        }
    }

    private void OnScreenChanged(bool active)
    {
        uint[] ids;
        lock (_gate)
        {
            _screenSaverActive = active;
            if (!active)
            {
                return;
            }

            _lockGeneration++;
            ids = [.. _previews];
            _previews.Clear();
            _callNotificationId = 0;
        }

        _coalescer.Clear();
        foreach (uint id in ids)
        {
            _ = CloseNotificationAsync(id);
        }
    }

    private void OnNotificationClosed(uint id)
    {
        lock (_gate)
        {
            _bannerCalls.Remove(id);
            _previews.Remove(id);
            if (_callNotificationId == id)
            {
                _callNotificationId = 0;
            }
        }

        _coalescer.ForgetByNotificationId(id);
    }

    private async Task<bool> IsHiddenAsync()
    {
        bool locked = await _screenLock.IsLockedAsync(CancellationToken.None);
        lock (_gate)
        {
            return locked || _screenSaverActive;
        }
    }

    private async Task PublishCoalescedAsync(AncsNotification notification)
    {
        try
        {
            string appName = _notifications.ResolveAppDisplayName(notification.AppIdentifier);
            string title = PlainText.Sanitize(notification.Title);
            string message = PlainText.Sanitize(notification.Message);
            bool locked = await IsHiddenAsync();
            if (locked)
            {
                (string summary, string body) = DesktopNotificationPrivacy.ForApp(
                    screenLocked: true,
                    appName,
                    title,
                    message);
                await PublishAsync(summary, body, actions: [], sticky: false, replacesId: 0, hidden: true);
                return;
            }

            AppNotificationCoalescer.PublishPlan plan = _coalescer.Plan(
                notification.AppIdentifier,
                appName,
                title,
                message);
            (string safeSummary, string safeBody) = DesktopNotificationPrivacy.ForApp(
                screenLocked: false,
                appName,
                plan.Summary,
                plan.Body);
            uint id = await PublishAsync(
                safeSummary,
                safeBody,
                actions: [],
                sticky: false,
                plan.ReplacesId);
            _coalescer.Remember(plan.AppIdentifier, id);
        }
        catch (Exception)
        {
        }
    }

    private async Task HandleCallChangedAsync(PhoneCall call)
    {
        try
        {
            if (call.Phase == CallPhase.Ringing)
            {
                uint replaces;
                lock (_gate)
                {
                    replaces = _callNotificationId;
                }

                bool locked = await IsHiddenAsync();
                (string summary, string body) = DesktopNotificationPrivacy.ForCall(
                    locked,
                    CallBannerCopy.CallerLabel(call),
                    CallBannerCopy.Body(CallPhase.Ringing));
                uint id = await PublishAsync(
                    summary,
                    body,
                    locked ? [] : CallBannerCopy.Actions(CallPhase.Ringing),
                    sticky: true,
                    replaces, hidden: locked, call: true);
                lock (_gate)
                {
                    _callNotificationId = id;
                }

                return;
            }

            if (call.Phase == CallPhase.Active)
            {
                uint replaces;
                lock (_gate)
                {
                    replaces = _callNotificationId;
                }

                bool locked = await IsHiddenAsync();
                (string summary, string body) = DesktopNotificationPrivacy.ForCall(
                    locked,
                    CallBannerCopy.CallerLabel(call),
                    CallBannerCopy.Body(CallPhase.Active));
                uint id = await PublishAsync(
                    summary,
                    body,
                    locked ? [] : CallBannerCopy.Actions(CallPhase.Active),
                    sticky: true,
                    replaces, hidden: locked, call: true);
                lock (_gate)
                {
                    _callNotificationId = id;
                }

                return;
            }

            uint closeId;
            lock (_gate)
            {
                closeId = _callNotificationId;
                _callNotificationId = 0;
            }

            if (closeId != 0)
            {
                await CloseNotificationAsync(closeId);
            }

            if (call.Phase == CallPhase.Missed)
            {
                bool locked = await IsHiddenAsync();
                (string summary, string body) = DesktopNotificationPrivacy.ForCall(
                    locked,
                    CallBannerCopy.CallerLabel(call),
                    CallBannerCopy.Body(CallPhase.Missed));
                await PublishAsync(
                    summary,
                    body,
                    locked ? [] : CallBannerCopy.Actions(CallPhase.Missed),
                    sticky: false,
                    replacesId: 0, hidden: locked, call: true);
            }
        }
        catch (Exception)
        {
        }
    }

    private async Task OnActionInvokedAsync(uint id, string key)
    {
        if (!BannersEnabled(true) || await IsHiddenAsync())
        {
            return;
        }

        uint callId;
        lock (_gate)
        {
            callId = _callNotificationId;
        }

        if (id != callId || callId == 0)
        {
            return;
        }

        if (string.Equals(key, CallBannerCopy.AnswerAction, StringComparison.Ordinal))
        {
            _ = _session.AnswerCallAsync(CancellationToken.None);
        }
        else if (string.Equals(key, CallBannerCopy.DeclineAction, StringComparison.Ordinal))
        {
            _ = _session.RejectCallAsync(CancellationToken.None);
        }
    }

    private async Task<uint> PublishAsync(
        string summary,
        string body,
        string[] actions,
        bool sticky,
        uint replacesId,
        bool hidden = false,
        bool call = false)
    {
        long generation;
        lock (_gate)
        {
            if (!BannersEnabled(call) || (!hidden && _screenSaverActive))
            {
                return 0;
            }

            generation = _lockGeneration;
        }

        Dictionary<string, VariantValue> hints = new(StringComparer.Ordinal)
        {
            ["urgency"] = VariantValue.Byte(sticky ? (byte)2 : (byte)1),
            ["category"] = VariantValue.String(sticky ? "call.incoming" : "im")
        };
        if (sticky)
        {
            hints["resident"] = VariantValue.Bool(true);
            hints["transient"] = VariantValue.Bool(false);
        }

        MessageBuffer request;
        {
            MessageWriter writer = _connection.GetMessageWriter();
            try
            {
                writer.WriteMethodCallHeader(
                    destination: Service,
                    path: ObjectPath,
                    @interface: Interface,
                    signature: "susssasa{sv}i",
                    member: "Notify");
                writer.WriteString("Gesher");
                writer.WriteUInt32(replacesId);
                writer.WriteString("phone");
                writer.WriteString(summary);
                writer.WriteString(body);
                writer.WriteArray(actions);
                writer.WriteDictionary(hints);
                writer.WriteInt32(sticky ? 0 : -1);
                request = writer.CreateMessage();
            }
            finally
            {
                writer.Dispose();
            }
        }

        uint id = await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadUInt32(),
            null);
        lock (_gate)
        {
            _previews.Remove(replacesId);
            _bannerCalls.Remove(replacesId);
            if (id == 0)
            {
                return 0;
            }

            if (BannersEnabled(call) && (hidden || generation == _lockGeneration))
            {
                _bannerCalls[id] = call;
                if (!hidden)
                {
                    _previews.Add(id);
                }

                return id;
            }
        }

        await CloseNotificationAsync(id);
        return 0;
    }

    private async Task CloseNotificationAsync(uint id)
    {
        MessageBuffer request;
        {
            MessageWriter writer = _connection.GetMessageWriter();
            try
            {
                writer.WriteMethodCallHeader(
                    destination: Service,
                    path: ObjectPath,
                    @interface: Interface,
                    signature: "u",
                    member: "CloseNotification");
                writer.WriteUInt32(id);
                request = writer.CreateMessage();
            }
            finally
            {
                writer.Dispose();
            }
        }

        try
        {
            await _connection.CallMethodAsync(request);
        }
        catch (Exception)
        {
        }
    }

    private static bool IsCallNotification(AncsNotification notification)
    {
        if (notification.CategoryId is AncsCategories.IncomingCall or AncsCategories.MissedCall)
        {
            return true;
        }

        if (!string.Equals(notification.AppIdentifier, AncsCategories.MobilePhoneAppId, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string message = notification.Message ?? string.Empty;
        return message.Contains("Incoming", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("Active", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("Missed", StringComparison.OrdinalIgnoreCase);
    }

}
