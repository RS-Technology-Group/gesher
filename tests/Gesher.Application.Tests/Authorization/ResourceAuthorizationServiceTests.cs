using Gesher.Application.Authorization;
using Gesher.Core.Authorization;
using Gesher.TestSupport;

namespace Gesher.Application.Tests.Authorization;

public sealed class ResourceAuthorizationServiceTests
{
    [Fact]
    public async Task Refresh_MapsProbeResults_WithoutEnablingAnything()
    {
        FixedResourceProbe contacts = new(ResourceKind.Contacts, AuthorizationStatus.Authorized);
        FixedResourceProbe messages = new(ResourceKind.Messages, AuthorizationStatus.NeedsAuthorization);
        FixedResourceProbe notifications = new(ResourceKind.Notifications, AuthorizationStatus.Unavailable);
        ResourceAuthorizationService service = new([contacts, messages, notifications]);

        await service.RefreshAsync(CancellationToken.None);

        Assert.Equal(AuthorizationStatus.Authorized, service.Get(ResourceKind.Contacts));
        Assert.Equal(AuthorizationStatus.NeedsAuthorization, service.Get(ResourceKind.Messages));
        Assert.Equal(AuthorizationStatus.Unavailable, service.Get(ResourceKind.Notifications));
        Assert.Equal(1, contacts.ProbeCount);
        Assert.Equal(1, messages.ProbeCount);
        Assert.Equal(1, notifications.ProbeCount);
    }

    [Fact]
    public async Task Clear_ResetsToUnavailable()
    {
        FixedResourceProbe contacts = new(ResourceKind.Contacts, AuthorizationStatus.Authorized);
        ResourceAuthorizationService service = new([contacts]);
        await service.RefreshAsync(CancellationToken.None);

        service.Clear();

        Assert.Equal(AuthorizationStatus.Unavailable, service.Get(ResourceKind.Contacts));
    }

    [Fact]
    public async Task MissingProbe_BecomesUnavailable()
    {
        FixedResourceProbe contacts = new(ResourceKind.Contacts, AuthorizationStatus.Authorized);
        ResourceAuthorizationService service = new([contacts]);

        await service.RefreshAsync(CancellationToken.None);

        Assert.Equal(AuthorizationStatus.Unavailable, service.Get(ResourceKind.Messages));
        Assert.Equal(AuthorizationStatus.Unavailable, service.Get(ResourceKind.Notifications));
    }

    [Fact]
    public async Task Refresh_AllowsUnavailable_AfterAuthorized()
    {
        SequenceResourceProbe contacts = new(
            ResourceKind.Contacts,
            AuthorizationStatus.Authorized,
            AuthorizationStatus.Unavailable);
        ResourceAuthorizationService service = new([contacts]);

        await service.RefreshAsync(CancellationToken.None);
        await service.RefreshAsync(CancellationToken.None);

        Assert.Equal(AuthorizationStatus.Unavailable, service.Get(ResourceKind.Contacts));
    }

    [Fact]
    public async Task Refresh_AllowsNeedsAuthorization_AfterAuthorized()
    {
        SequenceResourceProbe contacts = new(
            ResourceKind.Contacts,
            AuthorizationStatus.Authorized,
            AuthorizationStatus.NeedsAuthorization);
        ResourceAuthorizationService service = new([contacts]);

        await service.RefreshAsync(CancellationToken.None);
        await service.RefreshAsync(CancellationToken.None);

        Assert.Equal(AuthorizationStatus.NeedsAuthorization, service.Get(ResourceKind.Contacts));
    }

    private sealed class SequenceResourceProbe : Gesher.Application.Ports.IResourceProbe
    {
        private readonly Queue<AuthorizationStatus> _statuses;

        public SequenceResourceProbe(ResourceKind kind, params AuthorizationStatus[] statuses)
        {
            Kind = kind;
            _statuses = new Queue<AuthorizationStatus>(statuses);
        }

        public ResourceKind Kind { get; }

        public Task<AuthorizationStatus> ProbeAsync(CancellationToken cancellationToken) =>
            Task.FromResult(_statuses.Count > 0 ? _statuses.Dequeue() : AuthorizationStatus.Unavailable);
    }
}
