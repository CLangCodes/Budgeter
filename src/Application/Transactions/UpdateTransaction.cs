using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Transactions;

public sealed record UpdateTransactionCommand(
    int TransactionId,
    Guid AccountId,
    TransactionType TransactionType, 
    string Description, 
    decimal Amount, 
    DateOnly Date, 
    Guid? CategoryId
) : ICommand;

internal sealed class UpdateTransactionCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext) : ICommandHandler<UpdateTransactionCommand>
{
    public async Task<Result> Handle(UpdateTransactionCommand command, CancellationToken cancellationToken)
    {
        var transaction = await context.Transactions
            .OwnedBy(userContext.UserId)
            .SingleOrDefaultAsync(g => g.Id == command.TransactionId, cancellationToken);

        if (transaction is null)
            {return Result.Failure(TransactionErrors.NotFound(command.TransactionId));}

        bool accountOwned = await context.Accounts
            .OwnedBy(userContext.UserId)
            .AnyAsync(a => a.AccountId == command.AccountId, cancellationToken);
        if (!accountOwned)
            {return Result.Failure(AccountErrors.NotFound(command.AccountId));}

        if (command.CategoryId is { } categoryId)
        {
            bool categoryVisible = await context.Categories
                .VisibleTo(userContext.UserId)
                .AnyAsync(c => c.CategoryId == categoryId, cancellationToken);
            if (!categoryVisible)
                {return Result.Failure(CategoryErrors.NotFound(categoryId));}
        }

        Result update = transaction.Update(
            command.TransactionType,
            command.AccountId,
            command.Description,
            command.Amount,
            command.Date,
            command.CategoryId
            );
        if (update.IsFailure)
            {return update;}

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}