using System.Globalization;
using System.Text.RegularExpressions;

namespace Mirror.LLM.Copilot;

public interface IDateRangeResolver
{
    DateRange Resolve(string? query, DateTimeOffset? nowOverride = null);
    (DateRange Current, DateRange Previous, string ComparisonMethod) ResolveComparison(string? query, DateTimeOffset? nowOverride = null);
}

public sealed class DateRangeResolver : IDateRangeResolver
{
    private readonly Func<DateTimeOffset> _nowProvider;

    public DateRangeResolver(Func<DateTimeOffset>? nowProvider = null)
    {
        _nowProvider = nowProvider ?? (() => DateTimeOffset.Now);
    }

    public DateRange Resolve(string? query, DateTimeOffset? nowOverride = null)
    {
        DateTimeOffset now = nowOverride ?? _nowProvider();
        string q = (query ?? string.Empty).Trim().ToLowerInvariant();

        if (q.Contains("yesterday") || q.Contains("yesterdy"))
        {
            return CreateLocalDayRange(now.Date.AddDays(-1), "Yesterday", now);
        }

        if (q.Contains("last week"))
        {
            var thisMonday = StartOfWeek(now.Date);
            var lastMonday = thisMonday.AddDays(-7);
            return CreateLocalSpanRange(lastMonday, thisMonday, "Last Week", now);
        }

        if (q.Contains("this week"))
        {
            var thisMonday = StartOfWeek(now.Date);
            return CreateLocalSpanRange(thisMonday, now.Date.AddDays(1), "This Week (so far)", now);
        }

        if (q.Contains("14 days") || q.Contains("two weeks") || q.Contains("past 14"))
        {
            return CreateLocalSpanRange(now.Date.AddDays(-13), now.Date.AddDays(1), "Past 14 Days", now);
        }

        if (q.Contains("7 days") || q.Contains("seven days") || q.Contains("past week"))
        {
            return CreateLocalSpanRange(now.Date.AddDays(-6), now.Date.AddDays(1), "Past 7 Days", now);
        }

        if (q.Contains("last month"))
        {
            var firstThisMonth = new DateTime(now.Year, now.Month, 1);
            var firstLastMonth = firstThisMonth.AddMonths(-1);
            return CreateLocalSpanRange(firstLastMonth, firstThisMonth, firstLastMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture), now);
        }

        if (q.Contains("this month"))
        {
            var firstThisMonth = new DateTime(now.Year, now.Month, 1);
            return CreateLocalSpanRange(firstThisMonth, now.Date.AddDays(1), $"{now.ToString("MMMM yyyy", CultureInfo.InvariantCulture)} (so far)", now);
        }

        var isoMatch = Regex.Match(q, @"\b(20\d{2}-\d{2}-\d{2})\b");
        if (isoMatch.Success && DateTime.TryParseExact(isoMatch.Groups[1].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedIso))
        {
            return CreateLocalDayRange(parsedIso.Date, parsedIso.ToString("MMMM dd, yyyy", CultureInfo.InvariantCulture), now);
        }

        return CreateLocalDayRange(now.Date, "Today", now);
    }

    public (DateRange Current, DateRange Previous, string ComparisonMethod) ResolveComparison(string? query, DateTimeOffset? nowOverride = null)
    {
        DateTimeOffset now = nowOverride ?? _nowProvider();
        string q = (query ?? string.Empty).Trim().ToLowerInvariant();

        if (q.Contains("this week") || q.Contains("last week") || q.Contains("week"))
        {
            var thisMonday = StartOfWeek(now.Date);
            var lastMonday = thisMonday.AddDays(-7);
            var current = CreateLocalSpanRange(thisMonday, now.Date.AddDays(1), "This Week (so far)", now);
            var previous = CreateLocalSpanRange(lastMonday, thisMonday, "Last Week", now);
            return (current, previous, "This week so far compared with full previous week");
        }

        var today = CreateLocalDayRange(now.Date, "Today (so far)", now);
        var yesterday = CreateLocalDayRange(now.Date.AddDays(-1), "Yesterday (full day)", now);
        return (today, yesterday, "Today so far compared against yesterday's full recorded day");
    }

    private static DateTime StartOfWeek(DateTime date)
    {
        int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-diff).Date;
    }

    private static DateRange CreateLocalDayRange(DateTime localDate, string label, DateTimeOffset now)
    {
        return CreateLocalSpanRange(localDate.Date, localDate.Date.AddDays(1), label, now);
    }

    private static DateRange CreateLocalSpanRange(DateTime startLocalDate, DateTime endExclusiveLocalDate, string label, DateTimeOffset now)
    {
        var tz = TimeZoneInfo.Local;
        var start = new DateTimeOffset(startLocalDate, tz.GetUtcOffset(startLocalDate));
        var end = new DateTimeOffset(endExclusiveLocalDate, tz.GetUtcOffset(endExclusiveLocalDate));
        bool incomplete = end > now;
        return new DateRange(start, end, label, incomplete);
    }
}
