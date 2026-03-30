using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class AuthProviderConfiguration : IEntityTypeConfiguration<AuthProvider>
{
    public void Configure(EntityTypeBuilder<AuthProvider> builder)
    {
        builder.ToTable("auth_providers");

        builder.HasKey(ap => ap.Id);

        builder.Property(ap => ap.Provider)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(ap => ap.ProviderAccountId)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(ap => ap.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(ap => new { ap.Provider, ap.ProviderAccountId })
            .IsUnique();
    }
}
