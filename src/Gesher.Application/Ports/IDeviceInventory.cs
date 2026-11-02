using Gesher.Core.Devices;

namespace Gesher.Application.Ports;

public interface IDeviceInventory
{
    Task<IReadOnlyList<DiscoveredDevice>> ListAsync(CancellationToken cancellationToken);

    Task<DiscoveredDevice?> FindByDeviceIdAsync(DeviceId deviceId, CancellationToken cancellationToken);
}
