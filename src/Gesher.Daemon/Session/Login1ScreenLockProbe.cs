using Gesher.Application.Ports;
using Tmds.DBus.Protocol;

namespace Gesher.Daemon.Session;

public sealed class Login1ScreenLockProbe : IScreenLockProbe
{
    private const string Service = "org.freedesktop.login1";
    // login1 resolves "self" to the calling user.
    private const string UserPath = "/org/freedesktop/login1/user/self";
    private const string UserInterface = "org.freedesktop.login1.User";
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

    // A systemd user service belongs to no session, so a lookup by PID fails even on an unlocked desktop.
    // Without a graphical session, Display is empty or a terminal and the caller hides previews.
    private static async Task<string> ResolveSessionPathAsync(DBusConnection connection) =>
        (await GetPropertyAsync(connection, UserPath, "Display", UserInterface)).GetItem(1).GetObjectPathAsString();

    private static async Task<VariantValue> GetPropertyAsync(DBusConnection connection, string path, string property,
        string propertyInterface = SessionInterface)
    {
        MessageBuffer request;
        {
            MessageWriter writer = connection.GetMessageWriter();
            try
            {
                writer.WriteMethodCallHeader(
                    destination: Service,
                    path: path,
                    @interface: PropertiesInterface,
                    signature: "ss",
                    member: "Get");
                writer.WriteString(propertyInterface);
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
