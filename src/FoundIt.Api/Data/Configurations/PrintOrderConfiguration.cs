using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class PrintOrderConfiguration : IEntityTypeConfiguration<PrintOrder>
{
    public void Configure(EntityTypeBuilder<PrintOrder> builder)
    {
        builder.ToTable("print_orders");

        builder.HasKey(po => po.Id);

        builder.Property(po => po.Format)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(po => po.Status)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(po => po.TrackingNumber)
            .HasMaxLength(100);

        builder.Property(po => po.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(po => po.OrderItem)
            .WithOne(oi => oi.PrintOrder)
            .HasForeignKey<PrintOrder>(po => po.OrderItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(po => po.Tag)
            .WithMany()
            .HasForeignKey(po => po.TagId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
