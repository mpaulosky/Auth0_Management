# 0013. No Sandcastle for now

- **Status:** Accepted
- **Date:** 2026-11-28

## Context

The app came with `.github/workflows/sandcastle.yml`, which runs the Sandcastle host unattended
([ADR 0002](0002-unattended-sandcastle-on-a-hosted-runner.md)). This repository has no Sandcastle host (`.sandcastle/main.mts`) and no
`SANDCASTLE_GH_TOKEN`, and the work here is done by Squad and by hand.

## Decision

Don't run Sandcastle for now. Phase 2 removes `sandcastle.yml`. This record supersedes ADR 0002.

## Consequences

- No workflow works issues or PRs unattended with the owner's PAT.
- Bringing Sandcastle back needs a new ADR, the host code and the secret.
