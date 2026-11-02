using Gesher.Application.Ports;
using Gesher.Core.Adapters;

namespace Gesher.TestSupport;

public sealed class FixedAdapterClassReader : IAdapterClassReader
{
    private readonly AdapterClass _value;

    public FixedAdapterClassReader(AdapterClass value) => _value = value;

    public Task<AdapterClass> ReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_value);
    }
}
