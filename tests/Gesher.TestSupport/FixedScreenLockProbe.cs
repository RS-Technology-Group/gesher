using Gesher.Application.Ports;

namespace Gesher.TestSupport;

public sealed class FixedScreenLockProbe : IScreenLockProbe
{
    private readonly bool _locked;

    public FixedScreenLockProbe(bool locked) => _locked = locked;

    public Task<bool> IsLockedAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_locked);
}
