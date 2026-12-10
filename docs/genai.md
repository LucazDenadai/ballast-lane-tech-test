# GenAI tools: how this project was built with Claude Code

This answers the exercise's *Generative AI tools* section (FR-09). Per [ADR-0001](adr/0001-use-case-and-user-story.md) (A-08) the task-management API it describes is **this project's Tasks API**, so instead of a throwaway example, this write-up shows how the real thing was generated, checked and corrected. The tool was **Claude Code** (CLI), driving subagents for implementation and review.

## 1. Approach: context first, short prompts later

A single prompt can scaffold an API, but it cannot carry the decisions a reviewer will question. So the work was split:

1. **Decisions before code.** Requirements were turned into a matrix ([requirements-matrix.md](requirements-matrix.md)) and every ambiguity (A-01…A-11) into a question for me, not an assumption. Answers became ADRs ([docs/adr/](adr/)) that I accepted before any code touching them was written.
2. **Rules the agent always reads.** [`CLAUDE.md`](../CLAUDE.md) holds the non-negotiables: Clean Architecture dependency rules, TDD with red/green commits, `async` + `CancellationToken` on all I/O, `ProblemDetails` for clients, warnings as errors, small PRs, and a code review on every PR.
3. **Tickets with acceptance criteria.** Each GitHub issue has Gherkin scenarios and its blockers. The agent implements one issue at a time, test first.

With that context in the repository, my day-to-day prompts were short ("let's do the next issue", "yes") and the agent's output was still constrained. The prompt in section 2 is that context condensed into the single prompt the exercise asks for.

## 2. The prompt

The prompt I would use to generate the task-management API, as the exercise asks. It is the context above, condensed:

```text
You are a senior .NET engineer. Build a RESTful task-management API in C# / ASP.NET Core (.NET 10),
test-first, in an existing Clean Architecture solution:
  Domain ← Application ← Infrastructure / Api. Domain and Application reference no framework or EF packages.
  Ports (interfaces) live in Application; Infrastructure implements them; constructors use DI.

Domain
- TaskItem: Id (Guid v7), OwnerId (the user who owns it; a User model already exists), Title, Description,
  Status (ToDo | InProgress | Done), DueDate (date only, optional), CreatedAt, UpdatedAt.
- Invariants in the entity: title trimmed, 1–200 chars; description ≤ 2000, blank becomes null; status defined.
- Rule needing a clock, in the use case (inject TimeProvider): a due date before today is rejected,
  but an unchanged past due date must not block other edits.

API (all endpoints require a JWT bearer token; the user id comes from the token, never from the body)
- GET /tasks (the caller's tasks: due date ascending, no date last, then CreatedAt), GET /tasks/{id},
  POST /tasks (201 + Location), PUT /tasks/{id} (full replace; omitting status keeps the current one),
  DELETE /tasks/{id} (204).
- Another user's task must be indistinguishable from a missing one: 404, never 403.
- Errors: 400 ValidationProblemDetails naming each invalid field (all of them at once), 401, 404.
  Never leak exception details to clients; log them with ILogger.

Implementation
- Use cases return a Result<T> (value or error), not exceptions, for expected failures.
- EF Core + PostgreSQL in Infrastructure; every query filters by OwnerId; all I/O async with CancellationToken.

Process
- For each behaviour: write the failing xUnit test first (Shouldly; FakeTimeProvider for dates), then the
  minimal code to pass. One test project per layer; repository tests against real PostgreSQL (Testcontainers).
- dotnet build must have no warnings (warnings are errors), dotnet format must pass.
- Do not add features I did not ask for. If a requirement is ambiguous, stop and ask.
```

Why it is written this way:

| Choice | Reason |
|---|---|
| Role, stack and versions first | Removes the guessing that produces outdated APIs, such as `Startup.cs` patterns |
| The architecture's dependency rule spelled out | "Use Clean Architecture" alone tends to yield folders, not enforced boundaries |
| Rules with their edge cases ("unchanged past due date…", "404 not 403") | Generic prompts produce the happy path; these are the cases reviewers ask about |
| Identity from the token, never the body | The most common security bug in generated CRUD APIs |
| Test-first and "warnings are errors" as process | Makes the output checkable, not just plausible |
| "If ambiguous, stop and ask" | Assumptions are the costliest AI failure; questions are cheap |

## 3. Representative output

The generated code after review, **abridged**: `// ...` marks omitted lines (mostly `ArgumentNullException.ThrowIfNull` guards, `[ProducesResponseType]` attributes and the other actions). Comments are as they are in the files. Follow the paths for the full code.

The entity guards its own invariants (`src/TaskBoard.Domain/Tasks/TaskItem.cs`):

```csharp
public static bool IsValidTitle(string title)
{
    ArgumentNullException.ThrowIfNull(title);
    return title.Trim().Length is > 0 and <= TitleMaxLength;
}

/// <summary>
/// Creates a task. The due date rule ("not before today") needs a clock and lives in the use case;
/// the entity only guards the invariants that need nothing else.
/// </summary>
public static TaskItem Create(
    Guid ownerId, string title, string? description, TaskItemStatus status, DateOnly? dueDate, DateTimeOffset now)
{
    if (ownerId == Guid.Empty)
    {
        throw new ArgumentException("A task needs an owner.", nameof(ownerId));
    }

    Guard(title, description, status);

    return new TaskItem(Guid.CreateVersion7(), ownerId, title.Trim(), Normalize(description), status, dueDate, now, now);
}
```

The use case validates every field at once, returns a `Result` instead of throwing, and applies the due-date rule only when the date changes (`src/TaskBoard.Application/Tasks/UpdateTask/UpdateTaskHandler.cs`):

```csharp
public async Task<Result<TaskView>> HandleAsync(UpdateTaskCommand command, CancellationToken cancellationToken)
{
    ArgumentNullException.ThrowIfNull(command);

    var task = await tasks.FindAsync(command.Id, command.OwnerId, cancellationToken);
    if (task is null)
    {
        return TaskNotFound.Error;
    }

    var now = timeProvider.GetUtcNow();
    var fields = new TaskFieldErrors()
        .Title(command.Title)
        .Description(command.Description)
        .Status(command.Status ?? task.Status.ToString(), out var status);

    // An unchanged due date that is already past does not block other edits (ADR-0001).
    if (command.DueDate != task.DueDate)
    {
        fields.DueDate(command.DueDate, now);
    }

    if (fields.Any)
    {
        return fields.ToError();
    }

    task.Update(command.Title, command.Description, status, command.DueDate, now);
    await tasks.UpdateAsync(task, cancellationToken);

    return TaskView.From(task);
}
```

The controller only translates HTTP. `FindAsync` filters by owner, so another user's task is not found. The owner comes from the token, and the `Result` becomes 200, 400 `ValidationProblemDetails` or 404 `ProblemDetails` (`src/TaskBoard.Tasks.Api/Tasks/TasksController.cs`):

```csharp
/// <summary>The caller's board. Every endpoint needs an access token (ADR-0004).</summary>
[ApiController]
[Authorize]
[Route("tasks")]
public sealed class TasksController : ControllerBase
{
    // ... List, Get, Create, Delete

    /// <summary>Edits a task; changing only its status moves it to another column.</summary>
    [HttpPut("{id:guid}")]
    // ... [ProducesResponseType] attributes
    public async Task<IActionResult> Update(
        Guid id, TaskRequest request, [FromServices] UpdateTaskHandler handler, CancellationToken cancellationToken)
    {
        // ... ArgumentNullException.ThrowIfNull(request) and (handler)

        if (User.GetUserId() is not { } ownerId)
        {
            return Unauthorized();
        }

        var command = new UpdateTaskCommand(id, ownerId, request.Title ?? "", request.Description, request.Status, request.DueDate);
        var result = await handler.HandleAsync(command, cancellationToken);

        return result.ToActionResult(this, Ok);
    }
}
```

Every repository query is scoped to the owner (`src/TaskBoard.Infrastructure/Persistence/Tasks/TaskRepository.cs`):

```csharp
db.Tasks.SingleOrDefaultAsync(task => task.Id == id && task.OwnerId == ownerId, cancellationToken);
```

And the tests that were written before that code (`tests/TaskBoard.Application.Tests/Tasks/UpdateTask/UpdateTaskHandlerTests.cs`; "today" comes from a `FakeTimeProvider`):

```csharp
[Fact]
public async Task HandleAsync_KeepingAPastDueDate_IsAllowed()
{
    var result = await _handler.HandleAsync(new UpdateTaskCommand(_task.Id, Me, "Renamed", null, "ToDo", PastDueDate), CancellationToken.None);

    result.Value.Title.ShouldBe("Renamed");
}

[Fact]
public async Task HandleAsync_ChangingTheDueDateToBeforeToday_NamesTheDueDate()
{
    var result = await _handler.HandleAsync(
        new UpdateTaskCommand(_task.Id, Me, "Title", null, "ToDo", new DateOnly(2026, 12, 7)), CancellationToken.None);

    result.Error.ShouldBeOfType<ValidationError>().Fields.Keys.ShouldBe(["dueDate"]);
    _tasks.Updated.ShouldBeEmpty();
}

[Fact]
public async Task HandleAsync_WithAnotherUsersTaskOrAnUnknownId_ReturnsNotFound()
{
    (await _handler.HandleAsync(new UpdateTaskCommand(_task.Id, Guid.CreateVersion7(), "Mine now", null, null, null), CancellationToken.None))
        .Error.ShouldBeOfType<NotFoundError>();
    (await _handler.HandleAsync(new UpdateTaskCommand(Guid.CreateVersion7(), Me, "Title", null, null, null), CancellationToken.None))
        .Error.ShouldBeOfType<NotFoundError>();
    _task.Title.ShouldBe("Old title");
}
```

## 4. How the output was validated

No AI output was trusted because it looked right. Each layer of checking caught something the one before it missed (see section 5):

1. **Tests written first.** The failing test is committed before the code (64 `(red)` commits in the history), so the code is checked against intent, not against itself. A test that passes straight away is a warning sign and gets a second look.
2. **The compiler as reviewer.** Warnings are errors and the .NET analyzers are on, together with `dotnet format --verify-no-changes`. They caught an obsolete Testcontainers API and analyzer violations (CA1000, CA1711) in generated code, before it was ever committed, which is why no commit shows them.
3. **Architecture tests.** The dependency rule is a test: each `.csproj`'s project, package and framework references are checked against an allowlist, so a reference that crosses a layer fails the tests.
4. **Real infrastructure.** Repository tests run against PostgreSQL in Testcontainers, not an in-memory fake, so EF translation and unique indexes are really exercised.
5. **An independent review on every PR.** A separate reviewer subagent, with no memory of writing the code, reads the diff against the ADRs and reports issues with severity. Every PR description ends with a *finding → resolution (commit)* table.
6. **Running it.** Each feature was exercised end to end: `curl` against the APIs, the real UI in Chrome against the real APIs (also at 375 px and in dark mode), console checked for errors, and finally `docker compose up` on a clean volume.
7. **Me.** I accepted every ADR, answered every ambiguity, and pushed back on process (for example the PR-size rule below).

## 5. What was corrected: concrete examples

| What the AI produced | How it was caught | Correction |
|---|---|---|
| A seeded demo password that broke our own password policy | Review | Replaced with a compliant one; the seed is tested against the policy |
| A reflection-based architecture test that passed when a forbidden reference was unused | Mutation check: I added a forbidden reference on purpose and the test stayed green | Replaced by an allowlist of `ProjectReference`/`PackageReference` per `.csproj` |
| That test also counted leftover `bin/obj` folders as projects | Failing run on a dirty checkout | Discovers `*.csproj` files only |
| Validation messages with hand-written limits ("12 to 128") that could drift from the constants | Review, twice | Messages built from the constants |
| ADR-0003 claimed email uniqueness was "enforced twice"; a pre-check loses the race between two sign-ups | Thinking through concurrency during implementation | The unique index alone decides (409); the ADR was corrected |
| Login with an unknown email returned faster than a wrong password, which reveals which emails exist | Security review of the login | A dummy hash check with the same cost for unknown emails |
| Only `src` staged in a commit, leaving `Directory.Packages.props` behind, so `main` stopped building | A clean build before the next slice (CI had been switched off) | Fixed in #56; lesson: stage the whole change and keep CI as a safety net |
| PRs of 37 files | My pushback | `CLAUDE.md` rules 9–10: 5–10 files per PR, a review on every PR |
| Board store: a slow "move" answer could overwrite a later edit of the same card | Review of the store | A per-task change counter; only the latest change may apply or roll back |
| A "green" commit with a test still failing (`8cd509d`): commands chained with `;` instead of `&&` | The next test run | Fixed in `3556544`, disclosed in PR #79; commits now chain on success |
| A focus fix that never worked: `viewChild` returned the Material component, not the button | Checking it in the browser | `viewChild(..., { read: ElementRef })` |
| The delete confirmation had no accessible description | Review (#80) | `role="alertdialog"` + `aria-describedby` on the message |
| A drag-and-drop test too weak to notice the columns were not linked | Strengthening the test made it fail | Asserted the `CdkDropListGroup` directive; then added the missing import (#86) |
| Short board columns where dropping below the cards did nothing | Review (#86) | Columns stretch; the drop list fills the column |
| The "Log out" focus ring invisible on the new blue toolbar | Review (#87) | State-layer and ripple tokens set to `on-primary` |
| Dark mode read `localStorage` at start-up; a browser that blocks storage would not start the app | Review (#88) | Reads and writes guarded; tested with a throwing `Storage` |
| "Loading tasks…" in a live region created already filled, often silent in screen readers | Review (#89) | A status region that is always present and only its text changes |
| Release Docker build failed while the local build passed | Running `docker compose build` | `.editorconfig` (analyzer settings) copied into the image (#90) |

Pattern: the AI was reliable at structure and boilerplate, and weakest at **concurrency, accessibility, security edge cases and "it compiles but does it run"**. Those are exactly where the extra checks went.

## 6. Edge cases, authentication and validation

**Authentication and authorization** ([ADR-0004](adr/0004-authentication.md))
- The Users API issues short-lived JWT access tokens (HMAC-SHA256, at least 32-byte key, validated at start-up). Both APIs validate issuer, audience, lifetime and signature.
- Every task endpoint is `[Authorize]`; the owner id is read from the token's claims, never from the request.
- Every query filters by owner. Another user's task returns **404, like a missing one**, so ids cannot be probed. There is a test for each handler.
- Passwords are hashed with ASP.NET Core Identity's hasher. The policy (length, character classes, not containing the email, not a common password) is enforced in the Application layer and mirrored in the frontend checklist, counted the same way (UTF-16 units).
- Login gives the same message and the same timing for an unknown email and a wrong password.
- The frontend sends the token only to the configured API origins; on a 401 it refreshes the session once through the refresh cookie and retries, and ends the session only if that refresh is refused. CORS allows only the configured origin; the Compose test showed another origin refused.

**Validation**
- Two levels. Entity invariants throw, because breaking them is a bug. Use-case validation returns all field errors at once as `ValidationProblemDetails`, so the form can highlight every field.
- The frontend repeats the same rules for fast feedback but always shows the server's field errors, so the server stays the authority.

**Edge cases handled on purpose**
- A past due date is allowed to stay while other fields change; it cannot be newly set.
- "Today" is the server clock (`TimeProvider`, faked in tests) on the API, and the user's local date on the board.
- An empty description becomes `null`; titles are trimmed before the length check.
- `PUT` without a status keeps the current one.
- Duplicate email on sign-up returns 409 from the unique index, which is safe under concurrent sign-ups.
- Deleting a task that is already gone counts as success in the UI. The board's optimistic move rolls back on failure, and a card deleted elsewhere is removed on 404.
- Clients never see exception details: a generic 500 `ProblemDetails`, with the exception in the structured log.

## 7. What I would keep and change

- **Keep:** decisions in ADRs before code, Gherkin acceptance criteria, test-first, a reviewer that did not write the code, and running the real thing before calling it done.
- **Change:** keep CI on from day one. Several mistakes above, such as the unstaged file and the failing "green" commit, are what CI exists to catch, and switching it off for speed cost more than it saved.
