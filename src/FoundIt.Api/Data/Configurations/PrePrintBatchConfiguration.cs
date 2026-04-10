using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class PrePrintBatchConfiguration : IEntityTypeConfiguration<PrePrintBatch>
{
    public void Configure(EntityTypeBuilder<PrePrintBatch> builder)
    {
        builder.ToTable("pre_print_batches");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Name)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(b => b.Notes)
            .HasMaxLength(1024);

        builder.Property(b => b.RetailSku)
            .HasMaxLength(64);

        builder.Property(b => b.Status)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(b => b.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(b => b.TagVariant)
            .WithMany()
            .HasForeignKey(b => b.TagVariantId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(b => b.PrintTemplate)
            .WithMany()
            .HasForeignKey(b => b.PrintTemplateId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(b => b.Status);
        builder.HasIndex(b => b.CreatedAt);
    }
}
