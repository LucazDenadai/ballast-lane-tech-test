# Ballast Lane — .NET Technical Interview Exercise

A web application with an ASP.NET Web API, a data layer following Clean Architecture, user sign-up/login, and a frontend, built with TDD.

> Setup instructions and demo credentials will be added once the application exists.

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
| [`docs/agents/issue-tracker.md`](docs/agents/issue-tracker.md) | How issues are written and tracked. |
| [`docs/agents/triage-labels.md`](docs/agents/triage-labels.md) | Triage labels and their meaning. |
| [`docs/agents/domain.md`](docs/agents/domain.md) | Where domain vocabulary and decisions live; ADR format. |
