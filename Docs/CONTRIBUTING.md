# Contributing to Manhandling

Thanks for your interest in contributing! Manhandling is an open-source civic volunteer engagement platform, and we welcome contributions of all kinds — code, documentation, bug reports, design ideas, and testing.

---

## Getting Started

1. **Fork the repository** on GitHub.
2. **Clone your fork** locally:
   ```bash
   git clone https://github.com/<your-username>/Manhandling.git
   cd Manhandling
   ```
3. **Install prerequisites:**
   - [.NET 10 SDK](https://dotnet.microsoft.com/download)
   - [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for Aspire local dev)
4. **Build and verify** everything compiles:
   ```bash
   dotnet build
   ```
5. **Run the app** via Aspire:
   ```bash
   dotnet run --project Code/Manhandling.AppHost
   ```

---

## Contribution Workflow

### 1. Find or Create an Issue

- Browse [open issues](../../issues) for something that interests you.
- If you have a new idea or found a bug, **open an issue first** so we can discuss scope before you invest time coding.
- Comment on the issue to let others know you're working on it.

### 2. Create a Branch

Always branch from `main`. Use a descriptive name:

```bash
git checkout main
git pull origin main
git checkout -b <type>/<short-description>
```

**Branch naming conventions:**

| Prefix | Use For |
|---|---|
| `feature/` | New functionality |
| `fix/` | Bug fixes |
| `docs/` | Documentation changes |
| `refactor/` | Code restructuring (no behavior change) |
| `test/` | Adding or updating tests |
| `chore/` | Build config, CI, dependency updates |

Examples: `feature/playbook-builder`, `fix/task-assignment-race-condition`, `docs/api-endpoints`.

### 3. Do the Work

- Make focused, incremental commits. Each commit should represent a logical unit of change.
- Write clear commit messages:
  ```
  feat: add volunteer availability calendar component

  - Added weekly availability grid to volunteer profile
  - Wired up to Application layer via MediatR command
  - Closes #42
  ```
- Follow the [Conventional Commits](https://www.conventionalcommits.org/) format when possible: `feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`.

### 4. Keep Your Branch Up to Date

Rebase on `main` regularly to avoid painful merge conflicts:

```bash
git fetch origin
git rebase origin/main
```

### 5. Run Tests Before Pushing

```bash
dotnet test
```

All existing tests must pass. If your change modifies behavior, update or add tests accordingly.

### 6. Push and Open a Pull Request

```bash
git push origin <your-branch-name>
```

Then open a Pull Request (PR) against `main` on GitHub.

**In your PR description:**

- Reference the issue it addresses (e.g., "Closes #42")
- Summarize what changed and why
- Note any areas where you'd like specific review feedback
- Include screenshots or GIFs for UI changes

### 7. Code Review

- At least one maintainer will review your PR.
- Be responsive to feedback — we aim for quick, constructive reviews.
- Push follow-up commits to the same branch to address review comments. Don't force-push during review unless asked.

### 8. Merge

Once approved, a maintainer will merge your PR. We use **squash merges** to keep `main` history clean.

---

## Code Style & Conventions

- **C# conventions** — follow standard .NET naming and formatting. Use `dotnet format` if in doubt.
- **Nullable reference types** are enabled project-wide. Don't suppress warnings without a comment explaining why.
- **Clean Architecture boundaries** — Domain has no dependencies. Application depends only on Domain. Infrastructure implements Application interfaces. Don't shortcut the layers.
- **Interfaces for external services** — any new external integration must be behind an interface (see `IMeetingProvider`, `IEmailProvider`, etc. in the README).
- **No business logic in controllers or endpoints** — API endpoints should delegate to Application layer commands/queries.

---

## What Makes a Good Contribution

- **Bug fixes** with a regression test
- **Tests** for untested code paths
- **Documentation** improvements — typo fixes, clearer explanations, new guides in `Docs/`
- **New task types** following the existing task framework in `Manhandling.Tasks`
- **Accessibility improvements** to the Blazor frontend
- **Performance improvements** with before/after benchmarks

---

## Reporting Bugs

Open an issue with:

- Steps to reproduce
- Expected vs. actual behavior
- .NET version, OS, and browser (if frontend-related)
- Logs or stack traces if available

---

## Suggesting Features

Open an issue tagged as a feature request. Describe:

- The problem or opportunity
- Who benefits (which role — Volunteer, Coordinator, Captain, Admin?)
- A rough idea of the solution (optional but helpful)

We'll discuss feasibility and scope before anyone starts building.

---

## Code of Conduct

Be respectful, be constructive, assume good intent. We're all here because we believe civic engagement matters. Toxic behavior, harassment, or discrimination of any kind will not be tolerated.

---

## Questions?

If you're unsure about anything — where to start, how something works, whether an idea fits — open a discussion or reach out in the project's communication channels. There are no dumb questions, only undocumented answers.

