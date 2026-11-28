using Domain.Models;
using Infrastructure.Data;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Extensions;

/// <summary>
/// Assigns an owner to rows created before per-user ownership existed.
/// <para>
/// The <c>Ownership</c> migration gives legacy accounts, transactions and budget items an
/// <see cref="Guid.Empty"/> owner and legacy user-defined categories a null owner. Those rows
/// are invisible to every user until this runs. Idempotent and cheap once nothing is left,
/// so it is safe to run on every startup.
/// </para>
/// <para>
/// Who receives legacy rows, in order:
/// <list type="number">
/// <item>the user whose email is configured at <c>Ownership:LegacyOwnerEmail</c>;</item>
/// <item>otherwise, the only user, if exactly one exists.</item>
/// </list>
/// With neither, rows stay hidden and a warning is logged. Transactions and budget items
/// always follow their account's owner first, so only account-less rows need the fallback.
/// </para>
/// </summary>
public static class OwnershipBackfill
{
    public const string LegacyOwnerEmailKey = "Ownership:LegacyOwnerEmail";

    public static async Task BackfillOwnershipAsync(this IApplicationBuilder app)
    {
        await RunAsync(app.ApplicationServices);
    }

    public static async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = services.CreateScope();
        IServiceProvider provider = scope.ServiceProvider;
        BBDbContext context = provider.GetRequiredService<BBDbContext>();
        ILogger logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(OwnershipBackfill));

        // 1. Rows that can inherit an owner from their (already owned) account.
        var ownedAccounts = await context.Accounts
            .Where(a => a.OwnerId != Guid.Empty)
            .Select(a => new { a.AccountId, a.OwnerId })
            .ToListAsync(cancellationToken);

        bool anyOrphans = await HasOrphansAsync(context, cancellationToken);
        if (!anyOrphans)
        {
            return;
        }

        foreach (var account in ownedAccounts)
        {
            await AssignAccountChildrenAsync(context, account.AccountId, account.OwnerId, cancellationToken);
        }

        if (!await HasOrphansAsync(context, cancellationToken))
        {
            return;
        }

        // 2. Everything else goes to the legacy owner, if one can be determined.
        Guid? legacyOwner = await ResolveLegacyOwnerAsync(provider, logger, cancellationToken);
        if (legacyOwner is not { } owner)
        {
            logger.LogWarning(
                "Ownership backfill: legacy rows have no owner and stay hidden. Set {Key} to the email of the user who should own them.",
                LegacyOwnerEmailKey);
            return;
        }

        int accounts = await context.Accounts
            .Where(a => a.OwnerId == Guid.Empty)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.OwnerId, owner), cancellationToken);

        // Children of the accounts just assigned follow them; any left are account-less.
        await AssignAccountChildrenAsync(context, accountId: null, owner, cancellationToken);

        int categories = await context.Categories
            .Where(c => c.IsUserDefined && c.OwnerId == null)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.OwnerId, (Guid?)owner), cancellationToken);

        logger.LogInformation(
            "Ownership backfill: assigned {Accounts} accounts and {Categories} categories (plus their transactions and budget items) to user {UserId}.",
            accounts, categories, owner);
    }

    /// <summary>
    /// Gives ownerless transactions and budget items to <paramref name="ownerId"/>.
    /// With an <paramref name="accountId"/>, only that account's rows; without one, all remaining rows.
    /// </summary>
    private static async Task AssignAccountChildrenAsync(
        BBDbContext context, Guid? accountId, Guid ownerId, CancellationToken cancellationToken)
    {
        IQueryable<Transaction> transactions = context.Transactions.Where(t => t.OwnerId == Guid.Empty);
        IQueryable<BudgetItem> budgetItems = context.BudgetItems.Where(b => b.OwnerId == Guid.Empty);

        if (accountId is { } id)
        {
            transactions = transactions.Where(t => t.AccountId == id);
            budgetItems = budgetItems.Where(b => b.AccountId == id);
        }

        await transactions.ExecuteUpdateAsync(s => s.SetProperty(t => t.OwnerId, ownerId), cancellationToken);
        await budgetItems.ExecuteUpdateAsync(s => s.SetProperty(b => b.OwnerId, ownerId), cancellationToken);
    }

    private static async Task<bool> HasOrphansAsync(BBDbContext context, CancellationToken cancellationToken) =>
        await context.Accounts.AnyAsync(a => a.OwnerId == Guid.Empty, cancellationToken)
        || await context.Transactions.AnyAsync(t => t.OwnerId == Guid.Empty, cancellationToken)
        || await context.BudgetItems.AnyAsync(b => b.OwnerId == Guid.Empty, cancellationToken)
        || await context.Categories.AnyAsync(c => c.IsUserDefined && c.OwnerId == null, cancellationToken);

    private static async Task<Guid?> ResolveLegacyOwnerAsync(
        IServiceProvider provider, ILogger logger, CancellationToken cancellationToken)
    {
        UserManager<ApplicationUser> userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        string? email = provider.GetRequiredService<IConfiguration>()[LegacyOwnerEmailKey];

        if (!string.IsNullOrWhiteSpace(email))
        {
            ApplicationUser? configured = await userManager.FindByEmailAsync(email);
            if (configured is null)
            {
                logger.LogError("Ownership backfill: {Key} is set but no user has that email.", LegacyOwnerEmailKey);
            }
            return configured?.Id;
        }

        List<Guid> users = await userManager.Users
            .Select(u => u.Id)
            .Take(2)
            .ToListAsync(cancellationToken);

        return users.Count == 1 ? users[0] : null;
    }
}
