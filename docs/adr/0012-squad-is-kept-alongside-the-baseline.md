# 0012. Squad is kept alongside the Baseline

- **Status:** Accepted
- **Date:** 2026-11-28

## Context

The repo uses both Squad (a team of AI agents, with GitHub issue-triage workflows) and the Baseline (CI, release and git hooks). They overlap:
branch names, `.gitignore` ownership, and the lint ignores in the Baseline-owned configs. The Baseline's `apply.sh` refuses to run while
Squad is installed, and its default answer is to remove Squad.

## Decision

Keep Squad, including its issue-triage workflows (`squad-heartbeat`, `squad-triage`, `squad-issue-assign`, `sync-squad-labels`), and harden
those workflows until actionlint and zizmor pass. Apply the Baseline by hand, keep the Squad block in `.gitignore` and the Squad lint ignores,
and file an issue in the Template repo so `apply.sh` tolerates an installed Squad.

## Consequences

- After each Apply, the Squad block and lint ignores are added back to the Owned configs, until the Template learns about Squad.
- The Squad workflows must never bring back a `dev` branch or `squad/` branches ([ADR 0008](0008-no-dev-branch-and-worktrees-off-main.md)).
- Squad files under `.squad/` and its generated agent and skill files are excluded from the lints, because `squad upgrade` rewrites them.
