using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.ToTable("tags");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.OpaqueId)
            .IsRequired()
            .HasMaxLength(21);

        builder.Property(t => t.Status)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(t => t.Mode)
            .IsRequired()
            .HasConversion<string>()
            .HasDefaultValue(TagMode.SelfPrint);

        builder.Property(t => t.QrCodeUrl)
            .HasMaxLength(512);

        builder.Property(t => t.PrintCount)
            .HasDefaultValue(0);

        builder.Property(t => t.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(t => t.OpaqueId)
            .IsUnique();

        builder.HasIndex(t => t.ItemId)
            .IsUnique()
            .HasFilter("\"ItemId\" IS NOT NULL");

        builder.HasIndex(t => new { t.Mode, t.Status });
        builder.HasIndex(t => t.PrePrintBatchId);

        builder.HasOne(t => t.Item)
            .WithOne(i => i.Tag)
            .HasForeignKey<Tag>(t => t.ItemId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.Account)
            .WithMany(a => a.Tags)
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.PrePrintBatch)
            .WithMany(b => b.Tags)
            .HasForeignKey(t => t.PrePrintBatchId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
