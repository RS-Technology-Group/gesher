namespace Gesher.Core.Notifications;

public static class AncsCommands
{
    public const byte GetNotificationAttributes = 0x00;
    public const byte GetAppAttributes = 0x01;
    public const byte PerformNotificationAction = 0x02;
    public const byte AppAttributeDisplayName = 0;
    public const byte ActionIdPositive = 0x00;
    public const byte ActionIdNegative = 0x01;
    public const byte AttributeAppIdentifier = 0;
    public const byte AttributeTitle = 1;
    public const byte AttributeSubtitle = 2;
    public const byte AttributeMessage = 3;
    public const byte AttributeDate = 5;
    public const ushort DefaultMaxTitleLength = 64;
    public const ushort DefaultMaxMessageLength = 256;

    public static byte[] BuildGetNotificationAttributes(
        uint notificationUid,
        ushort maxTitleLength = DefaultMaxTitleLength,
        ushort maxMessageLength = DefaultMaxMessageLength)
    {
        byte[] uid = BitConverter.GetBytes(notificationUid);
        byte[] titleLen = BitConverter.GetBytes(maxTitleLength);
        byte[] messageLen = BitConverter.GetBytes(maxMessageLength);
        return
        [
            GetNotificationAttributes,
            uid[0], uid[1], uid[2], uid[3],
            AttributeDate,
            AttributeAppIdentifier,
            AttributeTitle, titleLen[0], titleLen[1],
            AttributeMessage, messageLen[0], messageLen[1]
        ];
    }

    public static byte[] BuildGetAppAttributes(string appIdentifier) =>
        [GetAppAttributes, .. System.Text.Encoding.UTF8.GetBytes(appIdentifier), 0, AppAttributeDisplayName];

    public static byte[] BuildPerformNotificationAction(uint notificationUid, byte actionId)
    {
        byte[] uid = BitConverter.GetBytes(notificationUid);
        return
        [
            PerformNotificationAction,
            uid[0], uid[1], uid[2], uid[3],
            actionId
        ];
    }
}
