using System.Data;
using System.Reflection;
using Dapper;
using DbUp;
using Manhandling.Domain.Entities;
using Manhandling.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Manhandling.Migrations;

/// <summary>
/// Applies pending DbUp SQL migrations and seeds the database with test data.
/// Designed to run on every startup — idempotent (skips seeding if data already exists).
/// </summary>
public static class DatabaseInitializer
{
    /// <summary>Teaches Dapper how to handle TimeOnly ↔ PostgreSQL time.</summary>
    private sealed class TimeOnlyTypeHandler : SqlMapper.TypeHandler<TimeOnly>
    {
        public override TimeOnly Parse(object value) => TimeOnly.FromTimeSpan((TimeSpan)value);
        public override void SetValue(IDbDataParameter parameter, TimeOnly value)
        {
            parameter.Value = value.ToTimeSpan();
            parameter.DbType = DbType.Time;
        }
    }

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        SqlMapper.AddTypeHandler(new TimeOnlyTypeHandler());
        using var scope = serviceProvider.CreateScope();
        var dataSource = scope.ServiceProvider.GetRequiredService<NpgsqlDataSource>();
        var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("DatabaseInitializer");

        logger.LogInformation("Running database migrations (DbUp)...");
        // NpgsqlDataSource.ConnectionString strips the password for security.
        // Get the raw connection string from configuration so DbUp can connect.
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var connectionString = configuration.GetConnectionString("manhandlingdb")
            ?? throw new InvalidOperationException("Connection string 'manhandlingdb' not found.");
        var upgrader = DeployChanges.To
            .PostgresqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly())
            .WithTransactionPerScript()
            .LogToConsole()
            .Build();

        var result = upgrader.PerformUpgrade();
        if (!result.Successful)
            throw new InvalidOperationException("Database migration failed.", result.Error);

        logger.LogInformation("Migrations applied.");

        await using var connection = await dataSource.OpenConnectionAsync();
        var orgCount = await connection.ExecuteScalarAsync<int>("""SELECT COUNT(1) FROM "Organizations" """);
        if (orgCount > 0)
        {
            logger.LogInformation("Database already seeded — skipping.");
            return;
        }

        logger.LogInformation("Seeding database with test data...");
        await SeedAsync(connection);
        logger.LogInformation("Database seeded.");
    }

    private static async Task SeedAsync(NpgsqlConnection connection)
    {
        await using var tx = await connection.BeginTransactionAsync();
        var now = DateTimeOffset.UtcNow;

        // ── Organization ──────────────────────────────────────────────────
        var org = new Organization
        {
            Id = Guid.CreateVersion7(),
            Name = "PauseAI",
            Slug = "pauseai",
            CreatedAt = now
        };
        await connection.ExecuteAsync("""
            INSERT INTO "Organizations" ("Id","Name","Slug","CreatedAt")
            VALUES (@Id, @Name, @Slug, @CreatedAt)
            """, org, tx);

        // ── Chapters ──────────────────────────────────────────────────────
        var chapterUs = NewChapter(org, "PauseAI US", "us", "America/New_York", now);
        var chapterUk = NewChapter(org, "PauseAI UK", "uk", "Europe/London", now);
        var chapterGlobal = NewChapter(org, "PauseAI Global", "global", "Etc/UTC", now);
        await connection.ExecuteAsync("""
            INSERT INTO "Chapters" ("Id","OrganizationId","Name","Slug","TimeZone","CreatedAt")
            VALUES (@Id, @OrganizationId, @Name, @Slug, @TimeZone, @CreatedAt)
            """, new[] { chapterUs, chapterUk, chapterGlobal }, tx);

        // ── Users ─────────────────────────────────────────────────────────
        var admin = NewUser(org, chapterGlobal, "Alice Admin", "alice@pauseai.info", AppRole.OrgAdmin, now);
        var leadUs = NewUser(org, chapterUs, "Bob LeadUS", "bob@pauseai.info", AppRole.ChapterLead, now);
        var leadUk = NewUser(org, chapterUk, "Charlie LeadUK", "charlie@pauseai.info", AppRole.ChapterLead, now);
        var coordUs = NewUser(org, chapterUs, "Diana Coordinator", "diana@pauseai.info", AppRole.Coordinator, now);
        var captainUs = NewUser(org, chapterUs, "Ethan Captain", "ethan@pauseai.info", AppRole.Captain, now);
        var vol1 = NewUser(org, chapterUs, "Fiona Volunteer", "fiona@example.com", AppRole.Volunteer, now,
            "[\"writing\",\"phone\"]");
        var vol2 = NewUser(org, chapterUs, "George Volunteer", "george@example.com", AppRole.Volunteer, now,
            "[\"phone\",\"social-media\"]");
        var vol3 = NewUser(org, chapterUs, "Hannah Volunteer", "hannah@example.com", AppRole.Volunteer, now,
            "[\"writing\",\"research\"]");
        var vol4 = NewUser(org, chapterUk, "Ian Volunteer", "ian@example.com", AppRole.Volunteer, now,
            "[\"writing\",\"events\"]");
        var vol5 = NewUser(org, chapterUk, "Julia Volunteer", "julia@example.com", AppRole.Volunteer, now,
            "[\"phone\",\"social-media\"]");

        var allUsers = new[] { admin, leadUs, leadUk, coordUs, captainUs, vol1, vol2, vol3, vol4, vol5 };
        await connection.ExecuteAsync("""
            INSERT INTO "Users" ("Id","OrganizationId","HomeChapterId","DisplayName","Email","Role","SkillTags","CreatedAt")
            VALUES (@Id, @OrganizationId, @HomeChapterId, @DisplayName, @Email, @Role, @SkillTags::jsonb, @CreatedAt)
            """, allUsers, tx);

        // ── Linked Identities (Discord) ───────────────────────────────────
        var discordIds = allUsers.Select((u, i) => new LinkedIdentity
        {
            Id = Guid.CreateVersion7(),
            UserId = u.Id,
            ProviderType = ProviderType.Discord,
            ExternalUserId = $"discord-{1000 + i}",
            ExternalUsername = u.DisplayName.Split(' ')[0].ToLowerInvariant(),
            VerifiedEmail = u.Email,
            IsPrimary = true,
            LinkedAt = now,
            CreatedAt = now
        }).ToArray();
        await connection.ExecuteAsync("""
            INSERT INTO "LinkedIdentities" ("Id","UserId","ProviderType","ExternalUserId","ExternalUsername","VerifiedEmail","IsPrimary","LinkedAt","CreatedAt")
            VALUES (@Id, @UserId, @ProviderType, @ExternalUserId, @ExternalUsername, @VerifiedEmail, @IsPrimary, @LinkedAt, @CreatedAt)
            """, discordIds, tx);

        // ── Identity Provider Mappings ─────────────────────────────────────
        var idpMappings = new[]
        {
            new IdentityProviderMapping
            {
                Id = Guid.CreateVersion7(), OrganizationId = org.Id, ProviderType = "Discord",
                ExternalIdentifier = "guild-pauseai-us", ChapterId = chapterUs.Id, IsActive = true,
                RoleMappings = "[{\"discordRole\":\"National Leader\",\"appRole\":\"ChapterLead\"},{\"discordRole\":\"Coordinator\",\"appRole\":\"Coordinator\"}]",
                CreatedAt = now
            },
            new IdentityProviderMapping
            {
                Id = Guid.CreateVersion7(), OrganizationId = org.Id, ProviderType = "Discord",
                ExternalIdentifier = "guild-pauseai-uk", ChapterId = chapterUk.Id, IsActive = true,
                RoleMappings = "[{\"discordRole\":\"UK Lead\",\"appRole\":\"ChapterLead\"}]",
                CreatedAt = now
            },
            new IdentityProviderMapping
            {
                Id = Guid.CreateVersion7(), OrganizationId = org.Id, ProviderType = "Discord",
                ExternalIdentifier = "guild-pauseai-global", ChapterId = chapterGlobal.Id, IsActive = true,
                CreatedAt = now
            }
        };
        await connection.ExecuteAsync("""
            INSERT INTO "IdentityProviderMappings" ("Id","OrganizationId","ProviderType","ExternalIdentifier","ChapterId","IsActive","RoleMappings","CreatedAt")
            VALUES (@Id, @OrganizationId, @ProviderType, @ExternalIdentifier, @ChapterId, @IsActive, @RoleMappings::jsonb, @CreatedAt)
            """, idpMappings, tx);

        // ── Availability Windows ──────────────────────────────────────────
        var availWindows = new[]
        {
            NewAvailability(vol1, DayOfWeek.Tuesday, "18:00", "20:00", "America/New_York", now),
            NewAvailability(vol1, DayOfWeek.Thursday, "18:00", "20:00", "America/New_York", now),
            NewAvailability(vol2, DayOfWeek.Monday, "17:00", "19:00", "America/Chicago", now),
            NewAvailability(vol2, DayOfWeek.Wednesday, "17:00", "19:00", "America/Chicago", now),
            NewAvailability(vol3, DayOfWeek.Saturday, "10:00", "14:00", "America/Los_Angeles", now),
            NewAvailability(vol4, DayOfWeek.Wednesday, "19:00", "21:00", "Europe/London", now),
            NewAvailability(vol5, DayOfWeek.Friday, "18:00", "20:00", "Europe/London", now)
        };
        await connection.ExecuteAsync("""
            INSERT INTO "AvailabilityWindows" ("Id","UserId","DayOfWeek","StartTime","EndTime","TimeZone","CreatedAt")
            VALUES (@Id, @UserId, @DayOfWeek, @StartTime, @EndTime, @TimeZone, @CreatedAt)
            """, availWindows, tx);

        // ── Reward Accounts ───────────────────────────────────────────────
        var rewardVol1 = NewRewardAccount(vol1, 250, 150, "[\"first-call\",\"5-tasks\"]", now);
        var rewardVol2 = NewRewardAccount(vol2, 120, 120, "[\"first-call\"]", now);
        var rewardVol3 = NewRewardAccount(vol3, 80, 80, "[]", now);
        var rewardVol4 = NewRewardAccount(vol4, 60, 60, "[]", now);
        var rewardVol5 = NewRewardAccount(vol5, 30, 30, "[]", now);
        await connection.ExecuteAsync("""
            INSERT INTO "RewardAccounts" ("Id","UserId","TotalPoints","AvailablePoints","Badges","CreatedAt")
            VALUES (@Id, @UserId, @TotalPoints, @AvailablePoints, @Badges::jsonb, @CreatedAt)
            """, new[] { rewardVol1, rewardVol2, rewardVol3, rewardVol4, rewardVol5 }, tx);

        // ── Fulfillment Order (vol1 redeemed a sticker pack) ──────────────
        var fulfillment = new FulfillmentOrder
        {
            Id = Guid.CreateVersion7(),
            RewardAccountId = rewardVol1.Id,
            ItemDescription = "PauseAI Sticker Pack",
            PointsCost = 100,
            Status = "Shipped",
            ShippingAddress = "123 Main St, Springfield, IL 62701",
            TrackingNumber = "1Z999AA10123456784",
            OrderedAt = now.AddDays(-10),
            ShippedAt = now.AddDays(-7),
            CreatedAt = now
        };
        await connection.ExecuteAsync("""
            INSERT INTO "FulfillmentOrders" ("Id","RewardAccountId","ItemDescription","PointsCost","Status","ShippingAddress","TrackingNumber","OrderedAt","ShippedAt","CreatedAt")
            VALUES (@Id, @RewardAccountId, @ItemDescription, @PointsCost, @Status, @ShippingAddress, @TrackingNumber, @OrderedAt, @ShippedAt, @CreatedAt)
            """, fulfillment, tx);

        // ── Targets ─────────────────────────────────────────────────────────
        var targetSenator = NewTarget(org, chapterUs, "Sen. Jane Smith", "U.S. Senator", "senator.smith@senate.gov",
            "+1-202-555-0101", "100 Constitution Ave NW, Washington, DC 20002", "IL", now);
        var targetRep = NewTarget(org, chapterUs, "Rep. John Doe", "U.S. Representative", "rep.doe@house.gov",
            "+1-202-555-0102", "200 Independence Ave SE, Washington, DC 20003", "IL-12", now);
        var targetUk = NewTarget(org, chapterUk, "MP Sarah Williams", "Member of Parliament", "s.williams@parliament.uk",
            "+44-20-7219-3000", "House of Commons, London SW1A 0AA", "Cambridge", now);
        await connection.ExecuteAsync("""
            INSERT INTO "Targets" ("Id","OrganizationId","ChapterId","Name","Title","Email","Phone","Address","District","CreatedAt")
            VALUES (@Id, @OrganizationId, @ChapterId, @Name, @Title, @Email, @Phone, @Address, @District, @CreatedAt)
            """, new[] { targetSenator, targetRep, targetUk }, tx);

        await SeedCampaignsAndWorkflows(connection, tx, org, chapterUs, chapterUk, chapterGlobal,
            admin, leadUs, coordUs, captainUs, vol1, vol2, vol3, vol4, vol5,
            targetSenator, targetRep, targetUk, now);

        await tx.CommitAsync();
    }

    private static async Task SeedCampaignsAndWorkflows(
        NpgsqlConnection connection, NpgsqlTransaction tx,
        Organization org, Chapter chapterUs, Chapter chapterUk, Chapter chapterGlobal,
        User admin, User leadUs, User coordUs, User captainUs,
        User vol1, User vol2, User vol3, User vol4, User vol5,
        Target targetSenator, Target targetRep, Target targetUk,
        DateTimeOffset now)
    {
        // ── Campaign 1: US Congressional Outreach (Active) ────────────────
        var campaignUs = new Campaign
        {
            Id = Guid.CreateVersion7(), OrganizationId = org.Id, ChapterId = chapterUs.Id,
            Name = "Congressional AI Safety Push — Illinois",
            Description = "Multi-step outreach to Illinois congressional delegation on AI safety legislation.",
            Status = CampaignStatus.Active, IsCrossChapter = false,
            StartsAt = now.AddDays(-14), EndsAt = now.AddDays(30), CreatedAt = now
        };
        // ── Campaign 2: UK MP Letter Writing (Draft) ──────────────────────
        var campaignUk = new Campaign
        {
            Id = Guid.CreateVersion7(), OrganizationId = org.Id, ChapterId = chapterUk.Id,
            Name = "UK AI Safety Institute — MP Letters",
            Description = "Letter-writing campaign targeting MPs on the Science committee.",
            Status = CampaignStatus.Draft, IsCrossChapter = false,
            StartsAt = now.AddDays(7), CreatedAt = now
        };
        // ── Campaign 3: Cross-chapter social media blitz (Active) ─────────
        var campaignGlobal = new Campaign
        {
            Id = Guid.CreateVersion7(), OrganizationId = org.Id, ChapterId = null,
            Name = "Global AI Safety Awareness Week",
            Description = "Coordinated social media push across all chapters.",
            Status = CampaignStatus.Active, IsCrossChapter = true,
            StartsAt = now.AddDays(-3), EndsAt = now.AddDays(4), CreatedAt = now
        };
        await connection.ExecuteAsync("""
            INSERT INTO "Campaigns" ("Id","OrganizationId","ChapterId","Name","Description","Status","IsCrossChapter","StartsAt","EndsAt","CreatedAt")
            VALUES (@Id, @OrganizationId, @ChapterId, @Name, @Description, @Status, @IsCrossChapter, @StartsAt, @EndsAt, @CreatedAt)
            """, new[] { campaignUs, campaignUk, campaignGlobal }, tx);

        // ── Campaign Targets ──────────────────────────────────────────────
        var campaignTargets = new[]
        {
            new CampaignTarget { Id = Guid.CreateVersion7(), CampaignId = campaignUs.Id, TargetId = targetSenator.Id, CreatedAt = now },
            new CampaignTarget { Id = Guid.CreateVersion7(), CampaignId = campaignUs.Id, TargetId = targetRep.Id, CreatedAt = now },
            new CampaignTarget { Id = Guid.CreateVersion7(), CampaignId = campaignUk.Id, TargetId = targetUk.Id, CreatedAt = now }
        };
        await connection.ExecuteAsync("""
            INSERT INTO "CampaignTargets" ("Id","CampaignId","TargetId","CreatedAt")
            VALUES (@Id, @CampaignId, @TargetId, @CreatedAt)
            """, campaignTargets, tx);

        // ── Campaign Participants ─────────────────────────────────────────
        var campaignParticipants = new[]
        {
            new CampaignParticipant { Id = Guid.CreateVersion7(), CampaignId = campaignUs.Id, UserId = vol1.Id, EnrolledAt = now.AddDays(-12), CreatedAt = now },
            new CampaignParticipant { Id = Guid.CreateVersion7(), CampaignId = campaignUs.Id, UserId = vol2.Id, EnrolledAt = now.AddDays(-11), CreatedAt = now },
            new CampaignParticipant { Id = Guid.CreateVersion7(), CampaignId = campaignUs.Id, UserId = vol3.Id, EnrolledAt = now.AddDays(-10), CreatedAt = now },
            new CampaignParticipant { Id = Guid.CreateVersion7(), CampaignId = campaignUk.Id, UserId = vol4.Id, EnrolledAt = now.AddDays(-2), CreatedAt = now },
            new CampaignParticipant { Id = Guid.CreateVersion7(), CampaignId = campaignUk.Id, UserId = vol5.Id, EnrolledAt = now.AddDays(-1), CreatedAt = now },
            new CampaignParticipant { Id = Guid.CreateVersion7(), CampaignId = campaignGlobal.Id, UserId = vol1.Id, EnrolledAt = now.AddDays(-3), CreatedAt = now },
            new CampaignParticipant { Id = Guid.CreateVersion7(), CampaignId = campaignGlobal.Id, UserId = vol4.Id, EnrolledAt = now.AddDays(-3), CreatedAt = now }
        };
        await connection.ExecuteAsync("""
            INSERT INTO "CampaignParticipants" ("Id","CampaignId","UserId","EnrolledAt","CreatedAt")
            VALUES (@Id, @CampaignId, @UserId, @EnrolledAt, @CreatedAt)
            """, campaignParticipants, tx);

        // ── Playbook: Congressional Full Court Press ──────────────────────
        var playbookUs = new Playbook
        {
            Id = Guid.CreateVersion7(), CampaignId = campaignUs.Id,
            Name = "Congressional Office Full Court Press",
            Description = "5-step outreach sequence: email → call → mail → meeting → social",
            CreatedAt = now
        };
        await connection.ExecuteAsync("""
            INSERT INTO "Playbooks" ("Id","CampaignId","Name","Description","CreatedAt")
            VALUES (@Id, @CampaignId, @Name, @Description, @CreatedAt)
            """, playbookUs, tx);

        var step1 = NewStep(playbookUs, "Email the office", 1, null, 15, 10,
            "Send a personalized email to the staffer covering AI safety concerns.",
            "Use the provided template. Personalize the opening paragraph with local context.", now);
        var step2 = NewStep(playbookUs, "Follow-up phone call", 2, step1, 20, 25,
            "Call the office and ask to speak with the legislative aide for tech policy.",
            "Use the phone script. Note the staffer's name and any commitments made.", now);
        var step3 = NewStep(playbookUs, "Mail a brochure packet", 2, null, 10, 15,
            "Mail the AI Safety briefing packet to the district office.",
            "Print the PDF from the campaign resources. Include the cover letter.", now);
        var step4 = NewStep(playbookUs, "Attend district meeting", 3, step2, 60, 50,
            "Attend an in-person meeting at the district office.",
            "Bring talking points. Take notes on the official's position.", now);
        var step5 = NewStep(playbookUs, "Post-visit social share", 4, step4, 5, 10,
            "Share a social media post about the visit (no confidential details).",
            "Tag @PauseAI. Use the suggested hashtags.", now);
        await connection.ExecuteAsync("""
            INSERT INTO "PlaybookSteps" ("Id","PlaybookId","Name","Description","Instructions","SortOrder","DependsOnStepId","EstimatedMinutes","PointsValue","CreatedAt")
            VALUES (@Id, @PlaybookId, @Name, @Description, @Instructions, @SortOrder, @DependsOnStepId, @EstimatedMinutes, @PointsValue, @CreatedAt)
            """, new[] { step1, step2, step3, step4, step5 }, tx);

        // ── Playbook: UK Letter Writing ───────────────────────────────────
        var playbookUk = new Playbook
        {
            Id = Guid.CreateVersion7(), CampaignId = campaignUk.Id,
            Name = "MP Letter Writing",
            Description = "Write and mail a letter to your local MP.",
            CreatedAt = now
        };
        await connection.ExecuteAsync("""
            INSERT INTO "Playbooks" ("Id","CampaignId","Name","Description","CreatedAt")
            VALUES (@Id, @CampaignId, @Name, @Description, @CreatedAt)
            """, playbookUk, tx);

        var ukStep1 = NewStep(playbookUk, "Draft letter", 1, null, 30, 20,
            "Write a personalized letter to your MP about AI safety.",
            "Use the template. Address specific local concerns.", now);
        var ukStep2 = NewStep(playbookUk, "Mail letter", 2, ukStep1, 10, 15,
            "Print and mail the letter to the MP's constituency office.",
            "Use recorded delivery if possible.", now);
        await connection.ExecuteAsync("""
            INSERT INTO "PlaybookSteps" ("Id","PlaybookId","Name","Description","Instructions","SortOrder","DependsOnStepId","EstimatedMinutes","PointsValue","CreatedAt")
            VALUES (@Id, @PlaybookId, @Name, @Description, @Instructions, @SortOrder, @DependsOnStepId, @EstimatedMinutes, @PointsValue, @CreatedAt)
            """, new[] { ukStep1, ukStep2 }, tx);

        // ── Task Instances (US campaign — various states) ─────────────────
        var task1a = NewTask(campaignUs, step1, targetSenator, vol1, TaskInstanceStatus.Completed, now.AddDays(-10), now.AddDays(-9), "self-reported", now);
        var task1b = NewTask(campaignUs, step1, targetRep, vol2, TaskInstanceStatus.Assigned, now.AddDays(-8), null, null, now);
        var task2a = NewTask(campaignUs, step2, targetSenator, vol1, TaskInstanceStatus.InProgress, now.AddDays(-7), now.AddDays(-6), null, now);
        var task3a = NewTask(campaignUs, step3, targetSenator, null, TaskInstanceStatus.Pending, null, null, null, now);
        var task3b = NewTask(campaignUs, step3, targetRep, vol3, TaskInstanceStatus.Assigned, now.AddDays(-5), null, null, now);
        await connection.ExecuteAsync("""
            INSERT INTO "TaskInstances" ("Id","CampaignId","PlaybookStepId","TargetId","AssignedToUserId","Status","AssignedAt","StartedAt","CompletedAt","CompletionMethod","CompletionArtifacts","CreatedAt")
            VALUES (@Id, @CampaignId, @PlaybookStepId, @TargetId, @AssignedToUserId, @Status, @AssignedAt, @StartedAt, @CompletedAt, @CompletionMethod, @CompletionArtifacts::jsonb, @CreatedAt)
            """, new[] { task1a, task1b, task2a, task3a, task3b }, tx);

        // ── Engagement Records ────────────────────────────────────────────
        var engagementRecords = new[]
        {
            new EngagementRecord
            {
                Id = Guid.CreateVersion7(), TargetId = targetSenator.Id, CampaignId = campaignUs.Id,
                TaskInstanceId = task1a.Id, UserId = vol1.Id,
                ContactMethod = "Email", Summary = "Sent personalized email re: AI safety legislation",
                Outcome = "Auto-reply received; staffer follow-up expected",
                ContactedAt = now.AddDays(-9), CreatedAt = now
            },
            new EngagementRecord
            {
                Id = Guid.CreateVersion7(), TargetId = targetSenator.Id, CampaignId = campaignUs.Id,
                TaskInstanceId = task2a.Id, UserId = vol1.Id,
                ContactMethod = "Phone", Summary = "Called district office, spoke with aide Mark",
                Outcome = "Aide expressed interest, requested briefing packet",
                ContactedAt = now.AddDays(-6), CreatedAt = now
            }
        };
        await connection.ExecuteAsync("""
            INSERT INTO "EngagementRecords" ("Id","TargetId","CampaignId","TaskInstanceId","UserId","ContactMethod","Summary","Outcome","ContactedAt","CreatedAt")
            VALUES (@Id, @TargetId, @CampaignId, @TaskInstanceId, @UserId, @ContactMethod, @Summary, @Outcome, @ContactedAt, @CreatedAt)
            """, engagementRecords, tx);

        // ── Sessions ────────────────────────────────────────────────────────
        var sessionPhoneBank = new Session
        {
            Id = Guid.CreateVersion7(), OrganizationId = org.Id, ChapterId = chapterUs.Id,
            CampaignId = campaignUs.Id, HostUserId = coordUs.Id,
            Title = "Illinois Phone Bank — Evening Session",
            Description = "Coordinated calling session targeting Sen. Smith's office.",
            ScheduledStart = now.AddDays(2).Date.AddHours(18),
            ScheduledEnd = now.AddDays(2).Date.AddHours(20),
            MeetingProvider = "Twilio", Notes = "Bring your call script!", CreatedAt = now
        };
        var sessionLetterWriting = new Session
        {
            Id = Guid.CreateVersion7(), OrganizationId = org.Id, ChapterId = chapterUs.Id,
            CampaignId = campaignUs.Id, HostUserId = captainUs.Id,
            Title = "Letter-Writing Workshop",
            Description = "Group session to draft and review letters to congressional offices.",
            ScheduledStart = now.AddDays(-5).Date.AddHours(14),
            ScheduledEnd = now.AddDays(-5).Date.AddHours(16),
            MeetingProvider = "Twilio", Notes = "Completed — great turnout.", CreatedAt = now
        };
        var sessionTraining = new Session
        {
            Id = Guid.CreateVersion7(), OrganizationId = org.Id, ChapterId = chapterGlobal.Id,
            CampaignId = null, HostUserId = admin.Id,
            Title = "New Volunteer Onboarding",
            Description = "Platform walkthrough and best practices for new volunteers.",
            ScheduledStart = now.AddDays(7).Date.AddHours(17),
            ScheduledEnd = now.AddDays(7).Date.AddHours(18),
            MeetingProvider = "Twilio", CreatedAt = now
        };
        await connection.ExecuteAsync("""
            INSERT INTO "Sessions" ("Id","OrganizationId","ChapterId","CampaignId","HostUserId","Title","Description","ScheduledStart","ScheduledEnd","MeetingProvider","MeetingProviderMetadata","Notes","CreatedAt")
            VALUES (@Id, @OrganizationId, @ChapterId, @CampaignId, @HostUserId, @Title, @Description, @ScheduledStart, @ScheduledEnd, @MeetingProvider, @MeetingProviderMetadata::jsonb, @Notes, @CreatedAt)
            """, new[] { sessionPhoneBank, sessionLetterWriting, sessionTraining }, tx);

        // ── Session Participants ────────────────────────────────────────────
        var sessionParticipants = new[]
        {
            // Past letter-writing session — vol1 and vol3 attended
            new SessionParticipant { Id = Guid.CreateVersion7(), SessionId = sessionLetterWriting.Id, UserId = vol1.Id, JoinedAt = now.AddDays(-5).Date.AddHours(14).AddMinutes(2), LeftAt = now.AddDays(-5).Date.AddHours(15).AddMinutes(50), CreatedAt = now },
            new SessionParticipant { Id = Guid.CreateVersion7(), SessionId = sessionLetterWriting.Id, UserId = vol3.Id, JoinedAt = now.AddDays(-5).Date.AddHours(14).AddMinutes(5), LeftAt = now.AddDays(-5).Date.AddHours(16), CreatedAt = now },
            // Upcoming phone bank — vol1 and vol2 registered
            new SessionParticipant { Id = Guid.CreateVersion7(), SessionId = sessionPhoneBank.Id, UserId = vol1.Id, CreatedAt = now },
            new SessionParticipant { Id = Guid.CreateVersion7(), SessionId = sessionPhoneBank.Id, UserId = vol2.Id, CreatedAt = now }
        };
        await connection.ExecuteAsync("""
            INSERT INTO "SessionParticipants" ("Id","SessionId","UserId","JoinedAt","LeftAt","CreatedAt")
            VALUES (@Id, @SessionId, @UserId, @JoinedAt, @LeftAt, @CreatedAt)
            """, sessionParticipants, tx);

        // ── Audit Log Entries ───────────────────────────────────────────────
        var auditLogEntries = new[]
        {
            new AuditLogEntry { Id = Guid.CreateVersion7(), OrganizationId = org.Id, UserId = admin.Id, EntityType = "Campaign", EntityId = campaignUs.Id, Action = "Created", Payload = "{\"name\":\"Congressional AI Safety Push — Illinois\"}", Timestamp = now.AddDays(-14), CreatedAt = now },
            new AuditLogEntry { Id = Guid.CreateVersion7(), OrganizationId = org.Id, ChapterId = chapterUs.Id, UserId = leadUs.Id, EntityType = "User", EntityId = vol1.Id, Action = "RoleChanged", Payload = "{\"from\":\"Volunteer\",\"to\":\"Volunteer\",\"note\":\"confirmed enrollment\"}", Timestamp = now.AddDays(-12), CreatedAt = now },
            new AuditLogEntry { Id = Guid.CreateVersion7(), OrganizationId = org.Id, ChapterId = chapterUs.Id, UserId = vol1.Id, EntityType = "TaskInstance", EntityId = task1a.Id, Action = "Completed", Payload = "{\"step\":\"Email the office\",\"target\":\"Sen. Jane Smith\"}", Timestamp = now.AddDays(-9), CreatedAt = now },
            new AuditLogEntry { Id = Guid.CreateVersion7(), OrganizationId = org.Id, ChapterId = chapterUs.Id, UserId = vol1.Id, EntityType = "EngagementRecord", EntityId = Guid.CreateVersion7(), Action = "Created", Payload = "{\"method\":\"Phone\",\"target\":\"Sen. Jane Smith\"}", Timestamp = now.AddDays(-6), CreatedAt = now },
            new AuditLogEntry { Id = Guid.CreateVersion7(), OrganizationId = org.Id, UserId = admin.Id, EntityType = "Campaign", EntityId = campaignGlobal.Id, Action = "Created", Payload = "{\"name\":\"Global AI Safety Awareness Week\",\"crossChapter\":true}", Timestamp = now.AddDays(-3), CreatedAt = now },
            new AuditLogEntry { Id = Guid.CreateVersion7(), OrganizationId = org.Id, UserId = admin.Id, EntityType = "Session", EntityId = sessionTraining.Id, Action = "Scheduled", Payload = "{\"title\":\"New Volunteer Onboarding\"}", Timestamp = now, CreatedAt = now }
        };
        await connection.ExecuteAsync("""
            INSERT INTO "AuditLogEntries" ("Id","OrganizationId","ChapterId","UserId","EntityType","EntityId","Action","Payload","Timestamp","CreatedAt")
            VALUES (@Id, @OrganizationId, @ChapterId, @UserId, @EntityType, @EntityId, @Action, @Payload::jsonb, @Timestamp, @CreatedAt)
            """, auditLogEntries, tx);
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  Helper factories
    // ═══════════════════════════════════════════════════════════════════════

    private static Chapter NewChapter(Organization org, string name, string slug, string tz, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(), OrganizationId = org.Id,
        Name = name, Slug = slug, TimeZone = tz, CreatedAt = now
    };

    private static User NewUser(Organization org, Chapter chapter, string displayName, string email,
        AppRole role, DateTimeOffset now, string? skillTags = null) => new()
    {
        Id = Guid.CreateVersion7(), OrganizationId = org.Id, HomeChapterId = chapter.Id,
        DisplayName = displayName, Email = email, Role = role,
        SkillTags = skillTags, CreatedAt = now
    };

    private static Target NewTarget(Organization org, Chapter chapter, string name, string title,
        string email, string phone, string address, string district, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(), OrganizationId = org.Id, ChapterId = chapter.Id,
        Name = name, Title = title, Email = email, Phone = phone,
        Address = address, District = district, CreatedAt = now
    };

    private static PlaybookStep NewStep(Playbook playbook, string name, int sortOrder,
        PlaybookStep? dependsOn, int? estimatedMinutes, int pointsValue,
        string description, string instructions, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(), PlaybookId = playbook.Id, Name = name,
        Description = description, Instructions = instructions,
        SortOrder = sortOrder, DependsOnStepId = dependsOn?.Id,
        EstimatedMinutes = estimatedMinutes, PointsValue = pointsValue, CreatedAt = now
    };

    private static TaskInstance NewTask(Campaign campaign, PlaybookStep step, Target target,
        User? assignedTo, TaskInstanceStatus status, DateTimeOffset? assignedAt,
        DateTimeOffset? completedAt, string? completionMethod, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(), CampaignId = campaign.Id, PlaybookStepId = step.Id,
        TargetId = target.Id, AssignedToUserId = assignedTo?.Id,
        Status = status, AssignedAt = assignedAt,
        StartedAt = status >= TaskInstanceStatus.InProgress ? assignedAt : null,
        CompletedAt = completedAt, CompletionMethod = completionMethod, CreatedAt = now
    };

    private static RewardAccount NewRewardAccount(User user, int totalPoints, int availablePoints,
        string badges, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(), UserId = user.Id,
        TotalPoints = totalPoints, AvailablePoints = availablePoints,
        Badges = badges, CreatedAt = now
    };

    private static AvailabilityWindow NewAvailability(User user,
        DayOfWeek day, string start, string end, string tz, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(), UserId = user.Id,
        DayOfWeek = day, StartTime = TimeOnly.Parse(start), EndTime = TimeOnly.Parse(end),
        TimeZone = tz, CreatedAt = now
    };
}
