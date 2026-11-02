using System.Text.Json;
using Gesher.Application.Ports;

namespace Gesher.Application.Persistence;

public sealed class FileEnrollmentRecoveryStore : IEnrollmentRecoveryStore
{
    private readonly string _filePath;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public FileEnrollmentRecoveryStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    public async Task SaveAsync(string originalAlias, string temporaryAlias, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalAlias);
        ArgumentException.ThrowIfNullOrWhiteSpace(temporaryAlias);
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        StoredRecovery stored = new()
        {
            OriginalAlias = originalAlias,
            TemporaryAlias = temporaryAlias
        };

        await using FileStream stream = File.Open(_filePath, FileMode.Create, FileAccess.Write, FileShare.None);
        await JsonSerializer.SerializeAsync(stream, stored, JsonOptions, cancellationToken);
        if (OperatingSystem.IsLinux())
        {
            File.SetUnixFileMode(_filePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    public async Task<EnrollmentRecovery?> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return null;
        }

        await using FileStream stream = File.OpenRead(_filePath);
        StoredRecovery? stored = await JsonSerializer.DeserializeAsync<StoredRecovery>(stream, JsonOptions, cancellationToken);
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
