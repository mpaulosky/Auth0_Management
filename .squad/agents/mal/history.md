# Mal — History

## Core Context

- **Role:** Lead / Architect
- **Joined:** 2026-11-28

## Learnings

<!-- Append new learnings below -->

- 2026-11-28: Integration review. Repo is a Blazor-Server template derivative with repo-ci-baseline only half applied (workflows present, hooks/scripts/.github/ci missing). Fresh-checkout build fails: pnpm-workspace.yaml lacks `packages: [src/UI]` (pnpm 12 also needs `allowBuilds` for @parcel/watcher). Targets net10.0/C# 14 under SDK 11. CONTEXT.md missing breaks an architecture test; 2 E2E HomeDiagnostics tests time out on networkidle. Baseline apply.sh refuses while Squad is installed. Plan: docs/plans/2026-11-28-auth0-management-integration-plan.md.
- 2026-11-28: F1 review. pnpm 12 defaults verifyDepsBeforeRun to auto-install, so `pnpm exec tailwindcss` in the UI build silently rewrites a stale pnpm-lock.yaml before Architecture.Tests read it. Lockfile tests run under `dotnet test` (which builds) therefore can't fail. Mutation-test lockfile pins from a clean tree, and check `git diff` after the run.
- 2026-11-28: F1 re-review. With `verifyDepsBeforeRun: error` a stale lockfile fails the build as MSB3073 only (dotnet test's logger hides the ERR_PNPM_VERIFY_DEPS_BEFORE_RUN text), so check lockfile mutations by running `pnpm exec` directly, and confirm `git diff` is empty after the build.
- 2026-11-28: Phase 3 docs. Code and tests still cite the Blazor-Server template's ADR numbers (ADR-0001 shared kernel, 0002 sandcastle, 0005 feature slices, 0006 ServiceDefaults, 0007 UI.Security), so grep for `ADR` before you number new ADRs. I put the feature-slice/D7 record at 0005 so UiTests' ADR-0005 references stay true. The Release term the test pins says "Generated App", so CONTEXT.md has to define that term.
- 2026-11-28: Phase 5 review. zizmor dangerous-triggers stays high for a guarded pull_request_target, so the heartbeat must move to pull_request plus a fork-skip if:. squad upgrade (CLI 2.0.0) overwrites every .github/workflows/squad-*.yml except a customized squad-ci.yml, while CLAUDE.md is an upsertBlock and keeps text outside the markers. The phase-2 gate runs zizmor on the whole repo whenever any workflow file changes, so an upgrade revert is caught before push. Run online zizmor with SSL_CERT_DIR=/etc/ssl/certs here, or it crashes on the dev-certs CA path.
- 2026-11-28: Phase 3 ADR renumber. Template-cited ADRs (0001, 0002, 0005, 0006, 0007) are recorded retroactively from what the code enforces, and new decisions fill the free numbers; AdrLinkTests now fails on any docs/adr/NNNN-*.md link or src/tests ADR number without a record, so check it before renaming an ADR.
- 2026-11-28: F5 review. The HomeDiagnostics networkidle timeout is Debug-only (Release passes 16/16 at base), because of the SDK's BlazorWeb Hot Reload initializer fetching /_framework/dotnet-browser-tools/hot-reload-settings.json. Check any change to the wait in both configurations, and use a load-plus-200 ms `console.error` injected in App.razor to measure the window: networkidle catches it, load plus window.Blazor does not. A Playwright route fulfilling that settings path with {"hotReload":false} keeps networkidle and makes Debug green.
- 2026-11-28: F5 re-review. A Playwright stub of an SDK-only dev endpoint fails closed: if the path or shape drifts, Debug NetworkIdle times out again and the gate goes red, so pinning it is optional. Disable a route by pointing its pattern at a non-matching path, not with `if (false)`, which trips CS0162 under -warnaserror.

### 2026-11-28: APPROVE squad-label-enforce (63bce82, phase 5)
- When reviewing a hardened copy of a Squad template, diff it against `.squad/templates/workflows/` with trailing whitespace stripped. Only the header, the permissions and the dropped checkout should differ, so behaviour drift shows up immediately.
- A "pin to the SHA this branch uses" requirement means the SHA the branch already inherited. Phase 5 only normalized the pin comments. f28e40c is the current `v7` tag (checked with gh api). sync-squad-labels was on v9 from the start, so unifying versions is separate work.
- `squad upgrade` overwriting hardened workflows was already accepted in the recorded durability note: the CI zizmor job is the regression check. That is not a blocker for an individual workflow commit.

- 2026-11-28: Phase 3 docs update for the self-contained decisions (ADR 0014, ADR 0012/0009 amended, CONTEXT hook terms, README Releases markers, plan revised). Phase 2's config-pins.test.sh fails if any tracked file outside .squad/ and .claude/ contains the literal text `gate.sh` or `gate-checks` (git grep -F), so docs, ADRs and the plan must say "the Template's gate script" instead. Check phase 2's `unnamed` assertions before naming a removed file in any tracked doc.

- 2026-11-28 learning (review of chore/port-script-tests): when a branch is cut from a mid-phase base, check its new files against the *current* head of the parent phase branch's pins, not just its own base. config-pins.test.sh on chore/standardize-baseline (ef329a9) fails on any tracked "gate.sh", and the port added `[InlineData("scripts/gate.sh", false)]` (data, not a dependency), which would break it on rebase. Also, when tests are trimmed because "the .py is gone", check each dropped assertion's real source: PostClaudeReview redaction cross-checks against claude-review.yml's answer heredoc never read the .py and their premise still holds. Verify parity counts with `find -mindepth/-maxdepth`, not `ls -a`: 384 per-script cases + 2 x 9 dot entries = 402.

- 2026-11-28 learning (re-review of chore/port-script-tests at 996385c, APPROVE): the quickest way to check a restored port is to normalise test names with sed and diff against the Factory source. The only lines left should be the intended removals (the "script" source and its rows). The +3 count (1424 to 1427) matched exactly: the seed-299 Fact, the constants "workflow" row and the redact_path Fact.

### 2026-11-28: Phase 2 review (chore/standardize-baseline at a22742b)
Learning: a provenance sweep guarded only by named strings (config-pins' "Application Factory", "mpaulosky/dotfiles") misses the same class of comment that names other repos (IssueManager#260, IssueTracker#144, TicketManager#104, Blazor-Server#183). Grep for `<Repo>#<n>` and sibling repo names, not only the listed ones. Also grep for the removed feature's own vocabulary (Sandcastle's "hand-back"), not just its name. The #! shebang on post_claude_review.cs is safe for the port only because Scripts.Tests.Unit sets Features=FileBasedProgram (CS9314 otherwise, checked on SDK 11.0.100). 60-coverage can't run alone: PREPUSH_OUT is a fresh temp dir per run, so it needs 50 in the same run.

### 2026-11-28: Review of chore/port-script-tests rebase (20b17e6..8cef82b): REJECT
- Range-diff: the 8 approved commits map 1:1. Only cb33418 differs, and only in .markdownlint-cli2.jsonc context from the new base.
- f0cab97 is sound. The parity expected.tree changes match the script's output (Integration 396 pass), the gh/ inputs are untouched, and the "other" sort is ordinal.
- f5ac83a missed some outside-repo pointers. Lesson: when checking a provenance strip, grep for other repo names (TicketManager, Articles) and for file names that aren't in the repo (test_*.py), not only Factory/dotfiles.
- 8cef82b obj-copy workaround: the format gate passes, but `dotnet format` (the hook's own fix hint) rewrites the obj/ copy and never the source, and IDE edits land in obj/. Lesson: test a format workaround's fix path as well as its verify path. Seeding one real defect in a scratch clone shows the difference.
- Probe: if post_claude_review.cs drops `#!`, format verifies clean, fixes the real file, and the file-based build gives 0 warnings. The `#:` directive still makes verify print about 362 spurious lines when any real defect exists, whichever option is used.

### 2026-11-28: Re-review of the port revision (f5ac83a..ecd9b75): REJECT
- The changes are comments only, 8cef82b is dropped cleanly, and `git grep pytest` finds nothing.
- One rewording stated something false. CheckCentralPinsTests.cs:11-12 now says the Files stand-ins make os.* calls "fail". The Small and Regular stand-ins fake an lstat result instead: a file that grew, or was swapped, after the lstat. Lesson: when a comment is reworded, open the helpers it describes. A word like "patched" often hides more than one behaviour.
- I missed the "ported from" phrase "release_post.py's main() in C#" (ReleasePostTests.Command.cs:3) in round 1. Lesson: in the first pass, grep for every name of a source file that isn't in the repo, not only the one the decision quotes.
- Flake hunt: 10 unit runs, all 1427/1427. They included a run straight after a --no-incremental build, build+test, a concurrent build with 24 and 48 CPU spinners, and test runs up to 27s long. Not reproduced. The likely candidates are the tests that assert wall-clock time while running in parallel. The MTP TRX extension isn't referenced, so failures have to be named from console output.

### 2026-11-28: Re-review of bb61ca6 (Zoe; Wash locked out): APPROVE
- R1 and R2 are fixed. The change is comments only. Build, Unit 1427, Integration 396 and config-pins 37/37 pass.
- The phase 2 `#!` removal from post_claude_review.cs is Kaylee's, not Zoe's. 30-format stays red on this branch until that lands.

### 2026-11-28: Review of the timing and flake fix (bb61ca6..f924dce, Zoe): REJECT, one comment
- 9686dda: the five wall-clock tests moved with their lines unchanged. The only difference is the Stopwatch qualification.
- f924dce: the ETXTBSY analysis holds: a fork in another test inherits the open write fd until its exec. Symlinking to a checked-in 100755 shim that sources `$0.sh` is deterministic. 15 of 15 runs passed, 9 of them under load, 3 with a real concurrent build.
- aa3075e: the version is right (xunit.v3.mtp-v2 4.0.3 pins Platform 2.5.2, and TrxReport 2.5.2 needs >=2.5.2). The csproj comments wrongly say the hook and CI use it; they use xunit's --report-xunit-trx.
- My miss: in the earlier flake hunt I said TRX was "unavailable". xunit v3's own --report-xunit-trx was there all along. Lesson: before recommending a package, read how the hook and CI already invoke the tests.
- Scratch-clone tip: run a concurrent build in a different configuration (Debug) in the same worktree. It doesn't touch the Release binaries under test, and it needs no clone to clean up.

### 2026-11-28: Re-review of b6cc63d (Kaylee, TRX comment): APPROVE
- My suggested wording had "--report-trx" inside an XML comment. MSBuild can't load that (MSB4025: XML comments can't hold "--"). Lesson: when suggesting text for an MSBuild or XML comment, write option names without their dashes.

### 2026-11-29: Phase 2 re-review APPROVE at 803a336 (Kaylee's revision)
Learning: to check a new text-pin test, plant a file that violates it in a throwaway `git archive` + `git init` copy and confirm each pin fails. That proves the pins catch something, not just that they pass on a clean tree. Pin exemptions should name files, not folders, so the list stays reviewable.

### 2026-11-29: 78-pytest review (chore/standardize-baseline 803a336..6d08683): APPROVE
- To test a pre-push gate on origin/main in a throwaway clone, point origin at a missing path first: the hook's `git fetch origin main` would otherwise overwrite the fake origin/main set with update-ref.
- "Writes nothing to the tree" needs an mtime check (find -newer the venv's pyvenv.cfg). Old ignored __pycache__/.pytest_cache folders from earlier hand runs look like leaks in `git status --ignored`.
- An interactive shell can define rm as a function (here it moves files to the trash). Use `command rm` for cleanup that has to actually delete. Steps run in non-interactive bash, so they are unaffected.
- Known edge, filed as advisory only: after a python3 minor upgrade the venv's bin/python still resolves, so the stamp check passes and pytest fails instead of rebuilding. The fix is `rm -rf .venv-tests`. The rule "rebuild only on a hash mismatch" makes this by design.

### 2026-11-29: port rebase f31dab5 APPROVE; 78-pytest follow-ups 6d08683..c810929 APPROVE
- Port: `git range-diff` shows all 17 commits as `=`. f31dab5 only rewords two comments. The tests/Directory.Build.props comment is right because it describes the fixture (Props(tmp/tests)), not this repo's root props. config-pins passed 47/47, and the full hook stopped only at 50 on ReleaseDomainTermTests.
- To account for a test-count jump across a red commit, extract the red commit with `git archive <sha> .github | tar -x` into a mktemp folder, git init it, and run the suite there. `git worktree add` would change the repo's worktree list. At a35f98f the suite gave 229 passed and 16 failed, so the totals match (245). 11 of the new checks were already green at red.
- To fake a python3 identity change live, rewrite the stamp's `python` line in the git-ignored venv. No shim script is needed. Also drop a leftover file in the venv to prove the rebuild deletes it first.

### 2026-11-29: chore/integration-plan at 5700605 (author)
- The plan branch comes off main, which has no `.github/hooks`, config-pins or step 70. To check it the way it will be checked after merging, I merged the plan onto a throwaway clone of the full stack (phase 2 c810929, port e9e7e24, phase 3 feb6773, phase 4 87196c0, phase 5 63bce82, the same tips as tmp/stack-check b809db3). There I ran config-pins, `PREPUSH_ONLY=70`, AdrLinkTests and the full hook.
- The stack fails 4 config-pins today without the plan: phase 3's ADRs 0002, 0012, 0013, 0014 and docs/adr/README.md trip the Sandcastle, check_owned_files, re-Apply and .sandcastle/ pins. Whoever integrates phases 2 and 3 has to reword those or exempt them.
- In the plan I reworded every pinned name that isn't a decision's subject. Only D4's row still names Sandcastle and `.sandcastle/`. It needs the same exemption the ADRs need: one entry for one file, on those two pins only.
- AdrLinkTests' MarkdownFiles_RelativeAdrLinks test scans docs/plans. I mutated the plan's `../adr/0014` link and the test failed, so the links are checked once phase 3 is present.
- markdownlint-cli2 takes `--config <path>`, so another branch's config can lint a file without copying the config over.

### 2026-11-29: Review of phase 2 c810929..82b5c9d: APPROVE (decision 60dfa7db)
- At 1b3bcee, config-pins uses four named arrays of exempt files, one per pin, and each array holds exactly the files that hit its pin. EXEMPTION_CASES checks on scratch repos that each pin still fails on other docs files and on files only another pin exempts. Phase 2 ran 91/0.
- still_named skips untracked entries, and that's sound: an untracked path can't exempt a tracked file. A typo in a docs entry is still caught, because EXEMPTION_CASES repeats the paths.
- 82b5c9d removes the personal email. The only branch that still has it is chore/port-script-tests, which predates the fix and gets it on rebase.
- Advisories: the parity entries are folders, not files; dead entries are skipped silently; nothing pins the email domain against coming back.
- Method: run mutations in a mktemp clone, and delete it with `command rm -rf`, because rm is an alias that tries to trash and fails under /tmp.

### 2026-11-29: Phase 2 82b5c9d..0dcf6b1 review: REJECT (decision c65e5bf3)
- Git pathspec exclusions written as `:!path` are globs. An entry with `?` in it also exempts any file whose name differs in that one character.
- The fix is `:(exclude,literal)path`, and `:(literal)` for ls-files and grep.
- GIT_LITERAL_PATHSPECS=1 is not a fix: it also turns off pathspec magic, so `:!` excludes nothing.
- I verified this in a mktemp repo before judging. The docs commit 0f23018 was fine.

### 2026-11-29: Re-review of phase 2 0dcf6b1..5511a50 (Zoe, lockout phase2-pathspec-literal): APPROVE (decision 152b9d6d)
- All three required changes are made, the red-first test is confirmed, and config-pins runs 123/0.
- I mutated a clone with a stale listed file plus a sibling that names the word. Both the pin and still_named now catch it.
- Lesson: when unquoted bash expansion hits a glob in the test's case list, it can only add failures, never hide one. That made it an advisory, not a blocker.

### 2026-11-29: Integration plan squashed to 93968dd (Q7 B)
- 12.1 refreshed to the rewritten tips: phase 2 d308918, port 91a723a. Old-to-new map used: 6d08683→eb29894, and the rest per the coordinator's map.
- Checks: `-G'/home/'` empty, username 0, stacked config-pins 123/0, markdownlint 0, AdrLinkTests 11/11.
- Lesson: when editing table rows by prefix, match on the full cell sequence. A "| 2 | `chore/standardize-baseline`" prefix also matched the phase table in section 11, so I reverted and redid the edit.

### 2026-11-29: #13 Claude Review fixes review (77868ed..42ea885): APPROVE
- Parity mutation runs: edit the script source in a /tmp clone, run `dotnet test --project tests/Scripts.Tests.Integration` (about 14s), grep for `<suite>/<case>:` to get the failing case names, then `git checkout -- .`.
- When testing a "broken setup script" mutant, don't append after an `exec` line, because it never runs. Replace the script body instead.
- Windows-hostile parity paths are now checked in under plain names and renamed at run time by setup.sh plus expected.setup.sh. The recorded stdout and out files keep the original names, so they're what proves parity.
- Claude Review's "fixture lacks X" findings can be false. Check `git ls-files` and read the file before accepting one.

### 2026-11-29: #15 plan-status-2 lockout fix (successor to Wash)
- Changed "phase 6a" to "phase 6" in the #20 sentence of the integration plan (line 504). Phase 6 bumps net11.0 and Aspire 17 together, per ADR 0004. Phase 6a only migrates off the deprecated APIs (D12). Tip 0209260 on main 08faff3.
- Learning: main can move while the 7-minute pre-push hook runs (#18 merged mid-run). The push-time hook then refuses with "behind origin/main", so fetch, rebase and rerun the hook before pushing. A --force-with-lease pinned to the original SHA still holds across a second rebase.
- Status prose that names open PRs ("#18 and #19") goes stale with every merge. Pin it with "as of main at <sha>", as the plan already does.

### 2026-11-29: PR #26 (CodeQL on every PR) design review: APPROVE
- main-rules (28320511) code_scanning: tool CodeQL, alerts errors, security high_or_higher. A path filter on CodeQL's pull_request trigger blocks docs-only PRs. The Template avoids this by not requiring CodeQL; this repo keeps the rule (Q20 A, under ADR 0014).
- codeql-analysis.yml's Detect sources step uses `git ls-files` over the whole repo, so the analysis runs on a docs-only PR. A diff-based skip would quietly bring the block back.
- docs/PROCESS.md's required-checks line doesn't mention the code_scanning rule (advisory, already the case before #26).
- To run pytest in a /tmp clone, use `uvx pytest -p no:cacheprovider` (pytest isn't installed globally).

### 2026-11-29: ADR 0015 (Aspire 17 before the .NET 11 retarget), PR #27
- Wrote ADR 0015 amending 0004. ADR changes here follow 0014's pattern: a new record with an "Amends:" line, and only the old record's Status line and README row change. Draft PR #27, tip a596266, on main 9588144.
- #24 merged before the ADR PR (9588144) and without the Dependabot `Aspire.*` ignore removal, so the ADR is worded as after the fact, and the ignore and its test are still a follow-up.
- Learning: `.github/ci/tests/config-pins.test.sh` forbids naming other repos (IssueTracker, TicketManager, auth0-management-app, ...) in tracked files. Don't copy repo lists from PR bodies into docs.
- Red step for a new ADR: link the old record to the new file first. AdrLinkTests fails, then passes once the file exists. No test checks that the README index lists every ADR.

### 2026-11-29: #24 post-merge CI wiring review (9588144): REJECT
- Aspire 17 AppHost targets (Aspire.Hosting.AppHost.targets) default AspireCliInvocationMode=Path: an `aspire` on PATH (any version) is used, and the build falls back to `dnx aspire.cli@<AppHost version>` only without one. DnxPinned always uses the pinned dnx package. To check what a build selects, run `dotnet msbuild src/AppHost -t:ResolveAspireCliBundlePaths -getProperty:_AspireResolvedCliInvocationMode -getProperty:DcpDir`.
- Aspire reuses an existing ~/.aspire/bundle whatever its version (13.6.1 bundle for a 17.0.0 AppHost on this machine).
- expose-dnx.sh itself is sound: deterministic, guarded PATH handling, fails loudly, 22/22 tests passing, and clean under shellcheck and shfmt.

### 2026-11-29: PR #31 (blog posts and check-blog-posts.sh) review: APPROVE
- To prove a refactor of config-pins leaves the full run unchanged: run the old script copy (untracked, same tree) and the new one, sort the `ok/FAIL - ` lines, and diff them.
- `bash .github/ci/check-blog-posts.sh <root>` runs the tip's check against any historical tree (via git worktree), which shows whether it would have caught a past PR.
- release.yml's docs job regenerates every post main lacks and force-pushes the one blog branch, so a hand-fix on an open blog PR is overwritten by the next release run. A generator-side check is the durable fix (advisory filed).

### 2026-11-29: ADR 0015 follow-up and plan rows, PR #36
- #27 merged at the a596266 wording (399f999). The "recorded as merged" ADR wording and the plan's ADR 0015 rows went in as two commits in draft PR #36 (`chore/adr-0015-record-24-merged`), tip a59ef30 on main 117af73. The hook passed (E2E, 99.8%). Kaylee reviews.
- Learning: in this session the coordinator and the user both pushed "Update branch" merges and merged PRs while my 7-minute hook ran. Push with a lease pinned to the tip I last saw. When it's rejected, cherry-pick onto the new tip instead of forcing.
- Learning: when main is red, prepare the commits locally and wait on a watcher that checks the failing test, not on any move of main.
- Learning: a doc link to an ADR that isn't on main yet fails AdrLinkTests. Cite it as plain text until it merges, then link it.

- #36 was rejected by Kaylee at a59ef30, so I'm locked out and Wash revises. The auto-merge claims were false: `pr-automerge.yml` merges any ready same-repo PR, so "the user arms any other PR by hand" and ADR 0015's "never auto-merged" don't hold until #35 merges. Learning: check a claim about how something gets merged against every workflow that can merge, not only the one named (here dependabot-auto-merge.yml). A verified fact from the coordinator still needs that check.

### 2026-11-29: #40 test revision (successor to Kaylee after Simon's REJECT)
- `AppHostCsproj_AspireCliInvocationMode_IsDnxPinned` now reads the csproj as XML: exactly one element, no Condition on it or any ancestor, and DnxPinned as the value. Removed the unused regex. M5, the M5 replacement variants and M6 survived the old test and fail the new one. Tip c8d2739, rebased onto main 450a786, draft.
- Learning: the pre-push hook refuses a detached HEAD (branch name ''). When another worktree holds the PR branch, make a local branch with an allowed name and push `HEAD:refs/heads/<pr-branch>`. A real push checks the remote ref.
- Learning: a structural rule on MSBuild files should parse XML. A regex can't see Conditions, so a check written as a regex can pass a file that turns the setting off.

- 2026-11-29 PR #39 (#21) APPROVE at c2ca1cf. Learnings:
  - Microsoft's reserved-name list is CON/PRN/AUX/NUL, COM1-9 and LPT1-9 plus the superscripts ¹²³. COM0 and LPT0 are not on it.
  - When a check needs a key list with odd characters, put it in a heredoc script file. Don't use bash -c: the rm safety check refuses a -c script it can't parse.
  - A tab-delimited harness breaks on keys that contain tabs. Use NUL or JSON instead.

- 2026-11-29 PR #38 re-review at 88f7467: REJECT.
  - My fence fix was applied exactly, but the span regex Zoe wrote treats `\`` as a span opener, so ``\`[x](missing.md)` `` hides a link that CommonMark renders.
  - I missed this on the first pass. Lesson: when reviewing a "strip code" regex, always probe backslash escapes, both outside and inside spans, against markdown-it. Don't stop at fences and `<code>`.

- 2026-11-30 PR #56 re-review at c2c866c: REJECT (f4674655). The redaction is right, but the OwnerAndName regex uses $, which in .NET matches before a final \n ("o/r\n" passes), and the PR body has stale test counts. Learnings: in .NET, anchor validation regexes with \z, not $. Here rm is aliased to a trash tool that fails on /tmp, so use /bin/rm in harness loops, or a stale folder makes parity output look appended.

- 2026-11-30 PR #56 re-review at ff76d01: APPROVE (434c7038), superseding f4674655. R1 and R2 are met, and every allowlist, \z and category mutant is killed. Learnings: EnumerateRunes maps a lone surrogate to U+FFFD without throwing, but a `[..n]` cut still counts UTF-16 units and can split a pair. JsonNode.ToJsonString writes that half as �, so nothing throws. xUnit InlineData mangles lone-surrogate strings, so probe them in a Fact.

- 2026-11-30 PR #64 re-review at 89a31f9: REJECT (35ea1f03). The locale fix is right, but SummaryAsWritten copies RenderPost's pipeline and no test pins that they match: a mutant that changes only SummaryAsWritten passes all 1559 tests. Learnings: in a UTF-8 locale, git's caseless PCRE2 folds U+017F and U+212A into [a-z]; .NET folds only U+212A. When a check copies a production pipeline, ask for one shared helper plus an equality test, not only an end-property fuzz.

- 2026-11-30 PR #56 re-review at 24c337b: APPROVE (611cd747), superseding the REJECT at ff76d01. Learnings: a line-by-line `[^`]*` strip pairs single backticks the way CommonMark does, and an unbalanced backtick leaves the rest of the line checked. It only disagrees with CommonMark on backslash-escaped backticks or backtick runs of unequal length, so check whether the output can hold those. GitHub mentions also follow punctuation, so `(^|\s)@` misses "(@x". To rebuild parity cases by hand, `dotnet build` the snake_case entry file (security_audit.cs), not the logic file, then `dotnet run --no-build --file`. Run a control with the old script to prove the diff harness can see a difference.

- 2026-11-30 PR #81 (#52 PR A) review at 0bb2b37: REJECT (1f28559d). Learnings:
  - GitHub expression contexts are case-insensitive. actionlint accepts `SECRETS.X`, and only zizmor's auditor persona flags it, so a regex check for secrets must use IgnoreCase.
  - A deployment's `ref` records the PR head branch, not GITHUB_REF. To judge whether an environment admitted a run, check whether the job ran.
  - `deployment: false` is documented now, and branch policies still apply with it.
  - The first proof that `pull_request: closed` passes a main-only environment is the merged PR's own release run, because it uses main's merged workflow file.
- 2026-11-30 PR #81 re-review at ac9556c (Wash's revision): APPROVE (c2e38cdf), superseding 1f28559d. Learnings:
  - A doc-drift check that searches the whole file for a phrase passes when that phrase appears elsewhere in the file. Probe it by deleting the phrase from only the section it is meant to pin.
  - Comparing workflow diffs against main by md5 is a quick way to prove a round changed no workflow.
- 2026-11-30 PR #81 Claude Review round 1: REJECT. Thread 2: upload-artifact `overwrite: true` (Zoe). Thread 1 was first ruled a reply (15ae8bd0), then REQUIRED, a probe before merge (fc432741). Learning: GitHub's 2025-11-07 changelog says environment rules for pull_request evaluate against refs/pull/number/merge, and doesn't mention merged closed events, so it conflicts with the events doc's note. When two GitHub sources disagree on a mechanism that decides admission, ask for a probe that holds no secrets rather than ruling from docs. Before ruling, search the changelog as well as the reference docs.
- 2026-11-30 Probe result (edbfb876): REFUSED. A squash-merged PR #91's `pull_request: closed` run was refused with `Branch "refs/pull/91/merge" is not allowed to deploy`, so the environment check uses refs/pull/N/merge even for merged closed events, whatever the events doc's note says about GITHUB_REF. The release trigger move is now required in #81. Zoe designs it, and River and I review the design before code.
- 2026-11-30 Zoe's #81 trigger design (push plus dispatch, a --sha lookup): narrow REJECT (36cc8819) on five amendments. If Zoe adopts them, she goes straight to code. Learnings:
  - pr-automerge merges only when mergeStateStatus is CLEAN, so any failing check, its own included, makes the PR UNSTABLE and blocks every sweep. An environment refusal on a pull_request_target job therefore blocks auto-merge entirely, not just slows it.
  - Accept a documented claim without a probe only when the sources agree. The 2025-11-07 changelog is the source the #91 probe confirmed.
- 2026-11-30 PR #55 re-review at b49161d: REJECT (5e6e8c0a). The #64 reconcile is right: WriteBody runs TidyLines, then RepoLinks, then BreakLiquidRaw, and RedactSummary checks the relinked SummaryAsWritten. Two mutants survive, BracketPairs' escape skip and prose()'s blank line after each paragraph, and the PR body's What changed is stale. Learnings: a test for 'X followed by a blank line' must use a next paragraph that matches on its own, or the title lookahead hides the mutant. TidyLines writes &#9; into link syntax, and the '#' of the entity then reads as an anchor in Relink.
- 2026-11-30 #81 code review at 1d11be0 (the trigger move): narrow REJECT (c8e0381c) on two text fixes. Everything else checked out: 19 TriggerOf mutants and 6 workflow mutants are killed, A1–A5 are met, and the 2+ matches deviation (notice and sweep) is approved. The A1 recovery's Unplaced allowance is tightly scoped. The fixes: the port notes miss ReleaseQueue.cs and release_queue.cs, and SECRETS.md's dated paragraph still says to delete the repo copies at merge. Learnings:
  - When a PR adds a file under an existing Template-owned path, check ADR 0016's list against the body's "Template-owned files changed" line.
  - When an amendment changes the rollout order, grep the docs for the old order. Amendments land in the body, while older doc paragraphs drift.
- 2026-11-30 #81 at 83eee7b: APPROVE (bf4b3161). Simon's two text fixes are met. I sent the final thread 1 reply, merged with River's 217d09f5, and the Template correction text. Zoe's draft of the correction wasn't on disk, so I rebuilt it from the port notes.
- 2026-11-30 #81 round 2 thread PRRT_kwDOV_wei869kHZl: a gap, so narrow REJECT (f7030e60). publish put build's untrusted summary outputs into the PAT-authored PR body. The fix is a fixed body, with build exporting only `updated`, pinned by tests. I recommended Zoe as author under an owner override. Learnings:
  - When a PR draws a trust boundary between jobs, check every channel across it: job outputs as well as artifacts.
  - A Docker action pinned by commit still runs a floating base image, so don't call it audited.
- 2026-11-30 PR #55 at e54d52f: APPROVE (55edba99), superseding 5e6e8c0a. Both surviving mutants are now killed, the body is current, and the info items are answered in comments, with #86 for the &#9; gap. The branch is BEHIND main, but a trial merge is clean and 1867 unit tests pass. I sent the final port comment text. Learning: for a PR that's BEHIND, a trial merge in the throwaway clone turns "update the branch" from a risk into a step.
- 2026-11-30 PR #55 at add504a, Claude Review round 2: narrow REJECT (164d093a).
  - Thread oIl4 is a real gap. RepoLinks keeps `README.md` as a docs/blogs/ link, so it points to the blog index. The fix is to read the path from the repo root first. It was silent on main too, not loud as the reviewer said.
  - Thread oIlw isn't a gap. Probes showed SanitizeMarkdown hoists every quoted or nested code block to a top-level fence, so the reply stands, pinned with guard cases.
  - Learnings: run a review finding's "assumes X" caveat as a probe through the real pipeline before ruling. And when the reviewer claims "before, this failed loudly", check main.
- 2026-11-30 PR #55 at ef953d5: APPROVE (75b8e5fd). The root-first Relink guard is in, its mutant fails 5, the six fence guards pass, and CI is green.
  - I accepted folding the red step into the fix commit, because the guard-drop mutant is exactly the pre-fix code.
  - I sent the final oIlw reply with ef953d5 filled in, the oIl4 reply, and the port bullet.
- 2026-11-30 PR #55 round 3 thread ov_- (the link scan fails open): narrow REJECT (73d7e30a). `prose | grep -ozP` in `< <(...)` hides both exit statuses, and the ADR loop has the same hole, on main too.
  - I recommended fixing it in #55 (status checks through scratch files, plus 3 shim tests), verifying with Mal and River, and merging with no 4th Claude round. Kaylee to author, under override.
  - Learnings:
    - On this machine, `grep` in the shell is a ugrep wrapper function. Probe with /usr/bin/grep and `env -i` to match CI.
    - A fail-open gate check is a gap even when the failure can't be triggered, if the repo already has a fail-closed precedent.
- 2026-11-30 The first local Opus review (#55 at dca43d0, 11 findings), triaged (fff3847d).
  - Fix now: C1+D1, C2 with -print0, D2, D3, D4 and D5.
  - Follow-up: S1 and S3's masking.
  - Dismissed: C3/S2.
  - About 3 to 5 of the 11 would likely have come back from a 4th Claude round.
  - Learnings:
    - The Template ships no blog-post check (template/owned and template/seed). Check the Template's file list before writing "port X with it". My earlier #55 port text was wrong on this, and I corrected it.
    - Dismiss an untestable defensive guard with a reason, rather than adding code nothing can kill.

## 2026-11-30 PR #97 local round 2 triage (#74)
- To freeze a bash value that a later edit must not widen in any run mode, use `readonly VAR` / `readonly -f fn` right after the definition. Assigning to it afterwards (printf -v, read, [0]=, +=, unset, redefinition) errors and leaves the value as it was. In a non-POSIX bash the script doesn't exit; only the rest of that line is skipped. Pin it with `declare -p` == "declare -r *" and `grep -qxF 'declare -fr fn' <<< "$(readonly -f)"`.
- A test that calls result() inside ( subshell ) prints ok but doesn't count it. Compute in the subshell and call result outside it.
- An unchecked `x="$(mktemp)"` turns a negative test ("check fails on X") into a silent pass. Check by running the suite with TMPDIR=/nonexistent. The sibling `mktemp -d || return 1` drops whole groups of cases silently (252 -> 88, still green).
- A locale leg that skips in CI too is dead code. If the function forces `local LC_ALL=C`, delete the leg rather than add locale-gen to a workflow.
- SC2319 flags `[[ "$(cmd)" == ... ]]; result $?`. Use the `|| status=1` idiom.

- 2026-11-30 PR #97 at 9aefd59: APPROVE. The round-2 list landed. The merge of main is proven inert two ways: a trial merge's tree equals the merge commit's, and diff(old-base, pre-merge head) == diff(main, merged head).
  - Learning: put a mode-gated mutant *after* the line it attacks. My first sed put it after the pin_email() line, so it ran before readonly and "passed", which is a false result. Print the lines around the injection before you trust the count.
  - Learning: a --terms-only mutant needs a positive control. Run the unmutated script against the gmail scratch repo first (24/1), so 25/0 means the mutant won and not that the fixture is broken.

## 2026-11-30: PR #104 local review round 1 triage (#102)
- A test that re-runs its own suite and is gated by an env var can be switched off silently by any exported value. Prefer calling the unit directly in a `$( )` subshell with its counters reset, and assert the exact FAILED delta. "Non-zero exit" on a whole-suite run proves nothing when other cases fail under the same fault (here :577's mktemp).
- `cd ""` succeeds (stays in cwd) on bash 3.2, 5.1 and 5.2.21, and fails only on 5.3. I tested this in docker bash:5.1, bash:3.2 and ubuntu:24.04. On ubuntu-24.04 runners, `WORK="$(cd "$(mktemp -d)" && pwd -P)"` with an rm -rf EXIT trap deletes the work tree after a mktemp failure, and the suite still passes. That is a real result from expose-dnx.test.sh.
- My tool shell has a profile `cd` function that maps empty to $HOME. Run shell-semantics checks with `bash -c`, never inline.
- An unusable TMPDIR that fails even as root: a child of a regular file (ENOTDIR).

- 2026-11-30 #104 local review round 2: every repo-wide forbidden-name pin in config-pins.test.sh belongs in term_pins. A pin outside it is never applied to release posts or PR bodies, which run with --terms-only, so the blog-post and PR-description checks pass and main fails. Moving the pin is free: the full suite count stays the same and terms-only goes up by one. No caller test asserts the terms-only count. When a pin's name is split in the source, it needs no exemption. A check that runs a group in a subshell should print the subshell output when it fails, like its sibling checks do.

- 2026-11-30, PR #106 review triage (#105):
  - Correction to my earlier note: CI's ubuntu-latest is now ubuntu-26.04 with bash 5.3.9. The source is the Hook tests job log, "Image: ubuntu-26.04", run 46496194547. Before claiming what a runner has, read the "Runner Image" group in a recent job's log; don't assume.
  - `cd -P -- ""` fails on bash 3.2, 5.1, 5.2 and 5.3. Only plain `cd ""` and `cd -L ""` succeed before 5.3. So in the two-step guard, cd -P masks a dropped `exit` on the mktemp guard. A test must assert that the second guard's message is absent.
  - A suite that tests scratch-dir guards can list itself if nested runs exit right after the trap (SCRATCH_DIRS_NESTED). A PATH-stub mktemp that prints a missing folder tests the cd guard on its own. Assert there's no " passed, " summary so a dropped exit is caught.

- 2026-11-30 #81 re-review at 91096d6: APPROVE. Zoe's 66e5625 pins create-pull-request's inputs exactly and reads needs in any case. 4107054 makes the comments honest: runtime token, docker socket, floating sdk:6.0, #96. Learnings: (1) To prove a merge of main changed nothing of a PR's, compare patch-ids of diff(merge-base..pre-merge tip) with diff(main..merge). Identical sums are proof. (2) Run workflow-pin mutants on a `git archive` copy: RepoRoot is baked at build time, so build once there and mutate the YAML between runs. Check that a mutant still parses: a duplicate `env:` key broke the YAML and failed 12 unrelated tests. (3) A mutant the test can't see is acceptable when it's equivalent for the property under test. Example: repeating an allowed github.* run-metadata expression adds no action-controlled text.

- 2026-11-30, PR #104 (#102) final review: APPROVE 56ed8f4.
  - Learnings:
    - A pin meant to keep a name out of release posts and PR bodies must sit in term_pins. A top-level pin runs only in the full suite, so --terms-only (check-blog-posts.sh, check-pr-description.sh) misses it. Mutate in both modes.
    - In a PR body, a count tied to a SHA is history and stays as it was. Only current-state claims get updated. Word fix lists that way ("current counts"), so "fix every 25" isn't read as "rewrite history".
    - A self-check that fails should print the captured output of the thing it checks. Otherwise the FAIL line alone hides the cause.
    - The local `main` ref can be stale. Take the merge-base from origin/main.
    - check-pr-description.sh needs PR_NUMBER, PR_AUTHOR, PR_TITLE, PR_BODY and PR_COMMITS set in the environment. config-pins --terms-only needs a work-tree argument.

- 2026-11-30 PR #108 (#107, net11.0) local round 1 triage at 82387d7: REJECT, fix list in /tmp/lr108/fix-r1.md. C1, C2, C3, A1, A2, A4 and A5 are fixed in this PR. A3 and A6 go to a post-merge records PR, like #36 did for #24. Kaylee makes the one-literal home-tile change; Wash is told only.
  - Learnings:
    - .github/scripts' file-based apps don't import the root Directory.Build.props, because the folder has its own `<Project />` props and targets. With SDK 11 they get net11.0 only as the SDK's default. `#:property` names are case-insensitive. The directive may be indented and may have spaces around `=`, but it needs the `=`. A framework pin test has to scan the scripts for these directives.
    - To settle a claim like "API X is new in .NET N", list the methods by reflection in two file-based probes, each with `#:property TargetFramework=netN.0`. It takes seconds, and it showed that `IndexOf(char, StringComparison)` already existed.
    - Doc rows that record a merge (plan status, ADR status) wait for the merge SHA, so they go in a follow-up docs PR. Doc text that only describes the current state (README badge, REFERENCES) becomes false when the PR merges, so it is fixed in the PR.

- 2026-11-30, PR #106 local round 2 (08a9393): an env var that lets a test stop early must make the run fail, never exit 0. Use a status no guard uses (3), print ::error::, have the parent reject that status, and add a case that runs the suite at the top level with the variable inherited. A new case that always passes breaks a "PASSED > 0" check against an empty case list (C3 survived), so check the real invariant instead ("SUITES lists itself"). When you add a check, run a control mutant without it (X1) to show it carries weight. I rejected the token handshake: an inherited token gives a full run, not a failure, and a matched child that exits 0 is #104's class again. Fix list: /tmp/lr106/fix-r2.md.

- 2026-11-30, PR #108 local round 2 (af6d20a): SDK 11 file-based apps apply `#:property` from any file pulled in with `#:include`. That includes subfolder, backslash, out-of-folder (`../`), glob and nested includes (resolved from the including file's folder), and indented lines. The `#:include` keyword is case-sensitive (`#:INCLUDE` is a build error). To guard directives, pin includes to sibling file names so a top-level scan sees everything. Widening the scan to `**` misses includes that leave the folder. A reviewer's "smallest fix" can still be too small, so test it against the SDK before adopting it. Also: "every workflow does X" claims in a PR body need a check of workflows that don't run setup-dotnet (Docker actions, CodeQL build-mode none).

- 2026-11-30, PR #108 (#107, net11.0) final review: APPROVE d677c70. I re-ran the build with -warnaserror, the full suite (3100), the 5 include plants, 5 round-1 plants and the parity control.
  - Learnings:
    - SDK 11's `#:include` takes only .cs, .resx, .json, .razor and .dll. Directives in an included .razor or .json file are ignored, and .txt and .csx are build errors. So "sibling names only" plus a scan of the top-level *.cs files is complete. Check which file kinds a directive can reach before you accept a scan's scope.
    - A plant's control has to change the file. My first parity plant matched no `<PropertyGroup>` (the fixture has only an ItemGroup), and the green result meant nothing. Print a grep count after each plant.
    - Kaylee's before-log printed `sub\\Lib.cs` (a doubled backslash from sed's `a\` escaping). Insert plant lines with `sed 'Nr file'` from a printf'd file, so the planted text is exactly what you meant.
    - `gh` needs a repository with a remote: run it from the worktree, not the git-archive copy. In this shell `rm` is aliased to gio trash, which fails on /tmp, so use /bin/rm.

- 2026-11-30, PR #106 final review (a15ab37): REJECT. Simon's claims all held on bash 5.3 and on 5.2: green 6/0, the inherited run exits 3, the hook exits 1, the mutants as claimed, N3 gives 124. I overruled my own round-2 acceptance of N3 ("never goes green"). Without the stop block, the self-listing suite forks about 70 processes/s with no limit, and the pre-push hook has no timeout (macOS has no `timeout`), so a push would hang. Fix: a depth counter (SCRATCH_DIRS_DEPTH, over 2 exits 4) that doesn't depend on the stop block, plus its own case. Prototype: /tmp/mal-106f/mal-r3-proposed-scratch-dirs.test.sh.
  - Learnings:
    - A self-recursive test needs a bound that survives deleting its stop. "Never goes green" isn't enough when the failure mode is a hang in a hook that has no timeout. Measure the growth before ruling.
    - When a FAIL detail line embeds the string a check looks for ("printed no X"), a parent's substring check can match it. Match whole lines.
    - gh needs a git cwd: run gh from the repo and the tools from the copy. A gh call that fails silently gives an empty PR_TITLE that still "passes".
    - shfmt -d must run where .editorconfig is (space_redirects = true). Flags given on the command line override it and report false diffs.
    - Re-count a body's "N other suites fail" claims. #106 said five; I measured four.

- 2026-11-30, #108 post-merge records PR #113 (follows #107), head abbb583, branch chore/record-net11-retarget: ADR 0004 status and index row say done in #108 (dad02bf); ADR 0015 gets dated resolved notes with its original text kept; the plan marks phase 6 merged, adds "Fixed in #108" to F3 and summary item 3, marks the framework pin test gap done, and keeps the review-time inventory with an "at review time" note; TargetFrameworkTests' reason names the plan file. Gate green: 17 ran, 3 skipped, 99.8% coverage.
  - Learnings:
    - The branch policy rejects `docs/...` names. The standard is feature/{issue}-{slug}, fix/{issue}-{slug}, hotfix/{issue}-{slug} or chore/{slug}, so records PRs go on chore/{slug}. Pick a valid name before the first push.
    - check-pr-description.sh rejects repo-relative docs/adr/ paths in a PR body, even in code spans, because the blog post can't resolve them. Name ADRs in words ("ADR 0004 (...)") or use the full GitHub URL. Run the checker locally before `gh pr create`.
    - Records PRs that follow a merge should also sweep the plan's test-gap table: #108's pin test closed the F3 P1 gap row, which the triage list didn't mention.

- 2026-11-30, PR #106 re-review (48d8e08, Zoe's revision): REJECT. Every claim held on 5.3 and 5.2: 7/0, N3 rc 1, N4 caught while X4 passes, B1-B3 caught, PWNED 2 runs before and 0 after. But B6 (delete `export SCRATCH_DIRS_DEPTH`) stays green, and B6+N3 runs into the timeout (124). Fix: a case that its child runs see the depth as 1. Prototype: /tmp/mal-106r/mal-r4-proposed-scratch-dirs.test.sh.
  - Learnings:
    - A bound has two parts: the threshold and the way the count reaches the runs it starts. A case that sets the counter itself tests only the threshold. Mutate the export or increment too, and test what a child actually sees.
    - In a self-recursive suite, the case that tests the bound can recurse on its own once the bound is gone (Y2). Setting the stop variable in that case keeps it finite, so keep it.
    - Docker mutant runners: any path a sed `r` command reads must be mounted in the container. Otherwise the mutant quietly turns into a different one (my B4 on 5.2 was really B1).
    - When an env value goes into $(( )), `X[$(cmd)]` runs cmd. Check it against ^[0-9]+$ before the arithmetic.

- 2026-11-30, post-merge triage of #97 (e890f9e) and #104 (2d1c206): P97-W1 REAL (low; Simon), P97-A1 REAL (Simon, ADR 0016 port note), P104-A1 REJECT. Issue draft: /tmp/lr97post/issue-p97-post-merge.md. River's evidence: /tmp/mal-97post/river-evidence-p97w1.md.
  - Learnings:
    - readonly on a value and its function doesn't pin what the function calls (unmatched, result, git) or how the caller calls it. An alias expands when the caller is parsed, so `declare -f pin_email` still looks reviewed. Pin the call site with `declare -f <caller>`, and check at run time that there's no alias and that `type -t git` is `file`. declare -f prints a call as `    pin_email;`, so match `^ *pin_email;?$`. My first check missed the `;` and failed on the clean tree.
    - A variable a test reassigns in a subshell (ROOT in `planted`) can't be readonly. Snapshot it in a readonly copy and compare at the point of use.
    - Put `readonly -f` right after the definition, not in a later block. A plant between the two still wins.
    - Before you accept "a fixture swap keeps the case", plant the bug that case is for. cleanup.test.sh's lookalike loop could never fail: it had no EXPECT_GH_BASE_REPO, so the fake gh exited 2 and printed no `remove` either way.
    - Check a "suite stays green" premise by running it. A failed mktemp fails for every group at once, so the listed groups make the run red. P104-A1's "silent drop-out with the suite green" didn't hold.
    - The cleanup suite takes over 3 minutes. Run it in the background on separate archive copies, and restore planted files only after the run ends.

- 2026-11-30, PR #126 (#94) local round 1 (442e497): F1 REAL, F2 REAL (fixed in #126, no follow-up issue), A1 REAL. Fix list: /tmp/lr126/fix-r1.md. Prototypes: /tmp/mal-126/proposed-*.
  - Learnings:
    - A helper that gains a third status (2, couldn't run) breaks every `$((! $?))` negative case, because those read any non-zero as a hit. Score a "still fails" case as `$(($? != 1))`. Prove it by running the groups under the failing shim in a subshell (passed=0, failed>0), then revert each call site on its own.
    - A new status a script returns "so callers can tell it apart" covers every caller. Check each caller reads it before ruling a misleading message out of scope. On #114 the status didn't exist yet; on #126 it did.
    - A group that calls a helper defined later in the file (zero_counts) fails silently in the run: "command not found" goes to stderr and the counts carry over. Set the counts inline.

- 2026-11-30, #119 final review (closes #111, Zoe) at 6ccd4e3: APPROVE (decision 28dee111). Sampled: lint clean; clean 28/28; F1b 10 fail, F2a 22 fail with decoy kept, F2b 6 fail; reverting -u fails only the RUNNER_TEMP case. All matched the PR table. Learnings: (1) when a workflow step deletes files in a checkout, check the later jobs too. publish here uses its own checkout and takes only the artifact, so the deletion can't reach the PR. (2) A "Done when" item that can only happen after merge (a dispatch from main) isn't a gap when a branch dispatch covers the job that can run, and the PR lists the step under "After merge". (3) Reuse the earlier round's mutant runner on a fresh clone of the new head, and change only the orig and decoy paths. That gives the sampled evidence cheaply.

- 2026-11-30, PR #115 (#3) local round 2 (6c3e5df): all 13 round-1 fixes verified by 8 reverts; 2 new Low findings (symlink past RejectInRepo; GIT_DIR and friends not rejected in a test env). Fix list: /tmp/lr115/fix-r2.md.
  - Learnings:
    - A path guard built on GetFullPath doesn't resolve symlinks. Probe it with a link to the guarded folder.
    - A reject list of env names is only as wide as its list: probe GIT_DIR, GIT_WORK_TREE and GIT_EXEC_PATH, not just the names the last round named.
    - Mutating a field to "" trips CA1823 if it goes unused, so mutate the value, not the use.
    - A "deadline" test whose mutant waits out a 300 s orphan takes 5 minutes to fail. Run those mutants last and in the background.

- PR #122 round 2 (560b058): re-running a mutant needs `command rm -rf` here (rm is aliased to gio trash and left a stale clone that ran old tests). A mutant that turns a restart-walk loop infinite shows up as a test hang, not a failure. Surviving mutants found: the unreadable guard and a tie-break between two loop-end rules. When a rule is added beside another in a walk, check each guard and ordering clause has its own killing test.

- 2026-11-30, PR #115 (#3) final review at 95e49bf: REJECT, for the PR body only. The code is approved. Reverts on /tmp/mal-115/final/repo:
  - clean run: 72/72
  - GetFullPath guard: 4 fail
  - collapsing ".." before following links: 1 fails
  - dropping the 3 new GIT_* names: 3 fail
  - the body's release.yml mutation: 1 fails
  - Learnings:
    - After several fix rounds, diff the PR body against the head, not just the code. Here the body still described the round-0 commit: "a HOME that doesn't exist", 38 tests, 22 helper cases. Release blog posts are generated from PR bodies, so a stale body gets published. Repo precedent rejects stale counts.
    - To test a realpath-style resolver, add a mutant that runs GetFullPath first and then resolves links. It keeps the link tests green and isolates the "a link, then .." case.
    - Check the port by comparing each pytest function body with its C# counterpart, not only the TSV row count.

- 2026-11-30, PR #132 (Refs #118, Simon, follow-up to River's REJECT ba4256e5) final review at 5787c68: APPROVE (decision d1e92995).
  Mutants on /tmp/mal-132/repo: dropping '%' fails 4 unit rows and parity 54, 55 and 57. Dropping '@' fails 2 unit rows and parity 56.
  Both match the body. check-pr-description.sh exits 0.
  - Learnings:
    - Run check-pr-description.sh from inside a clone. Run as a copy in /tmp, it looks for config-pins.test.sh next to itself, can't run
      it (exit 127), and still exits 0 with only an ::error:: line. Read the output, not just the exit code.
    - When a follow-up PR's branch carries the commits of a squash-merged PR plus a merge from main, review `origin/main...HEAD`. The
      commit list overstates the change, but the diff against main is only the new work.
    - A fail-closed check that has one call site gated on the property name keeps the other property untouched. Confirm that by
      counting the hunks in the file (1 here) and reading the guard, not by trusting "unchanged" in the body.

- 2026-11-30, PR #122 (closes #100, Zoe) final review at 25bcfe5: APPROVE (decision 326a8586). On /tmp/mal-122f/repo:
  clean 428/428; no unreadable guard: 1 fails; no cap-first tie-break: 1 fails; `oldExhausted = false`: 4 fail.
  check-pr-description.sh exits 0. CI is green.
  - Learnings:
    - `node --test` uses the spec reporter when its output isn't a TTY, so grepping for `# pass` finds nothing. Pass
      `--test-reporter=tap` before reading counts.
    - In a scratch clone, `gh` can't resolve the repo (its origin is a local path), so `$(gh pr view ...)` returns empty and the
      description check passes on an empty title. Take the title and commits from the worktree, not the clone.

- 2026-11-30 PR #136 (#105) r1 local review at 6f04913. To check an add/add merge resolution, diff the merge against each parent (`git diff <main> <merge>` and `git diff <branch-parent> <merge>`): every line dropped from the branch's copy should be one that main replaced. A hand-kept SUITES list needs a completeness case against the tree: a drop mutant passed 33/0. After a stacked PR merges, the follow-on's body should cite its own red/green pair, not commits main already has.

- 2026-11-30 PR #136 (#105) final at 4a76a0a: APPROVE. The completeness case (SUITES vs tree, with a stale-proof EXEMPT) closed the round-1 hand-list Warning. Mutants: pre-commit one-line 34/2, EXEMPT renamed 35/1. Learning: in a local scratch clone, gh needs `-R owner/repo`, because the clone's remote is a path, and without it gh pr view returns empty fields and the title and description checks fail falsely.

- 2026-11-30 PR #139 (#137) final at a90a8d7: APPROVE. Learnings: Build and Test Suite can still be queued well after the lint checks finish. Wait with `gh run watch <id> --exit-status` instead of reading early `gh pr checks` output. To confirm a moved test ran in CI, grep the E2E job log for total/skipped counts (17/0 here). Checking the status assertion against a wrong value (Redirect) is a cheap mutant that proves a fixture-backed HTTP test reaches the live resource.

- 2026-11-30 PR #142 (#125) final at faba213: REJECT, only for the port note (decision c8ead78d). The code, docs, body and CI are
  approved. Mutants on /tmp/mal-142f/repo (445/0): exhausted hold disabled, 64 fail; `labelTried === null` guard dropped, 3 fail.
  - Learnings:
    - check-pr-description.sh reads PR_TITLE, PR_BODY, PR_AUTHOR and PR_COMMITS from the environment. Run with only
      PR_NUMBER, it passes on empty fields. Fill them from `gh pr view --json title,body,author,commits`.
    - To check a port note's test count, list the `test(` lines in the block, not only the `+test(` lines in the diff. A
      test rewritten in place reads as removed and added. "Replaces the old test" plus a count of only the new tests
      makes a porter drop the rewritten one.
    - River's follow-up gave a second REJECT item (decision 49f31d87). The hold posts the exhaustion comment early.
      `documented` is only a time check against rounds, and a review of a merge commit is never a round. So once a
      merge-commit head is reviewed, the PR merges under a stale "not reviewed, isn't merged" record that leaves out the
      new bot threads. When a change moves the time a once-only record is posted, ask what later event should replace
      it, and check whether that event moves the "already documented" check.

- 2026-11-30 PR #145 (#123, Simon) final at 4ff3db8: APPROVE (decision c9872293). Plant on /tmp/mal-145f/repo: a second
  `unmatched` after the readonly lines gives "readonly function" and the email FAIL (25/1). With `readonly -f unmatched`
  reverted, it's green (26/0). CI is 36 pass and 4 skip, after a re-run of a Setup .NET infra failure.
  - Learnings:
    - `--terms-only` needs a work-tree argument (`--terms-only .`). Without one it exits 2 with 0/0, which looks like a
      result but isn't one.
    - A "Failed to resolve the exact version number" error in Setup .NET is infra, not the PR. `gh run rerun <id> --failed`,
      then `gh run watch`, before giving a verdict.

- 2026-11-30 PR #147 (#4, Simon) final at 7a3c61e: APPROVE (decision fd436958). CI is 36 pass and 4 skip. Six new map rows, one
  per suite, are all faithful. A new mutant, `|oauth` dropped from the warn step's sign_in regex, fails the expired-oauth case.
  - Learnings:
    - A mutant that survives a port isn't a port gap if the pytest suite had no case for it either. Grep the base's pytest for
      the input shape (here zero cost with a non-empty modelUsage) before you call it a REJECT. Parity is the bar.
    - Workflow-step tests read claude-review.yml from the tree at run time, so a yml mutant needs no rebuild: run the built
      `bin/Debug/net11.0/Workflows.Tests -class ...` straight away.
    - When my own fix text names follow-up issues, check it against the parent's list. My "#5 to #7" put #7 (a follow-up) in
      and left out #117 (a real port).

- 2026-11-30 PR #152 (#117, Simon) final at 976c50f: APPROVE (decision 4a8b3b1c). CI has 796 tests with 0 failed and 0 skipped,
  and mergeStateStatus is CLEAN. Mutants: a top-level `contents: write` in codeql fails 1 of 73 hardening cases, and
  `continue-on-error: true` on the blog-post lint step fails 1 of 10.
  - Learnings:
    - When a port types YAML values (ToJson/Truthy), test a quoted "false" as well as true. Python's `not "false"` is False, so
      parity means the quoted string must fail too. It does.
    - A permissions mutant is cheap and covers a whole MemberData theory over every workflow. One file's row failing shows the
      theory reads each file.
    - Before you call a PR behind, compare the clone's merge-base with origin/main. A worktree's stale origin can look ahead of or
      behind the real one.
- PR #157 final (closes #155), at 7b2f7ea: APPROVE (b5f21fde). 35 checks pass and 5 skip; merge state is CLEAN and the PR isn't behind main.
  - Mutant: I cut the `own` lookup set to just the .csproj.user, and 13 tests failed. Mutating a lookup set kills the new rows and the older ones too,
    which shows the old rows already depended on the set.
  - `gh pr checks <n> --watch --interval 60` under `timeout` waits on pending CI without polling by hand.
- PR #159 final (closes #83), at 685bece: REJECT (6b178692). CI is green, the state is CLEAN and the body check exits 0.
  - Mutant: I gated the merge's leftForPat on `process.env.GITHUB_JOB !== "judge-pr-event"`. It survived node, Workflows.Tests and Scripts.Tests.
    A harness that never runs the script as a named job can't see a branch on job identity across a YAML alias.
  - The port note left out a later round's tests to a Template-owned file. Check each port note against every commit's `--stat`.
  - `gh pr view --json commits` cuts messageHeadline with an ellipsis. Pass the full subjects from `git log --format=%s` to check-pr-description.sh.
  - In this shell, `rm` goes to gio trash, which fails in /tmp. Use `command rm`, and look in the directory before you delete it.
- PR #143 final (closes #96), at ed23993: APPROVE (26205579). CI is 37 pass and 4 skip. The PR is BEHIND by 4, and a trial merge is clean and green.
  - The symlink-dropped mutant now fails at the 20 s deadline instead of hanging, and `pgrep` shows no leftover cp. Check for orphans after a kill.
  - Scripts.Tests.Unit's classes live in namespace Baseline.Tests. A `-class` filter with the folder's name runs 0 tests, so check the Total.
  - When a test finds a step by name, check whether another job has a step with the same name. That's why 3a5d345 added an id.

- 2026-12-01 PR #165 (#5) AUTHOR fix for River's H1 at 56faf7c, by lockout escalation (pr165-check-gh-repo, revision submitted). Head 6cde3cc (after merging origin/main 12b495d as ae85c9f). check_gh_repo.cs: RunProcessDefault resolves a bare program with public static FindOnPath (absolute PATH entries only, first regular executable file, symlinks followed); none found throws Win32Exception(2), so ShfmtVersion keeps "can't run shfmt" and exit 2. ci.yml runs the dll as `(cd "$tmp" && dotnet ...)`, pinned by a regex in GhRepoJob_Checker_IsBuiltAloneAndRunAgainstTheWorkspace. Tests: 3 child-process CheckGhRepoShfmtLookupTests in Scripts.Tests.Integration (all red at 56faf7c; 2 red with the bare-shfmt mutation on a scratch worktree) and 5 unit tests in CheckGhRepoTests.Internals.cs. TRX at 6cde3cc: Unit 3156, Integration 644, Workflows 863, all passed, notExecuted 0. Body and Application_Factory#226 comment 7315124139 updated. Evidence /tmp/mal-165-fix. Learnings:
  - .NET Process.Start on Unix resolves a bare name from the host's folder and cwd before PATH; never pass a bare program name where the cwd can be untrusted. Resolve it yourself.
  - To test cwd-dependent behaviour without racing parallel tests, run the built script as a child (Scripts.Tests.Integration's ScriptBuilds + `dotnet run --no-build --file`, with a global.json copied above the cwd). A relative PATH entry can be tested in-process with Path.GetRelativePath from the host's cwd, which reads the cwd without changing it.
  - `gh pr view --json commits` messageHeadline is truncated; feed check-pr-description.sh with `git log --format=%s origin/main..HEAD`.
  - xUnit1069: a [Fact(Timeout)] must reference TestContext.Current.CancellationToken in the test method itself.

- 2026-12-01 PR #165 (#5): fixed Claude Review's findings at 6f30fea. The fix is c5e387e, and head 37118cd merges main fc99943. The PR stays a draft.
  - Files.Suffix had ported Python 3.14's Path.suffix, but CI ran 3.12. Under 3.14, `x.` has the suffix "." and `..sh` has none. Parity case 205, recorded under uv's
    cpython 3.12.13, and 9 Kind unit rows pin the 3.12 rule.
  - The gh-repo build now gets `NUGET_PACKAGES="$tmp/nuget"`. pytest's exit 5 passes only when the hook's glob finds no test file (PythonTestsJobTests).
    prepare.test.sh pins the shfmt list to the projects whose C# names check_gh_repo.
  - TRX: Unit 3175, Integration 645, Workflows 826, all passed. Evidence is in /tmp/mal165ai.
  - Learnings:
    - A port that claims Python parity has to match the Python CI runs, not the local one. Local python3 is 3.14; `uv`'s 3.12 is at
      ~/.local/share/uv/python/cpython-3.12-linux-x86_64-gnu. Re-record every parity case under CI's version on a scratch copy and diff.
    - `ls | tail` hides a duplicate case number, because the numbers aren't contiguous. ParityCaseNumberTests catches it. Take max+1.
    - These runners take `-result-trx <file>`. They don't take `--report-trx` or `--report-xunit-trx`.
    - A merge commit that `git merge --no-edit` makes has no Co-Authored-By. Amend it before the push.

- 2026-12-01 PR #165 (#5): fixed Claude Review round 2 at 37118cd. The fix is e6757b4, and head a4cc719 merges main 0d88c4a. The PR stays a draft.
  - Text.NotALogCommand prints `./` before a line that, leading blanks aside, starts with `::`. It runs in CheckRepo and on every line main writes.
  - ForLog now writes `##[` as `#\x23[`. The runner's v1 parser reads `##[name]` anywhere in a line, a hole the review missed.
  - Parity case 206 holds a `diverges` note, a hand-written expected.stdout and python.stdout. record.sh writes python.stdout for a case with a `diverges` file.
  - The python-tests job passes when it has no tests folder. The ci.yml comments are cleaned up.
  - TRX: Unit 3187, Integration 646, Workflows 827. 3 mutants, all killed.
  - Learnings:
    - On a workflow-command injection finding, read actions/runner's ActionCommand.cs. TryParseV2 is `::` after TrimStart. TryParse (v1) is `##[` at any index.
    - A `pull_request` job runs the PR's own workflow file, so a defence that lives in the job can be removed by the PR. Put the defence in the checker it runs from the base.

- 2026-12-01 #190 (draft PR #202, head f7683fd, 1 piece): optional "## Review rounds" PR-body section documented in docs/PROCESS.md and shape-checked by check-pr-description.sh on every PR. The record is the section's first block ("None yet." or the Round/Reviewer/Finding/Fix/Verdict table); prose such as Fixes #n may follow after a blank line. Squash setting is COMMIT_MESSAGES, so the squash commit doesn't carry the record: it lives in the PR body and the release blog post's copy (answer posted on #190). Lessons: validate the real PR body against a new body check before opening (it caught the Fixes/footer flaw); run awk programs under gawk --posix (a function sharing a parameter's name broke it); give awk shape failures their own exit code (3) so a parse failure isn't read as one; no apostrophes in comments inside a single-quoted awk program.

- 2026-12-01, PR #203 (#7 part B) round-2 fix, successor after Wash's REJECT at d72d317 (Kaylee and Simon locked out). Added c19fe6e: a recorded resolved-step run whose path holds tab, U+0085, U+00A0, U+00AD, U+200B, U+202E, U+3000, U+E000, U+0378 (unassigned in Unicode 15 and 16), U+E0001, U+10FFFF and an emoji (R1); a theory with startCursor null and "" under hasPreviousPage true, three gh calls without before, warning (R2). Fake ThreadPages gh takes a page's optional third item as its cursor. Python and C# matched, no port change. All six of Wash's mutants killed on /tmp/mal203b. Merged origin/main (dc98518), 8 pieces, Workflows.Tests 1086 and Scripts.Tests.Unit 3236 pass. Body's Review rounds table moved to the team format, one row per finding (#202's checker allows one SHA per Fix commit); passes both the current and #202's check-pr-description.sh. Lesson: C# verbatim strings still process \uXXXX escapes, so write expected repr escapes as doubled backslashes in a regular string.

- 2026-12-02 PR #215 (#213) final review at 066db73: REJECT. The one finding: the body doesn't say how #211 gets merging, which #213 Fix 3 asks ("Say which"). The fix is a body edit. The code is sound: perl `released` matches ReleasePost's block regexes. #211's head 954899b passes 066db73's pins (328/0) and fails the old ones (283/1). Evidence is in /tmp/lr215/final.md, with scratch copies in /tmp/mal215f and /tmp/mal215f-211. Learnings:
  - Read every Fix item in an issue, not only the Done-when boxes. A "Say which" in Fix can block even when the matching Done-when box can only be confirmed after merge.
  - To prove a CI fix unblocks another PR, overlay the fixed checker on that PR's head in a scratch worktree and run it there. Check that the PR doesn't touch the checker, so its merge ref will pick up main's version.

- 2026-12-02 PR #215 (#213) final re-review at 066db73: APPROVE (body-only fix by Wash). Evidence in /tmp/lr215/final-rr.md. Learnings:
  - `gh api graphql` userContentEdits on a pullRequest returns each earlier body, so a body-only revision can be diffed to scope a re-review.
  - A Done-when box that can only be met after merge ("#211 merges") doesn't block a closing keyword when the body says it's open and the follow-up is tracked; ask the coordinator to confirm it after merge.
  - `rm` on this machine goes through gio trash and fails on /tmp, so don't chain it after `git worktree remove` with `&&` and expect success.

### 2026-12-02: PR #210 round 3 (pr210-7c1-r3): every equivalence claim needs the input that was tried

- Simon's REJECT: the `:881 ASCII lower` survivor was called equivalent because pr.diff's paths are quoted (core.quotePath=true). But `context_files` hands the same `kind_of` raw paths (core.quotePath=false), and a Kelvin-sign path drops and reorders context files. Lesson: before calling a case-fold or escape mutant equivalent, list every caller of the site and the git config behind each one's paths.
- Sweeping the class also killed `:1003 sorted by path`. git lists paths in byte order, and a path that isn't UTF-8 decodes to U+FFFD, so byte order isn't code-point order. Shown by `src/\x80cred1.py` vs `src/écred2.py` (fix 866f601, 9 pieces, 132 killed and 4 survive of Wash's 136; 9 of my 24 new mutants killed).
- Distinguishing probes: record scratch inputs from the unchanged Python in a second clone, then run the survivors against them. A slow GitShim mode (sleep 1.5 s) with the timeout at 1 or 2 shows USERS_TIMEOUT ±1 is timing only.
- Python 3.12 `lower()` vs .NET `ToLowerInvariant()`: 56 code points differ, and only İ involves ASCII (Python gives i plus U+0307; ICU keeps İ). The other 55 come from Unicode 15 vs 16 data, which a C2 decision has to cover.
- The PR description check accepts only a number, Final or Claude Review in the Round cell. A re-review's finding takes the same round number (`| 2 | ...`), not `2 re-review`.

- 2026-12-02 PR #237 (#7 C2) review at 954416f: REJECT on body counts only. The body said "C1's 43 recordings"; C1 left 41 files and 46 runs. The mutant table also lists two limit mutants twice. The code is sound: 9/9 C# mutants killed, Workflows 1161 and unit 3490 pass, 5 pieces, scope is C2 only. Q83 c fits Q31 a, since the runner's Python 3.14.4 and .NET 11 are both Unicode 16.0. Learnings:
  - Check a "N recordings" claim with `git ls-tree origin/main <dir>/ | wc -l` (files) and the line count of the jsonl files (runs). This machine's `ls` alias prints ./ and ../, so `ls | wc -l` is 2 too high.
  - To check a Unicode-parity claim quickly, dump unicodedata.category/decimal for every code point in Python and GetUnicodeCategory/GetDecimalDigitValue in a file-based `dotnet run x.cs`, then diff the two. It takes under a minute.
  - Workflows.Tests builds claude_review_steps.cs from the checkout at run time, so a mutant needs no project rebuild there. Scripts.Tests.Unit compiles the file in, so it does.

- 2026-12-02 PR #237 (#7 C2) re-review at 954416f: APPROVE. Zoe's body edit cleared both counts. The base had 41 files and 46 runs, and the PR adds 6 Edge files with 9 runs. The 11-limit mutant row no longer double-counts. All checks pass. Learning: when a fix is body-only, confirm the head SHA is unchanged and verify each count against `git diff --stat <base>..<head> -- <dir>`. Also confirm the PR description check reran green after the edit. Don't redo the code review.

- 2026-12-03 ADR 0018 (Q86 a) on chore/adr-0018-one-file-classifier at a5e4896 (no PR yet; lead opens it). One held-file classifier: C2's `Held` in claude_review_steps.cs plus a new `held BASE HEAD` step that runs the git diff itself. pr-automerge's three jobs build main's dll (github.sha) in a no-secret step, fetch refs/pull/N/head into a bare repo, and run the dll with an allowlisted env (no PAT_TOKEN, no INPUT_GITHUB-TOKEN). Failures fail closed (Q79 a). Order: #223, #237, H1 (record new cases from the live Python and add held, before E), H2 (pr-automerge switch, delete JS), E.
  - Learnings:
    - The pre-push hook accepts only feature/, fix/, hotfix/ and chore/ branch names. A `squad/` branch the lead names gets refused, so push it as chore/ and say so.
    - The JS/Python held-file differences come mostly from different inputs (API patches vs `git diff --no-renames`), not only from the language. Unifying the input matters as much as unifying the code.
    - github-script's child processes inherit INPUT_GITHUB-TOKEN and any step env secret. Any exec from a PAT-holding job needs an explicit env allowlist and a test that pins it.
    - claude-review.yml runs on pull_request, so a PR can rewrite it. Never let main-side gating trust an output that workflow publishes.

- 2026-12-03 PR #237 (#7 C2) re-review at 2310ce3: REJECT (decision 0a30c31f). PR merged as ebf5ac5 during the review, so the fix needs a follow-up PR. Script.Start's own rules are pinned: A1-A6 and the diff-step caller (C3) are killed, the Edge recordings re-record byte-identical from Python 3.14.10, and the counts are true. But Gh.Run and the check step's Git.Started can go back to .NET's own lookup (which tries cwd, the PR checkout, first) and both full suites still pass. This gap existed at 954416f too, and I missed it then. Learnings:
  - When a helper is pinned by unit tests, also mutate each caller to bypass it. A helper can be fully tested while its callers aren't held to it.
  - Check whether the PR is still open before a long review (`gh pr view --json state,mergedAt`).

- 2026-12-03 PR #253 (ADR 0018, Q86 a) opened after merging main at 36bf575 and 9fe393b. Corrections only: #223's round 5 (pathReason, 1 MiB WHOLE_BLOB_MAX_BYTES, O(1) blankBefore, timeout-minutes 15), #237's Script.Start, Q87 1 and Q89 c. Learnings:
  - The C# `BlankBefore` that #237 ported is still the quadratic form (version lines times blank lines) that River rejected in the JS at 1614ae8. When one copy of a rule gets a cost fix, check the other copies for the same cost.
  - check-pr-description.sh rejects `pending` in the Fix commit cell. A pending Final row is `| Final | pending | pending | none | pending |`. Also, a repo-relative docs/adr/ path in the body fails the check, so name the ADR in words.
  - Run the check without `| tail`, or the exit code you print is tail's. Earlier runs looked like exit 0 when the check had failed.
  - `gh event listen` exits at once when event subscriptions aren't enabled. Wait with a polling loop instead.

- 2026-12-03 PR #254 (#250) re-review of #237's REJECT at ace16f8: APPROVE. All 18 of my mutants that change behaviour were killed. That covers every Script.Start caller, per call site (resolved, notes, Capture, Status, diff), including a bare-name retry at the caller level. Two timeout values inside the claimed window survive as equivalent. Workflows 1218 and unit 3524 pass. `--filter-class '*Diff*'` at aaaa244 gives 145. Learnings:
  - Split a shared helper's caller mutants by call site (args.Contains("graphql") picks resolved vs notes; Status vs Capture in Git). A test can cover the helper and still miss one call path.
  - A config-literal claim ("timeout-minutes: 4") is held by its bounds: at least grep+1, and within the job budget. Values inside those bounds are equivalent mutants, not survivors that count against Q90.
  - A Python mutator driven by exact-count string replacement (assert count == 1) and run from outside the worktree keeps mutant runs reproducible. Restore with `git checkout --` between runs.

- 2026-12-03 PR #262 (#7 part D) review at a0d5926: REJECT. The port, wiring and gate failures are sound: 29 of 36 mutants were killed, the 5 workflow and 3 Python fallback mutants among them, and a crash or build failure fails closed. M07 survived both suites: counting an unanswered batch's Reads is fail-open and drops the merge hold. M11 (dedupe ignores body), M03 (first result) and M25 (last malformed) survived too. The body says 71 recording files; there are 69. Evidence is in /tmp/mal262h. Learnings:
  - A differential harness (the heredoc extracted to a file, run beside the dll on JSON cases, with EOF_ and stop-commands tokens normalized) proves each survivor is a real difference in minutes, and doesn't touch the worktree.
  - Workflows.Tests builds the checkout's script fresh per run, so `--no-build` plus `--filter-class` with the answer, build and recording classes (330 tests, about 24 s) is a cheap mutant loop. Scripts.Tests.Unit needs a rebuild, and its namespace is Baseline.PostReview.Tests, not *PostClaudeReview*.
  - Recorded tests often give the "negative" batch empty inputs (no Reads, the same body). Mutate the guard that excludes it (answer is not null, the body in a key) and see whether any test feeds it the input the guard exists for.
  - This machine's `ls -d` adds a trailing slash. Use plain globs when building names.

- 2026-12-02 PR #262 (#7 part D) re-review at 35f7e6d: APPROVE. The PR was OPEN at 35f7e6d at the start and at the end. M07, M11, M03 and M25 are killed in both the C# and the answer step's Python heredoc. The 4 extra mutants (X07, X11, X03, X25) are killed too. Counts: 73 files and 125 runs, Answer classes 156 tests, Workflows 1315 of 1315. Advisory (fail-closed): the job budget comment leaves out the two base build steps. Learnings:
  - A workflow mutant has to target one step: the same Python line (`reversed(messages ...)`) appears in two heredocs. Search between the step's `- name:` and the next `- name:`.
  - When a re-review's script file is unchanged since the rejected head (check `git diff --stat`), the old C# mutant files drop in as they are. The workflow's copies have to be rebuilt after a merge from main.
  - A "N tests" count can name a subset of classes (156 = 4 classes, but Answer* gives 227). Re-run the exact filters the body names before calling the count wrong.
  - Remove my own worktree at the end of every round. /tmp/mal262 from round 1 was still there.

- 2026-12-03 PR #249 (#239, Zoe) code review at 22bd38c: REJECT (decision 839c6871). The PR was OPEN at 22bd38c at the start and at the end. 40 of my 41 mutants were killed, and one (R3) didn't compile. R7 survived: the separator regex drops ", and ", but no test bullet and not the real doc uses an Oxford comma, so part of a Claims row isn't held (fail-closed). A second Required checks bullet that is wrong passes the guard, because the rule reads only the first match (fail-open, pre-existing in main's test). Counts re-ran true: Workflows 1355, unit 3619, pins 357. The probe run 47009280997 is honest. I accepted Zoe's reply on thread 9kv9. Learnings:
  - When a claim lists several alternatives (", ", ", and ", " and "), mutate each alternative away on its own. An author's single "separator" mutant usually removes just one of them.
  - A rule that reads a doc with `Regex.Match` reads only the first match. Feed it a second, wrong copy of the thing it checks. A duplicate section is the cheapest fail-open to test.
  - In mutants, `if (false)` doesn't compile under warnaserror (CS0162). Use a runtime-false condition such as `if (x.Count < 0)`.
  - To probe the guard on hand-made input, build the entry script once, then run `dotnet run --no-build --file <script> -- --root <tmpdir>`. The tmp dir needs a copy of docs/PROCESS.md and ci.yml.

### 2026-12-03: PR #270, reviewer rules into docs/PROCESS.md and the reviewer charters
- Wrote Q90 1 and Q91 1's reviewer rules (S2-S8, G4, G5, the escape log) into a "Reviewing a PR" section of docs/PROCESS.md. Mal, River, Simon, Zoe and Rai's charters each got a "Reviewer Rules" section linking to it. Q92 1 only orders ADR 0018's work and holds no reviewer rule.
- PROCESS.md already sets out the Final-row forms in the "final approval gates the merge" bullet (Checks, review and merging). Before documenting a mechanism, grep PROCESS.md for it and link to it instead of restating it. Claude Review caught my duplicate as an advisory, and d70e8b4 fixed it.
- Final-row facts, checked in pr-automerge.yml `finalApproval` at a85feda: a row approves either with Re-review `Approved at <sha>`, or cleanly with Finding `Approved at <sha>[ (decision <id>)]`, Fix commit `none` and Re-review `n/a`. River needs her own row whose Reviewer cell starts with River (riverHolds, Q80 b).
- markdownlint's config ignores `.squad/**`, so `markdownlint-cli2 <charter>` lints nothing. To check charter edits, lint copies outside the repo and compare them with main's copies. River, Simon and Rai already have 9, 4 and 10 violations on main.
- `scripts/watch-pr.sh --once` printing nothing with exit 1 means quiet: nothing needs the session.

- 2026-12-02 PR #249 (#239) re-review at 341611b: REJECT (decision 87a685ad). The PR was OPEN at 341611b at the start and at the end. R7, first-match and E1 are all killed now: 18 of 24 mutants killed, and the other 6 are equivalent (FM8, FM9, H3, H4, H5 on exit code; BASE is the unmutated control). Unit 3625. #269 touched none of the PR's files. F3 (fail-open): a list kept only in `<!-- -->` passes, and so does a right list in a comment with a visible wrong list whose label differs by one letter. Counting every label doesn't stop text the reader never sees from standing in for the list. Learnings:
  - When the fix for a "hidden copy" finding counts copies instead of removing hidden text, probe a hidden copy with no visible one, and a hidden copy beside a visible one whose label is slightly off. The count only catches exact-label pairs.
  - Check the fix's own code comment as a claim. "can't stand in for a different visible one" was falsifiable in one probe.
  - This machine aliases `rm` to gio trash, which fails under /tmp. Use `command rm` in probe loops. Overwriting files hid the failure this time.

- 2026-12-02 PR #249 (#239) round-3 re-review at d9ded10 (Simon's fix): REJECT (decision 4b993a20). The PR was OPEN at d9ded10 at the start and at the end. P3 and P4 now exit 1.
  - F4 (fail-open): 9 respelled labels on a visible second, wrong bullet pass. They are a tag with attributes (the stated limit), `\:`, `** **`, `_checks_`, `&colon;`, a link, and `Re<!-- -->quired`. GitHub's /markdown API renders each one as "Required checks:".
  - F5 (fail-open gap): `<wbr/>` is unpinned (N6).
  - F6 (fail-closed gaps): N1, N2, N5, N7 and N8 survive.
  - Simon's 7 mutants I re-ran were all killed. Both dead-code removals are equivalent and pinned. Unit 3676 re-ran true.

  Learnings:
  - A fix that enumerates spellings of a rendered label is whack-a-mole. Render the probes with `gh api markdown -f mode=gfm -f text=...` to prove the reader sees the label, then point the author at a fold that can't be respelled (strip markup, letters only).
  - Mutate the order of each step in a normalise/decode pipeline, and remove each repeated pass. Here the first Normalize was untested, and it over-hides.
  - In bash probe scripts, don't name a helper `p`: an alias shadows it. Put the cases in a script file.

- 2026-12-03 PR #249 (#239) round-4 re-review at 115a44d (Wash's fold): REJECT (decision 6d95a22f). The PR was OPEN at 115a44d at the start and at the end. All 9 F4 spellings and the F5 `<wbr/>` probes exit 1 now.
  - F7 (fail-open): a Markdown table row `| Required checks | <wrong list> |` exits 0 and passes markdownlint, and GitHub renders it as a labelled list. A table row is no block start and has no colon. The stated gap ("Required checks - list" after a hard break) is fail-open too.
  - F8: the heading, quote, decimal-width and processing-instruction clauses are each unpinned (A3, A12, A7, A6 survive 143 tests).
  - Wash's W2, W3, W6, W18, W22 and C2 were killed, and all 3 removals are equivalent. Unit class 143 re-ran true. Evidence is in /tmp/mal249r4-mut (mutants.py, run.sh, *.log).

  Learnings:
  - A fold with a "block start" rule needs one probe per GFM block type: list, heading after a paragraph line, quote after a paragraph line, table body row, table header cell, and a hard break. Tables are the one a line-marker regex forgets.
  - When the author says a mutant is killed, re-place it in each caller of the step. Mine (decode before the tag drop) sat in Read, Wash's in Fold, and only Fold's order is pinned.
  - One mutant per regex alternative (each block marker, each Tag alternative, each entity form's width) finds the unpinned clauses fast. Then probe the clause's input on the unmutated entry and render it, which proves the survivor is a fail-open gap and not an equivalent mutant.
  - A mutant run against one prebuilt test class takes about 30 s, so 25 mutants fit in one background job with a per-mutant log.

- 2026-12-02 PR #276 review (REJECT, 8e14580): Read the failed logs of the required checks, not only pass/pending. PR description failed on the D4 term "Sandcastle", so a PR text that cites decisions must name ADR 0013 in words or by URL, not by the term. A skill that names a subagent_type must have its agent definition in the repo's .claude/agents/; the user-level ~/.claude/agents hides that gap locally. The `.claude/` tracked files evidently escape the D4 grep, because README naming Sandcastle passes.

- 2026-12-02 PR #276 round-2 re-review at 5278669: APPROVE (decision 187ac012). The PR was OPEN at 5278669 at the start and at the end. The body no longer names the D4 term, and the PR description check passes. SKILL.md documents the user-level pre-push-reviewer agent and stops when it is missing. README names check_gh_repo.cs. The 8e14580..5278669 diff is 2 files and 9 lines, with nothing new. Learnings:
  - If you file a finding against a user-level agent, accept a documented dependency with a stop-if-missing rule as the fix. `squad client sync` owns `.claude/agents/` (Q40), so asking for the agent there conflicts with the sync.
  - To wait for CI, run a background loop on `gh pr checks` until nothing is pending, then run `watch-pr.sh --once`. Each `gh pr` call prints the `gh event listen` hint to stderr; ignore it.
  - Decisions this new aren't in decisions.md yet. Grep `.squad/decisions/inbox/` for their IDs.

- 2026-12-03 PR #249 (#239) round-5 re-review at a521ec8 (Wash, under Q93 1): REJECT (decision a1551866). The PR was OPEN at a521ec8 at the start and at the end.
  - F7, F8 and F9 are fixed. 23 of my 24 mutants were killed; Q16 (line breaks back in the hidden text) is equivalent. Unit 178, entry 44 and Workflows 1357 re-ran true. Round 5 has no merge: main's tip a9c1f4e was already the merge base.
  - New fail-open findings: F10, math (`$\text{Required}\ \text{checks}$`, `$$...$$`, a ```` ```math ```` fence the guard treats as a hidden code block); F11, a footnote reference between the words; F12, image alt text, which Fold drops whole.
  - Learnings:
    - A count-every-mention fold that keeps letters can still be split by letters that never render: TeX command names, footnote labels and reference-definition labels. Probe each Markdown construct that turns source letters into something else on screen: math, footnotes, emoji shortcodes and image alt text.
    - Render every probe with `gh api markdown`. GitHub's tagfilter escapes `<style>` and `<script>`, so those show as text and aren't findings, while ```` ```math ```` shows as math, not code.
    - Publish the entry once (`dotnet publish` of the file-based script) and probe the binary. Probes then run beside a mutant job on the same worktree.
    - A `break` mutant inside a braceless `for` fails on CS0162 because warnings are errors. Mutate the increment (`count = 1`) instead.

- 2026-12-03 PR #277 final lead review at bd0fe38: APPROVE (decision 5f1ae23f). Comment 7383712929. Final row applied; check-pr-description exited 0.
  - The owner pushed c2fee59 during the review, a merge of main (#284, #288). `git diff 40bd7a9 bd0fe38` and `git diff 1bd4876 c2fee59` are identical.
  - Advisories: .claude/hooks/ is outside check_gh_repo's Scope, which is latent because the hook calls no gh. #285 already tracks the header and rules wording.
  - Learnings:
    - Read the head at the end, before you post. If it moved, compare the PR's own diff across the two merge bases before you decide the verdict still holds.
    - When a script moves, check which folder-scoped guards (check_gh_repo Scope, the gate's globs) still cover it, not only the text references.
    - ADR 0016's file list is a superseded, dated snapshot. A stale path in it isn't a live reference.

- 2026-12-03 PR #290 (#280) lead gate at 405e0f7: APPROVE. Comment 7386268106. The PR was OPEN at 405e0f7 at the start and at the end.
  - The author's 20-run evidence was taken at 4942b71, before the S1/S2 fix commits. I reran the 20 full runs at the head (about 35 min in the background) rather than accept evidence from an older commit. Both target tests passed all 20. ReleasePostTimingTests failed twice (#242).
  - Learnings:
    - When a "Done when" count was measured at an earlier commit than the head, rerun it at the head before you approve. Later commits that touch the same helper can change the result.
    - Fixture tests that read through Repo.Path read the source tree, so you can mutate a fixture's mode or presence without a rebuild. Do those mutations before you start a long loop on the same worktree.
    - To test a stdin fix, revert it and run the pinning test 3 times. A 1 MiB payload fills the 64 KB pipe and makes EPIPE fail every time.

- 2026-12-03 PR #249 (#239) round-6 lead gate re-review at c9a3ef9: REJECT for a body edit only. The PR was OPEN at c9a3ef9 at the start and at the end. PR comment 7386320304.
  - The code is ready. #239's Done-when is met, and Q107, Q111 and Q112 are met. K1 and K2 are in #291 as owner-accepted fail-opens. My 6 K3/K4 mutants were all killed (Baseline.Tests.CheckRequiredChecksDocsTests, 388 tests). CI is green.
  - L1: Review rounds had one Claude Review row, at the wrong SHA (0b7be3e, a merge onto 5612b29), and no rows for the clean reviews at 341611b and 115a44d. Every earlier round, mine included, missed it.
  - Learnings:
    - Check Review rounds against `gh api .../pulls/N/reviews`, not against the body alone. Clean Claude reviews leave no thread, so they are the rows that go missing.
    - The Scripts.Tests.Unit classes sit in namespace `Baseline.Tests`. A wrong `--filter-class` exits 8 with "No tests ran". Check the BASE mutant's total before reading the other results.
    - A `<SHA>` placeholder in a PR comment renders as an HTML tag and vanishes. Put it in backticks.

- 2026-12-03 PR #249 (#239) round-7 lead gate re-review at 86587f5 (Simon's a88b267 under Q113 2, plus a clean merge of main): APPROVE (decision b80ba295). Comment 7387395711. The PR was OPEN at 86587f5 at the start and at the end. L1 is fixed. R2's empty-comment refusal is right, and its docs match. 408/408 passed; my M1, M2, M3 and M5 were killed. CI: 34 passed and 6 skipped. check-pr-description exited 0.
  - Learnings:
    - A FindIndex-to-FindLastIndex mutant on a refusal that names a line survives whenever every test has one match. That costs only which line is named, not the exit code. Accept it as cosmetic, the same as the sibling refusals.
    - Probe the built entry end to end on a copy of the repo (docs/ plus .github/workflows/ci.yml under `--root`). It checks the line number and message the body claims, not only the unit tests.
    - A bash `cmd | tail; echo $?` reports tail's exit code. Use `${PIPESTATUS[0]}` when the exit code is the evidence.
    - `gh pr comment` with `2>/dev/null` hides why it failed. Leave stderr visible on write calls.
