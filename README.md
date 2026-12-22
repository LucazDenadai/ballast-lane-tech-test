# Ballast Lane — .NET Technical Interview Exercise

[![CI](https://github.com/LucazDenadai/ballast-lane-tech-test/actions/workflows/ci.yml/badge.svg)](https://github.com/LucazDenadai/ballast-lane-tech-test/actions/workflows/ci.yml) [![Quality Gate](https://sonarcloud.io/api/project_badges/measure?project=LucazDenadai_ballast-lane-tech-test&metric=alert_status)](https://sonarcloud.io/project/overview?id=LucazDenadai_ballast-lane-tech-test) [![Coverage](https://sonarcloud.io/api/project_badges/measure?project=LucazDenadai_ballast-lane-tech-test&metric=coverage)](https://sonarcloud.io/project/overview?id=LucazDenadai_ballast-lane-tech-test)

**Task Board**: a personal kanban board. Users sign up, log in and manage their own tasks: create, view, edit, move between *To do*, *In progress* and *Done*, and delete. Built with ASP.NET Web API (Clean Architecture), PostgreSQL, JWT authentication and an Angular frontend, test-first.

## User story

> As a busy professional, I want to sign up, log in and manage my own tasks on a board — creating, viewing, editing, moving between statuses and deleting them — so that I can see at a glance what is pending, in progress and done, and what is due soon.

Details and acceptance scenarios: [ADR-0001](docs/adr/0001-use-case-and-user-story.md).

## Quick start (Docker only)

Prerequisite: [Docker](https://docs.docker.com/get-docker/) with Compose.

```bash
docker compose up --build
```

Then open **http://localhost:4200** and log in with the demo account:

| Email | Password |
|---|---|
| `demo@taskboard.dev` | `Kanban#Board2026` |

Or sign up with your own account. Compose starts:

| Service | What it does | URL |
|---|---|---|
| `postgres` | PostgreSQL 18, one database for both APIs | (internal only) |
| `migrator` | Applies the EF Core migrations, seeds the demo account and its tasks, then exits | — |
| `users-api` | Sign-up, login (issues the JWT), refresh and logout, current user | http://localhost:5101/swagger |
| `tasks-api` | Task CRUD for the logged-in user | http://localhost:5102/swagger |
| `frontend` | The Angular SPA, served by nginx | http://localhost:4200 |

**Swagger UI** (ADR-0007): log in with `POST /auth/login` on the Users API, copy the `token`, click **Authorize** and paste it; it is sent to the protected endpoints of that API. For the Tasks API, paste the same token into its own Authorize dialog.

- **Reset** the data: `docker compose down -v`, then `docker compose up`.
- **Demo only:** the database password and the default JWT signing key in `docker-compose.yml` are public. Set `JWT_SIGNING_KEY` (at least 32 bytes) to use your own.
- Ports 4200, 5101 and 5102 must be free.
- Use Chrome, Edge or Firefox: the session cookie is `Secure`, and Safari refuses `Secure` cookies on `http://localhost`, so a reload would ask Safari users to log in again.
- **Changing the API addresses:** edit `frontend/public/config.json` **and** `connect-src` in `frontend/security-headers.conf` together, or the Content Security Policy blocks the calls.

## Local development

Prerequisites: [.NET SDK 10.0.404+](https://dotnet.microsoft.com/download) (see `global.json`), [Node 24 or later](https://nodejs.org/) with npm, and Docker for PostgreSQL. Each step runs in its own terminal, from the repo root.

```bash
# 1. PostgreSQL (matches the connection string in the appsettings.Development.json files)
docker run -d --name taskboard-dev-postgres -p 5432:5432 \
  -e POSTGRES_DB=taskboard -e POSTGRES_USER=taskboard -e POSTGRES_PASSWORD=taskboard postgres:18-alpine

# 2. Migrations and demo data (Development profile: seeding on)
dotnet run --project src/TaskBoard.Migrator

# 3. The two APIs
dotnet run --project src/TaskBoard.Users.Api --launch-profile http   # http://localhost:5101
dotnet run --project src/TaskBoard.Tasks.Api --launch-profile http   # http://localhost:5102

# 4. The frontend
cd frontend && npm ci && npm start                                   # http://localhost:4200
```

In Development the APIs also serve their OpenAPI description at `/openapi/v1.json`. Both expose `/health`.

## Running the tests

```bash
# Backend: one test project per layer, architecture tests, and integration tests
# (both APIs against a real PostgreSQL, ADR-0008). Infrastructure and integration
# tests use Testcontainers, so Docker must be running.
dotnet test

# Backend quality gates (as in "done" below)
dotnet build -warnaserror
dotnet format --verify-no-changes

# Frontend: unit and component tests (Vitest), lint and Prettier
(cd frontend && npm test -- --watch=false && npm run lint)

# Coverage (ADR-0006): Cobertura files per test project, and frontend/coverage/ (HTML + lcov)
dotnet test --collect "XPlat Code Coverage"
(cd frontend && npm test -- --watch=false --coverage)
```

CI also sends both to [SonarQube Cloud](https://sonarcloud.io/project/overview?id=LucazDenadai_ballast-lane-tech-test), whose quality gate must pass ([security.md](docs/security.md)).

"Done" for every change: `dotnet build` with no warnings, `dotnet format --verify-no-changes` and `dotnet test` green; frontend lint and tests green; no warnings in the browser console. Testing strategy: [ADR-0006](docs/adr/0006-testing-strategy.md) and [ADR-0008](docs/adr/0008-integration-tests.md).

## Architecture

```text
 Browser ── Angular SPA (frontend/) ──┬── JWT login ──► Users API (5101) ──┐
                                      └── Bearer JWT ─► Tasks API (5102) ──┤
                                                                           ▼
                        Api hosts ─► Application ─► Domain          PostgreSQL
                            └──────► Infrastructure (EF Core) ─────────────┘
                        Migrator ──► Infrastructure (migrations + seed)
```

- **Clean Architecture** ([ADR-0002](docs/adr/0002-solution-architecture.md)): `Domain` ← `Application` ← `Infrastructure` / API hosts. Dependencies point inward; ports are declared in `Application` and implemented in `Infrastructure`. Architecture tests enforce it.
- **Two API hosts** sharing one setup (`TaskBoard.Api.Shared`): errors as `ProblemDetails`, CORS, JWT validation, health checks.
- **Data** ([ADR-0003](docs/adr/0003-data-storage-and-access.md)): PostgreSQL with EF Core; a separate Migrator applies migrations and seeds, so the APIs never change the schema.
- **Authentication** ([ADR-0004](docs/adr/0004-authentication.md)): the Users API issues short-lived JWT access tokens; both APIs validate them. Passwords are hashed with ASP.NET Core Identity's hasher; each user sees only their own tasks.
- **Frontend** ([ADR-0005](docs/adr/0005-frontend.md)): Angular with signals, Angular Material and the CDK; a board with three columns (tabs on phones), drag and drop, dark mode.

```text
src/
  TaskBoard.Domain/          entities and rules (no framework)
  TaskBoard.Application/     use cases, ports, validation
  TaskBoard.Infrastructure/  EF Core, migrations, password hashing, JWT issuing
  TaskBoard.Api.Shared/      setup shared by both API hosts
  TaskBoard.Users.Api/       sign-up, login, current user
  TaskBoard.Tasks.Api/       task CRUD
  TaskBoard.Migrator/        migrations + demo seed
tests/                       one project per layer + architecture and integration tests
frontend/                    Angular SPA
docs/                        requirements, matrix, ADRs
```

## Documentation

| Doc | What it is |
|---|---|
| [`docs/requirements.md`](docs/requirements.md) | Original exercise text (verbatim from the PDF). |
| [`docs/requirements-matrix.md`](docs/requirements-matrix.md) | Requirements interpreted as FR/TR/A/OPT IDs, with what resolves each one. |
| [`GLOSSARY.md`](GLOSSARY.md) | Domain vocabulary (task, status, board, ...). |
| [`docs/adr/`](docs/adr/) | Architecture Decision Records. |
| [`docs/adr/0001-use-case-and-user-story.md`](docs/adr/0001-use-case-and-user-story.md) | ADR-0001: personal task board, user story, task fields and rules. |
| [`docs/adr/0002-solution-architecture.md`](docs/adr/0002-solution-architecture.md) | ADR-0002: Clean Architecture projects, two API hosts (Users, Tasks), REST conventions. |
| [`docs/adr/0003-data-storage-and-access.md`](docs/adr/0003-data-storage-and-access.md) | ADR-0003: PostgreSQL with EF Core, schema, migrations, seed, Docker Compose. |
| [`docs/adr/0004-authentication.md`](docs/adr/0004-authentication.md) | ADR-0004: JWT access tokens, refresh tokens in PostgreSQL, password policy and hashing. |
| [`docs/adr/0005-frontend.md`](docs/adr/0005-frontend.md) | ADR-0005: Angular with signals, Angular Material and the CDK; structure and screens. |
| [`docs/adr/0006-testing-strategy.md`](docs/adr/0006-testing-strategy.md) | ADR-0006: test per layer, Testcontainers for data access, TDD workflow, coverage. |
| [`docs/adr/0007-api-documentation.md`](docs/adr/0007-api-documentation.md) | ADR-0007: Swagger UI over the built-in OpenAPI document, in Development and in the Docker demo. |
| [`docs/adr/0008-integration-tests.md`](docs/adr/0008-integration-tests.md) | ADR-0008: integration tests of both APIs against a real PostgreSQL. |
| [`docs/genai.md`](docs/genai.md) | How GenAI (Claude Code) was used: the prompt, representative output, validation, corrections and edge cases. |
| [`docs/presentation.md`](docs/presentation.md) | The live presentation: timed outline, talking points with ADR links, demo script and likely code-review questions. |
| [`docs/feature-playbook.md`](docs/feature-playbook.md) | How a new feature is shipped with the skill life cycle, worked on multiple projects (#118). |
| [`docs/slides/`](docs/slides/) | The presentation deck (`task-board.pdf`) and its HTML source. |
| [`docs/security.md`](docs/security.md) | Security checks: dependency scanning in CI, the OWASP ZAP baseline results, and the OWASP API Security Top 10 mapped to code and tests. |
| [`docs/agents/issue-tracker.md`](docs/agents/issue-tracker.md) | How issues are written and tracked. |
| [`docs/agents/triage-labels.md`](docs/agents/triage-labels.md) | Triage labels and their meaning. |
| [`docs/agents/domain.md`](docs/agents/domain.md) | Where domain vocabulary and decisions live; ADR format. |
| [`docs/agents/agent-log.md`](docs/agents/agent-log.md) | One row per agent run: errors, who caught them, and the change made to the agent. |
