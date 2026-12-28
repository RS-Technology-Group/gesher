using Gesher.Core.Devices;

namespace Gesher.Application.Ports;

public interface IBondManager
{
    Task RemoveBondAsync(DeviceId deviceId, CancellationToken cancellationToken);

    Task<bool> TryAwaitLeBondAsync(DeviceId deviceId, TimeSpan timeout, CancellationToken cancellationToken);

    Task SetTrustedAsync(DeviceId deviceId, bool trusted, CancellationToken cancellationToken);

    Task SoftReconnectAsync(DeviceId deviceId, CancellationToken cancellationToken);

    /// <summary>One connection attempt. Does nothing while another reconnect is running.</summary>
    Task ConnectLinkAsync(DeviceId deviceId, CancellationToken cancellationToken);

    Task DisconnectLinkAsync(DeviceId deviceId, CancellationToken cancellationToken);
}
