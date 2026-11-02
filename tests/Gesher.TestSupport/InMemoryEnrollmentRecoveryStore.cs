using Gesher.Application.Ports;

namespace Gesher.TestSupport;

public sealed class InMemoryEnrollmentRecoveryStore : IEnrollmentRecoveryStore
{
    private EnrollmentRecovery? _recovery;

    public Task SaveAsync(string originalAlias, string temporaryAlias, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _recovery = new EnrollmentRecovery(originalAlias, temporaryAlias);
        return Task.CompletedTask;
    }

    public Task<EnrollmentRecovery?> LoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_recovery);
    }

    public Task ClearAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _recovery = null;
        return Task.CompletedTask;
    }
}
