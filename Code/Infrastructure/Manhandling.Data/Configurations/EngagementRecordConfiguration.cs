using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class EngagementRecordConfiguration : IEntityTypeConfiguration<EngagementRecord>
{
    public void Configure(EntityTypeBuilder<EngagementRecord> builder)
    {
        builder.ToTable("EngagementRecords");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.ContactMethod).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Summary).HasMaxLength(4000);
        builder.Property(e => e.Outcome).HasMaxLength(500);
    }
}

