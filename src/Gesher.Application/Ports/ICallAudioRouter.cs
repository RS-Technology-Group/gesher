namespace Gesher.Application.Ports;

public interface ICallAudioRouter
{
    Task EnsureLinkAsync(CancellationToken cancellationToken);

    Task EngageForCallAsync(CancellationToken cancellationToken);

    Task ReleaseFromCallAsync(CancellationToken cancellationToken);

    Task<bool> AnswerIncomingAsync(CancellationToken cancellationToken);

    Task<bool> RejectIncomingAsync(CancellationToken cancellationToken);

    Task<bool> DialAsync(string number, CancellationToken cancellationToken);

    Task<bool> HasLiveCallAsync(CancellationToken cancellationToken);

    Task<TelephonyCallSnapshot> GetTelephonySnapshotAsync(CancellationToken cancellationToken);
}
