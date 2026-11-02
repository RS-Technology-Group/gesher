namespace Gesher.Core.Authorization;

public sealed class ResourceAuthorization
{
    public ResourceAuthorization(ResourceKind kind, AuthorizationStatus status)
    {
        Kind = kind;
        Status = status;
    }

    public ResourceKind Kind { get; }

    public AuthorizationStatus Status { get; }
}
