namespace Gesher.Contracts.V1;

public sealed record AppPreferencesDto(
    string AppIdentifier,
    string DisplayName,
    string CustomName,
    string Icon,
    string CustomIcon,
    bool Muted,
    bool ShowBanners,
    bool ShowPreview);
