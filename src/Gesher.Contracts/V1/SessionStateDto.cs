namespace Gesher.Contracts.V1;

public sealed class SessionStateDto
{
    public required string EnrollmentState { get; init; }

    public string? TemporaryAdapterName { get; init; }

    public string? SessionCode { get; init; }

    public string? RegisteredDisplayName { get; init; }

    public string? PendingDisplayName { get; init; }

    public bool PhoneConnected { get; init; }

    public int WindowSecondsRemaining { get; init; }

    public uint AdapterClass { get; init; }

    public bool AdapterClassIsComputer { get; init; }

    public string ContactsAuthorization { get; init; } = "NeedsAuthorization";

    public string MessagesAuthorization { get; init; } = "NeedsAuthorization";

    public string NotificationsAuthorization { get; init; } = "NeedsAuthorization";

    public int ContactCount { get; init; }

    public int MessageCount { get; init; }

    public int NotificationCount { get; init; }
}
