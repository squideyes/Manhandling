using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class CampaignConfiguration : IEntityTypeConfiguration<Campaign>
{
    public void Configure(EntityTypeBuilder<Campaign> builder)
    {
        builder.ToTable("Campaigns");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(4000);

        builder.HasOne(e => e.Playbook).WithOne(p => p.Campaign).HasForeignKey<Playbook>(p => p.CampaignId);
        builder.HasMany(e => e.CampaignTargets).WithOne(ct => ct.Campaign).HasForeignKey(ct => ct.CampaignId);
        builder.HasMany(e => e.Participants).WithOne(cp => cp.Campaign).HasForeignKey(cp => cp.CampaignId);
    }
}

