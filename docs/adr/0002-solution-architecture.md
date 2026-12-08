# ADR-0002: Solution architecture — Clean Architecture with two API hosts

- **Status:** accepted
- **Date:** 2026-12-07
- **Resolves:** A-02, A-03
- **Covers:** TR-01, TR-02, TR-06, TR-07, TR-09

## Context

The exercise requires .NET C#, ASP.NET MVC and Web API (TR-01), Clean Architecture with separation of concerns and component independence (TR-02), REST endpoints with appropriate verbs, parameters and return values (TR-06), and a business logic layer holding all rules and validation, independent of the data layer and the API (TR-09).

It also says that "a second API should include endpoints for user creation, user login, and authorized and non-authorized endpoints" (TR-07). It is unclear whether "second API" means a separate host or a separate group of endpoints (A-03), and whether "ASP.NET MVC" implies server-rendered views, given that the frontend must use a SPA framework (A-02).

ADR-0001 defines the domain: users and their tasks on a personal board.

## Considered options

### Hosts (A-03)

1. **One host, two controller groups** (`/users`, `/tasks`).
   - Pro: simplest to run and configure.
   - Con: a literal reader of "a second API" may consider the requirement unmet.
2. **Two hosts — Users API and Tasks API — sharing the inner layers.**
   - Pro: matches the text literally; shows independent deployables that only share a token contract.
   - Con: two processes to run, two CORS configurations, shared JWT settings.
3. **Two fully separate services** (own domain, own database each).
   - Pro: real microservice boundaries.
   - Con: duplicated code and infrastructure; far beyond the exercise scope.

### Endpoint style (A-02)

1. **MVC controllers (`[ApiController]`)**, no Razor views.
2. Minimal APIs.
3. MVC controllers plus Razor views.

### Error handling between Application and API

1. Exceptions for business failures, mapped by middleware.
2. **A result type** returned by use cases (success, validation errors, not found, conflict, unauthorized), mapped by the controllers to HTTP.

## Decision

- **Two API hosts** (option 2): `TaskBoard.Users.Api` and `TaskBoard.Tasks.Api`, sharing `Domain`, `Application` and `Infrastructure`, and one database (ADR-0003). The Tasks API never calls the Users API; it only validates the token the Users API issues (ADR-0004).
- **MVC controllers** with `[ApiController]`, attribute routing and `ProblemDetails` errors. No Razor views: the UI is the SPA (ADR-0005). This is the "ASP.NET MVC" of the exercise: the MVC pattern for controllers, model binding and filters.
- **Result type** from use cases; exceptions only for unexpected failures, which return a generic 500 `ProblemDetails` and are logged.

### Projects

```
src/
  TaskBoard.Domain          Entities (Task, User), value rules, domain errors. No dependencies.
  TaskBoard.Application     Use cases, validation, result type, ports (ITaskRepository,
                            IUserRepository, IPasswordHasher, ITokenService, ...). Depends on Domain.
  TaskBoard.Infrastructure  EF Core/PostgreSQL repositories, password hasher, token service.
                            Depends on Application.
  TaskBoard.Api.Shared      ASP.NET setup shared by both hosts: JWT validation, ProblemDetails,
                            result-to-HTTP mapping, CORS, logging. Depends on Application.
  TaskBoard.Users.Api       Host: sign-up, login, current user, public endpoints.
  TaskBoard.Tasks.Api       Host: task CRUD. All endpoints require authentication.
  TaskBoard.Migrator        Console app: applies migrations and seeds demo data (ADR-0003).
tests/
  one test project per production project (strategy in ADR-0006)
frontend/                   SPA (ADR-0005)
```

Dependency rule: arrows point inward only. `Domain` and `Application` reference no ASP.NET, EF Core or PostgreSQL package. Hosts are the composition roots: they wire `Application` ports to `Infrastructure` implementations through dependency injection.

```mermaid
flowchart LR
  UsersApi[TaskBoard.Users.Api] --> Shared[TaskBoard.Api.Shared]
  TasksApi[TaskBoard.Tasks.Api] --> Shared
  UsersApi --> Infra[TaskBoard.Infrastructure]
  TasksApi --> Infra
  Migrator[TaskBoard.Migrator] --> Infra
  Shared --> App[TaskBoard.Application]
  Infra --> App
  App --> Domain[TaskBoard.Domain]
```

### Folders by feature inside each layer

Layers stay as projects (the dependency rule is enforced by project references and tests); **inside** each project, code is grouped by feature, not by technical type, so a feature is found by its name in every layer:

```
TaskBoard.Domain/          Tasks/  Users/
TaskBoard.Application/     Tasks/CreateTask/, Tasks/UpdateTask/, ...  Users/SignUp/, Users/Login/, ...
TaskBoard.Infrastructure/  Persistence/Tasks/, Persistence/Users/, Security/
TaskBoard.Tasks.Api/       Tasks/
TaskBoard.Users.Api/       Users/, Auth/
tests/<project>.Tests/     same folders as the project under test
```

Work is delivered the same way: one issue and one pull request per feature, each crossing every layer it needs (domain → application → data access → API, with tests), instead of one pull request per layer.

### Where rules live (TR-09)

- Invariants of a single entity (title length, allowed status) are enforced by the entity itself in `Domain`.
- Rules that need context (the due date cannot be earlier than "today", ownership, unique email) live in the `Application` use cases. "Today" comes from .NET's `TimeProvider`, so tests control the clock.
- Validation is hand-written, without a validation library, to keep `Application` free of dependencies and the rules readable.
- Controllers only translate HTTP to use-case calls and results to HTTP. They contain no rules.

### REST conventions (TR-06)

| Situation | Response |
|---|---|
| Created | `201 Created` + `Location` header + resource |
| Read | `200 OK` |
| Updated | `200 OK` + resource |
| Deleted | `204 No Content` |
| Invalid input | `400 Bad Request`, `ValidationProblemDetails` listing each field |
| Missing/invalid credential | `401 Unauthorized` |
| Not found, or another user's task | `404 Not Found` |
| Duplicate (e.g. email) | `409 Conflict` |
| Unexpected error | `500`, generic `ProblemDetails`; details only in the log |

Routes are plural nouns (`/tasks`, `/tasks/{id}`, `/users`, `/users/me`, `/auth/login`). Platform: .NET 10 (current LTS).

## Consequences

- The literal reading of "a second API" is satisfied, and the presentation can show two independent hosts sharing only a token contract.
- Both hosts must use identical JWT settings; they come from `TaskBoard.Api.Shared` and one configuration source.
- The frontend talks to two base URLs, and each API configures CORS for the frontend origin.
- Running locally needs three processes plus the database; Docker Compose (A-11, ADR-0003) hides that from reviewers.
- Sharing one `Infrastructure` and one database is a deliberate simplification: in a real microservice split each API would own its data. This trade-off is a presentation talking point.
- The result type makes use cases testable without HTTP and keeps controllers thin, at the cost of a small mapping layer.
- An extra `Migrator` project keeps schema changes and seeding out of the API hosts, avoiding races between the two hosts at start-up.
