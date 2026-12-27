namespace Gesher.Core.Notifications;

public sealed record DesktopBanners(bool Apps = false, bool Calls = true);

public sealed class AppCatalog
{
    public DesktopBanners Banners { get; set; } = new();

    private readonly object _gate = new();
    private readonly Dictionary<string, string> _names;
    private readonly HashSet<string> _blocked;
    private readonly Dictionary<string, AppPreferences> _preferences = new(StringComparer.OrdinalIgnoreCase);

    // Learned from the iPhone and kept only in memory, because they show which apps the user has.
    private readonly Dictionary<string, string> _phoneNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, byte> _seen = new(StringComparer.OrdinalIgnoreCase);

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

    public bool IsBlocked(string appIdentifier)
    {
        lock (_gate)
        {
            return !string.IsNullOrWhiteSpace(appIdentifier) && _blocked.Contains(appIdentifier.Trim());
        }
    }

    public IReadOnlyList<string> BlockedSnapshot
    {
        get
        {
            lock (_gate)
            {
                return _blocked.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray();
            }
        }
    }

    public IReadOnlyDictionary<string, string> NamesSnapshot
    {
        get
        {
            lock (_gate)
            {
                return new Dictionary<string, string>(_names, StringComparer.OrdinalIgnoreCase);
            }
        }
    }

    public IReadOnlyDictionary<string, AppPreferences> PreferencesSnapshot
    {
        get
        {
            lock (_gate)
            {
                return new Dictionary<string, AppPreferences>(_preferences, StringComparer.OrdinalIgnoreCase);
            }
        }
    }

    /// <summary>Apps seen since Gesher started, muted apps and apps with preferences.</summary>
    public IReadOnlyList<string> KnownApps
    {
        get
        {
            lock (_gate)
            {
                return _seen.Keys.Union(_blocked, StringComparer.OrdinalIgnoreCase)
                    .Union(_preferences.Keys, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
        }
    }

    public AppPreferences GetPreferences(string appIdentifier)
    {
        lock (_gate)
        {
            return _preferences.GetValueOrDefault(appIdentifier?.Trim() ?? string.Empty) ?? new();
        }
    }

    public void SetPreferences(string appIdentifier, AppPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        if (string.IsNullOrWhiteSpace(appIdentifier))
        {
            return;
        }

        string? name = string.IsNullOrWhiteSpace(preferences.Name) ? null : preferences.Name.Trim();
        if (name?.Length > AppPreferences.MaxNameLength)
        {
            name = name[..AppPreferences.MaxNameLength];
        }

        string? icon = preferences.Icon is { } choice && AppIcons.IsValidChoice(choice) ? choice : null;
        AppPreferences clean = preferences with { Name = name, Icon = icon };
        lock (_gate)
        {
            if (clean == new AppPreferences())
            {
                _preferences.Remove(appIdentifier.Trim());
                return;
            }

            _preferences[appIdentifier.Trim()] = clean;
        }
    }

    public bool HasPhoneName(string appIdentifier)
    {
        lock (_gate)
        {
            return _phoneNames.ContainsKey(appIdentifier?.Trim() ?? string.Empty);
        }
    }

    public void SetPhoneName(string appIdentifier, string name)
    {
        if (string.IsNullOrWhiteSpace(appIdentifier) || string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        lock (_gate)
        {
            _phoneNames[appIdentifier.Trim()] = name.Trim();
        }
    }

    public void MarkSeen(string appIdentifier, byte category)
    {
        if (string.IsNullOrWhiteSpace(appIdentifier))
        {
            return;
        }

        lock (_gate)
        {
            _seen[appIdentifier.Trim()] = category;
        }
    }

    public byte LastCategory(string appIdentifier)
    {
        lock (_gate)
        {
            return _seen.GetValueOrDefault(appIdentifier?.Trim() ?? string.Empty);
        }
    }

    /// <summary>Names saved by earlier versions. One that differs from the built-in name was chosen by the user.</summary>
    public void ImportLegacyNames(IReadOnlyDictionary<string, string> names)
    {
        Dictionary<string, string> defaults = DefaultNames();
        foreach ((string id, string name) in names)
        {
            if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(name) &&
                GetPreferences(id).Name is null &&
                !string.Equals(defaults.GetValueOrDefault(id.Trim()), name.Trim(), StringComparison.Ordinal))
            {
                SetPreferences(id, GetPreferences(id) with { Name = name });
            }
        }
    }

    public void SetBlocked(string appIdentifier, bool blocked)
    {
        if (string.IsNullOrWhiteSpace(appIdentifier))
        {
            return;
        }

        string id = appIdentifier.Trim();
        lock (_gate)
        {
            if (blocked)
            {
                _blocked.Add(id);
                return;
            }

            _blocked.Remove(id);
        }
    }

    public string ResolveDisplayName(string appIdentifier)
    {
        if (string.IsNullOrWhiteSpace(appIdentifier))
        {
            return "App";
        }

        string key = appIdentifier.Trim();
        lock (_gate)
        {
            string? name = _preferences.GetValueOrDefault(key)?.Name ??
                           _phoneNames.GetValueOrDefault(key) ??
                           _names.GetValueOrDefault(key);
            if (name is not null)
            {
                return name;
            }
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

    public void ReplaceBlocked(IEnumerable<string> blocked)
    {
        lock (_gate)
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
