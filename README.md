# Manhandling

> **A CRM for civic volunteer engagement.** Orchestrate multi-step campaigns, route tasks to volunteers, and celebrate participation with real rewards.

The name *Manhandling* and the core concept originated with **Liron Shapira**, host of [Doom Debates](https://www.youtube.com/@DoomDebates).

---

## Documentation

| Document | Description |
|---|---|
| [Product Vision](Docs/VISION.md) | Roles, core concepts, task types, campaign flow, gamification & rewards, design principles |
| [Architecture](Docs/ARCHITECTURE.md) | Tech stack, solution structure, domain model, workflow engine, deployment |
| [Contributing](Docs/CONTRIBUTING.md) | Fork & branch workflow, PR process, commit conventions, code style |
| [Database](Docs/DATABASE.md) | ER diagram, table catalog, enums, JSON columns, migrations workflow |
| [Discord Identity Provider](Docs/DISCORD_IDP.md) | Discord OAuth setup, guild-to-chapter mapping, role sync, identity federation |
| [Twilio Integration](Docs/TWILIO.md) | Video rooms, voice conferences, phone banks, tokens, webhooks, recording |

---

## Quick Start

```bash
# Prerequisites: Docker Desktop, .NET 10 SDK
dotnet run --project Code/Aspire/Manhandling.AppHost
```

---

*Manhandling — because good intentions don't write themselves.*