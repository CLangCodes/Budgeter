using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Transactions;
public sealed record CreateTransactionCommand(
    List<CreateTransactionDetail> Requests) : ICommand<List<int>>;

public sealed record CreateTransactionDetail(
    TransactionType TransactionType,
    Guid AccountId,
    string Description,
    decimal Amount,
    DateOnly Date,
    Guid? CategoryId) : ICommand<int>;

internal sealed class CreateTransactionCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext
) : ICommandHandler<CreateTransactionCommand, List<int>>
{
    public async Task<Result<List<int>>> Handle(CreateTransactionCommand command, CancellationToken cancellationToken)
    {
        var newTransactions = new List<Transaction>();
        var transactionIds = new List<int>();

        foreach (var request in command.Requests)
        {
            bool accountOwned = await context.Accounts
                .OwnedBy(userContext.UserId)
                .AnyAsync(a => a.AccountId == request.AccountId, cancellationToken);
            if (!accountOwned)
            { return Result.Failure<List<int>>(AccountErrors.NotFound(request.AccountId)); }

            if (request.CategoryId is { } categoryId)
            {
                bool categoryVisible = await context.Categories
                    .VisibleTo(userContext.UserId)
                    .AnyAsync(c => c.CategoryId == categoryId, cancellationToken);
                if (!categoryVisible)
                { return Result.Failure<List<int>>(CategoryErrors.NotFound(categoryId)); }
            }

            Result<Transaction> created = Transaction.Create(
                userContext.UserId,
                request.TransactionType,
                request.AccountId,
                request.Description ?? string.Empty,
                request.Amount,
                request.Date,
                request.CategoryId
            );
            if (created.IsFailure)
            { return Result.Failure<List<int>>(created.Error); }

            Transaction transaction = created.Value;
            await context.Transactions.AddAsync(transaction, cancellationToken);
            newTransactions.Add(transaction);
            }

        await context.SaveChangesAsync(cancellationToken);

        return newTransactions.Select(t => t.Id).ToList();
    }
}