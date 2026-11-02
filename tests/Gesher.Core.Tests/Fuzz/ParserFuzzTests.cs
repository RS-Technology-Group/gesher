using Gesher.Core.Contacts;
using Gesher.Core.Devices;
using Gesher.Core.Messages;
using Gesher.Core.Notifications;

namespace Gesher.Core.Tests.Fuzz;

public sealed class ParserFuzzTests
{
    private const int Iterations = 400;

    [Fact]
    public void AncsNotificationSource_NeverThrows_OnRandomPayloads()
    {
        Random random = new(24_10_2026);
        for (int i = 0; i < Iterations; i++)
        {
            byte[] payload = RandomBytes(random, maxLength: AncsEventParser.MaxPayloadBytes + 64);
            _ = AncsEventParser.TryParseNotificationSource(
                payload,
                out _,
                out _,
                out _,
                out _,
                out _);
        }
    }

    [Fact]
    public void AncsAttributeResponse_NeverThrows_OnRandomPayloads()
    {
        Random random = new(24_10_2027);
        for (int i = 0; i < Iterations; i++)
        {
            byte[] payload = RandomBytes(random, maxLength: AncsEventParser.MaxPayloadBytes + 64);
            _ = AncsEventParser.TryParseAttributeResponse(
                payload,
                out _,
                out _,
                out _,
                out _,
                out _,
                out _,
                out _);
        }
    }

    [Fact]
    public void VCardParser_NeverThrowsUnexpected_OnRandomText()
    {
        Random random = new(24_10_2028);
        for (int i = 0; i < Iterations; i++)
        {
            string input = RandomText(random, maxChars: 8_192);
            try
            {
                _ = VCardParser.Parse(input);
            }
            catch (ArgumentException)
            {
            }
        }
    }

    [Fact]
    public void BMessageParser_NeverThrows_OnRandomText()
    {
        Random random = new(24_10_2029);
        DeviceId deviceId = DeviceId.FromBondKey("02:00:00:00:00:01");
        DateTimeOffset now = DateTimeOffset.Parse("2026-10-24T12:00:00Z");
        for (int i = 0; i < Iterations; i++)
        {
            string input = RandomText(random, maxChars: 4_096);
            _ = BMessageParser.TryParse(deviceId, $"h{i}", input, now);
        }
    }

    [Fact]
    public void AncsAndBMessage_RejectOversizedPayloads()
    {
        byte[] hugeAncs = new byte[AncsEventParser.MaxPayloadBytes + 1];
        Assert.False(AncsEventParser.TryParseNotificationSource(
            hugeAncs,
            out _,
            out _,
            out _,
            out _,
            out _));

        string hugeMessage = new('x', BMessageParser.MaxInputBytes + 8);
        DeviceId deviceId = DeviceId.FromBondKey("02:00:00:00:00:03");
        Assert.Null(BMessageParser.TryParse(deviceId, "handle", hugeMessage, DateTimeOffset.UtcNow));
    }

    private static byte[] RandomBytes(Random random, int maxLength)
    {
        int length = random.Next(0, maxLength + 1);
        byte[] payload = new byte[length];
        random.NextBytes(payload);
        return payload;
    }

    private static string RandomText(Random random, int maxChars)
    {
        int length = random.Next(0, maxChars + 1);
        Span<char> chars = length <= 1024 ? stackalloc char[length] : new char[length];
        for (int i = 0; i < length; i++)
        {
            int pick = random.Next(0, 40);
            chars[i] = pick switch
            {
                < 26 => (char)('A' + pick),
                < 30 => '\n',
                < 32 => '\r',
                < 34 => ':',
                < 36 => ';',
                _ => (char)random.Next(1, 128)
            };
        }

        return new string(chars);
    }
}
