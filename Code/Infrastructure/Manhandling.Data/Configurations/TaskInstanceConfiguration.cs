using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class TaskInstanceConfiguration : IEntityTypeConfiguration<TaskInstance>
{
    public void Configure(EntityTypeBuilder<TaskInstance> builder)
    {
        builder.ToTable("TaskInstances");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.CompletionMethod).HasMaxLength(100);
        builder.Property(e => e.CompletionNotes).HasMaxLength(4000);
        builder.Property(e => e.CompletionArtifacts).HasColumnType("jsonb");

        builder.HasIndex(e => new { e.CampaignId, e.PlaybookStepId, e.TargetId }).IsUnique();
    }
}

