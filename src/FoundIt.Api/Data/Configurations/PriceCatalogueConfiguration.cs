using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class PriceCatalogueConfiguration : IEntityTypeConfiguration<PriceCatalogue>
{
    public void Configure(EntityTypeBuilder<PriceCatalogue> builder)
    {
        builder.ToTable("price_catalogue");

        builder.HasKey(pc => pc.Id);

        builder.Property(pc => pc.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(pc => pc.Type)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(pc => pc.PrintFormat)
            .HasMaxLength(50);

        builder.Property(pc => pc.Price)
            .HasPrecision(10, 2);

        builder.Property(pc => pc.Currency)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(pc => pc.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");
    }
}
