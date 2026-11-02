using Gesher.Application.Ports;

namespace Gesher.Application.Persistence;

public sealed class FileUserSuspendStore : IUserSuspendStore
{
    private readonly string _filePath;

    public FileUserSuspendStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    public Task<bool> IsSuspendedAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(File.Exists(_filePath));
    }

    public Task SetSuspendedAsync(bool suspended, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (suspended)
        {
            File.WriteAllText(_filePath, "1");
            if (OperatingSystem.IsLinux())
            {
                File.SetUnixFileMode(_filePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }
        else if (File.Exists(_filePath))
        {
            File.Delete(_filePath);
        }

        return Task.CompletedTask;
    }
}
