using Gesher.Bluetooth.DBus;
using Gesher.Core.Devices;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth.Audio;

public sealed class BluezCallAudioClient
{
    public const string HandsfreeUuid = "0000111e-0000-1000-8000-00805f9b34fb";
    public const string HandsfreeAgUuid = "0000111f-0000-1000-8000-00805f9b34fb";
    public const string HeadsetUuid = "00001108-0000-1000-8000-00805f9b34fb";
    private const string MediaTransportInterface = "org.bluez.MediaTransport1";

    private readonly BluezSystemConnection _system;
    private readonly ExclusivePhoneRegistry _registry;
    private string? _engagedDevicePath;

    public BluezCallAudioClient(BluezSystemConnection system, ExclusivePhoneRegistry registry)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    public async Task EngageForCallAsync(CancellationToken cancellationToken)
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

        _engagedDevicePath = devicePath;
        await TryConnectProfileAsync(devicePath, HandsfreeAgUuid);
        await TryConnectProfileAsync(devicePath, HandsfreeUuid);
        await TryConnectProfileAsync(devicePath, HeadsetUuid);
    }

    public async Task ReleaseFromCallAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string? devicePath = _engagedDevicePath;
        if (devicePath is null)
        {
            PhoneRegistration? registration = _registry.Current;
            if (registration is not null)
            {
                devicePath = await FindDevicePathAsync(registration.DeviceId);
            }
        }

        if (devicePath is null)
        {
            return;
        }

        await TryDisconnectProfileAsync(devicePath, HandsfreeAgUuid);
        await TryDisconnectProfileAsync(devicePath, HandsfreeUuid);
        await TryDisconnectProfileAsync(devicePath, HeadsetUuid);
        _engagedDevicePath = null;
    }

    public async Task<string?> TryGetRegisteredBondKeyAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return null;
        }

        string? devicePath = await FindDevicePathAsync(registration.DeviceId);
        return devicePath is null ? null : ExtractBondKey(devicePath);
    }

    public async Task<IReadOnlyList<CallAudioTransportSnapshot>> ListCallTransportsAsync(
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return [];
        }

        string? devicePath = await FindDevicePathAsync(registration.DeviceId);
        if (devicePath is null)
        {
            return [];
        }

        return await ListTransportsUnderAsync(devicePath);
    }

    private async Task TryConnectProfileAsync(string devicePath, string uuid)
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

            await _system.Connection.CallMethodAsync(request);
        }
        catch (DBusExceptionBase)
        {
        }
    }

    private async Task TryDisconnectProfileAsync(string devicePath, string uuid)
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
                    member: "DisconnectProfile");
                writer.WriteString(uuid);
                request = writer.CreateMessage();
            }

            await _system.Connection.CallMethodAsync(request);
        }
        catch (DBusExceptionBase)
        {
        }
    }

    private Task<string?> FindDevicePathAsync(DeviceId deviceId)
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

        return _system.Connection.CallMethodAsync(
            request,
            static (Message message, object? state) => FindPath(message, (DeviceId)state!),
            deviceId);
    }

    private Task<IReadOnlyList<CallAudioTransportSnapshot>> ListTransportsUnderAsync(string devicePath)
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

        return _system.Connection.CallMethodAsync(
            request,
            static (Message message, object? state) => ParseTransports(message, (string)state!),
            devicePath);
    }

    private static string? FindPath(Message message, DeviceId deviceId)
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

    private static IReadOnlyList<CallAudioTransportSnapshot> ParseTransports(Message message, string devicePath)
    {
        List<CallAudioTransportSnapshot> items = [];
        Reader reader = message.GetBodyReader();
        ArrayEnd objectsEnd = reader.ReadDictionaryStart();
        while (reader.HasNext(objectsEnd))
        {
            string path = reader.ReadObjectPathAsString();
            if (!path.StartsWith(devicePath + "/", StringComparison.Ordinal))
            {
                ArrayEnd skipInterfaces = reader.ReadDictionaryStart();
                while (reader.HasNext(skipInterfaces))
                {
                    _ = reader.ReadString();
                    _ = reader.ReadDictionaryOfStringToVariantValue();
                }

                continue;
            }

            Dictionary<string, VariantValue>? transport = null;
            ArrayEnd interfacesEnd = reader.ReadDictionaryStart();
            while (reader.HasNext(interfacesEnd))
            {
                string interfaceName = reader.ReadString();
                Dictionary<string, VariantValue> properties = reader.ReadDictionaryOfStringToVariantValue();
                if (string.Equals(interfaceName, MediaTransportInterface, StringComparison.Ordinal))
                {
                    transport = properties;
                }
            }

            if (transport is null)
            {
                continue;
            }

            string uuid = ReadString(transport, "UUID");
            string state = ReadString(transport, "State");
            items.Add(new CallAudioTransportSnapshot(path, uuid, state, IsCallTransportUuid(uuid)));
        }

        return items;
    }

    private static bool IsCallTransportUuid(string uuid)
    {
        return string.Equals(uuid, HandsfreeUuid, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(uuid, HandsfreeAgUuid, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(uuid, HeadsetUuid, StringComparison.OrdinalIgnoreCase);
    }

    private static string ReadString(Dictionary<string, VariantValue> properties, string key)
    {
        if (!properties.TryGetValue(key, out VariantValue value))
        {
            return string.Empty;
        }

        return value.GetString();
    }

    private static string ExtractBondKey(string path)
    {
        const string marker = "/dev_";
        int index = path.IndexOf(marker, StringComparison.Ordinal);
        if (index < 0)
        {
            return string.Empty;
        }

        string tail = path[(index + marker.Length)..];
        int slash = tail.IndexOf('/');
        string encoded = slash < 0 ? tail : tail[..slash];
        return encoded.Replace('_', ':');
    }
}

public readonly record struct CallAudioTransportSnapshot(
    string Path,
    string Uuid,
    string State,
    bool IsCallProfile);
