using Gesher.Application.Ports;
using Gesher.Bluetooth.DBus;
using Gesher.Core.Devices;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth;

public sealed class BluezDeviceInventory : IDeviceInventory
{
    private readonly BluezSystemConnection _connection;

    public BluezDeviceInventory(BluezSystemConnection connection)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
    }

    public async Task<IReadOnlyList<DiscoveredDevice>> ListAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<RawDevice> raw = await ListRawAsync();
        return raw.Select(Map).ToArray();
    }

    public async Task<DiscoveredDevice?> FindByDeviceIdAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<RawDevice> raw = await ListRawAsync();
        RawDevice? match = raw.FirstOrDefault(device => DeviceId.FromBondKey(device.BondKey).Equals(deviceId));
        return match is null ? null : Map(match);
    }

    private Task<IReadOnlyList<RawDevice>> ListRawAsync()
    {
        DBusConnection connection = _connection.Connection;
        MessageBuffer request;
        {
            using MessageWriter writer = connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: BluezProperties.RootPath,
                @interface: BluezProperties.ObjectManagerInterface,
                member: "GetManagedObjects");
            request = writer.CreateMessage();
        }

        return connection.CallMethodAsync(
            request,
            static (Message message, object? _) => ParseManagedObjects(message),
            null);
    }

    private static IReadOnlyList<RawDevice> ParseManagedObjects(Message message)
    {
        Reader reader = message.GetBodyReader();
        List<RawDevice> devices = [];
        ArrayEnd objectsEnd = reader.ReadDictionaryStart();
        while (reader.HasNext(objectsEnd))
        {
            string path = reader.ReadObjectPathAsString();
            Dictionary<string, VariantValue>? deviceProperties = null;
            ArrayEnd interfacesEnd = reader.ReadDictionaryStart();
            while (reader.HasNext(interfacesEnd))
            {
                string interfaceName = reader.ReadString();
                Dictionary<string, VariantValue> properties = reader.ReadDictionaryOfStringToVariantValue();
                if (string.Equals(interfaceName, BluezProperties.DeviceInterface, StringComparison.Ordinal))
                {
                    deviceProperties = properties;
                }
            }

            if (deviceProperties is null)
            {
                continue;
            }

            string bondKey = ExtractBondKey(path);
            if (bondKey.Length == 0)
            {
                continue;
            }

            devices.Add(new RawDevice(
                bondKey,
                ReadDisplayName(deviceProperties),
                ReadBool(deviceProperties, "Paired"),
                ReadBool(deviceProperties, "Connected")));
        }

        return devices;
    }

    private static string ReadDisplayName(Dictionary<string, VariantValue> properties)
    {
        if (properties.TryGetValue("Alias", out VariantValue alias))
        {
            string value = alias.GetString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        if (properties.TryGetValue("Name", out VariantValue name))
        {
            return name.GetString();
        }

        return string.Empty;
    }

    private static bool ReadBool(Dictionary<string, VariantValue> properties, string key) =>
        properties.TryGetValue(key, out VariantValue value) && value.GetBool();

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

    private static DiscoveredDevice Map(RawDevice device) =>
        new(DeviceId.FromBondKey(device.BondKey), device.DisplayName, device.Paired, device.Connected);

    private sealed class RawDevice
    {
        public RawDevice(string bondKey, string displayName, bool paired, bool connected)
        {
            BondKey = bondKey;
            DisplayName = displayName;
            Paired = paired;
            Connected = connected;
        }

        public string BondKey { get; }

        public string DisplayName { get; }

        public bool Paired { get; }

        public bool Connected { get; }
    }
}
