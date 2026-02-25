using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class ChapterConfiguration : IEntityTypeConfiguration<Chapter>
{
    public void Configure(EntityTypeBuilder<Chapter> builder)
    {
        builder.ToTable("Chapters");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Slug).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(2000);
        builder.Property(e => e.TimeZone).HasMaxLength(100);

        builder.HasIndex(e => new { e.OrganizationId, e.Slug }).IsUnique();

        builder.HasMany(e => e.Members).WithOne(u => u.HomeChapter).HasForeignKey(u => u.HomeChapterId);
        builder.HasMany(e => e.Campaigns).WithOne(c => c.Chapter).HasForeignKey(c => c.ChapterId);
        builder.HasMany(e => e.Targets).WithOne(t => t.Chapter).HasForeignKey(t => t.ChapterId);
        builder.HasMany(e => e.Sessions).WithOne(s => s.Chapter).HasForeignKey(s => s.ChapterId);
    }
}

