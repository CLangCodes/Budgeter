using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

internal sealed class BudgetItemConfiguration : IEntityTypeConfiguration<BudgetItem>
{
    public void Configure(EntityTypeBuilder<BudgetItem> builder)
    {
        builder.HasKey(e => e.BudgetItemId);

        // Rows created before ownership existed get Guid.Empty (no such user) from the
        // migration and stay hidden until OwnershipBackfill assigns them.
        builder.HasIndex(e => e.OwnerId);

        builder.Property(e => e.RecurrenceUnit)
            .HasConversion<string>();

        builder.HasOne(b => b.Category)
            .WithMany()
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
