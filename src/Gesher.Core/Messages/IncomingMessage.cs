using Gesher.Core.Devices;

namespace Gesher.Core.Messages;

public sealed class IncomingMessage
{
    public IncomingMessage(
        DeviceId deviceId,
        string handle,
        string senderAddress,
        string body,
        DateTimeOffset receivedAt,
        bool isGroupUnknown)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(handle);
        ArgumentException.ThrowIfNullOrWhiteSpace(senderAddress);
        ArgumentNullException.ThrowIfNull(body);
        DeviceId = deviceId;
        Handle = handle;
        SenderAddress = senderAddress;
        Body = body;
        ReceivedAt = receivedAt;
        IsGroupUnknown = isGroupUnknown;
    }

    public DeviceId DeviceId { get; }

    public string Handle { get; }

    public string SenderAddress { get; }

    public string Body { get; }

    public DateTimeOffset ReceivedAt { get; }

    public bool IsGroupUnknown { get; }

    public string Key => $"{DeviceId.Value}:{Handle}";
}
