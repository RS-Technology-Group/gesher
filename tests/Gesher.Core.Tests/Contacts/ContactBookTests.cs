using Gesher.Core.Contacts;

namespace Gesher.Core.Tests.Contacts;

public sealed class ContactBookTests
{
    [Fact]
    public void ResolveDisplayName_MatchesNormalizedNumber()
    {
        ContactBook book = new();
        book.ReplaceAll(
        [
            new Contact("Ada", ["+15550101000"])
        ]);

        Assert.Equal("Ada", book.ResolveDisplayName("(555) 010-1000"));
        Assert.Null(book.ResolveDisplayName("5559999999"));
    }

    [Fact]
    public void ReplaceAll_RespectsMaxContacts()
    {
        ContactBook book = new(maxContacts: 2);
        book.ReplaceAll(
        [
            new Contact("A", ["1"]),
            new Contact("B", ["2"]),
            new Contact("C", ["3"])
        ]);

        Assert.Equal(2, book.Count);
    }

    [Fact]
    public void Clear_RemovesAll()
    {
        ContactBook book = new();
        book.ReplaceAll([new Contact("A", ["1"])]);
        book.Clear();
        Assert.Equal(0, book.Count);
        Assert.Null(book.ResolveDisplayName("1"));
    }
}
