using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class TargetConfiguration : IEntityTypeConfiguration<Target>
{
    public void Configure(EntityTypeBuilder<Target> builder)
    {
        builder.ToTable("Targets");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Title).HasMaxLength(200);
        builder.Property(e => e.Email).HasMaxLength(320);
        builder.Property(e => e.Phone).HasMaxLength(50);
        builder.Property(e => e.Address).HasMaxLength(500);
        builder.Property(e => e.District).HasMaxLength(100);
        builder.Property(e => e.Notes).HasMaxLength(4000);

        builder.HasMany(e => e.EngagementHistory).WithOne(er => er.Target).HasForeignKey(er => er.TargetId);
        builder.HasMany(e => e.TaskInstances).WithOne(ti => ti.Target).HasForeignKey(ti => ti.TargetId);
    }
}

