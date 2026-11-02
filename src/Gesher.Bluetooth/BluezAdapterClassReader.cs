using Gesher.Application.Ports;
using Gesher.Bluetooth.DBus;
using Gesher.Core.Adapters;

namespace Gesher.Bluetooth;

public sealed class BluezAdapterClassReader : IAdapterClassReader
{
    private readonly BluezSystemConnection _connection;
    private readonly string _adapterPath;

    public BluezAdapterClassReader(BluezSystemConnection connection, string adapterPath = "/org/bluez/hci0")
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        ArgumentException.ThrowIfNullOrWhiteSpace(adapterPath);
        _adapterPath = adapterPath;
    }

    public async Task<AdapterClass> ReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        uint value = await BluezProperties.GetUInt32Async(
            _connection.Connection,
            _adapterPath,
            BluezProperties.AdapterInterface,
            "Class");
        return new AdapterClass(value);
    }
}
