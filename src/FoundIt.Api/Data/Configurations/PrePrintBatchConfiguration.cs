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

        builder.Property(b => b.Shape).HasMaxLength(16).HasDefaultValue("Square");
        builder.Property(b => b.Orientation).HasMaxLength(16).HasDefaultValue("Portrait");
        builder.Property(b => b.PaperWidthMm).HasDefaultValue(210m);
        builder.Property(b => b.PaperHeightMm).HasDefaultValue(297m);
        builder.Property(b => b.Cols).HasDefaultValue(4);
        builder.Property(b => b.Rows).HasDefaultValue(6);
        builder.Property(b => b.CellWidthMm).HasDefaultValue(40m);
        builder.Property(b => b.CellHeightMm).HasDefaultValue(40m);
        builder.Property(b => b.TopMarginMm).HasDefaultValue(8m);
        builder.Property(b => b.LeftMarginMm).HasDefaultValue(8m);
        builder.Property(b => b.HorizontalGapMm).HasDefaultValue(0m);
        builder.Property(b => b.VerticalGapMm).HasDefaultValue(0m);

        builder.HasIndex(b => b.Status);
        builder.HasIndex(b => b.CreatedAt);
    }
}
