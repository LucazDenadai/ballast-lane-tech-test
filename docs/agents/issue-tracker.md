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

## Branches and merging

- Branch names: `feat/<issue>-<slug>` for features (`feat/22-2-sign-up-use-case` when a feature is split into several PRs), `docs/<slug>` and `chore/<slug>` for the rest.
- A PR targets `main`, or the branch of the PR it is stacked on when a feature slice is split (CLAUDE.md rule 9); the issue lists the stack.
- `main` is protected by a ruleset: changes only through pull requests, the **CI** check (`.github/workflows/ci.yml`: build, format, test) must pass, conversations must be resolved, and force pushes and deletion are blocked. No approval is required: the repository has a single author, and GitHub does not let authors approve their own PRs.
- Merge commits only (squash and rebase are disabled), so the `test:` (red) and `feat:` (green) commits of TDD stay visible in `main`.
- Head branches are deleted automatically after the merge (enabled during the project; a few older branches were deleted by hand).

## Useful commands

```sh
gh issue list --label ready-for-agent
gh issue view <n>
# blockers of an issue
gh api repos/LucazDenadai/ballast-lane-tech-test/issues/<n>/dependencies/blocked_by
# add a blocker (needs the blocking issue's numeric id, not its number)
gh api -X POST repos/LucazDenadai/ballast-lane-tech-test/issues/<n>/dependencies/blocked_by -F issue_id=<id>
```
