using Gesher.Core.Adapters;

namespace Gesher.Application.Ports;

public interface IAdapterClassReader
{
    Task<AdapterClass> ReadAsync(CancellationToken cancellationToken);
}
