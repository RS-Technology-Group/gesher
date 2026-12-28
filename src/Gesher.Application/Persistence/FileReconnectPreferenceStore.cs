using Gesher.Application.Ports;

namespace Gesher.Application.Persistence;

public sealed class FileReconnectPreferenceStore : IReconnectPreferenceStore
{
    private readonly string _filePath;

    public FileReconnectPreferenceStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    public async Task<bool> LoadEnabledAsync(CancellationToken cancellationToken) =>
        (await JsonStateFile.LoadAsync<StoredPreference>(_filePath, cancellationToken))?.Enabled ?? true;

    public Task SaveEnabledAsync(bool enabled, CancellationToken cancellationToken) =>
        JsonStateFile.SaveAsync(_filePath, new StoredPreference { Enabled = enabled }, cancellationToken);

    private sealed class StoredPreference
    {
        public bool Enabled { get; set; } = true;
    }
}
