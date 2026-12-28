using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Gesher.Application.Notifications;
using Gesher.Application.Ports;
using Gesher.Bluetooth.DBus;
using Gesher.Core.Devices;
using Gesher.Core.Notifications;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth.Ancs;

public sealed class BluezAncsClient : IAncsClient, IAsyncDisposable
{
    public const string AncsServiceUuid = "7905f431-b5ce-4e99-a40f-4b1e122d00d0";
    public const string NotificationSourceUuid = "9fbf120d-6301-42d9-8c58-25e699a21dbd";
    public const string ControlPointUuid = "69d1d8f3-45e1-49a8-9821-9bbdfdaad9d9";
    public const string DataSourceUuid = "22eac6e9-24d6-4bb5-be44-b36ace7c7bfb";
    private const string GattCharacteristicInterface = "org.bluez.GattCharacteristic1";
    private const string GattServiceInterface = "org.bluez.GattService1";
    private const string BearerLeInterface = "org.bluez.Bearer.LE1";

    private readonly BluezSystemConnection _system;
    private readonly ExclusivePhoneRegistry _registry;
    private readonly AncsNotificationService _notifications;
    private readonly IClock _clock;
    private readonly object _gate = new();
    private readonly ConcurrentDictionary<uint, List<byte>> _attributeBuffers = new();
    private readonly ConcurrentDictionary<uint, (byte CategoryId, bool PreExisting)> _pendingEvents = new();
    private readonly ConcurrentDictionary<uint, CancellationTokenSource> _attributeFlushDelays = new();
    private readonly ConcurrentDictionary<uint, byte> _waitingForName = new();
    private readonly ConcurrentDictionary<string, Task> _nameQueries = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _nameGate = new(1);
    private readonly List<byte> _nameBuffer = [];
    private (string App, TaskCompletionSource Done)? _nameQuery;
    private static readonly TimeSpan NameTimeout = TimeSpan.FromSeconds(1.5);
    private const int AttributeFlushDelayMs = 450;
    private const int AttributeFlushDelayAppOnlyMs = 1800;
    private IDisposable? _subscription;
    private string? _notificationSourcePath;
    private string? _controlPointPath;
    private string? _dataSourcePath;
    private readonly SemaphoreSlim _lifecycle = new(1, 1);
    private readonly SemaphoreSlim _attributeWrites = new(1, 1);
    private volatile bool _started;
    private volatile bool _receiving;
    private int _generation;

    public bool IsStarted => _started;

    public BluezAncsClient(
        BluezSystemConnection system,
        ExclusivePhoneRegistry registry,
        AncsNotificationService notifications,
        IClock clock)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await _lifecycle.WaitAsync(cancellationToken);
        try
        {
            await StopCoreAsync();
            await StartCoreAsync(cancellationToken);
        }
        catch
        {
            await StopCoreAsync();
            throw;
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    private async Task StartCoreAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return;
        }

        string? devicePath = await FindDevicePathAsync(registration.DeviceId);
        if (devicePath is null)
        {
            return;
        }

        await EnsureLeConnectedAsync(devicePath);
        if (!await IsLeConnectedAsync(devicePath))
        {
            throw new InvalidOperationException("ANCS requires an LE connection.");
        }

        AncsPaths? resolved = await ResolveAncsPathsAsync(devicePath);
        if (resolved is null)
        {
            throw new InvalidOperationException("ANCS GATT paths were not resolved.");
        }

        AncsPaths paths = resolved.Value;
        lock (_gate)
        {
            _notificationSourcePath = paths.NotificationSource;
            _controlPointPath = paths.ControlPoint;
            _dataSourcePath = paths.DataSource;
        }

        MatchRule rule = new()
        {
            Type = MessageType.Signal,
            Sender = BluezProperties.Service,
            Interface = BluezProperties.PropertiesInterface,
            Member = "PropertiesChanged",
            PathNamespace = devicePath
        };

        _subscription = await _system.Connection.AddMatchAsync(
            rule,
            static (Message message, object? _) => ReadValueChanged(message),
            notification =>
            {
                if (notification.HasValue && notification.Value is { } signal)
                {
                    HandleValueChanged(signal);
                }
            },
            false,
            ObserverFlags.None,
            null);

        await SubscribeAsync(paths.DataSource, paths.NotificationSource,
            StartNotifyAsync, IsNotifyingAsync, () => _receiving = true, cancellationToken);
        _started = true;
    }

    public async Task<bool> IsHealthyAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_started)
        {
            return false;
        }

        string? ns;
        string? ds;
        string? devicePath;
        lock (_gate)
        {
            ns = _notificationSourcePath;
            ds = _dataSourcePath;
        }

        PhoneRegistration? registration = _registry.Current;
        if (registration is null || ns is null || ds is null)
        {
            return false;
        }

        devicePath = await FindDevicePathAsync(registration.DeviceId);
        if (devicePath is null || !await IsLeConnectedAsync(devicePath))
        {
            return false;
        }

        return await IsNotifyingAsync(ns) && await IsNotifyingAsync(ds);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _lifecycle.WaitAsync(cancellationToken);
        try
        {
            await StopCoreAsync();
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    private async Task StopCoreAsync()
    {
        _receiving = false;
        Interlocked.Increment(ref _generation);
        _subscription?.Dispose();
        _subscription = null;
        string? ns;
        string? ds;
        lock (_gate)
        {
            ns = _notificationSourcePath;
            ds = _dataSourcePath;
            _notificationSourcePath = null;
            _controlPointPath = null;
            _dataSourcePath = null;
            _started = false;
        }

        foreach (KeyValuePair<uint, CancellationTokenSource> pair in _attributeFlushDelays)
        {
            pair.Value.Cancel();
            pair.Value.Dispose();
        }

        _attributeFlushDelays.Clear();
        _attributeBuffers.Clear();
        _pendingEvents.Clear();
        _waitingForName.Clear();
        _nameQueries.Clear();
        if (ns is not null)
        {
            try { await StopNotifyAsync(ns); } catch (DBusExceptionBase) { }
        }

        if (ds is not null)
        {
            try { await StopNotifyAsync(ds); } catch (DBusExceptionBase) { }
        }
    }

    public async ValueTask DisposeAsync() => await StopAsync(CancellationToken.None);

    public async Task<bool> PerformNotificationActionAsync(
        uint notificationUid,
        bool positive,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string? controlPoint;
        lock (_gate)
        {
            controlPoint = _controlPointPath;
        }

        if (!_started || controlPoint is null)
        {
            return false;
        }

        try
        {
            byte actionId = positive ? AncsCommands.ActionIdPositive : AncsCommands.ActionIdNegative;
            await WriteValueAsync(controlPoint, AncsCommands.BuildPerformNotificationAction(notificationUid, actionId));
            return true;
        }
        catch (DBusExceptionBase)
        {
            return false;
        }
    }

    private void HandleValueChanged(ValueChangedSignal signal)
    {
        if (!_receiving ||
            !string.Equals(signal.InterfaceName, GattCharacteristicInterface, StringComparison.Ordinal))
        {
            return;
        }

        string? ns;
        string? ds;
        string? cp;
        lock (_gate)
        {
            ns = _notificationSourcePath;
            ds = _dataSourcePath;
            cp = _controlPointPath;
        }

        if (string.Equals(signal.Path, ns, StringComparison.Ordinal))
        {
            _ = HandleNotificationSourceAsync(signal.Value, cp);
            return;
        }

        if (string.Equals(signal.Path, ds, StringComparison.Ordinal))
        {
            HandleDataSource(signal.Value);
        }
    }

    private async Task HandleNotificationSourceAsync(byte[] value, string? controlPointPath)
    {
        if (controlPointPath is null ||
            !AncsEventParser.TryParseNotificationSource(
                value,
                out byte eventId,
                out byte eventFlags,
                out byte categoryId,
                out _,
                out uint uid))
        {
            return;
        }

        if (eventId == AncsEventParser.EventRemoved)
        {
            _waitingForName.TryRemove(uid, out _);
            _notifications.Remove(uid);
            _attributeBuffers.TryRemove(uid, out _);
            _pendingEvents.TryRemove(uid, out _);
            return;
        }

        if (eventId is not (AncsEventParser.EventAdded or AncsEventParser.EventModified))
        {
            return;
        }

        _pendingEvents[uid] = (categoryId, (eventFlags & AncsEventParser.FlagPreExisting) != 0);
        List<byte> request = [];
        _attributeBuffers[uid] = request;
        // BlueZ may reject concurrent control point writes during the initial replay.
        await _attributeWrites.WaitAsync();
        try
        {
            if (!_receiving || !_attributeBuffers.TryGetValue(uid, out var current) ||
                !ReferenceEquals(current, request))
            {
                return;
            }

            await WriteValueAsync(controlPointPath, AncsCommands.BuildGetNotificationAttributes(uid));
        }
        catch (DBusExceptionBase)
        {
            if (_attributeBuffers.TryRemove(new(uid, request)))
            {
                _pendingEvents.TryRemove(uid, out _);
            }
        }
        finally
        {
            _attributeWrites.Release();
        }
    }

    private void HandleDataSource(byte[] chunk)
    {
        if (chunk.Length == 0)
        {
            return;
        }

        if (TryHandleAppName(chunk))
        {
            return;
        }

        uint uid;
        if (chunk.Length >= 5 && chunk[0] == AncsCommands.GetNotificationAttributes)
        {
            uid = BitConverter.ToUInt32(chunk.AsSpan(1, 4));
            _attributeBuffers[uid] = [.. chunk];
        }
        else
        {
            KeyValuePair<uint, List<byte>>? open = null;
            foreach (KeyValuePair<uint, List<byte>> pair in _attributeBuffers)
            {
                if (pair.Value.Count == 0)
                {
                    continue;
                }

                open = pair;
                break;
            }

            if (open is null)
            {
                return;
            }

            uid = open.Value.Key;
            lock (open.Value.Value)
            {
                open.Value.Value.AddRange(chunk);
            }
        }

        if (!_attributeBuffers.TryGetValue(uid, out List<byte>? buffer))
        {
            return;
        }

        lock (buffer)
        {
            if (!AncsEventParser.TryParseAttributeResponse(
                    CollectionsMarshal.AsSpan(buffer),
                    out uint parsedUid,
                    out string app,
                    out string title,
                    out string message,
                    out DateTimeOffset? occurredAt,
                    out byte seenAttributes,
                    out bool truncated))
            {
                return;
            }

            if (truncated)
            {
                return;
            }

            if (AncsEventParser.IsAttributeSetComplete(seenAttributes))
            {
                CancelAttributeFlush(parsedUid);
                CommitAttributeNotification(parsedUid, app, title, message, occurredAt);
                return;
            }

            if ((seenAttributes & AncsEventParser.SeenApp) == 0)
            {
                return;
            }

            bool hasContent =
                (seenAttributes & (AncsEventParser.SeenTitle | AncsEventParser.SeenMessage)) != 0;
            int delayMs = hasContent ? AttributeFlushDelayMs : AttributeFlushDelayAppOnlyMs;
            ScheduleAttributeFlush(parsedUid, app, title, message, occurredAt, delayMs);
        }
    }

    private void ScheduleAttributeFlush(
        uint uid,
        string app,
        string title,
        string message,
        DateTimeOffset? occurredAt,
        int delayMs)
    {
        CancellationTokenSource next = new();
        if (_attributeFlushDelays.TryRemove(uid, out CancellationTokenSource? previous))
        {
            previous.Cancel();
            previous.Dispose();
        }

        _attributeFlushDelays[uid] = next;
        CancellationToken token = next.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(delayMs, token);
                if (token.IsCancellationRequested)
                {
                    return;
                }

                CommitAttributeNotification(uid, app, title, message, occurredAt);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (_attributeFlushDelays.TryGetValue(uid, out CancellationTokenSource? current) &&
                    ReferenceEquals(current, next))
                {
                    _attributeFlushDelays.TryRemove(uid, out _);
                    next.Dispose();
                }
            }
        }, CancellationToken.None);
    }

    private void CancelAttributeFlush(uint uid)
    {
        if (_attributeFlushDelays.TryRemove(uid, out CancellationTokenSource? cts))
        {
            cts.Cancel();
            cts.Dispose();
        }
    }

    private void CommitAttributeNotification(
        uint uid,
        string app,
        string title,
        string message,
        DateTimeOffset? occurredAt)
    {
        if (!_attributeBuffers.TryRemove(uid, out _))
        {
            return;
        }

        CancelAttributeFlush(uid);
        _pendingEvents.TryRemove(uid, out (byte CategoryId, bool PreExisting) pending);
        DateTimeOffset receivedAt = occurredAt ?? _clock.UtcNow;
        AncsNotification notification = new(
            uid,
            pending.CategoryId,
            app,
            title,
            message,
            receivedAt,
            pending.PreExisting);

        // Ask the iPhone for the app name first, so the banner shows it. Never delay an incoming call.
        if (pending.CategoryId == AncsCategories.IncomingCall || EnsureAppName(app) is not { IsCompleted: false } query)
        {
            _notifications.TryAdd(notification);
            return;
        }

        _waitingForName[uid] = 0;
        _ = AddAfterNameAsync(notification, query);
    }

    private async Task AddAfterNameAsync(AncsNotification notification, Task query)
    {
        await Task.WhenAny(query, Task.Delay(NameTimeout));
        if (_waitingForName.TryRemove(notification.Uid, out _))
        {
            _notifications.TryAdd(notification);
        }
    }

    /// <summary>Asks once per app and connection. Returns null when there is nothing to wait for.</summary>
    private Task? EnsureAppName(string app)
    {
        string? controlPoint;
        lock (_gate)
        {
            controlPoint = _controlPointPath;
        }

        return controlPoint is null || string.IsNullOrWhiteSpace(app) || app.Contains('\0') ||
               _notifications.Apps.HasPhoneName(app)
            ? null
            : _nameQueries.GetOrAdd(app, id => QueryAppNameAsync(id, controlPoint, Volatile.Read(ref _generation)));
    }

    private async Task QueryAppNameAsync(string app, string controlPoint, int generation)
    {
        await _nameGate.WaitAsync();
        TaskCompletionSource done = new(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            lock (_nameBuffer)
            {
                _nameBuffer.Clear();
                _nameQuery = (app, done);
            }

            await _attributeWrites.WaitAsync();
            try
            {
                if (!_receiving || generation != Volatile.Read(ref _generation))
                {
                    return;
                }

                await WriteValueAsync(controlPoint, AncsCommands.BuildGetAppAttributes(app));
            }
            finally
            {
                _attributeWrites.Release();
            }
            await Task.WhenAny(done.Task, Task.Delay(NameTimeout));
        }
        catch (Exception)
        {
            // The local catalog has a fallback name.
        }
        finally
        {
            lock (_nameBuffer)
            {
                _nameQuery = null;
                _nameBuffer.Clear();
            }

            _nameGate.Release();
        }
    }

    private bool TryHandleAppName(byte[] chunk)
    {
        lock (_nameBuffer)
        {
            if (_nameQuery is not { } query ||
                (_nameBuffer.Count == 0 && !AncsEventParser.StartsAppResponse(chunk, query.App)))
            {
                return false;
            }

            _nameBuffer.AddRange(chunk);
            if (AncsEventParser.TryParseAppName(CollectionsMarshal.AsSpan(_nameBuffer), query.App, out string name))
            {
                _notifications.Apps.SetPhoneName(query.App, name);
                _nameQuery = null;
                _nameBuffer.Clear();
                query.Done.TrySetResult();
            }

            return true;
        }
    }

    private async Task EnsureLeConnectedAsync(string devicePath)
    {
        if (await IsLeConnectedAsync(devicePath))
        {
            return;
        }

        await TryPreferredBearerAsync(devicePath, "le");

        for (int attempt = 0; attempt < 6; attempt++)
        {
            if (await IsLeConnectedAsync(devicePath))
            {
                return;
            }

            if (attempt > 0)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(700));
            }

            if (await TryConnectAsync(devicePath, BearerLeInterface) &&
                await IsLeConnectedAsync(devicePath))
            {
                return;
            }

            if (await TryConnectAsync(devicePath, BluezProperties.DeviceInterface) &&
                await IsLeConnectedAsync(devicePath))
            {
                return;
            }

            _ = await TryConnectProfileAsync(devicePath, AncsServiceUuid);
            if (await IsLeConnectedAsync(devicePath))
            {
                return;
            }
        }

        if (await IsLeConnectedAsync(devicePath))
        {
            return;
        }

        _ = await TryConnectAsync(devicePath, BluezProperties.DeviceInterface);
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        _ = await TryDisconnectAsync(devicePath);
        await Task.Delay(TimeSpan.FromSeconds(2));
        await TryPreferredBearerAsync(devicePath, "le");
        _ = await TryConnectAsync(devicePath, BearerLeInterface);
        await Task.Delay(TimeSpan.FromSeconds(2));
        if (!await IsLeConnectedAsync(devicePath))
        {
            _ = await TryConnectAsync(devicePath, BluezProperties.DeviceInterface);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }

        if (await IsLeConnectedAsync(devicePath))
        {
            await TryPreferredBearerAsync(devicePath, "last-used");
            _ = await TryConnectAsync(devicePath, "org.bluez.Bearer.BREDR1");
            return;
        }

        await TryPreferredBearerAsync(devicePath, "bredr");
        _ = await TryConnectAsync(devicePath, BluezProperties.DeviceInterface);
    }

    private async Task TryPreferredBearerAsync(string devicePath, string bearer)
    {
        try
        {
            await BluezProperties.SetStringAsync(
                _system.Connection,
                devicePath,
                BluezProperties.DeviceInterface,
                "PreferredBearer",
                bearer);
        }
        catch (DBusExceptionBase)
        {
        }
    }

    private async Task<bool> TryDisconnectAsync(string devicePath)
    {
        try
        {
            MessageBuffer request;
            {
                using MessageWriter writer = _system.Connection.GetMessageWriter();
                writer.WriteMethodCallHeader(
                    destination: BluezProperties.Service,
                    path: devicePath,
                    @interface: BluezProperties.DeviceInterface,
                    member: "Disconnect");
                request = writer.CreateMessage();
            }

            Task call = _system.Connection.CallMethodAsync(request);
            Task finished = await Task.WhenAny(call, Task.Delay(TimeSpan.FromSeconds(8)));
            if (finished != call)
            {
                return false;
            }

            await call;
            return true;
        }
        catch (DBusExceptionBase)
        {
            return false;
        }
    }

    internal static async Task SubscribeAsync(
        string dataSource, string notificationSource,
        Func<string, Task> startNotify, Func<string, Task<bool>> isNotifying,
        Action beginReceiving, CancellationToken cancellationToken)
    {
        // The phone can replay alerts before StartNotify returns. Prepare the response channel first.
        await SubscribeChannelAsync(dataSource);
        cancellationToken.ThrowIfCancellationRequested();
        beginReceiving();
        await SubscribeChannelAsync(notificationSource);

        async Task SubscribeChannelAsync(string path)
        {
            // Notifying is shared across BlueZ clients. Only a successful request establishes our session.
            for (int attempt = 0; ; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    await startNotify(path);
                    break;
                }
                catch (DBusExceptionBase) when (attempt < 7)
                {
                    await Task.Delay(250, cancellationToken);
                }
            }

            for (int attempt = 0; attempt < 8; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (await isNotifying(path))
                {
                    return;
                }

                await Task.Delay(250, cancellationToken);
            }

            throw new InvalidOperationException("ANCS StartNotify did not enable notifications.");
        }
    }

    private async Task<bool> TryConnectProfileAsync(string devicePath, string uuid)
    {
        try
        {
            MessageBuffer request;
            {
                using MessageWriter writer = _system.Connection.GetMessageWriter();
                writer.WriteMethodCallHeader(
                    destination: BluezProperties.Service,
                    path: devicePath,
                    @interface: BluezProperties.DeviceInterface,
                    signature: "s",
                    member: "ConnectProfile");
                writer.WriteString(uuid);
                request = writer.CreateMessage();
            }

            Task connect = _system.Connection.CallMethodAsync(request);
            Task finished = await Task.WhenAny(connect, Task.Delay(TimeSpan.FromSeconds(15)));
            if (finished != connect)
            {
                return false;
            }

            await connect;
            return true;
        }
        catch (DBusExceptionBase)
        {
            return false;
        }
    }

    private async Task<bool> IsLeConnectedAsync(string devicePath)
    {
        try
        {
            return await BluezProperties.GetBoolAsync(
                _system.Connection,
                devicePath,
                BearerLeInterface,
                "Connected");
        }
        catch (DBusExceptionBase)
        {
            return false;
        }
    }

    private async Task<bool> TryConnectAsync(string devicePath, string iface)
    {
        try
        {
            MessageBuffer request;
            {
                using MessageWriter writer = _system.Connection.GetMessageWriter();
                writer.WriteMethodCallHeader(
                    destination: BluezProperties.Service,
                    path: devicePath,
                    @interface: iface,
                    member: "Connect");
                request = writer.CreateMessage();
            }

            Task connect = _system.Connection.CallMethodAsync(request);
            Task finished = await Task.WhenAny(connect, Task.Delay(TimeSpan.FromSeconds(15)));
            if (finished != connect)
            {
                return false;
            }

            await connect;
            return true;
        }
        catch (DBusExceptionBase)
        {
            return false;
        }
    }

    private async Task<string?> FindDevicePathAsync(DeviceId deviceId)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = _system.Connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: BluezProperties.RootPath,
                @interface: BluezProperties.ObjectManagerInterface,
                member: "GetManagedObjects");
            request = writer.CreateMessage();
        }

        return await _system.Connection.CallMethodAsync(
            request,
            static (Message message, object? state) => FindDevice(message, (DeviceId)state!),
            deviceId);
    }

    private static string? FindDevice(Message message, DeviceId deviceId)
    {
        Reader reader = message.GetBodyReader();
        ArrayEnd objectsEnd = reader.ReadDictionaryStart();
        while (reader.HasNext(objectsEnd))
        {
            string path = reader.ReadObjectPathAsString();
            bool isDevice = false;
            ArrayEnd interfacesEnd = reader.ReadDictionaryStart();
            while (reader.HasNext(interfacesEnd))
            {
                string interfaceName = reader.ReadString();
                _ = reader.ReadDictionaryOfStringToVariantValue();
                if (string.Equals(interfaceName, BluezProperties.DeviceInterface, StringComparison.Ordinal))
                {
                    isDevice = true;
                }
            }

            if (!isDevice)
            {
                continue;
            }

            string bondKey = ExtractBondKey(path);
            if (bondKey.Length > 0 && DeviceId.FromBondKey(bondKey).Equals(deviceId))
            {
                return path;
            }
        }

        return null;
    }

    private async Task<AncsPaths?> ResolveAncsPathsAsync(string devicePath)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = _system.Connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: BluezProperties.RootPath,
                @interface: BluezProperties.ObjectManagerInterface,
                member: "GetManagedObjects");
            request = writer.CreateMessage();
        }

        return await _system.Connection.CallMethodAsync(
            request,
            static (Message message, object? state) => FindAncs(message, (string)state!),
            devicePath);
    }

    private static AncsPaths? FindAncs(Message message, string devicePath)
    {
        string? ns = null;
        string? cp = null;
        string? ds = null;
        bool foundService = false;
        Reader reader = message.GetBodyReader();
        ArrayEnd objectsEnd = reader.ReadDictionaryStart();
        while (reader.HasNext(objectsEnd))
        {
            string path = reader.ReadObjectPathAsString();
            ArrayEnd interfacesEnd = reader.ReadDictionaryStart();
            Dictionary<string, Dictionary<string, VariantValue>> interfaces = new(StringComparer.Ordinal);
            while (reader.HasNext(interfacesEnd))
            {
                string interfaceName = reader.ReadString();
                interfaces[interfaceName] = reader.ReadDictionaryOfStringToVariantValue();
            }

            if (!path.StartsWith(devicePath, StringComparison.Ordinal))
            {
                continue;
            }

            if (interfaces.TryGetValue(GattServiceInterface, out Dictionary<string, VariantValue>? svc) &&
                svc.TryGetValue("UUID", out VariantValue uuid) &&
                string.Equals(uuid.GetString(), AncsServiceUuid, StringComparison.OrdinalIgnoreCase))
            {
                foundService = true;
            }

            if (interfaces.TryGetValue(GattCharacteristicInterface, out Dictionary<string, VariantValue>? chr) &&
                chr.TryGetValue("UUID", out VariantValue chrUuid))
            {
                string id = chrUuid.GetString();
                if (string.Equals(id, NotificationSourceUuid, StringComparison.OrdinalIgnoreCase))
                {
                    ns = path;
                }
                else if (string.Equals(id, ControlPointUuid, StringComparison.OrdinalIgnoreCase))
                {
                    cp = path;
                }
                else if (string.Equals(id, DataSourceUuid, StringComparison.OrdinalIgnoreCase))
                {
                    ds = path;
                }
            }
        }

        if (!foundService || ns is null || cp is null || ds is null)
        {
            return null;
        }

        return new AncsPaths(ns, cp, ds);
    }

    private Task StartNotifyAsync(string path)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = _system.Connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: path,
                @interface: GattCharacteristicInterface,
                member: "StartNotify");
            request = writer.CreateMessage();
        }

        return _system.Connection.CallMethodAsync(request);
    }

    private Task<bool> IsNotifyingAsync(string path) =>
        BluezProperties.GetBoolAsync(_system.Connection, path, GattCharacteristicInterface, "Notifying");

    private Task StopNotifyAsync(string path)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = _system.Connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: path,
                @interface: GattCharacteristicInterface,
                member: "StopNotify");
            request = writer.CreateMessage();
        }

        return _system.Connection.CallMethodAsync(request);
    }

    private Task WriteValueAsync(string path, byte[] value)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = _system.Connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: path,
                @interface: GattCharacteristicInterface,
                signature: "aya{sv}",
                member: "WriteValue");
            writer.WriteArray(value);
            writer.WriteDictionary(new Dictionary<string, VariantValue>());
            request = writer.CreateMessage();
        }

        return _system.Connection.CallMethodAsync(request);
    }

    private static ValueChangedSignal? ReadValueChanged(Message message)
    {
        Reader reader = message.GetBodyReader();
        string interfaceName = reader.ReadString();
        Dictionary<string, VariantValue> changed = reader.ReadDictionaryOfStringToVariantValue();
        _ = reader.ReadArrayOfString();
        if (!changed.TryGetValue("Value", out VariantValue value))
        {
            return null;
        }

        byte[] bytes = value.GetArray<byte>();
        string path = message.PathAsString ?? string.Empty;
        return new ValueChangedSignal(path, interfaceName, bytes);
    }

    private static string ExtractBondKey(string path)
    {
        const string marker = "/dev_";
        int index = path.LastIndexOf(marker, StringComparison.Ordinal);
        if (index < 0)
        {
            return string.Empty;
        }

        return path[(index + marker.Length)..].Replace("_", ":", StringComparison.Ordinal);
    }

    private readonly record struct AncsPaths(string NotificationSource, string ControlPoint, string DataSource);

    private readonly record struct ValueChangedSignal(string Path, string InterfaceName, byte[] Value);
}
