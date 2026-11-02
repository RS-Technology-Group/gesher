using System.Globalization;
using Gesher.App.DBus;
using Gesher.App.Localization;
using Gesher.App.Presentation;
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
MainWindowController? controller = null;
StatusNotifierTray? tray = null;
bool holding = false;

app.OnActivate += (sender, args) =>
{
    Adw.Application adw = (Adw.Application)sender;
    if (controller is not null)
    {
        controller.ShowFromTray();
        return;
    }

    SessionDBusClient client = new();
    controller = new MainWindowController(adw, client);
    controller.Window.SetIconName("gesher");
    controller.EnableHideToTray();
    if (!holding)
    {
        adw.Hold();
        holding = true;
    }

    _ = StartAsync(controller, options.ShowWindow);
};

app.OnShutdown += (sender, args) =>
{
    if (tray is not null)
    {
        tray.DisposeAsync().AsTask().GetAwaiter().GetResult();
        tray = null;
    }

    if (controller is not null)
    {
        controller.DisposeAsync().AsTask().GetAwaiter().GetResult();
        controller = null;
    }
};

return app.RunWithSynchronizationContext(null);

async Task StartAsync(MainWindowController windowController, bool presentWindow)
{
    if (presentWindow)
    {
        windowController.ShowFromTray();
    }

    tray = new StatusNotifierTray();
    tray.OpenRequested += () =>
        GLib.Functions.IdleAdd(GLib.Constants.PRIORITY_DEFAULT_IDLE, () =>
        {
            windowController.ShowFromTray();
            return false;
        });

    try
    {
        await tray.StartAsync(CancellationToken.None);
    }
    catch (Exception)
    {
    }

    windowController.StateApplied += state =>
    {
        string title = SessionStatusPresenter.Title(state);
        string body = SessionStatusPresenter.ConnectionLabel(state);
        tray?.UpdateStatus(title, body);
    };

    using CancellationTokenSource startCts = new(TimeSpan.FromSeconds(5));
    try
    {
        await windowController.StartAsync(startCts.Token);
    }
    catch (OperationCanceledException)
    {
    }
}
