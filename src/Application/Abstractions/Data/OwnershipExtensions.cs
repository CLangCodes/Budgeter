using Domain.Models;

namespace Application.Abstractions.Data;

/// <summary>
/// Row-level access rules. Every handler that touches user data must start its query
/// from one of these so a caller can only ever see or change their own rows.
/// Rows that belong to someone else are indistinguishable from rows that don't exist.
/// </summary>
public static class OwnershipExtensions
{
    public static IQueryable<Account> OwnedBy(this IQueryable<Account> accounts, Guid userId) =>
        accounts.Where(a => a.OwnerId == userId);

    public static IQueryable<Transaction> OwnedBy(this IQueryable<Transaction> transactions, Guid userId) =>
        transactions.Where(t => t.OwnerId == userId);

    public static IQueryable<BudgetItem> OwnedBy(this IQueryable<BudgetItem> budgetItems, Guid userId) =>
        budgetItems.Where(b => b.OwnerId == userId);

    /// <summary>
    /// System (PFCv2) categories are visible to everyone; user-defined categories only to their owner.
    /// Keyed on <see cref="Category.IsUserDefined"/> rather than a null owner so that legacy
    /// user-defined rows awaiting backfill are hidden, not shared.
    /// </summary>
    public static IQueryable<Category> VisibleTo(this IQueryable<Category> categories, Guid userId) =>
        categories.Where(c => !c.IsUserDefined || c.OwnerId == userId);
}
