using Gesher.App.DBus;
using Gesher.App.Localization;
using Gesher.Contracts.Text;
using Gesher.Contracts.V1;

namespace Gesher.App.Ui;

/// <summary>Name, icon and banner choices for each iPhone app.</summary>
internal sealed class AppSettingsDialog
{
    private readonly SessionDBusClient _client;
    private readonly Gtk.Window _parent;
    private readonly string _iconDirectory;
    private readonly Action _changed;
    private readonly Adw.Dialog _dialog = Adw.Dialog.New();
    private readonly Adw.NavigationView _navigation = Adw.NavigationView.New();
    private readonly Adw.ToastOverlay _toasts = Adw.ToastOverlay.New();
    private readonly Adw.Bin _listContent = Adw.Bin.New();

    public AppSettingsDialog(SessionDBusClient client, Gtk.Window parent, string iconDirectory, Action changed)
    {
        _client = client;
        _parent = parent;
        _iconDirectory = iconDirectory;
        _changed = changed;
        _navigation.Add(CreatePage(UiText.T("apps.title"), _listContent));
        _navigation.OnPopped += (_, _) => _ = LoadListAsync();
        _toasts.SetChild(_navigation);
        _dialog.SetTitle(UiText.T("apps.title"));
        _dialog.SetContentWidth(460);
        _dialog.SetContentHeight(560);
        _dialog.SetChild(_toasts);
    }

    public void Present()
    {
        _dialog.Present(_parent);
        _ = LoadListAsync();
    }

    private static Adw.NavigationPage CreatePage(string title, Gtk.Widget content)
    {
        Adw.ToolbarView view = Adw.ToolbarView.New();
        view.AddTopBar(Adw.HeaderBar.New());
        view.SetContent(content);
        return Adw.NavigationPage.New(view, title);
    }

    private async Task LoadListAsync()
    {
        try
        {
            ShowList(await _client.GetAppPreferencesAsync(CancellationToken.None));
        }
        catch (Exception)
        {
            ShowStatus("dialog-error-symbolic", UiText.T("apps.error"), string.Empty);
        }
    }

    private void ShowStatus(string icon, string title, string description)
    {
        Adw.StatusPage status = Adw.StatusPage.New();
        status.SetIconName(icon);
        status.SetTitle(title);
        status.SetDescription(description);
        _listContent.SetChild(status);
    }

    private void ShowList(IReadOnlyList<AppPreferencesDto> apps)
    {
        if (apps.Count == 0)
        {
            ShowStatus("preferences-system-notifications-symbolic",
                UiText.T("apps.empty_title"), UiText.T("apps.empty_desc"));
            return;
        }

        Adw.PreferencesGroup group = Adw.PreferencesGroup.New();
        group.SetDescription(UiText.T("apps.desc"));
        foreach (AppPreferencesDto app in apps)
        {
            Adw.ActionRow row = Adw.ActionRow.New();
            row.SetUseMarkup(false);
            row.SetTitle(PlainText.Sanitize(app.DisplayName));
            row.SetSubtitle(Summary(app));
            row.AddPrefix(AppIconImage.Create(app.Icon));
            row.AddSuffix(Gtk.Image.NewFromIconName("go-next-symbolic"));
            row.SetActivatable(true);
            row.OnActivated += (_, _) => _navigation.Push(CreateAppPage(app));
            group.Add(row);
        }

        Adw.PreferencesPage page = Adw.PreferencesPage.New();
        page.Add(group);
        _listContent.SetChild(page);
    }

    internal static string Summary(AppPreferencesDto app) =>
        app.Muted ? UiText.T("apps.state_muted")
        : !app.ShowBanners ? UiText.T("apps.state_no_banners")
        : !app.ShowPreview ? UiText.T("apps.state_no_preview")
        : UiText.T("apps.state_on");

    private Adw.NavigationPage CreateAppPage(AppPreferencesDto app)
    {
        AppPreferencesDto current = app;
        SettingSwitch? banners = null;
        SettingSwitch? preview = null;
        Gtk.Image icon = AppIconImage.Create(app.Icon);

        Adw.EntryRow name = Adw.EntryRow.New();
        name.SetTitle(UiText.T("apps.name"));
        name.SetText(app.CustomName);
        name.SetShowApplyButton(true);
        name.OnApply += (_, _) => _ = SaveAsync(current with { CustomName = name.GetText() });

        Adw.ActionRow iconRow = Adw.ActionRow.New();
        iconRow.SetTitle(UiText.T("apps.icon"));
        iconRow.AddPrefix(icon);
        iconRow.AddSuffix(Gtk.Image.NewFromIconName("go-next-symbolic"));
        iconRow.SetActivatable(true);
        iconRow.OnActivated += (_, _) => _navigation.Push(CreateIconPage(
            choice => SaveAsync(current with { CustomIcon = choice })));

        Adw.PreferencesGroup look = Adw.PreferencesGroup.New();
        look.SetDescription(UiText.T("apps.name_desc"));
        look.Add(name);
        look.Add(iconRow);

        banners = Switch("apps.banners", "apps.banners_sub", on => Require(current with { ShowBanners = on }));
        preview = Switch("apps.preview", "apps.preview_sub", on => Require(current with { ShowPreview = on }));
        SettingSwitch mute = Switch("apps.mute", "apps.mute_sub", async on =>
        {
            if (!await _client.SetNotificationAppBlockedAsync(app.AppIdentifier, on, CancellationToken.None))
            {
                throw new InvalidOperationException();
            }

            await RefreshAsync();
        });
        banners.Load(app.ShowBanners);
        preview.Load(app.ShowPreview);
        mute.Load(app.Muted);
        UpdateAvailability();

        Adw.PreferencesGroup alerts = Adw.PreferencesGroup.New();
        alerts.SetTitle(UiText.T("apps.alerts"));
        alerts.Add(banners.Row);
        alerts.Add(preview.Row);
        alerts.Add(mute.Row);

        Adw.PreferencesPage page = Adw.PreferencesPage.New();
        page.Add(look);
        page.Add(alerts);
        return CreatePage(PlainText.Sanitize(app.DisplayName), page);

        SettingSwitch Switch(string title, string subtitle, Func<bool, Task> apply) =>
            new(UiText.T(title), UiText.T(subtitle), apply, () => Toast("settings.change_error"));

        async Task Require(AppPreferencesDto next)
        {
            if (!await _client.SetAppPreferencesAsync(next, CancellationToken.None))
            {
                throw new InvalidOperationException();
            }

            await RefreshAsync();
        }

        async Task SaveAsync(AppPreferencesDto next)
        {
            string previousImage = current.CustomIcon;
            try
            {
                await Require(next);
                if (previousImage != next.CustomIcon && previousImage.EndsWith(".png", StringComparison.Ordinal))
                {
                    File.Delete(Path.Combine(_iconDirectory, Path.GetFileName(previousImage)));
                }

                Toast("apps.saved");
            }
            catch (Exception)
            {
                Toast("settings.change_error");
            }
        }

        async Task RefreshAsync()
        {
            _changed();
            IReadOnlyList<AppPreferencesDto> apps = await _client.GetAppPreferencesAsync(CancellationToken.None);
            current = apps.FirstOrDefault(item =>
                string.Equals(item.AppIdentifier, app.AppIdentifier, StringComparison.OrdinalIgnoreCase)) ?? current;
            AppIconImage.Set(icon, current.Icon);
            UpdateAvailability();
        }

        void UpdateAvailability()
        {
            banners!.Available = !current.Muted;
            preview!.Available = !current.Muted && current.ShowBanners;
        }
    }

    private Adw.NavigationPage CreateIconPage(Func<string, Task> choose)
    {
        Gtk.FlowBox grid = Gtk.FlowBox.New();
        grid.SetSelectionMode(Gtk.SelectionMode.None);
        grid.SetMaxChildrenPerLine(4);
        grid.SetMinChildrenPerLine(4);
        grid.SetHomogeneous(true);
        foreach ((string icon, string label) in AppIconImage.Choices)
        {
            Gtk.Button button = Gtk.Button.New();
            button.SetChild(AppIconImage.Create(icon));
            button.AddCssClass("flat");
            A11y.Name(button, UiText.T(label));
            button.OnClicked += (_, _) => Finish(icon);
            grid.Append(button);
        }

        Adw.PreferencesGroup icons = Adw.PreferencesGroup.New();
        icons.Add(grid);

        Adw.ActionRow automatic = Adw.ActionRow.New();
        automatic.SetTitle(UiText.T("apps.icon_auto"));
        automatic.SetSubtitle(UiText.T("apps.icon_auto_sub"));
        automatic.SetActivatable(true);
        automatic.OnActivated += (_, _) => Finish(string.Empty);

        Adw.ActionRow image = Adw.ActionRow.New();
        image.SetTitle(UiText.T("apps.icon_file"));
        image.SetActivatable(true);
        image.OnActivated += (_, _) => _ = PickImageAsync();

        Adw.PreferencesGroup other = Adw.PreferencesGroup.New();
        other.Add(automatic);
        other.Add(image);

        Adw.PreferencesPage page = Adw.PreferencesPage.New();
        page.Add(other);
        page.Add(icons);
        return CreatePage(UiText.T("apps.icon"), page);

        void Finish(string choice)
        {
            _navigation.Pop();
            _ = choose(choice);
        }

        async Task PickImageAsync()
        {
            Gtk.FileFilter filter = Gtk.FileFilter.New();
            filter.AddPixbufFormats();
            filter.SetName(UiText.T("apps.icon_images"));
            Gtk.FileDialog dialog = Gtk.FileDialog.New();
            dialog.SetTitle(UiText.T("apps.icon_file"));
            dialog.SetDefaultFilter(filter);
            string? path;
            try
            {
                path = (await dialog.OpenAsync(_parent))?.GetPath();
            }
            catch (Exception)
            {
                return; // Closing the file dialog reports an error.
            }

            if (path is null)
            {
                return;
            }

            try
            {
                Finish(AppIconImage.Import(path, _iconDirectory));
            }
            catch (Exception)
            {
                Toast("apps.icon_error");
            }
        }
    }

    private void Toast(string key) => _toasts.AddToast(Adw.Toast.New(UiText.T(key)));
}
