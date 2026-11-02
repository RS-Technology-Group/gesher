using System.Text.Json;
using Gesher.Application.Ports;
using Gesher.Core.Devices;

namespace Gesher.Application.Persistence;

public sealed class FilePhoneRegistrationStore : IPhoneRegistrationStore
{
    private readonly string _filePath;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public FilePhoneRegistrationStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    public async Task<PhoneRegistration?> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return null;
        }

        await using FileStream stream = File.OpenRead(_filePath);
        StoredRegistration? stored = await JsonSerializer.DeserializeAsync<StoredRegistration>(stream, JsonOptions, cancellationToken);
        if (stored is null || string.IsNullOrWhiteSpace(stored.DeviceIdHash) || string.IsNullOrWhiteSpace(stored.DisplayName))
        {
            return null;
        }

        return new PhoneRegistration(DeviceId.FromStoredHash(stored.DeviceIdHash), stored.DisplayName);
    }

    public async Task SaveAsync(PhoneRegistration registration, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(registration);
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        StoredRegistration stored = new()
        {
            DeviceIdHash = registration.DeviceId.Value,
            DisplayName = registration.DisplayName
        };

        await using FileStream stream = File.Open(_filePath, FileMode.Create, FileAccess.Write, FileShare.None);
        await JsonSerializer.SerializeAsync(stream, stored, JsonOptions, cancellationToken);
        if (OperatingSystem.IsLinux())
        {
            File.SetUnixFileMode(_filePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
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
