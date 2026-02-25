using Manhandling.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Manhandling.Data;

public class ManhandlingDbContext(DbContextOptions<ManhandlingDbContext> options) : DbContext(options)
{
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Chapter> Chapters => Set<Chapter>();
    public DbSet<User> Users => Set<User>();
    public DbSet<LinkedIdentity> LinkedIdentities => Set<LinkedIdentity>();
    public DbSet<IdentityProviderMapping> IdentityProviderMappings => Set<IdentityProviderMapping>();
    public DbSet<Target> Targets => Set<Target>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<CampaignTarget> CampaignTargets => Set<CampaignTarget>();
    public DbSet<CampaignParticipant> CampaignParticipants => Set<CampaignParticipant>();
    public DbSet<Playbook> Playbooks => Set<Playbook>();
    public DbSet<PlaybookStep> PlaybookSteps => Set<PlaybookStep>();
    public DbSet<TaskInstance> TaskInstances => Set<TaskInstance>();
    public DbSet<EngagementRecord> EngagementRecords => Set<EngagementRecord>();
    public DbSet<RewardAccount> RewardAccounts => Set<RewardAccount>();
    public DbSet<FulfillmentOrder> FulfillmentOrders => Set<FulfillmentOrder>();
    public DbSet<AvailabilityWindow> AvailabilityWindows => Set<AvailabilityWindow>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<SessionParticipant> SessionParticipants => Set<SessionParticipant>();
    public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ManhandlingDbContext).Assembly);
    }
}

