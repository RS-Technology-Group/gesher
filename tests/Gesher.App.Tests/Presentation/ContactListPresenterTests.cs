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
}
