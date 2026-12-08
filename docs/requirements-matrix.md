# Requirements matrix

Interpretation of [`requirements.md`](requirements.md). IDs are stable: ADRs, issues and commits cite them.

- **FR** = functional requirement, **TR** = technical requirement, **A** = ambiguity (open question until an ADR resolves it), **OPT** = optional extra.
- **Mandatory** = the exercise says "should"/"must"/"write"/"develop". **Optional** = the exercise says "optional", "preferable", or it is not asked for at all.
- **Resolved by** = the ADR (or issue) that answers/implements it. ADR numbers are planned until the ADR exists.

## Functional requirements

| ID | Requirement | Source | Mandatory | Resolved by |
|---|---|---|---|---|
| FR-01 | Development is driven by an informal user story, created by the candidate and shown in the presentation. | Project Overview | Yes | ADR-0001 |
| FR-02 | Users can create, read, update and delete records (tasks, per ADR-0001) via API endpoints. | Project Overview; API | Yes | ADR-0001 |
| FR-03 | A user can be created (sign-up) and the user information is persisted in the data store. | Project Overview; API | Yes | ADR-0004 |
| FR-04 | A user can log in. | Project Overview; API | Yes | ADR-0004 |
| FR-05 | The users API exposes both authorized and non-authorized endpoints. | API | Yes | ADR-0004 |
| FR-06 | The frontend implements the CRUD operations of the use case. | Frontend | Yes | ADR-0005 |
| FR-07 | The frontend is responsive and user-friendly. | Frontend | Yes | ADR-0005 |
| FR-08 | The application ships with seeded data and demo credentials. | Submission Guidelines | Yes | ADR-0003 |
| FR-09 | GenAI write-up: the prompt used to generate a task-management REST API (`title`, `description`, `status`, `due_date`, owned by a user), a representative output sample, and how the output was validated, corrected, and how edge cases/auth/validation were handled. | Generative AI tools | Yes | ADR-0001 |
| FR-10 | Live presentation: user story, design choices, technical architecture, functional demo; followed by a code review. | Presentation | Yes | — |

## Technical requirements

| ID | Requirement | Source | Mandatory | Resolved by |
|---|---|---|---|---|
| TR-01 | Built with .NET C#, ASP.NET MVC and Web API. | Project Overview | Yes | ADR-0002 |
| TR-02 | Clean Architecture: separation of concerns and component independence. | Overview; Evaluation | Yes | ADR-0002 |
| TR-03 | Test-Driven Development. | Overview; Evaluation ("preferable") | Yes (graded) | ADR-0006 |
| TR-04 | Database/data store with at least one table for application data and another for users. | Database | Yes | ADR-0003 |
| TR-05 | The data table has a unique identifier (primary key) and at least two other fields. | Database | Yes | ADR-0001, ADR-0003 |
| TR-06 | Each endpoint uses appropriate HTTP verbs, parameters and return values. | API | Yes | ADR-0002 |
| TR-07 | A second API holds user creation, login, and authorized/non-authorized endpoints. | API | Yes | ADR-0002, ADR-0004 |
| TR-08 | A data access layer provides the CRUD operations used by the API. | Data layer | Yes | ADR-0003 |
| TR-09 | A business logic layer holds all business rules and validation and is independent of the data layer and the API. | Business logic layer | Yes | ADR-0002 |
| TR-10 | Unit tests for all components: data access layer, business logic layer and API endpoints; sufficient coverage. | Unit tests; Evaluation | Yes | ADR-0006 |
| TR-11 | The backend is integrated with a frontend framework of the candidate's choice (React, Vue, etc.). | Frontend | Yes | ADR-0005 |
| TR-12 | Frontend components and state are organized cleanly. | Frontend | Yes | ADR-0005 |
| TR-13 | README with setup instructions and other relevant documentation. | Submission Guidelines | Yes | — |
| TR-14 | Code is well-organized, readable and follows best practices. | Evaluation | Yes | — |
| TR-15 | The application works as specified, without errors or bugs. | Evaluation | Yes | — |
| TR-16 | No warnings in the browser console. | Evaluation ("optional but desired") | No | ADR-0005 |

## Ambiguities

| ID | Question | Why it matters | Resolved by |
|---|---|---|---|
| A-01 | What are the "records"? Which domain/use case does the app manage? | Drives the user story, the data table fields and every screen. The GenAI section already describes a task manager. | ADR-0001 |
| A-02 | "ASP.NET MVC" in the overview: MVC controllers only, or also server-rendered Razor views, given that the frontend must be a SPA framework? | Decides whether there is any server-side UI. | ADR-0002 |
| A-03 | "A second API": a separate deployable service/project, or a separate controller/route group in the same host? | Changes solution layout, run setup and how auth tokens are shared. | ADR-0002 |
| A-04 | Which endpoints are "authorized" vs "non-authorized"? Do the records CRUD endpoints require login, and does each user see only their own records? | Defines the security model and data ownership. | ADR-0001, ADR-0004 |
| A-05 | Authentication mechanism (JWT bearer, cookie, ASP.NET Identity, ...) and password storage. | Not specified; affects frontend integration and security review. | ADR-0004 |
| A-06 | Which database/data store? | "Database or data store" is open; reviewers must be able to run it easily. | ADR-0003 |
| A-07 | Data access technology (EF Core, Dapper, ADO.NET) and how to *unit* test the data access layer. | TR-10 asks for DAL unit tests explicitly. | ADR-0003, ADR-0006 |
| A-08 | Is the GenAI section only a written deliverable, or must the task-management API be implemented? Can it be the same as the main app? | Avoids building two apps; decides where the write-up lives. | ADR-0001 |
| A-09 | "Unit tests for API endpoints": controller unit tests with fakes, in-memory host integration tests, or both? | Defines the test pyramid and what counts as coverage. | ADR-0006 |
| A-10 | Does the frontend need sign-up/login screens, or only the records CRUD? | The frontend criteria list only CRUD, but authorized endpoints need a logged-in user. | ADR-0004, ADR-0005 |
| A-11 | How do reviewers run the app (local SDKs, Docker Compose, hosted)? | README setup instructions (TR-13) and seeded demo (FR-08). | ADR-0003 |

## Optional extras

Only after everything mandatory is done (CLAUDE.md rule 6).

| ID | Extra | Status |
|---|---|---|
| OPT-01 | No browser console warnings (TR-16). | Done: verified in Chrome; CI fails on build warnings |
| OPT-02 | OpenAPI/Swagger UI for the APIs. | Done (#108, ADR-0007) |
| OPT-03 | Docker Compose to run everything with one command. | Adopted as the reviewer setup by ADR-0003 (A-11) |
| OPT-04 | CI on GitHub Actions running build, format check and tests. | Done (#94): backend and frontend jobs, warnings fail the build |
| OPT-05 | End-to-end tests over the real stack (API + database, or browser tests), beyond the per-layer tests of ADR-0006. | API + database done (#109, ADR-0008); browser tests still a candidate |
| OPT-06 | Pagination/filtering/sorting of records. | Candidate |
| OPT-07 | Drag and drop cards between board columns (the mandatory path is changing the status in the card). | Done (#82, ADR-0005): wide screens only; the status selector stays for keyboard users |
| OPT-08 | Highlight overdue tasks on the board. | Done (#29) |
| OPT-09 | Refresh tokens stored in PostgreSQL, rotated and revocable; access token in memory plus `HttpOnly` cookie. | Done (#18) |
| OPT-10 | Visual polish: branded toolbar, welcoming auth screens, "Due today" / "Due tomorrow" labels. | Done (#83) |
| OPT-11 | Dark mode following the system preference, with a toolbar toggle that is remembered. | Done (#84) |
| OPT-12 | Card-shaped loading skeletons on the board. | Done (#85) |
| OPT-13 | Security checks: vulnerable dependencies in CI, OWASP ZAP baseline scan, OWASP API Security Top 10 checklist. | Done (#46): see [security.md](security.md) |
| OPT-14 | Static analysis and coverage of both stacks with SonarQube Cloud, with a quality gate on every push and same-repository pull request. | Done (#113) |
