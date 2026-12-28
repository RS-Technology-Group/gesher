namespace Gesher.App.Ui;

public static class A11y
{
    /// <summary>Sets the name a screen reader speaks. Only for widgets without visible text.</summary>
    public static void Name(Gtk.Widget widget, string name, Gtk.AccessibleRole? role = null) =>
        Update(widget, Gtk.AccessibleProperty.Label, name, role);

    /// <summary>Adds spoken context and keeps the visible text as the name.</summary>
    public static void Describe(Gtk.Widget widget, string description, Gtk.AccessibleRole? role = null) =>
        Update(widget, Gtk.AccessibleProperty.Description, description, role);

    /// <summary>Names a button that shows only an icon, for screen readers and on hover.</summary>
    public static void IconButton(Gtk.Widget button, string name)
    {
        Name(button, name);
        button.SetTooltipText(name);
    }

    private static void Update(
        Gtk.Widget widget,
        Gtk.AccessibleProperty property,
        string text,
        Gtk.AccessibleRole? role)
    {
        ArgumentNullException.ThrowIfNull(widget);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (role is not null)
        {
            widget.AccessibleRole = role.Value;
        }

        // GirCore 0.8.1 exposes this GTK call only in its Internal namespace.
        using GObject.Value value = new(text);
        using GObject.Internal.ValueArray2Handle values = GObject.Internal.ValueArray2OwnedHandle.Create([value]);
        Gtk.Internal.Accessible.UpdateProperty(widget.Handle.DangerousGetHandle(), 1, [property], values);
        GC.KeepAlive(widget);
    }

    public static void Announce(Gtk.Widget widget, string message, Gtk.AccessibleAnnouncementPriority priority)
    {
        ArgumentNullException.ThrowIfNull(widget);
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        widget.Announce(message, priority);
    }

    public static Gtk.ShortcutController CreateManagedShortcuts(
        params (uint Keyval, Gdk.ModifierType Modifiers, Func<bool> Handler)[] bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        Gtk.ShortcutController controller = Gtk.ShortcutController.New();
        controller.SetScope(Gtk.ShortcutScope.Managed);
        foreach ((uint keyval, Gdk.ModifierType modifiers, Func<bool> handler) in bindings)
        {
            Func<bool> captured = handler;
            Gtk.KeyvalTrigger trigger = Gtk.KeyvalTrigger.New(keyval, modifiers);
            Gtk.CallbackAction action = Gtk.CallbackAction.New((_, _) => captured());
            controller.AddShortcut(Gtk.Shortcut.New(trigger, action));
        }

        return controller;
    }
}
