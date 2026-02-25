using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class LinkedIdentityConfiguration : IEntityTypeConfiguration<LinkedIdentity>
{
    public void Configure(EntityTypeBuilder<LinkedIdentity> builder)
    {
        builder.ToTable("LinkedIdentities");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.ExternalUserId).HasMaxLength(200).IsRequired();
        builder.Property(e => e.ExternalUsername).HasMaxLength(200);
        builder.Property(e => e.VerifiedEmail).HasMaxLength(320);
        builder.Property(e => e.ProviderMetadata).HasColumnType("jsonb");

        builder.HasIndex(e => new { e.ProviderType, e.ExternalUserId }).IsUnique();
    }
}

