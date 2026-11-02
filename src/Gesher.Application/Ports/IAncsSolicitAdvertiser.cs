namespace Gesher.Application.Ports;

public interface IAncsSolicitAdvertiser
{
    Task StartAsync(TimeSpan duration, CancellationToken cancellationToken);

    Task StopAsync(CancellationToken cancellationToken);
}

public sealed class NullAncsSolicitAdvertiser : IAncsSolicitAdvertiser
{
    public static NullAncsSolicitAdvertiser Instance { get; } = new();

    public Task StartAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = duration;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
