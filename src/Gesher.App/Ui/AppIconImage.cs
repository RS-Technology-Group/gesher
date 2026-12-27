namespace Gesher.App.Ui;

/// <summary>Shows a theme icon or an image the user chose for an iPhone app.</summary>
internal static class AppIconImage
{
    private const int MaxFileBytes = 10 * 1024 * 1024;
    private const int StoredSize = 128;

    internal static readonly IReadOnlyList<(string Icon, string Label)> Choices =
    [
        ("chat-message-new-symbolic", "icon.chat"),
        ("mail-unread-symbolic", "icon.mail"),
        ("call-start-symbolic", "icon.phone"),
        ("x-office-calendar-symbolic", "icon.calendar"),
        ("alarm-symbolic", "icon.alarm"),
        ("system-users-symbolic", "icon.people"),
        ("camera-photo-symbolic", "icon.camera"),
        ("audio-x-generic-symbolic", "icon.music"),
        ("video-x-generic-symbolic", "icon.video"),
        ("applications-games-symbolic", "icon.games"),
        ("mark-location-symbolic", "icon.location"),
        ("web-browser-symbolic", "icon.web"),
        ("x-office-document-symbolic", "icon.document"),
        ("weather-clear-symbolic", "icon.weather"),
        ("security-high-symbolic", "icon.security"),
        ("starred-symbolic", "icon.star")
    ];

    public static Gtk.Image Create(string? icon, int size = 32)
    {
        Gtk.Image image = Gtk.Image.New();
        Set(image, icon);
        image.SetPixelSize(size);
        return image;
    }

    public static void Set(Gtk.Image image, string? icon)
    {
        if (icon is not null && Path.IsPathRooted(icon))
        {
            image.SetFromFile(icon);
            return;
        }

        image.SetFromIconName(string.IsNullOrWhiteSpace(icon) ? "gesher" : icon);
    }

    /// <summary>Saves a small copy, so the icon keeps working when the original moves.</summary>
    public static string Import(string path, string directory)
    {
        if (new FileInfo(path).Length > MaxFileBytes)
        {
            throw new InvalidDataException();
        }

        GdkPixbuf.Pixbuf pixbuf = GdkPixbuf.Pixbuf.NewFromFileAtScale(path, StoredSize, StoredSize, true)
            ?? throw new InvalidDataException();
        Directory.CreateDirectory(directory);
        string name = Guid.NewGuid().ToString("N") + ".png";
        if (!Gdk.Texture.NewForPixbuf(pixbuf).SaveToPng(Path.Combine(directory, name)))
        {
            throw new IOException();
        }

        return name;
    }
}
