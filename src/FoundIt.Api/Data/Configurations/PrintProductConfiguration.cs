using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class PrintProductConfiguration : IEntityTypeConfiguration<PrintProduct>
{
    public void Configure(EntityTypeBuilder<PrintProduct> builder)
    {
        builder.ToTable("print_products");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.Description)
            .HasMaxLength(500);

        builder.Property(p => p.ImageUrl)
            .HasMaxLength(500);

        builder.Property(p => p.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasMany(p => p.ProductCategories)
            .WithOne(pc => pc.PrintProduct)
            .HasForeignKey(pc => pc.PrintProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.ProductTemplates)
            .WithOne(pt => pt.PrintProduct)
            .HasForeignKey(pt => pt.PrintProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
