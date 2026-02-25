using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Manhandling.Data.Configurations;

public class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("Sessions");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Title).HasMaxLength(300).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(4000);
        builder.Property(e => e.MeetingUrl).HasMaxLength(2000);
        builder.Property(e => e.MeetingProvider).HasMaxLength(100);
        builder.Property(e => e.MeetingProviderMetadata).HasColumnType("jsonb");
        builder.Property(e => e.Notes).HasMaxLength(8000);

        builder.HasOne(e => e.Host).WithMany().HasForeignKey(e => e.HostUserId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(e => e.Participants).WithOne(sp => sp.Session).HasForeignKey(sp => sp.SessionId);
    }
}

