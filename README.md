# Manhandling

> **A CRM for civic volunteer engagement.** Orchestrate multi-step campaigns, route tasks to volunteers, and celebrate participation with real rewards.

The name *Manhandling* and the core concept originated with **Liron Shapira**, host of [Doom Debates](https://www.youtube.com/@DoomDebates).

---

## Status

**Early-stage scaffolding.** The domain model, database schema, and project structure are in place. Application logic, API endpoints, UI, authentication, and external integrations are not yet implemented. See [Architecture](Docs/ARCHITECTURE.md) for details on what's built vs. planned.

## Documentation

| Document | Description |
|---|---|
| [Product Vision](Docs/VISION.md) | Roles, core concepts, task types, campaign flow, gamification & rewards, design principles |
| [Architecture](Docs/ARCHITECTURE.md) | Tech stack, solution structure, domain model, planned engines, deployment |
| [Contributing](Docs/CONTRIBUTING.md) | Fork & branch workflow, PR process, commit conventions, code style |
| [Database](Docs/DATABASE.md) | ER diagram, table catalog, enums, JSON columns, migrations workflow |
| [Discord Identity Provider](Docs/DISCORD_IDP.md) | *(design doc)* Discord OAuth setup, guild-to-chapter mapping, role sync |
| [Twilio Integration](Docs/TWILIO.md) | *(design doc)* Video rooms, voice conferences, phone banks, tokens, webhooks |

---

## Quick Start

```bash
# Prerequisites: Docker Desktop, .NET 10 SDK
dotnet run --project Code/Aspire/Manhandling.AppHost
```

---

*Manhandling — because good intentions don't write themselves.*