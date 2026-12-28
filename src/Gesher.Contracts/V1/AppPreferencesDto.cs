namespace Gesher.Contracts.V1;

public sealed record AppPreferencesDto(
    string AppIdentifier,
    string DisplayName,
    string CustomName,
    string Icon,
    bool Muted,
    bool ShowBanners,
    bool ShowPreview);
