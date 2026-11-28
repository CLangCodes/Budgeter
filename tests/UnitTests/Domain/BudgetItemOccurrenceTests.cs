using Domain.Models;

namespace UnitTests.Domain;

/// <summary>
/// Baseline coverage for <see cref="BudgetItem.OccurrencesBetween"/>. These cases hold
/// both before and after the Stage 4 rewrite, so they guard against regressions.
/// </summary>
public sealed class BudgetItemOccurrenceTests
{
    private static BudgetItem Create(
        RecurrenceUnit unit,
        int interval,
        DateOnly start,
        DateOnly? end = null) =>
        BudgetItem.Create(
            ownerId: Guid.NewGuid(),
            categoryId: Guid.NewGuid(),
            accountId: Guid.NewGuid(),
            budgetItemName: "Test",
            description: string.Empty,
            recurrenceUnit: unit,
            recurrenceInterval: interval,
            startTrackingDate: start,
            endDate: end,
            amount: 10m).Value;

    [Fact]
    public void Monthly_item_yields_each_month_in_range()
    {
        BudgetItem item = Create(RecurrenceUnit.Month, 1, new DateOnly(2026, 1, 15));

        DateOnly[] dates = [.. item.OccurrencesBetween(new DateOnly(2026, 1, 1), new DateOnly(2026, 4, 30))];

        Assert.Equal(
            [new(2026, 1, 15), new(2026, 2, 15), new(2026, 3, 15), new(2026, 4, 15)],
            dates);
    }

    [Fact]
    public void Month_end_anchor_clamps_without_drifting()
    {
        BudgetItem item = Create(RecurrenceUnit.Month, 1, new DateOnly(2026, 1, 31));

        DateOnly[] dates = [.. item.OccurrencesBetween(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31))];

        Assert.Equal([new(2026, 1, 31), new(2026, 2, 28), new(2026, 3, 31)], dates);
    }

    [Fact]
    public void Biweekly_item_skips_dates_before_range_start()
    {
        BudgetItem item = Create(RecurrenceUnit.Week, 2, new DateOnly(2026, 1, 1));

        DateOnly[] dates = [.. item.OccurrencesBetween(new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 10))];

        Assert.Equal([new(2026, 1, 15), new(2026, 1, 29)], dates);
    }

    [Fact]
    public void End_date_stops_occurrences()
    {
        BudgetItem item = Create(RecurrenceUnit.Day, 1, new DateOnly(2026, 1, 1), end: new DateOnly(2026, 1, 3));

        DateOnly[] dates = [.. item.OccurrencesBetween(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31))];

        Assert.Equal([new(2026, 1, 1), new(2026, 1, 2), new(2026, 1, 3)], dates);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_rejects_non_positive_interval(int interval)
    {
        var result = BudgetItem.Create(
            Guid.NewGuid(), Guid.NewGuid(), null, "Test", string.Empty,
            RecurrenceUnit.Month, interval, new DateOnly(2026, 1, 1), null, 10m);

        Assert.True(result.IsFailure);
    }
}
