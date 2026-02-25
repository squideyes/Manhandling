# Database

> PostgreSQL · EF Core 10 · Aspire-managed (ephemeral dev containers)

---

## ER Diagram

```mermaid
erDiagram
    Organization ||--o{ Chapter : "has"
    Organization ||--o{ User : "has"
    Organization ||--o{ IdentityProviderMapping : "configures"
    Organization ||--o{ AuditLogEntry : "logs"

    Chapter ||--o{ User : "home chapter"
    Chapter ||--o{ Campaign : "runs"
    Chapter ||--o{ Target : "owns"
    Chapter ||--o{ Session : "hosts"

    User ||--o{ LinkedIdentity : "authenticates via"
    User ||--o| RewardAccount : "earns into"
    User ||--o{ AvailabilityWindow : "available during"
    User ||--o{ TaskInstance : "assigned"
    User ||--o{ CampaignParticipant : "enrolled in"
    User ||--o{ SessionParticipant : "attends"

    Campaign ||--o| Playbook : "follows"
    Campaign ||--o{ CampaignTarget : "targets"
    Campaign ||--o{ CampaignParticipant : "participants"
    Campaign ||--o{ TaskInstance : "generates"
    Campaign ||--o{ EngagementRecord : "produces"
    Campaign ||--o{ Session : "facilitates"

    Playbook ||--o{ PlaybookStep : "contains"

    PlaybookStep ||--o{ TaskInstance : "instantiated as"
    PlaybookStep ||--o| PlaybookStep : "depends on"

    Target ||--o{ CampaignTarget : "included in"
    Target ||--o{ TaskInstance : "receives"
    Target ||--o{ EngagementRecord : "contacted via"

    RewardAccount ||--o{ FulfillmentOrder : "redeems"

    Session ||--o{ SessionParticipant : "attended by"

    Organization {
        uuid Id PK
        string Name
        string Slug UK
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }

    Chapter {
        uuid Id PK
        uuid OrganizationId FK
        string Name
        string Slug UK
        string Description
        string TimeZone
    }

    User {
        uuid Id PK
        uuid OrganizationId FK
        uuid HomeChapterId FK
        string DisplayName
        string Email
        string AvatarUrl
        AppRole Role
        jsonb SkillTags
        jsonb NotificationPreferences
    }

    LinkedIdentity {
        uuid Id PK
        uuid UserId FK
        ProviderType ProviderType
        string ExternalUserId
        string ExternalUsername
        string VerifiedEmail
        bool IsPrimary
        timestamptz LinkedAt
        jsonb ProviderMetadata
    }

    IdentityProviderMapping {
        uuid Id PK
        uuid OrganizationId FK
        string ProviderType
        string ExternalIdentifier
        uuid ChapterId FK
        bool IsActive
        jsonb RoleMappings
    }

    Campaign {
        uuid Id PK
        uuid OrganizationId FK
        uuid ChapterId FK
        string Name
        string Description
        CampaignStatus Status
        bool IsCrossChapter
        timestamptz StartsAt
        timestamptz EndsAt
    }

    Target {
        uuid Id PK
        uuid OrganizationId FK
        uuid ChapterId FK
        string Name
        string Title
        string Email
        string Phone
        string Address
        string District
        string Notes
    }

    CampaignTarget {
        uuid Id PK
        uuid CampaignId FK
        uuid TargetId FK
    }

    CampaignParticipant {
        uuid Id PK
        uuid CampaignId FK
        uuid UserId FK
        timestamptz EnrolledAt
    }

    Playbook {
        uuid Id PK
        uuid CampaignId FK
        string Name
        string Description
    }

    PlaybookStep {
        uuid Id PK
        uuid PlaybookId FK
        string Name
        string Description
        string Instructions
        int SortOrder
        uuid DependsOnStepId FK
        int EstimatedMinutes
        int PointsValue
    }

    TaskInstance {
        uuid Id PK
        uuid CampaignId FK
        uuid PlaybookStepId FK
        uuid TargetId FK
        uuid AssignedToUserId FK
        TaskInstanceStatus Status
        timestamptz AssignedAt
        timestamptz StartedAt
        timestamptz CompletedAt
        string CompletionMethod
        string CompletionNotes
        jsonb CompletionArtifacts
    }

    EngagementRecord {
        uuid Id PK
        uuid TargetId FK
        uuid CampaignId FK
        uuid TaskInstanceId FK
        uuid UserId FK
        string ContactMethod
        string Summary
        string Outcome
        timestamptz ContactedAt
    }

    RewardAccount {
        uuid Id PK
        uuid UserId FK
        int TotalPoints
        int AvailablePoints
        jsonb Badges
    }

    FulfillmentOrder {
        uuid Id PK
        uuid RewardAccountId FK
        string ItemDescription
        int PointsCost
        string Status
        string ShippingAddress
        string TrackingNumber
        timestamptz OrderedAt
        timestamptz ShippedAt
    }

    AvailabilityWindow {
        uuid Id PK
        uuid UserId FK
        DayOfWeek DayOfWeek
        time StartTime
        time EndTime
        string TimeZone
    }

    Session {
        uuid Id PK
        uuid OrganizationId FK
        uuid ChapterId FK
        uuid CampaignId FK
        uuid HostUserId FK
        string Title
        string Description
        timestamptz ScheduledStart
        timestamptz ScheduledEnd
        string MeetingUrl
        string MeetingProvider
        jsonb MeetingProviderMetadata
        string Notes
    }

    SessionParticipant {
        uuid Id PK
        uuid SessionId FK
        uuid UserId FK
        timestamptz JoinedAt
        timestamptz LeftAt
    }

    AuditLogEntry {
        uuid Id PK
        uuid OrganizationId FK
        uuid ChapterId FK
        uuid UserId FK
        string EntityType
        uuid EntityId
        string Action
        jsonb Payload
        timestamptz Timestamp
    }
```

---

## Tables at a Glance

| Table | Purpose | Tenant Scope | Auditable |
|---|---|---|---|
| `Organizations` | Top-level tenant boundary | — (is the boundary) | ✓ |
| `Chapters` | Regional / thematic divisions | OrganizationId | ✓ |
| `Users` | Volunteer and staff accounts | OrganizationId + HomeChapterId | ✓ |
| `LinkedIdentities` | External IdP credentials (Discord, Google, email) | via User | — |
| `IdentityProviderMappings` | Guild/tenant → chapter lookup | OrganizationId | — |
| `Campaigns` | Coordinated engagement efforts | OrganizationId + optional ChapterId | ✓ |
| `Targets` | People to contact (legislators, officials) | OrganizationId + ChapterId | ✓ |
| `CampaignTargets` | Join: Campaign ↔ Target | via Campaign / Target | — |
| `CampaignParticipants` | Join: Campaign ↔ User | via Campaign / User | — |
| `Playbooks` | Ordered step-by-step workflow for a campaign | via Campaign | — |
| `PlaybookSteps` | Individual step within a playbook | via Playbook | — |
| `TaskInstances` | Concrete work item: Step × Target × Volunteer | OrganizationId (via Campaign) | ✓ |
| `EngagementRecords` | Touchpoint log per target | via Target / Campaign | — |
| `RewardAccounts` | Org-wide point balance per user | via User (org-wide) | — |
| `FulfillmentOrders` | Swag / reward redemptions | via RewardAccount | — |
| `AvailabilityWindows` | Volunteer schedule slots | via User | — |
| `Sessions` | Facilitated meetings (phone banks, write-ins) | OrganizationId + ChapterId | ✓ |
| `SessionParticipants` | Join: Session ↔ User | via Session / User | — |
| `AuditLogEntries` | Append-only compliance log | OrganizationId | — |

---

## Enums

### `AppRole`

| Value | Int | Description |
|---|---|---|
| Volunteer | 0 | Default. Completes tasks. |
| Captain | 1 | Leads small teams of volunteers. |
| Coordinator | 2 | Designs playbooks and manages campaigns. |
| ChapterLead | 3 | Administers a single chapter. |
| OrgAdmin | 4 | Cross-chapter admin for the entire organization. |
| PlatformAdmin | 5 | System-level super-admin. |

### `CampaignStatus`

| Value | Int |
|---|---|
| Draft | 0 |
| Active | 1 |
| Paused | 2 |
| Completed | 3 |
| Archived | 4 |

### `TaskInstanceStatus`

| Value | Int | Description |
|---|---|---|
| Pending | 0 | Created, not yet assigned. |
| Assigned | 1 | Volunteer claimed or was assigned. |
| InProgress | 2 | Volunteer started work. |
| CompletionSubmitted | 3 | Volunteer submitted proof; awaiting review. |
| Completed | 4 | Verified complete. |
| Skipped | 5 | Intentionally skipped (e.g., target unavailable). |
| Cancelled | 6 | Cancelled by coordinator. |

### `ProviderType`

| Value | Int |
|---|---|
| Discord | 0 |
| Google | 1 |
| Email | 2 |

---

## Multi-Tenancy

All data is **hard-isolated** by `OrganizationId`. Every query is scoped to the current organization.

Within an organization, most entities are **soft-filtered** by `ChapterId`. Chapter-scoped queries are the default; cross-chapter access is the deliberate exception (e.g., cross-chapter campaigns where `IsCrossChapter = true` and `ChapterId` is null).

```
Organization (hard boundary)
  └── Chapter (soft filter)
        ├── Campaigns
        ├── Targets
        ├── Sessions
        └── Users (via HomeChapterId)
```

**Cross-chapter entities** — Campaigns with `IsCrossChapter = true`, RewardAccounts (always org-wide), AuditLogEntries (org-wide by default).

---

## JSON Columns

Several columns use PostgreSQL `jsonb` for semi-structured data:

| Table | Column | Content |
|---|---|---|
| `Users` | `SkillTags` | Array of skill tag strings |
| `Users` | `NotificationPreferences` | Channel preferences object |
| `LinkedIdentities` | `ProviderMetadata` | Guild memberships, roles, avatar URL |
| `IdentityProviderMappings` | `RoleMappings` | Discord role → AppRole mapping array |
| `TaskInstances` | `CompletionArtifacts` | Array of artifact URLs (recordings, screenshots) |
| `RewardAccounts` | `Badges` | Array of earned badge identifiers |
| `Sessions` | `MeetingProviderMetadata` | Provider-specific meeting config |
| `AuditLogEntries` | `Payload` | Diff of old → new values, or full snapshot |

---

## Notable Indexes

| Table | Column(s) | Type |
|---|---|---|
| `Organizations` | `Slug` | Unique |
| `Chapters` | `OrganizationId, Slug` | Unique (composite) |
| `Users` | `OrganizationId` | Standard |
| `LinkedIdentities` | `ProviderType, ExternalUserId` | Unique (composite) |
| `IdentityProviderMappings` | `ProviderType, ExternalIdentifier` | Unique (composite) |
| `Campaigns` | `OrganizationId` | Standard |
| `Targets` | `ChapterId` | Standard |
| `TaskInstances` | `CampaignId` | Standard |
| `TaskInstances` | `AssignedToUserId` | Standard |

---

## Code Layout

### Domain Entities

```
Code/Core/Manhandling.Domain/
├── Common/
│   ├── Entity.cs              # Base class: Id, CreatedAt, UpdatedAt
│   └── IAuditable.cs          # Marker interface for audit-logged entities
├── Entities/
│   ├── Organization.cs        ├── Campaign.cs
│   ├── Chapter.cs             ├── CampaignTarget.cs
│   ├── User.cs                ├── CampaignParticipant.cs
│   ├── LinkedIdentity.cs      ├── Playbook.cs
│   ├── IdentityProviderMapping.cs  ├── PlaybookStep.cs
│   ├── Target.cs              ├── TaskInstance.cs
│   ├── EngagementRecord.cs    ├── Session.cs
│   ├── RewardAccount.cs       ├── SessionParticipant.cs
│   ├── FulfillmentOrder.cs    └── AuditLogEntry.cs
│   └── AvailabilityWindow.cs
└── Enums/
    ├── AppRole.cs
    ├── CampaignStatus.cs
    ├── TaskInstanceStatus.cs
    └── ProviderType.cs
```

### Data Layer

```
Code/Infrastructure/Manhandling.Data/
├── ManhandlingDbContext.cs     # DbContext with 19 DbSet<T> properties
└── Configurations/            # One IEntityTypeConfiguration<T> per entity
    ├── OrganizationConfiguration.cs
    ├── ChapterConfiguration.cs
    ├── UserConfiguration.cs
    ├── ...                    # (19 configuration files total)
    └── AuditLogEntryConfiguration.cs
```

### Migrations

```
Code/Infrastructure/Manhandling.Migrations/
├── DesignTimeDbContextFactory.cs   # IDesignTimeDbContextFactory<ManhandlingDbContext>
├── DatabaseInitializer.cs          # Applies migrations + seeds rich test data on startup
└── Migrations/                     # Auto-generated EF migration files
```

`DatabaseInitializer.InitializeAsync()` is called from `Manhandling.Api/Program.cs` at startup. It applies pending migrations and seeds a full set of test data (organization, chapters, users, campaigns, playbooks, tasks, engagement records, sessions, etc.) for development.

---

## Working with Migrations

Migrations live in `Manhandling.Migrations` and target the `ManhandlingDbContext` in `Manhandling.Data`.

### Create a migration

```bash
dotnet ef migrations add <MigrationName> \
  --project Code/Infrastructure/Manhandling.Migrations \
  --startup-project Code/Infrastructure/Manhandling.Migrations
```

### Apply migrations (standalone)

```bash
# Set the connection string (or rely on the default localhost fallback)
export MANHANDLING_CONNSTR="Host=localhost;Port=5432;Database=manhandling;Username=postgres;Password=postgres"

dotnet ef database update \
  --project Code/Infrastructure/Manhandling.Migrations \
  --startup-project Code/Infrastructure/Manhandling.Migrations
```

### Connection string resolution

| Context | Source |
|---|---|
| **Aspire (runtime)** | Injected by Aspire via `builder.AddNpgsqlDbContext<ManhandlingDbContext>("manhandlingdb")` |
| **EF Core tooling (design-time)** | `MANHANDLING_CONNSTR` env var → fallback `Host=localhost;Port=5432;Database=manhandling;Username=postgres;Password=postgres` |

---

## Development Setup

The Aspire AppHost provisions PostgreSQL and pgAdmin as **ephemeral containers** — no persistent volumes. Every `dotnet run` starts with a clean database.

```csharp
// Code/Aspire/Manhandling.AppHost/AppHost.cs
var postgres = builder.AddPostgres("postgres")
    .WithPgAdmin();

var manhandlingDb = postgres.AddDatabase("manhandlingdb");
```

The database is injected into **Api**, **Web**, and **Workers** via Aspire's service wiring:

```csharp
builder.AddNpgsqlDbContext<ManhandlingDbContext>("manhandlingdb");
```

### pgAdmin

pgAdmin launches alongside PostgreSQL when running the AppHost. Open the Aspire dashboard to find the pgAdmin URL. The server is pre-configured — no manual connection setup required.
