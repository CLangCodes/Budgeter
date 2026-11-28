using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Transactions;

public sealed record CreateTransactionCommand(
    TransactionType TransactionType,
    Guid AccountId,
    string Description,
    decimal Amount,
    DateOnly Date,
    Guid? CategoryId) : ICommand<int>;

internal sealed class CreateTransactionCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext
) : ICommandHandler<CreateTransactionCommand, int>
{
    public async Task<Result<int>> Handle(CreateTransactionCommand command, CancellationToken cancellationToken)
    {
        bool accountOwned = await context.Accounts
            .OwnedBy(userContext.UserId)
            .AnyAsync(a => a.AccountId == command.AccountId, cancellationToken);
        if (!accountOwned)
            {return Result.Failure<int>(AccountErrors.NotFound(command.AccountId));}

        if (command.CategoryId is { } categoryId)
        {
            bool categoryVisible = await context.Categories
                .VisibleTo(userContext.UserId)
                .AnyAsync(c => c.CategoryId == categoryId, cancellationToken);
            if (!categoryVisible)
                {return Result.Failure<int>(CategoryErrors.NotFound(categoryId));}
        }

        Result<Transaction> created = Transaction.Create(
            userContext.UserId,
            command.TransactionType,
            command.AccountId,
            command.Description ?? string.Empty,
            command.Amount,
            command.Date,
            command.CategoryId
        );
        if (created.IsFailure)
            {return Result.Failure<int>(created.Error);}

        Transaction transaction = created.Value;
        context.Transactions.Add(transaction);
        await context.SaveChangesAsync(cancellationToken);
        return transaction.Id;
    }
}