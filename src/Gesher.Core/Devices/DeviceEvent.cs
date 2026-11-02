namespace Gesher.Core.Devices;

public sealed class DeviceEvent
{
    public DeviceEvent(DeviceEventKind kind, string bondKey, string? displayName, DateTimeOffset occurredAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bondKey);
        Kind = kind;
        BondKey = bondKey;
        DisplayName = displayName;
        OccurredAt = occurredAt;
    }

    public DeviceEventKind Kind { get; }

    public string BondKey { get; }

    public string? DisplayName { get; }

    public DateTimeOffset OccurredAt { get; }

    public bool IsStateEvent => true;
}
