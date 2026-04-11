using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.Type)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(n => n.Title)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(n => n.Data)
            .HasColumnType("jsonb");

        builder.Property(n => n.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.Property(n => n.WhatsAppMessageId)
            .HasMaxLength(128);

        builder.Property(n => n.WhatsAppStatus)
            .HasMaxLength(20);

        builder.Property(n => n.WhatsAppError)
            .HasColumnType("jsonb");

        builder.HasIndex(n => new { n.AccountId, n.IsRead });

        builder.HasIndex(n => n.WhatsAppMessageId)
            .HasFilter("\"WhatsAppMessageId\" IS NOT NULL");
    }
}
