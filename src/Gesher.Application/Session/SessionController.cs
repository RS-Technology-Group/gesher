using Gesher.Application.Authorization;
using Gesher.Application.Calls;
using Gesher.Application.Contacts;
using Gesher.Application.Enrollment;
using Gesher.Application.Messages;
using Gesher.Application.Notifications;
using Gesher.Application.Persistence;
using Gesher.Application.Ports;
using Gesher.Core.Authorization;
using Gesher.Core.Calls;
using Gesher.Core.Contacts;
using Gesher.Core.Devices;
using Gesher.Core.Notifications;

namespace Gesher.Application.Session;

public sealed class SessionController
{
    private readonly EnrollmentService _enrollment;
    private readonly PhoneSessionState _sessionState;
    private readonly ExclusivePhoneRegistry _registry;
    private readonly IDeviceInventory _deviceInventory;
    private readonly ResourceAuthorizationService _authorization;
    private readonly ContactSyncService _contacts;
    private readonly MessageSyncService _messages;
    private readonly AncsNotificationService _notifications;
    private readonly CallEventService _calls;
    private readonly IAncsClient _ancs;
    private readonly ICallAudioRouter _callAudio;
    private readonly IClock _clock;
    private readonly SemaphoreSlim _catalogGate = new(1, 1);
    private readonly FileAppCatalogStore _appCatalogStore;
    private readonly IPostPairWarmup _postPairWarmup;
    private readonly IBondManager _bonds;
    private readonly IUserSuspendStore _suspendStore;
    private readonly AutoReconnector? _autoReconnect;
    private CancellationTokenSource? _manualReconnectCts;
    private readonly object _hydrateGate = new();
    private CancellationTokenSource? _hydrateCts;
    private Task? _hydrateTask;
    private DateTimeOffset _lastAuthRefreshUtc = DateTimeOffset.MinValue;
    private static readonly TimeSpan AuthRefreshWhenOk = TimeSpan.FromSeconds(45);
    private static readonly TimeSpan AuthRefreshWhenNeeds = TimeSpan.FromSeconds(15);

    public SessionController(
        EnrollmentService enrollment,
        PhoneSessionState sessionState,
        ExclusivePhoneRegistry registry,
        IDeviceInventory deviceInventory,
        ResourceAuthorizationService authorization,
        ContactSyncService contacts,
        MessageSyncService messages,
        AncsNotificationService notifications,
        CallEventService calls,
        IAncsClient ancs,
        ICallAudioRouter callAudio,
        IClock clock,
        FileAppCatalogStore appCatalogStore,
        IBondManager bonds,
        IUserSuspendStore? suspendStore = null,
        IPostPairWarmup? postPairWarmup = null,
        AutoReconnector? autoReconnect = null)
    {
        _enrollment = enrollment ?? throw new ArgumentNullException(nameof(enrollment));
        _sessionState = sessionState ?? throw new ArgumentNullException(nameof(sessionState));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _deviceInventory = deviceInventory ?? throw new ArgumentNullException(nameof(deviceInventory));
        _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
        _contacts = contacts ?? throw new ArgumentNullException(nameof(contacts));
        _messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _calls = calls ?? throw new ArgumentNullException(nameof(calls));
        _ancs = ancs ?? throw new ArgumentNullException(nameof(ancs));
        _callAudio = callAudio ?? throw new ArgumentNullException(nameof(callAudio));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _appCatalogStore = appCatalogStore ?? throw new ArgumentNullException(nameof(appCatalogStore));
        _bonds = bonds ?? throw new ArgumentNullException(nameof(bonds));
        _suspendStore = suspendStore ?? NullUserSuspendStore.Instance;
        _postPairWarmup = postPairWarmup ?? NullPostPairWarmup.Instance;
        _autoReconnect = autoReconnect;
    }

    public async Task RestoreUserSuspendAsync(CancellationToken cancellationToken)
    {
        if (_registry.Current is null)
        {
            await _suspendStore.SetSuspendedAsync(false, cancellationToken);
            return;
        }

        if (await _suspendStore.IsSuspendedAsync(cancellationToken))
        {
            _sessionState.SuspendByUser();
        }
    }

    public EnrollmentService Enrollment => _enrollment;

    public PhoneSessionState SessionState => _sessionState;

    public ResourceAuthorizationService Authorization => _authorization;

    public ContactSyncService Contacts => _contacts;

    public MessageSyncService Messages => _messages;

    public AncsNotificationService Notifications => _notifications;

    public CallEventService Calls => _calls;

    public PhoneCall CurrentCall => _calls.Current;

    public async Task SyncRegisteredConnectionAsync(CancellationToken cancellationToken)
    {
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            await ClearSessionMemoryAsync(cancellationToken);
            return;
        }

        if (_sessionState.UserSuspended)
        {
            await TearDownLinkAsync(cancellationToken);
            return;
        }

        DiscoveredDevice? device = await _deviceInventory.FindByDeviceIdAsync(registration.DeviceId, cancellationToken);
        bool connected = device?.Connected == true;
        _sessionState.SetConnected(connected);
        if (!connected)
        {
            await TearDownLinkAsync(cancellationToken);
            return;
        }

        await HydrateLinkAsync(cancellationToken);
    }

    public Task HandleRegisteredLinkUpAsync(CancellationToken cancellationToken)
    {
        if (_sessionState.UserSuspended)
        {
            return Task.CompletedTask;
        }

        _sessionState.SetConnected(true);
        StartHydrate(cancellationToken);
        return Task.CompletedTask;
    }

    public Task HandleRegisteredLinkDownAsync(CancellationToken cancellationToken)
    {
        _sessionState.SetConnected(false);
        return TearDownLinkAsync(cancellationToken);
    }

    public Task<bool> RequestConnectAsync(CancellationToken cancellationToken) =>
        _enrollment.RequestConnectAsync(cancellationToken);

    public Task<bool> AcceptConsentAsync(CancellationToken cancellationToken) =>
        _enrollment.AcceptConsentAndOpenWindowAsync(cancellationToken);

    public Task<bool> CancelEnrollmentAsync(CancellationToken cancellationToken) =>
        _enrollment.CancelAsync(cancellationToken);

    public async Task<bool> ConfirmDeviceAsync(CancellationToken cancellationToken)
    {
        if (!await _enrollment.ConfirmDeviceAsync(cancellationToken))
        {
            return false;
        }

        await HydrateLinkAsync(cancellationToken);
        _ = RunPostPairWarmupAsync();
        return true;
    }

    private async Task RunPostPairWarmupAsync()
    {
        try
        {
            await _postPairWarmup.RunAsync(CancellationToken.None);
        }
        catch
        {
        }
    }

    public Task<bool> RejectDeviceAsync(CancellationToken cancellationToken) =>
        _enrollment.RejectDeviceAsync(cancellationToken);

    public async Task<bool> ForgetPhoneAsync(CancellationToken cancellationToken)
    {
        await CancelReconnectAsync();
        await ClearSessionMemoryAsync(cancellationToken);
        await _suspendStore.SetSuspendedAsync(false, cancellationToken);
        return await _enrollment.ForgetPhoneAsync(cancellationToken);
    }

    public async Task<bool> DisconnectAsync(CancellationToken cancellationToken)
    {
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return false;
        }

        await TearDownLinkAsync(cancellationToken);
        try
        {
            await _callAudio.ReleaseFromCallAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
        }

        _sessionState.SuspendByUser();
        await CancelReconnectAsync();
        await _suspendStore.SetSuspendedAsync(true, cancellationToken);
        try
        {
            await _bonds.SetTrustedAsync(registration.DeviceId, false, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
        }

        try
        {
            await _bonds.DisconnectLinkAsync(registration.DeviceId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
        }

        return true;
    }

    public bool Disconnect()
    {
        if (_registry.Current is null)
        {
            return false;
        }

        _ = DisconnectAsync(CancellationToken.None);
        return true;
    }

    public async Task<bool> ReconnectAsync(CancellationToken cancellationToken)
    {
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return false;
        }

        await CancelReconnectAsync();
        using CancellationTokenSource attempt =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Interlocked.Exchange(ref _manualReconnectCts, attempt);
        await _suspendStore.SetSuspendedAsync(false, cancellationToken);
        _sessionState.ResumeByUser();
        try
        {
            await _bonds.SetTrustedAsync(registration.DeviceId, true, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
        }

        try
        {
            await _bonds.SoftReconnectAsync(registration.DeviceId, attempt.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
        }
        finally
        {
            Interlocked.CompareExchange(ref _manualReconnectCts, null, attempt);
        }

        await SyncRegisteredConnectionAsync(cancellationToken);
        return _sessionState.PhoneConnected;
    }

    public bool AutoReconnectEnabled => _autoReconnect?.Enabled ?? false;

    public async Task<bool> SetAutoReconnectAsync(bool enabled, CancellationToken cancellationToken)
    {
        if (_autoReconnect is null)
        {
            return false;
        }

        await _autoReconnect.SetEnabledAsync(enabled, cancellationToken);
        return true;
    }

    /// <summary>Pauses when the user quits the app and resumes when it opens again.</summary>
    public async Task SetReconnectPausedAsync(bool paused)
    {
        if (paused)
        {
            CancelManualReconnect();
        }

        if (_autoReconnect is not null)
        {
            await _autoReconnect.SetPausedAsync(paused);
        }
    }

    private Task CancelReconnectAsync()
    {
        CancelManualReconnect();
        return _autoReconnect?.CancelAsync() ?? Task.CompletedTask;
    }

    private void CancelManualReconnect()
    {
        try
        {
            Interlocked.Exchange(ref _manualReconnectCts, null)?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public void ClearMemory()
    {
        _contacts.Clear();
        _messages.Clear();
        _notifications.Clear();
        _calls.Clear();
    }

    public IReadOnlyList<NotificationAppEntry> ListNotificationApps()
    {
        AppCatalog apps = _notifications.Apps;
        Dictionary<string, NotificationAppEntry> byId = new(StringComparer.OrdinalIgnoreCase);
        foreach ((string id, string name) in apps.NamesSnapshot)
        {
            byId[id] = new NotificationAppEntry(id, name, apps.IsBlocked(id));
        }

        foreach (string id in apps.BlockedSnapshot)
        {
            if (byId.ContainsKey(id))
            {
                continue;
            }

            byId[id] = new NotificationAppEntry(id, apps.ResolveDisplayName(id), true);
        }

        foreach (AncsNotification item in _notifications.Inbox.Snapshot)
        {
            string id = item.AppIdentifier;
            if (string.IsNullOrWhiteSpace(id) || byId.ContainsKey(id))
            {
                continue;
            }

            byId[id] = new NotificationAppEntry(id, apps.ResolveDisplayName(id), apps.IsBlocked(id));
        }

        return byId.Values
            .OrderBy(a => a.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(a => a.AppIdentifier, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public IReadOnlyList<NotificationAppSettings> ListNotificationAppSettings()
    {
        AppCatalog apps = _notifications.Apps;
        return apps.KnownApps
            .Select(id => new NotificationAppSettings(
                id, apps.ResolveDisplayName(id), apps.IsBlocked(id), apps.GetPreferences(id)))
            .OrderBy(a => a.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(a => a.AppIdentifier, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>An app was renamed, muted or changed how its banners look.</summary>
    public event Action<string>? NotificationAppChanged;

    public async Task<bool> SetNotificationAppPreferencesAsync(
        string appIdentifier,
        AppPreferences preferences,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(appIdentifier) || appIdentifier.Length > 128)
        {
            return false;
        }

        await _catalogGate.WaitAsync(cancellationToken);
        AppPreferences previous = _notifications.Apps.GetPreferences(appIdentifier);
        try
        {
            _notifications.Apps.SetPreferences(appIdentifier, preferences);
            await _appCatalogStore.SaveAsync(_notifications.Apps, cancellationToken);
        }
        catch (Exception)
        {
            _notifications.Apps.SetPreferences(appIdentifier, previous);
            throw;
        }
        finally
        {
            _catalogGate.Release();
        }

        NotificationAppChanged?.Invoke(appIdentifier);
        return true;
    }

    /// <summary>Clears these notifications here and on the iPhone. Clearing a ringing call would reject it.</summary>
    public async Task ClearNotificationsAsync(IReadOnlyCollection<uint> uids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(uids);
        foreach (AncsNotification item in _notifications.Inbox.Snapshot)
        {
            if (!uids.Contains(item.Uid) ||
                item.CategoryId == AncsCategories.IncomingCall ||
                item.Uid == _calls.Current.AncsUid)
            {
                continue;
            }

            _ = await _ancs.PerformNotificationActionAsync(item.Uid, positive: false, cancellationToken);
            _notifications.Remove(item.Uid);
        }
    }

    public event Action? DesktopBannersChanged;

    public Task SetDesktopBannersAsync(bool apps, bool calls, CancellationToken cancellationToken) =>
        UpdateBannersAsync(current => current with { Apps = apps, Calls = calls }, cancellationToken);

    public Task SetConnectionBannersAsync(bool enabled, CancellationToken cancellationToken) =>
        UpdateBannersAsync(current => current with { Connections = enabled }, cancellationToken);

    private async Task UpdateBannersAsync(Func<DesktopBanners, DesktopBanners> update, CancellationToken cancellationToken)
    {
        await _catalogGate.WaitAsync(cancellationToken);
        try
        {
            DesktopBanners banners = update(_notifications.Apps.Banners);
            await _appCatalogStore.SaveAsync(_notifications.Apps, cancellationToken, banners);
            _notifications.Apps.Banners = banners;
        }
        finally
        {
            _catalogGate.Release();
        }

        DesktopBannersChanged?.Invoke();
    }

    public async Task<bool> SetNotificationAppBlockedAsync(
        string appIdentifier,
        bool blocked,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(appIdentifier))
        {
            return false;
        }

        await _catalogGate.WaitAsync(cancellationToken);
        try
        {
            _notifications.Apps.SetBlocked(appIdentifier, blocked);
            await _appCatalogStore.SaveAsync(_notifications.Apps, cancellationToken);
        }
        finally
        {
            _catalogGate.Release();
        }

        NotificationAppChanged?.Invoke(appIdentifier);
        return true;
    }

    public async Task<bool> AnswerCallAsync(CancellationToken cancellationToken)
    {
        PhoneCall call = _calls.Current;
        if (call.Phase != CallPhase.Ringing)
        {
            return false;
        }

        if (await _callAudio.AnswerIncomingAsync(cancellationToken))
        {
            _calls.NotifyOutbound(call.RemoteLabel);
            return true;
        }

        if (call.AncsUid is null)
        {
            return false;
        }

        return await _ancs.PerformNotificationActionAsync(call.AncsUid.Value, positive: true, cancellationToken);
    }

    public async Task<bool> RejectCallAsync(CancellationToken cancellationToken)
    {
        PhoneCall call = _calls.Current;
        if (call.Phase is not (CallPhase.Ringing or CallPhase.Active))
        {
            return false;
        }

        if (await _callAudio.RejectIncomingAsync(cancellationToken))
        {
            _calls.NotifyHangup();
            return true;
        }

        if (call.AncsUid is null)
        {
            return false;
        }

        return await _ancs.PerformNotificationActionAsync(call.AncsUid.Value, positive: false, cancellationToken);
    }

    public async Task<bool> PlaceCallAsync(string number, CancellationToken cancellationToken)
    {
        if (!PhoneNumberNormalizer.TryNormalize(number, out string normalized))
        {
            return false;
        }

        if (!_sessionState.PhoneConnected)
        {
            return false;
        }

        bool dialed = await _callAudio.DialAsync(normalized, cancellationToken);
        if (dialed)
        {
            _calls.NotifyOutbound(normalized);
        }

        return dialed;
    }

    public Task<bool> SendSmsAsync(string recipient, string body, CancellationToken cancellationToken)
    {
        if (!_sessionState.PhoneConnected || _registry.Current is not { } phone ||
            !PhoneNumberNormalizer.TryNormalize(recipient, out string number))
        {
            return Task.FromResult(false);
        }

        return _messages.SendSmsAsync(phone.DeviceId, number, body, _clock, cancellationToken);
    }

    public async Task RefreshAuthorizationAsync(CancellationToken cancellationToken)
    {
        await SyncRegisteredConnectionAsync(cancellationToken);
    }

    public async Task EnsureSessionHealthAsync(CancellationToken cancellationToken)
    {
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return;
        }

        if (_sessionState.UserSuspended)
        {
            await TearDownLinkAsync(cancellationToken);
            return;
        }

        DiscoveredDevice? device = await _deviceInventory.FindByDeviceIdAsync(registration.DeviceId, cancellationToken);
        bool connected = device?.Connected == true;
        if (!connected)
        {
            if (_sessionState.PhoneConnected)
            {
                _sessionState.SetConnected(false);
            }

            await TearDownLinkAsync(cancellationToken);
            return;
        }

        if (!_sessionState.PhoneConnected)
        {
            _sessionState.SetConnected(true);
            StartHydrate(cancellationToken);
            return;
        }

        bool needsAuth =
            NeedsAuthorization(ResourceKind.Contacts) ||
            NeedsAuthorization(ResourceKind.Messages) ||
            NeedsAuthorization(ResourceKind.Notifications);
        TimeSpan interval = needsAuth ? AuthRefreshWhenNeeds : AuthRefreshWhenOk;
        if (_clock.UtcNow - _lastAuthRefreshUtc >= interval)
        {
            _lastAuthRefreshUtc = _clock.UtcNow;
            await _authorization.RefreshAsync(cancellationToken);
            await SyncContactsIfAuthorizedAsync(cancellationToken);
            await SyncMessagesIfAuthorizedAsync(cancellationToken);
            await StartAncsIfAuthorizedAsync(cancellationToken);
            return;
        }

        if (_authorization.Get(ResourceKind.Notifications) == AuthorizationStatus.Authorized)
        {
            await EnsureAncsRunningAsync(cancellationToken);
        }
    }

    /// <summary>Subscribing again makes the iPhone resend every notification, so keep a working subscription.</summary>
    private async Task EnsureAncsRunningAsync(CancellationToken cancellationToken)
    {
        bool healthy = false;
        try
        {
            healthy = await _ancs.IsHealthyAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
        }

        if (healthy)
        {
            return;
        }

        try
        {
            await _ancs.StartAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
        }
    }

    private bool NeedsAuthorization(ResourceKind kind) =>
        _authorization.Get(kind) == AuthorizationStatus.NeedsAuthorization;

    public int ContactCount => _contacts.Book.Count;

    public int MessageCount => _messages.Inbox.Count;

    public int NotificationCount => _notifications.Inbox.Count;

    public IReadOnlyList<Contact> ContactsSnapshot => _contacts.Book.Snapshot;

    public string? ResolveContactName(string phoneNumber) =>
        _contacts.Book.ResolveDisplayName(phoneNumber);

    public async Task<bool> DismissNotificationAsync(uint uid, CancellationToken cancellationToken)
    {
        bool acted = await _ancs.PerformNotificationActionAsync(uid, positive: false, cancellationToken);
        _notifications.Remove(uid);
        _ = _messages.Inbox.RemoveByHandle($"ancs:{uid}");
        return acted;
    }

    public async Task<bool> DeleteMessageAsync(string handle, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(handle))
        {
            return false;
        }

        bool removed = _messages.Inbox.RemoveByHandle(handle);
        if (handle.StartsWith("ancs:", StringComparison.Ordinal) &&
            uint.TryParse(handle.AsSpan("ancs:".Length), out uint uid))
        {
            _ = await _ancs.PerformNotificationActionAsync(uid, positive: false, cancellationToken);
            _notifications.Remove(uid);
        }

        return removed;
    }

    public async Task MarkConversationReadAsync(IEnumerable<string> handles, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handles);
        foreach (string handle in handles)
        {
            if (!handle.StartsWith("ancs:", StringComparison.Ordinal) ||
                !uint.TryParse(handle.AsSpan("ancs:".Length), out uint uid))
            {
                continue;
            }

            _ = await _ancs.PerformNotificationActionAsync(uid, positive: false, cancellationToken);
            _notifications.Remove(uid);
        }
    }

    private void StartHydrate(CancellationToken cancellationToken)
    {
        CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        lock (_hydrateGate)
        {
            CancelHydrateUnlocked();
            _hydrateCts = linked;
            _hydrateTask = RunHydrateAsync(linked.Token);
        }
    }

    private async Task HydrateLinkAsync(CancellationToken cancellationToken)
    {
        StartHydrate(cancellationToken);
        Task? hydrateTask;
        lock (_hydrateGate)
        {
            hydrateTask = _hydrateTask;
        }

        if (hydrateTask is not null)
        {
            await hydrateTask;
        }
    }

    private async Task RunHydrateAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _authorization.RefreshAsync(cancellationToken);
            _lastAuthRefreshUtc = _clock.UtcNow;
            await SyncContactsIfAuthorizedAsync(cancellationToken);
            await SyncMessagesIfAuthorizedAsync(cancellationToken);
            await StartAncsIfAuthorizedAsync(cancellationToken);
            try
            {
                await _callAudio.EnsureLinkAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
        }
    }

    private async Task TearDownLinkAsync(CancellationToken cancellationToken)
    {
        CancelHydrate();
        await _ancs.StopAsync(cancellationToken);
        _authorization.Clear();
        _contacts.Clear();
        _messages.Clear();
        _notifications.Clear();
        _calls.Clear();
    }

    private void CancelHydrate()
    {
        lock (_hydrateGate)
        {
            CancelHydrateUnlocked();
        }
    }

    private void CancelHydrateUnlocked()
    {
        if (_hydrateCts is null)
        {
            return;
        }

        try
        {
            _hydrateCts.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        _hydrateCts.Dispose();
        _hydrateCts = null;
        _hydrateTask = null;
    }

    private async Task SyncContactsIfAuthorizedAsync(CancellationToken cancellationToken)
    {
        AuthorizationStatus status = _authorization.Get(ResourceKind.Contacts);
        if (status == AuthorizationStatus.NeedsAuthorization)
        {
            _contacts.Clear();
            return;
        }

        if (status != AuthorizationStatus.Authorized)
        {
            return;
        }

        try
        {
            await _contacts.SyncAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
        }
    }

    private Task SyncMessagesIfAuthorizedAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    private async Task StartAncsIfAuthorizedAsync(CancellationToken cancellationToken)
    {
        if (_authorization.Get(ResourceKind.Notifications) != AuthorizationStatus.Authorized)
        {
            await _ancs.StopAsync(cancellationToken);
            _notifications.Clear();
            return;
        }

        await EnsureAncsRunningAsync(cancellationToken);
    }

    private async Task ClearSessionMemoryAsync(CancellationToken cancellationToken)
    {
        await TearDownLinkAsync(cancellationToken);
        _sessionState.Clear();
    }
}
