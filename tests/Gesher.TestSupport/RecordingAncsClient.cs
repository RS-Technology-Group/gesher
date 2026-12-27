using Gesher.Application.Ports;

namespace Gesher.TestSupport;

public sealed class RecordingAncsClient : IAncsClient
{
    private readonly List<(uint Uid, bool Positive)> _actions = [];

    public bool IsStarted { get; private set; }

    public int StartCount { get; private set; }

    public bool PerformResult { get; set; } = true;

    public IReadOnlyList<(uint Uid, bool Positive)> Actions => _actions;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        IsStarted = true;
        StartCount++;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        IsStarted = false;
        return Task.CompletedTask;
    }

    public Task<bool> IsHealthyAsync(CancellationToken cancellationToken) =>
        Task.FromResult(IsStarted);

    public Task<bool> PerformNotificationActionAsync(
        uint notificationUid,
        bool positive,
        CancellationToken cancellationToken)
    {
        _actions.Add((notificationUid, positive));
        return Task.FromResult(PerformResult);
    }
}
