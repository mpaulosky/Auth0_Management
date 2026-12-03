# 0018. The held-file classifier exists once, in C#, and both workflows call it

- **Status:** Accepted
- **Date:** 2026-12-03

## Context

Some changed files hold a PR for a person, because nobody reads them: a file Copilot code review excludes, a binary that isn't inert
media, a submodule bump, a symlink and a Git LFS pointer. A rename or copy is judged as its old path's deletion and its new path's addition.
Two copies of that rule exist, in two languages, reading two different inputs:

- **claude-review.yml's Python,** `held()` and the code around it in "Write the PR's diff". It reads the bytes of
  `git --attr-source=BASE -c core.quotePath=true diff --no-color --no-ext-diff --no-textconv --no-renames BASE...HEAD`.
  PR #237 (#7 part C2, merged as ebf5ac5) ported it to `Held` in `.github/scripts/claude_review_steps.cs` and holds the port to C1's
  recordings of the Python byte for byte (Q31 a). Part E removes the Python heredoc and leaves the C#.
- **pr-automerge.yml's JavaScript,** `heldReason`, `pathReason`, `heldFiles`, `wholePatch`, `pyStrip`, `pyRegex` and `blankBefore`,
  added by PR #223 (#217, merged as 36bf575) under Q79 a. When Copilot's review stands in for Claude's, no Claude run classifies the
  files, so pr-automerge does it itself. It reads GitHub's API, not git: `pulls.listFiles` patches, the head's tree and, for a renamed
  or copied file that its path and mode don't settle, its blob, read whole up to `WHOLE_BLOB_MAX_BYTES` (1 MiB). A moved file over that
  isn't read and holds the PR.

Copilot's rounds 3 and 4 on #223 found difference after difference between the two copies: Unicode whitespace in `strip()`, Python's
`\w` and `\d`, a renamed LFS pointer whose patch omits its unchanged lines, a binary emptied in place, a pointer line at a high line
number, and the changes GitHub lists with no patch. Several let a PR merge that Claude's path would have held, against Q79 a. Each
fix brought the JavaScript closer to the Python, but the next round found another axis. Round 5 (River's REJECT at 1614ae8) was about
cost, not answers: the blank-line check was quadratic and a large blob was decoded in memory several times, which the 1 MiB cap and an
O(1) `blankBefore` closed. Two causes keep producing them:

1. **The inputs differ.** An API patch isn't `git diff --no-renames`: it shows a rename's changed hunks only, omits a binary's
   `Binary files` line, and has none at all for some changes. The JavaScript rebuilds the git view from the API, and each rebuilt case is
   a place to differ.
2. **The languages differ.** JavaScript's string and regex semantics aren't Python's. `pyStrip` and `pyRegex` reimplement some of
   Python's, one finding at a time. The C# has the same problem against the Python, and Q83 c records that it is closed on the runner:
   .NET 11 and Python 3.14.4 share Unicode 16.0, with 0 code points differing on the questions the code asks.

The JavaScript copy also costs script size. actions/github-script passes its `script:` input to node as the environment variable
`INPUT_SCRIPT`, and Linux limits one environment string to `MAX_ARG_STRLEN`, 131,072 bytes. #223 grew merge-when-ready's script from
120,408 to 153,547 bytes, so every PR Auto-Merge job failed with "Argument list too long" (#260, run 47012116261). The hotfix, PR #261
(open), cuts the script's comments to fit under `MAX_ARG_STRLEN` with an 8 KiB margin, and adds a guard test that fails any step's
environment string past the limit (`Workflow_NoStepsEnvironmentString_IsPastMaxArgStrlen`). No code line changes, so the classifier's
JavaScript stays in it.

The owner chose Q86 a on 2026-12-03: the classifier exists once, in C#, and both workflows call it.

## Decision

### Where the one implementation lives

- **In `.github/scripts/claude_review_steps.cs`, as `Held` from #237,** with the code it needs (`FilesIn`, `PathOf`, `CopilotExcludes`
  and the lists and patterns). Nothing is copied out of it. The file stays one file that includes nothing and uses the base class library
  only, so the existing "Build the base's review steps" recipe builds it unchanged.
- **The git command is in the C# too.** The step runs that `git diff` itself, with the arguments in one constant in the C#.
  claude-review.yml's diff step then gets its diff from the same constant, so both workflows classify the same bytes. The diff step's output
  doesn't change (Q31 a), so its recordings still pin it.
- **A new step, `held BASE HEAD`,** runs that diff in the current directory's repository and classifies every changed file with `Held`.
  It prints one line per held file, `reason<TAB>path`, in diff order, with the path as `PathOf` prints it (escaped, one line). Exit 0
  means every file was classified, and no line means none is held. Any other exit is a failure. It writes no file and reads no
  environment variable it doesn't name. `has held` answers as for the other steps.
- **The diff step and `held` call one function** for the list of held files, so INDEX's "held" list and `held`'s output can't drift.
- **`held` starts git with `Script.Start`,** as the diff step does since #237, so the git it runs comes from an absolute `PATH` folder,
  never from the current directory or the program's.
- **`Held`'s blank-line check becomes linear.** The ported `BlankBefore` loops over the line numbers below each version line, so a
  patch with many blank lines and many version lines costs their product: the cost River rejected in the JavaScript at 1614ae8. H1
  ports #223's form (count the leading blank lines once, then compare each version line's number with that count). The answers don't
  change, so every recording still passes.
- **No size cap.** `held` reads what `git diff` prints, with no counterpart to the JavaScript's 1 MiB blob cap. As Q89 c sets for the
  diff step's reads, the step's timeout bounds the cost, and a timeout makes the PR wait. The owner revisits the no-cap rule at #7
  part E, when the Python goes and Q31 a's byte-for-byte parity no longer binds the C# (decision 619288de,
  [#7's comment](https://github.com/mpaulosky/Auth0_Management/issues/7#issuecomment-7364307683), #250).

### How pr-automerge.yml runs base-built C# safely

pr-automerge.yml runs main's copy of itself on every trigger and checks out no PR code. That stays true:

- **Each job that can classify** (merge-when-ready, judge-pr-event and disarm-auto-merge: each reaches `autoMergeHold` or the Copilot
  path of `mergeIfReady`) gets two steps before its github-script step: "Setup .NET" from main's `global.json`, and "Build main's review
  steps". The build step is claude-review.yml's recipe with `github.sha` for `BASE_SHA`. On every trigger this job takes, that commit is
  main's tip, never a PR's. It runs `git show` on a sparse, `persist-credentials: false` checkout of that commit, builds in its own folder
  under `RUNNER_TEMP`, and has no secret in its environment.
- **The PR's commits are fetched, never checked out.** For each PR it classifies, the script fetches the PR's base and `refs/pull/N/head`
  into one bare repository under `RUNNER_TEMP`, reused across a sweep. The fetch has no depth limit, so `BASE...HEAD` finds its
  merge base; a merge base that can't be found is a failed step, and the PR waits. The repository is public, so the fetch needs no
  token. git runs with
  `GIT_CONFIG_NOSYSTEM=1`, `GIT_CONFIG_GLOBAL=/dev/null` and hooks off, as the test isolation in #2 does.
- **The script runs the dll with an allowlisted environment.** github-script's process holds `INPUT_GITHUB-TOKEN` and, in
  merge-when-ready, `PAT_TOKEN`. The child gets an explicit environment (`PATH`, `HOME` set to a temp folder, the `DOTNET_*` opt-outs and
  the git isolation above), never `process.env`. It gets a timeout, and its `HEAD` is the SHA the merge is pinned to. merge-when-ready
  has `timeout-minutes: 15` since #223's round 5, so its build steps get their own `timeout-minutes` and the child's timeout leaves
  the sweep room for its other PRs.
- **It fails closed (Q79 a).** No dll, a failed build, a failed fetch, a timeout, any exit but 0, or a line that isn't `reason<TAB>path`:
  the PR waits with "its changed files can't all be classified", as the API path does today. The build steps are `continue-on-error`,
  as claude-review.yml's are, so a failed build leaves the job's other work (turning auto-merge off, sweeping) running, and every PR
  that needs a classification waits. No PR merges on a classifier that didn't run.
- **No fallback to the JavaScript.** Once a PR switches pr-automerge to the step, main's build has `held`, because the step merged
  first (see the order below). A missing `held` is a failure, not a reason to classify another way.

### How the port is proved against today's Python

PR #237 already proves `Held` against C1's 41 recording files (46 runs) of the unchanged Python and the live Python (`RunAlike`). That is
Q31 a for every input C1 thought of. The cases Copilot found on #223 weren't among them, so:

- **New recordings come first, from the unchanged Python,** at the base of the PR that adds `held`, as C1's did. They go in
  `tests/Workflows.Tests/ClaudeReview/Recorded/diff/`, one file per case class, each with a match and a near miss:
  - Unicode whitespace around pointer lines: each Python space that JavaScript's `trim()` treats differently (U+001C to U+001F, U+0085,
    U+FEFF), and U+2028 inside a line;
  - `\w` and `\d` in `ext-N-name` and `size N`: a combining mark, a non-ASCII decimal digit and a non-decimal number;
  - a pointer renamed or copied with and without an edit, and one moved into and out of an excluded path or a data path;
  - a binary emptied in place, renamed to empty or changed in mode to empty, and a new empty file;
  - a renamed or copied file over 1 MiB, one pointer-shaped (blank lines, then pointer lines) and one not, where the JavaScript holds
    both unread;
  - a pointer's `version` line at line 1, after blank lines, after a non-blank line, and at a high line number, and many version
    lines after many blank lines (the cost case, whose cost a test also bounds: by a count of operations or by how it scales, not by wall-clock time);
  - the changes the API lists with no patch: a pure rename, a mode-only change, a diff too large to show, and a binary;
  - a submodule and a symlink at an excluded path, and deleting each held class.
- **`held` is held to the diff step,** not to a recording of its own. For every recording under `Recorded/diff/`, C1's and the new ones,
  a test runs `held` on the recorded repository and compares its lines with the "held" list in the recorded INDEX. A mutant in `Held` or
  in the git constant then fails the diff recordings and the `held` test together.
- **The JavaScript isn't an oracle.** Where it and the Python differ, the Python's recording is the answer, as Q31 a sets. Q32 a applies
  to inputs outside git's output format.
- **The recordings outlive the Python.** After part E removes the heredoc, they keep pinning the C#, as C1's do.

### The order of work

1. **#237 (#7 part C2) merges.** Done: merged as ebf5ac5. Main's build has `Held`, the diff step and `Script.Start`.
2. **#223 merges with its JavaScript copy,** as a stopgap. Done: merged as 36bf575, after #237 (ebf5ac5 is an ancestor of 36bf575).
   Until step 5, Q87 1 governs a review finding that the JavaScript differs from the Python, on any PR that touches it: one that lets
   a PR merge that the Python would hold (fail-open, against Q79 a) is fixed, test-first. One that only makes a PR wait, or is polish,
   is answered with a link to this ADR and H2, and resolved without a code change.
3. **H1: record the new cases and add `held`, before part E.** The new recordings need the live Python as their source, so this PR has
   to land while the heredoc is there. It moves the git command into the C#, makes `BlankBefore` linear, adds `held` and its tests, and
   changes no workflow but the diff step's use of the git constant. Part D can land before or after it. Part E waits for it.
   Q92 (owner, 2026-12-03), amending Q86 a's order, puts H1 before part E for that reason: new parity recordings, such as the moved
   file over 1 MiB and the cost case, can't be made once part E removes the Python.
4. **#7 part E** removes the heredocs as it planned, and closes #7.
5. **H2: pr-automerge.yml calls `held`.** It adds the build steps, the fetch and the call, and removes the JavaScript copy. It comes
   after part E, as Q86 a and Q92 set, and needs H1 on main. A workflow PR, so River's final row is needed (Q80 b). After it, one
   classifier remains.

### The JavaScript copy and its tests

H2 deletes `heldReason`, `pathReason`, `heldFiles`, `wholePatch`, `shownLines`, `pyStrip`, `pyRegex`, `PY_SPACE`,
`PY_CLASSES`, the copied lists and patterns, and `WHOLE_BLOB_MAX_BYTES`. It keeps `filesOf` and the tree reads the
review-coverage code uses. It also keeps `changedFiles` and `MAX_LISTED_FILES`: `riverHolds`, added by #223, calls `changedFiles` to
learn whether a PR changes `.github/workflows/` or `.github/ci/` and so needs River's Final row (Q80 b; pr-automerge.yml:2137 and
:2148 at 9fe393b). It reads each file's `previous_filename` too, so a renamed workflow counts. That gate isn't classification, and
H2 doesn't move it. In `pr-automerge.test.mjs`:

- **Deleted:** the classification tests (each held class, Unicode, renames, emptied files, line numbers, the blob cap and the blob
  reads `pathReason` skips) and the tests that keep the
  JavaScript's lists and patterns equal to claude-review.yml's. Their cases move to the C# as recordings (step 3) where they aren't already
  there.
- **Kept, with the step stubbed:** every test of what a held result does (a Copilot-only PR with a held file waits, an exhausted loop
  waits, the notice text) and every fail-closed path. Stubs return held lines, none, a non-zero exit, a timeout and malformed output, and one has no dll at all, which
  must wait, never read as "none held".
- **Added:** the step gets `BASE` and the pinned head SHA. Its environment holds neither token and nothing outside the allowlist.
  Each job that classifies has the build steps, and none of those steps has a secret. `PrAutomergeJobsTests` pins the steps and
  permissions.

## Rejected alternatives

- **Keep both copies under an exhaustive parity test (Q86 b).** A parity test pins only the cases someone lists. Rounds 3 and 4 found
  new axes no list had, each in a copy that had passed its parity tests. The copies read different inputs, so they can't agree by
  construction, and every case the API shows differently needs a rebuilt git view in JavaScript. After part E, the Python is gone, and the
  JavaScript would need its own parity with the C#: a third language for one rule.
- **Wait (Q86 c).** #223 would gate merges on a copy known to differ from Claude's, and some differences fail open. Each later review
  round would keep finding more, at a Copilot round and a fix each.
- **Have claude-review.yml publish the held list for pr-automerge to read.** claude-review.yml runs on `pull_request`, so a PR that edits
  it runs its own version and could report "nothing held". Its runs on a Copilot-only PR are also the paid run Q79 a avoids. pr-automerge
  must classify with main's code itself.
- **Move the one copy to JavaScript and have claude-review.yml call node.** #7 moves claude-review.yml's steps to base-built C#, and Q83 c
  establishes that the C# and the runner's Python agree on Unicode. A JavaScript copy restarts the language gap this ADR closes.

## Consequences

- One rule, one input, one language. A change to what holds a PR is made once, in `Held`, and its recordings show the change.
- pr-automerge classifies `git diff --no-renames` with base attributes, as claude-review does. `listFiles`'s patchless changes and
  rename hunks stop mattering to classification. Its 3000-file cap still matters to `riverHolds`: `changedFiles` throws at the cap
  (pr-automerge.yml:1637 to 1642 at 9fe393b), and the caller fails closed, so a PR with 3000 or more listed files waits for River's
  gate. The tree and blob API calls go, and a sweep uses fewer REST calls.
- Every run of the three jobs sets up .NET and builds the dll, about a minute, including the 15-minute sweeps. The runners are free for
  this public repository. A failed setup or build makes every Copilot-only PR wait. It can't make one merge.
- merge-when-ready, which holds the PAT, gains `actions/setup-dotnet`, a sparse checkout of main and a child process. The setup action is
  pinned by SHA, as in claude-review.yml. The child never sees the tokens, a test pins that, and it runs only main's code.
- **What a PR author controls:** the commits fetched (paths with any bytes, contents, modes, submodule entries, symlink targets, a
  `.gitattributes`), their size, and when they push. The author doesn't control the code, its SDK or the git arguments, all main's.
  Attributes come from the base, and `--no-textconv` and `--no-ext-diff` keep any driver from running. The author's objects are never
  checked out, so no filter or hook runs. A large history or diff costs time against the step's timeout and waits; it doesn't merge. A
  push after the classification changes the head, and the merge is pinned to the classified SHA, so it fails rather than merging unseen
  files. A PR that weakens `Held` is judged by main's `Held`, and as a change under `.github/` it needs River's final row.
- **Interim risk:** until H2 lands, the JavaScript copy decides Copilot-only PRs. Step 2's rule fixes the fail-open differences found
  in that time. Those not found are the residual risk. It ends when H2 merges.
- R13 (Q83 c), the C# and the runner's python3 drifting apart in Unicode version, doesn't reach pr-automerge, which runs no Python. It
  stays a risk to the test oracle only, until part E removes the Python, as #237 records.
- **Script size:** H2 takes the classifier's JavaScript out of merge-when-ready's github-script `script:`, so it no longer counts
  against `MAX_ARG_STRLEN` in `INPUT_SCRIPT`. That removes the pressure #261 (open) leaves at its 8 KiB margin, and #261's guard test
  still fails a PR that grows the rest of the script past the limit.
