# Agent improvements

A queue of agent mistakes waiting to be discussed. One file per mistake; an empty folder (only this README) means nothing is pending.

## Loop

1. `agent-pr-reviewer` reviews the branch of an agent run and writes one file here per finding: `YYYY-MM-DD-<issue>-<slug>.md`, with **Likely cause** `to discuss`. The developer adds files for mistakes found later.
2. Before `ticket-implementer` runs again, the hook `.claude/hooks/pending-improvements.js` asks the developer to confirm while files are pending. It warns, it does not block.
3. Developer and Claude discuss the cause and change what caused it: the agent file in `.claude/agents/`, a skill, `CLAUDE.md`, a test or a CI check (a mechanical mistake gets a check, not a sentence).
4. Delete the file. The files are a local queue (git-ignored, so they survive branch switches and never land in a feature PR); the permanent record is the fix commit message, which says what went wrong and what changed.

## File template

```markdown
# <what went wrong, one line>

- **Run:** <agent>, issue #<n>, PR #<n>
- **What happened:** <fact, e.g. returned 500 instead of 404 for another user's task>
- **Caught by:** test | build | format | review | security-review | developer
- **Likely cause:** to discuss | prompt | missing context | reasoning | overthinking | ambiguous spec | tooling
- **Evidence:** <path:line, commit, review finding>
```

Likely cause, defined:

| Cause | Meaning |
|---|---|
| prompt | The agent's instructions were wrong or silent on this |
| missing context | The information existed but the agent did not have or find it |
| reasoning | It had the information and drew the wrong conclusion |
| overthinking | It did more than asked: extra abstraction, unrequested feature |
| ambiguous spec | The issue allowed more than one reading |
| tooling | Environment or tool failure (Docker down, flaky test, permissions) |
