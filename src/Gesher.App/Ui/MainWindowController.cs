using Gesher.App.DBus;
using Gesher.App.Localization;
using Gesher.App.Presentation;
using Gesher.App.Startup;
using Gesher.Contracts.V1;

namespace Gesher.App.Ui;

public sealed class MainWindowController : IAsyncDisposable
{
    private readonly SessionDBusClient _client;
    private readonly Adw.ApplicationWindow _window;
    private readonly Gtk.Stack _rootStack;
    private readonly Gtk.Image _statusIcon;
    private readonly Adw.SwitchRow _appBanners = Adw.SwitchRow.New();
    private readonly Adw.SwitchRow _callBanners = Adw.SwitchRow.New();
    private (bool Apps, bool Calls) _savedBanners;
    private readonly Gtk.Label _statusTitle;
    private readonly Gtk.Label _statusConnection;
    private readonly Adw.ActionRow _statusContactsRow;
    private readonly Adw.ActionRow _statusMessagesRow;
    private readonly Adw.ActionRow _statusNotificationsRow;
    private readonly Adw.ActionRow _statusCallRow;
    private readonly Gtk.Widget _statusTipsBox;
    private readonly Gtk.Label _statusTipsLabel;
    private readonly Adw.StatusPage _notificationsEmpty;
    private readonly Adw.StatusPage _messagesEmpty;
    private readonly Adw.StatusPage _contactsEmpty;
    private readonly Gtk.ListBox _contactsList;
    private readonly Gtk.Stack _contactsStack;
    private readonly Gtk.SearchEntry _contactsSearch;
    private readonly List<ContactDto> _contacts = [];
    private string _contactsQuery = string.Empty;
    private readonly Gtk.Button _threadReplyButton;
    private readonly Gtk.Button _threadDeleteButton;
    private readonly Adw.StatusPage _callPage;
    private readonly Gtk.Box _enrollmentPage;
    private readonly Gtk.Label _enrollmentTitle;
    private readonly Gtk.Label _enrollmentDescription;
    private readonly Gtk.ScrolledWindow _enrollmentScroll;
    private readonly Gtk.Label _enrollmentDetail;
    private readonly Gtk.Label _enrollmentName;
    private readonly Gtk.Label _enrollmentCode;
    private readonly Gtk.Label _enrollmentTimer;
    private readonly Gtk.Box _enrollmentActions;
    private readonly Gtk.Label _callSecondary;
    private readonly Gtk.Button _answerButton;
    private readonly Gtk.Button _declineButton;
    private readonly Gtk.Button _minimizeCallButton;
    private readonly Gtk.Revealer _callBannerRevealer;
    private readonly Gtk.Button _callBannerOpenButton;
    private readonly Gtk.Button _callBannerHangupButton;
    private readonly Gtk.Label _callBannerLabel;
    private Gtk.Image? _statusCallChevron;
    private readonly Gtk.ListBox _notificationsList;
    private readonly Gtk.ListBox _messagesList;
    private readonly Gtk.ListBox _threadList;
    private readonly Gtk.ScrolledWindow _threadScroll;
    private int _messageRevision;
    private readonly Gtk.DropDown _appFilter;
    private readonly Gtk.Button _clearAllButton;
    private readonly Dictionary<string, string> _appIcons = new(StringComparer.OrdinalIgnoreCase);
    private readonly Gtk.Stack _notificationsStack;
    private readonly Gtk.Stack _messagesStack;
    private readonly Adw.NavigationView _messagesNav;
    private readonly Adw.NavigationPage _messagesListPage;
    private readonly Adw.NavigationPage _threadPage;
    private readonly Gtk.Button _connectButton;
    private readonly Adw.SplitButton _phoneActions;
    private readonly Adw.ViewSwitcherTitle _switcherTitle;
    private readonly Adw.ViewSwitcherBar _switcherBar;
    private readonly Adw.ViewStack _viewStack;
    private readonly Adw.ActionRow _adapterClassRow;
    private readonly List<NotificationDto> _notifications = [];
    private readonly List<MessageDto> _messages = [];
    private readonly List<AppFilterOption> _filterOptions = [];
    private readonly List<ConversationSummary> _conversationRows = [];
    private readonly HashSet<string> _mutedApps = new(StringComparer.OrdinalIgnoreCase);
    private SessionStateDto? _state;
    private CallStateDto? _call;
    private DateTimeOffset? _activeSince;
    private DateTimeOffset? _windowEndsAt;
    private uint _callTimerId;
    private uint _enrollmentTimerId;
    private string _selectedAppId = NotificationFeedPresenter.AllAppsId;
    private string? _openConversationKey;
    private bool _updatingFilter;
    private bool _busyCallAction;
    private bool _busyEnrollmentAction;
    private bool _callMinimized;
    private string? _lastCallAnnouncementPhase;
    private readonly AppSettingsStore _settings;
    private readonly AutostartService _autostart = new();
    private readonly SettingSwitch _trayIconSwitch;
    private readonly SettingSwitch _minimizeSwitch;
    private readonly SettingSwitch _autostartSwitch;
    private readonly SettingSwitch _backgroundSwitch;
    private readonly SettingSwitch _connectionBanners;
    private readonly SettingSwitch _reconnectSwitch;
    private bool _browsingUnregistered;
    private string? _pendingActivation;
    private bool _loaded;
    private bool _starting;
    private readonly Dictionary<uint, Gtk.Widget> _notificationRows = [];
    private bool _busyPhoneAction;
    private bool _quitting;
    private bool _disposed;
    private readonly Adw.Application _app;

    public event Action<SessionStateDto>? StateApplied;

    /// <summary>Raised after the tray icon preference was saved.</summary>
    public event Action<bool>? TrayIconChanged;

    /// <summary>Tells whether a visible tray icon can bring the window back.</summary>
    public Func<bool> TrayAvailable { get; set; } = static () => false;

    public MainWindowController(Adw.Application app, SessionDBusClient client, AppSettingsStore settings)
    {
        ArgumentNullException.ThrowIfNull(app);
        _app = app;
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        _window = Adw.ApplicationWindow.New(app);
        _window.Title = UiText.T("app.name");
        _window.SetDefaultSize(520, 640);
        _window.SetHideOnClose(true);
        _window.OnCloseRequest += (_, _) =>
        {
            if (_settings.Current.MinimizeToTray && TrayAvailable())
            {
                HideToTray();
            }
            else
            {
                // Nothing could bring a hidden window back from the tray, so close the app.
                _app.Quit();
            }

            return true;
        };

        Adw.HeaderBar header = Adw.HeaderBar.New();
        _connectButton = Gtk.Button.NewWithLabel(UiText.T("action.connect_phone"));
        _connectButton.AddCssClass("suggested-action");
        _connectButton.Visible = false;
        _connectButton.OnClicked += (_, _) => _ = OnConnectClickedAsync();
        header.PackStart(_connectButton);

        Gtk.Button forgetMenuButton = Gtk.Button.NewWithLabel(UiText.T("action.forget"));
        forgetMenuButton.AddCssClass("destructive-action");
        forgetMenuButton.AddCssClass("flat");
        forgetMenuButton.OnClicked += (_, _) => OnForgetPhoneRequested();

        Gtk.Box forgetBox = Gtk.Box.New(Gtk.Orientation.Vertical, 0);
        forgetBox.SetMarginTop(6);
        forgetBox.SetMarginBottom(6);
        forgetBox.SetMarginStart(6);
        forgetBox.SetMarginEnd(6);
        forgetBox.Append(forgetMenuButton);

        Gtk.Popover forgetPopover = Gtk.Popover.New();
        forgetPopover.SetChild(forgetBox);

        _phoneActions = Adw.SplitButton.New();
        _phoneActions.SetLabel(UiText.T("action.disconnect"));
        _phoneActions.SetDropdownTooltip(UiText.T("action.more_phone"));
        _phoneActions.SetPopover(forgetPopover);
        _phoneActions.OnClicked += (_, _) => _ = OnPhonePrimaryClickedAsync();
        _phoneActions.Visible = false;
        header.PackEnd(_phoneActions);

        _viewStack = Adw.ViewStack.New();
        _viewStack.SetVhomogeneous(false);

        _statusIcon = Gtk.Image.NewFromIconName("phone-apple-iphone-symbolic");
        _statusIcon.SetPixelSize(64);
        _statusIcon.SetHalign(Gtk.Align.Center);

        _statusTitle = Gtk.Label.New(UiText.T("app.name"));
        _statusTitle.AddCssClass("title-1");
        _statusTitle.SetWrap(true);
        _statusTitle.SetJustify(Gtk.Justification.Center);
        _statusTitle.SetHalign(Gtk.Align.Center);

        _statusConnection = Gtk.Label.New(UiText.T("service.connecting"));
        _statusConnection.AddCssClass("dim-label");
        _statusConnection.SetWrap(true);
        _statusConnection.SetJustify(Gtk.Justification.Center);
        _statusConnection.SetHalign(Gtk.Align.Center);

        Gtk.Box statusHeader = Gtk.Box.New(Gtk.Orientation.Vertical, 8);
        statusHeader.SetHalign(Gtk.Align.Center);
        statusHeader.SetMarginTop(28);
        statusHeader.SetMarginBottom(8);
        statusHeader.SetMarginStart(24);
        statusHeader.SetMarginEnd(24);
        statusHeader.Append(_statusIcon);
        statusHeader.Append(_statusTitle);
        statusHeader.Append(_statusConnection);

        _statusContactsRow = Adw.ActionRow.New();
        _statusContactsRow.SetTitle(UiText.T("status.contacts_title"));
        _statusContactsRow.SetSubtitle("…");
        _statusContactsRow.SetActivatable(true);
        _statusContactsRow.AddPrefix(Gtk.Image.NewFromIconName("avatar-default-symbolic"));
        _statusContactsRow.AddSuffix(Gtk.Image.NewFromIconName("go-next-symbolic"));
        _statusContactsRow.OnActivated += (_, _) => _ = ShowShellTab("contacts");

        _statusMessagesRow = Adw.ActionRow.New();
        _statusMessagesRow.SetTitle(UiText.T("status.messages_title"));
        _statusMessagesRow.SetSubtitle("…");
        _statusMessagesRow.SetActivatable(true);
        _statusMessagesRow.AddPrefix(Gtk.Image.NewFromIconName("mail-unread-symbolic"));
        _statusMessagesRow.AddSuffix(Gtk.Image.NewFromIconName("go-next-symbolic"));
        _statusMessagesRow.OnActivated += (_, _) => _ = ShowShellTab("messages");

        _statusNotificationsRow = Adw.ActionRow.New();
        _statusNotificationsRow.SetTitle(UiText.T("status.notifications_title"));
        _statusNotificationsRow.SetSubtitle("…");
        _statusNotificationsRow.SetActivatable(true);
        _statusNotificationsRow.AddPrefix(
            Gtk.Image.NewFromIconName("preferences-system-notifications-symbolic"));
        _statusNotificationsRow.AddSuffix(Gtk.Image.NewFromIconName("go-next-symbolic"));
        _statusNotificationsRow.OnActivated += (_, _) => _ = ShowShellTab("notifications");

        _statusCallRow = Adw.ActionRow.New();
        _statusCallRow.SetTitle(UiText.T("status.call_title"));
        _statusCallRow.SetSubtitle(UiText.T("status.no_active_call"));
        _statusCallRow.SetActivatable(false);
        _statusCallRow.AddPrefix(Gtk.Image.NewFromIconName("call-start-symbolic"));
        _statusCallRow.OnActivated += (_, _) => ShowFullCallScreen();

        Adw.PreferencesGroup phoneGroup = Adw.PreferencesGroup.New();
        phoneGroup.SetTitle(UiText.T("status.phone"));
        phoneGroup.Add(_statusCallRow);

        Adw.PreferencesGroup servicesGroup = Adw.PreferencesGroup.New();
        servicesGroup.SetTitle(UiText.T("status.services"));
        servicesGroup.Add(_statusContactsRow);
        servicesGroup.Add(_statusMessagesRow);
        servicesGroup.Add(_statusNotificationsRow);

        Gtk.Label tipsHeading = Gtk.Label.New(UiText.T("status.tips"));
        tipsHeading.AddCssClass("heading");
        tipsHeading.SetXalign(0f);

        _statusTipsLabel = Gtk.Label.New(string.Empty);
        _statusTipsLabel.SetWrap(true);
        _statusTipsLabel.SetXalign(0f);
        _statusTipsLabel.AddCssClass("dim-label");

        Gtk.Box tipsBox = Gtk.Box.New(Gtk.Orientation.Vertical, 6);
        tipsBox.Append(tipsHeading);
        tipsBox.Append(_statusTipsLabel);
        tipsBox.Visible = false;
        _statusTipsBox = tipsBox;

        Gtk.Box statusPage = Gtk.Box.New(Gtk.Orientation.Vertical, 18);
        statusPage.SetMarginStart(12);
        statusPage.SetMarginEnd(12);
        statusPage.SetMarginBottom(24);
        statusPage.Append(statusHeader);
        statusPage.Append(phoneGroup);
        statusPage.Append(servicesGroup);
        statusPage.Append(_statusTipsBox);

        Adw.Clamp statusClamp = Adw.Clamp.New();
        statusClamp.SetMaximumSize(560);
        statusClamp.SetChild(statusPage);

        Gtk.ScrolledWindow statusScrolled = Gtk.ScrolledWindow.New();
        statusScrolled.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.External);
        statusScrolled.SetChild(statusClamp);
        statusScrolled.SetVexpand(true);

        _viewStack.AddTitledWithIcon(statusScrolled, "status", UiText.T("nav.status"), "computer-symbolic");

        _contactsSearch = Gtk.SearchEntry.New();
        _contactsSearch.SetPlaceholderText(UiText.T("contacts.search_placeholder"));
        _contactsSearch.SetHexpand(true);
        _contactsSearch.OnSearchChanged += (_, _) =>
        {
            _contactsQuery = _contactsSearch.GetText() ?? string.Empty;
            RenderContacts();
        };

        Gtk.Box contactsSearchBox = Gtk.Box.New(Gtk.Orientation.Vertical, 6);
        contactsSearchBox.SetMarginTop(12);
        contactsSearchBox.SetMarginBottom(6);
        contactsSearchBox.SetMarginStart(12);
        contactsSearchBox.SetMarginEnd(12);
        contactsSearchBox.Append(_contactsSearch);

        _contactsList = Gtk.ListBox.New();
        _contactsList.SetSelectionMode(Gtk.SelectionMode.None);
        _contactsList.AddCssClass("boxed-list");
        _contactsList.SetMarginStart(12);
        _contactsList.SetMarginEnd(12);
        _contactsList.SetMarginBottom(12);

        Gtk.ScrolledWindow contactsScrolled = Gtk.ScrolledWindow.New();
        contactsScrolled.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.External);
        contactsScrolled.SetChild(_contactsList);
        contactsScrolled.SetVexpand(true);

        _contactsEmpty = Adw.StatusPage.New();
        _contactsEmpty.IconName = "avatar-default-symbolic";
        _contactsEmpty.Title = ContactListPresenter.EmptyTitle(true, false);
        _contactsEmpty.Description = ContactListPresenter.EmptyDescription(true, false);

        _contactsStack = Gtk.Stack.New();
        _contactsStack.SetTransitionType(Gtk.StackTransitionType.Crossfade);
        _contactsStack.SetVexpand(true);
        _contactsStack.AddNamed(contactsScrolled, "list");
        _contactsStack.AddNamed(_contactsEmpty, "empty");
        _contactsStack.SetVisibleChildName("empty");

        Gtk.Box contactsPage = Gtk.Box.New(Gtk.Orientation.Vertical, 0);
        contactsPage.Append(contactsSearchBox);
        contactsPage.Append(_contactsStack);

        Adw.Clamp contactsClamp = Adw.Clamp.New();
        contactsClamp.SetMaximumSize(560);
        contactsClamp.SetChild(contactsPage);

        _viewStack.AddTitledWithIcon(
            contactsClamp,
            "contacts",
            UiText.T("status.contacts_title"),
            "avatar-default-symbolic");

        _appFilter = Gtk.DropDown.NewFromStrings([UiText.T("feed.all_apps")]);
        _appFilter.SetHexpand(true);
        _appFilter.OnNotify += OnAppFilterNotify;
        _filterOptions.Add(new AppFilterOption(NotificationFeedPresenter.AllAppsId, UiText.T("feed.all_apps")));

        _clearAllButton = Gtk.Button.NewWithLabel(UiText.T("feed.clear_all"));
        _clearAllButton.Sensitive = false;
        _clearAllButton.OnClicked += (_, _) => OnClearAllClicked();

        Gtk.Label filterLabel = Gtk.Label.New(UiText.T("feed.app"));
        filterLabel.AddCssClass("dim-label");
        filterLabel.SetXalign(0f);

        Gtk.Box filterBox = Gtk.Box.New(Gtk.Orientation.Vertical, 6);
        filterBox.SetMarginTop(12);
        filterBox.SetMarginBottom(6);
        filterBox.SetMarginStart(12);
        filterBox.SetMarginEnd(12);
        filterBox.Append(filterLabel);
        Gtk.Box filterRow = Gtk.Box.New(Gtk.Orientation.Horizontal, 6);
        filterRow.Append(_appFilter);
        filterRow.Append(_clearAllButton);
        filterBox.Append(filterRow);

        _notificationsList = Gtk.ListBox.New();
        _notificationsList.SetSelectionMode(Gtk.SelectionMode.Browse);
        _notificationsList.AddCssClass("boxed-list");
        _notificationsList.SetMarginStart(12);
        _notificationsList.SetMarginEnd(12);
        _notificationsList.SetMarginBottom(12);

        Gtk.ScrolledWindow scrolled = Gtk.ScrolledWindow.New();
        scrolled.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.External);
        scrolled.SetChild(_notificationsList);
        scrolled.SetVexpand(true);

        _notificationsEmpty = Adw.StatusPage.New();
        _notificationsEmpty.IconName = "preferences-system-notifications-symbolic";
        _notificationsEmpty.Title = NotificationFeedPresenter.EmptyTitle(null, phoneConnected: true);
        _notificationsEmpty.Description =
            NotificationFeedPresenter.EmptyDescription(null, phoneConnected: true);

        _notificationsStack = Gtk.Stack.New();
        _notificationsStack.SetTransitionType(Gtk.StackTransitionType.Crossfade);
        _notificationsStack.SetVexpand(true);
        _notificationsStack.AddNamed(scrolled, "list");
        _notificationsStack.AddNamed(_notificationsEmpty, "empty");
        _notificationsStack.SetVisibleChildName("empty");

        Gtk.Box notificationsPage = Gtk.Box.New(Gtk.Orientation.Vertical, 0);
        notificationsPage.Append(filterBox);
        notificationsPage.Append(_notificationsStack);

        Adw.Clamp notificationsClamp = Adw.Clamp.New();
        notificationsClamp.SetMaximumSize(560);
        notificationsClamp.SetChild(notificationsPage);

        _viewStack.AddTitledWithIcon(
            notificationsClamp,
            "notifications",
            UiText.T("status.notifications_title"),
            "preferences-system-notifications-symbolic");

        _messagesList = Gtk.ListBox.New();
        _messagesList.SetSelectionMode(Gtk.SelectionMode.Single);
        _messagesList.SetActivateOnSingleClick(true);
        _messagesList.AddCssClass("boxed-list");
        _messagesList.SetMarginTop(12);
        _messagesList.SetMarginStart(12);
        _messagesList.SetMarginEnd(12);
        _messagesList.SetMarginBottom(12);
        _messagesList.OnRowActivated += OnConversationRowActivated;

        Gtk.ScrolledWindow messagesScrolled = Gtk.ScrolledWindow.New();
        messagesScrolled.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.External);
        messagesScrolled.SetChild(_messagesList);
        messagesScrolled.SetVexpand(true);

        _messagesEmpty = Adw.StatusPage.New();
        _messagesEmpty.IconName = "mail-unread-symbolic";
        _messagesEmpty.Title = ConversationListPresenter.EmptyTitle(phoneConnected: true);
        _messagesEmpty.Description = ConversationListPresenter.EmptyDescription(phoneConnected: true);

        _messagesStack = Gtk.Stack.New();
        _messagesStack.SetTransitionType(Gtk.StackTransitionType.Crossfade);
        _messagesStack.SetVexpand(true);
        _messagesStack.AddNamed(messagesScrolled, "list");
        _messagesStack.AddNamed(_messagesEmpty, "empty");
        _messagesStack.SetVisibleChildName("empty");

        Adw.Clamp messagesListClamp = Adw.Clamp.New();
        messagesListClamp.SetMaximumSize(560);
        messagesListClamp.SetChild(_messagesStack);

        _messagesListPage = Adw.NavigationPage.New(messagesListClamp, UiText.T("status.messages_title"));
        _messagesListPage.SetTag("list");

        _threadList = Gtk.ListBox.New();
        _threadList.SetSelectionMode(Gtk.SelectionMode.None);
        _threadList.AddCssClass("boxed-list");
        _threadList.SetMarginTop(12);
        _threadList.SetMarginStart(12);
        _threadList.SetMarginEnd(12);
        _threadList.SetMarginBottom(12);

        _threadScroll = Gtk.ScrolledWindow.New();
        _threadScroll.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.External);
        _threadScroll.SetChild(_threadList);
        _threadScroll.SetVexpand(true);

        _threadReplyButton = Gtk.Button.NewFromIconName("mail-reply-sender-symbolic");
        _threadReplyButton.AddCssClass("flat");
        _threadReplyButton.OnClicked += (_, _) => OnReplyClicked();

        _threadDeleteButton = Gtk.Button.NewFromIconName("user-trash-symbolic");
        _threadDeleteButton.AddCssClass("flat");
        _threadDeleteButton.OnClicked += (_, _) => OnDeleteConversationRequested();

        Adw.Clamp threadClamp = Adw.Clamp.New();
        threadClamp.SetMaximumSize(560);
        threadClamp.SetChild(_threadScroll);

        Adw.HeaderBar threadHeader = Adw.HeaderBar.New();
        threadHeader.SetShowStartTitleButtons(false);
        threadHeader.SetShowEndTitleButtons(false);
        threadHeader.PackEnd(_threadDeleteButton);
        threadHeader.PackEnd(_threadReplyButton);
        Adw.ToolbarView threadToolbar = Adw.ToolbarView.New();
        threadToolbar.AddTopBar(threadHeader);
        threadToolbar.SetContent(threadClamp);

        _threadPage = Adw.NavigationPage.New(threadToolbar, UiText.T("msg.conversation"));
        _threadPage.SetTag("thread");
        _threadPage.SetCanPop(true);

        _messagesNav = Adw.NavigationView.New();
        _messagesNav.Add(_messagesListPage);
        _messagesNav.OnPopped += (_, _) =>
        {
            _openConversationKey = null;
            _threadList.RemoveAll();
        };

        _viewStack.AddTitledWithIcon(
            _messagesNav,
            "messages",
            UiText.T("status.messages_title"),
            "mail-unread-symbolic");

        Adw.ActionRow clearMemoryRow = Adw.ActionRow.New();
        clearMemoryRow.SetTitle(UiText.T("settings.clear_memory"));
        clearMemoryRow.SetSubtitle(UiText.T("settings.clear_memory_sub"));
        clearMemoryRow.SetActivatable(true);
        clearMemoryRow.AddPrefix(Gtk.Image.NewFromIconName("edit-clear-all-symbolic"));
        clearMemoryRow.OnActivated += (_, _) => _ = OnClearMemoryClickedAsync();

        Adw.PreferencesGroup sessionGroup = Adw.PreferencesGroup.New();
        sessionGroup.SetTitle(UiText.T("settings.session_group"));
        sessionGroup.Add(clearMemoryRow);

        _adapterClassRow = Adw.ActionRow.New();
        _adapterClassRow.SetTitle(UiText.T("settings.adapter_title"));
        _adapterClassRow.SetSubtitle(SettingsPresenter.AdapterClassSubtitle(null));
        _adapterClassRow.SetActivatable(false);
        _adapterClassRow.AddPrefix(Gtk.Image.NewFromIconName("bluetooth-symbolic"));

        Adw.PreferencesGroup adapterGroup = Adw.PreferencesGroup.New();
        adapterGroup.SetTitle(UiText.T("settings.adapter_group"));
        adapterGroup.Add(_adapterClassRow);

        Gtk.Image aboutIcon = Gtk.Image.NewFromIconName("gesher");
        aboutIcon.SetPixelSize(96);
        aboutIcon.SetMarginTop(8);
        aboutIcon.SetMarginBottom(4);
        aboutIcon.SetHalign(Gtk.Align.Center);

        Adw.ActionRow aboutVersionRow = Adw.ActionRow.New();
        aboutVersionRow.SetTitle(UiText.T("settings.version_title"));
        aboutVersionRow.SetSubtitle(AppVersion.Current);
        aboutVersionRow.SetActivatable(false);

        Adw.ActionRow quitRow = Adw.ActionRow.New();
        quitRow.SetTitle(UiText.T("settings.quit"));
        quitRow.SetSubtitle(UiText.T("settings.quit_sub"));
        quitRow.SetActivatable(true);
        quitRow.AddPrefix(Gtk.Image.NewFromIconName("application-exit-symbolic"));
        quitRow.OnActivated += (_, _) => _ = QuitAsync();

        Gtk.Label aboutBody = Gtk.Label.New(UiText.T("settings.about_body"));
        aboutBody.SetWrap(true);
        aboutBody.SetXalign(0f);
        aboutBody.AddCssClass("dim-label");
        aboutBody.SetMarginTop(8);
        aboutBody.SetMarginBottom(8);
        aboutBody.SetMarginStart(12);
        aboutBody.SetMarginEnd(12);

        Adw.PreferencesGroup aboutGroup = Adw.PreferencesGroup.New();
        aboutGroup.SetTitle(UiText.T("settings.about_group"));
        aboutGroup.Add(aboutVersionRow);
        aboutGroup.Add(quitRow);

        Adw.PreferencesGroup banners = Adw.PreferencesGroup.New();
        banners.SetTitle(UiText.T("settings.banners"));
        _appBanners.SetTitle(UiText.T("settings.app_banners"));
        _appBanners.SetSubtitle(UiText.T("settings.app_banners_sub"));
        _callBanners.SetTitle(UiText.T("settings.call_banners"));
        _appBanners.Sensitive = _callBanners.Sensitive = false;
        banners.Add(_appBanners);
        banners.Add(_callBanners);
        _connectionBanners = AddSettingSwitch("settings.connection_banners", null, async enabled =>
        {
            if (!await _client.SetConnectionBannersAsync(enabled, CancellationToken.None))
            {
                throw new InvalidOperationException();
            }
        });
        banners.Add(_connectionBanners.Row);
        Adw.ActionRow appsRow = Adw.ActionRow.New();
        appsRow.SetTitle(UiText.T("settings.apps"));
        appsRow.SetSubtitle(UiText.T("settings.apps_sub"));
        appsRow.AddSuffix(Gtk.Image.NewFromIconName("go-next-symbolic"));
        appsRow.SetActivatable(true);
        appsRow.OnActivated += (_, _) => new AppSettingsDialog(
            _client, _window, () => _ = ReloadAppsAsync()).Present();
        banners.Add(appsRow);

        _trayIconSwitch = AddSettingSwitch("settings.tray_icon", "settings.tray_icon_sub", show =>
        {
            _settings.Save(_settings.Current with { ShowTrayIcon = show });
            TrayIconChanged?.Invoke(show);
            return Task.CompletedTask;
        });
        _minimizeSwitch = AddSettingSwitch("settings.minimize", "settings.minimize_sub", minimize =>
        {
            _settings.Save(_settings.Current with { MinimizeToTray = minimize });
            return Task.CompletedTask;
        });
        _autostartSwitch = AddSettingSwitch("settings.autostart", null, SetAutostartAsync);
        _backgroundSwitch = AddSettingSwitch("settings.background", "settings.background_sub", background =>
        {
            _settings.Save(_settings.Current with { StartInBackground = background });
            return Task.CompletedTask;
        });
        _reconnectSwitch = AddSettingSwitch("settings.reconnect", "settings.reconnect_sub", async enabled =>
        {
            if (!await _client.SetAutoReconnectAsync(enabled, CancellationToken.None))
            {
                throw new InvalidOperationException();
            }
        });
        _trayIconSwitch.Load(_settings.Current.ShowTrayIcon);
        _minimizeSwitch.Load(_settings.Current.MinimizeToTray);
        _backgroundSwitch.Load(_settings.Current.StartInBackground);

        Adw.PreferencesGroup startupGroup = Adw.PreferencesGroup.New();
        startupGroup.SetTitle(UiText.T("settings.startup_group"));
        startupGroup.Add(_autostartSwitch.Row);
        startupGroup.Add(_backgroundSwitch.Row);
        startupGroup.Add(_trayIconSwitch.Row);
        startupGroup.Add(_minimizeSwitch.Row);
        sessionGroup.Add(_reconnectSwitch.Row);

        Gtk.Box settingsBox = Gtk.Box.New(Gtk.Orientation.Vertical, 18);
        settingsBox.SetMarginTop(12);
        settingsBox.SetMarginBottom(24);
        settingsBox.SetMarginStart(12);
        settingsBox.SetMarginEnd(12);
        settingsBox.Append(startupGroup);
        settingsBox.Append(banners);
        settingsBox.Append(sessionGroup);
        settingsBox.Append(adapterGroup);
        settingsBox.Append(aboutGroup);
        settingsBox.Append(aboutIcon);
        settingsBox.Append(aboutBody);

        Adw.Clamp settingsClamp = Adw.Clamp.New();
        settingsClamp.SetMaximumSize(560);
        settingsClamp.SetChild(settingsBox);

        Gtk.ScrolledWindow settingsScrolled = Gtk.ScrolledWindow.New();
        settingsScrolled.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.External);
        settingsScrolled.SetChild(settingsClamp);
        settingsScrolled.SetVexpand(true);

        _viewStack.AddTitledWithIcon(
            settingsScrolled,
            "settings",
            UiText.T("nav.settings"),
            "emblem-system-symbolic");

        _switcherTitle = Adw.ViewSwitcherTitle.New();
        _switcherTitle.SetStack(_viewStack);
        _switcherTitle.SetTitle(UiText.T("app.name"));
        _switcherTitle.OnNotify += OnSwitcherTitleNotify;
        header.SetTitleWidget(_switcherTitle);
        _viewStack.OnNotify += OnViewStackNotify;

        _switcherBar = Adw.ViewSwitcherBar.New();
        _switcherBar.SetStack(_viewStack);
        _switcherBar.SetReveal(false);

        _callBannerLabel = Gtk.Label.New(string.Empty);
        _callBannerLabel.SetXalign(0f);
        _callBannerLabel.SetEllipsize(Pango.EllipsizeMode.End);
        _callBannerLabel.SetHexpand(true);

        _callBannerOpenButton = Gtk.Button.New();
        _callBannerOpenButton.AddCssClass("flat");
        _callBannerOpenButton.SetHexpand(true);
        _callBannerOpenButton.SetChild(_callBannerLabel);
        _callBannerOpenButton.OnClicked += (_, _) => ShowFullCallScreen();

        _callBannerHangupButton = Gtk.Button.NewWithLabel(UiText.T("call.hang_up"));
        _callBannerHangupButton.AddCssClass("destructive-action");
        _callBannerHangupButton.AddCssClass("pill");
        _callBannerHangupButton.OnClicked += (_, _) => _ = OnDeclineClickedAsync();

        Gtk.Box callBannerInner = Gtk.Box.New(Gtk.Orientation.Horizontal, 12);
        callBannerInner.SetMarginTop(8);
        callBannerInner.SetMarginBottom(8);
        callBannerInner.SetMarginStart(12);
        callBannerInner.SetMarginEnd(12);
        callBannerInner.Append(_callBannerOpenButton);
        callBannerInner.Append(_callBannerHangupButton);

        Gtk.Box callBannerFrame = Gtk.Box.New(Gtk.Orientation.Vertical, 0);
        callBannerFrame.AddCssClass("card");
        callBannerFrame.SetMarginTop(8);
        callBannerFrame.SetMarginStart(12);
        callBannerFrame.SetMarginEnd(12);
        callBannerFrame.Append(callBannerInner);

        _callBannerRevealer = Gtk.Revealer.New();
        _callBannerRevealer.SetTransitionType(Gtk.RevealerTransitionType.SlideDown);
        _callBannerRevealer.SetRevealChild(false);
        _callBannerRevealer.SetChild(callBannerFrame);

        Gtk.Box shellBody = Gtk.Box.New(Gtk.Orientation.Vertical, 0);
        shellBody.Append(_callBannerRevealer);
        shellBody.Append(_viewStack);
        _viewStack.SetVexpand(true);

        Adw.ToolbarView toolbar = Adw.ToolbarView.New();
        toolbar.AddTopBar(header);
        toolbar.SetContent(shellBody);
        toolbar.AddBottomBar(_switcherBar);

        _window.OnNotify += OnWindowNotify;
        _window.OnShow += (_, _) => SyncSwitcherBarReveal();

        _callSecondary = Gtk.Label.New(string.Empty);
        _callSecondary.AddCssClass("dim-label");
        _callSecondary.SetWrap(true);
        _callSecondary.SetJustify(Gtk.Justification.Center);

        _answerButton = Gtk.Button.NewWithLabel(CallScreenPresenter.AnswerLabel);
        _answerButton.AddCssClass("suggested-action");
        _answerButton.AddCssClass("pill");
        _answerButton.SetSizeRequest(140, 44);
        _answerButton.OnClicked += (_, _) => _ = OnAnswerClickedAsync();

        _declineButton = Gtk.Button.NewWithLabel(CallScreenPresenter.DeclineLabel(
            new CallStateDto { Phase = "Ringing" }));
        _declineButton.AddCssClass("destructive-action");
        _declineButton.AddCssClass("pill");
        _declineButton.SetSizeRequest(140, 44);
        _declineButton.OnClicked += (_, _) => _ = OnDeclineClickedAsync();

        _minimizeCallButton = Gtk.Button.NewWithLabel(UiText.T("call.minimize"));
        _minimizeCallButton.AddCssClass("flat");
        _minimizeCallButton.AddCssClass("pill");
        _minimizeCallButton.SetSizeRequest(140, 44);
        _minimizeCallButton.Visible = false;
        _minimizeCallButton.OnClicked += (_, _) => MinimizeCallUi();

        Gtk.Box callActions = Gtk.Box.New(Gtk.Orientation.Horizontal, 16);
        callActions.SetHalign(Gtk.Align.Center);
        callActions.SetMarginTop(24);
        callActions.Append(_declineButton);
        callActions.Append(_answerButton);

        Gtk.Box callBody = Gtk.Box.New(Gtk.Orientation.Vertical, 8);
        callBody.SetHalign(Gtk.Align.Center);
        callBody.Append(_callSecondary);
        callBody.Append(callActions);
        callBody.Append(_minimizeCallButton);

        _callPage = Adw.StatusPage.New();
        _callPage.IconName = "call-start-symbolic";
        _callPage.Title = UiText.T("status.call_title");
        _callPage.Description = UiText.T("call.incoming");
        _callPage.SetChild(callBody);

        _enrollmentDetail = Gtk.Label.New(string.Empty);
        _enrollmentDetail.SetWrap(true);
        _enrollmentDetail.SetJustify(Gtk.Justification.Center);
        _enrollmentDetail.AddCssClass("body");

        _enrollmentName = Gtk.Label.New(string.Empty);
        _enrollmentName.AddCssClass("title-1");
        _enrollmentName.SetSelectable(true);
        _enrollmentName.SetJustify(Gtk.Justification.Center);

        _enrollmentCode = Gtk.Label.New(string.Empty);
        _enrollmentCode.AddCssClass("title-1");
        _enrollmentCode.AddCssClass("numeric");
        _enrollmentCode.SetSelectable(true);
        _enrollmentCode.SetJustify(Gtk.Justification.Center);

        _enrollmentTimer = Gtk.Label.New(string.Empty);
        _enrollmentTimer.AddCssClass("dim-label");
        _enrollmentTimer.SetJustify(Gtk.Justification.Center);

        _enrollmentActions = Gtk.Box.New(Gtk.Orientation.Horizontal, 12);
        _enrollmentActions.SetHalign(Gtk.Align.Center);
        _enrollmentActions.SetMarginTop(12);
        _enrollmentActions.SetMarginBottom(24);

        Gtk.Image phone = Gtk.Image.NewFromIconName("phone-apple-iphone-symbolic");
        phone.SetPixelSize(64);
        phone.AddCssClass("dim-label");
        _enrollmentTitle = Gtk.Label.New(string.Empty);
        _enrollmentTitle.AddCssClass("title-1");
        _enrollmentTitle.SetJustify(Gtk.Justification.Center);
        _enrollmentTitle.SetWrap(true);
        _enrollmentDescription = Gtk.Label.New(string.Empty);
        _enrollmentDescription.AddCssClass("dim-label");
        _enrollmentDescription.SetJustify(Gtk.Justification.Center);
        _enrollmentDescription.SetWrap(true);
        _enrollmentDescription.SetWrapMode(Pango.WrapMode.WordChar);
        _enrollmentDetail.SetWrapMode(Pango.WrapMode.WordChar);
        _enrollmentDetail.SetMarginTop(8);

        Gtk.Box enrollmentBody = Gtk.Box.New(Gtk.Orientation.Vertical, 12);
        enrollmentBody.SetValign(Gtk.Align.Center);
        enrollmentBody.SetMarginTop(20);
        enrollmentBody.SetMarginBottom(12);
        enrollmentBody.SetMarginStart(24);
        enrollmentBody.SetMarginEnd(24);
        enrollmentBody.Append(phone);
        enrollmentBody.Append(_enrollmentTitle);
        enrollmentBody.Append(_enrollmentDescription);
        enrollmentBody.Append(_enrollmentDetail);
        enrollmentBody.Append(_enrollmentName);
        enrollmentBody.Append(_enrollmentCode);
        enrollmentBody.Append(_enrollmentTimer);

        Adw.Clamp enrollmentClamp = Adw.Clamp.New();
        enrollmentClamp.SetMaximumSize(540);
        enrollmentClamp.SetChild(enrollmentBody);
        _enrollmentScroll = Gtk.ScrolledWindow.New();
        _enrollmentScroll.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.External);
        _enrollmentScroll.SetVexpand(true);
        _enrollmentScroll.SetChild(enrollmentClamp);

        _enrollmentPage = Gtk.Box.New(Gtk.Orientation.Vertical, 0);
        _enrollmentPage.Append(_enrollmentScroll);
        _enrollmentPage.Append(_enrollmentActions);

        _rootStack = Gtk.Stack.New();
        _rootStack.SetTransitionType(Gtk.StackTransitionType.Crossfade);
        _rootStack.AddNamed(toolbar, "shell");
        _rootStack.AddNamed(WithTitleBar(_callPage), "call");
        _rootStack.AddNamed(WithTitleBar(_enrollmentPage), "enrollment");
        _rootStack.SetVisibleChildName("shell");
        _window.SetContent(_rootStack);
        ConfigureAccessibility();
        InstallShortcuts();

        _client.ServiceAvailabilityChanged += available =>
        {
            GLib.Functions.IdleAdd(GLib.Constants.PRIORITY_DEFAULT_IDLE, () =>
            {
                OnServiceAvailabilityChanged(available);
                return false;
            });
        };
        _client.StateChanged += state =>
        {
            GLib.Functions.IdleAdd(GLib.Constants.PRIORITY_DEFAULT_IDLE, () =>
            {
                ApplyState(state);
                return false;
            });
        };
        _client.CallStateChanged += call =>
        {
            GLib.Functions.IdleAdd(GLib.Constants.PRIORITY_DEFAULT_IDLE, () =>
            {
                ApplyCall(call);
                return false;
            });
        };
        _client.NotificationAdded += notification =>
        {
            GLib.Functions.IdleAdd(GLib.Constants.PRIORITY_DEFAULT_IDLE, () =>
            {
                UpsertNotification(notification);
                return false;
            });
        };
        _client.MessageAdded += message =>
        {
            GLib.Functions.IdleAdd(GLib.Constants.PRIORITY_DEFAULT_IDLE, () =>
            {
                UpsertMessage(message);
                return false;
            });
        };
    }

    /// <summary>Gives a full-window page the buttons to move and close the window.</summary>
    private static Adw.ToolbarView WithTitleBar(Gtk.Widget page)
    {
        Adw.HeaderBar header = Adw.HeaderBar.New();
        header.SetShowTitle(false);
        Adw.ToolbarView view = Adw.ToolbarView.New();
        view.AddTopBar(header);
        view.SetContent(page);
        return view;
    }

    public Adw.ApplicationWindow Window => _window;

    public SessionStateDto? CurrentState => _state;

    public void OpenWindow()
    {
        if (_browsingUnregistered)
        {
            _browsingUnregistered = false;
            RenderEnrollment();
        }

        ShowFromTray();
    }

    /// <summary>Opens Settings, also before a phone is registered.</summary>
    public void OpenSettings()
    {
        ShowFromTray();
        if (_state is null || EnrollmentPresenter.ResolveMode(_state) == EnrollmentPresenter.Mode.Waiting)
        {
            _browsingUnregistered = true;
            if (_call is null || !CallScreenPresenter.IsVisible(_call))
            {
                _rootStack.SetVisibleChildName("shell");
            }
        }

        _ = ShowShellTab("settings");
    }

    /// <summary>Opens the screen behind a clicked desktop notification.</summary>
    public void OpenActivation(string code)
    {
        // The window token from the desktop is valid only now, so show the window before asking the daemon.
        ShowFromTray();
        _pendingActivation = code;
        if (_loaded)
        {
            _ = OpenPendingActivationAsync();
        }
    }

    private async Task OpenPendingActivationAsync()
    {
        if (Interlocked.Exchange(ref _pendingActivation, null) is not { } code)
        {
            return;
        }

        string kind = AppActivation.Status;
        string key = string.Empty;
        try
        {
            (kind, key) = await _client.ResolveActivationAsync(code, CancellationToken.None);
        }
        catch (Exception)
        {
            // Status explains what is wrong when the daemon does not answer.
        }

        if (kind == AppActivation.None || TryOpenTarget(kind, key))
        {
            return;
        }

        OpenWindow();
        _ = ShowShellTab("status");
    }

    private bool TryOpenTarget(string kind, string key)
    {
        switch (kind)
        {
            case AppActivation.Call when _call is not null && CallScreenPresenter.IsVisible(_call):
                ShowFullCallScreen();
                return true;
            case AppActivation.Message when ConversationListPresenter.FindByHandle(_messages, key) is { } conversation:
                if (ShowShellTab("messages"))
                {
                    OpenConversation(conversation);
                }

                return true;
            case AppActivation.Notification when uint.TryParse(key, out uint uid) &&
                                                 _notifications.Any(item => item.Uid == uid):
                if (ShowShellTab("notifications"))
                {
                    _selectedAppId = NotificationFeedPresenter.AllAppsId;
                    RenderNotifications();
                    if (_notificationRows.TryGetValue(uid, out Gtk.Widget? row))
                    {
                        // Focus scrolls to the row and shows which one was clicked.
                        _ = row.GrabFocus();
                        _window.SetFocusVisible(true);
                    }
                }

                return true;
            default:
                return false;
        }
    }

    /// <summary>Connects or disconnects the registered phone. Without one, opens the pairing page.</summary>
    public async Task TogglePhoneAsync()
    {
        if (_state is null || !SessionPhoneActionsPresenter.IsRegistered(_state))
        {
            OpenWindow();
            return;
        }

        if (_busyPhoneAction)
        {
            return;
        }

        _busyPhoneAction = true;
        try
        {
            await OnPhonePrimaryClickedAsync();
        }
        finally
        {
            _busyPhoneAction = false;
        }
    }

    /// <summary>Stops reconnect attempts in the daemon, then closes the app and its tray icon.</summary>
    public async Task QuitAsync()
    {
        if (_quitting)
        {
            return;
        }

        _quitting = true;
        try
        {
            await _client.SetReconnectPausedAsync(true, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(3));
        }
        catch (Exception)
        {
            // The daemon may be stopped. Quit must still work.
        }

        _app.Quit();
    }

    private SettingSwitch AddSettingSwitch(string title, string? subtitle, Func<bool, Task> apply) =>
        new(
            UiText.T(title),
            subtitle is null ? null : UiText.T(subtitle),
            apply,
            () => ShowSimpleDialog(UiText.T(title), UiText.T("settings.change_error")));

    private async Task SetAutostartAsync(bool enabled)
    {
        await _autostart.SetAsync(enabled);
        AutostartState actual = await _autostart.GetAsync();
        if (actual != (enabled ? AutostartState.On : AutostartState.Off))
        {
            throw new InvalidOperationException();
        }

        _autostartSwitch.Row.SetSubtitle(string.Empty);
        _backgroundSwitch.Available = enabled;
    }

    private async Task LoadAutostartAsync()
    {
        try
        {
            AutostartState state = await _autostart.GetAsync();
            _autostartSwitch.Row.SetSubtitle(
                state == AutostartState.DaemonOnly ? UiText.T("settings.autostart_daemon") : string.Empty);
            _autostartSwitch.Load(state == AutostartState.On);
            _backgroundSwitch.Available = state == AutostartState.On;
        }
        catch (Exception)
        {
            _autostartSwitch.Row.SetSubtitle(UiText.T("settings.autostart_missing"));
            _autostartSwitch.Disable();
            _backgroundSwitch.Available = false;
        }
    }

    private async Task LoadReconnectAsync()
    {
        try
        {
            _ = await _client.SetReconnectPausedAsync(false, CancellationToken.None);
            _reconnectSwitch.Load(await _client.GetAutoReconnectAsync(CancellationToken.None));
        }
        catch (Exception)
        {
            _reconnectSwitch.Disable();
        }
    }

    public void ShowFromTray()
    {
        _window.SetApplication(_app);
        _window.SetVisible(true);
        _window.Present();
    }

    private void HideToTray()
    {
        _window.SetVisible(false);
        // Detach so GNOME/Ubuntu dock does not keep an "open window" entry while tray-only.
        _window.SetApplication(null);
    }

    /// <summary>Keeps trying: at login the app can start before the daemon is ready.</summary>
    public async Task StartAsync()
    {
        if (_starting)
        {
            return;
        }

        _starting = true;
        _ = LoadAutostartAsync();
        while (!_disposed && !await TryStartAsync(CancellationToken.None))
        {
            await Task.Delay(TimeSpan.FromSeconds(3));
        }

        _starting = false;
    }

    private async Task<bool> TryStartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _client.StartWatchingAsync(cancellationToken);
            SessionStateDto state = await _client.GetStateAsync(cancellationToken);
            CallStateDto call = await _client.GetCallStateAsync(cancellationToken);
            IReadOnlyList<NotificationDto> notifications =
                await _client.GetNotificationsAsync(cancellationToken);
            IReadOnlyList<MessageDto> messages = await _client.GetMessagesAsync(cancellationToken);
            IReadOnlyList<ContactDto> contacts = await _client.GetContactsAsync(cancellationToken);
            ApplyState(state);
            ApplyCall(call);
            ReplaceNotifications(notifications);
            ReplaceMessages(messages);
            ReplaceContacts(contacts);
            _ = ReloadAppsAsync();
            _ = LoadBannersAsync(cancellationToken);
            _ = LoadReconnectAsync();
            _appFilter.Sensitive = true;
            _loaded = true;
            _ = OpenPendingActivationAsync();
            return true;
        }
        catch (Exception) when (_disposed)
        {
            return true;
        }
        catch (Exception)
        {
            ShowServiceUnavailable();
            return false;
        }
    }

    private void OnServiceAvailabilityChanged(bool available)
    {
        if (_disposed)
        {
            return;
        }

        if (available)
        {
            _ = StartAsync();
            return;
        }

        // Nothing on screen is live any more. A ringing call must not hold the window.
        _loaded = false;
        _state = null;
        ApplyCall(new CallStateDto { Phase = "Idle" });
        ReplaceNotifications([]);
        ReplaceMessages([]);
        ReplaceContacts([]);
        ShowServiceUnavailable();
    }

    private void ShowServiceUnavailable()
    {
        SetStatusHeader(
            UiText.T("app.name"),
            $"{UiText.T("service.unavailable")}\n{UiText.T("service.retrying")}",
            "dialog-error-symbolic");
        _connectButton.Visible = false;
        _connectButton.Sensitive = false;
        _phoneActions.Visible = false;
        _appFilter.Sensitive = false;
        _notificationsEmpty.Title = UiText.T("service.unavailable");
        _notificationsEmpty.Description = UiText.T("service.retrying");
        _notificationsStack.SetVisibleChildName("empty");
        _messagesEmpty.Title = UiText.T("service.unavailable");
        _messagesEmpty.Description = UiText.T("service.retrying");
        _messagesStack.SetVisibleChildName("empty");
        _contactsEmpty.Title = UiText.T("service.unavailable");
        _contactsEmpty.Description = UiText.T("service.retrying");
        _contactsStack.SetVisibleChildName("empty");
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        StopCallTimer();
        StopEnrollmentTimer();
        await _autostart.DisposeAsync();
        await _client.DisposeAsync();
    }

    private void ApplyState(SessionStateDto state)
    {
        _state = state;
        SetStatusHeader(
            SessionStatusPresenter.Title(state),
            SessionStatusPresenter.ConnectionLabel(state),
            SessionStatusPresenter.IconName(state));
        _statusContactsRow.SetSubtitle(SessionStatusPresenter.ContactsSubtitle(state));
        _statusMessagesRow.SetSubtitle(SessionStatusPresenter.MessagesSubtitle(state));
        _statusNotificationsRow.SetSubtitle(SessionStatusPresenter.NotificationsSubtitle(state));
        string? callLine = SessionStatusPresenter.CallSubtitle(_call);
        _statusCallRow.SetSubtitle(
            string.IsNullOrWhiteSpace(callLine) ? UiText.T("status.no_active_call") : callLine);
        string? guidance = SessionStatusPresenter.Guidance(state);
        if (string.IsNullOrWhiteSpace(guidance))
        {
            _statusTipsBox.Visible = false;
            _statusTipsLabel.SetText(string.Empty);
        }
        else
        {
            _statusTipsLabel.SetText(guidance);
            _statusTipsBox.Visible = true;
        }

        _adapterClassRow.SetSubtitle(SettingsPresenter.AdapterClassSubtitle(state));

        EnrollmentPresenter.Mode mode = EnrollmentPresenter.ResolveMode(state);
        bool showConnect = mode == EnrollmentPresenter.Mode.Waiting;
        bool showPhoneActions = SessionPhoneActionsPresenter.IsRegistered(state);
        bool showDisconnect = SessionPhoneActionsPresenter.ShowDisconnect(state);
        _connectButton.Visible = showConnect;
        _connectButton.Sensitive = showConnect && !_busyEnrollmentAction;
        _phoneActions.Visible = showPhoneActions;
        _phoneActions.Sensitive = showPhoneActions && !_busyEnrollmentAction;
        if (showPhoneActions)
        {
            _phoneActions.SetLabel(UiText.T(SessionPhoneActionsPresenter.PrimaryActionLabel(state)));
            _phoneActions.SetTooltipText(SessionPhoneActionsPresenter.DisconnectTooltip(state));
            if (showDisconnect)
            {
                _phoneActions.RemoveCssClass("suggested-action");
            }
            else
            {
                _phoneActions.AddCssClass("suggested-action");
            }
        }

        if (state.NotificationCount == 0 && _notifications.Count > 0)
        {
            ReplaceNotifications([]);
        }
        else if (state.NotificationCount < _notifications.Count)
        {
            // Something was read or dismissed on the iPhone.
            _ = ReloadAppsAsync();
        }

        if (state.MessageCount == 0)
        {
            ReplaceMessages([]);
        }

        if (state.ContactCount == 0 && _contacts.Count > 0)
        {
            ReplaceContacts([]);
        }
        else if (state.ContactCount > 0 && _contacts.Count != state.ContactCount)
        {
            _ = RefreshContactsAsync();
        }

        if (mode == EnrollmentPresenter.Mode.PairingWindow)
        {
            if (_windowEndsAt is null || state.WindowSecondsRemaining > 0)
            {
                _windowEndsAt = DateTimeOffset.Now.AddSeconds(Math.Max(0, state.WindowSecondsRemaining));
            }
        }
        else
        {
            _windowEndsAt = null;
            StopEnrollmentTimer();
        }

        RenderEnrollment();
        RenderNotifications();
        RenderMessages();
        if (_call is not null && CallScreenPresenter.IsVisible(_call))
        {
            RenderCall();
        }

        StateApplied?.Invoke(state);
    }

    private void ApplyCall(CallStateDto call)
    {
        string? previousPhase = _call?.Phase;
        _activeSince = CallScreenPresenter.ActiveSince(call, _activeSince, previousPhase);
        _call = call;
        _busyCallAction &= string.Equals(previousPhase, call.Phase, StringComparison.Ordinal);
        if (_state is not null)
        {
            string? callLine = SessionStatusPresenter.CallSubtitle(call);
            _statusCallRow.SetSubtitle(
                string.IsNullOrWhiteSpace(callLine)
                    ? UiText.T("status.no_active_call")
                    : callLine);
            _statusConnection.SetText(SessionStatusPresenter.ConnectionLabel(_state));
        }

        RenderCall();
    }

    private void RenderEnrollment()
    {
        if (_state is null)
        {
            return;
        }

        EnrollmentPresenter.Mode mode = EnrollmentPresenter.ResolveMode(_state);
        if (mode == EnrollmentPresenter.Mode.None)
        {
            StopEnrollmentTimer();
            _busyEnrollmentAction = false;
            if (_call is null || !CallScreenPresenter.IsVisible(_call))
            {
                _rootStack.SetVisibleChildName("shell");
            }

            return;
        }

        if (_call is not null && CallScreenPresenter.IsVisible(_call))
        {
            return;
        }

        _browsingUnregistered &= mode == EnrollmentPresenter.Mode.Waiting;
        if (_browsingUnregistered)
        {
            _rootStack.SetVisibleChildName("shell");
            return;
        }

        ClearEnrollmentActions();
        string title = EnrollmentPresenter.Title(mode);
        if (_enrollmentTitle.GetText() != title)
        {
            _enrollmentScroll.GetVadjustment().SetValue(0);
            _enrollmentTitle.SetText(title);
        }

        _enrollmentName.Visible = false;
        _enrollmentCode.Visible = false;
        _enrollmentTimer.Visible = false;

        switch (mode)
        {
            case EnrollmentPresenter.Mode.Waiting:
                _enrollmentDescription.SetText(UiText.T("enroll.waiting_desc"));
                _enrollmentDetail.SetLabel(UiText.T("enroll.waiting_detail"));
                AddEnrollmentButton(UiText.T("action.connect_phone"), suggested: true, OnConnectClickedAsync);
                break;
            case EnrollmentPresenter.Mode.Consent:
                _enrollmentDescription.SetText(UiText.T("enroll.review"));
                _enrollmentDetail.SetLabel(EnrollmentPresenter.ConsentBody());
                AddEnrollmentButton(UiText.T("action.cancel"), suggested: false, OnCancelEnrollmentClickedAsync, destructive: false);
                AddEnrollmentButton(UiText.T("action.continue"), suggested: true, OnAcceptConsentClickedAsync);
                break;
            case EnrollmentPresenter.Mode.PairingWindow:
                _enrollmentDescription.SetText(UiText.T("enroll.pairing_desc"));
                _enrollmentDetail.SetLabel(EnrollmentPresenter.PairingInstructions(_state));
                _enrollmentName.SetLabel(_state.TemporaryAdapterName ?? UiText.T("app.name"));
                _enrollmentName.Visible = true;
                _enrollmentCode.SetLabel(EnrollmentPresenter.FormatSessionCode(_state.SessionCode));
                _enrollmentCode.Visible = true;
                UpdateEnrollmentTimerLabel();
                _enrollmentTimer.Visible = true;
                AddEnrollmentButton(UiText.T("enroll.cancel"), suggested: false, OnCancelEnrollmentClickedAsync);
                EnsureEnrollmentTimer();
                break;
            case EnrollmentPresenter.Mode.ConfirmDevice:
                _enrollmentDescription.SetText(_state.PendingDisplayName ?? "iPhone");
                _enrollmentDetail.SetLabel(EnrollmentPresenter.ConfirmBody(_state));
                AddEnrollmentButton(UiText.T("enroll.reject"), suggested: false, OnRejectDeviceClickedAsync, destructive: true);
                AddEnrollmentButton(UiText.T("enroll.accept"), suggested: true, OnConfirmDeviceClickedAsync);
                break;
        }

        _rootStack.SetVisibleChildName("enrollment");
        if (mode != EnrollmentPresenter.Mode.Waiting)
        {
            // Waiting alone must not open a window that started in the background.
            ShowFromTray();
        }
    }

    private void ClearEnrollmentActions()
    {
        Gtk.Widget? child = _enrollmentActions.GetFirstChild();
        while (child is not null)
        {
            Gtk.Widget? next = child.GetNextSibling();
            _enrollmentActions.Remove(child);
            child = next;
        }
    }

    private void AddEnrollmentButton(
        string label,
        bool suggested,
        Func<Task> handler,
        bool destructive = false)
    {
        Gtk.Button button = Gtk.Button.NewWithLabel(label);
        if (suggested)
        {
            button.AddCssClass("suggested-action");
        }

        if (destructive)
        {
            button.AddCssClass("destructive-action");
        }

        button.Sensitive = !_busyEnrollmentAction;
        button.OnClicked += (_, _) => _ = handler();
        _enrollmentActions.Append(button);
    }

    private void EnsureEnrollmentTimer()
    {
        if (_enrollmentTimerId != 0)
        {
            return;
        }

        _enrollmentTimerId = GLib.Functions.TimeoutAdd(
            GLib.Constants.PRIORITY_DEFAULT,
            1000,
            () =>
            {
                if (_state is null ||
                    EnrollmentPresenter.ResolveMode(_state) != EnrollmentPresenter.Mode.PairingWindow)
                {
                    _enrollmentTimerId = 0;
                    return false;
                }

                UpdateEnrollmentTimerLabel();
                return true;
            });
    }

    private void StopEnrollmentTimer()
    {
        if (_enrollmentTimerId == 0)
        {
            return;
        }

        GLib.Functions.SourceRemove(_enrollmentTimerId);
        _enrollmentTimerId = 0;
    }

    private void UpdateEnrollmentTimerLabel()
    {
        int seconds;
        if (_windowEndsAt is not null)
        {
            seconds = Math.Max(0, (int)Math.Ceiling((_windowEndsAt.Value - DateTimeOffset.Now).TotalSeconds));
        }
        else
        {
            seconds = _state?.WindowSecondsRemaining ?? 0;
        }

        _enrollmentTimer.SetLabel(EnrollmentPresenter.FormatWindowRemaining(seconds));
    }

    private void RenderCall()
    {
        if (_call is null || !CallScreenPresenter.IsVisible(_call))
        {
            StopCallTimer();
            _busyCallAction = false;
            _callMinimized = false;
            _lastCallAnnouncementPhase = null;
            _callBannerRevealer.SetRevealChild(false);
            _statusCallRow.SetActivatable(false);
            EnsureStatusCallChevron(false);

            if (_state is not null && EnrollmentPresenter.ShowEnrollmentShell(_state))
            {
                RenderEnrollment();
            }
            else
            {
                _rootStack.SetVisibleChildName("shell");
            }

            return;
        }

        if (CallScreenPresenter.ShouldForceFullScreen(_call))
        {
            _callMinimized = false;
        }

        _callPage.Title = CallScreenPresenter.PrimaryLabel(_call);
        string secondary = CallScreenPresenter.SecondaryLabel(_call);
        TimeSpan? elapsed = _activeSince is null ? null : DateTimeOffset.Now - _activeSince.Value;
        string status = CallScreenPresenter.StatusText(_call, elapsed);
        _callPage.Description = status;
        _callSecondary.SetLabel(secondary);
        _callSecondary.Visible = !string.IsNullOrWhiteSpace(secondary);

        bool showAnswer = CallScreenPresenter.ShowAnswer(_call);
        _answerButton.Visible = showAnswer;
        _answerButton.Sensitive = showAnswer && !_busyCallAction;
        _declineButton.Visible = CallScreenPresenter.ShowDecline(_call);
        _declineButton.SetLabel(CallScreenPresenter.DeclineLabel(_call));
        _declineButton.Sensitive = !_busyCallAction;
        _minimizeCallButton.Visible = CallScreenPresenter.CanMinimize(_call);
        _minimizeCallButton.Sensitive = !_busyCallAction;
        _callPage.IconName = "call-start-symbolic";

        bool live = CallScreenPresenter.IsVisible(_call);
        _statusCallRow.SetActivatable(live);
        EnsureStatusCallChevron(live);
        UpdateCallBanner(elapsed);

        if (_callMinimized && CallScreenPresenter.CanMinimize(_call))
        {
            _rootStack.SetVisibleChildName("shell");
            AnnounceCallIfNeeded(status);
            EnsureCallTimer();
            return;
        }

        _rootStack.SetVisibleChildName("call");
        _window.Present();
        AnnounceCallIfNeeded(status);

        if (CallScreenPresenter.IsActive(_call))
        {
            EnsureCallTimer();
        }
        else
        {
            StopCallTimer();
        }
    }

    private void MinimizeCallUi()
    {
        if (_call is null || !CallScreenPresenter.CanMinimize(_call))
        {
            return;
        }

        _callMinimized = true;
        RenderCall();
    }

    private void ShowFullCallScreen()
    {
        if (_call is null || !CallScreenPresenter.IsVisible(_call))
        {
            return;
        }

        _callMinimized = false;
        RenderCall();
    }

    private void UpdateCallBanner(TimeSpan? elapsed)
    {
        if (_call is null || !_callMinimized || !CallScreenPresenter.CanMinimize(_call))
        {
            _callBannerRevealer.SetRevealChild(false);
            return;
        }

        _callBannerLabel.SetLabel(CallScreenPresenter.BannerText(_call, elapsed));
        _callBannerHangupButton.Sensitive = !_busyCallAction;
        _callBannerRevealer.SetRevealChild(true);
    }

    private void EnsureStatusCallChevron(bool show)
    {
        if (show)
        {
            if (_statusCallChevron is null)
            {
                _statusCallChevron = Gtk.Image.NewFromIconName("go-next-symbolic");
                _statusCallRow.AddSuffix(_statusCallChevron);
            }

            return;
        }

        if (_statusCallChevron is not null)
        {
            _statusCallRow.Remove(_statusCallChevron);
            _statusCallChevron = null;
        }
    }

    private void AnnounceCallIfNeeded(string status)
    {
        if (_call is null)
        {
            return;
        }

        string phase = _call.Phase ?? string.Empty;
        if (string.Equals(_lastCallAnnouncementPhase, phase, StringComparison.Ordinal))
        {
            return;
        }

        _lastCallAnnouncementPhase = phase;
        if (!CallScreenPresenter.IsRinging(_call) && !CallScreenPresenter.IsActive(_call))
        {
            return;
        }

        string who = CallScreenPresenter.PrimaryLabel(_call);
        A11y.Announce(
            _callPage,
            string.IsNullOrWhiteSpace(who) ? status : $"{status}. {who}",
            Gtk.AccessibleAnnouncementPriority.High);
    }

    private void ConfigureAccessibility()
    {
        A11y.Name(_appFilter, UiText.T("a11y.filter"), Gtk.AccessibleRole.ComboBox);
        A11y.Name(_notificationsList, UiText.T("a11y.notifications_list"), Gtk.AccessibleRole.List);
        A11y.Name(_messagesList, UiText.T("a11y.messages_list"), Gtk.AccessibleRole.List);
        A11y.Name(_threadList, UiText.T("a11y.thread_list"), Gtk.AccessibleRole.List);
        A11y.IconButton(_threadReplyButton, UiText.T("msg.reply"));
        A11y.IconButton(_threadDeleteButton, UiText.T("msg.delete"));
        A11y.Name(_contactsList, UiText.T("a11y.contacts_list"), Gtk.AccessibleRole.List);
        A11y.Name(_contactsSearch, UiText.T("a11y.contacts_search"), Gtk.AccessibleRole.SearchBox);
        A11y.Describe(_statusTitle, UiText.T("a11y.tab_status"), Gtk.AccessibleRole.Status);
        A11y.Describe(_statusConnection, UiText.T("a11y.tab_status"), Gtk.AccessibleRole.Status);
        A11y.Describe(_minimizeCallButton, UiText.T("a11y.call_minimize"), Gtk.AccessibleRole.Button);
        A11y.Name(_callBannerOpenButton, UiText.T("call.show"), Gtk.AccessibleRole.Button);
        A11y.Name(_callBannerRevealer, UiText.T("a11y.call_banner"), Gtk.AccessibleRole.Group);
        A11y.Name(_callPage, UiText.T("a11y.call_screen"), Gtk.AccessibleRole.Dialog);
        A11y.Name(_enrollmentPage, UiText.T("a11y.enrollment"), Gtk.AccessibleRole.Dialog);
        A11y.Describe(_enrollmentName, UiText.T("a11y.adapter_name"), Gtk.AccessibleRole.Label);
        A11y.Describe(_enrollmentCode, UiText.T("a11y.session_code"), Gtk.AccessibleRole.Label);
        _viewStack.AccessibleRole = Gtk.AccessibleRole.Group;
    }

    private void InstallShortcuts()
    {
        Gtk.ShortcutController shortcuts = A11y.CreateManagedShortcuts(
            (Gdk.Constants.KEY_1, Gdk.ModifierType.ControlMask, () => ShowShellTab("status")),
            (Gdk.Constants.KEY_2, Gdk.ModifierType.ControlMask, () => ShowShellTab("contacts")),
            (Gdk.Constants.KEY_3, Gdk.ModifierType.ControlMask, () => ShowShellTab("notifications")),
            (Gdk.Constants.KEY_4, Gdk.ModifierType.ControlMask, () => ShowShellTab("messages")),
            (Gdk.Constants.KEY_5, Gdk.ModifierType.ControlMask, () => ShowShellTab("settings")),
            (Gdk.Constants.KEY_Return, Gdk.ModifierType.ControlMask, TryAnswerFromShortcut),
            (Gdk.Constants.KEY_Escape, Gdk.ModifierType.NoModifierMask, TryEscapeShortcut));
        _window.AddController(shortcuts);
    }

    private bool TryEscapeShortcut()
    {
        if (_call is not null &&
            CallScreenPresenter.CanMinimize(_call) &&
            string.Equals(_rootStack.GetVisibleChildName(), "call", StringComparison.Ordinal))
        {
            MinimizeCallUi();
            return true;
        }

        if (TryDeclineFromShortcut())
        {
            return true;
        }

        return TryPopConversation();
    }

    private bool TryPopConversation()
    {
        if (!string.Equals(_rootStack.GetVisibleChildName(), "shell", StringComparison.Ordinal) ||
            !string.Equals(_viewStack.GetVisibleChildName(), "messages", StringComparison.Ordinal) ||
            !string.Equals(_messagesNav.GetVisiblePageTag(), "thread", StringComparison.Ordinal))
        {
            return false;
        }

        return _messagesNav.Pop();
    }

    private bool ShowShellTab(string name)
    {
        if (string.Equals(_rootStack.GetVisibleChildName(), "call", StringComparison.Ordinal) &&
            _call is not null &&
            CallScreenPresenter.CanMinimize(_call))
        {
            MinimizeCallUi();
        }

        if (!string.Equals(_rootStack.GetVisibleChildName(), "shell", StringComparison.Ordinal))
        {
            return false;
        }

        _viewStack.SetVisibleChildName(name);
        return true;
    }

    private bool TryAnswerFromShortcut()
    {
        if (_call is null || !CallScreenPresenter.ShowAnswer(_call) || _busyCallAction)
        {
            return false;
        }

        _ = OnAnswerClickedAsync();
        return true;
    }

    private bool TryDeclineFromShortcut()
    {
        if (_call is null || !CallScreenPresenter.IsRinging(_call) || _busyCallAction)
        {
            return false;
        }

        _ = OnDeclineClickedAsync();
        return true;
    }

    private void EnsureCallTimer()
    {
        if (_callTimerId != 0)
        {
            return;
        }

        _callTimerId = GLib.Functions.TimeoutAdd(
            GLib.Constants.PRIORITY_DEFAULT,
            1000,
            () =>
            {
                if (_call is null || !CallScreenPresenter.IsActive(_call) || _activeSince is null)
                {
                    _callTimerId = 0;
                    return false;
                }

                TimeSpan elapsed = DateTimeOffset.Now - _activeSince.Value;
                if (_callMinimized)
                {
                    UpdateCallBanner(elapsed);
                }
                else
                {
                    _callPage.Description = CallScreenPresenter.StatusText(_call, elapsed);
                }

                return true;
            });
    }

    private void StopCallTimer()
    {
        if (_callTimerId == 0)
        {
            return;
        }

        GLib.Functions.SourceRemove(_callTimerId);
        _callTimerId = 0;
    }

    private void ReplaceNotifications(IReadOnlyList<NotificationDto> items)
    {
        _notifications.Clear();
        _notifications.AddRange(items);
        RenderNotifications();
    }

    private void ReplaceMessages(IReadOnlyList<MessageDto> items)
    {
        _messageRevision++;
        _messages.Clear();
        _messages.AddRange(items);
        RenderMessages();
    }

    private void UpsertNotification(NotificationDto notification)
    {
        int index = _notifications.FindIndex(n => n.Uid == notification.Uid);
        if (index >= 0)
        {
            _notifications[index] = notification;
        }
        else
        {
            _notifications.Add(notification);
        }

        RenderNotifications();
        if (!_appIcons.ContainsKey(notification.AppIdentifier))
        {
            _ = ReloadAppsAsync();
        }
    }

    private void UpsertMessage(MessageDto message)
    {
        _messageRevision++;
        int index = _messages.FindIndex(m =>
            string.Equals(m.Handle, message.Handle, StringComparison.Ordinal));
        if (index >= 0)
        {
            _messages[index] = message;
        }
        else
        {
            _messages.Add(message);
        }

        RenderMessages();
    }

    private void RenderMessages()
    {
        bool phoneConnected = _state?.PhoneConnected ?? false;
        IReadOnlyList<ConversationSummary> conversations =
            ConversationListPresenter.Build(_messages);
        _conversationRows.Clear();
        _conversationRows.AddRange(conversations);
        _messagesList.RemoveAll();

        if (conversations.Count == 0)
        {
            _openConversationKey = null;
            if (string.Equals(_messagesNav.GetVisiblePageTag(), "thread", StringComparison.Ordinal))
            {
                _ = _messagesNav.Pop();
            }

            _messagesEmpty.Title = ConversationListPresenter.EmptyTitle(phoneConnected);
            _messagesEmpty.Description = ConversationListPresenter.EmptyDescription(phoneConnected);
            _messagesEmpty.IconName = phoneConnected
                ? "mail-unread-symbolic"
                : "network-wireless-offline-symbolic";
            _messagesStack.SetVisibleChildName("empty");
            return;
        }

        DateTimeOffset now = DateTimeOffset.Now;
        foreach (ConversationSummary item in conversations)
        {
            Adw.ActionRow row = Adw.ActionRow.New();
            row.SetUseMarkup(false);
            row.SetTitle(item.Title);
            row.SetSubtitle(ConversationListPresenter.RowSubtitle(item, now));
            row.SetSubtitleLines(3);
            row.SetTitleLines(1);
            row.SetActivatable(true);

            Adw.Avatar avatar = Adw.Avatar.New(32, item.Title, true);
            avatar.SetValign(Gtk.Align.Center);
            if (item.IsUnknown)
            {
                avatar.SetIconName("dialog-question-symbolic");
                avatar.SetTooltipText(UiText.T("msg.unknown_sender"));
            }

            row.AddPrefix(avatar);
            row.AddSuffix(Gtk.Image.NewFromIconName("go-next-symbolic"));
            _messagesList.Append(row);
        }

        _messagesStack.SetVisibleChildName("list");
        if (!string.IsNullOrWhiteSpace(_openConversationKey))
        {
            if (conversations.Any(c =>
                    string.Equals(c.Key, _openConversationKey, StringComparison.OrdinalIgnoreCase)))
            {
                RenderThread(_openConversationKey);
            }
            else
            {
                _openConversationKey = null;
                if (string.Equals(_messagesNav.GetVisiblePageTag(), "thread", StringComparison.Ordinal))
                {
                    _ = _messagesNav.Pop();
                }
            }
        }
    }

    private void OnConversationRowActivated(Gtk.ListBox sender, Gtk.ListBox.RowActivatedSignalArgs args)
    {
        int index = args.Row.GetIndex();
        if (index < 0 || index >= _conversationRows.Count)
        {
            return;
        }

        OpenConversation(_conversationRows[index]);
    }

    private void OpenConversation(ConversationSummary summary)
    {
        _openConversationKey = summary.Key;
        _threadPage.SetTitle(summary.Title);
        RenderThread(summary.Key);
        ScrollToLatest();
        if (!string.Equals(_messagesNav.GetVisiblePageTag(), "thread", StringComparison.Ordinal))
        {
            _messagesNav.Push(_threadPage);
        }

        _ = MarkOpenConversationReadAsync(summary.Key);
    }

    private void RenderThread(string conversationKey)
    {
        IReadOnlyList<MessageDto> thread =
            ConversationListPresenter.Thread(_messages, conversationKey);
        _threadList.RemoveAll();
        DateTimeOffset now = DateTimeOffset.Now;
        foreach (MessageDto message in thread)
        {
            string who = ConversationListPresenter.ThreadAvatarText(message);
            Adw.ActionRow row = Adw.ActionRow.New();
            row.SetUseMarkup(false);
            row.SetTitle(ConversationListPresenter.ThreadRowTitle(message));
            row.SetSubtitle(ConversationListPresenter.ThreadRowSubtitle(message, now));
            row.SetTitleLines(0);
            row.SetSubtitleLines(1);
            row.SetActivatable(false);
            Adw.Avatar avatar = Adw.Avatar.New(28, who, true);
            avatar.SetValign(Gtk.Align.Center);
            if (message.IsOutgoing)
            {
                row.AddSuffix(avatar);
                row.SetMarginStart(44);
                row.SetHalign(Gtk.Align.End);
            }
            else
            {
                row.AddPrefix(avatar);
                row.SetMarginEnd(44);
                row.SetHalign(Gtk.Align.Start);
            }

            _threadList.Append(row);
        }

        _threadDeleteButton.Sensitive = thread.Count > 0;
    }

    private async Task MarkOpenConversationReadAsync(string conversationKey)
    {
        IReadOnlyList<MessageDto> thread =
            ConversationListPresenter.Thread(_messages, conversationKey);
        string[] handles = thread
            .Select(m => m.Handle)
            .Where(h => h.StartsWith("ancs:", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (handles.Length == 0)
        {
            return;
        }

        try
        {
            _ = await _client.MarkConversationReadAsync(handles, CancellationToken.None);
            foreach (string handle in handles)
            {
                if (handle.StartsWith("ancs:", StringComparison.Ordinal) &&
                    uint.TryParse(handle.AsSpan("ancs:".Length), out uint uid))
                {
                    _notifications.RemoveAll(n => n.Uid == uid);
                }
            }

            RenderNotifications();
            if (_state is not null)
            {
                ApplyState(await _client.GetStateAsync(CancellationToken.None));
            }
        }
        catch (Exception)
        {
        }
    }

    private void OnReplyClicked()
    {
        if (string.IsNullOrWhiteSpace(_openConversationKey))
        {
            return;
        }

        ShowComposeDialog(_openConversationKey, _threadPage.GetTitle());
    }

    private async Task OnCallContactAsync(string number)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            ShowSimpleDialog(
                UiText.T("contacts.no_number_title"),
                UiText.T("contacts.no_number_body"));
            return;
        }

        try
        {
            bool ok = await _client.PlaceCallAsync(number, CancellationToken.None);
            if (!ok)
            {
                RunOnUi(() => ShowSimpleDialog(
                    UiText.T("contacts.call_failed_title"),
                    UiText.T("contacts.call_failed_body")));
            }
        }
        catch (Exception)
        {
            RunOnUi(() => ShowSimpleDialog(
                UiText.T("contacts.call_failed_title"),
                UiText.T("contacts.call_failed_body")));
        }
    }

    private void ShowComposeDialog(string recipient, string displayName)
    {
        if (string.IsNullOrWhiteSpace(recipient))
        {
            ShowSimpleDialog(
                UiText.T("contacts.no_number_title"),
                UiText.T("contacts.no_number_body"));
            return;
        }

        MessageComposer.Present(_window, displayName, recipient,
            body => SendAndRefreshAsync(recipient, body));
    }

    private async Task<bool> SendAndRefreshAsync(string recipient, string body)
    {
        if (!await _client.SendSmsAsync(recipient, body, CancellationToken.None))
        {
            return false;
        }

        // A failed refresh must never invite a duplicate SMS.
        try
        {
            while (_state?.PhoneConnected == true)
            {
                int revision = _messageRevision;
                var messages = await _client.GetMessagesAsync(CancellationToken.None);
                if (revision != _messageRevision)
                {
                    continue;
                }

                ReplaceMessages(messages);
                ScrollToLatest();
                break;
            }
        }
        catch (Exception)
        {
            // The daemon keeps the confirmed message until the session is cleared.
        }

        return true;
    }

    private void ScrollToLatest()
    {
        RunOnUi(() =>
        {
            Gtk.Adjustment adjustment = _threadScroll.GetVadjustment();
            adjustment.SetValue(adjustment.GetUpper() - adjustment.GetPageSize());
        });
    }

    private void ShowSimpleDialog(string title, string body)
    {
        Adw.AlertDialog dialog = Adw.AlertDialog.New(title, body);
        dialog.AddResponse("close", UiText.T("action.close"));
        dialog.SetDefaultResponse("close");
        dialog.SetCloseResponse("close");
        dialog.Present(_window);
    }

    private void OnDeleteConversationRequested()
    {
        if (string.IsNullOrWhiteSpace(_openConversationKey) || !_threadDeleteButton.Sensitive)
        {
            return;
        }

        Adw.AlertDialog dialog = Adw.AlertDialog.New(
            UiText.T("msg.delete_title"),
            UiText.T("msg.delete_body"));
        dialog.AddResponse("cancel", UiText.T("action.cancel"));
        dialog.AddResponse("delete", UiText.T("msg.delete"));
        dialog.SetResponseAppearance("delete", Adw.ResponseAppearance.Destructive);
        dialog.SetDefaultResponse("cancel");
        dialog.SetCloseResponse("cancel");
        dialog.OnResponse += OnDeleteConversationDialogResponse;
        dialog.Present(_window);
    }

    private void OnDeleteConversationDialogResponse(
        Adw.AlertDialog sender,
        Adw.AlertDialog.ResponseSignalArgs args)
    {
        sender.OnResponse -= OnDeleteConversationDialogResponse;
        if (!string.Equals(args.Response, "delete", StringComparison.Ordinal))
        {
            return;
        }

        GLib.Functions.IdleAdd(GLib.Constants.PRIORITY_DEFAULT_IDLE, () =>
        {
            _ = OnDeleteConversationAsync();
            return false;
        });
    }

    private async Task OnDeleteConversationAsync()
    {
        if (string.IsNullOrWhiteSpace(_openConversationKey))
        {
            return;
        }

        _threadDeleteButton.Sensitive = false;
        _threadReplyButton.Sensitive = false;
        IReadOnlyList<MessageDto> thread =
            ConversationListPresenter.Thread(_messages, _openConversationKey);
        foreach (MessageDto message in thread.ToArray())
        {
            try
            {
                if (await _client.DeleteMessageAsync(message.Handle, CancellationToken.None))
                {
                    _messages.RemoveAll(m =>
                        string.Equals(m.Handle, message.Handle, StringComparison.Ordinal));
                    if (message.Handle.StartsWith("ancs:", StringComparison.Ordinal) &&
                        uint.TryParse(message.Handle.AsSpan("ancs:".Length), out uint uid))
                    {
                        _notifications.RemoveAll(n => n.Uid == uid);
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        RenderMessages();
        RenderNotifications();
        _threadReplyButton.Sensitive = true;
        if (_state is not null)
        {
            try
            {
                ApplyState(await _client.GetStateAsync(CancellationToken.None));
            }
            catch (Exception)
            {
            }
        }
    }

    private void SetStatusHeader(string title, string connection, string iconName)
    {
        _statusTitle.SetText(title);
        _statusConnection.SetText(connection);
        _statusIcon.SetFromIconName(iconName);
    }

    private void ReplaceContacts(IReadOnlyList<ContactDto> items)
    {
        _contacts.Clear();
        _contacts.AddRange(items);
        RenderContacts();
    }

    private void RenderContacts()
    {
        bool phoneConnected = _state?.PhoneConnected ?? false;
        bool needsAuth = string.Equals(
            _state?.ContactsAuthorization,
            "NeedsAuthorization",
            StringComparison.Ordinal);
        _contactsSearch.Sensitive = _contacts.Count > 0 && !needsAuth;
        _contactsList.RemoveAll();
        if (_contacts.Count == 0)
        {
            _contactsEmpty.Title = ContactListPresenter.EmptyTitle(phoneConnected, needsAuth);
            _contactsEmpty.Description =
                ContactListPresenter.EmptyDescription(phoneConnected, needsAuth);
            _contactsEmpty.IconName = phoneConnected && !needsAuth
                ? "avatar-default-symbolic"
                : "network-wireless-offline-symbolic";
            _contactsStack.SetVisibleChildName("empty");
            return;
        }

        IReadOnlyList<ContactDto> visible = ContactListPresenter.Filter(_contacts, _contactsQuery);
        if (visible.Count == 0)
        {
            _contactsEmpty.Title = ContactListPresenter.EmptyFilterTitle();
            _contactsEmpty.Description = ContactListPresenter.EmptyFilterDescription();
            _contactsEmpty.IconName = "system-search-symbolic";
            _contactsStack.SetVisibleChildName("empty");
            return;
        }

        foreach (ContactDto contact in visible)
        {
            string title = ContactListPresenter.RowTitle(contact);
            IReadOnlyList<string> numbers = ContactListPresenter.Numbers(contact);
            Adw.Avatar avatar = Adw.Avatar.New(32, title, true);
            avatar.SetValign(Gtk.Align.Center);

            if (numbers.Count > 1)
            {
                Adw.ExpanderRow group = Adw.ExpanderRow.New();
                group.SetUseMarkup(false);
                group.SetTitle(title);
                group.SetSubtitle(UiText.Tf("contacts.numbers", numbers.Count));
                group.AddPrefix(avatar);
                foreach (string number in numbers)
                {
                    group.AddRow(CreateNumberRow(title, number, nested: true));
                }

                _contactsList.Append(group);
                continue;
            }

            Adw.ActionRow row = CreateNumberRow(title, numbers.FirstOrDefault() ?? string.Empty, nested: false);
            row.AddPrefix(avatar);
            _contactsList.Append(row);
        }

        _contactsStack.SetVisibleChildName("list");
    }

    private Adw.ActionRow CreateNumberRow(string title, string number, bool nested)
    {
        Adw.ActionRow row = Adw.ActionRow.New();
        row.SetUseMarkup(false);
        string formatted = ContactListPresenter.DisplayNumber(number);
        row.SetTitle(nested ? formatted : title);
        if (!nested)
        {
            row.SetSubtitle(number.Length == 0 ? UiText.T("contacts.no_number") : formatted);
            row.SetTitleLines(1);
        }

        row.SetActivatable(false);
        Gtk.Button callButton = Gtk.Button.NewWithLabel(UiText.T("contacts.call"));
        callButton.AddCssClass("flat");
        callButton.SetValign(Gtk.Align.Center);
        callButton.Sensitive = number.Length > 0;
        callButton.OnClicked += (_, _) => _ = OnCallContactAsync(number);
        row.AddSuffix(callButton);
        Gtk.Button messageButton = Gtk.Button.NewWithLabel(UiText.T("contacts.message"));
        messageButton.AddCssClass("flat");
        messageButton.SetValign(Gtk.Align.Center);
        messageButton.Sensitive = number.Length > 0;
        messageButton.OnClicked += (_, _) => ShowComposeDialog(number, title);
        row.AddSuffix(messageButton);
        return row;
    }

    private async Task RefreshContactsAsync()
    {
        try
        {
            IReadOnlyList<ContactDto> contacts =
                await _client.GetContactsAsync(CancellationToken.None);
            ReplaceContacts(contacts);
        }
        catch (Exception)
        {
        }
    }

    private void OnSwitcherTitleNotify(GObject.Object sender, GObject.Object.NotifySignalArgs args)
    {
        if (args.Pspec is null ||
            !string.Equals(args.Pspec.GetName(), "title-visible", StringComparison.Ordinal))
        {
            return;
        }

        SyncSwitcherBarReveal();
    }

    private void OnViewStackNotify(GObject.Object sender, GObject.Object.NotifySignalArgs args)
    {
        if (args.Pspec is null ||
            !string.Equals(args.Pspec.GetName(), "visible-child", StringComparison.Ordinal) &&
            !string.Equals(args.Pspec.GetName(), "visible-child-name", StringComparison.Ordinal))
        {
            return;
        }

        string visible = _viewStack.GetVisibleChildName() ?? string.Empty;
        if (string.Equals(visible, "settings", StringComparison.Ordinal))
        {
            _ = LoadAutostartAsync();
        }

        if (string.Equals(visible, "status", StringComparison.Ordinal))
        {
            _ = RefreshAuthorizationFromUiAsync();
        }
        else if (string.Equals(visible, "notifications", StringComparison.Ordinal))
        {
            _ = ReloadAppsAsync();
        }
    }

    private async Task RefreshAuthorizationFromUiAsync()
    {
        try
        {
            _ = await _client.RefreshAuthorizationAsync(CancellationToken.None);
            SessionStateDto state = await _client.GetStateAsync(CancellationToken.None);
            ApplyState(state);
            if (state.ContactCount > 0)
            {
                await RefreshContactsAsync();
            }
        }
        catch (Exception)
        {
        }
    }

    private async Task LoadBannersAsync(CancellationToken token)
    {
        try
        {
            _connectionBanners.Load(await _client.GetConnectionBannersAsync(token));
        }
        catch (Exception)
        {
            _connectionBanners.Disable();
        }

        try
        {
            _savedBanners = await _client.GetDesktopBannersAsync(token);
            _appBanners.Active = _savedBanners.Apps;
            _callBanners.Active = _savedBanners.Calls;
            _appBanners.OnNotify += OnBannerNotify;
            _callBanners.OnNotify += OnBannerNotify;
            _appBanners.Sensitive = _callBanners.Sensitive = true;
        }
        catch (Exception)
        {
            _appBanners.SetSubtitle(UiText.T("settings.banners_error"));
        }
    }

    private void OnBannerNotify(GObject.Object sender, GObject.Object.NotifySignalArgs args)
    {
        if (args.Pspec?.GetName() == "active" && _appBanners.Sensitive && _callBanners.Sensitive)
        {
            _ = SaveBannersAsync();
        }
    }

    private async Task SaveBannersAsync()
    {
        _appBanners.Sensitive = _callBanners.Sensitive = false;
        try
        {
            var next = (_appBanners.Active, _callBanners.Active);
            if (!await _client.SetDesktopBannersAsync(next.Item1, next.Item2, CancellationToken.None))
            {
                throw new InvalidOperationException();
            }

            _savedBanners = next;
        }
        catch (Exception)
        {
            _appBanners.Active = _savedBanners.Apps;
            _callBanners.Active = _savedBanners.Calls;
            ShowSimpleDialog(UiText.T("settings.banners"), UiText.T("settings.banners_error"));
        }
        finally
        {
            _appBanners.Sensitive = _callBanners.Sensitive = true;
        }
    }

    private async Task ReloadAppsAsync()
    {
        try
        {
            IReadOnlyList<AppPreferencesDto> apps = await _client.GetAppPreferencesAsync(CancellationToken.None);
            IReadOnlyList<NotificationDto> items = await _client.GetNotificationsAsync(CancellationToken.None);
            RunOnUi(() =>
            {
                _mutedApps.Clear();
                _appIcons.Clear();
                foreach (AppPreferencesDto app in apps)
                {
                    _appIcons[app.AppIdentifier] = app.Icon;
                    if (app.Muted)
                    {
                        _mutedApps.Add(app.AppIdentifier);
                    }
                }

                ReplaceNotifications(items);
            });
        }
        catch (Exception)
        {
        }
    }

    private async Task SetAppMutedAsync(string appId, bool muted)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            return;
        }

        try
        {
            _ = await _client.SetNotificationAppBlockedAsync(appId, muted, CancellationToken.None);
            RunOnUi(() =>
            {
                if (muted)
                {
                    _mutedApps.Add(appId);
                    _notifications.RemoveAll(n =>
                        string.Equals(n.AppIdentifier, appId, StringComparison.OrdinalIgnoreCase));
                }
                else
                {
                    _mutedApps.Remove(appId);
                }

                RenderNotifications();
            });
        }
        catch (Exception)
        {
            await ReloadAppsAsync();
        }
    }

    private async Task OnClearMemoryClickedAsync()
    {
        try
        {
            _ = await _client.ClearMemoryAsync(CancellationToken.None);
            SessionStateDto state = await _client.GetStateAsync(CancellationToken.None);
            RunOnUi(() =>
            {
                ReplaceNotifications([]);
                ReplaceMessages([]);
                ReplaceContacts([]);
                ApplyState(state);
            });
        }
        catch (Exception)
        {
        }
    }

    private static void RunOnUi(Action action)
    {
        GLib.Functions.IdleAdd(GLib.Constants.PRIORITY_DEFAULT_IDLE, () =>
        {
            action();
            return false;
        });
    }

    private void OnWindowNotify(GObject.Object sender, GObject.Object.NotifySignalArgs args)
    {
        if (args.Pspec is null)
        {
            return;
        }

        string name = args.Pspec.GetName();
        if (string.Equals(name, "default-width", StringComparison.Ordinal) ||
            string.Equals(name, "maximized", StringComparison.Ordinal) ||
            string.Equals(name, "fullscreened", StringComparison.Ordinal))
        {
            SyncSwitcherBarReveal();
        }
    }

    private void SyncSwitcherBarReveal()
    {
        bool titleVisible = _switcherTitle.GetTitleVisible();
        _switcherBar.SetReveal(titleVisible);
    }

    private void RenderNotifications()
    {
        bool phoneConnected = _state?.PhoneConnected ?? false;
        IReadOnlyList<AppFilterOption> filters = NotificationFeedPresenter.AppFilters(_notifications);
        UpdateFilterModel(filters);

        IReadOnlyList<NotificationDto> visible =
            NotificationFeedPresenter.Filter(_notifications, _selectedAppId);
        _notificationsList.RemoveAll();
        _notificationRows.Clear();

        _clearAllButton.Sensitive = visible.Count > 0;

        if (visible.Count == 0)
        {
            string? filter = string.IsNullOrWhiteSpace(_selectedAppId) ? null : _selectedAppId;
            _notificationsEmpty.Title = NotificationFeedPresenter.EmptyTitle(filter, phoneConnected);
            _notificationsEmpty.Description =
                NotificationFeedPresenter.EmptyDescription(filter, phoneConnected);
            _notificationsEmpty.IconName = phoneConnected
                ? "preferences-system-notifications-symbolic"
                : "network-wireless-offline-symbolic";
            _notificationsStack.SetVisibleChildName("empty");
            return;
        }

        DateTimeOffset now = DateTimeOffset.Now;
        foreach (NotificationDto item in visible)
        {
            Adw.ActionRow row = Adw.ActionRow.New();
            row.SetTitle(NotificationFeedPresenter.RowTitle(item));
            row.SetSubtitle(NotificationFeedPresenter.RowSubtitle(item, now));
            row.SetSubtitleLines(3);
            row.SetTitleLines(2);
            row.SetActivatable(false);
            row.AddPrefix(AppIconImage.Create(_appIcons.GetValueOrDefault(item.AppIdentifier ?? string.Empty)));
            string appId = item.AppIdentifier ?? string.Empty;
            bool muted = !string.IsNullOrWhiteSpace(appId) && _mutedApps.Contains(appId);
            Gtk.Button mute = Gtk.Button.NewFromIconName(
                muted ? "audio-volume-high-symbolic" : "audio-volume-muted-symbolic");
            mute.AddCssClass("flat");
            mute.SetValign(Gtk.Align.Center);
            A11y.IconButton(mute, muted ? UiText.T("feed.unmute_app") : UiText.T("feed.mute_app"));
            mute.Sensitive = !string.IsNullOrWhiteSpace(appId);
            mute.OnClicked += (_, _) => _ = SetAppMutedAsync(appId, !muted);

            Gtk.Button dismiss = Gtk.Button.NewFromIconName("window-close-symbolic");
            dismiss.AddCssClass("flat");
            dismiss.SetValign(Gtk.Align.Center);
            A11y.IconButton(dismiss, UiText.T("feed.dismiss"));
            uint uid = item.Uid;
            dismiss.OnClicked += (_, _) => _ = OnDismissNotificationAsync(uid);
            row.AddSuffix(mute);
            row.AddSuffix(dismiss);
            _notificationsList.Append(row);
            _notificationRows[uid] = row;
        }

        _notificationsStack.SetVisibleChildName("list");
    }

    private void OnClearAllClicked()
    {
        uint[] uids = NotificationFeedPresenter.Filter(_notifications, _selectedAppId).Select(n => n.Uid).ToArray();
        if (uids.Length == 0)
        {
            return;
        }

        Adw.AlertDialog dialog = Adw.AlertDialog.New(UiText.T("feed.clear_title"), UiText.T("feed.clear_body"));
        dialog.AddResponse("cancel", UiText.T("action.cancel"));
        dialog.AddResponse("clear", UiText.T("feed.clear_all"));
        dialog.SetResponseAppearance("clear", Adw.ResponseAppearance.Destructive);
        dialog.SetDefaultResponse("cancel");
        dialog.SetCloseResponse("cancel");
        dialog.OnResponse += (sender, args) =>
        {
            if (string.Equals(args.Response, "clear", StringComparison.Ordinal))
            {
                _ = ClearAllAsync(uids);
            }
        };
        dialog.Present(_window);
    }

    private async Task ClearAllAsync(uint[] uids)
    {
        try
        {
            await _client.ClearNotificationsAsync(uids, CancellationToken.None);
        }
        catch (Exception)
        {
            ShowSimpleDialog(UiText.T("feed.clear_all"), UiText.T("feed.clear_error"));
        }

        await ReloadAppsAsync();
    }

    private async Task OnDismissNotificationAsync(uint uid)
    {
        try
        {
            _ = await _client.DismissNotificationAsync(uid, CancellationToken.None);
            _notifications.RemoveAll(n => n.Uid == uid);
            _messages.RemoveAll(m =>
                string.Equals(m.Handle, $"ancs:{uid}", StringComparison.Ordinal));
            RenderNotifications();
            RenderMessages();
            if (_state is not null)
            {
                ApplyState(await _client.GetStateAsync(CancellationToken.None));
            }
        }
        catch (Exception)
        {
        }
    }

    private void UpdateFilterModel(IReadOnlyList<AppFilterOption> filters)
    {
        bool same = filters.Count == _filterOptions.Count;
        if (same)
        {
            for (int i = 0; i < filters.Count; i++)
            {
                if (!string.Equals(filters[i].AppIdentifier, _filterOptions[i].AppIdentifier, StringComparison.Ordinal) ||
                    !string.Equals(filters[i].Label, _filterOptions[i].Label, StringComparison.Ordinal))
                {
                    same = false;
                    break;
                }
            }
        }

        if (same)
        {
            return;
        }

        string previous = _selectedAppId;
        _filterOptions.Clear();
        _filterOptions.AddRange(filters);
        string[] labels = filters.Select(f => f.Label).ToArray();
        _updatingFilter = true;
        _appFilter.SetModel(Gtk.StringList.New(labels));
        int selected = 0;
        for (int i = 0; i < filters.Count; i++)
        {
            if (string.Equals(filters[i].AppIdentifier, previous, StringComparison.OrdinalIgnoreCase))
            {
                selected = i;
                break;
            }
        }

        _selectedAppId = filters[selected].AppIdentifier;
        _appFilter.SetSelected((uint)selected);
        _updatingFilter = false;
    }

    private void OnAppFilterNotify(GObject.Object sender, GObject.Object.NotifySignalArgs args)
    {
        if (_updatingFilter ||
            args.Pspec is null ||
            !string.Equals(args.Pspec.GetName(), "selected", StringComparison.Ordinal))
        {
            return;
        }

        uint index = _appFilter.GetSelected();
        if (index >= (uint)_filterOptions.Count)
        {
            return;
        }

        string next = _filterOptions[(int)index].AppIdentifier;
        if (string.Equals(next, _selectedAppId, StringComparison.Ordinal))
        {
            return;
        }

        _selectedAppId = next;
        RenderNotifications();
    }

    private async Task OnConnectClickedAsync()
    {
        await RunEnrollmentActionAsync(() => _client.RequestConnectAsync(CancellationToken.None));
    }

    private async Task OnPhonePrimaryClickedAsync()
    {
        if (_state is not null && SessionPhoneActionsPresenter.ShowReconnect(_state))
        {
            await OnReconnectClickedAsync();
            return;
        }

        await OnDisconnectClickedAsync();
    }

    private async Task OnReconnectClickedAsync()
    {
        try
        {
            _phoneActions.Sensitive = false;
            _ = await _client.ReconnectAsync(CancellationToken.None);
            SessionStateDto state = await _client.GetStateAsync(CancellationToken.None);
            ApplyState(state);
        }
        catch (Exception)
        {
            _statusConnection.SetText(UiText.T("error.connect"));
            _phoneActions.Sensitive = true;
        }
    }

    private async Task OnDisconnectClickedAsync()
    {
        try
        {
            _phoneActions.Sensitive = false;
            _ = await _client.DisconnectAsync(CancellationToken.None);
            SessionStateDto state = await _client.GetStateAsync(CancellationToken.None);
            ReplaceNotifications([]);
            ReplaceMessages([]);
            ReplaceContacts([]);
            ApplyState(state);
        }
        catch (Exception)
        {
            _statusConnection.SetText(UiText.T("error.disconnect"));
            _phoneActions.Sensitive = true;
        }
    }

    private void OnForgetPhoneRequested()
    {
        if (_state is null || !SessionPhoneActionsPresenter.IsRegistered(_state))
        {
            return;
        }

        Adw.AlertDialog dialog = Adw.AlertDialog.New(
            SessionPhoneActionsPresenter.ForgetHeading(_state),
            SessionPhoneActionsPresenter.ForgetBody(_state));
        dialog.AddResponse("cancel", UiText.T("action.cancel"));
        dialog.AddResponse("forget", UiText.T("action.forget"));
        dialog.SetResponseAppearance("forget", Adw.ResponseAppearance.Destructive);
        dialog.SetDefaultResponse("cancel");
        dialog.SetCloseResponse("cancel");
        dialog.OnResponse += OnForgetDialogResponse;
        dialog.Present(_window);
    }

    private void OnForgetDialogResponse(Adw.AlertDialog sender, Adw.AlertDialog.ResponseSignalArgs args)
    {
        sender.OnResponse -= OnForgetDialogResponse;
        if (!string.Equals(args.Response, "forget", StringComparison.Ordinal))
        {
            return;
        }

        GLib.Functions.IdleAdd(GLib.Constants.PRIORITY_DEFAULT_IDLE, () =>
        {
            StartForgetPhone();
            return false;
        });
    }

    private void StartForgetPhone() => _ = ForgetPhoneAsync();

    private async Task ForgetPhoneAsync()
    {
        try
        {
            _phoneActions.Sensitive = false;
            _ = await _client.ForgetPhoneAsync(CancellationToken.None);
            ReplaceNotifications([]);
            ReplaceMessages([]);
            ReplaceContacts([]);
            SessionStateDto state = await _client.GetStateAsync(CancellationToken.None);
            ApplyState(state);
        }
        catch (Exception)
        {
            _statusConnection.SetText(UiText.T("error.forget"));
            if (_state is not null)
            {
                _phoneActions.Sensitive = SessionPhoneActionsPresenter.IsRegistered(_state);
            }
        }
    }

    private async Task OnAcceptConsentClickedAsync()
    {
        await RunEnrollmentActionAsync(() => _client.AcceptConsentAsync(CancellationToken.None));
    }

    private async Task OnCancelEnrollmentClickedAsync()
    {
        await RunEnrollmentActionAsync(() => _client.CancelEnrollmentAsync(CancellationToken.None));
    }

    private async Task OnConfirmDeviceClickedAsync()
    {
        await RunEnrollmentActionAsync(() => _client.ConfirmDeviceAsync(CancellationToken.None));
    }

    private async Task OnRejectDeviceClickedAsync()
    {
        await RunEnrollmentActionAsync(() => _client.RejectDeviceAsync(CancellationToken.None));
    }

    private async Task RunEnrollmentActionAsync(Func<Task<bool>> action)
    {
        if (_busyEnrollmentAction)
        {
            return;
        }

        _busyEnrollmentAction = true;
        RenderEnrollment();
        try
        {
            _ = await action();
            SessionStateDto state = await _client.GetStateAsync(CancellationToken.None);
            _busyEnrollmentAction = false;
            ApplyState(state);
        }
        catch (Exception)
        {
            _busyEnrollmentAction = false;
            _enrollmentDetail.SetLabel(UiText.T("error.service"));
            RenderEnrollment();
        }
    }

    private async Task OnAnswerClickedAsync()
    {
        if (_busyCallAction)
        {
            return;
        }

        _busyCallAction = true;
        RenderCall();
        try
        {
            if (!await _client.AnswerCallAsync(CancellationToken.None))
            {
                _busyCallAction = false;
                RenderCall();
            }
        }
        catch (Exception)
        {
            _busyCallAction = false;
            if (_call is not null)
            {
                RenderCall();
            }
        }
    }

    private async Task OnDeclineClickedAsync()
    {
        if (_busyCallAction)
        {
            return;
        }

        _busyCallAction = true;
        RenderCall();
        try
        {
            if (!await _client.RejectCallAsync(CancellationToken.None))
            {
                _busyCallAction = false;
                RenderCall();
            }
        }
        catch (Exception)
        {
            _busyCallAction = false;
            if (_call is not null)
            {
                RenderCall();
            }
        }
    }
}
