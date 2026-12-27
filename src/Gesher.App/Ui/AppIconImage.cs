namespace Gesher.App.Ui;

/// <summary>Shows the theme icon the service found for an iPhone app.</summary>
internal static class AppIconImage
{
    public static Gtk.Image Create(string? icon)
    {
        Gtk.Image image = Gtk.Image.NewFromIconName(string.IsNullOrWhiteSpace(icon) ? "gesher" : icon);
        image.SetPixelSize(32);
        return image;
    }
}
