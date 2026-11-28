using Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

internal sealed class RefreshTokenConfiguration
    : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(
        EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(r => r.Id);

        // SHA-256 as hex is always 64 characters.
        builder.Property(r => r.TokenHash)
            .HasMaxLength(64);

        builder.HasIndex(r => r.TokenHash)
            .IsUnique();

        // Not unique: one row per session per rotation.
        builder.HasIndex(r => r.UserId);
        builder.HasIndex(r => r.FamilyId);

        builder.HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId);
    }
}
