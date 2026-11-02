Adw.Application app = Adw.Application.New("dev.gesher.SpikeGtkAdw", Gio.ApplicationFlags.FlagsNone);
app.OnActivate += (sender, _) =>
{
    Adw.ApplicationWindow window = Adw.ApplicationWindow.New((Adw.Application)sender!);
    window.Title = "Gesher";
    window.SetDefaultSize(420, 320);
    Adw.StatusPage status = Adw.StatusPage.New();
    status.Title = "Gesher";
    status.Description = "GTK4 + libadwaita spike (Phase 6)";
    window.SetContent(status);
    window.Present();
};
return app.RunWithSynchronizationContext(null);
