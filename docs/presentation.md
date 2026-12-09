# Presentation and demo script

The plan for the live presentation (FR-10): about **15 minutes** of talk and demo, then the panel's code review. I screen-share the slides ([`slides/task-board.pdf`](slides/task-board.pdf)), the GitHub repository and the running app. The deck's last slide before questions offers a short live feature (#116) only if the panel has time. Each section lists what to show and what to say.

| # | Section | Time | Show |
|---|---|---|---|
| 1 | User story and scope | 1.5 min | README, [ADR-0001](adr/0001-use-case-and-user-story.md), [requirements matrix](requirements-matrix.md) |
| 2 | Architecture | 3 min | Diagram below, `src/` tree, [ADR-0002](adr/0002-solution-architecture.md) |
| 3 | Key design choices | 2 min | Table below and the ADRs |
| 4 | Demo | 5 min | The app at http://localhost:4200, then the API with `curl` |
| 5 | Testing and TDD | 2 min | `git log`, test projects, [ADR-0006](adr/0006-testing-strategy.md); how the next feature would ship: [feature-playbook.md](feature-playbook.md) |
| 6 | GenAI | 1.5 min | [genai.md](genai.md) |
| — | Code review | panel's time | "Likely questions" below |

**Before the call:** `docker compose down -v && docker compose up --build -d` (a fresh database), log out in the browser, open the repo on GitHub, the app, and a terminal at the repo root. Close other apps on ports 4200, 5101 and 5102.

## 1. User story and scope

> As a busy professional, I want to sign up, log in and manage my own tasks on a board — creating, viewing, editing, moving between statuses and deleting them — so that I can see at a glance what is pending, in progress and done, and what is due soon.

- The exercise leaves the "records" open (A-01). I chose a **personal task board** because the GenAI section already describes a task API. One domain then serves both parts, instead of two apps (A-08).
- **Every requirement has an ID** in the matrix: FR (functional), TR (technical), A (ambiguities I turned into questions and then ADRs) and OPT (optional extras). Mandatory work came first. Extras (drag and drop, dark mode, skeletons, overdue highlight) were recorded as optional and built only afterwards.

## 2. Architecture

```mermaid
flowchart LR
  Browser["Angular SPA<br/>(frontend/, nginx)"]
  Users["Users API :5101<br/>sign-up, login (issues JWT)"]
  Tasks["Tasks API :5102<br/>task CRUD (validates JWT)"]
  Migrator["Migrator<br/>migrations + demo seed"]
  DB[("PostgreSQL")]
  Browser -- "POST /auth/login" --> Users
  Browser -- "Bearer JWT" --> Tasks
  Users --> DB
  Tasks --> DB
  Migrator --> DB
```

```mermaid
flowchart RL
  Api["API hosts<br/>(controllers: HTTP only)"] --> App
  Infra["Infrastructure<br/>(EF Core, hashing, JWT)"] --> App
  App["Application<br/>(use cases, ports, validation)"] --> Domain["Domain<br/>(entities, invariants)"]
```

What to say:
- **Clean Architecture** with dependencies pointing inward. `Domain` and `Application` reference no framework or EF package. Ports such as `ITaskRepository` and `IPasswordHasher` are declared in `Application` and implemented in `Infrastructure`.
- **This is enforced, not just intended:** `tests/TaskBoard.ArchitectureTests` checks every `.csproj` against an allowlist of references.
- **Two API hosts** (Users, Tasks), as the exercise asks for an API for sign-up and login. They share `TaskBoard.Api.Shared`: `ProblemDetails`, CORS, JWT validation, health.
- **A separate Migrator:** the APIs never change the schema, so starting an API can never migrate production by accident.
- **Frontend:** `core/` (auth, API config), `features/` (auth, board), `shared/`. Pages are smart; cards and columns are presentational. One store per board is the only caller of the tasks API.

## 3. Key design choices

| Choice | Why | ADR |
|---|---|---|
| PostgreSQL + EF Core, migrations applied by a Migrator | Real relational constraints (unique email, FK to owner); reviewers run it with Docker | [0003](adr/0003-data-storage-and-access.md) |
| JWT access tokens (15 min), the user id only from the token | Stateless, so both APIs validate without calling each other | [0004](adr/0004-authentication.md) |
| Another user's task is **404**, not 403 | Ids cannot be probed for existence | [0001](adr/0001-use-case-and-user-story.md) |
| Use cases return `Result<T>`; entity invariants throw | Expected failures are values (400/404/409); exceptions only for bugs | [0002](adr/0002-solution-architecture.md) |
| All field errors at once as `ValidationProblemDetails` | The form highlights every invalid field in one round trip | [0002](adr/0002-solution-architecture.md) |
| Angular with signals, Material, CDK; zoneless | Current Angular; accessibility of Material and the CDK for free | [0005](adr/0005-frontend.md) |
| Optimistic move with rollback; delete only after the API confirms | Moving must feel instant; deleting must never pretend | [0005](adr/0005-frontend.md) |
| One test project per layer; Testcontainers for data access | Fast unit tests where logic lives, real SQL where it matters | [0006](adr/0006-testing-strategy.md) |

## 4. Demo

### In the browser (about 3.5 min)

1. **Sign-up:** open http://localhost:4200, choose *Sign up*.
   - Type a weak password: the checklist updates as you type (the same rules as the server).
   - Use a password containing the email's name, such as `Dryrun#Board2026` for `dryrun@example.com`: the "Does not contain your email name" rule stays open. In rehearsal this rule caught my own test passwords twice.
   - Use the demo email `demo@taskboard.dev`: the server answers **409** and the email field shows "This email is already registered.".
   - Use a new email and a valid password, for example `reviewer@example.com` / `Second#Account2026`: the account is created, you are logged in, and the board is empty. Use the step 5 `curl` email only in the terminal.
2. **Log out**, then log in as the demo user: `demo@taskboard.dev` / `Kanban#Board2026`.
3. **Board:** three columns ordered by due date. Point out the **Overdue** card (red edge) and the "Due today" and "Due tomorrow" labels.
4. **Create:** *New task*.
   - Save with an empty title, then with a past due date: inline errors appear.
   - Then a valid task: snackbar "Task created."
5. **Edit:** the pencil icon. Change the description and save.
6. **Move:** with the status selector (the keyboard path), then by **dragging** a card to another column. Reload to show both moves were saved.
7. **Delete:** the bin icon. *Cancel* changes nothing; *Delete* removes the card.
8. **Extras (only if ahead of time):**
   - Dark-mode toggle in the toolbar.
   - Devtools at 375 px: tabs instead of columns, no horizontal scroll.
   - The console stays empty.

### The API: authorized vs non-authorized (about 1.5 min)

In a terminal at the repo root (Git Bash, macOS or Linux):

```bash
# 1. Without a token: 401
curl -si http://localhost:5102/tasks -w '\n'

# 2. Log in as the demo user and keep the token (a JSON error on the echo line means the login failed)
TOKEN=$(curl -s http://localhost:5101/auth/login -H 'Content-Type: application/json' \
  -d '{"email":"demo@taskboard.dev","password":"Kanban#Board2026"}' | sed -E 's/.*"token":"([^"]+)".*/\1/')
echo "token: ${TOKEN:0:20}..."

# 3. With the token: 200 and the demo user's tasks
curl -s http://localhost:5102/tasks -H "Authorization: Bearer $TOKEN" -w '\n'

# 4. Validation: every invalid field at once, as ValidationProblemDetails (400)
curl -s http://localhost:5102/tasks -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"title":"","status":"Blocked","dueDate":"2020-01-01"}' -w '\n'

# 5. Ownership: a second user cannot see the demo user's task (404, not 403)
TASK_ID=$(curl -s http://localhost:5102/tasks -H "Authorization: Bearer $TOKEN" | sed -E 's/^\[\{"id":"([^"]+)".*/\1/')
[ "$TASK_ID" != "[]" ] || echo "The demo user has no tasks: create one first."
curl -s http://localhost:5101/users -H 'Content-Type: application/json' \
  -d '{"name":"Panel Reviewer","email":"panel@example.com","password":"Second#Account2026"}' -o /dev/null -w 'sign-up: %{http_code}\n'
OTHER=$(curl -s http://localhost:5101/auth/login -H 'Content-Type: application/json' \
  -d '{"email":"panel@example.com","password":"Second#Account2026"}' | sed -E 's/.*"token":"([^"]+)".*/\1/')
echo "other token: ${OTHER:0:20}..."
curl -gsi "http://localhost:5102/tasks/$TASK_ID" -H "Authorization: Bearer $OTHER" -w '\n'
```

Say: the 401 comes from `[Authorize]`; the owner id is read from the token's claims; every repository query filters by owner, so step 5 is a **404**, the same as a task that does not exist. Running step 5 a second time gives `sign-up: 409`, because the email is taken; the login and the 404 still work.

## 5. Testing and TDD

- **365 tests.** Backend 234: Architecture 10, Domain 39, Application 68, Infrastructure 38 (real PostgreSQL via Testcontainers), Users API 39 and Tasks API 33 (in-memory hosts with `WebApplicationFactory` and test doubles for the use cases' ports), Integration 7 (both APIs against a real PostgreSQL, ADR-0008). Frontend: 131 Vitest unit and component tests.
- **TDD shows in the history:** `git log --oneline | grep -E "\((red|green)\)"`. The failing test is committed first, then the code (64 red commits).
- **Honest note:** one "green" commit (`8cd509d`) went in with a test still failing. The next commit fixed it, and PR #79 says so.
- **Done means** no build warnings (warnings are errors), `dotnet format` clean, all tests green, frontend lint and tests green, and an empty browser console.
- **Beyond unit tests:** every PR got an independent review (the finding → resolution table at the end of each PR), and every UI feature was checked in a real browser against the real APIs.

## 6. GenAI

Follow [genai.md](genai.md):
- **Context first:** ADRs, `CLAUDE.md` rules and Gherkin tickets, so prompts stay short and output stays constrained. Show the prompt in section 2 and why each line is there.
- **Validation is layered:** tests first, the compiler, architecture tests, real Postgres, an independent reviewer, running the app, and me.
- **Pick 2–3 corrections from the table** (section 5). Good ones:
  - the timing difference in login that revealed which emails exist;
  - the board store race, where a slow move answer overwrote a later edit;
  - the Docker Release build that failed while the local build passed.
- **Takeaway:** the AI was strong on structure and weakest on concurrency, accessibility, security edge cases and "does it actually run"; that is where the checks went.

## Likely questions in the code review

| Question | Short answer | Where |
|---|---|---|
| Why two APIs? | The exercise asks for a separate sign-up/login API. They share one setup library, and JWTs let the Tasks API trust the Users API without calling it | `src/TaskBoard.Api.Shared/` |
| Where is validation? | Entity invariants throw (bugs); use-case validation returns all field errors (user input); the frontend mirrors the rules for feedback only | `TaskItem.cs`, `TaskFieldErrors.cs` |
| How do you stop users reading others' tasks? | The owner id comes from the token; every query filters by it; other users' tasks are a 404 | `TaskRepository.cs`, `TasksController.cs` |
| Where is the JWT kept? | In memory only, so no script can lift it from storage. The refresh token is an `HttpOnly`, `SameSite=Strict` cookie on `/auth`, rotated on every use; reusing an old one revokes every session of that user | [ADR-0004](adr/0004-authentication.md), `RefreshSessionHandler.cs`, `auth.service.ts` |
| Why `Result<T>` and not exceptions? | Expected outcomes are data; exceptions stay for bugs and become a generic 500 with the detail in the log | `Result.cs`, `ResultExtensions.cs` |
| How are passwords stored? | ASP.NET Core Identity's PBKDF2 hasher; policy of 12–128 characters, upper, lower, digit, symbol, not the email name, not a common password; login answers the same, in the same time, for unknown emails | `PasswordPolicy.cs`, `LoginHandler.cs` |
| What if two sign-ups use the same email at once? | The unique index decides; the losing insert becomes a 409 | `UserRepository.cs`, ADR-0003 |
| Why not optimistic delete? | Moving must feel instant and can roll back; a delete that "un-happens" is worse than a short wait | `tasks.store.ts` |
| What would you do next? | Rate limiting on login and sign-up, end-to-end browser tests (OPT-05), HTTPS in front of the containers | [security.md](security.md) gaps |

## Rehearsal checklist (fresh clone)

```bash
git clone https://github.com/LucazDenadai/ballast-lane-tech-test.git && cd ballast-lane-tech-test
docker compose up --build        # wait for "frontend ... Started"
```

Then run section 4 end to end: the browser part and the `curl` block. Expected:
- `curl` step 1: 401. Step 3: the 7 seeded tasks (the browser demo creates and deletes as another user, so the count is unchanged). Step 4: a 400 naming `title`, `status` and `dueDate`. Step 5: `sign-up: 201`, then a 404.
- The browser console stays empty throughout.
- Afterwards: `docker compose down -v`.
