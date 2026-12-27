using Gesher.Contracts.V1;
using Tmds.DBus.Protocol;

namespace Gesher.App.DBus;

public sealed class SessionDBusClient : IAsyncDisposable
{
    private readonly DBusConnection _connection;
    private IDisposable? _ownerSubscription;
    private IDisposable? _stateSubscription;
    private IDisposable? _callSubscription;
    private IDisposable? _notificationSubscription;
    private IDisposable? _messageSubscription;
    private bool _connected;

    public SessionDBusClient()
    {
        _connection = new DBusConnection(DBusAddress.Session!);
    }

    /// <summary>True when the service appears on the bus, false when it goes away.</summary>
    public event Action<bool>? ServiceAvailabilityChanged;

    public event Action<SessionStateDto>? StateChanged;

    public event Action<CallStateDto>? CallStateChanged;

    public event Action<NotificationDto>? NotificationAdded;

    public event Action<MessageDto>? MessageAdded;

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_connected)
        {
            return;
        }

        await _connection.ConnectAsync();
        _connected = true;
    }

    public async Task StartWatchingAsync(CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        _ownerSubscription ??= await _connection.AddMatchAsync(
            new MatchRule
            {
                Type = MessageType.Signal,
                Sender = "org.freedesktop.DBus",
                Interface = "org.freedesktop.DBus",
                Member = "NameOwnerChanged",
                Arg0 = SessionDBusNames.Service
            },
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                _ = reader.ReadString();
                _ = reader.ReadString();
                return reader.ReadString();
            },
            owner =>
            {
                if (owner.HasValue)
                {
                    ServiceAvailabilityChanged?.Invoke(owner.Value.Length > 0);
                }
            },
            false,
            ObserverFlags.None,
            null);

        _stateSubscription ??= await _connection.AddMatchAsync(
            new MatchRule
            {
                Type = MessageType.Signal,
                Sender = SessionDBusNames.Service,
                Path = SessionDBusNames.Path,
                Interface = SessionDBusNames.Interface,
                Member = "StateChanged"
            },
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return SessionStateCodec.ReadState(ref reader);
            },
            state =>
            {
                if (state.HasValue)
                {
                    StateChanged?.Invoke(state.Value);
                }
            },
            false,
            ObserverFlags.None,
            null);

        _callSubscription ??= await _connection.AddMatchAsync(
            new MatchRule
            {
                Type = MessageType.Signal,
                Sender = SessionDBusNames.Service,
                Path = SessionDBusNames.Path,
                Interface = SessionDBusNames.Interface,
                Member = "CallStateChanged"
            },
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return SessionStateCodec.ReadCallState(ref reader);
            },
            state =>
            {
                if (state.HasValue)
                {
                    CallStateChanged?.Invoke(state.Value);
                }
            },
            false,
            ObserverFlags.None,
            null);

        _notificationSubscription ??= await _connection.AddMatchAsync(
            new MatchRule
            {
                Type = MessageType.Signal,
                Sender = SessionDBusNames.Service,
                Path = SessionDBusNames.Path,
                Interface = SessionDBusNames.Interface,
                Member = "NewNotification"
            },
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return SessionStateCodec.ReadNotification(ref reader);
            },
            notification =>
            {
                if (notification.HasValue)
                {
                    NotificationAdded?.Invoke(notification.Value);
                }
            },
            false,
            ObserverFlags.None,
            null);

        _messageSubscription ??= await _connection.AddMatchAsync(
            new MatchRule
            {
                Type = MessageType.Signal,
                Sender = SessionDBusNames.Service,
                Path = SessionDBusNames.Path,
                Interface = SessionDBusNames.Interface,
                Member = "NewMessage"
            },
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return SessionStateCodec.ReadMessage(ref reader);
            },
            message =>
            {
                if (message.HasValue)
                {
                    MessageAdded?.Invoke(message.Value);
                }
            },
            false,
            ObserverFlags.None,
            null);
    }

    public async Task<SessionStateDto> GetStateAsync(CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "GetState");
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return SessionStateCodec.ReadState(ref reader);
            },
            null);
    }

    public async Task<CallStateDto> GetCallStateAsync(CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "GetCallState");
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return SessionStateCodec.ReadCallState(ref reader);
            },
            null);
    }

    public async Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "GetNotifications");
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return SessionStateCodec.ReadNotifications(ref reader);
            },
            null);
    }

    public async Task<IReadOnlyList<MessageDto>> GetMessagesAsync(CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "GetMessages");
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return SessionStateCodec.ReadMessages(ref reader);
            },
            null);
    }

    public async Task<IReadOnlyList<ContactDto>> GetContactsAsync(CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "GetContacts");
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return SessionStateCodec.ReadContacts(ref reader);
            },
            null);
    }

    public async Task<bool> DismissNotificationAsync(uint uid, CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "DismissNotification",
                signature: "u");
            writer.WriteUInt32(uid);
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadBool(),
            null);
    }

    public async Task<bool> DeleteMessageAsync(string handle, CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "DeleteMessage",
                signature: "s");
            writer.WriteString(handle ?? string.Empty);
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadBool(),
            null);
    }

    public async Task<bool> MarkConversationReadAsync(
        IReadOnlyList<string> handles,
        CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "MarkConversationRead",
                signature: "as");
            ArrayStart array = writer.WriteArrayStart(DBusType.String);
            foreach (string handle in handles)
            {
                writer.WriteString(handle ?? string.Empty);
            }

            writer.WriteArrayEnd(array);
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadBool(),
            null);
    }

    public async Task<IReadOnlyList<NotificationAppDto>> GetNotificationAppsAsync(
        CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "GetNotificationApps");
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return SessionStateCodec.ReadNotificationApps(ref reader);
            },
            null);
    }

    public async Task<IReadOnlyList<AppPreferencesDto>> GetAppPreferencesAsync(CancellationToken token)
    {
        await ConnectAsync(token);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(destination: SessionDBusNames.Service, path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface, member: "GetAppPreferences");
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(request, static (Message message, object? _) =>
        {
            Reader reader = message.GetBodyReader();
            return SessionStateCodec.ReadAppPreferences(ref reader);
        }, null);
    }

    public async Task<bool> SetAppPreferencesAsync(AppPreferencesDto app, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(app);
        await ConnectAsync(token);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(destination: SessionDBusNames.Service, path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface, member: "SetAppPreferences", signature: "ssbb");
            writer.WriteString(app.AppIdentifier);
            writer.WriteString(app.CustomName);
            writer.WriteBool(app.ShowBanners);
            writer.WriteBool(app.ShowPreview);
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(request,
            static (Message message, object? _) => message.GetBodyReader().ReadBool(), null);
    }

    public async Task ClearNotificationsAsync(uint[] uids, CancellationToken token)
    {
        await ConnectAsync(token);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(destination: SessionDBusNames.Service, path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface, member: "ClearNotifications", signature: "au");
            writer.WriteArray(uids);
            request = writer.CreateMessage();
        }

        await _connection.CallMethodAsync(request);
    }

    public async Task<bool> SetNotificationAppBlockedAsync(
        string appIdentifier,
        bool blocked,
        CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "SetNotificationAppBlocked",
                signature: "sb");
            writer.WriteString(appIdentifier ?? string.Empty);
            writer.WriteBool(blocked);
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadBool(),
            null);
    }

    public async Task<(bool Apps, bool Calls)> GetDesktopBannersAsync(CancellationToken token)
    {
        await ConnectAsync(token);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(destination: SessionDBusNames.Service, path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface, member: "GetDesktopBanners");
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(request, static (Message message, object? _) =>
        {
            Reader reader = message.GetBodyReader();
            return (reader.ReadBool(), reader.ReadBool());
        }, null);
    }

    public async Task<bool> SetDesktopBannersAsync(bool apps, bool calls, CancellationToken token)
    {
        await ConnectAsync(token);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(destination: SessionDBusNames.Service, path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface, member: "SetDesktopBanners", signature: "bb");
            writer.WriteBool(apps);
            writer.WriteBool(calls);
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(request,
            static (Message message, object? _) => message.GetBodyReader().ReadBool(), null);
    }

    public async Task<(string Kind, string Key)> ResolveActivationAsync(string code, CancellationToken token)
    {
        await ConnectAsync(token);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(destination: SessionDBusNames.Service, path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface, member: "ResolveActivation", signature: "s");
            writer.WriteString(code);
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(request, static (Message message, object? _) =>
        {
            Reader reader = message.GetBodyReader();
            return (reader.ReadString(), reader.ReadString());
        }, null);
    }

    public Task<bool> GetConnectionBannersAsync(CancellationToken token) =>
        CallBoolAsync("GetConnectionBanners", token);

    public Task<bool> SetConnectionBannersAsync(bool enabled, CancellationToken token) =>
        CallBoolAsync("SetConnectionBanners", token, enabled);

    public Task<bool> GetAutoReconnectAsync(CancellationToken token) =>
        CallBoolAsync("GetAutoReconnect", token);

    public Task<bool> SetAutoReconnectAsync(bool enabled, CancellationToken token) =>
        CallBoolAsync("SetAutoReconnect", token, enabled);

    public Task<bool> SetReconnectPausedAsync(bool paused, CancellationToken token) =>
        CallBoolAsync("SetReconnectPaused", token, paused);

    public async Task<bool> ClearMemoryAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("ClearMemory", cancellationToken);

    public async Task<bool> AnswerCallAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("AnswerCall", cancellationToken);

    public async Task<bool> RejectCallAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("RejectCall", cancellationToken);

    public async Task<bool> PlaceCallAsync(string number, CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "PlaceCall",
                signature: "s");
            writer.WriteString(number ?? string.Empty);
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadBool(),
            null);
    }

    public async Task<bool> SendSmsAsync(string recipient, string body, CancellationToken cancellationToken)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "SendSms",
                signature: "ss");
            writer.WriteString(recipient ?? string.Empty);
            writer.WriteString(body ?? string.Empty);
            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadBool(),
            null);
    }

    public async Task<bool> RequestConnectAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("RequestConnect", cancellationToken);

    public async Task<bool> AcceptConsentAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("AcceptConsent", cancellationToken);

    public async Task<bool> CancelEnrollmentAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("CancelEnrollment", cancellationToken);

    public async Task<bool> ConfirmDeviceAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("ConfirmDevice", cancellationToken);

    public async Task<bool> RejectDeviceAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("RejectDevice", cancellationToken);

    public async Task<bool> DisconnectAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("Disconnect", cancellationToken);

    public async Task<bool> ReconnectAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("Reconnect", cancellationToken);

    public async Task<bool> ForgetPhoneAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("ForgetPhone", cancellationToken);

    public async Task<bool> RefreshAuthorizationAsync(CancellationToken cancellationToken) =>
        await CallBoolAsync("RefreshAuthorization", cancellationToken);

    public ValueTask DisposeAsync()
    {
        _stateSubscription?.Dispose();
        _ownerSubscription?.Dispose();
        _callSubscription?.Dispose();
        _notificationSubscription?.Dispose();
        _messageSubscription?.Dispose();
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task<bool> CallBoolAsync(string member, CancellationToken cancellationToken, bool? argument = null)
    {
        await ConnectAsync(cancellationToken);
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: SessionDBusNames.Service,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: member,
                signature: argument is null ? null : "b");
            if (argument is { } value)
            {
                writer.WriteBool(value);
            }

            request = writer.CreateMessage();
        }

        return await _connection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadBool(),
            null);
    }
}
