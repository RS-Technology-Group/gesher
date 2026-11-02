namespace Gesher.Core.Calls;

public sealed class PhoneCall
{
    public PhoneCall(
        CallPhase phase,
        uint? ancsUid,
        string remoteLabel,
        string displayName,
        DateTimeOffset updatedAt)
    {
        Phase = phase;
        AncsUid = ancsUid;
        RemoteLabel = remoteLabel ?? string.Empty;
        DisplayName = displayName ?? string.Empty;
        UpdatedAt = updatedAt;
    }

    public CallPhase Phase { get; }

    public uint? AncsUid { get; }

    public string RemoteLabel { get; }

    public string DisplayName { get; }

    public DateTimeOffset UpdatedAt { get; }

    public static PhoneCall Idle(DateTimeOffset at) =>
        new(CallPhase.Idle, null, string.Empty, string.Empty, at);
}
