using Gesher.Core.Devices;

namespace Gesher.Application.Ports;

public sealed class DiscoveredDevice
{
    public DiscoveredDevice(DeviceId deviceId, string displayName, bool paired, bool connected)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        DeviceId = deviceId;
        DisplayName = displayName ?? string.Empty;
        Paired = paired;
        Connected = connected;
    }

    public DeviceId DeviceId { get; }

    public string DisplayName { get; }

    public bool Paired { get; }

    public bool Connected { get; }
}
