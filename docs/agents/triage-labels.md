# Triage labels

Every issue carries exactly one of these labels.

| Label | Meaning |
|---|---|
| `needs-triage` | Not refined yet; may depend on decisions that are still open. |
| `needs-info` | Waiting on an answer from someone (the user or the recruiter). |
| `ready-for-agent` | Fully specified (its ADRs are accepted); an agent can implement it with `/implement` once its native blockers are closed. |
| `ready-for-human` | Needs a human decision or action (e.g. accepting an ADR, recording the presentation). |
| `wontfix` | Will not be done; the reason is written in a closing comment. |

Implementation issues start as `needs-triage` and move to `ready-for-agent` once the ADRs they depend on are `accepted` (CLAUDE.md rule 1).
