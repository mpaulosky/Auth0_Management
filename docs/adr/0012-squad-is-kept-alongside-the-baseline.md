# 0012. Squad is kept alongside the Baseline

- **Status:** Accepted
- **Date:** 2026-11-28

## Context

The repo uses both Squad (a team of AI agents, with GitHub issue-triage workflows) and the Baseline (CI, release and git hooks). They overlap:
branch names, `.gitignore` ownership, and the lint ignores in the Baseline-owned configs. The Baseline's `apply.sh` refuses to run while
Squad is installed, and its default answer is to remove Squad.

## Decision

Keep Squad, including its issue-triage workflows (`squad-heartbeat`, `squad-triage`, `squad-issue-assign`, `squad-label-enforce`,
`sync-squad-labels`), and harden those workflows until actionlint and zizmor pass. The Baseline was copied into this repo once, by hand,
in phase 2, and is owned here from then on: there is no Apply or re-Apply and no Owned-file check
([ADR 0014](0014-auth0-management-owns-its-ci-hooks-and-checks.md)). The Squad block in `.gitignore` and the Squad lint ignores are this
repo's own config.

## Consequences

- The Squad block and lint ignores are kept like any other local config. Nothing outside this repo overwrites them.
- The Squad workflows must never bring back a `dev` branch or `squad/` branches ([ADR 0008](0008-no-dev-branch-and-worktrees-off-main.md)).
- Squad files under `.squad/` and its generated agent and skill files are excluded from the lints, because `squad upgrade` rewrites them.
