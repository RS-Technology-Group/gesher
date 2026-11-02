using Gesher.Application.Ports;
using Tmds.DBus.Protocol;

namespace Gesher.Daemon.Session;

public sealed class Login1ScreenLockProbe : IScreenLockProbe, IAsyncDisposable
{
    private const string Service = "org.freedesktop.login1";
    private const string ManagerPath = "/org/freedesktop/login1";
    private const string ManagerInterface = "org.freedesktop.login1.Manager";
    private const string SessionInterface = "org.freedesktop.login1.Session";
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    private readonly DBusConnection _connection;
    private string? _sessionPath;
    private bool _connected;

    public Login1ScreenLockProbe()
    {
        _connection = new DBusConnection(DBusAddress.System!);
    }

    public async Task<bool> IsLockedAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await EnsureConnectedAsync();
            string sessionPath = await ResolveSessionPathAsync();
            return await GetLockedHintAsync(sessionPath);
        }
        catch (Exception)
        {
            return false;
        }
    }

    public ValueTask DisposeAsync()
    {
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task EnsureConnectedAsync()
    {
        if (_connected)
        {
            return;
        }

        await _connection.ConnectAsync();
        _connected = true;
    }

    private async Task<string> ResolveSessionPathAsync()
    {
        if (!string.IsNullOrEmpty(_sessionPath))
        {
            return _sessionPath;
        }

        uint pid = (uint)Environment.ProcessId;
        MessageBuffer request;
        {
            MessageWriter writer = _connection.GetMessageWriter();
            try
            {
                writer.WriteMethodCallHeader(
                    destination: Service,
                    path: ManagerPath,
                    @interface: ManagerInterface,
                    signature: "u",
                    member: "GetSessionByPID");
                writer.WriteUInt32(pid);
                request = writer.CreateMessage();
            }
            finally
            {
                writer.Dispose();
            }
        }

        string path = await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadString(),
            null);
        _sessionPath = path;
        return path;
    }

    private async Task<bool> GetLockedHintAsync(string sessionPath)
    {
        MessageBuffer request;
        {
            MessageWriter writer = _connection.GetMessageWriter();
            try
            {
                writer.WriteMethodCallHeader(
                    destination: Service,
                    path: sessionPath,
                    @interface: PropertiesInterface,
                    signature: "ss",
                    member: "Get");
                writer.WriteString(SessionInterface);
                writer.WriteString("LockedHint");
                request = writer.CreateMessage();
            }
            finally
            {
                writer.Dispose();
            }
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return reader.ReadVariantValue().GetBool();
            },
            null);
    }
}

public sealed class NullScreenLockProbe : IScreenLockProbe
{
    public Task<bool> IsLockedAsync(CancellationToken cancellationToken) =>
        Task.FromResult(false);
}
