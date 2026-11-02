using Gesher.Application.Ports;

namespace Gesher.TestSupport;

public sealed class SlowAncsClient : IAncsClient
{
    private readonly TimeSpan _startDelay;

    public SlowAncsClient(TimeSpan startDelay) => _startDelay = startDelay;

    public bool DelayEnabled { get; set; }

    public bool IsStarted { get; set; }

    public int StartAttempts { get; private set; }

    public int StopCount { get; private set; }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        StartAttempts++;
        if (DelayEnabled)
        {
            await Task.Delay(_startDelay, cancellationToken);
        }

        IsStarted = true;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        StopCount++;
        IsStarted = false;
        return Task.CompletedTask;
    }

    public Task<bool> IsHealthyAsync(CancellationToken cancellationToken) =>
        Task.FromResult(IsStarted);

    public Task<bool> PerformNotificationActionAsync(
        uint notificationUid,
        bool positive,
        CancellationToken cancellationToken) =>
        Task.FromResult(true);
}
