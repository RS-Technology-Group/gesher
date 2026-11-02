using Gesher.Application.Ports;
using Gesher.Core.Authorization;

namespace Gesher.Bluetooth.Probes;

public sealed class UnavailableResourceProbe : IResourceProbe
{
    public UnavailableResourceProbe(ResourceKind kind) => Kind = kind;

    public ResourceKind Kind { get; }

    public Task<AuthorizationStatus> ProbeAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(AuthorizationStatus.Unavailable);
    }
}
