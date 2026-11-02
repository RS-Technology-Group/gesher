namespace Gesher.App.Ui;

public static class A11y
{
    public static void Name(Gtk.Widget widget, string name, Gtk.AccessibleRole? role = null)
    {
        ArgumentNullException.ThrowIfNull(widget);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (role is not null)
        {
            widget.AccessibleRole = role.Value;
        }

        widget.TooltipText = name;
        widget.HasTooltip = true;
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
