using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class PrintTemplateConfiguration : IEntityTypeConfiguration<PrintTemplate>
{
    public void Configure(EntityTypeBuilder<PrintTemplate> builder)
    {
        builder.ToTable("print_templates");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.Shape)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(t => t.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasMany(t => t.ProductTemplates)
            .WithOne(pt => pt.PrintTemplate)
            .HasForeignKey(pt => pt.PrintTemplateId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
