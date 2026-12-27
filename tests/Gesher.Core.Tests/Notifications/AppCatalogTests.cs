using Gesher.Core.Notifications;

namespace Gesher.Core.Tests.Notifications;

public sealed class AppCatalogTests
{
    [Fact]
    public void ResolveDisplayName_UsesCatalog()
    {
        AppCatalog catalog = new();
        Assert.Equal("Indeed", catalog.ResolveDisplayName("com.indeed.JobSearch"));
        Assert.Equal("WhatsApp", catalog.ResolveDisplayName("net.whatsapp.WhatsApp"));
    }

    [Fact]
    public void ResolveDisplayName_HumanizesUnknownBundleId()
    {
        AppCatalog catalog = new();
        Assert.Equal("Job Search", catalog.ResolveDisplayName("com.example.JobSearch"));
        Assert.Equal("Mail", catalog.ResolveDisplayName("com.vendor.Mail"));
    }

    [Fact]
    public void HumanizeBundleId_SplitsCamelCaseLeaf()
    {
        Assert.Equal("Job Search", AppCatalog.HumanizeBundleId("com.indeed.JobSearch"));
        Assert.Equal("App", AppCatalog.HumanizeBundleId(""));
    }

    [Fact]
    public void SetBlocked_UpdatesSnapshot()
    {
        AppCatalog catalog = new();
        Assert.False(catalog.IsBlocked("net.whatsapp.WhatsApp"));
        catalog.SetBlocked("net.whatsapp.WhatsApp", true);
        Assert.True(catalog.IsBlocked("net.whatsapp.WhatsApp"));
        Assert.Contains("net.whatsapp.WhatsApp", catalog.BlockedSnapshot);
        catalog.SetBlocked("net.whatsapp.WhatsApp", false);
        Assert.False(catalog.IsBlocked("net.whatsapp.WhatsApp"));
    }

    [Fact]
    public void DisplayName_PrefersUserThenPhoneThenCatalog()
    {
        const string id = "net.whatsapp.WhatsApp";
        AppCatalog catalog = new();
        Assert.Equal("WhatsApp", catalog.ResolveDisplayName(id));
        catalog.SetPhoneName(id, "WhatsApp Phone");
        Assert.Equal("WhatsApp Phone", catalog.ResolveDisplayName(id));
        catalog.SetPreferences(id, new AppPreferences(Name: "  Family  "));
        Assert.Equal("Family", catalog.ResolveDisplayName(id));
        catalog.SetPreferences(id, new AppPreferences(Name: " "));
        Assert.Equal("WhatsApp Phone", catalog.ResolveDisplayName(id));
        Assert.Empty(catalog.PreferencesSnapshot);
    }

    [Fact]
    public void ImportLegacyNames_KeepsOnlyNamesTheUserChanged()
    {
        AppCatalog catalog = new();
        catalog.ImportLegacyNames(new Dictionary<string, string>
        {
            ["com.google.Gmail"] = "Gmail",
            ["net.whatsapp.WhatsApp"] = "Family",
            ["test.app"] = "Mine"
        });

        Assert.Equal(["net.whatsapp.WhatsApp", "test.app"], catalog.PreferencesSnapshot.Keys.Order());
    }

    [Theory]
    [InlineData("mail-unread-symbolic", true)]
    [InlineData("0123456789abcdef0123456789abcdef.png", true)]
    [InlineData("../../../etc/passwd-symbolic", false)]
    [InlineData("/etc/passwd", false)]
    [InlineData("0123456789abcdef0123456789abcde/.png", false)]
    [InlineData("file:///x.png", false)]
    [InlineData("", false)]
    public void IconChoice_RejectsPaths(string value, bool valid) =>
        Assert.Equal(valid, AppIcons.IsValidChoice(value));

    [Fact]
    public void AppName_ParsesSplitAnswerForTheRequestedAppOnly()
    {
        byte[] request = AncsCommands.BuildGetAppAttributes("test.app");
        Assert.Equal([1, .. "test.app"u8, 0, 0], request);
        byte[] name = System.Text.Encoding.UTF8.GetBytes("Café");
        byte[] answer = [1, .. "test.app"u8, 0, 0, (byte)name.Length, 0, .. name];

        Assert.True(AncsEventParser.StartsAppResponse(answer.AsSpan(0, 6), "test.app"));
        Assert.False(AncsEventParser.StartsAppResponse(answer, "other.app"));
        for (int length = 0; length < answer.Length; length++)
        {
            Assert.False(AncsEventParser.TryParseAppName(answer.AsSpan(0, length), "test.app", out _));
        }

        Assert.True(AncsEventParser.TryParseAppName(answer, "test.app", out string parsed));
        Assert.Equal("Café", parsed);
    }
}
