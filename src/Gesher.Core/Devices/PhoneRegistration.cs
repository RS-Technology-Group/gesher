namespace Gesher.Core.Devices;

public sealed class PhoneRegistration
{
    public PhoneRegistration(DeviceId deviceId, string displayName)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        DeviceId = deviceId;
        DisplayName = displayName;
    }

    public DeviceId DeviceId { get; }

    public string DisplayName { get; }

    public bool Accepts(DeviceId candidate) => DeviceId.Equals(candidate);
}
