using Gesher.Contracts.Text;

namespace Gesher.App.Tests.Text;

public sealed class PlainTextTests
{
    [Fact]
    public void Sanitize_StripsHtmlTagsAndDecodesEntities()
    {
        string result = PlainText.Sanitize("<b>Hi</b> &amp; &lt;you&gt;");

        Assert.Equal("Hi & <you>", result);
    }

    [Fact]
    public void Sanitize_RemovesControlCharacters()
    {
        string result = PlainText.Sanitize("a\0b\rc\nd");

        Assert.Equal("abc\nd", result);
    }

    [Fact]
    public void LooksLikeHttpUrl_DetectsCommonForms()
    {
        Assert.True(PlainText.LooksLikeHttpUrl("see https://example.com/x"));
        Assert.True(PlainText.LooksLikeHttpUrl("www.example.com"));
        Assert.False(PlainText.LooksLikeHttpUrl("hello there"));
    }
}
