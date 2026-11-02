namespace Gesher.Contracts.V1;

public sealed class NotificationAppDto
{
    public required string AppIdentifier { get; init; }

    public required string DisplayName { get; init; }

    public bool Blocked { get; init; }
}
