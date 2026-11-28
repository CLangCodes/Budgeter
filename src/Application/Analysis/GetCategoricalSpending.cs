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

public sealed record CategoricalSpending(
    string CategoryName,
    decimal TotalAmount
);
public sealed record CategoricalSpendingResult(
    List<CategoricalSpending> SpendingByCategory
);

internal class GetCategoricalSpendingQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext) 
    : IQueryHandler<GetCategoricalSpendingQuery, CategoricalSpendingResult>
{
    public async Task<Result<CategoricalSpendingResult>> Handle(GetCategoricalSpendingQuery query, CancellationToken cancellationToken)
    {
        bool accountExists = await context.Accounts
            .OwnedBy(userContext.UserId)
            .AnyAsync(a => a.AccountId == query.AccountId, cancellationToken);
        if (!accountExists)
        {
            return Result.Failure<CategoricalSpendingResult>(AccountErrors.NotFound(query.AccountId));
        }

        var spendingByCategory = await context.Transactions
            .OwnedBy(userContext.UserId)
            .Where(t => t.AccountId == query.AccountId && t.Date >= query.StartDate && t.Date <= query.EndDate)
            .GroupBy(t => t.Category!.CategoryName)
            .Select(g => new CategoricalSpending(
                CategoryName: g.Key ?? "Uncategorized",
                TotalAmount: g.Sum(t => t.Amount)
            ))
            .ToListAsync(cancellationToken);

        return new CategoricalSpendingResult(spendingByCategory);
    }
}
