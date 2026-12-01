using ProjectManagementApp.Application.Stats;
using ProjectManagementApp.Application.Tests.Fakes;

namespace ProjectManagementApp.Application.Tests.Stats;

public class WeeklyStatsServiceTests
{
    static readonly TaskActivity NoActivity = new([], [], []);

    static WeeklyStatsService CreateService(IStatsQueries queries, DateTimeOffset? now = null) =>
        new(queries, TestClock.TimeProvider(now), new FixedTimeZoneProvider());

    [Fact]
    public async Task GetAsync_WithoutDate_UsesTodayInWarsaw()
    {
        DateTimeOffset sundayNightUtc = new(2026, 11, 15, 23, 30, 0, TimeSpan.Zero);
        WeeklyStatsService service = CreateService(new FakeStatsQueries(NoActivity), sundayNightUtc);

        WeeklyStatsResponse stats = await service.GetAsync(null, CancellationToken.None);

        Assert.Equal(new DateOnly(2026, 11, 16), stats.WeekStart);
        Assert.Equal(new DateOnly(2026, 11, 22), stats.WeekEnd);
    }

    [Theory]
    [InlineData("2026-11-09")]
    [InlineData("2026-11-12")]
    [InlineData("2026-11-15")]
    public async Task GetAsync_AnyDayOfWeek_StartsOnMonday(string date)
    {
        WeeklyStatsService service = CreateService(new FakeStatsQueries(NoActivity));

        WeeklyStatsResponse stats = await service.GetAsync(DateOnly.Parse(date), CancellationToken.None);

        Assert.Equal(new DateOnly(2026, 11, 9), stats.WeekStart);
        Assert.Equal(7, stats.Days.Count);
    }

    [Fact]
    public async Task GetAsync_WinterWeek_QueriesLocalMidnightsInUtc()
    {
        FakeStatsQueries queries = new(NoActivity);

        await CreateService(queries).GetAsync(new DateOnly(2026, 11, 12), CancellationToken.None);

        Assert.Equal(new DateTimeOffset(2026, 11, 8, 23, 0, 0, TimeSpan.Zero), queries.From);
        Assert.Equal(new DateTimeOffset(2026, 11, 15, 23, 0, 0, TimeSpan.Zero), queries.To);
    }

    [Fact]
    public async Task GetAsync_WeekWithDaylightSavingChange_UsesDifferentOffsets()
    {
        FakeStatsQueries queries = new(NoActivity);

        await CreateService(queries).GetAsync(new DateOnly(2026, 10, 21), CancellationToken.None);

        Assert.Equal(new DateTimeOffset(2026, 10, 18, 22, 0, 0, TimeSpan.Zero), queries.From);
        Assert.Equal(new DateTimeOffset(2026, 10, 25, 23, 0, 0, TimeSpan.Zero), queries.To);
    }

    [Fact]
    public async Task GetAsync_GroupsActivityByLocalDay()
    {
        DateTimeOffset mondayEarlyLocal = new(2026, 11, 8, 23, 30, 0, TimeSpan.Zero);
        DateTimeOffset sundayLateLocal = new(2026, 11, 15, 22, 30, 0, TimeSpan.Zero);
        TaskActivity activity = new(
            [mondayEarlyLocal, mondayEarlyLocal.AddHours(10)],
            [mondayEarlyLocal],
            [new CompletedEntry(sundayLateLocal, "Anna")]);

        WeeklyStatsResponse stats = await CreateService(new FakeStatsQueries(activity))
            .GetAsync(new DateOnly(2026, 11, 9), CancellationToken.None);

        Assert.Equal(2, stats.Created);
        Assert.Equal(1, stats.Started);
        Assert.Equal(1, stats.Completed);
        Assert.Equal(2, stats.Days[0].Created);
        Assert.Equal(1, stats.Days[6].Completed);
    }

    [Fact]
    public async Task GetAsync_GroupsAssigneesIgnoringCase()
    {
        DateTimeOffset at = new(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);
        TaskActivity activity = new([], [],
            [new CompletedEntry(at, "Anna"), new CompletedEntry(at, "anna"), new CompletedEntry(at, "Bart"), new CompletedEntry(at, null)]);

        WeeklyStatsResponse stats = await CreateService(new FakeStatsQueries(activity))
            .GetAsync(new DateOnly(2026, 11, 10), CancellationToken.None);

        Assert.Equal(3, stats.CompletedByAssignee.Count);
        Assert.Equal("Anna", stats.CompletedByAssignee[0].Assignee);
        Assert.Equal(2, stats.CompletedByAssignee[0].Completed);
        Assert.Contains(stats.CompletedByAssignee, a => a.Assignee is null && a.Completed == 1);
    }
}
