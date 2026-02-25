using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class PlaybookStepConfiguration : IEntityTypeConfiguration<PlaybookStep>
{
    public void Configure(EntityTypeBuilder<PlaybookStep> builder)
    {
        builder.ToTable("PlaybookSteps");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(4000);
        builder.Property(e => e.Instructions).HasMaxLength(8000);

        builder.HasOne(e => e.DependsOnStep).WithMany().HasForeignKey(e => e.DependsOnStepId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(e => e.TaskInstances).WithOne(ti => ti.PlaybookStep).HasForeignKey(ti => ti.PlaybookStepId);
    }
}

