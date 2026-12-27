# 0009. The local gate mirrors CI and runs on every push

- **Status:** Accepted, amended by [ADR 0014](0014-auth0-management-owns-its-ci-hooks-and-checks.md) (the repo's pre-push hook
  runs the gate, not the Template's gate script) and by [ADR 0019](0019-squad-state-moves-to-the-orphan-backend.md) (one exception
  to "never `--no-verify`": the reviewed sync's push of `squad-state`)
- **Date:** 2026-11-28

## Context

The repository is public, and a red CI run on `main` or on a PR costs a round trip. The checks in `ci.yml` can all run locally.
The Playwright E2E suite is the slowest part (about 80 seconds), and the part most worth catching before a push.

## Decision

Nothing is pushed unless the local gate passes on the commit being pushed. The gate mirrors `ci.yml`: the build with warnings as errors,
every test project including the E2E suite, the coverage threshold, and the Markdown and YAML lints. The pre-push hook runs it on every
push, and CI runs the same checks again. The gate was first planned as the Baseline's gate script; it is now the repo's own
`.github/hooks/pre-push` and its steps ([ADR 0014](0014-auth0-management-owns-its-ci-hooks-and-checks.md)).

## Consequences

- Every push takes at least as long as the E2E suite. A clone without browsers can opt out of E2E (`git config --local prepush.e2e false`),
  and its coverage figure then only warns. CI runs E2E on every PR that changes code, and has no opt-out.
- When CI changes, the gate changes with it, so they don't drift apart.
- Nobody passes `--no-verify`. An agent that can't get the gate green stops and reports.
- New behaviour is written test-first, so the gate also proves each new test fails without its change.
