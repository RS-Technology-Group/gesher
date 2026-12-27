namespace Gesher.Application.Ports;

public interface IReconnectPreferenceStore
{
    Task<bool> LoadEnabledAsync(CancellationToken cancellationToken);

    Task SaveEnabledAsync(bool enabled, CancellationToken cancellationToken);
}
