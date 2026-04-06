using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class TagVariantConfiguration : IEntityTypeConfiguration<TagVariant>
{
    public void Configure(EntityTypeBuilder<TagVariant> builder)
    {
        builder.ToTable("tag_variants");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(v => v.Description)
            .HasMaxLength(500);

        builder.Property(v => v.ConfigJson)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(v => v.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.Property(v => v.UpdatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(v => v.Name)
            .IsUnique();
    }
}
