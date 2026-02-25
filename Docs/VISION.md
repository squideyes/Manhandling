# Product Vision

> **A CRM for civic volunteer engagement.** Manhandling orchestrates multi-step campaigns across teams of volunteers, tracks who did what, celebrates participation with real rewards, and keeps coordinators focused on the next right action — not on spreadsheets.

---

## The Big Idea

Most volunteer platforms ask: *"Who signed up?"* Manhandling asks: *"What needs to happen next, and who's the best person to do it?"*

A campaign isn't a single event — it's a **playbook**: a sequence of tasks, some dependent on others, some parallel, some done by the same volunteer, some handed off to a specialist. The platform tracks the playbook's progress, routes tasks to available volunteers, facilitates the work, logs the result, and rewards participation — all with the minimum friction possible for everyone involved.

Think of it as a lightweight CRM where the "clients" are civic targets (a congressional office, a school board, a city council) and the "account team" is a rotating cast of volunteers, each playing to their strengths.

---

## First Target: PauseAI

Manhandling is being built as an adjunct to [PauseAI](https://pauseai.info), the global movement calling for a pause on frontier AI development. PauseAI already has chapters in 17+ countries (US, UK, Netherlands, France, Germany, Italy, Australia, Canada, Kenya, Nigeria, and more), hundreds of volunteers, and a Discord server that serves as their central community hub.

**Why PauseAI first?** Their existing operational pain points map directly to Manhandling's design:

- **Coordination happens manually** — chapter leaders juggle volunteers via Discord DMs, Airtable, and Google Drive.
- **Campaign state lives in spreadsheets** — there's no systemic way to track which volunteers have completed which outreach steps against which targets.
- **Chapters operate independently** — each country chapter has its own culture and sometimes its own tooling, but global campaigns need cross-chapter coordination.
- **Identity is fragmented** — PauseAI's Discord is the de facto identity system, but some chapters maintain separate Discord servers, mailing lists, or Slack workspaces.

Manhandling will use **PauseAI's Discord as its primary identity provider**, mapping guild membership and roles to chapters and permissions. Chapters with separate identity systems will be brought into the fold via an **identity federation** layer — see [Architecture: Identity & Authentication](ARCHITECTURE.md#identity--authentication) for details.

While PauseAI is the first deployment, the platform is designed to be **org-agnostic**. Any civic organization with a chapter structure and volunteer outreach workflows can adopt it.

---

## Who Uses It?

| Role | Scope | Responsibility | Complexity They See |
|---|---|---|---|
| **Volunteer** | Chapter | Completes assigned tasks | Very low — just "here's what to do next" |
| **Campaign Captain** | Chapter | Designs and monitors campaigns | Medium — playbook builder + live dashboard |
| **Outreach Coordinator** | Chapter | Matches volunteers to open tasks, facilitates sessions | Medium — queue-driven, action-oriented |
| **Chapter Lead** | Chapter | Manages chapter members, settings, and reward budgets | Low — mostly setup, then hands-off |
| **Org Admin** | Organization | Manages all chapters, global config, cross-chapter campaigns | Low — strategic oversight |
| **Platform Admin** | Global | Oversees entire deployment across all orgs | Technical |

> Volunteers should never have to think about the system. They log in, see one clear card — "Here's your next task" — and get it done.

---

## Core Concepts

### The Chapter
A **Chapter** is a regional or thematic division within an organization — for example, *PauseAI US*, *PauseAI UK*, *PauseAI Global*. Every organization has at least one chapter. Chapters own their own volunteers, coordinators, campaigns, and reward budgets. A single centralized deployment serves all chapters; data isolation happens at the chapter level.

Most work is **chapter-scoped**: a campaign run by PauseAI US involves US volunteers contacting US targets. However, some campaigns are **cross-chapter** — an Org Admin can create a campaign that spans multiple chapters (e.g., a coordinated global push), drawing volunteers from each. Cross-chapter campaigns roll up to the org level for reporting while still respecting each chapter's operational autonomy.

Volunteers belong to a **home chapter** but can opt in to cross-chapter campaigns. Their points and badges accumulate into a single org-wide profile.

### The Target
A **Target** is who or what the campaign is trying to influence: a congressional office, a regulatory body, a media outlet, a school board. Targets have contact records (phone, address, email, staff names), a history of all interactions made against them, and a status that reflects the cumulative campaign impact. Targets are chapter-scoped by default but can be shared across chapters when referenced by a cross-chapter campaign.

### The Campaign
A **Campaign** is an organized effort to move a Target (or set of Targets) on a specific issue. It has a goal, a deadline, a budget for rewards, and a **Playbook**. Most campaigns belong to a single chapter. Cross-chapter campaigns are created by an Org Admin and specify which chapters participate.

### The Playbook
A **Playbook** is the campaign's task graph — a series of steps, some sequential, some parallel. Each step defines:

- **What task type** needs to be done (email, call, brochure mail, social share, attended meeting, etc.)
- **Who can do it** — any volunteer, a specific volunteer, a volunteer with a specific skill tag, or the coordinator
- **When it unlocks** — immediately, after a prior step completes, after a date, or manually triggered
- **How it's completed** — facilitated (Coordinator-run session), self-reported (volunteer marks done), auto-verified (platform detects completion), or coordinator-reported (Coordinator marks it done on behalf of volunteer)

Playbook steps are reusable templates. A "Congressional Office Full Court Press" playbook might look like:

```
Step 1: Email the office          → any volunteer (self-reported)
Step 2: Follow-up phone call      → any volunteer (facilitated session)  [unlocks after Step 1]
Step 3: Mail a brochure packet    → volunteer with mailing skill (self-reported)  [parallel with Step 2]
Step 4: Attend district meeting   → any volunteer (self or coordinator-reported)  [unlocks after Step 2]
Step 5: Post-visit social share   → any volunteer (self-reported)  [unlocks after Step 4]
```

Steps 2 and 3 can be done by the same volunteer or different people. The platform doesn't care — it just knows the step needs a body.

### The Task Instance
When a Playbook step is activated for a specific Target, a **Task Instance** is created. A Task Instance is the actual unit of work: it has an assignee (or is unassigned and in the pool), a status, a due date, completion notes, and artifacts (letters sent, call logs, photos).

Task Instances are separate from the volunteers who complete them. A step in a playbook doesn't belong to a person — it belongs to the campaign. People pick up tasks, complete them, and move on.

### The Engagement Record
Every interaction between a volunteer and a Target is recorded as an **Engagement Record**: timestamped, attributed, typed, and linked to the Task Instance that produced it. This is the CRM layer — over time you build a rich picture of every touchpoint a Target has received.

---

## Task Types

The platform ships with a framework and a set of built-in task types. New types are plug-in modules.

| Task Type | Completion Method | Notes |
|---|---|---|
| **Write & Send Email** | Self-reported or auto-verified | Template provided, volunteer personalizes |
| **Phone Call** | Facilitated or self-reported | Script provided, call log captured |
| **Send Physical Mail** | Self-reported | Address prefilled, tracking optional |
| **Attend Event** | Self or coordinator-reported | Can include check-in QR code |
| **Social Media Post** | Self-reported with link | URL captured as artifact |
| **In-Person Meeting** | Coordinator-reported | Coordinator logs outcome on behalf of team |
| **Petition Signature** | Auto-verified (link tracking) | Platform detects submission |
| **Submit Public Comment** | Self-reported | Form guidance + confirmation screenshot |
| **Recruit Another Volunteer** | Auto-verified | New signup attributed to recruiter |
| **Custom / Freeform** | Coordinator-reported | Catch-all for edge cases |

### Completion Methods Explained

- **Facilitated** — Coordinator schedules a session (video call), runs the volunteer through the task in real time, and marks it complete.
- **Self-reported** — Volunteer completes the task on their own and marks it done in the app, optionally with a note or screenshot.
- **Coordinator-reported** — Coordinator marks a task complete on behalf of a volunteer (for in-person or offline activities).
- **Auto-verified** — Platform detects completion through a link click, form submission tracker, or referral code.

Any task type can support multiple completion methods. The Playbook step specifies which method applies for that campaign.

---

## Multi-Step Campaign Flow

Here's how a full campaign plays out end-to-end:

**1. Captain builds the Playbook** — drags and drops task steps, sets dependencies, sets assignability rules, sets completion methods. Can clone from an existing playbook template.

**2. Campaign opens** — the system activates Step 1 task instances for all enrolled Targets. Unassigned tasks appear in the **Task Pool**.

**3. Coordinators staff the pool** — they see unassigned tasks and either assign them to specific volunteers or open them to volunteer self-selection.

**4. Volunteers get notified** — "A new task is available for you." One tap to claim it or confirm the assignment.

**5. Volunteer completes the task** — with whatever support the task type provides (templates, scripts, facilitated session). Marks it done.

**6. Playbook advances** — completion triggers unlock checks. Newly unlocked steps create new Task Instances, which flow back into the pool. Coordinators are notified.

**7. Parallel tracks run independently** — Volunteer A finishes Step 2 (call), while Volunteer B completes Step 3 (mail brochure) the same day. Neither blocks the other.

**8. Campaign reaches goal** — all Targets reach their terminal playbook step. Captain closes the campaign. Reward processing runs.

---

## Gamification & Rewards

Participation isn't just tracked — it's celebrated. The rewards system is designed to feel genuine rather than gimmicky.

### Points & Levels
Every Task Instance completion earns points. Points scale by task difficulty/impact (a facilitated call is worth more than a social share). Volunteers accumulate points into a single org-wide profile regardless of which chapter's campaign earned them. This means a volunteer who contributes to both PauseAI US and PauseAI Global campaigns sees one unified level and point balance. Levels have titles the org can customize (e.g., "Advocate" → "Champion" → "Senator's Nightmare").

### Badges
Badges are earned for specific achievements. They display on a volunteer's profile and can be shared socially.

**Built-in badge triggers (org-customizable):**

| Badge | Trigger |
|---|---|
| First Step | Complete your first task |
| On a Roll | Complete 5 tasks in a 30-day window |
| Full Court Press | Complete all steps in a single campaign |
| Specialist | Complete 10 tasks of the same type |
| Recruiter | Refer 3 volunteers who complete at least one task |
| Call Champion | Complete 25 phone call tasks |
| Letter Writer | Send 10 written communications |
| Showing Up | Attend 3 in-person events |
| Long Haul | Active participant across 6+ months |
| Org custom... | Org admins can define any trigger logic |

### Digital Rewards
- Profile badges and flair visible to other volunteers
- Personalized "impact report" — "Your calls reached 4 congressional offices this month"
- Certificate of participation (PDF, auto-generated and emailed)
- Leaderboard visibility (opt-in; privacy-respecting)
- Recognition in campaign close-out emails sent to all participants

### Physical Rewards
Volunteers who hit reward thresholds can unlock physical swag. The platform integrates with a fulfillment provider (Printful or a custom integration) to ship items on the org's behalf.

**Swag tiers (org-configurable):**

| Points Threshold | Example Swag |
|---|---|
| 100 pts | Sticker pack |
| 250 pts | Branded tote bag |
| 500 pts | T-shirt |
| 1,000 pts | Hoodie or cap |
| 2,500 pts | Premium item (jacket, etc.) |
| Milestone | Handwritten thank-you from the org |

Volunteers enter their shipping address when they hit a tier. The platform queues a fulfillment order and tracks shipment status. Coordinators see a fulfillment dashboard to monitor pending orders and costs.

Physical reward budgets are tracked per chapter and surfaced in the admin panel before they become a surprise. Org Admins see a consolidated view across all chapters; Chapter Leads see only their own.

### Social & Community
- Public campaign milestone announcements ("The Environment Campaign just hit 500 completed tasks!")
- Volunteer spotlight — org can feature a volunteer of the week in the app and in email digests
- Referral tracking — volunteers get credit for bringing in new participants
- Team challenges — optional group goals with shared rewards (e.g., "If the team completes 100 calls this week, everyone gets a badge")

---

## Simplification at Every Level

Complexity is the enemy of volunteer retention. Deliberate UX choices throughout:

### For Volunteers
- **One-screen home** — a single card showing the next assigned task with one primary action button. Everything else is secondary.
- **No account required to receive tasks** — coordinators can send a magic link to complete a one-time task without registration.
- **SMS-first option** — volunteers who don't want an app receive task prompts by text, reply to confirm, and receive follow-up by text. Platform handles the translation.
- **Progressive profiling** — ask for the minimum at signup; collect preferences and availability over time, in context.
- **Zero-training goal** — a new volunteer's first session should require no prior explanation.

### For Coordinators
- **Queue-driven UX** — Coordinators see a prioritized action queue, not a list of campaigns. "Here's what needs your attention right now." One action at a time.
- **Bulk assignment** — assign a task type to all available volunteers in a campaign with one click.
- **Smart suggestions** — "Volunteer Maria has done 8 phone calls and has availability tomorrow. Assign her?" (rule-based in v1, ML-assisted later)
- **Session templates** — save a facilitation script + agenda once, reuse it for every call session of that type.
- **Mobile-first coordination** — Coordinators can manage their queue entirely from a phone.

### For Campaign Captains
- **Playbook templates** — clone a proven playbook rather than building from scratch.
- **Progress at a glance** — campaign dashboard shows a simple funnel: steps activated → in progress → completed, per Target.
- **Automated step advancement** — once a step completes, the next one opens automatically. Captains only intervene for exceptions.
- **Dry-run mode** — preview how a playbook will flow before publishing, with simulated completion triggers.

### For Chapter Leads
- **Sensible defaults** — the platform works out of the box with minimal configuration. Customization is available but never required.
- **One-click invite** — add a Coordinator with an email; the platform handles the rest.
- **Chapter dashboard** — see volunteer count, active campaigns, reward budget spent, and pending fulfillment orders at a glance.
- **Cost visibility** — reward budgets, fulfillment costs, and communication costs surfaced in a single spend dashboard for the chapter.

### For Org Admins
- **Cross-chapter campaigns** — launch a campaign that spans multiple chapters with a unified playbook and per-chapter task pools.
- **Consolidated reporting** — see aggregate metrics across all chapters, or drill into a single chapter.
- **Chapter provisioning** — spin up a new chapter with one form: name, region, lead. Everything else inherits org defaults.
- **Global config** — set org-wide reward tiers, badge rules, and provider integrations once. Chapters inherit unless they override.

---

## Roadmap

- ML-assisted volunteer matching ("who's most likely to say yes this week?")
- Native mobile apps (API is mobile-ready from day one)
- Bidirectional calendar sync (iCal links ship in v1; full sync is v2)
- Custom badge builder UI for Org Admins (v1 uses config files)
- Volunteer-facing public campaign pages for recruitment
- Salesforce / NationBuilder / Action Network CRM sync
- Advanced analytics: cohort analysis, volunteer lifetime value, campaign ROI
- Team challenges and group reward mechanics
- Volunteer-to-volunteer peer recognition
- White-label / custom domain per org

---

## Design Principles

**Tasks are not people.** A playbook step exists independently of who completes it. Volunteers pick up tasks; tasks don't belong to volunteers until assigned. This separation is the key to flexible, team-based campaigns.

**The coordinator's job is routing, not herding.** The system should do the administrative work — tracking state, sending reminders, advancing the playbook — so coordinators can focus on the human work of motivation and facilitation.

**Reward the behavior you want to see.** Points and badges reinforce completion, not just sign-up. Physical swag signals that the org values the volunteer's time enough to spend real money on them.

**Every external dependency is behind an interface.** The business logic never calls Zoom, Twilio, or Printful directly. This makes testing trivial and vendor switching painless.

**Simplicity is a feature, not a compromise.** If adding a feature makes the volunteer's home screen more complicated, the feature needs to be reconsidered or hidden behind progressive disclosure.

**Chapters are autonomous by default, connected when it matters.** A chapter should be able to run independently without ever thinking about other chapters. Cross-chapter coordination is opt-in, initiated by Org Admins, and never forced. One deployment, many chapters, zero friction between them.

---

*Manhandling — because good intentions don't write themselves.*