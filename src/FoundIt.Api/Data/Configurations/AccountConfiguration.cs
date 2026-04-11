using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Email)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(a => a.DisplayName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.PasswordHash)
            .HasMaxLength(255);

        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(a => a.NotificationPrefs)
            .HasColumnType("jsonb");

        builder.Property(a => a.WhatsAppNumber)
            .HasMaxLength(20);

        builder.Property(a => a.WhatsAppVerifyCode)
            .HasMaxLength(6);

        builder.Property(a => a.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(a => a.Email)
            .IsUnique();

        builder.HasQueryFilter(a => a.DeletedAt == null);

        builder.HasMany(a => a.AuthProviders)
            .WithOne(ap => ap.Account)
            .HasForeignKey(ap => ap.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.FamilyMembers)
            .WithOne(fm => fm.Account)
            .HasForeignKey(fm => fm.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Items)
            .WithOne(i => i.Account)
            .HasForeignKey(i => i.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Categories)
            .WithOne(c => c.Account)
            .HasForeignKey(c => c.AccountId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Orders)
            .WithOne(o => o.Account)
            .HasForeignKey(o => o.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Tags)
            .WithOne(t => t.Account)
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Notifications)
            .WithOne(n => n.Account)
            .HasForeignKey(n => n.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
