namespace Gesher.Application.Ports;

public interface IUserSuspendStore
{
    Task<bool> IsSuspendedAsync(CancellationToken cancellationToken);

    Task SetSuspendedAsync(bool suspended, CancellationToken cancellationToken);
}

public sealed class NullUserSuspendStore : IUserSuspendStore
{
    public static NullUserSuspendStore Instance { get; } = new();

    public Task<bool> IsSuspendedAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(false);
    }

    public Task SetSuspendedAsync(bool suspended, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = suspended;
        return Task.CompletedTask;
    }
}
