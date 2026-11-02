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
}
