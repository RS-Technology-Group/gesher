using System.Text;
using Gesher.Core.Notifications;

namespace Gesher.Core.Tests.Notifications;

public sealed class AncsEventParserTests
{
    [Fact]
    public void TryParseNotificationSource_ReadsFields()
    {
        byte[] payload =
        [
            AncsEventParser.EventAdded,
            0x00,
            0x04,
            0x01,
            0x78, 0x56, 0x34, 0x12
        ];

        Assert.True(AncsEventParser.TryParseNotificationSource(
            payload,
            out byte eventId,
            out _,
            out byte categoryId,
            out byte categoryCount,
            out uint uid));
        Assert.Equal(AncsEventParser.EventAdded, eventId);
        Assert.Equal(4, categoryId);
        Assert.Equal(1, categoryCount);
        Assert.Equal(0x12345678u, uid);
    }

    [Fact]
    public void TryParseAttributeResponse_ReadsAppTitleMessage()
    {
        using MemoryStream stream = new();
        stream.WriteByte(0);
        stream.Write(BitConverter.GetBytes(0x11u));
        WriteAttr(stream, 0, "com.apple.MobileSMS");
        WriteAttr(stream, 1, "Ada");
        WriteAttr(stream, 3, "ping");

        Assert.True(AncsEventParser.TryParseAttributeResponse(
            stream.ToArray(),
            out uint uid,
            out string app,
            out string title,
            out string message,
            out DateTimeOffset? occurredAt,
            out byte seen,
            out bool truncated));
        Assert.Equal(0x11u, uid);
        Assert.Equal("com.apple.MobileSMS", app);
        Assert.Equal("Ada", title);
        Assert.Equal("ping", message);
        Assert.Null(occurredAt);
        Assert.False(truncated);
        Assert.False(AncsEventParser.IsAttributeSetComplete(seen));
        Assert.Equal(
            AncsEventParser.SeenApp | AncsEventParser.SeenTitle | AncsEventParser.SeenMessage,
            seen);
    }

    [Fact]
    public void TryParseAttributeResponse_CompleteWhenDatePresent()
    {
        using MemoryStream stream = new();
        stream.WriteByte(0);
        stream.Write(BitConverter.GetBytes(0x22u));
        WriteAttr(stream, 5, "20261024T070500");
        WriteAttr(stream, 0, "com.apple.MobileSMS");
        WriteAttr(stream, 1, "Ada");
        WriteAttr(stream, 3, "ping");

        Assert.True(AncsEventParser.TryParseAttributeResponse(
            stream.ToArray(),
            out _,
            out _,
            out _,
            out _,
            out DateTimeOffset? occurredAt,
            out byte seen,
            out bool truncated));
        Assert.False(truncated);
        Assert.True(AncsEventParser.IsAttributeSetComplete(seen));
        Assert.NotNull(occurredAt);
        Assert.Equal(7, occurredAt.Value.Hour);
        Assert.Equal(5, occurredAt.Value.Minute);
    }

    [Fact]
    public void TryParseAttributeResponse_TruncatedMidAttribute()
    {
        using MemoryStream stream = new();
        stream.WriteByte(0);
        stream.Write(BitConverter.GetBytes(0x33u));
        WriteAttr(stream, 0, "com.apple.MobileSMS");
        stream.WriteByte(3);
        stream.Write(BitConverter.GetBytes((ushort)20));
        stream.Write(Encoding.UTF8.GetBytes("partial"));

        Assert.True(AncsEventParser.TryParseAttributeResponse(
            stream.ToArray(),
            out _,
            out string app,
            out _,
            out _,
            out _,
            out _,
            out bool truncated));
        Assert.Equal("com.apple.MobileSMS", app);
        Assert.True(truncated);
    }

    [Fact]
    public void TryParseAncsDate_ParsesAppleFormat()
    {
        Assert.True(AncsEventParser.TryParseAncsDate("20261024T071230", out DateTimeOffset at));
        Assert.Equal(2026, at.Year);
        Assert.Equal(10, at.Month);
        Assert.Equal(24, at.Day);
        Assert.Equal(7, at.Hour);
        Assert.Equal(12, at.Minute);
        Assert.Equal(30, at.Second);
    }

    [Fact]
    public void TryParseAncsDate_HandlesUtcSuffixAndInvalid()
    {
        Assert.True(AncsEventParser.TryParseAncsDate("20261024T111500Z", out DateTimeOffset utc));
        Assert.Equal(TimeSpan.Zero, utc.Offset);
        Assert.Equal(11, utc.UtcDateTime.Hour);
        Assert.False(AncsEventParser.TryParseAncsDate(" ", out _));
        Assert.False(AncsEventParser.TryParseAncsDate("not-a-date", out _));
    }

    [Fact]
    public void TryParseNotificationSource_RejectsInvalid()
    {
        Assert.False(AncsEventParser.TryParseNotificationSource([], out _, out _, out _, out _, out _));
        Assert.False(AncsEventParser.TryParseNotificationSource(
            [9, 0, 0, 0, 1, 0, 0, 0],
            out _,
            out _,
            out _,
            out _,
            out _));
        Assert.False(AncsEventParser.TryParseNotificationSource(
            new byte[AncsEventParser.MaxPayloadBytes + 1],
            out _,
            out _,
            out _,
            out _,
            out _));
        Assert.True(AncsEventParser.TryParseNotificationSource(
            [AncsEventParser.EventRemoved, 1, 2, 3, 4, 5, 6, 7],
            out byte removed,
            out byte flags,
            out byte cat,
            out byte count,
            out uint uid));
        Assert.Equal(AncsEventParser.EventRemoved, removed);
        Assert.Equal(1, flags);
        Assert.Equal(2, cat);
        Assert.Equal(3, count);
        Assert.Equal(BitConverter.ToUInt32([4, 5, 6, 7]), uid);
    }

    [Fact]
    public void TryParseAncsDate_AcceptsLowercaseZ()
    {
        Assert.True(AncsEventParser.TryParseAncsDate("20261024T111500z", out DateTimeOffset utc));
        Assert.Equal(TimeSpan.Zero, utc.Offset);
        Assert.Equal(11, utc.UtcDateTime.Hour);
    }

    [Fact]
    public void TryParseAttributeResponse_RejectsOversized_AndEmptyAttrsOk()
    {
        Assert.False(AncsEventParser.TryParseAttributeResponse(
            new byte[AncsEventParser.MaxPayloadBytes + 1],
            out _,
            out _,
            out _,
            out _,
            out _,
            out _,
            out _));
        Assert.True(AncsEventParser.TryParseAttributeResponse(
            [0, 1, 0, 0, 0],
            out uint uid,
            out _,
            out _,
            out _,
            out _,
            out byte seen,
            out bool truncated));
        Assert.Equal(1u, uid);
        Assert.Equal(0, seen);
        Assert.False(truncated);
    }

    [Fact]
    public void TryParseAttributeResponse_RejectsBadCommandAndTruncatesLongValues()
    {
        Assert.False(AncsEventParser.TryParseAttributeResponse(
            [1, 0, 0, 0, 0],
            out _,
            out _,
            out _,
            out _,
            out _,
            out _,
            out _));

        using MemoryStream stream = new();
        stream.WriteByte(0);
        stream.Write(BitConverter.GetBytes(0x44u));
        WriteAttr(stream, 5, "20261024T010203");
        WriteAttr(stream, 0, "app");
        WriteAttr(stream, 1, new string('T', 300));
        WriteAttr(stream, 3, new string('M', 1200));

        Assert.True(AncsEventParser.TryParseAttributeResponse(
            stream.ToArray(),
            out _,
            out _,
            out string title,
            out string message,
            out _,
            out byte seen,
            out bool truncated));
        Assert.False(truncated);
        Assert.True(AncsEventParser.IsAttributeSetComplete(seen));
        Assert.Equal(256, title.Length);
        Assert.Equal(1000, message.Length);
    }

    private static void WriteAttr(Stream stream, byte id, string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value);
        stream.WriteByte(id);
        stream.Write(BitConverter.GetBytes((ushort)bytes.Length));
        stream.Write(bytes);
    }
}
