using Gesher.Application.Ports;

namespace Gesher.TestSupport;

public sealed class InMemoryAdapterNaming : IAdapterNaming
{
    public InMemoryAdapterNaming(string alias)
    {
        Alias = alias;
    }

    public string Alias { get; private set; }

    public Task<string> GetAliasAsync(CancellationToken cancellationToken) => Task.FromResult(Alias);

    public Task SetAliasAsync(string alias, CancellationToken cancellationToken)
    {
        Alias = alias;
        return Task.CompletedTask;
    }
}
