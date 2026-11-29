# 0002. Unattended Sandcastle on a hosted runner

- **Status:** Superseded by [ADR 0013](0013-no-sandcastle-for-now.md). Recorded retroactively on 2026-11-28.
- **Date:** 2026-11-28 (the original decision came with the Blazor-Server Template; its date and rationale are not recorded here)

## Context

The app came from the Blazor-Server Template, which shipped `.github/workflows/sandcastle.yml`. That workflow cites this ADR by file name,
and the design document it also cites, `docs/plans/sandcastle-workflow.md`, did not come with the app. This record describes the decision as
the workflow shows it.

## Decision

As `sandcastle.yml` shows it: a workflow runs the Sandcastle host (`.sandcastle/main.mts`) unattended on a GitHub-hosted runner. It works
the issues labelled Sandcastle and follows up on its own PRs. Every trigger runs the host code checked out from `main`, never the event's ref.
`GITHUB_TOKEN` is read-only, and every write goes through `SANDCASTLE_GH_TOKEN`, the owner's PAT.

## Consequences

- The workflow needs the Sandcastle host, which this repository does not have, and a PAT secret.
- [ADR 0013](0013-no-sandcastle-for-now.md) drops Sandcastle, and phase 2 removes `sandcastle.yml`.
