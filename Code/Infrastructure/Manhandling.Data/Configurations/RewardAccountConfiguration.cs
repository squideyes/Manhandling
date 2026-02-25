using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class RewardAccountConfiguration : IEntityTypeConfiguration<RewardAccount>
{
    public void Configure(EntityTypeBuilder<RewardAccount> builder)
    {
        builder.ToTable("RewardAccounts");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Badges).HasColumnType("jsonb");

        builder.HasIndex(e => e.UserId).IsUnique();

        builder.HasMany(e => e.FulfillmentOrders).WithOne(fo => fo.RewardAccount).HasForeignKey(fo => fo.RewardAccountId);
    }
}

