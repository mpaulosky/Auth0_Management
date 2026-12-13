# 0019. Squad's mutable state moves to the orphan backend, behind guards that merge first

- **Status:** Accepted
- **Date:** 2026-12-03
- **Amends:** [ADR 0009](0009-the-local-gate-mirrors-ci-on-every-push.md) (one exception to "never `--no-verify`": the reviewed
  sync's push of `squad-state`)

## Context

Squad keeps its mutable team state (`.squad/decisions.md`, `.squad/agents/*/history.md`, `.squad/memory/`, the decisions inbox) in
the `local` backend: files on `main`, changed by every PR that touches them. The owner chose to move that state to Squad's `orphan`
backend, a `squad-state` branch with no common history with `main` (decision 41331712, Q-A to Q-G). Squad stays alongside the
Baseline ([ADR 0012](0012-squad-is-kept-alongside-the-baseline.md)), and this repository owns its hooks and checks
([ADR 0014](0014-auth0-management-owns-its-ci-hooks-and-checks.md)).

The move has three security problems, which River's three reviews of the design found (58f44e8c, 767a18d0 and review 3):

1. **Squad's own sync publishes state unreviewed.** Under `orphan`, Squad's installer appends a sync block, marked with
   `# --- squad-sync-hook ---`, to the git hooks, and a `pre-push` hook pushes `squad-state` with nothing scanning it. A fresh clone
   has no `core.hooksPath`, so the hooks it runs are `.git/hooks`, where the installer writes.
2. **A push publishes more than the tree at its tip.** It also sends every blob in the history it adds, the commit objects (messages,
   author and committer names and addresses, and any other header), and every path name in every commit.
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

- **The guards PR (#316)** holds only pieces that leave state as it is under `local`, so it can merge long before the cutover. Two
  of them do act under `local`: the SessionStart check warns when a clone's hooks are off, and the tracked hooks look for a Squad
  sync hook whatever the backend. While one could run, `pre-commit` and `pre-push` refuse, and the four post-hooks
  (`post-checkout`, `post-commit`, `post-merge`, `post-rewrite`) warn. The pieces:
  - the six tracked hooks in `.github/hooks`, each ending in a top-level `exit`, so a block Squad's installer appends never runs, and
    `scripts/lib/squad-hooks-guard.sh`, the shared check;
  - `scripts/squad-state-sync.sh`, the only way `squad-state` reaches a remote, and `HOME_PATH_PATTERN`, hoisted in
    `.github/ci/tests/config-pins.test.sh` so the sync script reads the same pattern CI pins `main` with;
  - `scripts/squad-state-cutover.mjs`, the one-time lift;
  - the SessionStart wiring for `scripts/check-git-hooks.sh` (#302).
- **The flip PR** puts everything that depends on the backend being `orphan` in one commit: `"stateBackend": "orphan"`, its config
  pin, `scripts/check-squad-state.sh` (the tripwire) and its wiring, and the routing.md halt rule. No commit on `main` has the backend
  without its checks, or the checks without the backend (N4). Rolling back reverts that commit as a unit, and the guards stay.

### No Squad hook can run

`scripts/lib/squad-hooks-guard.sh` has two functions:

- `squad_hook_markers` scans the hooks directory git runs, and `<common-dir>/hooks`, for Squad's marker. For each directory it prints at
  most two lines: one naming every file that holds the marker, and one naming every entry it can't read.
- `hooks_problem` adds one check: that the hooks directory git really runs
  (`git rev-parse --path-format=absolute --git-path hooks`) is `<top>/.github/hooks`.

The tracked hooks call `squad_hook_markers`, since a hook git runs is already in the directory git runs: `pre-commit` and `pre-push`
refuse on a finding, and `post-checkout`, `post-commit`, `post-merge` and `post-rewrite` warn and exit 0. The sync script calls
`hooks_problem` first. The cutover calls its Node port, `hooksProblem`, before and after the lift, and
`scripts/tests/squad-hooks-guard.test.sh` holds both ports to the same cases.

The scan follows symlinks, as git does when it runs a hook (S3). No tracked file holds the marker at the start of a line, where
Squad's force strip matches it, so the strip never cuts our own code, and no tracked file under `.github/hooks` holds it at all
(`.github/ci/tests/squad-hooks.test.sh` pins both). The code that checks for it builds it from two parts; prose and a test's own
pattern may hold it whole, inside a line, as this record does.

### The reviewed sync (`scripts/squad-state-sync.sh`)

It reads the local tip once and pushes only that commit, as a fast-forward with a lease, together with its tag, atomically, then checks
that the remote has the tag and the branch at that commit. If another clone has pushed on top since, the run ends with an error, not
a success: it says the commit was published and tagged, and that the commits after it were not scanned by this run (after the push
it scans nothing and fetches nothing). Before the push it scans, with `git grep -a -P` (never `-I`, N2):

- the tree at the tip;
- every blob in the pushed range, written out from `git rev-list --objects --missing=print` (a missing object refuses);
- every commit object in the range as git stores it (`git cat-file commit`, so no encoding setting or log format leaves anything out),
  and every path name in every commit in the range, listed with `git ls-tree -r` per commit (S1).

It scans for four patterns: a home path, an address outside the allowlist, a token and a secret. A NUL byte refuses, and so does any
author or committer address that isn't a GitHub noreply one. A `squad-state/*` sub-branch, here or on the remote, refuses. The scans
run in a UTF-8 locale whatever the caller's, so the home pattern's `\w` matches a non-ASCII name as it does in CI. In that locale a byte
that isn't valid UTF-8 matches nothing, so a second home scan, in the C locale, refuses `/home/` followed by any ASCII name characters
and then any byte above `0x7f`.
Every git read runs
with `GIT_NO_REPLACE_OBJECTS=1`, so a replace ref can't show the scan an object the push doesn't send (S2), and with the variables that
would point git at another repository unset.

**The push skips the pre-push gate with `--no-verify`.** [ADR 0009](0009-the-local-gate-mirrors-ci-on-every-push.md) says nobody
does; this is its one exception. The gate refuses the `squad-state` branch name, and builds and tests code a state-only push doesn't
touch. The script stands in for it: `hooks_problem`, the scans above, and the leased, atomic push of the commit it scanned.

### The cutover (`scripts/squad-state-cutover.mjs`)

It runs once, by hand, from the main checkout on `main`, after River approves both PRs and the freeze is on. It:

- refuses unless `hooksProblem` is clean, the tree is clean outside the state files, and no `squad-state` exists here or on origin;
- pre-scans the state files with the sync script's patterns, in a UTF-8 locale, and its byte home scan, in the C locale;
- resolves the CLI, then checks its package directory: the version from `package.json` and from `node <entry> --version`, the hashes
  of three files (`migrate-backend.js`, `install-hooks.js` and the SDK's `state-backend.js`), and that the SDK resolves from
  `migrate-backend.js`'s own directory, as Node resolves it. The pin covers those three files: the rest of the two packages loads
  unhashed, and the three are hashed again once it has (A3). #338 extends the pin to every file the cutover loads, and merges
  before the cutover runs;
- backs the state files up to a mode-700 temporary directory, and refuses if any differs from what the pre-scan read;
- calls two of Squad's functions, `ensureOrphanBranch` and then `liftInitMutableStateOntoOrphan`, and nothing else of Squad's:
  not the migrate command, and not the hook installer, so the lift installs no hook. It doesn't switch git's hooks off for
  the two calls; the checks after them refuse if a Squad hook, or any change under `.github`, appeared;
- checks the result: the files returned, each file's content against the backup, nothing else changed, `hooksProblem` again,
  `squad-state-sync.sh --scan-only` on the new commit, and, last, no state file written again after the lift. A failure in
  either of Squad's calls or in any check names each state file in the working tree whose content isn't the backup's, to
  copy aside, then prints the commands that undo the lift, with the branch's current commit (and no `update-ref` when no
  branch was made). A refusal before those calls has changed nothing, and prints none;
- restores the tracked state files, and moves any inbox entry the lift didn't take into the backup, naming each. A restore
  that fails stops the run with the branch's commit, the backup and the command to run again; the lift stays.

**It resolves the CLI more strictly than the plugin, on purpose (A6).** It refuses when `SQUAD_CLI`, `NODE_OPTIONS` or `NODE_PATH` is
set, or the project has its own `node_modules` copy. Otherwise it takes the first executable `squad` on PATH that isn't the plugin's
own `bin/squad`, and follows a symlink, or a pnpm shim's `# cmd-shim-target=` line, whose every `exec` line must run that same file
(A7). It has no fallthrough to a later PATH entry when the version is too old, and it doesn't read `~/.squad/cli.json`. Any CLI the
plugin could pick that this resolution wouldn't makes the cutover refuse. It never picks another one. Don't "fix" this toward the
plugin's order.

### The cloud exemption trusts its environment (A8)

`scripts/check-git-hooks.sh` stays quiet when `CLAUDE_CODE_REMOTE` is `true` or `GITHUB_ACTIONS` is set, because hooks are meant to
be off there. Q-F accepts that, and the flip PR's tripwire drops only its directory-mismatch line in the same environments. Whoever
starts the session sets both variables, so the exemption isn't a boundary against the user. It assumes the person running the session
isn't trying to get around their own checks. A Squad marker still makes the tripwire halt there.

## The cutover runbook

1. Prerequisites:
   - the guards PR has merged (#299, the other prerequisite, already has);
   - #338 (the pin covers every Squad package file the cutover loads) and #388 (the cutover's restore keeps a state file
     written late) have merged;
   - the zoe and river history lines are cleaned;
   - in the main checkout, `hooks_problem` is clean and `check-git-hooks.sh` is quiet;
   - the freeze is on.
2. Run `node scripts/squad-state-cutover.mjs` from the main checkout, on `main`.
3. Merge the flip PR, once #337 (the guards hardened before the flip) has merged, then `git pull` in the main checkout.
4. Start a session. The tripwire is quiet, and `squad_state_health` reports `orphan`, matching `config.json`.
5. The first publish: `scripts/squad-state-sync.sh`, then record its summary with `squad_decide`.
6. If it refuses, the bad value is already in a commit. While nothing has been pushed, and during the freeze:
   - fix the file with `squad_state_write`;
   - rebuild the branch as one commit with no parent, under the GitHub noreply identity, since the sync refuses any other
     address: set `GIT_AUTHOR_NAME`, `GIT_AUTHOR_EMAIL`, `GIT_COMMITTER_NAME` and `GIT_COMMITTER_EMAIL` to it, then run
     `git commit-tree <fixed tree> -m 'squad-state: initial import'`;
   - swap it in with `git update-ref refs/heads/squad-state <new> <old>`, which compares and swaps;
   - run step 5 again.
7. Lift the freeze.

## Consequences

- Until the flip PR merges, nothing changes in how sessions read or write state. Two guards act already, under `local`: the
  SessionStart check warns in a clone whose hooks are off, and while a Squad sync hook could run, `pre-commit` and `pre-push`
  refuse and the four post-hooks warn.
- A new Squad release means new pins: the cutover refuses any CLI other than 2.0.0 with the three reviewed hashes. The pins matter
  only for the one cutover, which runs before any upgrade.
- **What's left:** a person working in a fresh clone outside Claude Code, who ignores `check-git-hooks.sh` and runs one of Squad's
  hook installers (`squad upgrade`, `squad init --state-backend`), gets Squad's live `pre-push`. The flip PR's PROCESS.md section
  forbids those installers. And a personal-data shape that none of the four patterns covers can still be published.
  The token and secret patterns are a regex scan, and a regex scan is not complete. Four shapes match as they stand: the known
  token prefixes, signed web tokens, `Bearer` followed by white space and 20 or more characters, and `Basic` followed by white
  space and 16 or more. The 20 are one unbroken run of ASCII letters and digits, `.`, `_`, `~`, `+`, `/` or `-`, and the 16 one
  unbroken run of ASCII letters and digits, `+` or `/`; each run starts straight after the white space. Two more
  need `:` or `=` and a value of 8 or more characters after them: a list of secret names, in any case, and any name ending in
  upper-case `_TOKEN` or `_SECRET`. The separator comes straight after the name, with at most one quote and then white space
  between them. The scan reads a line at a time, so the name, the separator and the value must be on one
  line. The 8 are one unbroken run of characters that aren't white space, and the run starts straight after the separator and
  any white space that follows it. A value's opening quote is the run's first character, so a value's
  quotes and a punctuation mark straight after it count: `password: "123456"` and `password=1234567;` are refused, and
  `password: "12345"` and `password=1234567` are clean. White space ends the run, and nothing after it is counted: a first word
  of 8 characters is refused whatever follows it, and a first word of 7 is clean however long the rest of the line is.
  Known limits: a secret under a name with another suffix; a name ending in `_token` or
  `_secret` in lower or mixed case that isn't on the list; a name that isn't on the list at all, such as a bare `secret`, a
  bare `token` or `passphrase`; a separator other than `:` or `=`; anything else between a name and its separator, such as
  Markdown emphasis or a backtick round the name, a word or a bracket after it, or a second quote; a value shorter than its floor
  (8 after a name, 16 after `Basic`, 20 after `Bearer`); a value with white space in its first 8 characters, such as a
  passphrase of short words, or a short word before the value, as in the state files' own `**Label:** value` form, where the
  emphasis that closes after the colon is that word; a `Bearer` or `Basic` value with a quote, white space, a letter outside
  ASCII or any other character outside its run's set in its first 20 or 16; a value on the line after its name, or after
  `Bearer` or `Basic`;
  escaped JSON; and encrypted or unsigned web tokens. One more limit is a byte that isn't valid UTF-8 where a pattern needs a
  character, as in `password=`, the byte, then the value. In the scans' UTF-8 locale such a byte matches nothing, so the
  secret, token and address patterns can't match across it, and only the home pattern has a second scan. In the other
  direction, the scan can refuse ordinary prose: a line that looks like `keyword: value`; the word `basic` followed by
  white space and 16 or more ASCII letters and digits, `+` or `/` (`Basic Authentication/Authorization`, for one); or the word
  `bearer` followed by white space and 20 or more ASCII letters and digits, `.`, `_`, `~`, `+`, `/` or `-`
  (`Bearer Authentication/Authorization`). A refusal is the safe
  side. The scan reads every commit in the range it pushes, not only the tip, so a refusal clears only once no commit in that
  range holds the text: reword the line and rewrite those commits (amend, squash or rebase), then publish.
  The address check reads the author and committer addresses, not their names. A worktree on a branch cut before the guards
  runs that branch's own hooks, which have no Squad check, until it merges `main`, since `core.hooksPath` is the relative
  `.github/hooks`. Until #388 merges, a state file written between the lift and the cutover's restore is named, not kept:
  the restore puts the tracked copy back over it.
- Each guard has tests that fail first, and mutants of each S4 claim (M-local-copy, M-plugin-skip, M-scan-rc, M-nul-rc,
  M-version-run, M-verify, M-missing-obj, M-blobcount, M-id-anchor and M-subbranch) are killed by named cases. The three suites run
  in CI's Squad state tests job, and `.github/ci/tests/squad-hooks.test.sh`, the tracked hooks' suite, in Hook tests.
