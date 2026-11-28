using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.HasKey(a => a.AccountId);

        // Rows created before ownership existed get Guid.Empty (no such user) from the
        // migration and stay hidden until OwnershipBackfill assigns them.
        builder.HasIndex(a => a.OwnerId);

        builder.Property(a => a.AccountType)
            .HasConversion<string>();

        // SQLite stores decimal as TEXT; store as REAL so it can be sorted/aggregated.
        builder.Property(a => a.StartingBalance)
            .HasConversion<double>();

        builder.HasMany(ac => ac.Transactions)
            .WithOne()
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
            
        builder.HasMany(ac => ac.BudgetItems)
            .WithOne()
            .HasForeignKey(bi => bi.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
