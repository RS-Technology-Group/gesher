namespace Gesher.Application.Ports;

public interface IAdapterNaming
{
    Task<string> GetAliasAsync(CancellationToken cancellationToken);

    Task SetAliasAsync(string alias, CancellationToken cancellationToken);
}
