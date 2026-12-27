using Gesher.Application.Ports;

namespace Gesher.Application.Persistence;

public sealed class FileEnrollmentRecoveryStore : IEnrollmentRecoveryStore
{
    private readonly string _filePath;

    public FileEnrollmentRecoveryStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    public async Task SaveAsync(string originalAlias, string temporaryAlias, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalAlias);
        ArgumentException.ThrowIfNullOrWhiteSpace(temporaryAlias);
        StoredRecovery stored = new()
        {
            OriginalAlias = originalAlias,
            TemporaryAlias = temporaryAlias
        };

        await JsonStateFile.SaveAsync(_filePath, stored, cancellationToken);
    }

    public async Task<EnrollmentRecovery?> LoadAsync(CancellationToken cancellationToken)
    {
        StoredRecovery? stored = await JsonStateFile.LoadAsync<StoredRecovery>(_filePath, cancellationToken);
        if (stored is null ||
            string.IsNullOrWhiteSpace(stored.OriginalAlias) ||
            string.IsNullOrWhiteSpace(stored.TemporaryAlias))
        {
            return null;
        }

        return new EnrollmentRecovery(stored.OriginalAlias, stored.TemporaryAlias);
    }

    public Task ClearAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (File.Exists(_filePath))
        {
            File.Delete(_filePath);
        }

        return Task.CompletedTask;
    }

    private sealed class StoredRecovery
    {
        public string OriginalAlias { get; set; } = string.Empty;

        public string TemporaryAlias { get; set; } = string.Empty;
    }
}
