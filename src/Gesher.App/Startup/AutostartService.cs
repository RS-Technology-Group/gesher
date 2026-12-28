using Tmds.DBus.Protocol;

namespace Gesher.App.Startup;

public enum AutostartState
{
    Off,
    DaemonOnly,
    On
}

/// <summary>Enables the packaged user services through the systemd user manager. Needs no root access.</summary>
public sealed class AutostartService : IAsyncDisposable
{
    private const string Service = "org.freedesktop.systemd1";
    private const string ManagerPath = "/org/freedesktop/systemd1";
    private const string ManagerInterface = "org.freedesktop.systemd1.Manager";
    private const string DaemonUnit = "gesher.service";
    private const string AppUnit = "gesher-app.service";

    private readonly DBusConnection _connection;
    private bool _connected;

    public AutostartService()
        : this(DBusAddress.Session!)
    {
    }

    public AutostartService(string address) => _connection = new DBusConnection(address);

    /// <summary>Reads the real state, including changes made in a terminal. Throws when units are missing.</summary>
    public async Task<AutostartState> GetAsync()
    {
        await ConnectAsync();
        bool daemon = IsEnabled(await GetUnitFileStateAsync(DaemonUnit));
        bool app = IsEnabled(await GetUnitFileStateAsync(AppUnit));

        // The app unit also starts the daemon.
        return app ? AutostartState.On : daemon ? AutostartState.DaemonOnly : AutostartState.Off;
    }

    /// <summary>Changes the next login only. Running services keep running.</summary>
    public async Task SetAsync(bool enabled)
    {
        await ConnectAsync();
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: ManagerPath,
                @interface: ManagerInterface,
                signature: enabled ? "asbb" : "asb",
                member: enabled ? "EnableUnitFiles" : "DisableUnitFiles");
            writer.WriteArray(new[] { DaemonUnit, AppUnit });
            writer.WriteBool(false); // Persistent, not only until reboot.
            if (enabled)
            {
                writer.WriteBool(false); // Do not replace conflicting links.
            }

            request = writer.CreateMessage();
        }

        await _connection.CallMethodAsync(request);

        MessageBuffer reload;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service, path: ManagerPath, @interface: ManagerInterface, member: "Reload");
            reload = writer.CreateMessage();
        }

        await _connection.CallMethodAsync(reload);
    }

    public ValueTask DisposeAsync()
    {
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }

    private static bool IsEnabled(string state) => state is "enabled" or "enabled-runtime";

    private async Task ConnectAsync()
    {
        if (!_connected)
        {
            await _connection.ConnectAsync();
            _connected = true;
        }
    }

    private async Task<string> GetUnitFileStateAsync(string unit)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: ManagerPath,
                @interface: ManagerInterface,
                signature: "s",
                member: "GetUnitFileState");
            writer.WriteString(unit);
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request, static (Message message, object? _) => message.GetBodyReader().ReadString(), null);
    }
}
