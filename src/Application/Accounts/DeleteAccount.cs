using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Accounts;

public sealed record DeleteAccountCommand(Guid AccountId) : ICommand;

internal sealed class DeleteAccountCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : ICommandHandler<DeleteAccountCommand>
{
    public async Task<Result> Handle(DeleteAccountCommand command, CancellationToken cancellationToken)
    {
        Account? account = await context.Accounts
            .OwnedBy(userContext.UserId)
            .SingleOrDefaultAsync(
            a => a.AccountId == command.AccountId, cancellationToken);

        if (account is null)
            {return Result.Failure(AccountErrors.NotFound(command.AccountId));}

        // Not owner-filtered on purpose: any reference blocks the delete at the database.
        bool hasDependents =
            await context.Transactions.AnyAsync(t => t.AccountId == account.AccountId, cancellationToken)
            || await context.BudgetItems.AnyAsync(b => b.AccountId == account.AccountId, cancellationToken);
        if (hasDependents)
            {return Result.Failure(AccountErrors.HasDependents(account.AccountId));}

        context.Accounts.Remove(account);

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
