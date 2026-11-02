namespace Gesher.Application.Ports;

public interface IEnrollmentRecoveryStore
{
    Task SaveAsync(string originalAlias, string temporaryAlias, CancellationToken cancellationToken);

    Task<EnrollmentRecovery?> LoadAsync(CancellationToken cancellationToken);

    Task ClearAsync(CancellationToken cancellationToken);
}

public sealed class EnrollmentRecovery
{
    public EnrollmentRecovery(string originalAlias, string temporaryAlias)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalAlias);
        ArgumentException.ThrowIfNullOrWhiteSpace(temporaryAlias);
        OriginalAlias = originalAlias;
        TemporaryAlias = temporaryAlias;
    }

    public string OriginalAlias { get; }

    public string TemporaryAlias { get; }
}
