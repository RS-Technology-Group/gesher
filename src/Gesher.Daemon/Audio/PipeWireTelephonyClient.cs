using Gesher.Application.Ports;
using Gesher.Core.Devices;
using Tmds.DBus.Protocol;

namespace Gesher.Daemon.Audio;

public sealed class PipeWireTelephonyClient : IAsyncDisposable
{
    private const string Service = "org.pipewire.Telephony";
    private const string RootPath = "/org/pipewire/Telephony";
    private const string ObjectManager = "org.freedesktop.DBus.ObjectManager";
    private const string Properties = "org.freedesktop.DBus.Properties";
    private const string AgInterface = "org.pipewire.Telephony.AudioGateway1";
    private const string TransportInterface = "org.pipewire.Telephony.AudioGatewayTransport1";
    private const string CallInterface = "org.pipewire.Telephony.Call1";
    private const string OfonoVoiceCallManager = "org.ofono.VoiceCallManager";

    private readonly ExclusivePhoneRegistry _registry;
    private readonly DBusConnection _connection;
    private bool _connected;

    public PipeWireTelephonyClient(ExclusivePhoneRegistry registry)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _connection = new DBusConnection(DBusAddress.Session!);
    }

    public async Task ConnectAsync()
    {
        if (_connected)
        {
            return;
        }

        await _connection.ConnectAsync();
        _connected = true;
    }

    public async Task<bool> EnsureGatewayAsync(string bondKey, CancellationToken cancellationToken)
    {
        await ConnectAsync();
        cancellationToken.ThrowIfCancellationRequested();
        string? path = await FindGatewayPathAsync(bondKey);
        return path is not null;
    }

    public async Task<bool> ActivateTransportAsync(string bondKey, CancellationToken cancellationToken)
    {
        await ConnectAsync();
        cancellationToken.ThrowIfCancellationRequested();
        string? path = await FindGatewayPathAsync(bondKey);
        if (path is null)
        {
            return false;
        }

        try
        {
            MessageBuffer request;
            {
                using MessageWriter writer = _connection.GetMessageWriter();
                writer.WriteMethodCallHeader(
                    destination: Service,
                    path: path,
                    @interface: TransportInterface,
                    member: "Activate");
                request = writer.CreateMessage();
            }

            await _connection.CallMethodAsync(request);
            return true;
        }
        catch (DBusExceptionBase)
        {
            return false;
        }
    }

    public async Task<bool> AnswerIncomingAsync(string bondKey, CancellationToken cancellationToken)
    {
        await ConnectAsync();
        string? callPath = await FindCallablePathAsync(bondKey, answerable: true, cancellationToken);
        if (callPath is null)
        {
            return false;
        }

        return await CallMethodAsync(callPath, CallInterface, "Answer");
    }

    public async Task<bool> RejectIncomingAsync(string bondKey, CancellationToken cancellationToken)
    {
        await ConnectAsync();
        string? callPath = await FindCallablePathAsync(bondKey, answerable: false, cancellationToken);
        if (callPath is not null)
        {
            if (await CallMethodAsync(callPath, CallInterface, "Hangup"))
            {
                return true;
            }
        }

        string? ag = await FindGatewayPathAsync(bondKey);
        if (ag is null)
        {
            return false;
        }

        return await CallMethodAsync(ag, AgInterface, "HangupAll") ||
               await CallMethodAsync(ag, OfonoVoiceCallManager, "HangupAll");
    }

    public async Task<bool> DialAsync(string bondKey, string number, CancellationToken cancellationToken)
    {
        await ConnectAsync();
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(number))
        {
            return false;
        }

        string? ag = await FindGatewayPathAsync(bondKey);
        if (ag is null)
        {
            return false;
        }

        if (await CallMethodWithStringAsync(ag, AgInterface, "Dial", number) ||
            await CallMethodWithStringAsync(ag, OfonoVoiceCallManager, "Dial", number))
        {
            _ = await ActivateTransportAsync(bondKey, cancellationToken);
            return true;
        }

        return false;
    }

    public async Task<bool> HasLiveCallAsync(string bondKey, CancellationToken cancellationToken)
    {
        TelephonyCallSnapshot snapshot = await GetTelephonySnapshotAsync(bondKey, cancellationToken);
        return snapshot.Kind == TelephonyCallKind.Active;
    }

    public async Task<TelephonyCallSnapshot> GetTelephonySnapshotAsync(
        string bondKey,
        CancellationToken cancellationToken)
    {
        await ConnectAsync();
        cancellationToken.ThrowIfCancellationRequested();
        string? ag = await FindGatewayPathAsync(bondKey);
        if (ag is null)
        {
            return new TelephonyCallSnapshot(TelephonyCallKind.None, string.Empty);
        }

        try
        {
            IReadOnlyList<(string Path, string State, string LineId)> calls = await ListCallsAsync(ag);
            (string Path, string State, string LineId)? incoming = null;
            (string Path, string State, string LineId)? active = null;
            foreach ((string path, string state, string lineId) in calls)
            {
                if (IsIncomingState(state))
                {
                    incoming = (path, state, lineId);
                    break;
                }

                if (active is null && IsLiveState(state))
                {
                    active = (path, state, lineId);
                }
            }

            if (incoming is not null)
            {
                return new TelephonyCallSnapshot(TelephonyCallKind.Incoming, incoming.Value.LineId);
            }

            if (active is not null)
            {
                return new TelephonyCallSnapshot(TelephonyCallKind.Active, active.Value.LineId);
            }
        }
        catch (DBusExceptionBase)
        {
        }

        return new TelephonyCallSnapshot(TelephonyCallKind.None, string.Empty);
    }

    public ValueTask DisposeAsync()
    {
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task<string?> FindCallablePathAsync(
        string bondKey,
        bool answerable,
        CancellationToken cancellationToken)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string? ag = await FindGatewayPathAsync(bondKey);
            if (ag is not null)
            {
                IReadOnlyList<(string Path, string State, string LineId)> calls = await ListCallsAsync(ag);
                foreach ((string path, string state, _) in calls)
                {
                    if (answerable)
                    {
                        if (IsIncomingState(state))
                        {
                            return path;
                        }
                    }
                    else if (IsRejectableState(state))
                    {
                        return path;
                    }
                }
            }

            await Task.Delay(200, cancellationToken);
        }

        return null;
    }

    private Task<string?> FindGatewayPathAsync(string bondKey)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: RootPath,
                @interface: ObjectManager,
                member: "GetManagedObjects");
            request = writer.CreateMessage();
        }

        string expected = bondKey.ToUpperInvariant();
        return _connection.CallMethodAsync(
            request,
            static (Message message, object? state) => ParseGateway(message, (string)state!),
            expected);
    }

    private Task<IReadOnlyList<(string Path, string State, string LineId)>> ListCallsAsync(string agPath)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: agPath,
                @interface: OfonoVoiceCallManager,
                member: "GetCalls");
            request = writer.CreateMessage();
        }

        return _connection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                List<(string, string, string)> items = [];
                ArrayEnd end = reader.ReadDictionaryStart();
                while (reader.HasNext(end))
                {
                    string path = reader.ReadObjectPathAsString();
                    Dictionary<string, VariantValue> props = reader.ReadDictionaryOfStringToVariantValue();
                    string state = props.TryGetValue("State", out VariantValue value)
                        ? value.GetString()
                        : string.Empty;
                    string lineId = string.Empty;
                    if (props.TryGetValue("LineIdentification", out VariantValue line) &&
                        line.Type == VariantValueType.String)
                    {
                        lineId = line.GetString();
                    }
                    else if (props.TryGetValue("Name", out VariantValue name) &&
                             name.Type == VariantValueType.String)
                    {
                        lineId = name.GetString();
                    }

                    items.Add((path, state, lineId));
                }

                return (IReadOnlyList<(string, string, string)>)items;
            },
            null);
    }

    private async Task<bool> CallMethodAsync(string path, string iface, string member)
    {
        try
        {
            MessageBuffer request;
            {
                using MessageWriter writer = _connection.GetMessageWriter();
                writer.WriteMethodCallHeader(
                    destination: Service,
                    path: path,
                    @interface: iface,
                    member: member);
                request = writer.CreateMessage();
            }

            await _connection.CallMethodAsync(request);
            return true;
        }
        catch (DBusExceptionBase)
        {
            return false;
        }
    }

    private async Task<bool> CallMethodWithStringAsync(string path, string iface, string member, string value)
    {
        try
        {
            MessageBuffer request;
            {
                using MessageWriter writer = _connection.GetMessageWriter();
                writer.WriteMethodCallHeader(
                    destination: Service,
                    path: path,
                    @interface: iface,
                    signature: "s",
                    member: member);
                writer.WriteString(value);
                request = writer.CreateMessage();
            }

            await _connection.CallMethodAsync(request);
            return true;
        }
        catch (DBusExceptionBase)
        {
            return false;
        }
    }

    private static string? ParseGateway(Message message, string expectedBondKey)
    {
        Reader reader = message.GetBodyReader();
        ArrayEnd objectsEnd = reader.ReadDictionaryStart();
        while (reader.HasNext(objectsEnd))
        {
            string path = reader.ReadObjectPathAsString();
            string? address = null;
            bool isAg = false;
            ArrayEnd interfacesEnd = reader.ReadDictionaryStart();
            while (reader.HasNext(interfacesEnd))
            {
                string iface = reader.ReadString();
                Dictionary<string, VariantValue> props = reader.ReadDictionaryOfStringToVariantValue();
                if (string.Equals(iface, AgInterface, StringComparison.Ordinal))
                {
                    isAg = true;
                    if (props.TryGetValue("Address", out VariantValue value))
                    {
                        address = value.GetString();
                    }
                }
            }

            if (isAg &&
                !string.IsNullOrWhiteSpace(address) &&
                string.Equals(address, expectedBondKey, StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }
        }

        return null;
    }

    private static bool IsIncomingState(string state) =>
        state.Equals("incoming", StringComparison.OrdinalIgnoreCase) ||
        state.Equals("waiting", StringComparison.OrdinalIgnoreCase);

    private static bool IsRejectableState(string state) =>
        IsIncomingState(state) ||
        IsLiveState(state);

    private static bool IsLiveState(string state) =>
        state.Equals("active", StringComparison.OrdinalIgnoreCase) ||
        state.Equals("alerting", StringComparison.OrdinalIgnoreCase) ||
        state.Equals("dialing", StringComparison.OrdinalIgnoreCase);
}
