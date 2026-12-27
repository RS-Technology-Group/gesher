using Gesher.Application.Ports;
using Gesher.Core.Devices;

namespace Gesher.Application.Persistence;

public sealed class FilePhoneRegistrationStore : IPhoneRegistrationStore
{
    private readonly string _filePath;

    public FilePhoneRegistrationStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    public async Task<PhoneRegistration?> LoadAsync(CancellationToken cancellationToken)
    {
        StoredRegistration? stored = await JsonStateFile.LoadAsync<StoredRegistration>(_filePath, cancellationToken);
        if (stored is null || string.IsNullOrWhiteSpace(stored.DeviceIdHash) || string.IsNullOrWhiteSpace(stored.DisplayName))
        {
            return null;
        }

        return new PhoneRegistration(DeviceId.FromStoredHash(stored.DeviceIdHash), stored.DisplayName);
    }

    public async Task SaveAsync(PhoneRegistration registration, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(registration);
        StoredRegistration stored = new()
        {
            DeviceIdHash = registration.DeviceId.Value,
            DisplayName = registration.DisplayName
        };

        await JsonStateFile.SaveAsync(_filePath, stored, cancellationToken);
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

    private sealed class StoredRegistration
    {
        public string DeviceIdHash { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;
    }
}
