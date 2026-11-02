namespace Gesher.Contracts.V1;

public sealed class NotificationDto
{
    public uint Uid { get; init; }

    public string AppIdentifier { get; init; } = string.Empty;

    public string AppDisplayName { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public DateTimeOffset ReceivedAt { get; init; }
}
