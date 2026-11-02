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
}
