using System.Diagnostics;
using Domain.Models;

namespace UnitTests.Domain;

/// <summary>
/// Stage 4: occurrence generation jumps straight to the requested window, never overflows,
/// and creation rejects intervals and dates outside sane limits.
/// </summary>
public sealed class RecurrenceSafetyTests
{
    private static BudgetItem Item(RecurrenceUnit unit, int interval, DateOnly start, DateOnly? end = null) =>
        BudgetItem.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "b", string.Empty,
            unit, interval, start, end, 10m).Value;

    [Fact]
    public void Old_daily_anchor_with_a_small_window_is_instant()
    {
        BudgetItem item = Item(RecurrenceUnit.Day, 1, BudgetItem.EarliestDate);
        var stopwatch = Stopwatch.StartNew();

        DateOnly[] dates = [.. item.OccurrencesBetween(new DateOnly(2200, 12, 1), new DateOnly(2200, 12, 3))];

        stopwatch.Stop();
        Assert.Equal([new(2200, 12, 1), new(2200, 12, 2), new(2200, 12, 3)], dates);
        Assert.True(stopwatch.ElapsedMilliseconds < 100, $"took {stopwatch.ElapsedMilliseconds} ms");
    }

    [Theory]
    [InlineData(RecurrenceUnit.Day)]
    [InlineData(RecurrenceUnit.Week)]
    [InlineData(RecurrenceUnit.Month)]
    [InlineData(RecurrenceUnit.Year)]
    public void Maximum_interval_up_to_DateOnly_MaxValue_does_not_throw(RecurrenceUnit unit)
    {
        BudgetItem item = Item(unit, BudgetItem.MaxRecurrenceInterval, BudgetItem.LatestDate);

        DateOnly[] dates = [.. item.OccurrencesBetween(DateOnly.MinValue, DateOnly.MaxValue)];

        Assert.Equal(BudgetItem.LatestDate, dates[0]);
        Assert.All(dates, d => Assert.True(d >= BudgetItem.LatestDate));
    }

    [Fact]
    public void Daily_item_across_the_whole_valid_range_counts_every_day()
    {
        BudgetItem item = Item(RecurrenceUnit.Day, 1, BudgetItem.EarliestDate);

        int count = item.OccurrencesBetween(BudgetItem.EarliestDate, BudgetItem.LatestDate).Count();

        Assert.Equal(BudgetItem.LatestDate.DayNumber - BudgetItem.EarliestDate.DayNumber + 1, count);
    }

    [Fact]
    public void Window_starting_mid_cycle_begins_at_the_next_due_date()
    {
        BudgetItem item = Item(RecurrenceUnit.Day, 10, new DateOnly(2026, 1, 1));

        DateOnly[] dates = [.. item.OccurrencesBetween(new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 5))];

        Assert.Equal([new(2026, 1, 21), new(2026, 1, 31)], dates);
    }

    [Fact]
    public void Window_starting_on_a_due_date_includes_it()
    {
        BudgetItem item = Item(RecurrenceUnit.Week, 1, new DateOnly(2026, 1, 1));

        DateOnly first = item.OccurrencesBetween(new DateOnly(2026, 1, 8), new DateOnly(2026, 1, 31)).First();

        Assert.Equal(new DateOnly(2026, 1, 8), first);
    }

    [Fact]
    public void Quarterly_item_from_a_later_window()
    {
        BudgetItem item = Item(RecurrenceUnit.Month, 3, new DateOnly(2020, 1, 31));

        DateOnly[] dates = [.. item.OccurrencesBetween(new DateOnly(2026, 2, 1), new DateOnly(2026, 12, 31))];

        Assert.Equal([new(2026, 4, 30), new(2026, 7, 31), new(2026, 10, 31)], dates);
    }

    [Fact]
    public void Yearly_leap_day_anchor_clamps_to_Feb_28()
    {
        BudgetItem item = Item(RecurrenceUnit.Year, 1, new DateOnly(2024, 2, 29));

        DateOnly[] dates = [.. item.OccurrencesBetween(new DateOnly(2025, 1, 1), new DateOnly(2028, 12, 31))];

        Assert.Equal([new(2025, 2, 28), new(2026, 2, 28), new(2027, 2, 28), new(2028, 2, 29)], dates);
    }

    [Theory]
    [InlineData("2026-03-01", "2026-02-01")] // to before from
    [InlineData("2025-01-01", "2025-12-31")] // window entirely before the anchor
    public void Empty_windows_yield_nothing(string from, string to)
    {
        BudgetItem item = Item(RecurrenceUnit.Day, 1, new DateOnly(2026, 1, 1));

        Assert.Empty(item.OccurrencesBetween(DateOnly.Parse(from), DateOnly.Parse(to)));
    }

    [Fact]
    public void End_date_before_the_window_yields_nothing()
    {
        BudgetItem item = Item(RecurrenceUnit.Day, 1, new DateOnly(2026, 1, 1), end: new DateOnly(2026, 1, 31));

        Assert.Empty(item.OccurrencesBetween(new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28)));
    }

    [Theory]
    [InlineData(1001, "2026-01-01")]
    [InlineData(int.MaxValue, "2026-01-01")]
    [InlineData(1, "1899-12-31")]
    [InlineData(1, "2201-01-01")]
    public void Create_rejects_out_of_range_interval_or_date(int interval, string start)
    {
        var result = BudgetItem.Create(Guid.NewGuid(), Guid.NewGuid(), null, "b", string.Empty,
            RecurrenceUnit.Day, interval, DateOnly.Parse(start), null, 10m);

        Assert.True(result.IsFailure);
        Assert.Equal("BudgetItems.InvalidRecurrence", result.Error.Code);
    }

    [Fact]
    public void Create_rejects_undefined_recurrence_unit()
    {
        var result = BudgetItem.Create(Guid.NewGuid(), Guid.NewGuid(), null, "b", string.Empty,
            (RecurrenceUnit)9, 1, new DateOnly(2026, 1, 1), null, 10m);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Create_rejects_end_date_after_the_latest_date()
    {
        var result = BudgetItem.Create(Guid.NewGuid(), Guid.NewGuid(), null, "b", string.Empty,
            RecurrenceUnit.Day, 1, new DateOnly(2026, 1, 1), new DateOnly(2300, 1, 1), 10m);

        Assert.True(result.IsFailure);
    }
}
