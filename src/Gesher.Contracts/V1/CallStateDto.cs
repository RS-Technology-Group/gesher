namespace Gesher.Contracts.V1;

public sealed class CallStateDto
{
    public required string Phase { get; init; }

    public string RemoteLabel { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public uint AncsUid { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }
}
