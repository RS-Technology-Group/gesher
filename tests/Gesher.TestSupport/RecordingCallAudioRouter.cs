using Gesher.Application.Ports;

namespace Gesher.TestSupport;

public sealed class RecordingCallAudioRouter : ICallAudioRouter
{
    public int EnsureLinkCount { get; private set; }

    public int EngageCount { get; private set; }

    public int ReleaseCount { get; private set; }

    public int AnswerCount { get; private set; }

    public int RejectCount { get; private set; }

    public int DialCount { get; private set; }

    public string? LastDialNumber { get; private set; }

    public bool AnswerResult { get; set; }

    public bool RejectResult { get; set; }

    public bool DialResult { get; set; }

    public Task EnsureLinkAsync(CancellationToken cancellationToken)
    {
        EnsureLinkCount++;
        return Task.CompletedTask;
    }

    public Task EngageForCallAsync(CancellationToken cancellationToken)
    {
        EngageCount++;
        return Task.CompletedTask;
    }

    public Task ReleaseFromCallAsync(CancellationToken cancellationToken)
    {
        ReleaseCount++;
        return Task.CompletedTask;
    }

    public Task<bool> AnswerIncomingAsync(CancellationToken cancellationToken)
    {
        AnswerCount++;
        return Task.FromResult(AnswerResult);
    }

    public Task<bool> RejectIncomingAsync(CancellationToken cancellationToken)
    {
        RejectCount++;
        return Task.FromResult(RejectResult);
    }

    public Task<bool> DialAsync(string number, CancellationToken cancellationToken)
    {
        DialCount++;
        LastDialNumber = number;
        return Task.FromResult(DialResult);
    }

    public bool HasLiveCallResult { get; set; }

    public TelephonyCallSnapshot SnapshotResult { get; set; } =
        new(TelephonyCallKind.None, string.Empty);

    public Task<bool> HasLiveCallAsync(CancellationToken cancellationToken) =>
        Task.FromResult(HasLiveCallResult);

    public Task<TelephonyCallSnapshot> GetTelephonySnapshotAsync(CancellationToken cancellationToken) =>
        Task.FromResult(SnapshotResult);
}
