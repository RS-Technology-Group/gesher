namespace Gesher.App.Startup;

public sealed record AppStartupOptions(bool Background, bool ShowWindow, bool Autostart = false)
{
    public static AppStartupOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        bool background = false;
        bool showWindow = false;
        bool autostart = false;
        foreach (string arg in args)
        {
            if (string.Equals(arg, "--background", StringComparison.Ordinal) ||
                string.Equals(arg, "-b", StringComparison.Ordinal))
            {
                background = true;
                continue;
            }

            if (string.Equals(arg, "--autostart", StringComparison.Ordinal))
            {
                autostart = true;
                continue;
            }

            if (string.Equals(arg, "--show-window", StringComparison.Ordinal))
            {
                showWindow = true;
            }
        }

        if (showWindow)
        {
            background = false;
            autostart = false;
        }

        return new AppStartupOptions(background, showWindow || !background, autostart);
    }

    /// <summary>Only a start at login follows the saved preference. The launcher always shows the window.</summary>
    public bool ShouldShowWindow(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return ShowWindow && !(Autostart && settings.StartInBackground);
    }
}
