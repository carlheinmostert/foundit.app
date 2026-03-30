using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class ItemCategoryConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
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
