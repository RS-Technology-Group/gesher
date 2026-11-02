using Gesher.Application.Ports;

namespace Gesher.TestSupport;

public sealed class NullCallAudioRouter : ICallAudioRouter
{
    public Task EnsureLinkAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task EngageForCallAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task ReleaseFromCallAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<bool> AnswerIncomingAsync(CancellationToken cancellationToken) => Task.FromResult(false);

    public Task<bool> RejectIncomingAsync(CancellationToken cancellationToken) => Task.FromResult(false);

    public Task<bool> DialAsync(string number, CancellationToken cancellationToken) => Task.FromResult(false);

    public Task<bool> HasLiveCallAsync(CancellationToken cancellationToken) => Task.FromResult(false);

    public Task<TelephonyCallSnapshot> GetTelephonySnapshotAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new TelephonyCallSnapshot(TelephonyCallKind.None, string.Empty));
}
