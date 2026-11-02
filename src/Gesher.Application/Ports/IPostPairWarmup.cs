namespace Gesher.Application.Ports;

public interface IPostPairWarmup
{
    Task RunAsync(CancellationToken cancellationToken);
}

public sealed class NullPostPairWarmup : IPostPairWarmup
{
    public static NullPostPairWarmup Instance { get; } = new();

    public Task RunAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
