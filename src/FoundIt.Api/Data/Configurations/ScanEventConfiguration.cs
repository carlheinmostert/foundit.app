using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class ScanEventConfiguration : IEntityTypeConfiguration<ScanEvent>
{
    public void Configure(EntityTypeBuilder<ScanEvent> builder)
    {
        builder.ToTable("scan_events");

        builder.HasKey(se => se.Id);

        builder.Property(se => se.Type)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(se => se.IpAddress)
            .HasMaxLength(45);

        builder.Property(se => se.GeoLatitude)
            .HasPrecision(9, 6);

        builder.Property(se => se.GeoLongitude)
            .HasPrecision(9, 6);

        builder.Property(se => se.GeoCity)
            .HasMaxLength(100);

        builder.Property(se => se.GeoCountry)
            .HasMaxLength(100);

        builder.Property(se => se.FinderName)
            .HasMaxLength(100);

        builder.Property(se => se.FinderContact)
            .HasMaxLength(255);

        builder.Property(se => se.FinderPhotoUrl)
            .HasMaxLength(500);

        builder.Property(se => se.IsRead)
            .HasDefaultValue(false);

        builder.Property(se => se.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(se => se.TagId);

        builder.HasOne(se => se.Tag)
            .WithMany(t => t.ScanEvents)
            .HasForeignKey(se => se.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
