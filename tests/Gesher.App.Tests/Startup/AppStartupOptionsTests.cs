using Gesher.App.Startup;

namespace Gesher.App.Tests.Startup;

public sealed class AppStartupOptionsTests
{
    [Fact]
    public void Parse_Default_ShowsWindow()
    {
        AppStartupOptions options = AppStartupOptions.Parse([]);

        Assert.False(options.Background);
        Assert.True(options.ShowWindow);
    }

    [Fact]
    public void Parse_Background_HidesWindow()
    {
        AppStartupOptions options = AppStartupOptions.Parse(["--background"]);

        Assert.True(options.Background);
        Assert.False(options.ShowWindow);
    }

    [Fact]
    public void Parse_ShowWindow_OverridesBackground()
    {
        AppStartupOptions options = AppStartupOptions.Parse(["--background", "--show-window"]);

        Assert.False(options.Background);
        Assert.True(options.ShowWindow);
    }
}
