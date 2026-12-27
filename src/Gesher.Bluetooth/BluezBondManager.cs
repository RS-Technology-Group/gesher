using Gesher.Application.Ports;
using Gesher.Bluetooth.DBus;
using Gesher.Core.Devices;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth;

public sealed class BluezBondManager : IBondManager
{
    private const string BearerLeInterface = "org.bluez.Bearer.LE1";

    private readonly BluezSystemConnection _connection;
    private readonly string _adapterPath;
    private readonly SemaphoreSlim _softReconnectGate = new(1, 1);

    public BluezBondManager(BluezSystemConnection connection, string adapterPath = "/org/bluez/hci0")
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        ArgumentException.ThrowIfNullOrWhiteSpace(adapterPath);
        _adapterPath = adapterPath;
    }

    public async Task RemoveBondAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();

        string? devicePath = await FindDevicePathAsync(deviceId);
        if (devicePath is null)
        {
            return;
        }

        try
        {
            await CallDeviceMethodAsync(devicePath, "Disconnect");
        }
        catch (DBusExceptionBase)
        {
        }

        await CallAdapterRemoveDeviceAsync(devicePath);
    }

    public async Task<bool> TryAwaitLeBondAsync(DeviceId deviceId, TimeSpan timeout, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();

        string? devicePath = await FindDevicePathAsync(deviceId);
        if (devicePath is null)
        {
            return false;
        }

        try
        {
            await BluezProperties.SetStringAsync(
                _connection.Connection,
                devicePath,
                BluezProperties.DeviceInterface,
                "PreferredBearer",
                "le");
        }
        catch (DBusExceptionBase)
        {
        }

        DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await IsLeBondedAsync(devicePath))
            {
                return true;
            }

            _ = await TryCallAsync(devicePath, BearerLeInterface, "Connect");
            if (await IsLeBondedAsync(devicePath))
            {
                return true;
            }

            _ = await TryCallAsync(devicePath, BluezProperties.DeviceInterface, "Pair");
            if (await IsLeBondedAsync(devicePath))
            {
                return true;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(800), cancellationToken);
        }

        return await IsLeBondedAsync(devicePath);
    }

    public async Task SetTrustedAsync(DeviceId deviceId, bool trusted, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();
        string? devicePath = await FindDevicePathAsync(deviceId);
        if (devicePath is null)
        {
            return;
        }

        try
        {
            await BluezProperties.SetBoolAsync(
                _connection.Connection,
                devicePath,
                BluezProperties.DeviceInterface,
                "Trusted",
                trusted);
        }
        catch (DBusExceptionBase)
        {
        }
    }

    public async Task SoftReconnectAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();
        await _softReconnectGate.WaitAsync(cancellationToken);
        try
        {
            string? devicePath = await FindDevicePathAsync(deviceId);
            if (devicePath is null)
            {
                return;
            }

            _ = await TryCallAsync(devicePath, BluezProperties.DeviceInterface, "Disconnect");
            _ = await WaitConnectedAsync(devicePath, expected: false, TimeSpan.FromSeconds(12), cancellationToken);
            await Task.Delay(TimeSpan.FromSeconds(6), cancellationToken);
            await PreferClassicBearerAsync(devicePath);
            for (int attempt = 0; attempt < 10; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (await ConnectOnceAsync(devicePath, cancellationToken))
                {
                    await Task.Delay(TimeSpan.FromSeconds(4), cancellationToken);
                    return;
                }

                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
        }
        finally
        {
            _softReconnectGate.Release();
        }
    }

    public async Task ConnectLinkAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        if (!await _softReconnectGate.WaitAsync(0, cancellationToken))
        {
            return;
        }

        try
        {
            string? devicePath = await FindDevicePathAsync(deviceId);
            if (devicePath is null)
            {
                return;
            }

            await PreferClassicBearerAsync(devicePath);
            _ = await ConnectOnceAsync(devicePath, cancellationToken);
        }
        finally
        {
            _softReconnectGate.Release();
        }
    }

    public async Task DisconnectLinkAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();

        string? devicePath = await FindDevicePathAsync(deviceId);
        if (devicePath is null)
        {
            return;
        }

        _ = await TryCallAsync(devicePath, BluezProperties.DeviceInterface, "Disconnect");
        _ = await WaitConnectedAsync(devicePath, expected: false, TimeSpan.FromSeconds(12), cancellationToken);
    }

    private async Task PreferClassicBearerAsync(string devicePath)
    {
        try
        {
            await BluezProperties.SetStringAsync(
                _connection.Connection,
                devicePath,
                BluezProperties.DeviceInterface,
                "PreferredBearer",
                "bredr");
        }
        catch (DBusExceptionBase)
        {
        }
    }

    private async Task<bool> ConnectOnceAsync(string devicePath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            _ = await TryCallAsync(devicePath, BluezProperties.DeviceInterface, "Connect")
                .WaitAsync(cancellationToken);
            return await WaitConnectedAsync(
                devicePath, expected: true, TimeSpan.FromSeconds(10), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // BlueZ keeps a pending Connect alive until Disconnect. Keep a link that is already up.
            if (!await WaitConnectedAsync(devicePath, expected: true, TimeSpan.FromMilliseconds(1), CancellationToken.None))
            {
                _ = await TryCallAsync(devicePath, BluezProperties.DeviceInterface, "Disconnect");
            }

            throw;
        }
    }

    private async Task<bool> WaitConnectedAsync(
        string devicePath,
        bool expected,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                bool connected = await BluezProperties.GetBoolAsync(
                    _connection.Connection,
                    devicePath,
                    BluezProperties.DeviceInterface,
                    "Connected");
                if (connected == expected)
                {
                    return true;
                }
            }
            catch (DBusExceptionBase)
            {
            }

            await Task.Delay(TimeSpan.FromMilliseconds(400), cancellationToken);
        }

        return false;
    }

    private async Task<bool> IsLeBondedAsync(string devicePath)
    {
        try
        {
            if (await BluezProperties.GetBoolAsync(
                    _connection.Connection,
                    devicePath,
                    BearerLeInterface,
                    "Bonded"))
            {
                return true;
            }

            return await BluezProperties.GetBoolAsync(
                _connection.Connection,
                devicePath,
                BearerLeInterface,
                "Paired");
        }
        catch (DBusExceptionBase)
        {
            return false;
        }
    }

    private async Task<bool> TryCallAsync(string devicePath, string iface, string member)
    {
        try
        {
            DBusConnection connection = _connection.Connection;
            MessageBuffer request;
            {
                using MessageWriter writer = connection.GetMessageWriter();
                writer.WriteMethodCallHeader(
                    destination: BluezProperties.Service,
                    path: devicePath,
                    @interface: iface,
                    member: member);
                request = writer.CreateMessage();
            }

            Task call = connection.CallMethodAsync(request);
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

    private async Task<string?> FindDevicePathAsync(DeviceId deviceId)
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

        return await connection.CallMethodAsync(
            request,
            static (Message message, object? state) => FindPath(message, (DeviceId)state!),
            deviceId);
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
            if (bondKey.Length == 0)
            {
                continue;
            }

            if (DeviceId.FromBondKey(bondKey).Equals(deviceId))
            {
                return path;
            }
        }

        return null;
    }

    private Task CallDeviceMethodAsync(string devicePath, string member)
    {
        DBusConnection connection = _connection.Connection;
        MessageBuffer request;
        {
            using MessageWriter writer = connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: devicePath,
                @interface: BluezProperties.DeviceInterface,
                member: member);
            request = writer.CreateMessage();
        }

        return connection.CallMethodAsync(request);
    }

    private Task CallAdapterRemoveDeviceAsync(string devicePath)
    {
        DBusConnection connection = _connection.Connection;
        MessageBuffer request;
        {
            using MessageWriter writer = connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: _adapterPath,
                @interface: BluezProperties.AdapterInterface,
                signature: "o",
                member: "RemoveDevice");
            writer.WriteObjectPath(devicePath);
            request = writer.CreateMessage();
        }

        return connection.CallMethodAsync(request);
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
