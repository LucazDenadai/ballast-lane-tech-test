# Ballast Lane — technical interview exercise — web app with a CRUD API, user auth and a SPA frontend

An authenticated user manages records of the chosen use case through a frontend backed by an ASP.NET Web API; a second API handles sign-up and login. Context: interview exercise for Ballast Lane, individual, deadline Wednesday 2026-12-09 (evening), presented live to a panel (user story, design choices, architecture, demo, code review). Fixed stack: .NET C#, ASP.NET (MVC + Web API), a database/data store, a frontend framework (React, Vue, etc.); everything else comes from the ADRs.

**Language: everything in this repository is in English** — code, comments, docs, ADRs, tickets, commit messages and PR descriptions.

- Requirements: [`docs/requirements.md`](docs/requirements.md) (original exercise text, unedited; source PDF in the repo root) and [`docs/requirements-matrix.md`](docs/requirements-matrix.md) (interpretation: FR = functional, TR = technical, A = ambiguity).
- Decisions: `docs/adr/`. Domain vocabulary: `GLOSSARY.md` (created on demand).

## Rules

1. **Architecture before code.** Application code only after the ADRs it touches are `accepted` by the user. An ambiguous requirement becomes a question, not an assumption. Always separate mandatory (the exercise says "should"/"must") from optional ("optional but desired").
2. **Coherent docs.** Before creating or editing an ADR, look for conflicts with existing ones. A replaced ADR gets `superseded by ADR-NNNN`; never two accepted ADRs contradicting each other.
3. **ADRs are graded deliverables.** Besides the `domain-modeling` skill format, every ADR has `Status`, `Considered options` and `Consequences`, and cites the matrix IDs (FR/TR/A) it resolves.
4. **Tickets** (GitHub Issues) have acceptance criteria in Gherkin (`Given/When/Then`) and declare blockers.
5. **Index.** Every new doc in `docs/` goes into the index in [`README.md`](README.md).
6. **Interview scope.** Prefer the simple option that meets the exercise; extras only after everything mandatory is done, and recorded as optional in the matrix.
7. **TDD is graded.** Write the failing test first; the commit history should show it.
8. **GenAI section is a deliverable.** Keep the prompts used, representative output, and how the output was validated/corrected (the exercise asks for it explicitly).

## Which skill for each step

| Moment | Skill |
|---|---|
| Not sure which to use | `/ask-matt` |
| Map big decisions (greenfield, several sessions) | `/wayfinder` |
| Refine an idea / resolve ambiguity → ADR + glossary | `/grill-with-docs` |
| Research official documentation | `/research` |
| Question only answerable by running code | `/prototype` (via `/handoff`) |
| Question for someone outside (e.g. recruiter) | `/to-questionnaire` |
| Module and interface design | `/codebase-design` |
| Spec and breakdown into tickets | `/to-spec` → `/to-tickets` |
| Implement a ticket / the whole spec with subagents | `/implement` / `/implement-spec` (both drive `/tdd`) |
| Hard bug | `/diagnosing-bugs` |
| Review | `/thermo-nuclear-code-quality-review` on **every** pull request before merge; `/code-review`; and `/security-review` on every change to auth, login/password handling, tokens, or external input |
| PR text | `/pr` |
| End of session | `/retro`, `/handoff` |

## .NET

- Clean Architecture: `Domain` ← `Application` ← `Infrastructure` / `Api`. Dependencies point inward; `Domain` and `Application` reference no framework or data-access packages.
- Interfaces (ports) are declared in the layer that consumes them (`Application`) and implemented outward (`Infrastructure`); constructors receive dependencies via DI.
- All I/O is `async` and takes a `CancellationToken`; external calls always have a timeout.
- Clients only get a public message (`ProblemDetails`); details go to the structured log (`ILogger`).
- One test project per layer (Domain, Application, Infrastructure, Api).
- Done = `dotnet build` with no warnings, `dotnet format --verify-no-changes` and `dotnet test` green; frontend lint and tests green, no warnings in the browser console.

## Agent skills

### Issue tracker

GitHub Issues in LucazDenadai/ballast-lane-tech-test, via `gh`, with native sub-issues and blockers. See `docs/agents/issue-tracker.md`.

### Triage labels

The five default labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single context: `GLOSSARY.md` at the root and `docs/adr/`. See `docs/agents/domain.md`.
