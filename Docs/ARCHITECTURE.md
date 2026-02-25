# Architecture

## Tech Stack

### Implemented

| Layer | Technology | Notes |
|---|---|---|
| Language | C# / .NET 10 | `net10.0` target across all projects |
| Web Frontend | Blazor Web App | InteractiveServer render mode (default template pages) |
| Mobile | .NET MAUI Blazor Hybrid | Default template pages |
| Orchestration | .NET Aspire (SDK 13.1.0) | Wires PostgreSQL, Api, Web, Workers |
| Database | PostgreSQL + Dapper | `Dapper` 2.1.66, `Npgsql` 10.0.1, `Aspire.Npgsql` 13.1.1 |
| DB Admin | pgAdmin (containerized) | Provisioned by Aspire AppHost |
| Telemetry | OpenTelemetry | Configured via ServiceDefaults (logging, metrics, tracing) |

### Planned (not yet installed or implemented)

| Layer | Technology | Design Doc |
|---|---|---|
| Cache | Redis | — |
| Message Bus | RabbitMQ via MassTransit | — |
| Meetings (Video) | Twilio Programmable Video | [Twilio Integration](TWILIO.md) |
| Meetings (Voice) | Twilio Programmable Voice | [Twilio Integration](TWILIO.md) |
| Email | SendGrid (swappable) | — |
| SMS | Twilio (swappable) | — |
| Fulfillment | Printful API (swappable) | — |
| Storage | DigitalOcean Spaces (S3-compatible) | — |
| Identity | Discord OAuth (primary) | [Discord IdP](DISCORD_IDP.md) |
| Hosting | DigitalOcean App Platform + Managed DBs | — |
| CI/CD | GitHub Actions → DOCR → App Platform | — |

---

## Solution Structure

14 projects in an `.slnx` solution file.
**Legend:** ✅ = has implementation code, 🔧 = scaffolded (project exists but no meaningful source yet)

```
Manhandling/
├── Code/
│   ├── Aspire/
│   │   ├── Manhandling.AppHost/           ✅ Aspire host — wires PostgreSQL + pgAdmin + services
│   │   └── Manhandling.ServiceDefaults/   ✅ Shared telemetry, health checks, resilience config
│   ├── Core/
│   │   ├── Manhandling.Domain/            ✅ 19 entities, 4 enums, base class, IAuditable
│   │   ├── Manhandling.Application/       🔧 Will hold commands/queries/use cases (refs Domain)
│   │   └── Manhandling.Common/            🔧 Empty Contracts/ and Helpers/ folders
│   ├── Infrastructure/
│   │   ├── Manhandling.Infrastructure/    🔧 Will hold external adapters (refs Application + Data)
│   │   ├── Manhandling.Data/              🔧 Will hold Dapper repositories (Dapper + Npgsql packages)
│   │   └── Manhandling.Migrations/        ✅ DbUp SQL migrations, DatabaseInitializer (seed data)
│   ├── UI/
│   │   ├── Manhandling.Api/               🔧 Startup + migrations only — no endpoints yet
│   │   ├── Manhandling.Web/               🔧 Default Blazor template pages (Counter, Weather)
│   │   └── Manhandling.Mobile/            🔧 Default MAUI Blazor template pages
│   ├── Workers/
│   │   └── Manhandling.Workers/           🔧 Default BackgroundService template (logs every 1s)
│   └── Features/
│       ├── Manhandling.Tasks/             🔧 Placeholder Class1.cs (refs Domain + Application)
│       └── Manhandling.Rewards/           🔧 Placeholder Class1.cs (refs Domain + Application)
├── Tests/
│   ├── Manhandling.UnitTests/             🔧 xUnit project, no test files yet
│   ├── Manhandling.IntegrationTests/      🔧 xUnit project, no test files yet
│   └── Manhandling.E2ETests/             🔧 xUnit project, no test files yet
├── Docs/
└── README.md
```

---

## Domain Model (high-level)

```
Organization
  ├── Chapters (e.g. PauseAI US, PauseAI UK, PauseAI Global)
  │     ├── ChapterLead
  │     ├── Coordinators
  │     ├── Campaigns (chapter-scoped by default)
  │     │     ├── Targets
  │     │     ├── Playbook
  │     │     │     └── PlaybookSteps (ordered graph, dependency rules)
  │     │     ├── TaskInstances (one per Step × Target activation)
  │     │     │     ├── Assignment (volunteer or unassigned)
  │     │     │     ├── CompletionRecord (method, timestamp, artifacts)
  │     │     │     └── EngagementRecord (appended to Target history)
  │     │     └── CampaignParticipants (volunteers enrolled)
  │     ├── Targets (chapter-scoped; shared to cross-chapter campaigns on reference)
  │     ├── RewardBudget
  │     └── AuditLog (append-only, all mutations)
  │
  ├── CrossChapterCampaigns (Org Admin creates; references multiple chapters)
  │     ├── ParticipatingChapters
  │     ├── Playbook (shared across chapters)
  │     └── TaskInstances (routed to chapter-local volunteer pools)
  │
  ├── Users → Roles (PlatformAdmin, OrgAdmin, ChapterLead, Captain, Coordinator, Volunteer)
  │     └── HomeChapter (every user belongs to one; can opt in to cross-chapter work)
  │
  ├── Volunteers (org-wide identity, chapter-affiliated)
  │     ├── AvailabilityWindows
  │     ├── SkillTags
  │     ├── NotificationPreferences
  │     ├── RewardAccount (single org-wide balance across all chapters)
  │     └── FulfillmentOrders (physical swag shipments)
  │
  ├── Sessions (facilitated meetings, chapter-scoped)
  │     ├── Participants
  │     ├── MeetingProviderRecord (Zoom link, etc.)
  │     └── SessionNotes
  │
  └── AuditLog (org-wide, append-only)

Targets (may span campaigns; chapter-scoped by default, shareable cross-chapter)
  └── EngagementHistory (all touchpoints, all campaigns)
```

---

## Workflow Engine *(planned — not yet implemented)*

> **Status:** The domain model (Playbook, PlaybookStep, TaskInstance, EngagementRecord) is fully defined. No orchestration logic, sagas, or event-driven processing exists yet. The `Manhandling.Workers` project is a default `BackgroundService` template.

**Planned design:** Playbook progression will be managed per `(Campaign × Target)`. Planned event flow:

```
TaskInstanceCreated
TaskInstanceAssigned
TaskInstanceCompletionSubmitted
TaskInstanceCompleted        → triggers PlaybookStepCompletionEvaluated
PlaybookStepCompletionEvaluated → unlocks next steps → TaskInstanceCreated (loop)
CampaignGoalReached          → triggers RewardProcessingRequested
RewardProcessingRequested    → points credited, badges evaluated, fulfillment queued
```

Implementation approach (MassTransit sagas, in-process orchestrator, or other) is TBD.

---

## Rewards Engine *(planned — not yet implemented)*

> **Status:** The domain model (RewardAccount, FulfillmentOrder, PlaybookStep.PointsValue) is defined. The `Manhandling.Rewards` feature project is scaffolded but contains no logic.

**Planned behavior:** A rewards worker will listen for task completion events and:

1. Credit points to the volunteer's RewardAccount
2. Evaluate badge rules (data-driven, against the volunteer's full completion history)
3. Publish badge-awarded notifications
4. Check fulfillment tier thresholds → prompt for shipping address
5. Queue fulfillment orders (Printful or swappable provider)

---

## Multi-Tenancy & Chapter Isolation

> **Status:** The domain model encodes `OrganizationId` and `ChapterId` on all relevant entities. Query-level filtering is **not yet implemented** — it will need to be enforced in Dapper repository methods when the application layer is built.

A single centralized deployment will serve all organizations and all chapters. Isolation is designed at two levels:

| Level | Key | Scope |
|---|---|---|
| **Organization** | `OrganizationId` | Hard boundary — orgs never see each other's data |
| **Chapter** | `ChapterId` | Soft boundary within an org — most queries filter by chapter |

All Dapper queries will include an explicit `WHERE "OrganizationId" = @OrgId` clause at the data layer so no query can accidentally cross org boundaries. Chapter-scoped queries will add a `ChapterId` filter on top.

**Cross-chapter campaigns** are the deliberate exception: an Org Admin creates a campaign that references multiple `ChapterId` values. Task Instances within a cross-chapter campaign are still routed to chapter-local volunteer pools — the cross-chapter layer is coordination, not data-mixing. Reporting aggregates across participating chapters while preserving per-chapter breakdowns.

Volunteer identity and reward accounts are org-wide (keyed by `OrganizationId` + `UserId`), so a volunteer who contributes across chapters sees a single unified profile, point balance, and badge collection.

---

## Identity & Authentication *(planned — domain model defined, no auth wired up)*

> **Status:** The domain model supports identity federation (User, LinkedIdentity, IdentityProviderMapping entities are fully defined). No authentication middleware, OAuth packages, or login flows are implemented yet. See [Discord Identity Provider](DISCORD_IDP.md) for the planned integration design.

### Primary IdP: Discord OAuth

PauseAI's Discord server is the **planned primary identity provider**. At login, the platform will:

1. Authenticates the user via Discord OAuth (`email` + `guilds` + `guilds.members.read` scopes)
2. Retrieves the user's guild memberships via the Discord API
3. Maps guild IDs → chapters (a config-driven lookup table: `GuildId → ChapterId`)
4. Maps Discord roles within each guild → Manhandling roles (`@National Leader` → `ChapterLead`, `@Coordinator` → `Coordinator`, etc.)
5. Provisions or updates the local `User` entity, setting the `HomeChapter` to the matching chapter

If a user is a member of multiple mapped guilds (e.g., the main PauseAI server *and* a country-specific server), the platform creates a **single user identity** with a home chapter derived from the most specific guild, plus cross-chapter opt-ins for any additional guilds.

### Guild-to-Chapter Mapping

Chapters can be mapped from two sources:

| Source | Mechanism | Example |
|---|---|---|
| **Roles in the main guild** | A Discord role on the primary server maps to a chapter | `@PauseAI US` role → PauseAI US chapter |
| **Separate guild** | A standalone Discord server maps to a chapter | PauseAI Nederland's own server → PauseAI NL chapter |

Both can coexist. A volunteer with the `@PauseAI US` role on the main server and membership in the separate PauseAI Nederland guild will be recognized in both chapters, with the most specific (separate guild) taking precedence as home chapter.

The mapping is stored as configuration in the database (`IdentityProviderMapping` table), editable by Org Admins:

```
IdentityProviderMapping
  ├── OrganizationId
  ├── ProviderType          (Discord, Google, SAML, etc.)
  ├── ExternalIdentifier    (guild ID, tenant ID, etc.)
  ├── ChapterId             (null = org-wide)
  ├── RoleMappings[]        (external role → Manhandling role)
  └── IsActive
```

### Identity Federation for Secondary Providers

Some chapters maintain their own identity systems outside Discord — a Google Workspace, a Slack workspace, a mailing list, or even a separate authentication system. The platform supports **identity linking** so these users are brought into the fold without forcing everyone onto Discord:

**Supported provider types (v1):**
- Discord OAuth (primary)
- Google OAuth (chapter-specific Google Workspace)
- Email magic link (for chapters with mailing-list-only identity)

**Planned (v2+):**
- SAML/OIDC federation (for chapters with enterprise IdPs)
- Slack OAuth
- Custom webhook-based verification

### Account Linking Flow

```
1. User logs in via any supported provider
2. Platform checks for an existing user with the same verified email
   ├── Match found → link the new provider to the existing account
   │                  (user confirms on next login: "We found an existing account — merge?")
   └── No match   → create a new user, assign home chapter from provider mapping
3. A user can have multiple linked providers (Discord + Google + email)
4. Any linked provider can be used to log in — they all resolve to the same User entity
5. The "primary" provider is whichever one was used first (can be changed in settings)
```

### Identity Data Model

```
User
  ├── UserId (internal, stable)
  ├── OrganizationId
  ├── HomeChapterId
  ├── LinkedIdentities[]
  │     ├── ProviderType       (Discord, Google, Email, etc.)
  │     ├── ExternalUserId     (Discord user ID, Google sub, email address)
  │     ├── ExternalUsername    (display name from provider)
  │     ├── VerifiedEmail       (from provider, used for linking)
  │     ├── IsPrimary          (bool)
  │     ├── LinkedAt           (timestamp)
  │     └── ProviderMetadata   (JSON — guild memberships, roles, avatar URL, etc.)
  └── Roles[]  (resolved from linked identities + manual assignments)
```

### Migration Path for Existing Members

For PauseAI's existing volunteers (currently tracked in Airtable and Discord):

1. **Bulk import** — an admin tool ingests the Airtable volunteer export, creating stub `User` records with email addresses
2. **First login** — when a volunteer logs in via Discord, the platform matches their Discord email to the stub record and links the accounts
3. **Unmatched stubs** — after a grace period, unmatched stubs can be sent an invite email with a magic link to claim their account
4. **Chapter leaders review** — a dashboard shows linked vs. unlinked accounts per chapter so leads can follow up

---

## Provider Abstractions *(planned — not yet implemented)*

> **Status:** No provider interfaces or implementations exist in the codebase yet. The `Manhandling.Infrastructure` project is scaffolded but empty. These interfaces will be defined in the Application layer and implemented in Infrastructure.

**Planned interfaces:**

```csharp
IMeetingProvider       // Video rooms (Twilio planned)
IConferenceProvider   // Voice conferences (Twilio planned)
IEmailProvider        // Transactional email (SendGrid planned)
ISmsProvider          // SMS notifications (Twilio planned)
IFulfillmentProvider  // Swag fulfillment (Printful planned)
IStorageProvider      // File/artifact storage (S3-compatible planned)
```

Each will have a concrete implementation and a stub for testing. Swapping providers will be a DI configuration change, not a code change.

---

## Deployment

### Local Development

```bash
# Prerequisites: Docker Desktop, .NET 10 SDK
dotnet run --project Code/Aspire/Manhandling.AppHost
# Opens the Aspire dashboard — use it to find URLs for:
#   - Web app, API, pgAdmin (ports are dynamically assigned by Aspire)
```

### Production *(not yet configured)*

**Planned target:** DigitalOcean App Platform + Managed Databases.

| Component | DO Service |
|---|---|
| Web + API | App Platform (containerized) |
| Workers | App Platform (separate component) |
| PostgreSQL | Managed Database |
| Container images | DigitalOcean Container Registry |
| Secrets | App Platform environment secrets |
