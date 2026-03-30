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

        builder.Property(t => t.QrCodeUrl)
            .HasMaxLength(512);

        builder.Property(t => t.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(t => t.OpaqueId)
            .IsUnique();

        builder.HasIndex(t => t.ItemId)
            .IsUnique();

        builder.HasOne(t => t.Item)
            .WithOne(i => i.Tag)
            .HasForeignKey<Tag>(t => t.ItemId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
