namespace Gesher.App.Startup;

public sealed record AppStartupOptions(bool Background, bool ShowWindow)
{
    public static AppStartupOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        bool background = false;
        bool showWindow = false;
        foreach (string arg in args)
        {
            if (string.Equals(arg, "--background", StringComparison.Ordinal) ||
                string.Equals(arg, "-b", StringComparison.Ordinal))
            {
                background = true;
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
        }

        return new AppStartupOptions(background, showWindow || !background);
    }
}
