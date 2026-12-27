using Gesher.Application.Notifications;
using Gesher.Application.Session;
using Gesher.Contracts.Text;
using Gesher.Contracts.V1;
using Gesher.Core.Calls;
using Gesher.Core.Messages;
using Gesher.Core.Notifications;
using Gesher.Daemon.Notifications;
using Gesher.Daemon.Session;
using Tmds.DBus.Protocol;

namespace Gesher.Daemon.DBus;

public sealed class GesherSessionDBusHost : IPathMethodHandler, IAsyncDisposable
{
    private const string StateSignature = "sssssbiubsssiii";
    private const string NotificationAppsSignature = "a(ssb)";

    private static readonly ReadOnlyMemory<byte> InterfaceXml =
        """
        <interface name="dev.gesher.Session1">
          <method name="GetState">
            <arg direction="out" type="s" name="enrollment_state"/>
            <arg direction="out" type="s" name="temporary_adapter_name"/>
            <arg direction="out" type="s" name="session_code"/>
            <arg direction="out" type="s" name="registered_display_name"/>
            <arg direction="out" type="s" name="pending_display_name"/>
            <arg direction="out" type="b" name="phone_connected"/>
            <arg direction="out" type="i" name="window_seconds_remaining"/>
            <arg direction="out" type="u" name="adapter_class"/>
            <arg direction="out" type="b" name="adapter_class_is_computer"/>
            <arg direction="out" type="s" name="contacts_authorization"/>
            <arg direction="out" type="s" name="messages_authorization"/>
            <arg direction="out" type="s" name="notifications_authorization"/>
            <arg direction="out" type="i" name="contact_count"/>
            <arg direction="out" type="i" name="message_count"/>
            <arg direction="out" type="i" name="notification_count"/>
          </method>
          <method name="RequestConnect">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="AcceptConsent">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="CancelEnrollment">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="ConfirmDevice">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="RejectDevice">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="Disconnect">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="Reconnect">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="ForgetPhone">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="RefreshAuthorization">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="GetContactCount">
            <arg direction="out" type="i" name="count"/>
          </method>
          <method name="GetContacts">
            <arg direction="out" type="a(sas)" name="contacts"/>
          </method>
          <method name="DismissNotification">
            <arg direction="in" type="u" name="uid"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="DeleteMessage">
            <arg direction="in" type="s" name="handle"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="MarkConversationRead">
            <arg direction="in" type="as" name="handles"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="GetMessageCount">
            <arg direction="out" type="i" name="count"/>
          </method>
          <method name="ResolveContactName">
            <arg direction="in" type="s" name="phone_number"/>
            <arg direction="out" type="s" name="display_name"/>
          </method>
          <method name="ResolveActivation">
            <arg direction="in" type="s" name="code"/>
            <arg direction="out" type="s" name="kind"/>
            <arg direction="out" type="s" name="key"/>
          </method>
          <method name="ClearMemory">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="GetCallState">
            <arg direction="out" type="s" name="phase"/>
            <arg direction="out" type="s" name="remote_label"/>
            <arg direction="out" type="s" name="display_name"/>
            <arg direction="out" type="u" name="ancs_uid"/>
            <arg direction="out" type="x" name="updated_at_unix_ms"/>
          </method>
          <method name="GetNotifications">
            <arg direction="out" type="a(ussssx)" name="notifications"/>
          </method>
          <method name="GetMessages">
            <arg direction="out" type="a(ssssxb)" name="messages"/>
          </method>
          <method name="GetDesktopBanners">
            <arg direction="out" type="b" name="apps"/>
            <arg direction="out" type="b" name="calls"/>
          </method>
          <method name="SetDesktopBanners">
            <arg direction="in" type="b" name="apps"/>
            <arg direction="in" type="b" name="calls"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="GetConnectionBanners">
            <arg direction="out" type="b" name="enabled"/>
          </method>
          <method name="SetConnectionBanners">
            <arg direction="in" type="b" name="enabled"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="GetAutoReconnect">
            <arg direction="out" type="b" name="enabled"/>
          </method>
          <method name="SetAutoReconnect">
            <arg direction="in" type="b" name="enabled"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="SetReconnectPaused">
            <arg direction="in" type="b" name="paused"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="GetNotificationApps">
            <arg direction="out" type="a(ssb)" name="apps"/>
          </method>
          <method name="GetAppPreferences">
            <arg direction="out" type="a(ssssbbb)" name="apps"/>
          </method>
          <method name="SetAppPreferences">
            <arg direction="in" type="s" name="app_identifier"/>
            <arg direction="in" type="s" name="display_name"/>
            <arg direction="in" type="b" name="show_banners"/>
            <arg direction="in" type="b" name="show_preview"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="ClearNotifications">
            <arg direction="in" type="au" name="uids"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="SetNotificationAppBlocked">
            <arg direction="in" type="s" name="app_identifier"/>
            <arg direction="in" type="b" name="blocked"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="AnswerCall">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="RejectCall">
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="PlaceCall">
            <arg direction="in" type="s" name="number"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <method name="SendSms">
            <arg direction="in" type="s" name="recipient"/>
            <arg direction="in" type="s" name="body"/>
            <arg direction="out" type="b" name="accepted"/>
          </method>
          <signal name="StateChanged">
            <arg type="s" name="enrollment_state"/>
            <arg type="s" name="temporary_adapter_name"/>
            <arg type="s" name="session_code"/>
            <arg type="s" name="registered_display_name"/>
            <arg type="s" name="pending_display_name"/>
            <arg type="b" name="phone_connected"/>
            <arg type="i" name="window_seconds_remaining"/>
            <arg type="u" name="adapter_class"/>
            <arg type="b" name="adapter_class_is_computer"/>
            <arg type="s" name="contacts_authorization"/>
            <arg type="s" name="messages_authorization"/>
            <arg type="s" name="notifications_authorization"/>
            <arg type="i" name="contact_count"/>
            <arg type="i" name="message_count"/>
            <arg type="i" name="notification_count"/>
          </signal>
          <signal name="NewMessage">
            <arg type="s" name="handle"/>
            <arg type="s" name="sender_address"/>
            <arg type="s" name="display_name"/>
            <arg type="s" name="body"/>
            <arg type="x" name="received_at_unix_ms"/>
            <arg type="b" name="is_group_unknown"/>
          </signal>
          <signal name="NewNotification">
            <arg type="u" name="uid"/>
            <arg type="s" name="app_identifier"/>
            <arg type="s" name="app_display_name"/>
            <arg type="s" name="title"/>
            <arg type="s" name="message"/>
            <arg type="x" name="received_at_unix_ms"/>
          </signal>
          <signal name="CallStateChanged">
            <arg type="s" name="phase"/>
            <arg type="s" name="remote_label"/>
            <arg type="s" name="display_name"/>
            <arg type="u" name="ancs_uid"/>
            <arg type="x" name="updated_at_unix_ms"/>
          </signal>
        </interface>
        """u8.ToArray();

    private const string CallStateSignature = "sssux";
    private const string NotificationItemSignature = "ussssx";
    private const string NotificationsSignature = "a(ussssx)";
    private const string MessageItemSignature = "ssssxb";
    private const string MessagesSignature = "a(ssssxb)";
    private const string ContactsSignature = "a(sas)";

    private readonly DBusConnection _connection;
    private readonly SessionController _controller;
    private readonly SessionStateMapper _mapper;
    private bool _started;

    private readonly FreedesktopNotificationPublisher? _banners;

    public GesherSessionDBusHost(
        SessionController controller, SessionStateMapper mapper, FreedesktopNotificationPublisher banners)
        : this(controller, mapper, DBusAddress.Session!, banners) { }

    internal GesherSessionDBusHost(
        SessionController controller,
        SessionStateMapper mapper,
        string address,
        FreedesktopNotificationPublisher? banners = null)
    {
        _banners = banners;
        _controller = controller ?? throw new ArgumentNullException(nameof(controller));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _connection = new DBusConnection(address);
    }

    public string Path => SessionDBusNames.Path;

    public bool HandlesChildPaths => false;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_started)
        {
            return;
        }

        await _connection.ConnectAsync();
        _connection.AddMethodHandler(this);
        bool acquired = await _connection.TryRequestNameAsync(
            SessionDBusNames.Service,
            RequestNameOptions.Default);
        if (!acquired)
        {
            throw new InvalidOperationException($"Failed to acquire D-Bus name {SessionDBusNames.Service}.");
        }

        _controller.SessionState.Changed += EmitStateChanged;
        _controller.Enrollment.Changed += EmitStateChanged;
        _controller.Authorization.Changed += EmitStateChanged;
        _controller.Contacts.Changed += EmitStateChanged;
        _controller.Messages.Changed += EmitStateChanged;
        _controller.Messages.MessageAdded += EmitNewMessage;
        _controller.Notifications.Changed += EmitStateChanged;
        _controller.Notifications.NotificationAdded += EmitNewNotification;
        _controller.Calls.CallChanged += EmitCallStateChanged;
        _started = true;
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        if (context.IsDBusIntrospectRequest)
        {
            context.ReplyIntrospectXml([InterfaceXml]);
            return ValueTask.CompletedTask;
        }

        Message request = context.Request;
        if (!string.Equals(request.InterfaceAsString, SessionDBusNames.Interface, StringComparison.Ordinal))
        {
            context.ReplyUnknownMethodError();
            return ValueTask.CompletedTask;
        }

        string? member = request.MemberAsString;
        string? signature = request.SignatureAsString ?? string.Empty;
        if (!IsAllowedSignature(member, signature))
        {
            context.ReplyUnknownMethodError();
            return ValueTask.CompletedTask;
        }

        context.DisposesAsynchronously = true;
        _ = HandleAsync(context, member);
        return ValueTask.CompletedTask;
    }

    private static bool IsAllowedSignature(string? member, string signature) =>
        member switch
        {
            "ResolveContactName" or "DeleteMessage" or "PlaceCall" or "ResolveActivation" => signature == "s",
            "SendSms" => signature == "ss",
            "DismissNotification" => signature == "u",
            "MarkConversationRead" => signature == "as",
            "SetDesktopBanners" => signature == "bb",
            "SetConnectionBanners" or "SetAutoReconnect" or "SetReconnectPaused" => signature == "b",
            "SetNotificationAppBlocked" => signature == "sb",
            "SetAppPreferences" => signature == "ssbb",
            "ClearNotifications" => signature == "au",
            "GetState" or "RequestConnect" or "AcceptConsent" or "CancelEnrollment"
                or "ConfirmDevice" or "RejectDevice" or "Disconnect" or "Reconnect"
                or "ForgetPhone" or "RefreshAuthorization" or "GetContactCount"
                or "GetContacts" or "GetMessageCount" or "ClearMemory" or "GetCallState"
                or "GetNotifications" or "GetMessages" or "GetNotificationApps" or "GetAppPreferences" or "GetDesktopBanners"
                or "GetConnectionBanners" or "GetAutoReconnect"
                or "AnswerCall" or "RejectCall" => signature.Length == 0,
            _ => false
        };

    public ValueTask DisposeAsync()
    {
        if (_started)
        {
            _controller.SessionState.Changed -= EmitStateChanged;
            _controller.Enrollment.Changed -= EmitStateChanged;
            _controller.Authorization.Changed -= EmitStateChanged;
            _controller.Contacts.Changed -= EmitStateChanged;
            _controller.Messages.Changed -= EmitStateChanged;
            _controller.Messages.MessageAdded -= EmitNewMessage;
            _controller.Notifications.Changed -= EmitStateChanged;
            _controller.Notifications.NotificationAdded -= EmitNewNotification;
            _controller.Calls.CallChanged -= EmitCallStateChanged;
        }

        _connection.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task HandleAsync(MethodContext context, string? member)
    {
        using (context)
        {
            try
            {
                switch (member)
                {
                    case "GetState":
                        await _mapper.RefreshAdapterClassAsync(context.RequestAborted);
                        ReplyState(context, _mapper.Capture());
                        break;
                    case "RequestConnect":
                        ReplyBool(context, await _controller.RequestConnectAsync(context.RequestAborted));
                        break;
                    case "AcceptConsent":
                        ReplyBool(context, await _controller.AcceptConsentAsync(context.RequestAborted));
                        break;
                    case "CancelEnrollment":
                        ReplyBool(context, await _controller.CancelEnrollmentAsync(context.RequestAborted));
                        break;
                    case "ConfirmDevice":
                        ReplyBool(context, await _controller.ConfirmDeviceAsync(context.RequestAborted));
                        break;
                    case "RejectDevice":
                        ReplyBool(context, await _controller.RejectDeviceAsync(context.RequestAborted));
                        break;
                    case "Disconnect":
                        ReplyBool(context, await _controller.DisconnectAsync(context.RequestAborted));
                        EmitStateChanged();
                        break;
                    case "Reconnect":
                        ReplyBool(context, await _controller.ReconnectAsync(context.RequestAborted));
                        EmitStateChanged();
                        break;
                    case "ForgetPhone":
                        ReplyBool(context, await _controller.ForgetPhoneAsync(context.RequestAborted));
                        break;
                    case "RefreshAuthorization":
                        await _controller.RefreshAuthorizationAsync(context.RequestAborted);
                        ReplyBool(context, true);
                        break;
                    case "GetContactCount":
                        ReplyInt32(context, _controller.ContactCount);
                        break;
                    case "GetContacts":
                        ReplyContacts(context, CaptureContacts());
                        break;
                    case "DismissNotification":
                    {
                        uint uid = context.Request.GetBodyReader().ReadUInt32();
                        ReplyBool(context, await _controller.DismissNotificationAsync(uid, context.RequestAborted));
                        EmitStateChanged();
                        break;
                    }
                    case "DeleteMessage":
                    {
                        string handle = context.Request.GetBodyReader().ReadString();
                        ReplyBool(context, await _controller.DeleteMessageAsync(handle, context.RequestAborted));
                        EmitStateChanged();
                        break;
                    }
                    case "MarkConversationRead":
                    {
                        Reader body = context.Request.GetBodyReader();
                        ArrayEnd end = body.ReadArrayStart(DBusType.String);
                        List<string> handles = [];
                        while (body.HasNext(end))
                        {
                            handles.Add(body.ReadString());
                        }

                        await _controller.MarkConversationReadAsync(handles, context.RequestAborted);
                        ReplyBool(context, true);
                        EmitStateChanged();
                        break;
                    }
                    case "GetMessageCount":
                        ReplyInt32(context, _controller.MessageCount);
                        break;
                    case "ResolveContactName":
                    {
                        string phoneNumber = context.Request.GetBodyReader().ReadString();
                        ReplyString(context, _controller.ResolveContactName(phoneNumber) ?? string.Empty);
                        break;
                    }
                    case "ResolveActivation":
                    {
                        string code = context.Request.GetBodyReader().ReadString();
                        (string kind, string key) = _banners is null
                            ? (AppActivation.None, string.Empty)
                            : await _banners.ResolveActivationAsync(code);
                        using MessageWriter writer = context.CreateReplyWriter("ss");
                        writer.WriteString(kind);
                        writer.WriteString(key);
                        context.Reply(writer.CreateMessage());
                        break;
                    }
                    case "ClearMemory":
                        _controller.ClearMemory();
                        ReplyBool(context, true);
                        EmitStateChanged();
                        break;
                    case "GetCallState":
                        ReplyCallState(context, _controller.CurrentCall);
                        break;
                    case "GetNotifications":
                        ReplyNotifications(context, CaptureNotifications());
                        break;
                    case "GetMessages":
                        ReplyMessages(context, CaptureMessages());
                        break;
                    case "GetDesktopBanners":
                    {
                        var banners = _controller.Notifications.Apps.Banners;
                        using MessageWriter writer = context.CreateReplyWriter("bb");
                        writer.WriteBool(banners.Apps);
                        writer.WriteBool(banners.Calls);
                        context.Reply(writer.CreateMessage());
                        break;
                    }
                    case "SetDesktopBanners":
                    {
                        Reader body = context.Request.GetBodyReader();
                        await _controller.SetDesktopBannersAsync(body.ReadBool(), body.ReadBool(), context.RequestAborted);
                        ReplyBool(context, true);
                        break;
                    }
                    case "GetConnectionBanners":
                        ReplyBool(context, _controller.Notifications.Apps.Banners.Connections);
                        break;
                    case "SetConnectionBanners":
                        await _controller.SetConnectionBannersAsync(
                            context.Request.GetBodyReader().ReadBool(), context.RequestAborted);
                        ReplyBool(context, true);
                        break;
                    case "GetAutoReconnect":
                        ReplyBool(context, _controller.AutoReconnectEnabled);
                        break;
                    case "SetAutoReconnect":
                    {
                        bool enabled = context.Request.GetBodyReader().ReadBool();
                        ReplyBool(
                            context,
                            await _controller.SetAutoReconnectAsync(enabled, context.RequestAborted));
                        break;
                    }
                    case "SetReconnectPaused":
                        await _controller.SetReconnectPausedAsync(context.Request.GetBodyReader().ReadBool());
                        ReplyBool(context, true);
                        break;
                    case "GetNotificationApps":
                        ReplyNotificationApps(context, _controller.ListNotificationApps());
                        break;
                    case "GetAppPreferences":
                        ReplyAppPreferences(context, _controller.ListNotificationAppSettings());
                        break;
                    case "SetAppPreferences":
                    {
                        Reader body = context.Request.GetBodyReader();
                        string appId = body.ReadString();
                        string name = PlainText.Sanitize(body.ReadString());
                        AppPreferences preferences = new(
                            name.Length == 0 ? null : name,
                            body.ReadBool(),
                            body.ReadBool());
                        ReplyBool(context, await _controller.SetNotificationAppPreferencesAsync(
                            appId, preferences, context.RequestAborted));
                        break;
                    }
                    case "ClearNotifications":
                        await _controller.ClearNotificationsAsync(
                            context.Request.GetBodyReader().ReadArrayOfUInt32(), context.RequestAborted);
                        ReplyBool(context, true);
                        EmitStateChanged();
                        break;
                    case "SetNotificationAppBlocked":
                    {
                        Reader body = context.Request.GetBodyReader();
                        string appId = body.ReadString();
                        bool blocked = body.ReadBool();
                        ReplyBool(
                            context,
                            await _controller.SetNotificationAppBlockedAsync(
                                appId,
                                blocked,
                                context.RequestAborted));
                        break;
                    }
                    case "AnswerCall":
                        ReplyBool(context, await _controller.AnswerCallAsync(context.RequestAborted));
                        break;
                    case "RejectCall":
                        ReplyBool(context, await _controller.RejectCallAsync(context.RequestAborted));
                        break;
                    case "PlaceCall":
                    {
                        string number = context.Request.GetBodyReader().ReadString();
                        ReplyBool(
                            context,
                            await _controller.PlaceCallAsync(number, context.RequestAborted));
                        break;
                    }
                    case "SendSms":
                    {
                        Reader body = context.Request.GetBodyReader();
                        string recipient = body.ReadString();
                        string text = body.ReadString();
                        ReplyBool(
                            context,
                            await _controller.SendSmsAsync(recipient, text, context.RequestAborted));
                        break;
                    }
                    default:
                        context.ReplyUnknownMethodError();
                        break;
                }
            }
            catch (Exception ex)
            {
                context.HandleException(ex, false);
            }
        }
    }

    private void EmitStateChanged()
    {
        SessionStateDto state = _mapper.Capture();
        MessageWriter writer = _connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(
                destination: null,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "StateChanged",
                signature: StateSignature);
            WriteState(ref writer, state);
            _ = _connection.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private void EmitNewMessage(IncomingMessage message)
    {
        MessageDto dto = ToMessageDto(message);
        MessageWriter writer = _connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(
                destination: null,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "NewMessage",
                signature: MessageItemSignature);
            WriteMessage(ref writer, dto);
            _ = _connection.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private void EmitNewNotification(AncsNotification notification)
    {
        NotificationDto dto = ToDto(notification);
        MessageWriter writer = _connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(
                destination: null,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "NewNotification",
                signature: NotificationItemSignature);
            WriteNotification(ref writer, dto);
            _ = _connection.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private IReadOnlyList<NotificationDto> CaptureNotifications()
    {
        AncsNotification[] snapshot = _controller.Notifications.Inbox.Snapshot
            .OrderByDescending(n => n.ReceivedAt)
            .ThenByDescending(n => n.Uid)
            .ToArray();
        NotificationDto[] items = new NotificationDto[snapshot.Length];
        for (int i = 0; i < snapshot.Length; i++)
        {
            items[i] = ToDto(snapshot[i]);
        }

        return items;
    }

    private IReadOnlyList<MessageDto> CaptureMessages()
    {
        IncomingMessage[] snapshot = _controller.Messages.Inbox.Snapshot
            .OrderByDescending(m => m.ReceivedAt)
            .ThenByDescending(m => m.Handle, StringComparer.Ordinal)
            .ToArray();
        MessageDto[] items = new MessageDto[snapshot.Length];
        for (int i = 0; i < snapshot.Length; i++)
        {
            items[i] = ToMessageDto(snapshot[i]);
        }

        return items;
    }

    private IReadOnlyList<ContactDto> CaptureContacts()
    {
        return _controller.ContactsSnapshot
            .OrderBy(c => c.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .Select(c => new ContactDto
            {
                DisplayName = c.DisplayName,
                PhoneNumbers = c.PhoneNumbers
            })
            .ToArray();
    }

    private NotificationDto ToDto(AncsNotification notification) =>
        new()
        {
            Uid = notification.Uid,
            AppIdentifier = notification.AppIdentifier,
            AppDisplayName = _controller.Notifications.ResolveAppDisplayName(notification.AppIdentifier),
            Title = notification.Title,
            Message = notification.Message,
            ReceivedAt = notification.ReceivedAt
        };

    private MessageDto ToMessageDto(IncomingMessage message)
    {
        string resolved = _controller.ResolveContactName(message.SenderAddress) ?? string.Empty;
        string displayName = string.IsNullOrWhiteSpace(resolved) ? message.SenderAddress : resolved;
        return new MessageDto
        {
            Handle = message.Handle,
            SenderAddress = message.SenderAddress,
            DisplayName = displayName,
            Body = message.Body,
            ReceivedAt = message.ReceivedAt,
            IsGroupUnknown = message.IsGroupUnknown
        };
    }

    private void EmitCallStateChanged(PhoneCall call)
    {
        MessageWriter writer = _connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(
                destination: null,
                path: SessionDBusNames.Path,
                @interface: SessionDBusNames.Interface,
                member: "CallStateChanged",
                signature: CallStateSignature);
            WriteCallState(ref writer, call);
            _ = _connection.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static void ReplyState(MethodContext context, SessionStateDto state)
    {
        MessageWriter writer = context.CreateReplyWriter(StateSignature);
        try
        {
            WriteState(ref writer, state);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static void ReplyBool(MethodContext context, bool value)
    {
        using MessageWriter writer = context.CreateReplyWriter("b");
        writer.WriteBool(value);
        context.Reply(writer.CreateMessage());
    }

    private static void ReplyInt32(MethodContext context, int value)
    {
        using MessageWriter writer = context.CreateReplyWriter("i");
        writer.WriteInt32(value);
        context.Reply(writer.CreateMessage());
    }

    private static void ReplyString(MethodContext context, string value)
    {
        using MessageWriter writer = context.CreateReplyWriter("s");
        writer.WriteString(value);
        context.Reply(writer.CreateMessage());
    }

    private static void ReplyCallState(MethodContext context, PhoneCall call)
    {
        MessageWriter writer = context.CreateReplyWriter(CallStateSignature);
        try
        {
            WriteCallState(ref writer, call);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static void ReplyNotifications(MethodContext context, IReadOnlyList<NotificationDto> items)
    {
        MessageWriter writer = context.CreateReplyWriter(NotificationsSignature);
        try
        {
            ArrayStart array = writer.WriteArrayStart(DBusType.Struct);
            foreach (NotificationDto item in items)
            {
                writer.WriteStructureStart();
                WriteNotification(ref writer, item);
            }

            writer.WriteArrayEnd(array);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static void ReplyMessages(MethodContext context, IReadOnlyList<MessageDto> items)
    {
        MessageWriter writer = context.CreateReplyWriter(MessagesSignature);
        try
        {
            ArrayStart array = writer.WriteArrayStart(DBusType.Struct);
            foreach (MessageDto item in items)
            {
                writer.WriteStructureStart();
                WriteMessage(ref writer, item);
            }

            writer.WriteArrayEnd(array);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static void ReplyContacts(MethodContext context, IReadOnlyList<ContactDto> items)
    {
        MessageWriter writer = context.CreateReplyWriter(ContactsSignature);
        try
        {
            ArrayStart array = writer.WriteArrayStart(DBusType.Struct);
            foreach (ContactDto item in items)
            {
                writer.WriteStructureStart();
                writer.WriteString(item.DisplayName ?? string.Empty);
                ArrayStart phones = writer.WriteArrayStart(DBusType.String);
                foreach (string number in item.PhoneNumbers)
                {
                    writer.WriteString(number ?? string.Empty);
                }

                writer.WriteArrayEnd(phones);
            }

            writer.WriteArrayEnd(array);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private void ReplyAppPreferences(MethodContext context, IReadOnlyList<NotificationAppSettings> items)
    {
        MessageWriter writer = context.CreateReplyWriter("a(ssssbbb)");
        try
        {
            ArrayStart array = writer.WriteArrayStart(DBusType.Struct);
            foreach (NotificationAppSettings item in items)
            {
                writer.WriteStructureStart();
                writer.WriteString(item.AppIdentifier);
                writer.WriteString(item.DisplayName);
                writer.WriteString(item.Preferences.Name ?? string.Empty);
                writer.WriteString(_banners?.ResolveIcon(item.AppIdentifier) ?? AppIcons.Fallback);
                writer.WriteBool(item.Muted);
                writer.WriteBool(item.Preferences.ShowBanners);
                writer.WriteBool(item.Preferences.ShowPreview);
            }

            writer.WriteArrayEnd(array);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static void ReplyNotificationApps(
        MethodContext context,
        IReadOnlyList<NotificationAppEntry> items)
    {
        MessageWriter writer = context.CreateReplyWriter(NotificationAppsSignature);
        try
        {
            ArrayStart array = writer.WriteArrayStart(DBusType.Struct);
            foreach (NotificationAppEntry item in items)
            {
                writer.WriteStructureStart();
                writer.WriteString(item.AppIdentifier ?? string.Empty);
                writer.WriteString(item.DisplayName ?? string.Empty);
                writer.WriteBool(item.Blocked);
            }

            writer.WriteArrayEnd(array);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static void WriteCallState(ref MessageWriter writer, PhoneCall call)
    {
        writer.WriteString(call.Phase.ToString());
        writer.WriteString(call.RemoteLabel);
        writer.WriteString(call.DisplayName);
        writer.WriteUInt32(call.AncsUid ?? 0);
        writer.WriteInt64(call.UpdatedAt.ToUnixTimeMilliseconds());
    }

    private static void WriteNotification(ref MessageWriter writer, NotificationDto item)
    {
        writer.WriteUInt32(item.Uid);
        writer.WriteString(item.AppIdentifier ?? string.Empty);
        writer.WriteString(item.AppDisplayName ?? string.Empty);
        writer.WriteString(item.Title ?? string.Empty);
        writer.WriteString(item.Message ?? string.Empty);
        writer.WriteInt64(item.ReceivedAt.ToUnixTimeMilliseconds());
    }

    private static void WriteMessage(ref MessageWriter writer, MessageDto item)
    {
        writer.WriteString(item.Handle ?? string.Empty);
        writer.WriteString(item.SenderAddress ?? string.Empty);
        writer.WriteString(item.DisplayName ?? string.Empty);
        writer.WriteString(item.Body ?? string.Empty);
        writer.WriteInt64(item.ReceivedAt.ToUnixTimeMilliseconds());
        writer.WriteBool(item.IsGroupUnknown);
    }

    private static void WriteState(ref MessageWriter writer, SessionStateDto state)
    {
        writer.WriteString(state.EnrollmentState ?? string.Empty);
        writer.WriteString(state.TemporaryAdapterName ?? string.Empty);
        writer.WriteString(state.SessionCode ?? string.Empty);
        writer.WriteString(state.RegisteredDisplayName ?? string.Empty);
        writer.WriteString(state.PendingDisplayName ?? string.Empty);
        writer.WriteBool(state.PhoneConnected);
        writer.WriteInt32(state.WindowSecondsRemaining);
        writer.WriteUInt32(state.AdapterClass);
        writer.WriteBool(state.AdapterClassIsComputer);
        writer.WriteString(state.ContactsAuthorization ?? string.Empty);
        writer.WriteString(state.MessagesAuthorization ?? string.Empty);
        writer.WriteString(state.NotificationsAuthorization ?? string.Empty);
        writer.WriteInt32(state.ContactCount);
        writer.WriteInt32(state.MessageCount);
        writer.WriteInt32(state.NotificationCount);
    }
}
