using Gesher.Application.Authorization;
using Gesher.Application.Calls;
using Gesher.Application.Contacts;
using Gesher.Application.Enrollment;
using Gesher.Application.Localization;
using Gesher.Application.Messages;
using Gesher.Application.Notifications;
using Gesher.Application.Persistence;
using Gesher.Application.Ports;
using Gesher.Application.Session;
using Gesher.Bluetooth;
using Gesher.Bluetooth.Ancs;
using Gesher.Bluetooth.Probes;
using Gesher.Core.Authorization;
using Gesher.Core.Contacts;
using Gesher.Core.Devices;
using Gesher.Core.Enrollment;
using Gesher.Core.Messages;
using Gesher.Core.Notifications;
using Gesher.Bluetooth.Audio;
using Gesher.Daemon;
using Gesher.Daemon.Audio;
using Gesher.Daemon.DBus;
using Gesher.Daemon.Notifications;
using Gesher.Daemon.Session;

BannerText.UseCulture(System.Globalization.CultureInfo.CurrentUICulture);
Environment.SetEnvironmentVariable("DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE", "false");
var builder = Host.CreateApplicationBuilder(args);

string dataDirectory = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "gesher");
Directory.CreateDirectory(dataDirectory);
string registrationPath = Path.Combine(dataDirectory, "phone-registration.json");
string recoveryPath = Path.Combine(dataDirectory, "enrollment-recovery.json");
string appCatalogPath = Path.Combine(dataDirectory, "notification-apps.json");
string reconnectPath = Path.Combine(dataDirectory, "auto-reconnect.json");
string userSuspendPath = Path.Combine(dataDirectory, "user-suspended");

BluezSystemConnection bluez = new();
await bluez.ConnectAsync();

builder.Services.AddSingleton(bluez);
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<ExclusivePhoneRegistry>();
builder.Services.AddSingleton<EnrollmentMachine>();
builder.Services.AddSingleton<DeviceEventQueue>();
builder.Services.AddSingleton<PhoneSessionState>();
builder.Services.AddSingleton<ISessionMaterialFactory, CryptoSessionMaterialFactory>();
builder.Services.AddSingleton<IAdapterNaming>(sp => new BluezAdapterNaming(sp.GetRequiredService<BluezSystemConnection>()));
builder.Services.AddSingleton<BluezPairingAgent>();
builder.Services.AddSingleton<BluezMapClientProfile>();
builder.Services.AddSingleton<IEnrollmentWindow>(sp => new BluezEnrollmentWindow(
    sp.GetRequiredService<BluezSystemConnection>(),
    sp.GetRequiredService<BluezPairingAgent>()));
builder.Services.AddSingleton<IDeviceInventory>(sp => new BluezDeviceInventory(sp.GetRequiredService<BluezSystemConnection>()));
builder.Services.AddSingleton<IAdapterClassReader>(sp => new BluezAdapterClassReader(sp.GetRequiredService<BluezSystemConnection>()));
builder.Services.AddSingleton<IBondManager>(sp => new BluezBondManager(sp.GetRequiredService<BluezSystemConnection>()));
builder.Services.AddSingleton<IPhoneRegistrationStore>(_ => new FilePhoneRegistrationStore(registrationPath));
builder.Services.AddSingleton<IUserSuspendStore>(_ => new FileUserSuspendStore(userSuspendPath));
builder.Services.AddSingleton<IEnrollmentRecoveryStore>(_ => new FileEnrollmentRecoveryStore(recoveryPath));
builder.Services.AddSingleton<IResourceProbe>(sp => new AncsPresenceProbe(
    sp.GetRequiredService<BluezSystemConnection>(),
    sp.GetRequiredService<ExclusivePhoneRegistry>(),
    ResourceKind.Contacts,
    AncsPresenceProbe.PhonebookAccessUuid));
builder.Services.AddSingleton<IResourceProbe>(sp => new AncsPresenceProbe(
    sp.GetRequiredService<BluezSystemConnection>(),
    sp.GetRequiredService<ExclusivePhoneRegistry>(),
    ResourceKind.Messages));
builder.Services.AddSingleton<IResourceProbe>(sp => new AncsPresenceProbe(
    sp.GetRequiredService<BluezSystemConnection>(),
    sp.GetRequiredService<ExclusivePhoneRegistry>(),
    ResourceKind.Notifications));
builder.Services.AddSingleton<ResourceAuthorizationService>(sp =>
    new ResourceAuthorizationService(sp.GetServices<IResourceProbe>()));
builder.Services.AddSingleton<ContactBook>();
builder.Services.AddSingleton<MessageInbox>();
builder.Services.AddSingleton<NotificationInbox>();
builder.Services.AddSingleton<AppCatalog>();
builder.Services.AddSingleton(_ => new FileAppCatalogStore(appCatalogPath));
builder.Services.AddSingleton<AncsNotificationService>();
builder.Services.AddSingleton<CallEventService>();
builder.Services.AddSingleton<BluezCallAudioClient>();
builder.Services.AddSingleton<PipeWireTelephonyClient>();
builder.Services.AddSingleton<ICallAudioRouter, HandsfreeCallAudioRouter>();
builder.Services.AddSingleton<CallAudioHost>();
builder.Services.AddSingleton<IAncsSolicitAdvertiser, Gesher.Daemon.Pairing.ShellAncsSolicitAdvertiser>();
builder.Services.AddSingleton<IPairingProfileWake>(sp => new BluezPairingProfileWake(
    sp.GetRequiredService<BluezSystemConnection>(),
    sp.GetRequiredService<IDeviceInventory>()));
builder.Services.AddSingleton<IPostPairWarmup, Gesher.Daemon.Pairing.PostPairWarmup>();
builder.Services.AddSingleton<IPhonebookClient>(sp => new BluezPhonebookClient(
    sp.GetRequiredService<BluezSystemConnection>(),
    sp.GetRequiredService<ExclusivePhoneRegistry>(),
    sp.GetRequiredService<IDeviceInventory>()));
builder.Services.AddSingleton<IMessageClient>(sp => new BluezMapClient(
    sp.GetRequiredService<BluezSystemConnection>(),
    sp.GetRequiredService<ExclusivePhoneRegistry>(),
    sp.GetRequiredService<IDeviceInventory>(),
    sp.GetRequiredService<IClock>()));
builder.Services.AddSingleton<IAncsClient>(sp => new BluezAncsClient(
    sp.GetRequiredService<BluezSystemConnection>(),
    sp.GetRequiredService<ExclusivePhoneRegistry>(),
    sp.GetRequiredService<AncsNotificationService>(),
    sp.GetRequiredService<IClock>()));
builder.Services.AddSingleton<ContactSyncService>();
builder.Services.AddSingleton<MessageSyncService>();
builder.Services.AddSingleton<AncsMessageBridge>();
builder.Services.AddSingleton<EnrollmentService>();
builder.Services.AddSingleton<DeviceEventProcessor>();
builder.Services.AddSingleton<SessionStateMapper>();
builder.Services.AddSingleton<IReconnectPreferenceStore>(_ => new FileReconnectPreferenceStore(reconnectPath));
builder.Services.AddSingleton<AutoReconnector>();
builder.Services.AddSingleton<SessionController>();
builder.Services.AddSingleton<BluezDeviceEventWatcher>();
builder.Services.AddSingleton<GesherSessionDBusHost>();
builder.Services.AddSingleton<IScreenLockProbe, Login1ScreenLockProbe>();
builder.Services.AddSingleton(_ => new AppIconResolver(Path.Combine(dataDirectory, "app-icons")));
builder.Services.AddSingleton<FreedesktopNotificationPublisher>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

EnrollmentService enrollment = host.Services.GetRequiredService<EnrollmentService>();
await enrollment.RecoverAfterCrashAsync(CancellationToken.None);
await enrollment.LoadRegistrationAsync(CancellationToken.None);

SessionController sessionController = host.Services.GetRequiredService<SessionController>();
await sessionController.RestoreUserSuspendAsync(CancellationToken.None);

await host.Services.GetRequiredService<AutoReconnector>().LoadAsync(CancellationToken.None);

AppCatalog appCatalog = host.Services.GetRequiredService<AppCatalog>();
await host.Services.GetRequiredService<FileAppCatalogStore>()
    .LoadIntoAsync(appCatalog, CancellationToken.None);

_ = host.Services.GetRequiredService<AncsMessageBridge>();

GesherSessionDBusHost sessionDBus = host.Services.GetRequiredService<GesherSessionDBusHost>();
await sessionDBus.StartAsync(CancellationToken.None);

FreedesktopNotificationPublisher desktopNotifications =
    host.Services.GetRequiredService<FreedesktopNotificationPublisher>();
await desktopNotifications.StartAsync(CancellationToken.None);

CallAudioHost callAudio = host.Services.GetRequiredService<CallAudioHost>();
await callAudio.StartAsync(CancellationToken.None);

SessionStateMapper sessionStateMapper = host.Services.GetRequiredService<SessionStateMapper>();
await sessionStateMapper.RefreshAdapterClassAsync(CancellationToken.None);

BluezDeviceEventWatcher watcher = host.Services.GetRequiredService<BluezDeviceEventWatcher>();
await watcher.StartAsync(CancellationToken.None);

BluezMapClientProfile mapClientProfile = host.Services.GetRequiredService<BluezMapClientProfile>();
await mapClientProfile.EnsureRegisteredAsync(CancellationToken.None);

await host.StartAsync();

_ = Task.Run(async () =>
{
    try
    {
        await sessionController.SyncRegisteredConnectionAsync(CancellationToken.None);
    }
    catch (Exception)
    {
    }
});

await host.WaitForShutdownAsync();
