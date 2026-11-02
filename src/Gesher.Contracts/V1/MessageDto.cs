namespace Gesher.Contracts.V1;

public sealed class MessageDto
{
    public string Handle { get; init; } = string.Empty;

    public string SenderAddress { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;

    public DateTimeOffset ReceivedAt { get; init; }

    public bool IsGroupUnknown { get; init; }
}
