# How I ship a new feature: multiple projects (#118)

A worked example of the skill life cycle in [`CLAUDE.md`](../CLAUDE.md), applied to a feature that is too big for the live meeting: [#118](https://github.com/LucazDenadai/ballast-lane-tech-test/issues/118), several projects per user, each with its own board. Each step names the skill, what goes in, and what comes out. Nothing here is built yet; it is the plan.

## 1. Map the work: `/wayfinder`

The feature touches every layer: a new entity, a schema change with existing data, new endpoints and a new screen. `/wayfinder` lists the decisions to take before any code, in order:

| Decision | Why it comes first |
|---|---|
| What happens to the tasks that already exist | Decides the migration |
| URL shape for tasks of a project | Decides the API contract the SPA depends on |
| Deleting a project that still has tasks | A business rule, so it is tested in the Domain |
| Is a project shared? | Changes the authorization model |

## 2. Decide with me: `/grill-with-docs`

The agent asks one question at a time, checks each answer against the ADRs, and writes the result down. The likely answers:

| Question | Answer | Why |
|---|---|---|
| Existing tasks? | The migration creates a project **"My tasks"** for every user and moves their tasks into it | No task is lost; the board looks the same the day after the deploy |
| URL shape? | `GET /projects`, `POST /projects`, and `/projects/{projectId}/tasks/...` for tasks | The project is part of the resource; ownership is checked once, on the project |
| Another user's project? | **404**, like a task today (ADR-0001, ADR-0002; API1 in [security.md](security.md)) | Do not reveal that it exists |
| Delete a project with tasks? | Refused (409) until it is empty; the last project cannot be deleted | Simple, no data loss; "move tasks" can come later |
| Shared projects? | No, one owner per project | Sharing tasks is its own feature ([#119](https://github.com/LucazDenadai/ballast-lane-tech-test/issues/119)); sharing projects would extend it |

**Output:** `docs/adr/0009-projects.md` (Status, Considered options, Consequences, matrix ID), **project** added to `GLOSSARY.md` (and **board** redefined as the view of one project's tasks), and row **OPT-15** in the requirements matrix, which the ADR cites.

Questions only running code can answer go to `/prototype`, for example: can the EF Core migration backfill the default projects in one SQL statement on PostgreSQL? `/research` checks the official EF Core docs for data migrations, not memory.

## 3. Design the modules: `/codebase-design`

- **Domain:** a `Project` entity (id, owner id, name 1–100 chars); `TaskItem` gets a `ProjectId`.
- **Application:** `IProjectRepository` port; use cases `CreateProject`, `ListProjects`, `DeleteProject`; the task use cases take a project id and check it belongs to the user first.
- **Infrastructure:** EF Core mapping, the migration with the backfill, the repository.
- **Tasks API:** `ProjectsController`; `TasksController` moves under `/projects/{projectId}`. Until the frontend ticket lands, `/tasks` keeps working on the user's default project, so every PR stays green on its own.
- **Frontend:** a project switcher in the toolbar; the board loads the tasks of the selected project.

## 4. Spec and tickets: `/to-spec` → `/to-tickets`

`/to-spec` turns the ADR and the design into a spec; `/to-tickets` cuts it into six sub-issues of #118, each a small PR, green on its own, with Gherkin and blockers (CLAUDE.md rules 4 and 9):

| # | Ticket | Blocked by |
|---|---|---|
| 1 | Domain: `Project` and `TaskItem.ProjectId`, with their rules | — |
| 2 | Infrastructure: mapping, migration with "My tasks" backfill, repository (Testcontainers) | 1 |
| 3 | Application: project use cases; task use cases check the project belongs to the user | 2 |
| 4 | API: project endpoints, tasks under a project, 404 for another user's project; `/tasks` kept on the default project | 3 |
| 5 | Frontend: project switcher and board per project; then `/tasks` is removed | 4 |
| 6 | Integration test: two users, two projects each, no leaks across | 4 |

Example acceptance criteria for ticket 2:

```gherkin
Given a user with three tasks before the migration
When the migration runs
Then the user has one project "My tasks"
And the three tasks belong to it
```

## 5. Build: `/implement` → `/tdd`, with `/ponytail` on

`/implement` takes one ticket at a time; `/tdd` makes the history show it:

1. `test:` commit with the failing test (e.g. *creating a project with an empty name fails*).
2. Commit with the smallest code that makes it pass.
3. Refactor only while green.

`/ponytail` keeps each change minimal: no generic "workspace" abstraction, no pagination until a test needs it, but never fewer validation, security or tests.

## 6. Review: `/thermo-nuclear-code-quality-review`, `/security-review`

Every PR is reviewed by an independent subagent before merge. Ticket 4 changes authorization, so it also gets `/security-review`, checking that every query filters by owner **and** project. The findings are fixed in the same PR; the PR description ends with the table *finding → resolution (commit)*. CI runs build, format, tests and the dependency checks (plus the SonarQube quality gate once PR #114 is merged).

## 7. Ship and learn: `/pr`, `/retro`, `/handoff`

`/pr` writes the short description, `/retro` records what to do differently next time, and `/handoff` leaves the next session a starting point (which ticket is next, what is blocked).
