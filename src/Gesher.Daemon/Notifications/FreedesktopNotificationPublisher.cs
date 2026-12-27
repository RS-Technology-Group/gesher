using Gesher.Application.Localization;
using Gesher.Application.Calls;
using Gesher.Application.Notifications;
using Gesher.Application.Ports;
using Gesher.Application.Session;
using Gesher.Contracts.Text;
using Gesher.Contracts.V1;
using Gesher.Core.Calls;
using Gesher.Core.Notifications;
using Tmds.DBus.Protocol;

namespace Gesher.Daemon.Notifications;

public sealed class FreedesktopNotificationPublisher : IAsyncDisposable
{
    private const string Service = "org.freedesktop.Notifications";
    private const string ObjectPath = "/org/freedesktop/Notifications";
    private const string Interface = "org.freedesktop.Notifications";
    private const string DefaultAction = "default";

    private readonly AncsNotificationService _notifications;
    private readonly CallEventService _calls;
    private readonly SessionController _session;
    private readonly IScreenLockProbe _screenLock;
    private readonly AppNotificationCoalescer _coalescer;
    private readonly AppIconResolver _icons;
    private readonly DBusConnection _connection;
    private readonly object _gate = new();
    private IDisposable? _actionSubscription;
    private IDisposable? _tokenSubscription;
    private IDisposable? _closedSubscription;
    private IDisposable? _screenSubscription;
    private enum BannerKind { App, Call, Connection }

    private readonly Dictionary<uint, BannerKind> _bannerKinds = [];
    private readonly TimeSpan _connectionDelay;
    private long _linkGeneration;
    private bool _stableConnection;
    private uint _connectionBanner;
    private readonly HashSet<uint> _previews = [];
    private readonly ActivationTargets _targets = new();
    private readonly Dictionary<uint, string> _windowTokens = [];
    private readonly Dictionary<uint, HashSet<uint>> _bannerSources = [];
    private readonly HashSet<uint> _removedSources = [];
    private long _lockGeneration;
    private bool _screenSaverActive;
    private uint _callNotificationId;
    private bool _started;

    public FreedesktopNotificationPublisher(
        AncsNotificationService notifications,
        CallEventService calls,
        SessionController session,
        IScreenLockProbe screenLock,
        AppIconResolver icons)
        : this(notifications, calls, session, screenLock, DBusAddress.Session!, icons) { }

    internal FreedesktopNotificationPublisher(
        AncsNotificationService notifications,
        CallEventService calls,
        SessionController session,
        IScreenLockProbe screenLock,
        string address,
        AppIconResolver? icons = null,
        TimeSpan? connectionDelay = null)
    {
        _connectionDelay = connectionDelay ?? TimeSpan.FromSeconds(3);
        _icons = icons ?? new AppIconResolver([]);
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

        // Sent just before ActionInvoked. It lets the app take focus on Wayland.
        _tokenSubscription = await _connection.AddMatchAsync(
            new MatchRule
            {
                Type = MessageType.Signal,
                Sender = Service,
                Interface = Interface,
                Member = "ActivationToken",
                Path = ObjectPath
            },
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return (Id: reader.ReadUInt32(), Token: reader.ReadString());
            },
            token =>
            {
                if (token.HasValue)
                {
                    lock (_gate)
                    {
                        if (_bannerKinds.ContainsKey(token.Value.Id))
                        {
                            _windowTokens[token.Value.Id] = token.Value.Token;
                        }
                    }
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
        _session.NotificationAppChanged += OnAppChanged;
        _notifications.NotificationAdded += OnNotificationAdded;
        _notifications.NotificationRemoved += OnNotificationRemoved;
        _calls.CallChanged += OnCallChanged;
        _stableConnection = _session.SessionState.PhoneConnected;
        _session.SessionState.LinkChanged += OnLinkChanged;
        _started = true;
    }

    public ValueTask DisposeAsync()
    {
        if (_started)
        {
            _session.DesktopBannersChanged -= OnBannersChanged;
            _session.NotificationAppChanged -= OnAppChanged;
            _notifications.NotificationAdded -= OnNotificationAdded;
            _notifications.NotificationRemoved -= OnNotificationRemoved;
            _calls.CallChanged -= OnCallChanged;
            _session.SessionState.LinkChanged -= OnLinkChanged;
            lock (_gate)
            {
                _linkGeneration++;
            }
        }

        _actionSubscription?.Dispose();
        _tokenSubscription?.Dispose();
        _closedSubscription?.Dispose();
        _screenSubscription?.Dispose();
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }

    private bool BannersEnabled(BannerKind kind) => kind switch
    {
        BannerKind.Call => _notifications.Apps.Banners.Calls,
        BannerKind.Connection => _notifications.Apps.Banners.Connections,
        _ => _notifications.Apps.Banners.Apps
    };

    private static BannerKind KindOf(ActivationTarget target) =>
        target.IsCall ? BannerKind.Call :
        target.Kind == AppActivation.Status ? BannerKind.Connection : BannerKind.App;

    public string ResolveIcon(string appIdentifier) => _icons.Resolve(_notifications.Apps, appIdentifier);

    /// <summary>Exchanges the code from a click for its destination. Checks the lock and preferences again.</summary>
    public async Task<(string Kind, string Key)> ResolveActivationAsync(string code)
    {
        ActivationTarget? target = _targets.Redeem(code, DateTimeOffset.UtcNow);
        if (await IsHiddenAsync() || (target is not null && !BannersEnabled(KindOf(target))))
        {
            return (AppActivation.None, string.Empty);
        }

        if (target is null || !_targets.IsCurrent(target, _calls.Current))
        {
            return (AppActivation.Status, string.Empty);
        }

        return target.Kind switch
        {
            AppActivation.Message when _session.Messages.Inbox.Snapshot
                .Any(item => item.Handle == $"ancs:{target.Uid}") => (target.Kind, $"ancs:{target.Uid}"),
            AppActivation.Notification when _notifications.Inbox.Snapshot
                .Any(item => item.Uid == target.Uid) =>
                (target.Kind, target.Uid.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            AppActivation.Call => (target.Kind, string.Empty),
            _ => (AppActivation.Status, string.Empty)
        };
    }

    private void OnLinkChanged(PhoneLinkChange change)
    {
        bool connected = change == PhoneLinkChange.Connected;
        long generation;
        uint close = 0;
        bool notify;
        lock (_gate)
        {
            if (!connected)
            {
                // The next connection can reuse notification identifiers.
                _targets.OnDisconnected();
                _bannerSources.Clear();
                _removedSources.Clear();
            }

            // Invalidate any pending banner, including a Notify request already in flight.
            generation = ++_linkGeneration;
            notify = change != PhoneLinkChange.Reset && !_screenSaverActive && BannersEnabled(BannerKind.Connection);
            if (!notify)
            {
                _stableConnection = connected;
                close = _connectionBanner;
                if (close != 0)
                {
                    ForgetBannerUnlocked(close);
                }
            }
            else if (connected == _stableConnection)
            {
                return;
            }
        }

        if (notify)
        {
            _ = PublishStableConnectionAsync(connected, generation);
        }
        else if (close != 0)
        {
            _ = CloseNotificationAsync(close);
        }
    }

    private async Task PublishStableConnectionAsync(bool connected, long generation)
    {
        try
        {
            bool hidden = await IsHiddenAsync();
            await Task.Delay(_connectionDelay);
            uint replaces;
            lock (_gate)
            {
                if (generation != _linkGeneration)
                {
                    return;
                }

                _stableConnection = connected;
                replaces = _connectionBanner;
            }

            if (hidden || await IsHiddenAsync())
            {
                return;
            }

            await PublishAsync(
                connected ? BannerText.Connected : BannerText.Disconnected,
                connected ? BannerText.ConnectionReady : BannerText.ConnectionLost,
                [], sticky: false, replacesId: replaces, kind: BannerKind.Connection,
                linkGeneration: generation, target: _targets.Create(AppActivation.Status));
        }
        catch (Exception)
        {
            // A missing notification server must not interrupt the Bluetooth session.
        }
    }

    private void ForgetBannerUnlocked(uint id)
    {
        if (_connectionBanner == id)
        {
            _connectionBanner = 0;
        }

        _bannerKinds.Remove(id);
        _previews.Remove(id);
        _windowTokens.Remove(id);
        _bannerSources.Remove(id);
        _targets.Forget(id);
    }

    /// <summary>The visible banner may have an old name or a preview that is now off.</summary>
    private void OnAppChanged(string appIdentifier)
    {
        uint id = _coalescer.Forget(appIdentifier);
        if (id == 0)
        {
            return;
        }

        lock (_gate)
        {
            ForgetBannerUnlocked(id);
        }

        _ = CloseNotificationAsync(id);
    }

    private void OnBannersChanged()
    {
        uint[] ids;
        lock (_gate)
        {
            if (!BannersEnabled(BannerKind.Connection))
            {
                _linkGeneration++;
                _stableConnection = _session.SessionState.PhoneConnected;
            }
            ids = _bannerKinds.Where(pair => !BannersEnabled(pair.Value)).Select(pair => pair.Key).ToArray();
            foreach (uint id in ids)
            {
                ForgetBannerUnlocked(id);
            }

            if (!BannersEnabled(BannerKind.Call))
            {
                _callNotificationId = 0;
            }
        }

        if (!BannersEnabled(BannerKind.App))
        {
            _coalescer.Clear();
        }

        foreach (uint id in ids)
        {
            _ = CloseNotificationAsync(id);
        }
    }

    /// <summary>Closes a banner after everything it shows was read or dismissed.</summary>
    private void OnNotificationRemoved(uint uid)
    {
        uint[] ids;
        lock (_gate)
        {
            _removedSources.Add(uid);
            foreach (HashSet<uint> sources in _bannerSources.Values)
            {
                sources.Remove(uid);
            }

            ids = _bannerSources.Where(pair => pair.Value.Count == 0).Select(pair => pair.Key).ToArray();
            foreach (uint id in ids)
            {
                ForgetBannerUnlocked(id);
            }
        }

        foreach (uint id in ids)
        {
            _coalescer.ForgetByNotificationId(id);
            _ = CloseNotificationAsync(id);
        }
    }

    private void OnNotificationAdded(AncsNotification notification)
    {
        lock (_gate)
        {
            _removedSources.Remove(notification.Uid);
        }

        if (notification.PreExisting || !BannersEnabled(BannerKind.App) || IsCallNotification(notification) ||
            !_notifications.Apps.GetPreferences(notification.AppIdentifier).ShowBanners)
        {
            return;
        }

        bool sms = notification.AppIdentifier is "com.apple.MobileSMS" or "com.apple.iMessage";
        _ = PublishCoalescedAsync(
            notification,
            _targets.Create(sms ? AppActivation.Message : AppActivation.Notification, notification.Uid));
    }

    private void OnCallChanged(PhoneCall call)
    {
        _targets.OnCallChanged(call);
        if (BannersEnabled(BannerKind.Call))
        {
            ActivationTarget target = _targets.Create(
                call.Phase == CallPhase.Missed ? AppActivation.Status : AppActivation.Call, isCall: true);
            _ = HandleCallChangedAsync(call, target);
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
            _linkGeneration++;
            _stableConnection = _session.SessionState.PhoneConnected;
            _connectionBanner = 0;
            ids = [.. _previews];
            foreach (uint id in ids)
            {
                _bannerSources.Remove(id);
            }

            _previews.Clear();
            _windowTokens.Clear();
            _targets.Clear();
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
            ForgetBannerUnlocked(id);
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

    private async Task PublishCoalescedAsync(AncsNotification notification, ActivationTarget target)
    {
        try
        {
            string appName = _notifications.ResolveAppDisplayName(notification.AppIdentifier);
            string title = PlainText.Sanitize(notification.Title);
            string message = PlainText.Sanitize(notification.Message);
            string icon = _icons.Resolve(_notifications.Apps, notification.AppIdentifier);
            bool locked = await IsHiddenAsync();
            if (locked)
            {
                (string summary, string body) = DesktopNotificationPrivacy.ForApp(
                    screenLocked: true,
                    appName,
                    title,
                    message);
                await PublishAsync(summary, body, actions: [], sticky: false, replacesId: 0, hidden: true,
                    source: notification.Uid, appName: appName, icon: icon);
                return;
            }

            AppNotificationCoalescer.PublishPlan plan = _coalescer.Plan(
                notification.AppIdentifier,
                appName,
                title,
                message,
                _notifications.Apps.GetPreferences(notification.AppIdentifier).ShowPreview);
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
                plan.ReplacesId,
                target: target,
                source: notification.Uid,
                appName: appName,
                icon: icon);
            _coalescer.Remember(plan.AppIdentifier, id);
        }
        catch (Exception)
        {
        }
    }

    private async Task HandleCallChangedAsync(PhoneCall call, ActivationTarget target)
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
                    replaces, hidden: locked, kind: BannerKind.Call, target: target);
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
                    replaces, hidden: locked, kind: BannerKind.Call, target: target);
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
                    replacesId: 0, hidden: locked, kind: BannerKind.Call, target: target, source: call.AncsUid);
            }
        }
        catch (Exception)
        {
        }
    }

    private async Task OnActionInvokedAsync(uint id, string key)
    {
        // Read these before waiting: the desktop closes the banner right after the click.
        ActivationTarget? target = _targets.Find(id);
        string? windowToken;
        lock (_gate)
        {
            _windowTokens.Remove(id, out windowToken);
        }

        if (string.Equals(key, DefaultAction, StringComparison.Ordinal))
        {
            await OpenAppAsync(target, windowToken);
            return;
        }

        if (!BannersEnabled(BannerKind.Call) || await IsHiddenAsync())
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

    private async Task OpenAppAsync(ActivationTarget? target, string? windowToken)
    {
        if (target is null || !BannersEnabled(KindOf(target)) || await IsHiddenAsync())
        {
            return;
        }

        Dictionary<string, VariantValue> platformData = new(StringComparer.Ordinal);
        if (!string.IsNullOrEmpty(windowToken))
        {
            platformData["activation-token"] = VariantValue.String(windowToken);
            platformData["desktop-startup-id"] = VariantValue.String(windowToken);
        }

        // The session bus starts the app when it is closed and reuses the running one otherwise.
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: AppActivation.Service,
                path: AppActivation.Path,
                @interface: "org.freedesktop.Application",
                signature: "sava{sv}",
                member: "ActivateAction");
            writer.WriteString(AppActivation.OpenTargetAction);
            writer.WriteArray(new[] { VariantValue.String(_targets.Issue(target, DateTimeOffset.UtcNow)) });
            writer.WriteDictionary(platformData);
            request = writer.CreateMessage();
        }

        try
        {
            await _connection.CallMethodAsync(request);
        }
        catch (DBusExceptionBase)
        {
            // Without the package, nothing can start a closed app.
        }
    }

    private async Task<uint> PublishAsync(
        string summary,
        string body,
        string[] actions,
        bool sticky,
        uint replacesId,
        bool hidden = false,
        BannerKind kind = BannerKind.App,
        long linkGeneration = 0,
        ActivationTarget? target = null,
        uint? source = null,
        string? appName = null,
        string? icon = null)
    {
        // A hidden banner has no click target, so nothing opens later, after the screen unlocks.
        if (hidden)
        {
            target = null;
        }

        if (target is not null)
        {
            actions = [DefaultAction, BannerText.Open, .. actions];
        }

        long generation;
        lock (_gate)
        {
            if (!BannersEnabled(kind) || (!hidden && _screenSaverActive) ||
                (kind == BannerKind.Connection && linkGeneration != _linkGeneration))
            {
                return 0;
            }

            generation = _lockGeneration;
        }

        Dictionary<string, VariantValue> hints = new(StringComparer.Ordinal)
        {
            ["urgency"] = VariantValue.Byte(sticky ? (byte)2 : (byte)1),
            ["category"] = VariantValue.String(kind == BannerKind.Connection ? "device" : sticky ? "call.incoming" : "im")
        };
        // The header icon is small and one color. Show a real logo next to the text too.
        if (icon is not null && icon != AppIcons.Fallback && !icon.EndsWith("-symbolic", StringComparison.Ordinal))
        {
            hints["image-path"] = VariantValue.String(icon);
        }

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
                // The desktop shows this name and icon above the text.
                string safeName = PlainText.Sanitize(appName);
                writer.WriteString(safeName.Length == 0 ? "Gesher" : $"{safeName} · Gesher");
                writer.WriteUInt32(replacesId);
                writer.WriteString(icon ?? AppIcons.Fallback);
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
            HashSet<uint> sources = _bannerSources.GetValueOrDefault(replacesId) ?? [];
            ForgetBannerUnlocked(replacesId);
            if (id == 0)
            {
                return 0;
            }

            if (source is { } uid && !_removedSources.Contains(uid))
            {
                sources.Add(uid);
            }

            // The iPhone may have removed it while the desktop was showing the banner.
            bool gone = source is not null && sources.Count == 0;
            if (!gone && BannersEnabled(kind) &&
                (kind != BannerKind.Connection || linkGeneration == _linkGeneration) && (hidden || generation == _lockGeneration))
            {
                if (source is not null)
                {
                    _bannerSources[id] = sources;
                }

                _bannerKinds[id] = kind;
                if (kind == BannerKind.Connection)
                {
                    _connectionBanner = id;
                }
                if (!hidden)
                {
                    _previews.Add(id);
                }

                if (target is not null)
                {
                    _targets.Bind(id, target);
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
