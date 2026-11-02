using Gesher.Application.Ports;
using Gesher.Bluetooth.DBus;

namespace Gesher.Bluetooth;

public sealed class BluezEnrollmentWindow : IEnrollmentWindow
{
    private readonly BluezSystemConnection _connection;
    private readonly BluezPairingAgent _pairingAgent;
    private readonly string _adapterPath;

    public BluezEnrollmentWindow(
        BluezSystemConnection connection,
        BluezPairingAgent pairingAgent,
        string adapterPath = "/org/bluez/hci0")
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _pairingAgent = pairingAgent ?? throw new ArgumentNullException(nameof(pairingAgent));
        ArgumentException.ThrowIfNullOrWhiteSpace(adapterPath);
        _adapterPath = adapterPath;
    }

    public async Task OpenAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _pairingAgent.StartAcceptingAsync(cancellationToken);
        await BluezProperties.SetBoolAsync(
            _connection.Connection,
            _adapterPath,
            BluezProperties.AdapterInterface,
            "Discoverable",
            true);
        await BluezProperties.SetBoolAsync(
            _connection.Connection,
            _adapterPath,
            BluezProperties.AdapterInterface,
            "Pairable",
            true);
    }

    public async Task CloseAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await BluezProperties.SetBoolAsync(
                _connection.Connection,
                _adapterPath,
                BluezProperties.AdapterInterface,
                "Discoverable",
                false);
        }
        finally
        {
            await _pairingAgent.StopAcceptingAsync(cancellationToken);
        }
    }
}
