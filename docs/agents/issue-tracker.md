# Issue tracker

Work is tracked in GitHub Issues at [LucazDenadai/ballast-lane-tech-test](https://github.com/LucazDenadai/ballast-lane-tech-test/issues), managed with the `gh` CLI.

## Conventions

- Title: imperative, short (`Implement records CRUD API`). Decision issues start with `ADR-NNNN:`.
- Body sections: **Context** (with matrix IDs, e.g. `FR-02`, `A-04`), **Scope**, **Acceptance criteria** in Gherkin (`Given/When/Then`), **Blocked by**.
- Blockers use GitHub's native issue dependencies (`blocked by`), and are also listed in the body for readability.
- Large pieces of work may use native sub-issues.
- Issues are vertical feature slices (ADR-0002): one feature per issue and per pull request, crossing the layers it needs.
- Every issue gets exactly one triage label (see [`triage-labels.md`](triage-labels.md)). Decision issues also carry the `adr` label.
- Commits and PRs reference the issue (`Closes #N`).

## Useful commands

```sh
gh issue list --label ready-for-agent
gh issue view <n>
# blockers of an issue
gh api repos/LucazDenadai/ballast-lane-tech-test/issues/<n>/dependencies/blocked_by
# add a blocker (needs the blocking issue's numeric id, not its number)
gh api -X POST repos/LucazDenadai/ballast-lane-tech-test/issues/<n>/dependencies/blocked_by -F issue_id=<id>
```
