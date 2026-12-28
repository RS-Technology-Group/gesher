using Gesher.App.Presentation;
using Gesher.Contracts.V1;

namespace Gesher.App.Tests.Presentation;

public sealed class ContactListPresenterTests
{
    [Fact]
    public void Filter_MatchesNameAndPhoneDigits()
    {
        ContactDto[] contacts =
        [
            new() { DisplayName = "Ada Lovelace", PhoneNumbers = ["+1 (555) 010-1000"] },
            new() { DisplayName = "Grace Hopper", PhoneNumbers = ["+15550102000"] }
        ];

        Assert.Single(ContactListPresenter.Filter(contacts, "ada"));
        Assert.Single(ContactListPresenter.Filter(contacts, "5550101"));
        Assert.Empty(ContactListPresenter.Filter(contacts, "zzz"));
        Assert.Equal(2, ContactListPresenter.Filter(contacts, " ").Count);
    }

    [Fact]
    public void SecondaryNumberSearchKeepsBothDestinationsInOrder()
    {
        ContactDto contact = new()
        {
            DisplayName = "José",
            PhoneNumbers = [" ", " +1 202 555 0101 ", "+1 202 555 0102", "+1 202 555 0101"]
        };

        ContactDto match = Assert.Single(ContactListPresenter.Filter([contact], "5550102"));
        Assert.Equal("José", ContactListPresenter.RowTitle(match));
        Assert.Equal(new[] { "+1 202 555 0101", "+1 202 555 0102" }, ContactListPresenter.Numbers(match));
    }

    [Fact]
    public void BlankNumbersDoNotCreateActionsOrExtraChoices()
    {
        Assert.Empty(ContactListPresenter.Numbers(new() { PhoneNumbers = ["", " "] }));
        Assert.Equal("+12025550101", Assert.Single(ContactListPresenter.Numbers(
            new() { PhoneNumbers = ["", "+12025550101"] })));
    }

    [Theory]
    [InlineData("+12025550123", "+1 (202) 555-0123")]
    [InlineData("+551123450000", "+55 (11) 2345-0000")]
    [InlineData("+5511900000000", "+55 (11) 90000-0000")]
    [InlineData("+442079460000", "+442079460000")]
    [InlineData("2025550123", "2025550123")]
    [InlineData("+1202555012x", "+1202555012x")]
    [InlineData("+1 (202) 555-0123", "+1 (202) 555-0123")]
    [InlineData("", "")]
    public void DisplayNumberFormatsOnlyRecognizedInternationalNumbers(string raw, string expected)
    {
        Assert.Equal(expected, ContactListPresenter.DisplayNumber(raw));
    }

    [Fact]
    public void FormattedSearchKeepsOriginalDestination()
    {
        ContactDto contact = new() { PhoneNumbers = ["+12025550123", "+5511900000000"] };
        var match = Assert.Single(ContactListPresenter.Filter([contact], "(11) 90000-0000"));
        Assert.Equal("+5511900000000", ContactListPresenter.Numbers(match)[1]);
    }
}
