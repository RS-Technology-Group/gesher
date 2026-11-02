using Gesher.Core.Authorization;

namespace Gesher.Application.Ports;

public interface IResourceProbe
{
    ResourceKind Kind { get; }

    Task<AuthorizationStatus> ProbeAsync(CancellationToken cancellationToken);
}
