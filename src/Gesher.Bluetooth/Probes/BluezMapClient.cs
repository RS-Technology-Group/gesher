using Gesher.Application.Ports;
using Gesher.Bluetooth.Obex;
using Gesher.Core.Devices;
using Gesher.Core.Messages;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth.Probes;

public sealed class BluezMapClient : IMessageClient, IAsyncDisposable
{
    private readonly BluezSystemConnection _system;
    private readonly ExclusivePhoneRegistry _registry;
    private readonly IDeviceInventory _inventory;
    private readonly IClock _clock;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private SessionBusConnection? _bus;
    private ObjectPath? _sessionPath;
    private string? _sessionAddress;
    private DateTimeOffset _nextOpenAttemptUtc = DateTimeOffset.MinValue;

    public BluezMapClient(
        BluezSystemConnection system,
        ExclusivePhoneRegistry registry,
        IDeviceInventory inventory,
        IClock clock)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<IReadOnlyList<IncomingMessage>> FetchInboxAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!await EnsureSessionAsync(cancellationToken))
            {
                return [];
            }

            PhoneRegistration registration = _registry.Current!;
            await ObexClient.SetFolderAsync(_bus!.Connection, _sessionPath!.Value, "telecom/msg/inbox");
            return await ListAndPullAsync(
                _bus.Connection,
                _sessionPath.Value,
                registration.DeviceId,
                cancellationToken);
        }
        catch (DBusExceptionBase)
        {
            await DropSessionAsync();
            return [];
        }
        catch (InvalidOperationException)
        {
            await DropSessionAsync();
            return [];
        }
        catch (TimeoutException)
        {
            await DropSessionAsync();
            return [];
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> SendSmsAsync(string recipient, string body, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string content;
        try
        {
            content = BMessageWriter.BuildSms(recipient, body);
        }
        catch (ArgumentException)
        {
            return false;
        }

        string tempFile = Path.Combine(Path.GetTempPath(), $"gesher-map-out-{Guid.NewGuid():N}.bmsg");
        await _gate.WaitAsync(cancellationToken);
        try
        {
            _nextOpenAttemptUtc = DateTimeOffset.MinValue;
            if (!await EnsureSessionAsync(cancellationToken))
            {
                return false;
            }

            await File.WriteAllTextAsync(tempFile, content, cancellationToken);
            (ObjectPath transfer, Dictionary<string, VariantValue> props) = await ObexClient.PushMessageAsync(
                _bus!.Connection,
                _sessionPath!.Value,
                tempFile,
                "telecom/msg/outbox",
                new Dictionary<string, VariantValue>(StringComparer.Ordinal));
            string? initial = ObexClient.ReadTransferStatus(props);
            await ObexClient.WaitTransferCompleteAsync(
                _bus.Connection,
                transfer,
                TimeSpan.FromSeconds(60),
                initial,
                cancellationToken);
            return true;
        }
        catch (DBusExceptionBase)
        {
            await DropSessionAsync();
            return false;
        }
        catch (InvalidOperationException)
        {
            await DropSessionAsync();
            return false;
        }
        catch (TimeoutException)
        {
            await DropSessionAsync();
            return false;
        }
        finally
        {
            TryDelete(tempFile);
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync();
        try
        {
            await DropSessionAsync();
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
    }

    private async Task<bool> EnsureSessionAsync(CancellationToken cancellationToken)
    {
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return false;
        }

        DiscoveredDevice? device = await _inventory.FindByDeviceIdAsync(registration.DeviceId, cancellationToken);
        if (device is null || !device.Connected)
        {
            await DropSessionAsync();
            return false;
        }

        string? address = await ObexClient.ResolveRegisteredAddressAsync(_system.Connection, registration.DeviceId);
        if (address is null)
        {
            return false;
        }

        if (_bus is not null &&
            _sessionPath is not null &&
            string.Equals(_sessionAddress, address, StringComparison.OrdinalIgnoreCase) &&
            await ObexClient.IsMessageAccessAliveAsync(_bus.Connection, _sessionPath.Value))
        {
            return true;
        }

        if (_clock.UtcNow < _nextOpenAttemptUtc)
        {
            return false;
        }

        await DropSessionAsync();
        SessionBusConnection bus = new();
        await bus.ConnectAsync();
        try
        {
            try
            {
                await ObexClient.RemoveMapSessionsForAsync(bus.Connection, address);
            }
            catch (DBusExceptionBase)
            {
            }

            ObjectPath sessionPath = await TryCreateMapSessionAsync(bus.Connection, address);
            for (int attempt = 0; attempt < 20; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (await ObexClient.IsMessageAccessAliveAsync(bus.Connection, sessionPath))
                {
                    _bus = bus;
                    _sessionPath = sessionPath;
                    _sessionAddress = address;
                    return true;
                }

                await Task.Delay(100, cancellationToken);
            }

            try
            {
                await ObexClient.RemoveSessionAsync(bus.Connection, sessionPath);
            }
            catch (DBusExceptionBase)
            {
            }

            await bus.DisposeAsync();
            _nextOpenAttemptUtc = _clock.UtcNow.AddSeconds(15);
            return false;
        }
        catch (DBusExceptionBase)
        {
            await bus.DisposeAsync();
            _nextOpenAttemptUtc = _clock.UtcNow.AddSeconds(15);
            return false;
        }
    }

    private async Task DropSessionAsync()
    {
        if (_bus is not null && _sessionPath is not null)
        {
            try
            {
                await ObexClient.RemoveSessionAsync(_bus.Connection, _sessionPath.Value);
            }
            catch (DBusExceptionBase)
            {
            }
        }

        if (_bus is not null)
        {
            await _bus.DisposeAsync();
        }

        _bus = null;
        _sessionPath = null;
        _sessionAddress = null;
    }

    private static async Task<ObjectPath> TryCreateMapSessionAsync(DBusConnection connection, string address)
    {
        try
        {
            return await ObexClient.CreateSessionAsync(connection, address, "map");
        }
        catch (DBusExceptionBase)
        {
            return await ObexClient.CreateSessionAsync(
                connection,
                address,
                "map",
                channel: 2);
        }
    }

    private async Task<IReadOnlyList<IncomingMessage>> ListAndPullAsync(
        DBusConnection connection,
        ObjectPath sessionPath,
        DeviceId deviceId,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<(ObjectPath Path, Dictionary<string, VariantValue> Properties)> listed =
            await ObexClient.ListMessagesAsync(
                connection,
                sessionPath,
                string.Empty,
                new Dictionary<string, VariantValue>
                {
                    ["MaxCount"] = VariantValue.UInt16(50)
                });

        List<IncomingMessage> result = [];
        DateTimeOffset now = _clock.UtcNow;
        int index = 0;
        foreach ((ObjectPath path, Dictionary<string, VariantValue> properties) in listed)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string handle = ReadString(properties, "Handle")
                ?? ReadString(properties, "SenderAddress")
                ?? $"map-{index}";
            string? tempFile = Path.Combine(Path.GetTempPath(), $"gesher-map-{Guid.NewGuid():N}.bmsg");
            try
            {
                (ObjectPath transfer, Dictionary<string, VariantValue> transferProps) =
                    await ObexClient.GetMessageAsync(connection, path, tempFile, attachment: false);
                if (transferProps.TryGetValue("Filename", out VariantValue fileProp))
                {
                    string filename = fileProp.GetString();
                    if (!string.IsNullOrWhiteSpace(filename))
                    {
                        tempFile = filename;
                    }
                }

                await ObexClient.WaitTransferCompleteAsync(
                    connection,
                    transfer,
                    TimeSpan.FromSeconds(60),
                    cancellationToken);
                string content = await File.ReadAllTextAsync(tempFile, cancellationToken);
                IncomingMessage? message = BMessageParser.TryParse(deviceId, handle, content, now);
                if (message is not null)
                {
                    result.Add(message);
                }
            }
            finally
            {
                TryDelete(tempFile);
            }

            index++;
        }

        return result;
    }

    private static string? ReadString(Dictionary<string, VariantValue> properties, string key) =>
        properties.TryGetValue(key, out VariantValue value) ? value.GetString() : null;

    private static void TryDelete(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
