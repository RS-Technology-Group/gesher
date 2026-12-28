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
bool holding = false;

app.OnActivate += (sender, args) =>
{
    Adw.Application adw = (Adw.Application)sender;
    if (controller is not null)
    {
        controller.OpenWindow();
        return;
    }

    controller = new MainWindowController(adw, new SessionDBusClient(), settings)
    {
        TrayAvailable = () => tray?.IsAvailable == true
    };
    controller.Window.SetIconName("gesher");
    if (!holding)
    {
        adw.Hold();
        holding = true;
    }

    controller.TrayIconChanged += show => _ = show ? ShowTrayAsync(controller) : HideTrayAsync();
    controller.StateApplied += state =>
    {
        lastState = state;
        tray?.UpdateState(state);
    };

    if (options.ShouldShowWindow(settings.Current))
    {
        controller.OpenWindow();
    }

    if (settings.Current.ShowTrayIcon)
    {
        _ = ShowTrayAsync(controller);
    }

    _ = controller.StartAsync();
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
