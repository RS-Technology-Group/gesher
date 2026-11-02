using Gesher.Application.Ports;
using Gesher.Bluetooth.DBus;

namespace Gesher.Bluetooth;

public sealed class BluezAdapterNaming : IAdapterNaming
{
    private readonly BluezSystemConnection _connection;
    private readonly string _adapterPath;

    public BluezAdapterNaming(BluezSystemConnection connection, string adapterPath = "/org/bluez/hci0")
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        ArgumentException.ThrowIfNullOrWhiteSpace(adapterPath);
        _adapterPath = adapterPath;
    }

    public Task<string> GetAliasAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return BluezProperties.GetStringAsync(
            _connection.Connection,
            _adapterPath,
            BluezProperties.AdapterInterface,
            "Alias");
    }

    public Task SetAliasAsync(string alias, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(alias);
        cancellationToken.ThrowIfCancellationRequested();
        return BluezProperties.SetStringAsync(
            _connection.Connection,
            _adapterPath,
            BluezProperties.AdapterInterface,
            "Alias",
            alias);
    }
}
