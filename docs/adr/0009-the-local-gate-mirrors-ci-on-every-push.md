# 0009. The local gate mirrors CI and runs on every push

- **Status:** Accepted
- **Date:** 2026-11-28

## Context

The repository is public, and a red CI run on `main` or on a PR costs a round trip. The checks in `ci.yml` can all run locally.
The Playwright E2E suite is the slowest part (about 80 seconds), and the part most worth catching before a push.

## Decision

Nothing is pushed unless the local gate passes on the commit being pushed. The gate (`scripts/gate.sh`, from the Baseline) mirrors `ci.yml`:
the build with warnings as errors, every test project including the E2E suite, the coverage threshold, and the Markdown and YAML lints.
The pre-push hook runs it on every push, and CI runs the same checks again.

## Consequences

- Every push takes at least as long as the E2E suite.
- When CI changes, the gate changes with it, so they don't drift apart.
- Nobody passes `--no-verify`. An agent that can't get the gate green stops and reports.
- New behaviour is written test-first, so the gate also proves each new test fails without its change.
