using Gesher.App.Localization;
using Gesher.Contracts.Text;
using Gesher.Contracts.V1;

namespace Gesher.App.Presentation;

public static class NotificationFeedPresenter
{
    public const string AllAppsId = "";

    public static IReadOnlyList<NotificationDto> Filter(
        IReadOnlyList<NotificationDto> items,
        string? appIdentifierFilter)
    {
        ArgumentNullException.ThrowIfNull(items);
        IEnumerable<NotificationDto> query = items;
        if (!string.IsNullOrWhiteSpace(appIdentifierFilter))
        {
            query = query.Where(n =>
                string.Equals(n.AppIdentifier, appIdentifierFilter, StringComparison.OrdinalIgnoreCase));
        }

        return query
            .OrderByDescending(n => n.ReceivedAt)
            .ThenByDescending(n => n.Uid)
            .ToArray();
    }

    public static IReadOnlyList<AppFilterOption> AppFilters(IReadOnlyList<NotificationDto> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        List<AppFilterOption> options =
        [
            new AppFilterOption(AllAppsId, UiText.T("feed.all_apps"))
        ];

        foreach (IGrouping<string, NotificationDto> group in items
                     .GroupBy(n => n.AppIdentifier, StringComparer.OrdinalIgnoreCase)
                     .OrderBy(g => DisplayName(g.First()), StringComparer.OrdinalIgnoreCase)
                     .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            string id = group.Key;
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            options.Add(new AppFilterOption(id, DisplayName(group.First())));
        }

        return options;
    }

    public static string RowTitle(NotificationDto item)
    {
        ArgumentNullException.ThrowIfNull(item);
        string title = PlainText.Sanitize(item.Title);
        if (!string.IsNullOrWhiteSpace(title))
        {
            return title;
        }

        string message = PlainText.Sanitize(item.Message);
        if (!string.IsNullOrWhiteSpace(message))
        {
            return Truncate(message, 80);
        }

        return DisplayName(item);
    }

    public static string RowSubtitle(NotificationDto item, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(item);
        string app = DisplayName(item);
        string when = FormatRelative(item.ReceivedAt, now);
        string title = PlainText.Sanitize(item.Title);
        string message = PlainText.Sanitize(item.Message);
        if (string.IsNullOrWhiteSpace(message) ||
            string.Equals(message, title, StringComparison.Ordinal))
        {
            return string.IsNullOrWhiteSpace(when) ? app : $"{app} · {when}";
        }

        string body = Truncate(message, 120);
        return string.IsNullOrWhiteSpace(when)
            ? $"{app} · {body}"
            : $"{app} · {when}\n{body}";
    }

    public static string EmptyTitle(string? appIdentifierFilter, bool phoneConnected)
    {
        if (!phoneConnected)
        {
            return UiText.T("feed.phone_disconnected");
        }

        return string.IsNullOrWhiteSpace(appIdentifierFilter)
            ? UiText.T("feed.empty_title")
            : UiText.T("feed.empty_title_filtered");
    }

    public static string EmptyDescription(string? appIdentifierFilter, bool phoneConnected)
    {
        if (!phoneConnected)
        {
            return UiText.T("feed.connect");
        }

        return string.IsNullOrWhiteSpace(appIdentifierFilter)
            ? UiText.T("feed.empty_desc")
            : UiText.T("feed.empty_desc_filtered");
    }

    public static string FormatRelative(DateTimeOffset receivedAt, DateTimeOffset now)
    {
        if (receivedAt == default)
        {
            return string.Empty;
        }

        DateTimeOffset localReceived = receivedAt.ToLocalTime();
        DateTimeOffset localNow = now.ToLocalTime();
        TimeSpan delta = localNow - localReceived;
        if (delta < TimeSpan.Zero)
        {
            delta = TimeSpan.Zero;
        }

        if (delta < TimeSpan.FromSeconds(45))
        {
            return UiText.T("feed.just_now");
        }

        if (localReceived.Date == localNow.Date)
        {
            if (delta < TimeSpan.FromMinutes(60))
            {
                int minutes = Math.Max(1, (int)delta.TotalMinutes);
                string relative = minutes == 1
                    ? UiText.T("feed.min_ago_1")
                    : UiText.Tf("feed.min_ago", minutes);
                return $"{relative} · {localReceived.ToString("t")}";
            }

            return localReceived.ToString("t");
        }

        if (delta < TimeSpan.FromMinutes(60))
        {
            int minutes = Math.Max(1, (int)delta.TotalMinutes);
            return minutes == 1 ? UiText.T("feed.min_ago_1") : UiText.Tf("feed.min_ago", minutes);
        }

        if (delta < TimeSpan.FromHours(24))
        {
            int hours = Math.Max(1, (int)delta.TotalHours);
            return hours == 1 ? UiText.T("feed.hour_ago_1") : UiText.Tf("feed.hour_ago", hours);
        }

        if (delta < TimeSpan.FromDays(7))
        {
            int days = Math.Max(1, (int)delta.TotalDays);
            return days == 1 ? UiText.T("feed.yesterday") : UiText.Tf("feed.days_ago", days);
        }

        return localReceived.ToString("MMM d");
    }

    private static string DisplayName(NotificationDto item)
    {
        string name = PlainText.Sanitize(item.AppDisplayName);
        if (!string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        string id = PlainText.Sanitize(item.AppIdentifier);
        return string.IsNullOrWhiteSpace(id) ? UiText.T("feed.app") : id;
    }

    private static string Truncate(string value, int max)
    {
        if (value.Length <= max)
        {
            return value;
        }

        return value[..(max - 1)].TrimEnd() + "…";
    }
}

public sealed record AppFilterOption(string AppIdentifier, string Label);
