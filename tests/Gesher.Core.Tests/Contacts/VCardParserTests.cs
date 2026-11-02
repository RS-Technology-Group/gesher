using Gesher.Core.Contacts;

namespace Gesher.Core.Tests.Contacts;

public sealed class VCardParserTests
{
    [Fact]
    public void Parse_ReadsFnAndTel()
    {
        const string vcard =
            """
            BEGIN:VCARD
            VERSION:3.0
            FN:Ada Lovelace
            TEL;TYPE=CELL:+1-555-010-1000
            TEL;TYPE=HOME:555-010-1001
            END:VCARD
            BEGIN:VCARD
            VERSION:3.0
            N:Hopper;Grace;;;
            TEL:+15550102000
            END:VCARD
            """;

        IReadOnlyList<Contact> contacts = VCardParser.Parse(vcard);

        Assert.Equal(2, contacts.Count);
        Assert.Equal("Ada Lovelace", contacts[0].DisplayName);
        Assert.Equal(["+15550101000", "5550101001"], contacts[0].PhoneNumbers);
        Assert.Equal("Grace Hopper", contacts[1].DisplayName);
        Assert.Equal(["+15550102000"], contacts[1].PhoneNumbers);
    }

    [Fact]
    public void Parse_SkipsCardWithoutNumber()
    {
        const string vcard =
            """
            BEGIN:VCARD
            FN:No Phone
            END:VCARD
            """;

        Assert.Empty(VCardParser.Parse(vcard));
    }

    [Fact]
    public void Parse_RejectsOversizedPayload()
    {
        string prefix = "BEGIN:VCARD\nFN:X\nTEL:+15550101000\nEND:VCARD\n";
        int pad = VCardParser.MaxInputBytes - System.Text.Encoding.UTF8.GetByteCount(prefix);
        Assert.True(pad > 0);
        string exact = prefix + new string('A', pad);
        Assert.Equal(VCardParser.MaxInputBytes, System.Text.Encoding.UTF8.GetByteCount(exact));
        Assert.Single(VCardParser.Parse(exact));
        Assert.Throws<ArgumentException>(() => VCardParser.Parse(exact + "Z"));
    }

    [Fact]
    public void Parse_StructuredName_FamilyOrGivenOnly()
    {
        IReadOnlyList<Contact> familyOnly = VCardParser.Parse(
            """
            BEGIN:VCARD
            N:Solo;;;;
            TEL:+15550103000
            END:VCARD
            """);
        Assert.Equal("Solo", familyOnly[0].DisplayName);

        IReadOnlyList<Contact> givenOnly = VCardParser.Parse(
            """
            BEGIN:VCARD
            N:;OnlyGiven;;;
            TEL:+15550104000
            END:VCARD
            """);
        Assert.Equal("OnlyGiven", givenOnly[0].DisplayName);
    }

    [Fact]
    public void Parse_TruncatesLongDisplayName()
    {
        string name = new('N', 400);
        IReadOnlyList<Contact> contacts = VCardParser.Parse(
            $"""
            BEGIN:VCARD
            FN:{name}
            TEL:+15550105000
            END:VCARD
            """);
        Assert.Equal(VCardParser.MaxNameLength, contacts[0].DisplayName.Length);
    }

    [Fact]
    public void Parse_CrlfUnfold_IgnoresOutsideCard_PrefersFn_CapsAndDedupsTel()
    {
        string payload =
            "noise\r\n" +
            "BEGIN:VCARD\r\n" +
            "FN:Primary\r\n" +
            "N:Ignored;Name;;;\r\n" +
            "TEL:+15550106000\r\n" +
            " TEL;TYPE=CELL:+15550106000\r\n" +
            "TEL:not-a-number\r\n" +
            string.Concat(Enumerable.Range(1, VCardParser.MaxNumbersPerContact + 2)
                .Select(i => $"TEL:+15550107{i:000}\r\n")) +
            "END:VCARD\r\n" +
            "FN:Outside\r\n" +
            "TEL:+15550109999\r\n";

        IReadOnlyList<Contact> contacts = VCardParser.Parse(payload);
        Assert.Single(contacts);
        Assert.Equal("Primary", contacts[0].DisplayName);
        Assert.Equal(VCardParser.MaxNumbersPerContact, contacts[0].PhoneNumbers.Count);
        Assert.Contains("+15550106000", contacts[0].PhoneNumbers);
        Assert.DoesNotContain("+15550109999", contacts[0].PhoneNumbers);
    }

    [Fact]
    public void Parse_SkipsBrokenLines_AndThrowsOnNull()
    {
        IReadOnlyList<Contact> contacts = VCardParser.Parse(
            """
            BEGIN:VCARD
            FN:
            FN:Ok
            :orphan
            BADLINE
            TEL:+15550108000
            END:VCARD
            """);
        Assert.Single(contacts);
        Assert.Equal("Ok", contacts[0].DisplayName);
        Assert.Equal("+15550108000", contacts[0].PhoneNumbers[0]);
        Assert.Throws<ArgumentNullException>(() => VCardParser.Parse(null!));
    }
}


