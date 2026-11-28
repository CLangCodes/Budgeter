using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Analysis;

public sealed record GetCategoricalSpendingQuery(
    Guid AccountId,
    DateOnly StartDate,
    DateOnly EndDate
) : IQuery<CategoricalSpendingResult>;

/// <param name="CategoryId">Null for uncategorized spending.</param>
public sealed record CategoricalSpending(
    Guid? CategoryId,
    string CategoryName,
    decimal TotalAmount
);
public sealed record CategoricalSpendingResult(
    List<CategoricalSpending> SpendingByCategory
);

/// <summary>
/// Expense totals per category for one account over an inclusive date range, largest first.
/// Income is excluded: it isn't spending.
/// </summary>
internal sealed class GetCategoricalSpendingQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : IQueryHandler<GetCategoricalSpendingQuery, CategoricalSpendingResult>
{
    public async Task<Result<CategoricalSpendingResult>> Handle(GetCategoricalSpendingQuery query, CancellationToken cancellationToken)
    {
        if (query.EndDate < query.StartDate)
        {
            return Result.Failure<CategoricalSpendingResult>(AnalysisErrors.EndBeforeStart);
        }

        bool accountExists = await context.Accounts
            .OwnedBy(userContext.UserId)
            .AnyAsync(a => a.AccountId == query.AccountId, cancellationToken);
        if (!accountExists)
        {
            return Result.Failure<CategoricalSpendingResult>(AccountErrors.NotFound(query.AccountId));
        }

        // SQLite cannot Sum decimals, so filter in SQL and aggregate in memory.
        var expenses = await context.Transactions
            .AsNoTracking()
            .OwnedBy(userContext.UserId)
            .Where(t => t.AccountId == query.AccountId
                && t.TransactionType == TransactionType.Expense
                && t.Date >= query.StartDate
                && t.Date <= query.EndDate)
            .Select(t => new
            {
                t.CategoryId,
                CategoryName = t.Category != null ? t.Category.CategoryName : null,
                t.Amount
            })
            .ToListAsync(cancellationToken);

        // Grouped by id, not name: two categories that share a name stay separate.
        List<CategoricalSpending> spendingByCategory = [.. expenses
            .GroupBy(e => e.CategoryId)
            .Select(g => new CategoricalSpending(
                g.Key,
                g.First().CategoryName ?? "Uncategorized",
                g.Sum(e => e.Amount)))
            .OrderByDescending(s => s.TotalAmount)];

        return new CategoricalSpendingResult(spendingByCategory);
    }
}
