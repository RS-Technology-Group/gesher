using System.Globalization;
using Gesher.App.DBus;
using Gesher.App.Localization;
using Gesher.App.Startup;
using Gesher.App.Tray;
using Gesher.App.Ui;
using Gesher.Contracts.V1;

UiText.UseCulture(CultureInfo.CurrentUICulture);

string[] argv = Environment.GetCommandLineArgs().Skip(1).ToArray();
AppStartupOptions options = AppStartupOptions.Parse(argv);

Adw.Module.Initialize();
GLib.Functions.SetPrgname("gesher");
GLib.Functions.SetApplicationName("Gesher");

Adw.Application app = Adw.Application.New("dev.gesher.App", Gio.ApplicationFlags.FlagsNone);
Gtk.Window.SetDefaultIconName("gesher");
AppSettingsStore settings = new(AppSettingsStore.DefaultPath);
MainWindowController? controller = null;
StatusNotifierTray? tray = null;
SessionStateDto? lastState = null;
bool activated = false;

Gio.SimpleAction openTarget = Gio.SimpleAction.New(AppActivation.OpenTargetAction, GLib.VariantType.New("s"));
openTarget.OnActivate += (sender, args) =>
{
    if (args.Parameter?.GetString(out _) is { Length: > 0 } code)
    {
        EnsureController().OpenActivation(code);
    }
};
app.AddAction(openTarget);

app.OnActivate += (sender, args) =>
{
    // Only the first start can stay in the background. Later ones come from the launcher.
    bool show = activated || options.ShouldShowWindow(settings.Current);
    activated = true;
    MainWindowController window = EnsureController();
    if (show)
    {
        window.OpenWindow();
    }
};

app.OnShutdown += (sender, args) =>
{
    HideTrayAsync().GetAwaiter().GetResult();
    if (controller is not null)
    {
        controller.DisposeAsync().AsTask().GetAwaiter().GetResult();
        controller = null;
    }
};

return app.RunWithSynchronizationContext(null);

MainWindowController EnsureController()
{
    if (controller is not null)
    {
        return controller;
    }

    MainWindowController created = new(app, new SessionDBusClient(), settings)
    {
        TrayAvailable = () => tray?.IsAvailable == true
    };
    controller = created;
    created.Window.SetIconName("gesher");
    app.Hold();
    created.TrayIconChanged += show => _ = show ? ShowTrayAsync(created) : HideTrayAsync();
    created.StateApplied += state =>
    {
        lastState = state;
        tray?.UpdateState(state);
    };

    if (settings.Current.ShowTrayIcon)
    {
        _ = ShowTrayAsync(created);
    }

    _ = created.StartAsync();
    return created;
}

async Task ShowTrayAsync(MainWindowController windowController)
{
    if (tray is not null)
    {
        return;
    }

    StatusNotifierTray created = new();
    tray = created;
    created.CommandRequested += command =>
        GLib.Functions.IdleAdd(GLib.Constants.PRIORITY_DEFAULT_IDLE, () =>
        {
            RunCommand(windowController, command);
            return false;
        });
    if (lastState is not null)
    {
        created.UpdateState(lastState);
    }

    try
    {
        await created.StartAsync(CancellationToken.None);
    }
    catch (Exception)
    {
        // The window works without a tray icon.
    }
}

async Task HideTrayAsync()
{
    StatusNotifierTray? current = tray;
    tray = null;
    if (current is not null)
    {
        await current.DisposeAsync();
    }
}

static void RunCommand(MainWindowController windowController, TrayCommand command)
{
    switch (command)
    {
        case TrayCommand.Open:
            windowController.OpenWindow();
            break;
        case TrayCommand.TogglePhone:
            _ = windowController.TogglePhoneAsync();
            break;
        case TrayCommand.Settings:
            windowController.OpenSettings();
            break;
        case TrayCommand.Quit:
            _ = windowController.QuitAsync();
            break;
    }
}
