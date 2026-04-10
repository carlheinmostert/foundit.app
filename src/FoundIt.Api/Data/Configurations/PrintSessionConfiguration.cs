using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class PrintSessionConfiguration : IEntityTypeConfiguration<PrintSession>
{
    public void Configure(EntityTypeBuilder<PrintSession> builder)
    {
        builder.ToTable("print_sessions");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.State)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(s => s.WatermarkToken)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(s => s.StickerCount)
            .IsRequired();

        builder.Property(s => s.ReservedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(s => s.Account)
            .WithMany()
            .HasForeignKey(s => s.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.Tag)
            .WithMany()
            .HasForeignKey(s => s.TagId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.Item)
            .WithMany()
            .HasForeignKey(s => s.ItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => s.AccountId);
        builder.HasIndex(s => new { s.State, s.ReservedAt });
    }
}
