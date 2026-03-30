using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class ItemPhotoConfiguration : IEntityTypeConfiguration<ItemPhoto>
{
    public void Configure(EntityTypeBuilder<ItemPhoto> builder)
    {
        builder.ToTable("item_photos");

        builder.HasKey(ip => ip.Id);

        builder.Property(ip => ip.Url)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(ip => ip.ThumbnailUrl)
            .HasMaxLength(500);

        builder.Property(ip => ip.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(ip => ip.Item)
            .WithMany(i => i.Photos)
            .HasForeignKey(ip => ip.ItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
