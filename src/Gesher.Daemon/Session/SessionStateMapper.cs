using Gesher.Application.Authorization;
using Gesher.Application.Enrollment;
using Gesher.Application.Ports;
using Gesher.Application.Session;
using Gesher.Contracts.V1;
using Gesher.Core.Adapters;
using Gesher.Core.Authorization;
using Gesher.Application.Notifications;
using Gesher.Core.Contacts;
using Gesher.Core.Messages;

namespace Gesher.Daemon.Session;

public sealed class SessionStateMapper
{
    private readonly EnrollmentService _enrollment;
    private readonly PhoneSessionState _sessionState;
    private readonly ResourceAuthorizationService _authorization;
    private readonly ContactBook _contacts;
    private readonly MessageInbox _messages;
    private readonly AncsNotificationService _notifications;
    private readonly IAdapterClassReader _adapterClassReader;
    private AdapterClass _adapterClass = new(0);
    private bool _adapterClassLoaded;

    public SessionStateMapper(
        EnrollmentService enrollment,
        PhoneSessionState sessionState,
        ResourceAuthorizationService authorization,
        ContactBook contacts,
        MessageInbox messages,
        AncsNotificationService notifications,
        IAdapterClassReader adapterClassReader)
    {
        _enrollment = enrollment ?? throw new ArgumentNullException(nameof(enrollment));
        _sessionState = sessionState ?? throw new ArgumentNullException(nameof(sessionState));
        _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
        _contacts = contacts ?? throw new ArgumentNullException(nameof(contacts));
        _messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _adapterClassReader = adapterClassReader ?? throw new ArgumentNullException(nameof(adapterClassReader));
    }

    public async Task RefreshAdapterClassAsync(CancellationToken cancellationToken)
    {
        _adapterClass = await _adapterClassReader.ReadAsync(cancellationToken);
        _adapterClassLoaded = true;
    }

    public SessionStateDto Capture()
    {
        AdapterClass adapterClass = _adapterClassLoaded ? _adapterClass : new AdapterClass(0);
        return new SessionStateDto
        {
            EnrollmentState = _enrollment.State.ToString(),
            TemporaryAdapterName = _enrollment.TemporaryName?.Value,
            SessionCode = _enrollment.SessionCode?.Value,
            RegisteredDisplayName = _enrollment.Registration?.DisplayName,
            PendingDisplayName = _enrollment.PendingDisplayName,
            PhoneConnected = _sessionState.PhoneConnected,
            WindowSecondsRemaining = _enrollment.WindowSecondsRemaining ?? 0,
            AdapterClass = adapterClass.Value,
            AdapterClassIsComputer = adapterClass.IsComputer,
            ContactsAuthorization = _authorization.Get(ResourceKind.Contacts).ToString(),
            MessagesAuthorization = _authorization.Get(ResourceKind.Messages).ToString(),
            NotificationsAuthorization = _authorization.Get(ResourceKind.Notifications).ToString(),
            ContactCount = _contacts.Count,
            MessageCount = _messages.Count,
            NotificationCount = _notifications.Inbox.Count
        };
    }
}
