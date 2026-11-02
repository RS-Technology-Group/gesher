using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth.Obex;

internal sealed class SessionBusConnection : IAsyncDisposable
{
    private readonly DBusConnection _connection = new(DBusAddress.Session!);

    public DBusConnection Connection => _connection;

    public ValueTask ConnectAsync() => _connection.ConnectAsync();

    public ValueTask DisposeAsync()
    {
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }
}
