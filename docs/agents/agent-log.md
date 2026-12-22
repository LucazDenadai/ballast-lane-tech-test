# Agent log

How well the agents in [`.claude/agents/`](../../.claude/agents/) do their job, one row per run, so their instructions improve from evidence instead of impressions.

## When to add a row

After the pull request of a `ticket-implementer` run has been reviewed (`/thermo-nuclear-code-quality-review`, and `/security-review` when it applies), not right after the run: the errors that matter most are the ones the agent did not see and the review found. `/retro` fills the row.

## Where each column comes from

| Column | Source |
|---|---|
| TDD | `git log --oneline main..<branch>`: does every `feat:`/`fix:` follow its own `test:`? |
| Files | `git diff --stat main...<branch>`, against the 5–10 target (CLAUDE.md rule 9) |
| Done at handoff | The agent's report: build, format, tests, frontend lint/tests |
| Agent errors | The review table *finding → resolution* in the PR description, the agent's report, and anything the developer fixed by hand |
| Caught by | `test`, `build`, `format`, `hook`, `review`, `security-review`, `developer` |
| Change to agent | The edit made to the agent's file because of this row, with its commit, or `none` |

Write errors as facts (`returned 500 instead of 404 for another user's task`), not judgements.

## Every few rows

Read the table for repeated errors. A mechanical one (a pattern a script can detect) becomes a test, a check in CI or a hook; a judgement one becomes a sentence in the agent's file. Record the change in the last column, so the history of `.claude/agents/` shows the agents improving.

## Runs

| Date | Issue / PR | Agent | TDD | Files | Done at handoff | Agent errors | Caught by | Change to agent |
|---|---|---|---|---|---|---|---|---|
