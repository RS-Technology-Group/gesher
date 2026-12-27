using Gesher.Application.Ports;
using Tmds.DBus.Protocol;

namespace Gesher.Daemon.Session;

public sealed class Login1ScreenLockProbe : IScreenLockProbe
{
    private const string Service = "org.freedesktop.login1";
    private const string ManagerPath = "/org/freedesktop/login1";
    private const string ManagerInterface = "org.freedesktop.login1.Manager";
    private const string SessionInterface = "org.freedesktop.login1.Session";
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    private readonly string _address;

    public Login1ScreenLockProbe() : this(DBusAddress.System!) { }

    internal Login1ScreenLockProbe(string address) => _address = address;

    public async Task<bool> IsLockedAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            // A user service may outlive a login. Never reuse an old session hint.
            using DBusConnection connection = new(_address);
            return await QueryAsync(connection).WaitAsync(TimeSpan.FromSeconds(2), cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return true;
        }
    }

    private static async Task<bool> QueryAsync(DBusConnection connection)
    {
        await connection.ConnectAsync();
        string path = await ResolveSessionPathAsync(connection);
        string type = (await GetPropertyAsync(connection, path, "Type")).GetString();
        return type is not ("wayland" or "x11")
            || (await GetPropertyAsync(connection, path, "Remote")).GetBool()
            || !(await GetPropertyAsync(connection, path, "Active")).GetBool()
            || (await GetPropertyAsync(connection, path, "LockedHint")).GetBool()
            || path != await ResolveSessionPathAsync(connection);
    }

    private static async Task<string> ResolveSessionPathAsync(DBusConnection connection)
    {
        uint pid = (uint)Environment.ProcessId;
        MessageBuffer request;
        {
            MessageWriter writer = connection.GetMessageWriter();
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

        string path = await connection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadObjectPathAsString(),
            null);
        return path;
    }

    private static async Task<VariantValue> GetPropertyAsync(DBusConnection connection, string sessionPath, string property)
    {
        MessageBuffer request;
        {
            MessageWriter writer = connection.GetMessageWriter();
            try
            {
                writer.WriteMethodCallHeader(
                    destination: Service,
                    path: sessionPath,
                    @interface: PropertiesInterface,
                    signature: "ss",
                    member: "Get");
                writer.WriteString(SessionInterface);
                writer.WriteString(property);
                request = writer.CreateMessage();
            }
            finally
            {
                writer.Dispose();
            }
        }

        return await connection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return reader.ReadVariantValue();
            },
            null);
    }
}

public sealed class NullScreenLockProbe : IScreenLockProbe
{
    public Task<bool> IsLockedAsync(CancellationToken cancellationToken) =>
        Task.FromResult(true);
}
