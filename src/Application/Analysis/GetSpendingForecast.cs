using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Analysis;

public sealed record GetSpendingForecastQuery(
    Guid AccountId, DateOnly StartDate,
    DateOnly EndDate) : IQuery<GetSpendingForecastResult>;

/// <param name="ForecastedSpending">Money out on that date; negative for money in.</param>
/// <param name="NewBalance">Projected balance after this entry.</param>
public sealed record SpendingForecastResult(
    DateOnly ForecastDate,
    decimal ForecastedSpending,
    decimal NewBalance,
    string? Description = null,
    string? CategoryName = null,
    string? CategoryDescription = null);
public sealed record GetSpendingForecastResult(
    List<SpendingForecastResult> Forecasts);

/// <summary>
/// Projects an account's balance forward from today.
/// <list type="bullet">
/// <item>Starts from the balance of transactions dated today or earlier; those already happened.</item>
/// <item>Applies, in date order, everything still to come up to EndDate: transactions dated after
/// today, and budget item occurrences after today. Past budget occurrences are never projected,
/// because the real transactions for them are already in the balance.</item>
/// <item>If StartDate is in the future, entries before it are applied silently so the
/// "Starting Balance" row is correct for StartDate; only entries from StartDate on are listed.</item>
/// </list>
/// </summary>
internal sealed class GetSpendingForecastQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IDateTimeProvider dateTimeProvider) : IQueryHandler<
        GetSpendingForecastQuery,
        GetSpendingForecastResult>
{
    public async Task<Result<GetSpendingForecastResult>> Handle(
        GetSpendingForecastQuery query,
        CancellationToken cancellationToken)
    {
        DateOnly today = dateTimeProvider.UtcNowDateOnly;

        if (query.EndDate < query.StartDate)
            return Result.Failure<GetSpendingForecastResult>(AnalysisErrors.EndBeforeStart);
        if (query.EndDate < today)
            return Result.Failure<GetSpendingForecastResult>(AnalysisErrors.ForecastInPast);
        if (query.EndDate > (query.StartDate > today ? query.StartDate : today).AddYears(AnalysisErrors.MaxForecastYears))
            return Result.Failure<GetSpendingForecastResult>(AnalysisErrors.ForecastTooLong);

        // Load the transactions so the domain's balance rule does the calculation
        // (SQLite cannot Sum decimals).
        Account? account = await context.Accounts
            .AsNoTracking()
            .OwnedBy(userContext.UserId)
            .Include(a => a.Transactions)
                .ThenInclude(t => t.Category)
            .SingleOrDefaultAsync(a => a.AccountId == query.AccountId, cancellationToken);

        if (account is null)
        {
            return Result.Failure<GetSpendingForecastResult>(AccountErrors.NotFound(query.AccountId));
        }

        var budgetItems = await context.BudgetItems
            .AsNoTracking()
            .OwnedBy(userContext.UserId)
            .Where(b => b.AccountId == query.AccountId)
            .Include(b => b.Category)
            .ToListAsync(cancellationToken);

        DateOnly tomorrow = today.AddDays(1);

        var scheduledTransactions = account.Transactions
            .Where(t => t.Date > today && t.Date <= query.EndDate)
            .Select(t => new ForecastEntry(
                t.Date, -t.SignedAmount, t.Description, t.Category?.CategoryName, t.Category?.Description));

        var budgetOccurrences = budgetItems
            .SelectMany(b => b.OccurrencesBetween(tomorrow, query.EndDate),
                (b, due) => new ForecastEntry(
                    due, b.Amount, b.Description, b.Category?.CategoryName, b.Category?.Description));

        // OrderBy is stable: on the same date, recorded transactions come before budget items.
        List<ForecastEntry> upcoming = [.. scheduledTransactions.Concat(budgetOccurrences).OrderBy(e => e.Date)];

        decimal balance = account.BalanceAsOf(today);
        foreach (ForecastEntry entry in upcoming.Where(e => e.Date < query.StartDate))
        {
            balance -= entry.Spending;
        }

        DateOnly startingRowDate = query.StartDate > today ? query.StartDate : today;
        List<SpendingForecastResult> forecasts =
        [
            new(startingRowDate, 0m, balance, "Starting Balance")
        ];

        foreach (ForecastEntry entry in upcoming.Where(e => e.Date >= query.StartDate))
        {
            balance -= entry.Spending;
            forecasts.Add(new SpendingForecastResult(
                entry.Date,
                entry.Spending,
                balance,
                entry.Description,
                entry.CategoryName ?? string.Empty,
                entry.CategoryDescription ?? string.Empty));
        }

        return new GetSpendingForecastResult(forecasts);
    }

    /// <param name="Spending">Money out; negative for money in.</param>
    private sealed record ForecastEntry(
        DateOnly Date,
        decimal Spending,
        string Description,
        string? CategoryName,
        string? CategoryDescription);
}
