using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth;

public sealed class BluezSystemConnection : IAsyncDisposable
{
    private readonly DBusConnection _connection;

    public BluezSystemConnection(string? address = null)
    {
        _connection = new DBusConnection(string.IsNullOrWhiteSpace(address) ? DBusAddress.System! : address);
    }

    internal DBusConnection Connection => _connection;

    public async Task ConnectAsync() => await _connection.ConnectAsync();

    public ValueTask DisposeAsync()
    {
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }
}
