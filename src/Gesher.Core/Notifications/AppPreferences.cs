namespace Gesher.Core.Notifications;

/// <summary>What the user chose for one iPhone app. Null means automatic.</summary>
public sealed record AppPreferences(
    string? Name = null,
    string? Icon = null,
    bool ShowBanners = true,
    bool ShowPreview = true)
{
    public const int MaxNameLength = 40;
}
