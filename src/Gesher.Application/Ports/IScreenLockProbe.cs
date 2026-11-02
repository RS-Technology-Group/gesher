namespace Gesher.Application.Ports;

public interface IScreenLockProbe
{
    Task<bool> IsLockedAsync(CancellationToken cancellationToken);
}
