using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoundIt.Api.Data.Configurations;

public class FamilyMemberConfiguration : IEntityTypeConfiguration<FamilyMember>
{
    public void Configure(EntityTypeBuilder<FamilyMember> builder)
    {
        builder.ToTable("family_members");

        builder.HasKey(fm => fm.Id);

        builder.Property(fm => fm.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(fm => fm.DisplayName)
            .HasMaxLength(100);

        builder.Property(fm => fm.IconKey)
            .HasMaxLength(32);

        builder.Property(fm => fm.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasMany(fm => fm.Items)
            .WithOne(i => i.FamilyMember)
            .HasForeignKey(i => i.FamilyMemberId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
