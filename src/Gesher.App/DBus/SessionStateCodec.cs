using Gesher.Contracts.V1;
using Tmds.DBus.Protocol;

namespace Gesher.App.DBus;

public static class SessionStateCodec
{
    public static SessionStateDto ReadState(ref Reader reader)
    {
        return new SessionStateDto
        {
            EnrollmentState = reader.ReadString(),
            TemporaryAdapterName = EmptyToNull(reader.ReadString()),
            SessionCode = EmptyToNull(reader.ReadString()),
            RegisteredDisplayName = EmptyToNull(reader.ReadString()),
            PendingDisplayName = EmptyToNull(reader.ReadString()),
            PhoneConnected = reader.ReadBool(),
            WindowSecondsRemaining = reader.ReadInt32(),
            AdapterClass = reader.ReadUInt32(),
            AdapterClassIsComputer = reader.ReadBool(),
            ContactsAuthorization = reader.ReadString(),
            MessagesAuthorization = reader.ReadString(),
            NotificationsAuthorization = reader.ReadString(),
            ContactCount = reader.ReadInt32(),
            MessageCount = reader.ReadInt32(),
            NotificationCount = reader.ReadInt32()
        };
    }

    public static CallStateDto ReadCallState(ref Reader reader)
    {
        return new CallStateDto
        {
            Phase = reader.ReadString(),
            RemoteLabel = reader.ReadString(),
            DisplayName = reader.ReadString(),
            AncsUid = reader.ReadUInt32(),
            UpdatedAt = DateTimeOffset.FromUnixTimeMilliseconds(reader.ReadInt64())
        };
    }

    public static NotificationDto ReadNotification(ref Reader reader)
    {
        return new NotificationDto
        {
            Uid = reader.ReadUInt32(),
            AppIdentifier = reader.ReadString(),
            AppDisplayName = reader.ReadString(),
            Title = reader.ReadString(),
            Message = reader.ReadString(),
            ReceivedAt = DateTimeOffset.FromUnixTimeMilliseconds(reader.ReadInt64())
        };
    }

    public static IReadOnlyList<NotificationDto> ReadNotifications(ref Reader reader)
    {
        ArrayEnd end = reader.ReadArrayStart(DBusType.Struct);
        List<NotificationDto> items = [];
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            items.Add(ReadNotification(ref reader));
        }

        return items;
    }

    public static MessageDto ReadMessage(ref Reader reader)
    {
        return new MessageDto
        {
            Handle = reader.ReadString(),
            SenderAddress = reader.ReadString(),
            DisplayName = reader.ReadString(),
            Body = reader.ReadString(),
            ReceivedAt = DateTimeOffset.FromUnixTimeMilliseconds(reader.ReadInt64()),
            IsGroupUnknown = reader.ReadBool()
        };
    }

    public static IReadOnlyList<MessageDto> ReadMessages(ref Reader reader)
    {
        ArrayEnd end = reader.ReadArrayStart(DBusType.Struct);
        List<MessageDto> items = [];
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            items.Add(ReadMessage(ref reader));
        }

        return items;
    }

    public static ContactDto ReadContact(ref Reader reader)
    {
        string displayName = reader.ReadString();
        ArrayEnd phonesEnd = reader.ReadArrayStart(DBusType.String);
        List<string> phones = [];
        while (reader.HasNext(phonesEnd))
        {
            phones.Add(reader.ReadString());
        }

        return new ContactDto
        {
            DisplayName = displayName,
            PhoneNumbers = phones
        };
    }

    public static IReadOnlyList<ContactDto> ReadContacts(ref Reader reader)
    {
        ArrayEnd end = reader.ReadArrayStart(DBusType.Struct);
        List<ContactDto> items = [];
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            items.Add(ReadContact(ref reader));
        }

        return items;
    }

    public static IReadOnlyList<NotificationAppDto> ReadNotificationApps(ref Reader reader)
    {
        ArrayEnd end = reader.ReadArrayStart(DBusType.Struct);
        List<NotificationAppDto> items = [];
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            items.Add(new NotificationAppDto
            {
                AppIdentifier = reader.ReadString(),
                DisplayName = reader.ReadString(),
                Blocked = reader.ReadBool()
            });
        }

        return items;
    }

    public static IReadOnlyList<AppPreferencesDto> ReadAppPreferences(ref Reader reader)
    {
        ArrayEnd end = reader.ReadArrayStart(DBusType.Struct);
        List<AppPreferencesDto> items = [];
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            items.Add(new AppPreferencesDto(
                reader.ReadString(),
                reader.ReadString(),
                reader.ReadString(),
                reader.ReadString(),
                reader.ReadString(),
                reader.ReadBool(),
                reader.ReadBool(),
                reader.ReadBool()));
        }

        return items;
    }

    private static string? EmptyToNull(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}
