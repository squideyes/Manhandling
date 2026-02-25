# Architecture

## Tech Stack

| Layer | Technology | Why |
|---|---|---|
| Language | C# 14 | Modern features, records, discriminated unions |
| Runtime | .NET 10 | LTS, performance, minimal APIs |
| Web Frontend | Blazor Web App (.NET 10) | Server + Auto interactive render modes, real-time updates via SignalR |
| Mobile | .NET MAUI Blazor Hybrid | Native iOS/Android/Windows shell, shared Blazor UI components |
| Orchestration | .NET Aspire | Wires services together; built-in telemetry |
| Database | PostgreSQL + EF Core | Relational integrity for complex workflow state |
| DB Admin | pgAdmin (containerized) | Standard tooling |
| Cache | Redis | Rate limiting, session state, presence, reward counters |
| Message Bus | RabbitMQ via MassTransit | Workflow sagas, notification fanout, fulfillment events |
| Meetings (Video) | Twilio Programmable Video | IMeetingProvider interface. See [Twilio Integration](TWILIO.md) |
| Meetings (Voice) | Twilio Programmable Voice | IConferenceProvider interface. Phone banks, outbound dialing |
| Email | SendGrid (swappable) | IEmailProvider interface |
| SMS | Twilio (swappable) | ISmsProvider interface |
| Fulfillment | Printful API (swappable) | IFulfillmentProvider interface |
| Storage | DigitalOcean Spaces (S3-compatible) | Artifacts, exports, generated PDFs |
| Hosting | DigitalOcean App Platform + Managed DBs | Managed, scalable, cost-predictable |
| CI/CD | GitHub Actions → DOCR → App Platform | Standard deploy pipeline |

---

## Solution Structure

```
Manhandling/
├── Code/
│   ├── Aspire/
│   │   ├── Manhandling.AppHost/           # Aspire host — wires all services + dependencies
│   │   └── Manhandling.ServiceDefaults/   # Shared telemetry, health, resilience config
│   ├── Core/
│   │   ├── Manhandling.Domain/            # Entities, value objects, domain events, enums
│   │   ├── Manhandling.Application/       # CQRS commands/queries (MediatR), use cases
│   │   └── Manhandling.Common/            # Shared contracts and helpers
│   ├── Infrastructure/
│   │   ├── Manhandling.Infrastructure/    # External adapters, provider implementations
│   │   ├── Manhandling.Data/              # EF Core DbContext, entity configurations
│   │   └── Manhandling.Migrations/        # EF Core migrations (design-time factory)
│   ├── UI/
│   │   ├── Manhandling.Api/               # ASP.NET Core Web API (BFF for web + mobile)
│   │   ├── Manhandling.Web/               # Blazor Web App (volunteer + coordinator UX)
│   │   └── Manhandling.Mobile/            # .NET MAUI Blazor Hybrid (field volunteer app)
│   ├── Workers/
│   │   └── Manhandling.Workers/           # Background: workflow engine, notifications, fulfillment
│   └── Features/
│       ├── Manhandling.Tasks/             # Task framework + built-in task type implementations
│       └── Manhandling.Rewards/           # Points engine, badge evaluator, fulfillment orchestrator
├── Tests/
│   ├── Manhandling.UnitTests/
│   ├── Manhandling.IntegrationTests/      # TestContainers for Postgres, Redis, RabbitMQ
│   └── Manhandling.E2ETests/             # Playwright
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

## Workflow Engine

Playbook progression is managed by a **MassTransit saga** per `(Campaign × Target)`. State is persisted to Postgres. Events flow through RabbitMQ.

```
TaskInstanceCreated
TaskInstanceAssigned
TaskInstanceCompletionSubmitted
TaskInstanceCompleted        → triggers PlaybookStepCompletionEvaluated
PlaybookStepCompletionEvaluated → unlocks next steps → TaskInstanceCreated (loop)
CampaignGoalReached          → triggers RewardProcessingRequested
RewardProcessingRequested    → points credited, badges evaluated, fulfillment queued
```

The saga handles retries, timeouts (task not completed in N days → coordinator alert), and escalation paths without custom orchestration code.

---

## Rewards Engine

The **Rewards Worker** listens for `TaskInstanceCompleted` events and:

1. Credits points to the volunteer's RewardAccount
2. Evaluates all badge rules for that volunteer (rules are data-driven, evaluated against the volunteer's full completion history)
3. If a badge is newly earned, publishes `BadgeAwarded` → triggers notification + profile update
4. Checks if a fulfillment tier has been newly crossed → volunteer prompted to confirm shipping address
5. If address confirmed, publishes `FulfillmentOrderRequested` → Fulfillment Worker calls Printful API

Badge rules are stored as configurable expressions (a simple rule DSL or JSON-serialized predicates) so Org Admins can create custom badges without a code deploy.

---

## Multi-Tenancy & Chapter Isolation

A single centralized deployment serves all organizations and all chapters. Isolation is enforced at two levels:

| Level | Key | Scope |
|---|---|---|
| **Organization** | `OrganizationId` | Hard boundary — orgs never see each other's data |
| **Chapter** | `ChapterId` | Soft boundary within an org — most queries filter by chapter |

EF Core global query filters enforce `OrganizationId` at the data layer so no query can accidentally cross org boundaries. Chapter-scoped queries add a `ChapterId` filter on top.

**Cross-chapter campaigns** are the deliberate exception: an Org Admin creates a campaign that references multiple `ChapterId` values. Task Instances within a cross-chapter campaign are still routed to chapter-local volunteer pools — the cross-chapter layer is coordination, not data-mixing. Reporting aggregates across participating chapters while preserving per-chapter breakdowns.

Volunteer identity and reward accounts are org-wide (keyed by `OrganizationId` + `UserId`), so a volunteer who contributes across chapters sees a single unified profile, point balance, and badge collection.

---

## Identity & Authentication

### Primary IdP: Discord OAuth

PauseAI's Discord server is the **primary identity provider**. See [Discord Identity Provider](DISCORD_IDP.md) for the ASP.NET integration details. At login, the platform:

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

## Provider Abstractions

All external integrations are behind interfaces with a single concrete implementation and a stub for testing:

```csharp
IMeetingProvider       // TwilioMeetingProvider (Video rooms)
IConferenceProvider   // TwilioConferenceProvider (Voice conferences)
IEmailProvider        // SendGridEmailProvider
ISmsProvider          // TwilioSmsProvider
IFulfillmentProvider  // PrintfulFulfillmentProvider
IStorageProvider      // DigitalOceanSpacesProvider
```

Swapping providers is a dependency injection configuration change, not a code change.

---

## Deployment

### Local Development

```bash
# Prerequisites: Docker Desktop, .NET 10 SDK
dotnet run --project Code/Aspire/Manhandling.AppHost
# Aspire dashboard:  https://localhost:15888
# Web app:           https://localhost:5001
# pgAdmin:           http://localhost:5050
# RabbitMQ console:  http://localhost:15672
```

### Production (DigitalOcean)

| Component | DO Service |
|---|---|
| Web + API | App Platform (containerized) |
| Workers | App Platform (separate component) |
| PostgreSQL | Managed Database |
| Redis | Managed Redis |
| RabbitMQ | Droplet or CloudAMQP SaaS |
| Container images | DigitalOcean Container Registry |
| File storage | Spaces (S3-compatible) |
| Secrets | App Platform environment secrets |

