# Domain docs

This repository has a single bounded context.

- **Vocabulary:** [`GLOSSARY.md`](../../GLOSSARY.md) at the repo root, created on demand. Code, docs and UI use these terms exactly.
- **Decisions:** [`docs/adr/`](../adr/), one file per decision, `NNNN-kebab-title.md`, numbered sequentially.
- **Requirements:** [`docs/requirements.md`](../requirements.md) (original text) and [`docs/requirements-matrix.md`](../requirements-matrix.md) (FR/TR/A/OPT IDs).

## ADR format

Every ADR has: title, **Status** (`proposed` | `accepted` | `superseded by ADR-NNNN`), **Context** (citing matrix IDs), **Considered options**, **Decision**, **Consequences**.

Before writing or changing an ADR, check the existing ones for conflicts; never leave two accepted ADRs contradicting each other.
