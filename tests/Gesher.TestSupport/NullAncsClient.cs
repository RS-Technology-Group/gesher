using Gesher.Application.Ports;

namespace Gesher.TestSupport;

public sealed class NullAncsClient : IAncsClient
{
    public bool IsStarted { get; private set; }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        IsStarted = true;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        IsStarted = false;
        return Task.CompletedTask;
    }

    public Task<bool> IsHealthyAsync(CancellationToken cancellationToken) =>
        Task.FromResult(IsStarted);

    public Task<bool> PerformNotificationActionAsync(uint notificationUid, bool positive, CancellationToken cancellationToken) =>
        Task.FromResult(IsStarted);
}
