using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class ProductTemplateConfiguration : IEntityTypeConfiguration<ProductTemplate>
{
    public void Configure(EntityTypeBuilder<ProductTemplate> builder)
    {
        builder.ToTable("product_templates");

        builder.HasKey(pt => pt.Id);

        builder.Property(pt => pt.Price)
            .HasPrecision(10, 2);

        builder.Property(pt => pt.Currency)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(pt => pt.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");
    }
}
