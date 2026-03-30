using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class CreditBundleConfiguration : IEntityTypeConfiguration<CreditBundle>
{
    public void Configure(EntityTypeBuilder<CreditBundle> builder)
    {
        builder.ToTable("credit_bundles");

        builder.HasKey(cb => cb.Id);

        builder.Property(cb => cb.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(cb => cb.Price)
            .HasPrecision(10, 2);

        builder.Property(cb => cb.Currency)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(cb => cb.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");
    }
}
