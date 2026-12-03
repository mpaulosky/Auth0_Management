# 0019. Squad's mutable state moves to the orphan backend, behind guards that merge first

- **Status:** Accepted
- **Date:** 2026-12-03

## Context

Squad keeps its mutable team state (`.squad/decisions.md`, `.squad/agents/*/history.md`, `.squad/memory/`, the decisions inbox) in
the `local` backend: files on `main`, changed by every PR that touches them. The owner chose to move that state to Squad's `orphan`
backend, a `squad-state` branch with no common history with `main` (decision 41331712, Q-A to Q-G).

The move has three security problems, which River's three reviews of the design found (58f44e8c, 767a18d0 and review 3):

1. **Squad's own sync publishes state unreviewed.** Under `orphan`, Squad's installer appends a sync block, marked with
   `# --- squad-sync-hook ---`, to the git hooks, and a `pre-push` hook pushes `squad-state` with nothing scanning it. A fresh clone
   has no `core.hooksPath`, so the hooks it runs are `.git/hooks`, where the installer writes.
2. **A push publishes more than the tree at its tip.** It also sends every blob in the history it adds, the commit messages, author and
   committer names and addresses, and every path name in every commit.
3. **The one-time lift runs whatever `squad` is first on PATH.** A different CLI, or a changed copy of the pinned one, could write
   anything to the branch.

Design revision 3 (Kaylee, 73f66005) answers all three. The owner approved it under Q11 B (ae5126f9), with River's review-3 findings
S1 to S4 and A8 as binding acceptance criteria.

## Decision

### The backend

Squad's mutable state lives on the `orphan` backend's `squad-state` branch. It's published by hand with a reviewed sync, and the
reviewed head is tagged `squad-state-reviewed/<date>-<sha>` (Q-B, B1). Squad's sync hooks are never installed (Q-C). `squad-state` is
the one branch pushed without a PR (Q-E).

### Two PRs: the guards first, then the flip

- **The guards PR (#316)** holds only pieces that are quiet under `local`, so it can merge long before the cutover:
  - the six tracked hooks in `.github/hooks`, each refusing to run when a Squad marker is found, and
    `scripts/lib/squad-hooks-guard.sh`, the shared check (`hooks_problem`);
  - `scripts/squad-state-sync.sh`, the only way `squad-state` reaches a remote, and `HOME_PATH_PATTERN`, hoisted in
    `.github/ci/tests/config-pins.test.sh` so the sync script reads the same pattern CI pins `main` with;
  - `scripts/squad-state-cutover.mjs`, the one-time lift;
  - the SessionStart wiring for `scripts/check-git-hooks.sh` (#302).
- **The flip PR** puts everything that depends on the backend being `orphan` in one commit: `"stateBackend": "orphan"`, its config
  pin, `scripts/check-squad-state.sh` (the tripwire) and its wiring, and the routing.md halt rule. No commit on `main` has the backend
  without its checks, or the checks without the backend (N4). Rolling back reverts that commit as a unit, and the guards stay.

### No Squad hook can run (`hooks_problem`)

One check, with a bash copy in `scripts/lib/squad-hooks-guard.sh` and a Node port in the cutover that
`scripts/tests/squad-hooks-guard.test.sh` holds to the same cases. It reports, one line each:

- the hooks directory git really runs (`git rev-parse --path-format=absolute --git-path hooks`) isn't `<top>/.github/hooks`;
- a file there, or in `<common-dir>/hooks`, holds Squad's marker;
- an entry there it can't read.

It follows symlinks, as git does when it runs a hook (S3). The marker is built from two parts in every file of ours, so Squad's force
strip never matches our own code. The sync script runs it first, and the cutover runs it before and after the lift.

### The reviewed sync (`scripts/squad-state-sync.sh`)

It reads the local tip once and pushes only that commit, as a fast-forward with a lease, together with its tag, atomically. Before the
push it scans, with `git grep -a -P` (never `-I`, N2):

- the tree at the tip;
- every blob in the pushed range, written out from `git rev-list --objects --missing=print` (a missing object refuses);
- author and committer names, messages, and every path name in every commit in the range, listed with `git ls-tree -r` per commit
  (S1).

It scans for four patterns: a home path, an address outside the allowlist, a token and a secret. A NUL byte refuses, and so does any
author or committer address that isn't a GitHub noreply one. A `squad-state/*` sub-branch, here or on the remote, refuses. Every git
read runs with `GIT_NO_REPLACE_OBJECTS=1`, so a replace ref can't show the scan an object the push doesn't send (S2).

### The cutover (`scripts/squad-state-cutover.mjs`)

It runs once, by hand, from the main checkout on `main`, after River approves both PRs and the freeze is on. It:

- refuses unless `hooks_problem` is clean, the tree is clean outside the state files, and no `squad-state` exists here or on origin;
- pre-scans the state files with the sync script's patterns;
- resolves the CLI, then pins its package directory: the version from `package.json` and from `node <entry> --version`, the hashes
  of `migrate-backend.js`, `install-hooks.js` and the SDK's `state-backend.js`, and that the SDK resolves from that package;
- backs the state files up to a mode-700 temporary directory;
- runs Squad's own `liftInitMutableStateOntoOrphan`, without hooks;
- checks the result: the files returned, each file's content against the backup, nothing else changed, `hooks_problem` again, and
  `squad-state-sync.sh --scan-only` on the new commit. Any failure prints the commands that undo the lift.

**It resolves the CLI more strictly than the plugin, on purpose (A6).** It refuses when `SQUAD_CLI` is set or the project has its own
`node_modules` copy. Otherwise it takes the first executable `squad` on PATH that isn't the plugin's own `bin/squad`, and follows a
symlink, or a pnpm shim's `# cmd-shim-target=` line, whose `exec` line must run the same file (A7). It has no fallthrough to a later
PATH entry when the version is too old, and it doesn't read `~/.squad/cli.json`. Any CLI the plugin could pick that this resolution
wouldn't makes the cutover refuse. It never picks another one. Don't "fix" this toward the plugin's order.

### The cloud exemption trusts its environment (A8)

`scripts/check-git-hooks.sh` stays quiet when `CLAUDE_CODE_REMOTE` is `true` or `GITHUB_ACTIONS` is set, because hooks are meant to
be off there. Q-F accepts that, and the flip PR's tripwire drops only its directory-mismatch line in the same environments. Whoever
starts the session sets both variables, so the exemption isn't a boundary against the user. It assumes the person running the session
isn't trying to get around their own checks. A Squad marker still makes the tripwire halt there.

## Consequences

- Until the flip PR merges, nothing changes in how sessions read or write state: every guard is quiet under `local`.
- The cutover runbook is the design's §6. Its prerequisites are that the guards PR and #299 have merged, the freeze is on,
  `hooks_problem` is clean and `check-git-hooks.sh` is quiet in the main checkout. Then the cutover runs, the flip PR merges, a new
  session checks the backend, and the first `scripts/squad-state-sync.sh` publishes.
- A new Squad release means new pins: the cutover refuses any CLI other than 2.0.0 with the three reviewed hashes. The pins matter
  only for the one cutover, which runs before any upgrade.
- **What's left:** a person working in a fresh clone outside Claude Code, who ignores `check-git-hooks.sh` and runs an installer that
  PROCESS.md forbids, gets Squad's live `pre-push`. And a personal-data shape that none of the four patterns covers can still be
  published.
- Each guard has tests that fail first, and mutants of each S4 claim (M-local-copy, M-plugin-skip, M-scan-rc, M-nul-rc,
  M-version-run, M-verify, M-missing-obj, M-blobcount, M-id-anchor and M-subbranch) are killed by named cases. The suites run in the
  Hook tests job.
