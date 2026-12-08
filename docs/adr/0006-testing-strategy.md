# ADR-0006: Testing strategy and TDD

- **Status:** accepted
- **Date:** 2026-12-07
- **Resolves:** A-07 (testing part), A-09
- **Covers:** TR-03, TR-10, TR-15

## Context

The exercise asks for TDD (TR-03, "preferable" in the evaluation) and unit tests for all components, explicitly the data access layer, the business logic layer and the API endpoints, with sufficient coverage (TR-10). It is unclear how to *unit* test a data access layer (A-07) and what "unit tests for API endpoints" means (A-09).

ADR-0002: projects `Domain`, `Application`, `Infrastructure`, `Api.Shared`, `Users.Api`, `Tasks.Api`, `Migrator`; use cases return a result type; "today" comes from `TimeProvider`. ADR-0003: PostgreSQL with EF Core, Docker available. ADR-0004: JWT and a password policy. ADR-0005: Angular.

## Considered options

### Data access layer tests (A-07)

1. EF Core InMemory provider.
   - Con: not a relational database; ignores constraints, types and SQL translation. Microsoft discourages it for this.
2. SQLite in-memory.
   - Con: a different engine than production (types, case sensitivity, constraints).
3. **PostgreSQL in a throw-away container (Testcontainers).**
   - Pro: tests the real mapping, migrations, constraints and queries.
   - Con: needs Docker; slower than pure unit tests.
4. Mocking `DbContext`.
   - Con: tests the mock, not the data access.

### API endpoint tests (A-09)

1. Controller unit tests (instantiate the controller, assert the `IActionResult`).
   - Con: skip routing, model binding, filters and authentication, which are what can actually break.
2. **In-memory host (`WebApplicationFactory`) with the Application ports replaced by fakes.**
   - Pro: real HTTP pipeline (routes, binding, JSON, JWT auth, status codes, `ProblemDetails`) without a database; fast.
3. In-memory host with the real database (end-to-end).
   - Pro: highest confidence. Con: slowest; overlaps with options above.

### Libraries

- Test framework: **xUnit** vs. NUnit vs. MSTest.
- Assertions: **Shouldly** vs. FluentAssertions (commercial licence since v8) vs. plain `Assert`.
- Test doubles: **hand-written fakes** for repositories plus **NSubstitute** where only an interaction matters, vs. Moq.

## Decision

| Layer | What is tested | How | Kind |
|---|---|---|---|
| `Domain` | Entity invariants (title, status, transitions) | Plain xUnit tests | Unit |
| `Application` | Every use case and business rule: validation, due date vs. today, ownership, duplicate email, password policy, login | Fake in-memory repositories, NSubstitute for hasher/token ports, `FakeTimeProvider` | Unit |
| `Infrastructure` | Repositories, EF mappings, migrations, constraints (unique email, FK), password hasher, JWT token service | Testcontainers PostgreSQL, migrations applied once per test collection, database reset between tests | Unit of the data access layer against a real engine |
| `Users.Api`, `Tasks.Api` | Routes, verbs, binding, status codes, `ProblemDetails`, authorized vs. anonymous access, owner taken from the token | `WebApplicationFactory`, ports replaced by fakes, real JWT validation with a test key | Unit of the API layer (in-memory HTTP) |
| `Migrator` | Seed is idempotent and the demo password satisfies the policy | Testcontainers PostgreSQL | Unit |
| Frontend | `AuthService`, `TasksStore`, interceptor, guards, task form and password checklist validation, key component rendering | Angular's default test runner with `TestBed`, `HttpTestingController` | Unit |
| Architecture | The dependency rule of ADR-0002: exact project references per project, no web/data-access framework in Domain and Application, every project covered | `TaskBoard.ArchitectureTests` reads the `.csproj` files (one table mirroring the ADR-0002 diagram) | Unit |

- End-to-end tests over the real stack (API + database, or browser tests) stay optional (OPT-05). The API + database part is decided in [ADR-0008](0008-integration-tests.md).
- **Naming:** test names read as behaviour, mirroring the Gherkin in the issues, e.g. `Create_WithDueDateBeforeToday_ReturnsValidationError`.
- **One test project per production project** under `tests/`, plus `TaskBoard.ArchitectureTests` for the cross-cutting dependency rule.

### TDD workflow (TR-03)

- Red → green → refactor for every behaviour in `Domain` and `Application`, and for every endpoint behaviour.
- The history shows it: a `test:` commit with the failing test, then a `feat:`/`fix:` commit that makes it pass (refactors in `refactor:` commits). Pull requests group one issue each.
- Infrastructure plumbing (DI wiring, Dockerfiles) is not forced through TDD, but the behaviour it enables is covered by tests.

### Coverage (TR-10)

- Collected with `coverlet` and reported with ReportGenerator; the command is in the README and the number is shown in the presentation.
- Target: at least 90% line coverage in `Domain` and `Application`, at least 80% overall for the backend. Coverage is a signal, not the goal: every business rule must have a test, regardless of the number.

### Done

`dotnet build` with no warnings, `dotnet format --verify-no-changes`, `dotnet test` green (Docker running), and the frontend lint and tests green (CLAUDE.md).

## Consequences

- The data access tests run against the same engine as production, so mappings, constraints and migrations are really verified; the cost is a Docker dependency and a few seconds of container start-up per run.
- Calling the PostgreSQL-backed tests "unit tests of the data access layer" is a deliberate interpretation (A-07); the presentation should explain it.
- API tests exercise the real pipeline including authentication without needing a database, so they stay fast and focused on HTTP behaviour.
- `TimeProvider` and fakes make every business rule deterministic.
- Making TDD visible in commits adds a bit of ceremony but is direct evidence for a graded criterion.
- Developers need the .NET SDK, Node and Docker locally.
