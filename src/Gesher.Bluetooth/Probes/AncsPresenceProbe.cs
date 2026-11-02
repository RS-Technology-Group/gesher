using Gesher.Application.Ports;
using Gesher.Bluetooth.Ancs;
using Gesher.Bluetooth.DBus;
using Gesher.Core.Authorization;
using Gesher.Core.Devices;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth.Probes;

public sealed class AncsPresenceProbe : IResourceProbe
{
    public const string PhonebookAccessUuid = "0000112f-0000-1000-8000-00805f9b34fb";

    private readonly BluezSystemConnection _system;
    private readonly ExclusivePhoneRegistry _registry;
    private readonly string _serviceUuid;

    public AncsPresenceProbe(
        BluezSystemConnection system,
        ExclusivePhoneRegistry registry,
        ResourceKind kind = ResourceKind.Notifications,
        string? serviceUuid = null)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        if (kind is not (ResourceKind.Notifications or ResourceKind.Messages or ResourceKind.Contacts))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        Kind = kind;
        _serviceUuid = string.IsNullOrWhiteSpace(serviceUuid)
            ? BluezAncsClient.AncsServiceUuid
            : serviceUuid;
    }

    public ResourceKind Kind { get; }

    public async Task<AuthorizationStatus> ProbeAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_registry.Current is null)
        {
            return AuthorizationStatus.NeedsAuthorization;
        }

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
            static (Message message, object? state) =>
            {
                (DeviceId deviceId, string serviceUuid) = ((DeviceId, string))state!;
                return ResolveAuthorization(message, deviceId, serviceUuid);
            },
            (_registry.Current.DeviceId, _serviceUuid));
    }

    private static AuthorizationStatus ResolveAuthorization(Message message, DeviceId deviceId, string serviceUuid)
    {
        string? devicePath = null;
        bool connected = false;
        bool uuidListed = false;
        Reader reader = message.GetBodyReader();
        ArrayEnd objectsEnd = reader.ReadDictionaryStart();
        List<(string Path, Dictionary<string, Dictionary<string, VariantValue>> Interfaces)> objects = [];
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

            objects.Add((path, interfaces));
            if (interfaces.TryGetValue(BluezProperties.DeviceInterface, out Dictionary<string, VariantValue>? deviceProps))
            {
                string bondKey = ExtractBondKey(path);
                if (bondKey.Length == 0 || !DeviceId.FromBondKey(bondKey).Equals(deviceId))
                {
                    continue;
                }

                devicePath = path;
                connected = deviceProps.TryGetValue("Connected", out VariantValue connectedValue) &&
                            connectedValue.GetBool();
                uuidListed = DeviceListsUuid(deviceProps, serviceUuid);
            }
        }

        if (devicePath is null || !connected)
        {
            return AuthorizationStatus.Unavailable;
        }

        if (uuidListed)
        {
            return AuthorizationStatus.Authorized;
        }

        foreach ((string path, Dictionary<string, Dictionary<string, VariantValue>> interfaces) in objects)
        {
            if (!path.StartsWith(devicePath, StringComparison.Ordinal))
            {
                continue;
            }

            if (interfaces.TryGetValue("org.bluez.GattService1", out Dictionary<string, VariantValue>? svc) &&
                svc.TryGetValue("UUID", out VariantValue uuid) &&
                string.Equals(uuid.GetString(), serviceUuid, StringComparison.OrdinalIgnoreCase))
            {
                return AuthorizationStatus.Authorized;
            }
        }

        return AuthorizationStatus.NeedsAuthorization;
    }

    private static bool DeviceListsUuid(Dictionary<string, VariantValue> deviceProps, string serviceUuid)
    {
        if (!deviceProps.TryGetValue("UUIDs", out VariantValue uuids))
        {
            return false;
        }

        try
        {
            foreach (string entry in uuids.GetArray<string>())
            {
                if (string.Equals(entry, serviceUuid, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }
        catch (Exception)
        {
            return false;
        }

        return false;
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
}
