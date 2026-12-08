# ADR-0008: Integration tests — both APIs against a real PostgreSQL

- **Status:** accepted (chosen by the user on 2026-12-08); amends [ADR-0006](0006-testing-strategy.md), adopting option 3 of its API section
- **Date:** 2026-12-08
- **Resolves:** OPT-05 (API + database part)
- **Covers:** TR-10, TR-15

## Context

ADR-0006 tests each layer on its own: repositories against a Testcontainers PostgreSQL, and each API in memory with its ports replaced by fakes. Nothing runs a whole user journey through the real pipeline *and* the real database: sign-up, login, the task CRUD with the token from that login, owner isolation, and refresh/logout with the cookie. ADR-0006 left this optional (OPT-05, option 3 of its API section).

## Considered options

1. **Both APIs in memory (`WebApplicationFactory`) against one Testcontainers PostgreSQL with the real migrations, nothing faked.**
   - Pro: real routing, JWT, EF Core, constraints and SQL; fast enough for CI (Docker is already there for the Infrastructure tests).
   - Con: slower than the API unit tests; both hosts have a top-level `Program`, so the test project needs extern aliases.
2. Tests against the running Docker Compose stack over HTTP.
   - Con: the stack must be up before the tests; slower and harder to reset.
3. Browser end-to-end tests (Playwright).
   - Con: slowest; the user chose the API + database level for now.

## Decision

- New project `tests/TaskBoard.IntegrationTests`, referencing both API projects through extern aliases (`UsersApi`, `TasksApi`).
- One PostgreSQL container per test run, migrated with the real migrations; each test starts from empty tables.
- Scenarios, written as behaviour:
  - sign-up → login → create, list, update, delete a task with the token from that login;
  - another user's task is a 404 for read, update and delete;
  - refresh rotates the cookie, a reused cookie is refused, logout ends the session;
  - the seeded demo credentials log in.
- They complement the per-layer tests of ADR-0006; they do not replace them.

## Consequences

- One project more than "one test project per production project" (ADR-0006), like `TaskBoard.ArchitectureTests`: it is cross-cutting by nature.
- `dotnet test` needs Docker for this project, as it already does for the Infrastructure tests.
- Browser end-to-end tests remain optional (OPT-05).
