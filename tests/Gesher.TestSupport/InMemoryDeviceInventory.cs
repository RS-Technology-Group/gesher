using Gesher.Application.Ports;
using Gesher.Core.Devices;

namespace Gesher.TestSupport;

public sealed class InMemoryDeviceInventory : IDeviceInventory
{
    private readonly List<DiscoveredDevice> _devices = [];

    public void Set(params DiscoveredDevice[] devices)
    {
        _devices.Clear();
        _devices.AddRange(devices);
    }

    public Task<IReadOnlyList<DiscoveredDevice>> ListAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<DiscoveredDevice>>(_devices.ToArray());
    }

    public Task<DiscoveredDevice?> FindByDeviceIdAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();
        DiscoveredDevice? match = _devices.FirstOrDefault(device => device.DeviceId.Equals(deviceId));
        return Task.FromResult(match);
    }
}
