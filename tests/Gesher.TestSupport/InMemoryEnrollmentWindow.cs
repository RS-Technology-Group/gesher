using Gesher.Application.Ports;

namespace Gesher.TestSupport;

public sealed class InMemoryEnrollmentWindow : IEnrollmentWindow
{
    public bool IsOpen { get; private set; }

    public Task OpenAsync(CancellationToken cancellationToken)
    {
        IsOpen = true;
        return Task.CompletedTask;
    }

    public Task CloseAsync(CancellationToken cancellationToken)
    {
        IsOpen = false;
        return Task.CompletedTask;
    }
}
