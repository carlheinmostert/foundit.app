using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("items");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Name)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(i => i.Status)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(i => i.RewardAmount)
            .HasPrecision(10, 2);

        builder.Property(i => i.RewardCurrency)
            .HasMaxLength(3);

        builder.Property(i => i.ShowNameOnTag)
            .HasDefaultValue(true);

        builder.Property(i => i.ShowNameOnFinder)
            .HasDefaultValue(true);

        builder.Property(i => i.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        // Indexes
        builder.HasIndex(i => i.AccountId);
        builder.HasIndex(i => i.Status);
        builder.HasIndex(i => i.FamilyMemberId);

        // Many-to-many: Item <-> Category
        builder.HasMany(i => i.Categories)
            .WithMany(c => c.Items)
            .UsingEntity(
                "ItemCategory",
                l => l.HasOne(typeof(Category)).WithMany().HasForeignKey("CategoryId")
                    .OnDelete(DeleteBehavior.Cascade),
                r => r.HasOne(typeof(Item)).WithMany().HasForeignKey("ItemId")
                    .OnDelete(DeleteBehavior.Cascade),
                j =>
                {
                    j.ToTable("item_categories");
                    j.HasKey("ItemId", "CategoryId");
                    j.Property<Guid>("ItemId").HasColumnName("ItemId");
                    j.Property<Guid>("CategoryId").HasColumnName("CategoryId");
                });
    }
}
