using Tmds.DBus.Protocol;

namespace Gesher.Daemon.IntegrationTests.FakeBluez;

public sealed class FakeBluezService : IAsyncDisposable
{
    private const string ServiceName = "org.bluez";
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";
    private const string ObjectManagerInterface = "org.freedesktop.DBus.ObjectManager";
    private const string AdapterInterface = "org.bluez.Adapter1";
    private const string DeviceInterface = "org.bluez.Device1";
    private const string AgentManagerInterface = "org.bluez.AgentManager1";
    private const string AgentManagerPath = "/org/bluez";
    private readonly string _adapterPath;

    private readonly DBusConnection _connection;
    private readonly Dictionary<string, FakeDevice> _devices = new(StringComparer.Ordinal);
    private readonly RootHandler _root;
    private readonly TreeHandler _tree;
    private string _alias = "Test-Notebook";
    private bool _discoverable;
    private bool _pairable;
    private bool _started;

    public FakeBluezService(string busAddress, string adapterPath = "/org/bluez/hci0")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(busAddress);
        _adapterPath = adapterPath;
        _connection = new DBusConnection(busAddress);
        _root = new RootHandler(this);
        _tree = new TreeHandler(this);
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_started)
        {
            return;
        }

        await _connection.ConnectAsync();
        _connection.AddMethodHandlers([_root, _tree]);
        await _connection.RequestNameAsync(ServiceName, RequestNameOptions.ReplaceExisting);
        _started = true;
    }

    public void AddOrUpdateDevice(string address, string alias, bool paired, bool connected)
    {
        string path = ToDevicePath(address);
        _devices[path] = new FakeDevice(address, alias, paired, connected);
    }

    public void EmitConnected(string address, bool connected)
    {
        string path = ToDevicePath(address);
        if (!_devices.TryGetValue(path, out FakeDevice? device))
        {
            throw new InvalidOperationException($"Unknown device {address}");
        }

        device.Connected = connected;
        EmitPropertiesChanged(path, new Dictionary<string, VariantValue>
        {
            ["Connected"] = VariantValue.Bool(connected)
        });
    }

    public void EmitPaired(string address, bool paired)
    {
        string path = ToDevicePath(address);
        if (!_devices.TryGetValue(path, out FakeDevice? device))
        {
            throw new InvalidOperationException($"Unknown device {address}");
        }

        device.Paired = paired;
        EmitPropertiesChanged(path, new Dictionary<string, VariantValue>
        {
            ["Paired"] = VariantValue.Bool(paired)
        });
    }

    public ValueTask DisposeAsync()
    {
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }

    private ValueTask HandleAsync(MethodContext context)
    {
        try
        {
            Message request = context.Request;
            string path = request.PathAsString!;
            string? iface = request.InterfaceAsString;
            string? member = request.MemberAsString;

            if (context.IsDBusIntrospectRequest)
            {
                context.ReplyIntrospectXml([]);
                return ValueTask.CompletedTask;
            }

            if (string.Equals(iface, ObjectManagerInterface, StringComparison.Ordinal) &&
                string.Equals(member, "GetManagedObjects", StringComparison.Ordinal) &&
                path == "/")
            {
                ReplyManagedObjects(context);
                return ValueTask.CompletedTask;
            }

            if (string.Equals(iface, PropertiesInterface, StringComparison.Ordinal))
            {
                return HandlePropertiesAsync(context, path, member);
            }

            if (string.Equals(iface, AdapterInterface, StringComparison.Ordinal) &&
                string.Equals(member, "RemoveDevice", StringComparison.Ordinal) &&
                path == _adapterPath)
            {
                Reader reader = request.GetBodyReader();
                string devicePath = reader.ReadObjectPathAsString();
                _devices.Remove(devicePath);
                using MessageWriter writer = context.CreateReplyWriter(string.Empty);
                context.Reply(writer.CreateMessage());
                return ValueTask.CompletedTask;
            }

            if (string.Equals(iface, AgentManagerInterface, StringComparison.Ordinal) &&
                path == AgentManagerPath &&
                member is "RegisterAgent" or "RequestDefaultAgent" or "UnregisterAgent")
            {
                using MessageWriter writer = context.CreateReplyWriter(string.Empty);
                context.Reply(writer.CreateMessage());
                return ValueTask.CompletedTask;
            }

            context.ReplyUnknownMethodError();
            return ValueTask.CompletedTask;
        }
        catch (Exception ex)
        {
            context.HandleException(ex, false);
            return ValueTask.CompletedTask;
        }
    }

    private ValueTask HandlePropertiesAsync(MethodContext context, string path, string? member)
    {
        if (member == "Get")
        {
            Reader reader = context.Request.GetBodyReader();
            string iface = reader.ReadString();
            string property = reader.ReadString();
            VariantValue value = GetProperty(path, iface, property);
            using MessageWriter writer = context.CreateReplyWriter("v");
            writer.WriteVariant(value);
            context.Reply(writer.CreateMessage());
            return ValueTask.CompletedTask;
        }

        if (member == "Set")
        {
            Reader reader = context.Request.GetBodyReader();
            string iface = reader.ReadString();
            string property = reader.ReadString();
            VariantValue value = reader.ReadVariantValue();
            SetProperty(path, iface, property, value);
            using MessageWriter writer = context.CreateReplyWriter(string.Empty);
            context.Reply(writer.CreateMessage());
            return ValueTask.CompletedTask;
        }

        context.ReplyUnknownMethodError();
        return ValueTask.CompletedTask;
    }

    private VariantValue GetProperty(string path, string iface, string property)
    {
        if (path == _adapterPath && iface == AdapterInterface)
        {
            return property switch
            {
                "Alias" => VariantValue.String(_alias),
                "Discoverable" => VariantValue.Bool(_discoverable),
                "Pairable" => VariantValue.Bool(_pairable),
                "Class" => VariantValue.UInt32(0x7c010c),
                _ => throw new InvalidOperationException($"Unknown adapter property {property}")
            };
        }

        if (_devices.TryGetValue(path, out FakeDevice? device) && iface == DeviceInterface)
        {
            return property switch
            {
                "Alias" => VariantValue.String(device.Alias),
                "Name" => VariantValue.String(device.Alias),
                "Paired" => VariantValue.Bool(device.Paired),
                "Connected" => VariantValue.Bool(device.Connected),
                "Address" => VariantValue.String(device.Address),
                _ => throw new InvalidOperationException($"Unknown device property {property}")
            };
        }

        throw new InvalidOperationException($"Unknown property {path} {iface}.{property}");
    }

    private void SetProperty(string path, string iface, string property, VariantValue value)
    {
        if (path != _adapterPath || iface != AdapterInterface)
        {
            throw new InvalidOperationException($"Cannot set {path} {iface}.{property}");
        }

        switch (property)
        {
            case "Alias":
                _alias = value.GetString();
                break;
            case "Discoverable":
                _discoverable = value.GetBool();
                break;
            case "Pairable":
                _pairable = value.GetBool();
                break;
            default:
                throw new InvalidOperationException($"Cannot set adapter property {property}");
        }
    }

    private void ReplyManagedObjects(MethodContext context)
    {
        MessageWriter writer = context.CreateReplyWriter("a{oa{sa{sv}}}");
        try
        {
            ArrayStart objectsStart = writer.WriteDictionaryStart();
            WriteObject(ref writer, _adapterPath, new Dictionary<string, Dictionary<string, VariantValue>>(StringComparer.Ordinal)
            {
                [AdapterInterface] = new Dictionary<string, VariantValue>(StringComparer.Ordinal)
                {
                    ["Alias"] = VariantValue.String(_alias),
                    ["Discoverable"] = VariantValue.Bool(_discoverable),
                    ["Pairable"] = VariantValue.Bool(_pairable),
                    ["Class"] = VariantValue.UInt32(0x7c010c)
                }
            });

            foreach ((string path, FakeDevice device) in _devices)
            {
                WriteObject(ref writer, path, new Dictionary<string, Dictionary<string, VariantValue>>(StringComparer.Ordinal)
                {
                    [DeviceInterface] = new Dictionary<string, VariantValue>(StringComparer.Ordinal)
                    {
                        ["Alias"] = VariantValue.String(device.Alias),
                        ["Name"] = VariantValue.String(device.Alias),
                        ["Paired"] = VariantValue.Bool(device.Paired),
                        ["Connected"] = VariantValue.Bool(device.Connected),
                        ["Address"] = VariantValue.String(device.Address)
                    }
                });
            }

            writer.WriteDictionaryEnd(objectsStart);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static void WriteObject(
        ref MessageWriter writer,
        string path,
        Dictionary<string, Dictionary<string, VariantValue>> interfaces)
    {
        writer.WriteDictionaryEntryStart();
        writer.WriteObjectPath(path);
        ArrayStart interfacesStart = writer.WriteDictionaryStart();
        foreach ((string iface, Dictionary<string, VariantValue> properties) in interfaces)
        {
            writer.WriteDictionaryEntryStart();
            writer.WriteString(iface);
            writer.WriteDictionary(properties);
        }

        writer.WriteDictionaryEnd(interfacesStart);
    }

    private void EmitPropertiesChanged(string path, Dictionary<string, VariantValue> changed)
    {
        using MessageWriter writer = _connection.GetMessageWriter();
        writer.WriteSignalHeader(
            destination: null,
            path: path,
            @interface: PropertiesInterface,
            member: "PropertiesChanged",
            signature: "sa{sv}as");
        writer.WriteString(DeviceInterface);
        writer.WriteDictionary(changed);
        writer.WriteArray(Array.Empty<string>());
        _ = _connection.TrySendMessage(writer.CreateMessage());
    }

    private string ToDevicePath(string address) =>
        $"{_adapterPath}/dev_{address.Replace(':', '_')}";

    private sealed class RootHandler : IPathMethodHandler
    {
        private readonly FakeBluezService _owner;

        public RootHandler(FakeBluezService owner) => _owner = owner;

        public string Path => "/";

        public bool HandlesChildPaths => false;

        public ValueTask HandleMethodAsync(MethodContext context) => _owner.HandleAsync(context);
    }

    private sealed class TreeHandler : IPathMethodHandler
    {
        private readonly FakeBluezService _owner;

        public TreeHandler(FakeBluezService owner) => _owner = owner;

        public string Path => "/org/bluez";

        public bool HandlesChildPaths => true;

        public ValueTask HandleMethodAsync(MethodContext context) => _owner.HandleAsync(context);
    }

    private sealed class FakeDevice
    {
        public FakeDevice(string address, string alias, bool paired, bool connected)
        {
            Address = address;
            Alias = alias;
            Paired = paired;
            Connected = connected;
        }

        public string Address { get; }

        public string Alias { get; }

        public bool Paired { get; set; }

        public bool Connected { get; set; }
    }
}
