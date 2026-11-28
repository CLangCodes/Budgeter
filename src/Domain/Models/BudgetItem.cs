using SharedKernel;

namespace Domain.Models;

public enum RecurrenceUnit { Day, Week, Month, Year }

public class BudgetItem : Entity
{
    /// <summary>Accepted range for tracking and end dates; keeps recurrence arithmetic far from DateOnly's limits.</summary>
    public static readonly DateOnly EarliestDate = new(1900, 1, 1);
    public static readonly DateOnly LatestDate = new(2200, 12, 31);
    public const int MaxRecurrenceInterval = 1000;

    public Guid BudgetItemId { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid CategoryId { get; private set; }
    public Category? Category { get; private set; }
    public Guid? AccountId { get; private set; }
    public string BudgetItemName { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    public RecurrenceUnit RecurrenceUnit { get; private set; }   // Month
    public int RecurrenceInterval { get; private set; } = 1;     // every 1 month (2 = bi-monthly, 3 = quarterly)
    public DateOnly StartTrackingDate { get; private set; }      // anchor: first due date, e.g. 2026-11-15
    public DateOnly? EndDate { get; private set; }               // optional: loan payoff, cancelled subscription
    public decimal Amount { get; private set; }                  // Debit value; positive is a withdrawal, negative is a deposit (e.g. refund)

    public static Result<BudgetItem> Create(
        Guid ownerId,
        Guid categoryId,
        Guid? accountId,
        string budgetItemName,
        string description,
        RecurrenceUnit recurrenceUnit,
        int recurrenceInterval,
        DateOnly startTrackingDate,
        DateOnly? endDate,
        decimal amount)
    {
        Result recurrence = ValidateRecurrence(recurrenceUnit, recurrenceInterval, startTrackingDate, endDate);
        if (recurrence.IsFailure)
        {
            return Result.Failure<BudgetItem>(recurrence.Error);
        }

        return new BudgetItem
        {
            BudgetItemId = Guid.NewGuid(),
            OwnerId = ownerId,
            CategoryId = categoryId,
            AccountId = accountId,
            BudgetItemName = budgetItemName,
            Description = description,
            RecurrenceUnit = recurrenceUnit,
            RecurrenceInterval = recurrenceInterval,
            StartTrackingDate = startTrackingDate,
            EndDate = endDate,
            Amount = amount
        };
    }

    public Result Update(
        Guid categoryId,
        Guid? accountId,
        string budgetItemName,
        string description,
        RecurrenceUnit recurrenceUnit,
        int recurrenceInterval,
        DateOnly startTrackingDate,
        DateOnly? endDate,
        decimal amount)
    {
        Result recurrence = ValidateRecurrence(recurrenceUnit, recurrenceInterval, startTrackingDate, endDate);
        if (recurrence.IsFailure)
        {
            return recurrence;
        }

        CategoryId = categoryId;
        AccountId = accountId;
        BudgetItemName = budgetItemName;
        Description = description;
        RecurrenceUnit = recurrenceUnit;
        RecurrenceInterval = recurrenceInterval;
        StartTrackingDate = startTrackingDate;
        EndDate = endDate;
        Amount = amount;
        return Result.Success();
    }

    private static Result ValidateRecurrence(
        RecurrenceUnit recurrenceUnit,
        int recurrenceInterval,
        DateOnly startTrackingDate,
        DateOnly? endDate)
    {
        if (!Enum.IsDefined(recurrenceUnit))
            {return Result.Failure(BudgetItemErrors.InvalidRecurrence($"'{(int)recurrenceUnit}' is not a valid RecurrenceUnit."));}
        if (recurrenceInterval is < 1 or > MaxRecurrenceInterval)
            {return Result.Failure(BudgetItemErrors.InvalidRecurrence($"RecurrenceInterval must be between 1 and {MaxRecurrenceInterval}."));}
        if (startTrackingDate < EarliestDate || startTrackingDate > LatestDate)
            {return Result.Failure(BudgetItemErrors.InvalidRecurrence($"StartTrackingDate must be between {EarliestDate:yyyy-MM-dd} and {LatestDate:yyyy-MM-dd}."));}
        if (endDate is { } end && (end < EarliestDate || end > LatestDate))
            {return Result.Failure(BudgetItemErrors.InvalidRecurrence($"EndDate must be between {EarliestDate:yyyy-MM-dd} and {LatestDate:yyyy-MM-dd}."));}
        if (endDate is { } last && last < startTrackingDate)
            {return Result.Failure(BudgetItemErrors.InvalidRecurrence("EndDate cannot be before StartTrackingDate."));}
        return Result.Success();
    }

    /// <summary>
    /// Due dates in <c>[from, to]</c> (inclusive), honouring <see cref="EndDate"/>.
    /// <para>
    /// Jumps straight to the first occurrence on or after <paramref name="from"/> instead of
    /// walking forward from <see cref="StartTrackingDate"/>, so the cost depends only on how many
    /// dates are returned. Uses 64-bit arithmetic and stops at <see cref="DateOnly.MaxValue"/>,
    /// so even legacy rows outside today's validation limits can't overflow or throw.
    /// </para>
    /// <para>
    /// Monthly and yearly items are computed from the anchor each time (not from the previous
    /// date), so an anchor on the 31st clamps to shorter months without drifting:
    /// Jan 31, Feb 28, Mar 31.
    /// </para>
    /// </summary>
    public IEnumerable<DateOnly> OccurrencesBetween(DateOnly from, DateOnly to)
    {
        if (EndDate is { } end && end < to)
        {
            to = end;
        }
        if (to < from || to < StartTrackingDate || RecurrenceInterval < 1)
        {
            return [];
        }

        return RecurrenceUnit switch
        {
            RecurrenceUnit.Day => DayOccurrences(stepDays: RecurrenceInterval, from, to),
            RecurrenceUnit.Week => DayOccurrences(stepDays: RecurrenceInterval * 7L, from, to),
            RecurrenceUnit.Month => MonthOccurrences(stepMonths: RecurrenceInterval, from, to),
            RecurrenceUnit.Year => MonthOccurrences(stepMonths: RecurrenceInterval * 12L, from, to),
            _ => throw new InvalidOperationException($"Unknown RecurrenceUnit '{RecurrenceUnit}'.")
        };
    }

    private IEnumerable<DateOnly> DayOccurrences(long stepDays, DateOnly from, DateOnly to)
    {
        long anchor = StartTrackingDate.DayNumber;
        long gap = from.DayNumber - anchor;
        long index = gap <= 0 ? 0 : (gap + stepDays - 1) / stepDays; // ceiling

        for (long day = anchor + index * stepDays; day <= to.DayNumber; day += stepDays)
        {
            yield return DateOnly.FromDayNumber((int)day);
        }
    }

    private IEnumerable<DateOnly> MonthOccurrences(long stepMonths, DateOnly from, DateOnly to)
    {
        long monthsToFrom = (from.Year - StartTrackingDate.Year) * 12L + (from.Month - StartTrackingDate.Month);
        // Floor of the month gap; at most one step short of the first date >= from (see loop).
        long index = monthsToFrom <= 0 ? 0 : monthsToFrom / stepMonths;

        while (true)
        {
            long offset = index * stepMonths;
            if (StartTrackingDate.Year + (StartTrackingDate.Month - 1 + offset) / 12 > DateOnly.MaxValue.Year)
            {
                yield break;
            }

            DateOnly due = StartTrackingDate.AddMonths((int)offset);
            if (due > to)
            {
                yield break;
            }
            if (due >= from)
            {
                yield return due;
            }
            index++;
        }
    }
}

public static class BudgetItemErrors
{
    public static Error NotFound(Guid budgetItemId) => Error.NotFound(
        "BudgetItems.NotFound",
        $"The budget item with the Id = '{budgetItemId}' was not found");
    public static Error InvalidRecurrence(string reason) => Error.Problem(
        "BudgetItems.InvalidRecurrence",
        reason);
}
