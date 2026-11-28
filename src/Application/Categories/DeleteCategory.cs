using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Categories;

public sealed record DeleteCategoryCommand(Guid CategoryId) : ICommand;
internal sealed class DeleteCategoryCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : ICommandHandler<DeleteCategoryCommand>
{
    public async Task<Result> Handle(DeleteCategoryCommand command, CancellationToken cancellationToken)
    {
        Category? category = await context.Categories
            .VisibleTo(userContext.UserId)
            .SingleOrDefaultAsync(
            g => g.CategoryId == command.CategoryId, cancellationToken);

        if (category is null)
            {return Result.Failure(CategoryErrors.NotFound(command.CategoryId));}
        Result canDelete = category.CanDelete();
        if (canDelete.IsFailure)
            {return canDelete;}

        bool inUse =
            await context.Transactions.AnyAsync(t => t.CategoryId == category.CategoryId, cancellationToken)
            || await context.BudgetItems.AnyAsync(b => b.CategoryId == category.CategoryId, cancellationToken);
        if (inUse)
            {return Result.Failure(CategoryErrors.InUse(category.CategoryId));}
        context.Categories.Remove(category);
        
        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}