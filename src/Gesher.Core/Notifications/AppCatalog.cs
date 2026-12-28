namespace Gesher.Core.Notifications;

public sealed record DesktopBanners(bool Apps = false, bool Calls = true);

public sealed class AppCatalog
{
    public DesktopBanners Banners { get; set; } = new();

    private readonly Dictionary<string, string> _names;
    private readonly HashSet<string> _blocked;

    public AppCatalog()
        : this(DefaultNames(), [])
    {
    }

    public AppCatalog(
        IReadOnlyDictionary<string, string> names,
        IEnumerable<string> blocked)
    {
        _names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string key, string value) in names)
        {
            if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(value))
            {
                _names[key.Trim()] = value.Trim();
            }
        }

        _blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string id in blocked)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                _blocked.Add(id.Trim());
            }
        }
    }

    public bool IsBlocked(string appIdentifier) =>
        !string.IsNullOrWhiteSpace(appIdentifier) && _blocked.Contains(appIdentifier);

    public IReadOnlyList<string> BlockedSnapshot =>
        _blocked.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray();

    public IReadOnlyDictionary<string, string> NamesSnapshot =>
        new Dictionary<string, string>(_names, StringComparer.OrdinalIgnoreCase);

    public void SetBlocked(string appIdentifier, bool blocked)
    {
        if (string.IsNullOrWhiteSpace(appIdentifier))
        {
            return;
        }

        string id = appIdentifier.Trim();
        if (blocked)
        {
            _blocked.Add(id);
            return;
        }

        _blocked.Remove(id);
    }

    public string ResolveDisplayName(string appIdentifier)
    {
        if (string.IsNullOrWhiteSpace(appIdentifier))
        {
            return "App";
        }

        string key = appIdentifier.Trim();
        if (_names.TryGetValue(key, out string? name))
        {
            return name;
        }

        return HumanizeBundleId(key);
    }

    public static string HumanizeBundleId(string appIdentifier)
    {
        if (string.IsNullOrWhiteSpace(appIdentifier))
        {
            return "App";
        }

        string id = appIdentifier.Trim();
        int lastDot = id.LastIndexOf('.');
        string leaf = lastDot >= 0 && lastDot < id.Length - 1 ? id[(lastDot + 1)..] : id;
        if (leaf.Length == 0)
        {
            return id;
        }

        Span<char> buffer = stackalloc char[leaf.Length * 2];
        int n = 0;
        for (int i = 0; i < leaf.Length; i++)
        {
            char c = leaf[i];
            if (i > 0 && char.IsUpper(c) && !char.IsUpper(leaf[i - 1]))
            {
                buffer[n++] = ' ';
            }

            buffer[n++] = c;
        }

        return new string(buffer[..n]);
    }

    public void MergeNames(IReadOnlyDictionary<string, string> names)
    {
        foreach ((string key, string value) in names)
        {
            if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(value))
            {
                _names[key.Trim()] = value.Trim();
            }
        }
    }

    public void ReplaceBlocked(IEnumerable<string> blocked)
    {
        _blocked.Clear();
        foreach (string id in blocked)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                _blocked.Add(id.Trim());
            }
        }
    }

    private static Dictionary<string, string> DefaultNames() => new(StringComparer.OrdinalIgnoreCase)
    {
        ["com.apple.MobileSMS"] = "Messages",
        ["com.apple.mobilephone"] = "Phone",
        ["com.apple.mobilemail"] = "Mail",
        ["com.apple.mobilecal"] = "Calendar",
        ["com.apple.mobilenotes"] = "Notes",
        ["com.apple.reminders"] = "Reminders",
        ["com.apple.FaceTime"] = "FaceTime",
        ["com.apple.AppStore"] = "App Store",
        ["net.whatsapp.WhatsApp"] = "WhatsApp",
        ["com.burbn.instagram"] = "Instagram",
        ["com.google.Gmail"] = "Gmail",
        ["com.google.chrome.ios"] = "Chrome",
        ["com.toyopagroup.picaboo"] = "Snapchat",
        ["com.zhiliaoapp.musically"] = "TikTok",
        ["com.facebook.Facebook"] = "Facebook",
        ["com.atebits.Tweetie2"] = "X",
        ["com.linkedin.LinkedIn"] = "LinkedIn",
        ["com.microsoft.Office.Outlook"] = "Outlook",
        ["com.apple.Passbook"] = "Wallet",
        ["com.apple.Health"] = "Health",
        ["com.indeed.JobSearch"] = "Indeed",
        ["com.eseecloud.EseeCloud"] = "EseeCloud",
        ["com.eseecloud.eseecloud"] = "EseeCloud"
    };
}
