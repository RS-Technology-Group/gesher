using Gesher.Application.Ports;
using Gesher.Bluetooth.DBus;
using Gesher.Core.Devices;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth;

public sealed class BluezDeviceEventWatcher : IAsyncDisposable
{
    private readonly BluezSystemConnection _connection;
    private readonly DeviceEventQueue _queue;
    private readonly IClock _clock;
    private IDisposable? _subscription;

    public BluezDeviceEventWatcher(BluezSystemConnection connection, DeviceEventQueue queue, IClock clock)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        MatchRule rule = new()
        {
            Type = MessageType.Signal,
            Sender = BluezProperties.Service,
            Interface = BluezProperties.PropertiesInterface,
            Member = "PropertiesChanged",
            PathNamespace = "/org/bluez"
        };

        _subscription = await _connection.Connection.AddMatchAsync(
            rule,
            static (Message message, object? _) => ReadSignal(message),
            notification =>
            {
                if (notification.HasValue)
                {
                    HandleSignal(notification.Value);
                }
            },
            false,
            ObserverFlags.None,
            null);
    }

    public ValueTask DisposeAsync()
    {
        _subscription?.Dispose();
        return ValueTask.CompletedTask;
    }

    private void HandleSignal(PropertiesChangedSignal signal)
    {
        if (!string.Equals(signal.InterfaceName, BluezProperties.DeviceInterface, StringComparison.Ordinal))
        {
            return;
        }

        string bondKey = ExtractBondKey(signal.Path);
        if (bondKey.Length == 0)
        {
            return;
        }

        DateTimeOffset now = _clock.UtcNow;
        if (signal.Changed.TryGetValue("Connected", out VariantValue connected))
        {
            DeviceEventKind kind = connected.GetBool() ? DeviceEventKind.Connected : DeviceEventKind.Disconnected;
            _queue.TryEnqueue(new DeviceEvent(kind, bondKey, null, now));
        }

        if (signal.Changed.TryGetValue("Paired", out VariantValue paired))
        {
            DeviceEventKind kind = paired.GetBool() ? DeviceEventKind.Paired : DeviceEventKind.Unpaired;
            _queue.TryEnqueue(new DeviceEvent(kind, bondKey, null, now));
        }

        if (signal.Changed.TryGetValue("ServicesResolved", out VariantValue resolved) && resolved.GetBool())
        {
            _queue.TryEnqueue(new DeviceEvent(DeviceEventKind.ServicesResolved, bondKey, null, now));
        }
    }

    private static PropertiesChangedSignal ReadSignal(Message message)
    {
        string path = message.PathAsString!;
        Reader reader = message.GetBodyReader();
        string interfaceName = reader.ReadString();
        Dictionary<string, VariantValue> changed = new(StringComparer.Ordinal);
        ArrayEnd arrayEnd = reader.ReadArrayStart(DBusType.Struct);
        while (reader.HasNext(arrayEnd))
        {
            string key = reader.ReadString();
            VariantValue value = reader.ReadVariantValue();
            changed[key] = value;
        }

        return new PropertiesChangedSignal(path, interfaceName, changed);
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

    private sealed class PropertiesChangedSignal
    {
        public PropertiesChangedSignal(string path, string interfaceName, Dictionary<string, VariantValue> changed)
        {
            Path = path;
            InterfaceName = interfaceName;
            Changed = changed;
        }

        public string Path { get; }

        public string InterfaceName { get; }

        public Dictionary<string, VariantValue> Changed { get; }
    }
}
