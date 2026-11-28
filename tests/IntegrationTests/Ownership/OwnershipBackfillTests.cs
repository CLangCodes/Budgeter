using Domain.Models;
using Infrastructure.Data;
using Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests.Ownership;

/// <summary>
/// Stage 1: rows created before ownership existed (owner = Guid.Empty, or a null owner on
/// user-defined categories) are hidden until <see cref="OwnershipBackfill"/> assigns them.
/// Each test owns a fresh database, because "exactly one user" is part of the rules.
/// </summary>
public sealed class OwnershipBackfillTests
{
    [Fact]
    public async Task Legacy_rows_go_to_the_only_user()
    {
        using var factory = new BudgetBuddyFactory();
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        LegacyRows legacy = await SeedLegacyRowsAsync(factory);

        Assert.Empty(await user.Client.GetIdsAsync("/v1/accounts", "accounts", "accountId"));

        await OwnershipBackfill.RunAsync(factory.Services);

        await AssertOwnsAsync(user, legacy);
    }

    [Fact]
    public async Task Legacy_rows_go_to_the_configured_owner_when_several_users_exist()
    {
        const string legacyEmail = "legacy-owner@example.test";
        using var factory = BudgetBuddyFactory.WithSettings(new Dictionary<string, string>
        {
            [OwnershipBackfill.LegacyOwnerEmailKey] = legacyEmail
        });
        AuthenticatedClient bystander = await factory.RegisterAndLoginAsync();
        AuthenticatedClient legacyOwner = await factory.RegisterAndLoginAsync(legacyEmail);
        LegacyRows legacy = await SeedLegacyRowsAsync(factory);

        await OwnershipBackfill.RunAsync(factory.Services);

        await AssertOwnsAsync(legacyOwner, legacy);
        Assert.Empty(await bystander.Client.GetIdsAsync("/v1/accounts", "accounts", "accountId"));
        Assert.DoesNotContain(legacy.CategoryId.ToString(),
            await bystander.Client.GetIdsAsync("/v1/categories/", "categories", "categoryId"));
    }

    [Fact]
    public async Task Legacy_rows_stay_hidden_when_no_owner_can_be_determined()
    {
        using var factory = new BudgetBuddyFactory();
        AuthenticatedClient first = await factory.RegisterAndLoginAsync();
        AuthenticatedClient second = await factory.RegisterAndLoginAsync();
        LegacyRows legacy = await SeedLegacyRowsAsync(factory);

        await OwnershipBackfill.RunAsync(factory.Services);

        foreach (AuthenticatedClient user in new[] { first, second })
        {
            Assert.Empty(await user.Client.GetIdsAsync("/v1/accounts", "accounts", "accountId"));
            Assert.Empty(await user.Client.GetIdsAsync("/v1/transactions", "transactionDetails", "id"));
            Assert.DoesNotContain(legacy.CategoryId.ToString(),
                await user.Client.GetIdsAsync("/v1/categories/", "categories", "categoryId"));
        }
    }

    [Fact]
    public async Task Transactions_follow_their_accounts_existing_owner()
    {
        using var factory = new BudgetBuddyFactory();
        AuthenticatedClient owner = await factory.RegisterAndLoginAsync();
        AuthenticatedClient other = await factory.RegisterAndLoginAsync();
        Guid ownedAccount = await owner.Client.CreateAccountAsync();

        // A legacy transaction on an account that already has an owner.
        int transactionId;
        using (IServiceScope scope = factory.Services.CreateScope())
        {
            BBDbContext context = scope.ServiceProvider.GetRequiredService<BBDbContext>();
            Transaction legacy = Transaction.Create(
                Guid.Empty, TransactionType.Expense, ownedAccount, "Legacy", 5m, new DateOnly(2026, 1, 1), null).Value;
            context.Transactions.Add(legacy);
            await context.SaveChangesAsync();
            transactionId = legacy.Id;
        }

        await OwnershipBackfill.RunAsync(factory.Services);

        Assert.Contains(transactionId.ToString(),
            await owner.Client.GetIdsAsync("/v1/transactions", "transactionDetails", "id"));
        Assert.DoesNotContain(transactionId.ToString(),
            await other.Client.GetIdsAsync("/v1/transactions", "transactionDetails", "id"));
    }

    private sealed record LegacyRows(Guid AccountId, int TransactionId, Guid BudgetItemId, Guid CategoryId);

    /// <summary>Writes rows exactly as the Ownership migration leaves pre-existing data.</summary>
    private static async Task<LegacyRows> SeedLegacyRowsAsync(BudgetBuddyFactory factory)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        BBDbContext context = scope.ServiceProvider.GetRequiredService<BBDbContext>();

        Account account = Account.Create(Guid.Empty, "Legacy", AccountType.Checking, 50m, new DateOnly(2026, 1, 1));
        Category category = Category.Create(Guid.Empty, "LEGACY", "Legacy custom", string.Empty);
        context.Accounts.Add(account);
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        Transaction transaction = Transaction.Create(
            Guid.Empty, TransactionType.Expense, account.AccountId, "Legacy", 5m, new DateOnly(2026, 1, 2), category.CategoryId).Value;
        BudgetItem budgetItem = BudgetItem.Create(
            Guid.Empty, category.CategoryId, account.AccountId, "Legacy", string.Empty,
            RecurrenceUnit.Month, 1, new DateOnly(2026, 1, 1), null, 10m).Value;
        context.Transactions.Add(transaction);
        context.BudgetItems.Add(budgetItem);
        await context.SaveChangesAsync();

        // Pre-ownership user-defined categories have a null owner, not Guid.Empty.
        await context.Categories
            .Where(c => c.CategoryId == category.CategoryId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.OwnerId, (Guid?)null));

        return new LegacyRows(account.AccountId, transaction.Id, budgetItem.BudgetItemId, category.CategoryId);
    }

    private static async Task AssertOwnsAsync(AuthenticatedClient user, LegacyRows legacy)
    {
        Assert.Contains(legacy.AccountId.ToString(),
            await user.Client.GetIdsAsync("/v1/accounts", "accounts", "accountId"));
        Assert.Contains(legacy.TransactionId.ToString(),
            await user.Client.GetIdsAsync("/v1/transactions", "transactionDetails", "id"));
        Assert.Contains(legacy.BudgetItemId.ToString(),
            await user.Client.GetIdsAsync("/v1/budgets", "budgetItems", "budgetItemId"));
        Assert.Contains(legacy.CategoryId.ToString(),
            await user.Client.GetIdsAsync("/v1/categories/", "categories", "categoryId"));
    }
}
