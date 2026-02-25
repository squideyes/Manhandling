using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("Organizations");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Slug).HasMaxLength(100).IsRequired();
        builder.HasIndex(e => e.Slug).IsUnique();

        builder.HasMany(e => e.Chapters).WithOne(c => c.Organization).HasForeignKey(c => c.OrganizationId);
        builder.HasMany(e => e.Users).WithOne(u => u.Organization).HasForeignKey(u => u.OrganizationId);
        builder.HasMany(e => e.IdentityProviderMappings).WithOne(m => m.Organization).HasForeignKey(m => m.OrganizationId);
        builder.HasMany(e => e.AuditLogEntries).WithOne(a => a.Organization).HasForeignKey(a => a.OrganizationId);
    }
}

