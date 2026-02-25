using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class IdentityProviderMappingConfiguration : IEntityTypeConfiguration<IdentityProviderMapping>
{
    public void Configure(EntityTypeBuilder<IdentityProviderMapping> builder)
    {
        builder.ToTable("IdentityProviderMappings");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.ProviderType).HasMaxLength(50).IsRequired();
        builder.Property(e => e.ExternalIdentifier).HasMaxLength(200).IsRequired();
        builder.Property(e => e.RoleMappings).HasColumnType("jsonb");

        builder.HasIndex(e => new { e.OrganizationId, e.ProviderType, e.ExternalIdentifier }).IsUnique();
    }
}

