using Gesher.Application.Ports;
using Gesher.Bluetooth.DBus;
using Gesher.Bluetooth.Obex;
using Gesher.Core.Devices;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth.Probes;

public sealed class BluezPairingProfileWake : IPairingProfileWake
{
    private readonly BluezSystemConnection _system;
    private readonly IDeviceInventory _inventory;

    public BluezPairingProfileWake(BluezSystemConnection system, IDeviceInventory inventory)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
        _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
    }

    public async Task WakeAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();

        DiscoveredDevice? device = await WaitConnectedAsync(deviceId, TimeSpan.FromSeconds(20), cancellationToken);
        if (device is null)
        {
            return;
        }

        string? address = await ObexClient.ResolveRegisteredAddressAsync(_system.Connection, deviceId);
        if (string.IsNullOrWhiteSpace(address))
        {
            return;
        }

        for (int attempt = 1; attempt <= 5; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (attempt > 1)
            {
                await Task.Delay(TimeSpan.FromSeconds(4), cancellationToken);
            }

            SessionBusConnection bus = new();
            await bus.ConnectAsync();
            try
            {
                await ObexClient.RemoveMapSessionsForAsync(bus.Connection, address);
                ObjectPath path = await CreateMapAsync(bus.Connection, address);
                try
                {
                    await ObexClient.RemoveSessionAsync(bus.Connection, path);
                }
                catch (DBusExceptionBase)
                {
                }
            }
            catch (DBusExceptionBase)
            {
            }
            finally
            {
                await bus.DisposeAsync();
            }

            _ = await TryConnectMapProfileAsync(deviceId);
        }
    }

    private async Task<bool> TryConnectMapProfileAsync(DeviceId deviceId)
    {
        string? devicePath = await FindDevicePathAsync(deviceId);
        if (devicePath is null)
        {
            return false;
        }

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
                writer.WriteString("00001132-0000-1000-8000-00805f9b34fb");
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
            static (Message message, object? state) =>
            {
                DeviceId id = (DeviceId)state!;
                Reader reader = message.GetBodyReader();
                ArrayEnd objectsEnd = reader.ReadDictionaryStart();
                while (reader.HasNext(objectsEnd))
                {
                    string path = reader.ReadObjectPathAsString();
                    bool isDevice = false;
                    ArrayEnd interfacesEnd = reader.ReadDictionaryStart();
                    while (reader.HasNext(interfacesEnd))
                    {
                        string iface = reader.ReadString();
                        _ = reader.ReadDictionaryOfStringToVariantValue();
                        if (string.Equals(iface, BluezProperties.DeviceInterface, StringComparison.Ordinal))
                        {
                            isDevice = true;
                        }
                    }

                    if (!isDevice)
                    {
                        continue;
                    }

                    const string marker = "/dev_";
                    int index = path.LastIndexOf(marker, StringComparison.Ordinal);
                    if (index < 0)
                    {
                        continue;
                    }

                    string bond = path[(index + marker.Length)..].Replace("_", ":", StringComparison.Ordinal);
                    if (DeviceId.FromBondKey(bond).Equals(id))
                    {
                        return path;
                    }
                }

                return null;
            },
            deviceId);
    }

    private async Task<DiscoveredDevice?> WaitConnectedAsync(
        DeviceId deviceId,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DiscoveredDevice? device = await _inventory.FindByDeviceIdAsync(deviceId, cancellationToken);
            if (device is not null && device.Connected)
            {
                return device;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }

        return null;
    }

    private static async Task<ObjectPath> CreateMapAsync(DBusConnection connection, string address)
    {
        try
        {
            return await ObexClient.CreateSessionAsync(connection, address, "map");
        }
        catch (DBusExceptionBase)
        {
            return await ObexClient.CreateSessionAsync(connection, address, "map", channel: 2);
        }
    }
}
