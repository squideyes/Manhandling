using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.DisplayName).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Email).HasMaxLength(320);
        builder.Property(e => e.AvatarUrl).HasMaxLength(2000);
        builder.Property(e => e.SkillTags).HasColumnType("jsonb");
        builder.Property(e => e.NotificationPreferences).HasColumnType("jsonb");

        builder.HasIndex(e => new { e.OrganizationId, e.Email });

        builder.HasMany(e => e.LinkedIdentities).WithOne(li => li.User).HasForeignKey(li => li.UserId);
        builder.HasOne(e => e.RewardAccount).WithOne(ra => ra.User).HasForeignKey<RewardAccount>(ra => ra.UserId);
        builder.HasMany(e => e.AvailabilityWindows).WithOne(aw => aw.User).HasForeignKey(aw => aw.UserId);
        builder.HasMany(e => e.AssignedTasks).WithOne(ti => ti.AssignedTo).HasForeignKey(ti => ti.AssignedToUserId);
    }
}

