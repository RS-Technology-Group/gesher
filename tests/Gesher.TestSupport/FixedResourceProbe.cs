using Gesher.Application.Ports;
using Gesher.Core.Authorization;

namespace Gesher.TestSupport;

public sealed class FixedResourceProbe : IResourceProbe
{
    private readonly AuthorizationStatus _status;
    private int _probeCount;

    public FixedResourceProbe(ResourceKind kind, AuthorizationStatus status)
    {
        Kind = kind;
        _status = status;
    }

    public ResourceKind Kind { get; }

    public int ProbeCount => _probeCount;

    public Task<AuthorizationStatus> ProbeAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _probeCount++;
        return Task.FromResult(_status);
    }
}
