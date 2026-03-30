using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class TagOrderConfiguration : IEntityTypeConfiguration<TagOrder>
{
    public void Configure(EntityTypeBuilder<TagOrder> builder)
    {
        builder.ToTable("tag_orders");

        builder.HasKey(to => to.Id);

        builder.Property(to => to.Status)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(to => to.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(to => to.OrderItem)
            .WithOne(oi => oi.TagOrder)
            .HasForeignKey<TagOrder>(to => to.OrderItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(to => to.Tag)
            .WithMany()
            .HasForeignKey(to => to.TagId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
