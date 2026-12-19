# Campus Sync — GitHub Repository & Collaboration Guide

This document establishes the official Git and GitHub workflow standards for the Campus Sync project. Following these guidelines ensures codebase integrity, prevents credential exposure, preserves clear commit history, and streamlines deployment.

---

## 1. Branching Strategy

Campus Sync adheres to a clean, production-oriented branching model:

```
  main (Stable, tagged releases, demo-ready)
    ▲
    │ (Pull Requests / Release merges)
  develop (Active integration branch)
    ▲
    │
  feature/*, fix/*, refactor/* (Isolated feature or bugfix branches)
```

### Branch Roles
1. **`main`**:
   - The primary, stable, production-ready branch.
   - Every commit on `main` must compile cleanly (`dotnet build`) and pass the full test suite (`dotnet test`).
   - Represents demo-ready milestone checkpoints.

2. **`develop`**:
   - The primary integration branch where ongoing features and fixes converge.
   - Tested continuously before merging into `main`.

3. **`feature/<name>`** (e.g., `feature/teacher-reservation-flow`, `feature/student-offline-timetable`):
   - Created from `develop` for new capabilities or isolated refactoring.
   - Merged back via Pull Request after peer review and green automated tests.

4. **`fix/<issue-name>`** (e.g., `fix/cutoff-time-calculation`):
   - Dedicated branches for resolving specific defects or edge cases.

---

## 2. Commit Message Conventions

We enforce the **Conventional Commits** standard (`type(scope): subject`).

### Format
```
<type>(<scope>): <short description in imperative mood>

[optional body providing rationale and details]

[optional footer referencing issue/BR, e.g., Closes #42, Ref BR-01]
```

### Allowed Types
- **`feat`**: New user-facing feature or API capability.
- **`fix`**: Bug fix in backend, frontend, or database logic.
- **`docs`**: Documentation updates or architectural writeups.
- **`style`**: Visual polish, CSS tweaks, formatting (no functional change).
- **`refactor`**: Code restructuring without feature addition or bug resolution.
- **`test`**: Adding or updating unit/integration tests.
- **`chore`**: Maintenance tasks, build configuration, dependency updates.

### Examples
- `feat(reservation): implement double-booking room validation`
- `fix(cutoff): ensure 9 PM cutoff releases pending classes (BR-02)`
- `style(ui): standardize status badge classes and responsive table margins`
- `docs(readme): add LocalDB setup and automated test instructions`

---

## 3. What to Commit vs. What to Exclude

### ✅ Must Be Committed
- **Source Code**: All C# backend files (`backend/**/*.cs`, `.csproj`, `.sln`).
- **Web Assets**: HTML views, CSS design tokens, and Vanilla JavaScript (`frontend/**/*`).
- **Database Scripts**: Schema creation, views, seed data, and constraint scripts (`database/*.sql`).
- **Tests**: Test suites, test runners, and mock HTTP fixtures (`backend/CampusSync.Tests/**/*`).
- **Documentation**: Markdown guides, architecture plans, and diagrams in `docs/` and `README.md`.
- **Configuration Templates**: Non-secret templates such as `appsettings.json` with localhost/LocalDB connections.

### 🚫 Strictly Forbidden from Commits
- **Compiled Binaries**: `bin/`, `obj/`, `*.dll`, `*.exe`, `*.pdb`.
- **IDE Metadata**: `.vs/`, `*.user`, `*.suo`, `.idea/`, `.vscode/` user settings.
- **Secrets & Credentials**: Private passwords, cloud connection strings, JWT signing keys, private API tokens.
- **Local Databases & Logs**: `*.mdf`, `*.ldf`, `*.log`, `*.db`, `*.sqlite`.
- **Operating System Artifacts**: `.DS_Store`, `Thumbs.db`, `desktop.ini`.
- **Node/Dependency Dumps**: `node_modules/` (not used by Campus Sync architecture).

---

## 4. Secret Prevention & Security Protocols

1. **Local Configuration**:
   - Keep development secrets in `appsettings.Development.json` or use `dotnet user-secrets`.
   - Ensure `appsettings.Development.json` is listed in `.gitignore`.
2. **Pre-Commit Verification**:
   - Always run `git status` and `git diff` before staging.
   - Scan for regex patterns like `Password=`, `Secret=`, `ApiKey=`.
3. **Emergency Secret Incident Response**:
   - If a credential is inadvertently committed, invalidate the key immediately at the provider/database level.
   - Rewrite git history using `git filter-repo` or BFG Repo-Cleaner before pushing.

---

## 5. Pull Request & Code Review Workflow

1. Push your branch: `git push origin feature/<name>`.
2. Open a Pull Request against `develop` (or `main` for release tags).
3. Ensure CI checks pass:
   - `dotnet build backend/CampusSync.Web/CampusSync.Web.csproj`
   - `dotnet test backend/CampusSync.Tests/CampusSync.Tests.csproj`
4. Confirm no merge conflicts exist.
5. Use **Squash and Merge** or **Rebase and Merge** to maintain a linear, intelligible history on `main`.

---

## 6. Release Management & Version Tagging

Releases follow Semantic Versioning (`vMAJOR.MINOR.PATCH`):
- `v1.0.0-phase4`: Milestone completion tag for Phase 4 integration and polish.
- Tag command:
  ```bash
  git tag -a v1.0.0 -m "Campus Sync 1.0 Release — Complete Academic Coordination Platform"
  git push origin v1.0.0
  ```
