using Gesher.Application.Ports;
using Gesher.Core.Authorization;

namespace Gesher.Application.Authorization;

public sealed class ResourceAuthorizationService
{
    private readonly IReadOnlyList<IResourceProbe> _probes;
    private readonly Dictionary<ResourceKind, AuthorizationStatus> _statuses;

    public ResourceAuthorizationService(IEnumerable<IResourceProbe> probes)
    {
        ArgumentNullException.ThrowIfNull(probes);
        _probes = probes.ToArray();
        _statuses = Enum.GetValues<ResourceKind>()
            .ToDictionary(kind => kind, _ => AuthorizationStatus.NeedsAuthorization);
    }

    public event Action? Changed;

    public IReadOnlyDictionary<ResourceKind, AuthorizationStatus> Snapshot =>
        new Dictionary<ResourceKind, AuthorizationStatus>(_statuses);

    public AuthorizationStatus Get(ResourceKind kind) => _statuses[kind];

    public void Clear()
    {
        bool changed = false;
        foreach (ResourceKind kind in _statuses.Keys.ToArray())
        {
            if (_statuses[kind] == AuthorizationStatus.Unavailable)
            {
                continue;
            }

            _statuses[kind] = AuthorizationStatus.Unavailable;
            changed = true;
        }

        if (changed)
        {
            Changed?.Invoke();
        }
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        bool changed = false;
        HashSet<ResourceKind> probed = [];
        foreach (IResourceProbe probe in _probes)
        {
            AuthorizationStatus status = await probe.ProbeAsync(cancellationToken);
            probed.Add(probe.Kind);

            if (_statuses[probe.Kind] == status)
            {
                continue;
            }

            _statuses[probe.Kind] = status;
            changed = true;
        }

        foreach (ResourceKind kind in Enum.GetValues<ResourceKind>())
        {
            if (probed.Contains(kind))
            {
                continue;
            }

            if (_statuses[kind] == AuthorizationStatus.Unavailable)
            {
                continue;
            }

            _statuses[kind] = AuthorizationStatus.Unavailable;
            changed = true;
        }

        if (changed)
        {
            Changed?.Invoke();
        }
    }
}
