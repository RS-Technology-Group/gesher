using Gesher.Core.Contacts;

namespace Gesher.Core.Tests.Contacts;

public sealed class PhoneNumberNormalizerTests
{
    [Theory]
    [InlineData("+1 (555) 010-1000", "+15550101000")]
    [InlineData("555-010-1000", "5550101000")]
    [InlineData("  +44 20 7946 0958 ", "+442079460958")]
    public void Normalize_StripsFormatting(string raw, string expected)
    {
        Assert.Equal(expected, PhoneNumberNormalizer.Normalize(raw));
    }

    [Fact]
    public void TryNormalize_RejectsEmpty()
    {
        Assert.False(PhoneNumberNormalizer.TryNormalize("()", out _));
    }
}
