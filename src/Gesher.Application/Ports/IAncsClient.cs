namespace Gesher.Application.Ports;

public interface IAncsClient
{
    bool IsStarted { get; }

    Task StartAsync(CancellationToken cancellationToken);

    Task StopAsync(CancellationToken cancellationToken);

    Task<bool> IsHealthyAsync(CancellationToken cancellationToken);

    Task<bool> PerformNotificationActionAsync(uint notificationUid, bool positive, CancellationToken cancellationToken);
}
