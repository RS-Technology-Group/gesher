using Gesher.Core.Devices;
using Gesher.Core.Messages;

namespace Gesher.Core.Tests.Messages;

public sealed class BMessageParserTests
{
    [Fact]
    public void TryParse_ReadsSenderAndBody()
    {
        const string payload =
            """
            BEGIN:BMSG
            VERSION:1.0
            STATUS:UNREAD
            TYPE:SMS_GSM
            FOLDER:telecom/msg/inbox
            BEGIN:VCARD
            VERSION:3.0
            FN:Ada
            TEL:+15550101000
            END:VCARD
            BEGIN:BENV
            BEGIN:BBODY
            CHARSET:UTF-8
            LENGTH:5
            BEGIN:MSG
            hello
            END:MSG
            END:BBODY
            END:BENV
            END:BMSG
            """;

        IncomingMessage? message = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "1",
            payload,
            DateTimeOffset.Parse("2026-10-23T12:00:00Z"));

        Assert.NotNull(message);
        Assert.Equal("+15550101000", message.SenderAddress);
        Assert.Equal("hello", message.Body);
        Assert.False(message.IsGroupUnknown);
    }

    [Fact]
    public void TryParse_RejectsOversizedAndGarbage()
    {
        Assert.Null(BMessageParser.TryParse(DeviceId.FromBondKey("bond"), "1", "not-a-bmsg", DateTimeOffset.UtcNow));
        Assert.Null(BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "1",
            "BEGIN:BMSG\n" + new string('x', BMessageParser.MaxInputBytes),
            DateTimeOffset.UtcNow));
    }

    [Fact]
    public void TryParse_ReadsDatetimeGroupAndMultilineBody()
    {
        const string payload =
            """
            BEGIN:BMSG
            VERSION:1.0
            STATUS:READ
            TYPE:SMS_GSM
            FOLDER:telecom/msg/inbox
            BEGIN:VCARD
            VERSION:3.0
            FN:Ada
            TEL:+15550101000
            END:VCARD
            TYPE:GROUP
            X-IRMC-DATETIME:20261024T070500Z
            BEGIN:BBODY
            BEGIN:MSG
            line1
            line2
            END:MSG
            END:BBODY
            END:BMSG
            """;

        IncomingMessage? message = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "2",
            payload,
            DateTimeOffset.Parse("2026-10-23T12:00:00Z"));

        Assert.NotNull(message);
        Assert.Equal("line1\nline2", message.Body);
        Assert.True(message.IsGroupUnknown);
        Assert.Equal(7, message.ReceivedAt.UtcDateTime.Hour);
        Assert.Equal(5, message.ReceivedAt.UtcDateTime.Minute);
    }

    [Fact]
    public void TryParse_TruncatesHugeBody()
    {
        string body = new('B', MessageInbox.MaxBodyChars + 50);
        string payload =
            $"""
            BEGIN:BMSG
            BEGIN:VCARD
            TEL:+15550101000
            END:VCARD
            BEGIN:MSG
            {body}
            END:MSG
            END:BMSG
            """;

        IncomingMessage? message = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "3",
            payload,
            DateTimeOffset.UtcNow);

        Assert.NotNull(message);
        Assert.Equal(MessageInbox.MaxBodyChars, message.Body.Length);
    }

    [Fact]
    public void TryParse_UsesFallbackWhenDatetimeMissing_AndSkipsNoiseLines()
    {
        DateTimeOffset fallback = DateTimeOffset.Parse("2026-10-24T12:00:00Z");
        const string payload =
            """
            BEGIN:BMSG
            N:TYPE=INBOX
            FN:Ada
            LENGTH:3
            TYPE=MSG;STATUS=READ;FOLDER=telecom/msg/inbox
            BEGIN:VCARD
            TEL:not-a-number
            TEL:+15550101000
            END:VCARD
            DATETIME:bad
            BEGIN:MSG
            hi
            END:MSG
            END:BMSG
            """;

        IncomingMessage? message = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "4",
            payload,
            fallback);

        Assert.NotNull(message);
        Assert.Equal(fallback, message.ReceivedAt);
        Assert.Equal("hi", message.Body);
    }

    [Fact]
    public void TryParse_ReadsLocalDatetimeAndPartIdGroup()
    {
        const string payload =
            """
            BEGIN:BMSG
            BEGIN:VCARD
            TEL:+15550101000
            END:VCARD
            DATETIME:20261024T080102
            PARTID:1
            BEGIN:MSG
            ping
            END:MSG
            END:BMSG
            """;

        IncomingMessage? message = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "5",
            payload,
            DateTimeOffset.Parse("2026-10-23T12:00:00Z"));

        Assert.NotNull(message);
        Assert.True(message.IsGroupUnknown);
        Assert.Equal(8, message.ReceivedAt.UtcDateTime.Hour);
        Assert.Equal(1, message.ReceivedAt.UtcDateTime.Minute);
    }

    [Fact]
    public void TryParse_RejectsMissingSenderOrBody()
    {
        Assert.Null(BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "6",
            """
            BEGIN:BMSG
            BEGIN:MSG
            orphan
            END:MSG
            END:BMSG
            """,
            DateTimeOffset.UtcNow));

        Assert.Null(BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "7",
            """
            BEGIN:BMSG
            BEGIN:VCARD
            TEL:+15550101000
            END:VCARD
            END:BMSG
            """,
            DateTimeOffset.UtcNow));
    }

    [Fact]
    public void TryParse_AcceptsCrlfLowercaseBegin_AndExactSizeLimit()
    {
        string payload =
            "begin:bmsg\r\n" +
            "BEGIN:VCARD\r\n" +
            "TEL:+15550101000\r\n" +
            "END:VCARD\r\n" +
            "BEGIN:MSG\r\n" +
            "hi\r\n" +
            "END:MSG\r\n" +
            "END:BMSG\r\n";
        IncomingMessage? message = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "8",
            payload,
            DateTimeOffset.UtcNow);
        Assert.NotNull(message);
        Assert.Equal("hi", message.Body);

        string prefix = "BEGIN:BMSG\nBEGIN:VCARD\nTEL:+15550101000\nEND:VCARD\nBEGIN:MSG\nx\nEND:MSG\n";
        int pad = BMessageParser.MaxInputBytes - System.Text.Encoding.UTF8.GetByteCount(prefix);
        Assert.True(pad > 0);
        string exact = prefix + new string('a', pad);
        Assert.Equal(BMessageParser.MaxInputBytes, System.Text.Encoding.UTF8.GetByteCount(exact));
        Assert.NotNull(BMessageParser.TryParse(DeviceId.FromBondKey("bond"), "9", exact, DateTimeOffset.UtcNow));
        Assert.Null(BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "10",
            exact + "z",
            DateTimeOffset.UtcNow));
    }

    [Fact]
    public void TryParse_EmptyBody_LastMsgWins_DatetimeOnly_AndGroupWithoutPartId()
    {
        const string emptyBody =
            """
            BEGIN:BMSG
            BEGIN:VCARD
            TEL:+15550101000
            END:VCARD
            BEGIN:MSG

            END:MSG
            END:BMSG
            """;
        IncomingMessage? empty = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "11",
            emptyBody,
            DateTimeOffset.UtcNow);
        Assert.NotNull(empty);
        Assert.Equal(string.Empty, empty.Body);

        const string lastWins =
            """
            BEGIN:BMSG
            BEGIN:VCARD
            TEL:+15550101000
            END:VCARD
            BEGIN:MSG
            first
            END:MSG
            BEGIN:MSG
            second
            END:MSG
            END:BMSG
            """;
        IncomingMessage? last = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "12",
            lastWins,
            DateTimeOffset.UtcNow);
        Assert.NotNull(last);
        Assert.Equal("second", last.Body);

        const string datetimeOnly =
            """
            BEGIN:BMSG
            BEGIN:VCARD
            TEL:+15550101000
            END:VCARD
            DATETIME:20261024T091011Z
            BEGIN:MSG
            t
            END:MSG
            END:BMSG
            """;
        IncomingMessage? stamped = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "13",
            datetimeOnly,
            DateTimeOffset.Parse("2026-10-23T12:00:00Z"));
        Assert.NotNull(stamped);
        Assert.Equal(9, stamped.ReceivedAt.UtcDateTime.Hour);
        Assert.Equal(10, stamped.ReceivedAt.UtcDateTime.Minute);

        const string groupOnly =
            """
            BEGIN:BMSG
            BEGIN:VCARD
            TEL:+15550101000
            END:VCARD
            TYPE:GROUP
            BEGIN:MSG
            g
            END:MSG
            END:BMSG
            """;
        IncomingMessage? group = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "14",
            groupOnly,
            DateTimeOffset.UtcNow);
        Assert.NotNull(group);
        Assert.True(group.IsGroupUnknown);
    }

    [Fact]
    public void TryParse_ThrowsOnNullArgs()
    {
        Assert.Throws<ArgumentNullException>(() =>
            BMessageParser.TryParse(null!, "1", "BEGIN:BMSG", DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(() =>
            BMessageParser.TryParse(DeviceId.FromBondKey("bond"), " ", "BEGIN:BMSG", DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentNullException>(() =>
            BMessageParser.TryParse(DeviceId.FromBondKey("bond"), "1", null!, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void TryParse_SkipsInvalidTel_LowercaseGroup_AndUnreadStatusNoise()
    {
        const string payload =
            """
            BEGIN:BMSG
            TYPE=MSG;STATUS=UNREAD;FOLDER=telecom/msg/inbox
            BEGIN:VCARD
            TEL:
            TEL:+++
            TEL:+15550101000
            END:VCARD
            type:group
            FN:skip
            LENGTH:1
            BEGIN:MSG
            ok
            END:MSG
            END:BMSG
            """;
        IncomingMessage? message = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "15",
            payload,
            DateTimeOffset.UtcNow);
        Assert.NotNull(message);
        Assert.Equal("+15550101000", message.SenderAddress);
        Assert.Equal("ok", message.Body);
        Assert.True(message.IsGroupUnknown);
    }

    [Fact]
    public void TryParse_WhitespaceSenderRejected_AndTrimEndCrOnLines()
    {
        Assert.Null(BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "16",
            "BEGIN:BMSG\nBEGIN:VCARD\nTEL:   \nEND:VCARD\nBEGIN:MSG\nx\nEND:MSG\nEND:BMSG\n",
            DateTimeOffset.UtcNow));

        string crLines =
            "BEGIN:BMSG\r\nBEGIN:VCARD\r\nTEL:+15550101000\r\nEND:VCARD\r\n" +
            "BEGIN:MSG\r\nok\r\nEND:MSG\r\nEND:BMSG\r\n";
        IncomingMessage? message = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "17",
            crLines,
            DateTimeOffset.UtcNow);
        Assert.NotNull(message);
        Assert.Equal("ok", message.Body);
    }

    [Fact]
    public void TryParse_KeepsFirstTel_IgnoresTelepathy_AndExactMaxBody()
    {
        const string payload =
            """
            BEGIN:BMSG
            BEGIN:VCARD
            TEL:+15550101000
            TEL:+15550101999
            TELEPATHY:x
            END:VCARD
            BEGIN:MSG
            a
            b
            END:MSG
            END:BMSG
            """;
        IncomingMessage? message = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "18",
            payload,
            DateTimeOffset.UtcNow);
        Assert.NotNull(message);
        Assert.Equal("+15550101000", message.SenderAddress);
        Assert.Equal("a\nb", message.Body);
        Assert.False(message.Body.StartsWith('\n'));

        string exact = new('Z', MessageInbox.MaxBodyChars);
        string exactPayload =
            $"""
            BEGIN:BMSG
            BEGIN:VCARD
            TEL:+15550101000
            END:VCARD
            BEGIN:MSG
            {exact}
            END:MSG
            END:BMSG
            """;
        IncomingMessage? kept = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "19",
            exactPayload,
            DateTimeOffset.UtcNow);
        Assert.NotNull(kept);
        Assert.Equal(MessageInbox.MaxBodyChars, kept.Body.Length);
        Assert.Equal(exact, kept.Body);

        string over = exact + "Y";
        string overPayload =
            $"""
            BEGIN:BMSG
            BEGIN:VCARD
            TEL:+15550101000
            END:VCARD
            BEGIN:MSG
            {over}
            END:MSG
            END:BMSG
            """;
        IncomingMessage? cut = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "20",
            overPayload,
            DateTimeOffset.UtcNow);
        Assert.NotNull(cut);
        Assert.Equal(MessageInbox.MaxBodyChars, cut.Body.Length);
        Assert.Equal(exact, cut.Body);
    }

    [Fact]
    public void TryParse_NoiseHeadersDoNotBecomeBody_AndColonLessDatetimeIgnored()
    {
        DateTimeOffset fallback = DateTimeOffset.Parse("2026-10-24T15:00:00Z");
        const string payload =
            """
            BEGIN:BMSG
            N:TYPE=INBOX
            FN:Ada
            LENGTH:9
            TYPE=MSG;STATUS=READ;FOLDER=telecom/msg/inbox
            BEGIN:VCARD
            TEL:+15550101000
            END:VCARD
            DATETIME
            BEGIN:MSG
            kept
            END:MSG
            END:BMSG
            """;
        IncomingMessage? message = BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "21",
            payload,
            fallback);
        Assert.NotNull(message);
        Assert.Equal("kept", message.Body);
        Assert.Equal(fallback, message.ReceivedAt);
        Assert.False(message.IsGroupUnknown);
    }

    [Fact]
    public void TryParse_RequiresBeginBmsgMarker()
    {
        const string withoutMarker =
            """
            BEGIN:VCARD
            TEL:+15550101000
            END:VCARD
            BEGIN:MSG
            hi
            END:MSG
            """;
        Assert.Null(BMessageParser.TryParse(
            DeviceId.FromBondKey("bond"),
            "22",
            withoutMarker,
            DateTimeOffset.UtcNow));
    }
}
