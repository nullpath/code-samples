using ProjectManagementApp.Application.Common;

namespace ProjectManagementApp.Application.Stats;

public sealed class WeeklyStatsService(IStatsQueries queries, TimeProvider timeProvider, ITimeZoneProvider timeZoneProvider)
{
    public async Task<WeeklyStatsResponse> GetAsync(DateOnly? date, CancellationToken cancellationToken)
    {
        TimeZoneInfo timeZone = timeZoneProvider.GetTimeZone();
        DateOnly day = date ?? ToLocalDate(timeProvider.GetUtcNow(), timeZone);
        DateOnly weekStart = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
        DateOnly weekEnd = weekStart.AddDays(6);

        TaskActivity activity = await queries.GetActivityAsync(
            StartOfDayUtc(weekStart, timeZone), StartOfDayUtc(weekEnd.AddDays(1), timeZone), cancellationToken);

        List<DayStats> days = Enumerable.Range(0, 7)
            .Select(offset => weekStart.AddDays(offset))
            .Select(d => new DayStats(
                d,
                activity.Created.Count(t => ToLocalDate(t, timeZone) == d),
                activity.Completed.Count(c => ToLocalDate(c.CompletedAt, timeZone) == d)))
            .ToList();

        List<AssigneeStats> byAssignee = activity.Completed
            .GroupBy(c => c.Assignee, StringComparer.OrdinalIgnoreCase)
            .Select(g => new AssigneeStats(g.First().Assignee, g.Count()))
            .OrderByDescending(a => a.Completed)
            .ThenBy(a => a.Assignee)
            .ToList();

        return new WeeklyStatsResponse(weekStart, weekEnd, timeZone.Id,
            activity.Created.Count, activity.Started.Count, activity.Completed.Count, days, byAssignee);
    }

    static DateOnly ToLocalDate(DateTimeOffset instant, TimeZoneInfo timeZone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, timeZone).DateTime);

    static DateTimeOffset StartOfDayUtc(DateOnly day, TimeZoneInfo timeZone) =>
        new(TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), timeZone), TimeSpan.Zero);
}
