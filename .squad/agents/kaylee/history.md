# Kaylee — History

## Core Context

- **Role:** .NET Backend Engineer
- **Joined:** 2026-11-28

## Learnings

<!-- Append new learnings below -->

- 2026-11-28: A repo-state test is only meaningful if the build `dotnet test` runs before it can't repair the state. pnpm 12's `pnpm exec` auto-installs and rewrites a stale lockfile unless `verifyDepsBeforeRun: error` is set, so set it and pin it with a test (chore/fix-pnpm-workspace, 2366b0c/9704668).
- 2026-11-28: zizmor flags `pull_request_target` even with branch filters and repo guards, so the fix is `pull_request` plus a same-repo `if:` and `ref: base.ref`. `squad upgrade` overwrites every shipped workflow (sync-squad-labels too), so hardening only lasts if it goes upstream and CI zizmor catches regressions. CLAUDE.md text outside the squad markers survives upgrade (chore/harden-squad-workflows, 0ec3b24/8248b40).
- 2026-11-28: When reviewing docs, check each claim about setup against the code that runs it. Here the README said a pwsh Playwright install was a prerequisite, but WebAppFixture installs Chromium itself, which a run with an empty PLAYWRIGHT_BROWSERS_PATH showed. Also hold every Auth0 or Aspire claim to the Fact Checker trail, not to the plan's wording (chore/write-context-docs review, 23904ec).
- 2026-11-28: When a doc test seems to catch a mutation, apply each mutation to a clean tree. Here `rm` was aliased to a trash command that failed on /tmp, so earlier mutations stayed in place for later runs. Each failure still named its own file, but use /bin/rm or `git clean` between mutations (chore/write-context-docs re-review, ddf4d98).
- 2026-11-28: A wait strategy is part of the assertion: swapping networkidle for load + a JS global silently missed errors 200 ms after load. Fix the request that blocks idle (here a context-level Playwright route stubbing the Debug-only Hot Reload settings fetch) and prove it red-first both ways: an injected late console.error must fail, and removing the stub must time out (fix/1-e2e-networkidle-timeout, 87196c0).

- 2026-11-28, phase 3 re-review (ddf4d98..d45ebba plus the uncommitted plan): REJECT. Learning: when docs say which runner runs which tests, check the glob, not just the step name. 10-repo-tests only runs .github/ci/tests/*.test.sh, so the hook step tests (.github/hooks/tests/) run only in CI's hook-tests job. Also, "CI always runs X" is false for any job behind ci.yml's `changes` gate: build and test are skipped when code=false (docs-only PRs, Dependabot Actions bumps). Scope the claim to "every PR that changes code, with no opt-out". The README RELEASES block matches what ReleasePost.cs writes (blank lines inside the markers, header plus separator), so check that kind of format against the generator.

- 2026-11-28, phase 3 re-review (d45ebba..a422c39): REJECT. Wash's fix for the "every merge is a Release" advisory added an exception for the blog PRs but missed Dependabot PRs. ReleaseQueue.cs:146 excludes dependabot[bot] PRs, which are folded into the next Release. Learning: when a revision narrows a claim to "every X except Y", check the code for every exclusion. release.yml's [skip-release] check isn't the only filter; release_queue.cs has more.

- 2026-11-28, phase 3 Release term re-review (a422c39..63b23d9): APPROVE. ReleaseQueue.Owed (:143-148) has five filters. Two are policy: the [skip-release] title marker and dependabot[bot] as author. Three are mechanics: merged_at, already released, and merge commit inside the cutoff tag; on the first Release only the trigger counts (:170-171). Learning: a domain definition should name the policy exclusions and leave out the idempotency and history mechanics. Readability notes on accurate text stay advisories.

- 2026-11-28, chore/port-script-tests (996385c): restored the workflow-side redaction checks in PostClaudeReviewTests.Redaction.cs (python3 -I runs claude-review.yml's `id: answer` heredoc and compares it with the C# port). Only the .py side was dropped. Learning: when a port loses one of two oracles, keep the other one. The heredoc is the live copy CI runs, so it's what the port has to match. Note that `git grep post_claude_review.py` also matches `test_post_claude_review.py` in comments. Mutation check: dropping `sk-ant-` from CREDENTIAL_START fails 4 tests. Count went from 1424 to 1427.

- 2026-11-28, phase 3 README rewording (63b23d9..feb6773): APPROVE. The text matches my suggestion word for word, with only the line wrap different, and the RELEASES block is unchanged. Learning: for a wording-only follow-up, check the diff stat (1 file, 2/2), the exact text and the generated block. Lint and the architecture tests are enough; no full re-review is needed.

## 2026-11-28: Rebased the script-test port onto phase 2 (chore/port-script-tests, HEAD 8cef82b)

- The rebase onto chore/standardize-baseline (a22742b) had no conflicts.
- `dotnet format` gets a `#!` first line wrong in a project file. It wants "# !" and then misreads the whole file, even though the compiler (with FileBasedProgram) accepts it. Scripts.Tests.Unit now compiles an obj/ copy of post_claude_review.cs whose first line is "// " instead, written by a RoslynCodeTaskFactory task before CoreCompile, so design-time builds and format get it too. Approaches that failed:
  - `generated_code = true` turns off the nullable context, which gives CS8669 errors under -warnaserror.
  - WriteLinesToFile turns `\` into `/` on Unix, even with Escape and %5C.
- When a script's output changes, the parity expected.tree files have to be updated. The recorded gh input stays as it is, and a narrow pin exemption covers it.
- The pre-push hook stops at the first failing step. To get the later steps' results, run each step with PREPUSH_ONLY=NN. For 60-coverage, run 50-test.sh and 60-coverage.sh directly with one shared PREPUSH_OUT.
- `rm` in this shell trashes files through gio, which fails on /tmp. Use `command rm` instead.

### 2026-11-28: Phase 2 revision (Mal's REJECT, plus the post_claude_review.cs #! drop)
- config-pins gained `unmatched <perl-regex> <exempt...>` (git grep -lIP). It guards three things: the owner's other repos named, `Blazor-Server#n` or `mpaulosky/<other>#n`, and links to other mpaulosky repos. The D10 HomePage link and test, plus the Commit/Footer/ReleaseLabel URL fixtures, are exempt. It also guards against any hand-back mention (pr-automerge.test.mjs is exempt).
- shellcheck 0.11 gotcha: a `[[ "$(cmd)" != '#!' ]]; result ... $?` line made SC2319 fire on other, older `[[ ]]; result $?` lines in the same file. Use `! cmd | grep -q` instead.
- claude-review.yml builds post_claude_review.cs with `dotnet build` and runs the dll. It does not use `dotnet run --file`. CA2266 doesn't fire once the #! line is gone, so no .editorconfig suppression was needed.

- 2026-11-28 (chore/port-script-tests, b6cc63d): Reworded the TrxReport comments in Scripts.Tests.Unit/Integration csproj to say the hook and CI use xunit's report-xunit-trx and that the platform's report-trx is for runs by hand. Learning: an XML comment in a csproj cannot contain "--" (MSB4025, the project won't load), so CLI flags in MSBuild comments have to be written without their leading dashes. Build after every comment edit, and adapt a reviewer's suggested wording when taking it literally breaks the build.

### 2026-11-29: 78-pytest pre-push step (phase 2, d1d1c02 test, 6259a0d feat, plus a lint-ignore feat)
- The gate is `git merge-base HEAD refs/remotes/origin/main`, the ref the up-to-date guard reads. It is diffed against the working tree. With no base it runs (fail-closed). origin/main doesn't exist yet (nothing has been pushed), so every live run currently takes the fail-closed path.
- The venv stamp `.venv-tests/.requirements.sha256` is written after pip succeeds. The venv is rm -rf'd before each rebuild, so an old stamp can't survive a failed rebuild.
- Gotcha: a venv in the tree gets linted by markdownlint `**/*.md` and yamllint `.`, so both configs ignore `.venv-tests/`, and config-pins checks that.
- Checked-in fakes live in .github/hooks/tests/fakes/ (python3.sh, and venv-python.sh, which the fake venv links to). They are *.sh, so shellcheck and shfmt lint them.
- Python suite timing: 1573 passed in ~48s. A stamp hit takes 48.5s for the step and a rebuild 51.5s.

### 2026-11-29: 78-pytest venv stamp covers the interpreter (chore/standardize-baseline, a35f98f red, c810929 green)
- Stamp `.venv-tests/.requirements.sha256` is now two lines: `requirements-sha256 <sha>` and `python <cache_tag> <hexversion in hex>` from the python3 on PATH. hexversion changes on every release; cache_tag separates implementations; sys.version left out because distro rebuilds change its build date/compiler string. A sha-only (old) stamp is a mismatch by construction.
- Reuse also requires `.venv-tests/bin/python -c pass` to succeed; broken venv python is simulated in tests by linking bin/python to `type -P false` (not `command -v`, which returns the builtin name), so no write-then-exec.
- Fakes: python3.sh answers `-c` code naming hexversion with STUB_PYTHON_ID (default `cpython-312 30c00f0`); venv-python.sh accepts `-c pass`.
- Header says the step is interim, removed by issue #6 after #2 (xUnit migration); config-pins' Blazor-Server/other-repo `#n` rule passes for bare `#6`.
- In this shell `rm` is aliased to gio trash, which fails on /tmp; use `command rm`.

### 2026-11-29: config-pins exemptions are per file, per pin (chore/standardize-baseline, tip 1b3bcee; docs 82b5c9d)
- A folder exemption (docs/adr/) was rejected because it would silently cover future ADRs. Each of the Sandcastle, .sandcastle/, check_owned_files and re-Apply pins now has its own *_EXEMPT array, listing only the files verified to hit with `git grep -lF <word>` on the merged stack. A still_named pin fails on a stale entry, and skips entries a later branch adds until they are tracked.
- To test a pin's real exemption list, wrap the pin in a function and run it with ROOT set to a scratch `git init` repo holding one planted file. This also checks cross-pin cases: another pin's exempt file must still fail.
- shellcheck 0.11 raised SC2319 on unrelated `[[ ]]; result $?` lines once a top-level `X="$(mktemp -d)"` was added. Putting the scratch setup inside a function made the warnings go away.
- The port (e9e7e24) and phase 2 both edit the .sandcastle/ pin. Writing the port's entries into phase 2's list makes the resolution "take phase 2's side" (`--ours` in a merge). Turn rerere off (`-c rerere.enabled=false`) in throwaway stacks, so a resolution recorded there doesn't leak into teammates' rebases.
- Q6 B: the personal email is gone from the docs. SECURITY.md uses only private vulnerability reporting. Conduct reports go through the same private advisory form with a [Conduct] title, because GitHub has no DMs.

### 2026-11-29: integration plan revised for the #11 fold (chore/integration-plan, 11596b2, rebased on 60da47c)
- Q14 A: #11 merged as 60da47c with phases 1, 2, 5 and 3. Phase 5 was folded in because zizmor raised dangerous-triggers on squad-heartbeat's pull_request_target; phase 3 because the Test Suite needs CONTEXT.md. The order now is #13 (port), then #15 (plan), then #16 (phase 4). The ruleset is squash-only with strict up-to-date checks, so each PR rebases after the previous merge.
- After a fold, also look for statements that depended on the old order, not just "pushed" wording: ADR 0014 now describes the port before #13 lands, the plan's ADR links now resolve, and the CONTEXT.md failure is gone.
- A fresh worktree has no node_modules, so run markdownlint from another worktree's node_modules/.bin. A `dotnet test --filter` on the MTP projects works (AdrLink: 11 tests).

### 2026-11-29: Post-merge review of #24 (Aspire 17, 9588144): APPROVE
- The AppHost on Aspire 17: Microsoft.NET.Sdk + Aspire.Hosting.AppHost + Aspire.Hosting.Dotnet (all 17.0.0), with `AddDotnetProject(name, "../UI/UI.csproj")` returning `DotnetProjectResource` (namespace Aspire.Hosting.Dotnet). The ProjectReference to UI stays so UI builds first.
- Learning: Aspire's MSBuild diagnostics (ASPIRE012, the obsolete Aspire.AppHost.Sdk) are NOT promoted by `TreatWarningsAsErrors`. Only `-warnaserror` / MSBuildTreatWarningsAsErrors promotes them. CI (ci.yml) and the pre-push 40-build hook pass `-warnaserror`, so they catch them, but a plain local `dotnet build` only warns.
- Learning: CentralPackageManagementTests' `<Project Sdk=...>` regex misses an `<Sdk Name="Aspire.AppHost.Sdk"/>` element. The gate's -warnaserror covers that case.

### 2026-11-29: Fix for #24's post-merge rejects (chore/aspire-cli-dnx-pinned, test 4d7772e, fix 09b4dc0)
- Aspire 17 resolves the build's CLI in `_ResolveAspireCliInvocation` (Aspire.Hosting.AppHost.targets). `AspireCliInvocationMode` defaults to Path, which takes any `aspire` on PATH. `DnxPinned` makes `_AspireCliDnxPackageReference` = `aspire.cli@$(_AspireAppHostPackageVersion)`. The plain `Dnx` mode is unpinned (bare `aspire.cli`). Quick check without a full build: `dotnet msbuild src/AppHost -t:_ResolveAspireCliInvocation -getProperty:_AspireResolvedCliInvocationMode -getProperty:_AspireCliDnxPackageReference`.
- AdrLinkTests.SourceAndTests_AdrNumbersCited_HaveARecord scans src/ and tests/ code for "ADR NNNN", so citing an ADR that is still in an open PR turns the Architecture suite red. A .csproj comment was not flagged.
- Branch policy: `fix/` needs `fix/{issue}-{slug}`. With no issue, use `chore/{slug}`.
- When an expected-message fragment is shared by the old and new messages, the test can't show the message changed. Pick a fragment only the new message contains.
- Don't chain `dotnet test ... | tail && git commit`, because the pipe hides the test's exit code.

### 2026-11-29: #27 APPROVE (ADR 0015) and #36 REJECT
- My miss on #27: I checked "never auto-merged" against dependabot-auto-merge.yml only. pr-automerge.yml squash-merges any ready same-repo PR without arming, including an unarmed Dependabot major once Copilot reviews it. #35 is the fix and isn't on main yet.
- Learning: to check any auto-merge or "held for a person" claim, read BOTH dependabot-auto-merge.yml and pr-automerge.yml (the `autoMergeRequest` branch).
- I rejected #36 for repeating that claim in the plan's merge-order paragraph and in ADR 0015's Consequences. The fix text is in the decision inbox, and #34 must merge after #35.

### 2026-11-29: Revised #38 (blog check prose()), rejected at 88f7467; Wash revises
- Applied Mal's fence opener (a ``` with no other ` after it on the line) and dropped the <code> stripping, with 3 red-first cases. Mal still rejected it: the inherited span regex `(`+)(?!`).*?(?<!`)\1(?!`)` treats a backslash-escaped backtick (\`) as a span opener, so it hides a link that renders. Learning: when revising someone else's parser, mutation-test the whole function against CommonMark edge cases (escapes, unclosed spans), not just the lines the reviewer named.
- If another agent's worktree has the branch checked out, work on a `-rev` local branch and push `HEAD:<branch>` with --force-with-lease pinned to the expected tip. Check `git log HEAD..origin/main` inside the right worktree. My first up-to-date check ran in the main checkout and missed that the branch was behind.

- 2026-11-30: Fixed #88's body count for lockout pr88-dismissed-alerts (head b99cdf0 unchanged): "`SecurityAuditTests` passes 183" became "passes 174 (183 with `SecurityAuditWorkflowTests`)". Learning: a body read with `gh ... -q .body > file` gains a final newline, so `--body-file` stores one more trailing newline than before. Diff the re-read body against the file to see it.

### 2026-11-30: PR #55 round 3, fail-closed blog link scan (dca43d0)

- `cmd < <(a | grep ...)` checks no exit status, so a failed perl or grep reads as "no matches" and the check passes (fail-open). Fix: write each stage to a file in `$scratch`, check `if ! prose ... > file`, and for grep fail on `(($? > 1))` (1 means no match). `-z` NUL output survives a file; command substitution would drop the NULs.
- Shim tests: put a script named after the tool first in PATH that exits 2 when an argument matches a glob, and otherwise `exec`s `$(type -P tool)`. Use `type -P` rather than `command -v`, because on this machine `grep` is a shell function (a ugrep wrapper). Each case asserts exit 1 and its own message.
- Mutants that read grep's status 1 as failure break 15 and 21 existing cases, so the existing suite pins the `> 1` threshold.
- `rm` in this shell trashes through gio and fails under /tmp; use /usr/bin/rm. A push can fail on a transient DNS error; retrying it reruns the pre-push hook.

### 2026-11-30: PR #55, local Opus review follow-up (027b5c8 red, e4d3e17 green)

- Listing files with `find | sort` into `mapfile -t` splits a name on its line breaks. Use `find -print0 > file`, then `sort -z -o file -- file` and `mapfile -d '' -t`, checking each status. `sort -o` with the same file as its input is safe.
- If work files sit inside a scratch git repo, `git add -A` tracks them. Scope it to the path you mean (`add -A -- docs/blogs`).
- When a tool fails, the closing message should say to rerun the job, not blame the input. Pin this by asserting the tool-failure message is present and the content-failure wording ("Reword it") is absent.
- Write mutants carefully: my first `sort -z` mutant also broke the find check. Diff the mutated file before trusting a kill. Some checks have no killer in the suite (sort -z on the list); prove them by hand with a shim and say so.
- `perl -n` on a missing file only warns and exits 0, so an unreadable post isn't caught by the perl guard (follow-up #93).

### 2026-11-30: PR #55, local Opus review round 2 (d3d74bf red, 6b95bbe green)

- To shim `bash` itself, write the real bash's path (`type -P bash`, resolved before the shim folder goes on PATH) as the shebang. With `#!/usr/bin/env bash` the shim finds itself and loops.
- A test runner's exit 1 isn't always a content failure. Treat it as a term hit only when there is also a FAIL line; any other non-zero exit is a tool failure.
- A file name the log prints is untrusted: a line break in it can start a workflow command (`::warning::`). Reject names outside `[A-Za-z0-9._-]` (with `local LC_ALL=C`) before anything prints them, and don't print the rejected name.
- `markdownlint` MD038 flags a code span that ends in a space (`FAIL - `). Rephrase it rather than quoting the trailing space.

### 2026-11-30: Phase 6, #107 net11.0 retarget (PR #108 draft; red d5427d3, green 82387d7)

- What net11.0 breaks under AnalysisMode=All with warnings as errors: CA1307 on the char forms of StartsWith, EndsWith, IndexOf and LastIndexOf, because .NET 11 adds StringComparison overloads for them (fix: pass StringComparison.Ordinal, which keeps the old behavior). Also SYSLIB0066: IStartupValidator is obsolete, so use IAsyncStartupValidator.ValidateAsync(ct), which returns Task. ServiceProvider resolves it from the same ValidateOnStart registration.
- The only pins that had to move were Microsoft.AspNetCore.Authentication.OpenIdConnect and Mvc.Testing (10.0.15 to 11.0.0). bunit, Aspire 17 and the rest restore on net11.0 as they are. To check versions, read `https://api.nuget.org/v3-flatcontainer/<id-lowercase>/index.json`.
- Framework pin test: tests/Architecture.Tests/TargetFrameworkTests.cs. Besides the text checks on the build files, `AppContext.TargetFrameworkName` in the test assembly proves the evaluated framework. A guard that is already true (global.json major) can't be red first, so say so in the PR.
- CI needed no change: every workflow uses setup-dotnet global-json-file, and ci.yml finds Playwright under bin/Release with find, not a net10.0 path. The leftover ".NET 10" text is in the README badge, docs/REFERENCES.md and the HomePage stack tile plus its tests.
- A first `dotnet build` stops at the first failing project in the graph, so the dependent projects' errors only show on the next build. Rebuild until clean.
- GitHub can take about a minute after creation to fill in a PR's closingIssuesReferences. Poll it rather than editing the body.

### 2026-11-30: PR #108 local review round 1 (df4583c tests, 3917ec9 red, d4e77da green, fb90b98 docs, merge af6d20a)

- Pin tests that read build files by text should cover every place that can set the property: the root props, every `*.*proj` (not only `*.csproj`), and folders that don't import the root props (`.github/scripts`, top level only so `parity/**` fixtures stay out). File-based apps also take `#:property` directives; match them case-insensitively, with optional indent and spaces around `=`.
- A `TargetFrameworks` plant with net10.0 beside `TargetFramework` breaks restore (NU1202, the 11.0.0 packages have no net10.0 asset). The text tests still read the file at run time, so run the plant with `--no-build` against a clean build.
- One plant script under /tmp with numbered plants and a `revert` case made the 8 red/green runs quick and repeatable; plant all together once on the old head for the "passes before" evidence.
- The branch was 3 commits behind main; the pre-push hook needs it up to date, so merge origin/main (no rebase) and rebuild and rerun everything after the merge (counts moved: Scripts.Tests.Integration 409, Scripts.Tests.Unit 1943).
- check-pr-description.sh rejects a repo-relative ADR path like `docs/adr/README.md` in the body. Name it in words ("the ADR index").
- I didn't record a pre-push-review ledger entry: with no reviewer spawns there was no review to record, and recording one would claim a review that didn't happen.

### 2026-11-30: PR #108 local round 2 (R2-A1, R2-A2), head d677c70

- SDK 11 applies `#:property` from `#:include`d files: ones in a subfolder, outside the folder, matched by a glob, or pulled in by a nested include. Instead of following includes the way the SDK resolves them, the test pins the layout: every `#:include` in a top-level `.github/scripts/*.cs` must name a plain sibling file (no `/`, `\`, `*`, `?`, and not `.` or `..`). Then the top-level `#:property` scan sees everything.
- Plant harness: `/tmp/kaylee-107/plants.sh` applies each plant alone, runs one test with `dotnet test --project X --no-build -- --filter-query '/*/*/Class/Method'`, and reverts on a trap. Print the `total:` line so a GREEN with no tests run can't pass for a real one.
- When you `sed`-insert a backslash, check the line you get: `'sub\\\\Lib.cs'` landed as two backslashes, and it has to be `'sub\\Lib.cs'`.
- `.github/ci/check-pr-description.sh` takes `[<root>]` as its only argument and passes `--terms-only` to config-pins itself. Run it with only the PR_* environment set: passing `--terms-only` makes it the ADR root.
- Final counts: AppHost.Integration 5, Architecture 217, Domain.Unit 30, Scripts.Integration 409, Scripts.Unit 1943, UI.E2E 16, UI.Integration 89, UI.Unit 391. The pre-push hook passed (17 ran, 3 skipped).

### 2026-11-30: #98, check-pr-description.sh fails closed on sort (PR #114 draft; red 79e8b99, green c29659c)

- Same fix shape as #55: sort once inside `matches()` with `if ! MATCHES="$(sort -u <<< "$MATCHES")"`, then the loops read `done <<< "$MATCHES"`. Nothing left that pipes a tool's output into a loop unchecked.
- Shim the sort only on `-u`, so other sorts the script or config-pins might run aren't caught by it. The mutant (bare `MATCHES="$(sort -u ...)"`) is killed by the new case, 79 passed, 1 failed.
- Format with plain `shfmt -d <files>`: the repo's .editorconfig sets the style. Passing `-i 2 -ci` by hand gives a false diff (it drops the space in `> file` and `<<< "$x"`).
- The pre-push hook took more than 3 minutes (17 ran, 2 skipped: actionlint and zizmor are off by default). Run the push in the background and send its output to a log.
- MD041 on a PR body that starts with `## Why` is expected; the repo's PR bodies all start that way, and check-pr-description.sh passes them.

### 2026-11-30: PR #113 final review (records #108's merge), head abbb583: APPROVE

- For a records PR, check against two things: the deferral list in the reject decision (.squad/decisions/inbox/mal-pr-108-...-round-1-...md) and the "Left for follow-ups" line in the merged PR's body (`gh pr view 108 --json body`). Each recorded item should match an entry on that list. Items beyond the list are fine if they are accurate.
- "Annotated, not rewritten" means a dated "Done on" or "Resolved on" line, or a "Fixed in #N" note, after the original text. ADR Status lines and ADR-index rows are status metadata, and updating them is normal. A phase row's dependency cell becoming "done" follows the 6a/#36 precedent.
- A "pins LangVersion to the SDK major" gap counts as closed by "no build file or #:property sets LangVersion" plus "TargetFramework matches the SDK major". The language is then the TFM default, which is what D8 asked for.
- Quick integrity checks: compare `git diff <base> <head>` with the review's diff.patch and `gh pr view --json body` with pr-body.md. Then run check-pr-description.sh from the worktree with PR_NUMBER, PR_AUTHOR, PR_TITLE, PR_BODY and PR_COMMITS (`git log --format=%s base..head`) and no arguments.

- 2026-11-30, PR #114 (#98) local round 1: Mal's A1 asked that the exit-code contract in check-pr-description.sh's header and the test file's contract bullet name every exit-1 path, including a failing grep or sort and a scratch repo that can't be made. check-blog-posts.sh:7-9 is the model. Lesson: when a fix adds an exit path, update the header contract and the test's contract bullet in the same commit, and list tool failures as well as content failures. The fix commit is e87aa86, and 01252aa merges origin/main. Tests: 80/0.

### 2026-11-30: #99, check-blog-posts.sh prose() skips the front matter (red c26d6db, green 3a9c470)

- prose() now drops the leading YAML front matter (a `---` on line 1 to the next `---` or `...`) with two lines at the top of the perl body. The ADR-record scan reads the post file directly, not prose(), so it still sees post_title; a fixture pins that.
- check-blog-posts.sh, its test and Scripts.Tests.Unit are repo-own under ADR 0016 (it lists all of `.github/ci/` but coverage-threshold as repo-own), so no port notes. Check the ADR's list before assuming a script is Template-owned.
- `WriteAndCheckPost` takes an optional title (`gh.Pulls[42]["title"]`), so a test can drive the title through WritePost end to end.
- Mutants: removing the two perl lines fails the Theory 2/2 and the shell suite 1; dropping `$. == 1` fails 25 shell cases (every body link after a `---` is skipped); closing on `---` only fails the `...` case. To make a `...` close testable, put a link after the `...` and before the fixture's own `---`, so an unclosed front matter would hide it.
- The pre-push hook refused a branch 1 commit behind origin/main; merge origin/main, then amend the unpushed merge commit's message to add the Co-Authored-By line before pushing again.
- Known gap noted in the PR: a post whose first line is `---` with no closing line has all its links skipped. ReleasePost always closes its front matter.

### 2026-11-30: PR #106 revision 3 (successor to Simon and Zoe after River b2a1a31b and Mal 70b55c87 REJECTs)

- Never evaluate an inherited variable in bash arithmetic: `$((X+1))` and `((X <= 2))` run `$(cmd)` inside an array subscript
  (`BASH_VERSINFO[$(touch pwned)]`), and `-1`/INT64_MAX slip under a bound. A `case` string match (0->1, 1->2, else stop with a
  constant line) fixes both; the stop line must never echo the value.
- A string-match counter needs a test of each step: the three-deep case sets 2 itself, so mapping 1->1 (B7) survived until a
  two-deep case read the exported depth through a stub `mktemp` that records `printenv` and fails, stopping the run at its first guard.
- An inherited env var is auto-exported, so deleting `export` (B6) only matters at the top level; check `printenv` there.
- A check that guards against recursion must END the run on failure, or B6+N3 still hangs in a later case (X7 proved it: FAIL
  reported, then rc 124).
- Running a case with TMPDIR under the suite's own file makes "stops before its guards" checkable (a bound moved after the trap exits 1).
- Mutant runners that apply sed pairs sequentially shift line numbers after an `r` insert; delete first, then insert, or put both in one pair.
- Adding an early-exit case masks older controls (X3/X4); keep the old controls by also deleting the new case (X3b/X4b).

### 2026-11-30: #94, config-pins.test.sh fails the pin whose git grep fails (red b31dd26, green 442e497)

- One-line status check per helper: `hits="$(git grep ...)" || grep_failed $? <opts> "$text" || return`. grep_failed returns 0 on status 1 (no match), else names the grep on stderr, counts GREP_FAILED and returns 2. Only `--terms-only` exits 2 on a grep failure. check-blog-posts.sh already treats any exit but 0 (or 1 with a FAIL line) as a tool failure, so it didn't change.
- Shim git by `[[ "${3:-}" == grep ]]`: every config-pins call is `git -C "$ROOT" grep`, so init/add pass through to the real git.
- Prefix assignments on a function call (`ROOT=x PATH=y "$helper" ...` inside `$(...)`) avoid shellcheck SC2030/2031, which a `( PATH=...; f )` subshell triggers.
- The end-to-end assertion counts FAIL lines == stderr grep errors, not "0 passed", so a passing non-grep check (#123's possible pins_intact) doesn't break it. Per-helper cases are what kill the per-helper `|| true` mutants.
- I dropped the full-mode exit 2: nothing could test it without running the suite inside itself, and full mode's callers only check for a non-zero exit.
- Mutants on a `cp -a` copy of the worktree: the copy's `.git` file still points at the worktree, so git grep works there. Fix sed mutants so the file still parses: an empty summary line means a syntax error, not a kill.
- Follow-up: check-pr-description.sh reports any non-zero config-pins exit as a term hit.
- Slip: I used a python one-liner to edit a .sh once. .claude/rules/script-edits.md says to use Edit/Write.

### 2026-11-30: PR #120 local round 1 (F1, F2), red fd6ff56, green 4be58b3, head aeec07e

- A skip that can run to the end of the file fails open. When a reader skips a region, decide what happens if the region never closes, and make that fail closed.
- Mal overruled the `...` closer from the issue: close only on what the writer emits (ReleasePost writes and reads `---` only), and fail on anything ambiguous.
- To report a post fault from perl, use distinct exit codes and branch on them at the call site. I used 200 and 201, not Mal's suggested 3. A perl `die` exits with errno (EINTR is 4, ESRCH is 3) or falls back to 255, and a signal gives 128+n (at most 192), so a low code could make a real perl failure look like a post fault. In `perl -n`, `END { $? = 200 if $front }` sets the exit status, and an `exit 201` in the loop must clear `$front` first, or END overwrites it.
- To keep the post-fault path apart from the tool path, assert that the output names the post and the fault, and contains neither "perl failed" nor "A tool failed".
- To run mutants on a block, a small perl script that rewrites the saved original works better than sed. Check `git diff` for each mutant before trusting the kill.
- `ReleasePostTimingTests.SanitizeAndRebase_FindingCode_StaysLinear` is a flaky timing ratio: it failed 1 run in 3 locally. Rerun it before blaming the change.

## 2026-11-30: add-secrets.sh r2 revision (after River REJECT, decision 7632cfd9; took over from Zoe under lockout)

- Outcome: GitHub_Secrets/add-secrets.sh now rejects, in its single check pass and before any gh call except `auth status`: a line with no '=', an empty key, a key not matching ^[A-Za-z_][A-Za-z0-9_]*$ (covers `export K=V`, `K = V`, ` =V`, CR in the key), and a value that is empty or only '=' after quote stripping (covers `KEY=`, `KEY=""`, `KEY="=="`, and padded base64 like `TOKEN==`). Errors give file and line number only. Removed the set-loop "Skipping malformed line for key" path, which echoed the key (which could be the token). Added a bash 4.4+ guard at the top.
- Learning: a "has '='" check is not enough for a secrets file. A pasted base64 token ending in '=' or '==' passes it, and its text becomes the key (printed or sent as a secret NAME). Validate the key's shape AND the value's emptiness, and never echo a key from an unvalidated line.
- Learning: parse key/value in the check pass with exactly the same expansions as the set loop, so the two can't disagree.
- Behavior change: a file with `KEY=` lines (Zoe's mixed.env) now fails as a whole instead of skipping those keys. With those lines removed, the gh call logs match Zoe's runs exactly.
- Test kit: /tmp/kaylee-addsecrets/run.sh (env -i harness), sandbox and out/ in /tmp/kaylee-addsecrets. Backup at /tmp/kaylee-addsecrets/add-secrets.sh.r2.
- Still open, out of scope: a value with a trailing CR (CRLF file) is still set with the CR included.

- 2026-11-30, PR #126 (#94) local round 1 (Mal 39a53e62): red 59705fc, green e2d555b, merge 918b433.
  - When a helper gains a new non-zero return (2 for a failed tool), check every caller that scores its exit. "$((! $?))" on a negative case turns the new return 2 into a pass. Score "$(($? != 1))" so only a real hit counts.
  - The test: rerun each group in a subshell under the failing shim, and require passed=0 with failed >= 1.
  - A new exit status is half done until every caller reads it. check-pr-description.sh got the check-blog-posts.sh pattern: exit 1 with a FAIL line is a term hit, any other non-zero exit stops the run with exit 1 and no Reword.
  - To test a script's own call to `bash`, put a bash shim on PATH and invoke the script with "$(type -P bash)", so only the inner call reaches the shim.
  - Check claims in the PR body against the code. `ran()` in lint-edited-file.test.sh does decide passes; it fails closed only because an empty count matches no expected count.

### 2026-11-30: PR #115 body rewrite (Mal decision 7fa340a6)

- Rewrote the #115 body for head 95e49bf: 72 tests and 56 helper cases (confirmed by a test run), the HOME line corrected (HOME is the folder given, which must exist, not one that doesn't), and the review-round isolation added (deadline, hooks off, https refused, per-run temp HOME and working folder, symlink-resolving checkout guard, refused env names, closed proxy, heredoc rule).
- Learning: a wrapped line can't start with `#2`, because the "only headings start with #" rule catches it. Write "Issue #2" instead.
- Learning: give each count the commit it was measured at (44cdb60 vs head). Don't restate old figures as current ones.
- Checks: check-pr-description.sh exit 0, no line at or over 200 columns. markdownlint only reports MD041, which every PR body has.

### 2026-11-30: PR #132 r3 (River REJECT 26ee091f, took over under lockout): red e647555, green 5d0b603, merge 3541353

- Outcome: on UsesTestEnv, `CannotEvaluateExactly` (replaces HasUnresolvedOperand) makes a name Condition unevaluable when the operand or name is not printable ASCII (operand also `$@%`), a StartsWith/EndsWith where any ICU culture differs from ordinal (or no cultures: invariant mode), or an ==/!= operand that reads as a number or boolean. Parity cases 58-63.
- Learning: probe MSBuild directly (`dotnet msbuild` on a tiny .proj) under several LANG values. .NET picks the ICU culture from LANG even when the OS locale isn't installed. Found: StartsWith/EndsWith are culture-sensitive even for ASCII (da: 'Aardvark' doesn't start with 'A'; cs: 'Ch'), == is numeric/boolean-aware ('1.0'=='1', 'On'=='yes', NaN!=NaN), and == folds case with OrdinalIgnoreCase (Kelvin sign != 'k', but Python-style lower says equal).
- Learning: the project NAME side matters as much as the operand: a soft hyphen in the name fails open just like in the operand.
- Learning: overlapping guards hide each other from mutants (the culture check subsumed the name check for StartsWith/EndsWith); add a row on the path only one guard covers (Contains).
- Learning: a branch checked out in another worktree: add the worktree on a new local branch at the same commit and push with `HEAD:refs/heads/<branch>`.
- Parity expected.stdout is exact bytes, so warnings with absolute paths need --list (stderr regex) cases.

- 2026-11-30 PR #115 body r2: a body-only fix for a reviewer's "missing statement" rejection goes beside the claim it qualifies (the Processes.Run bullet), checked with check-pr-description.sh using PR_* env from `gh pr view --json`.

## 2026-11-30 — #132 fail-closed UsesTestEnv opt-out (Copilot thread on DiscoverTests.cs:127)

- Learning: on a secret opt-in, "count an unevaluable Condition as not holding" is only fail-closed for opt-ins. On an opt-out it fails open, because skipping it leaves an earlier or inherited true in effect. Carry the uncertainty through last-wins and inheritance resolution: any declaration that may apply with an inexact Condition forces false, whatever its value or position. Only a Condition that exactly fails to hold exempts it.
- For a fail-closed property, resolution must read the whole inherited chain, not stop at the first value. Stopping early hides an inherited opt-out under a csproj true (parity case 66 pins this).
- Parity stdout is compared byte for byte, so `--output` cases can't carry warnings that hold absolute paths. Use `--list` cases to pin the warnings and unit tests to pin the values.
- In this environment `rm` goes through gio trash and fails under /tmp. Write output to fresh paths instead of relying on `rm -f`.
- Commit f36b6cb, merged with main as 1ffe93b. Mutant record: /tmp/lr127/fix-kaylee-optout.md.

- 2026-11-30 #142 round 2 (pr-automerge, #125): a record keyed only on time vs the newest round can't tell when a non-round review (merge commit) later covers the head. Fix pattern: tag the record with what it attested (UNREVIEWED_MARKER) and let a stronger state supersede it, including in the duplicate/rival check, or the new record deletes itself. Mutant-test both the "documented" gate and the rival gate; a rival exemption needs its own test (hold vs hold race). Lesson: edit workflow YAML with Edit only, even comment lines.

- 2026-11-30 #147 body (Mal rejected on stale body only): at 6b41e8a 636/636; tool-off counts from TRX, whole project: python3 512 (487 ported + 25 Support), jq 199 (all ported), bash 368 (345 + 23). Learning: a tool-off PATH is easy as a dir of symlinks to every PATH entry minus one name, then `PATH=<dir> <abs dotnet> test --no-build`. Learning: `gh` in a scratch clone of a local repo has no GitHub remote and fails quietly inside `$(...)`, so check-pr-description.sh ran on empty fields; run gh with `--repo` and echo the fields first.

- 2026-11-30 (#145/#123): A readonly -f function's later redefinition prints "readonly function" and is refused, but without set -e the run continues and exits 0. Word such comments as "refused, original keeps running, doesn't fail the run", never "fails loudly". Verify with a plant in a scratch `git worktree add --detach`; in this environment `rm` goes to gio trash and fails on /tmp, so use a fresh dir name.

- 2026-12-01, PR #159 round 2 (#83), commit 374a814: a test harness for a script that two jobs share has to run each case as the job that really runs it (GITHUB_JOB, context.job, event name), checked against the jobs' `if:` expressions. Otherwise a mutant that branches on job identity passes. Back it with a static allowlist of every process.env name and context member the script reads, so a new read of the run's identity fails even when the harness sets it correctly. Mutate copies of the whole `.github` folder, not just the workflow: some node tests read sibling workflows. `rm` is aliased to gio trash, which fails under /tmp, so use /bin/rm.

### 2026-12-01: PR #143 round 3, metrics container fsmonitor escape (took over from Zoe)

- A container that runs as the runner's uid with the workspace read-write can plant `core.fsmonitor` in .git/config. actions/checkout's post step (`git submodule foreach --recursive`) then runs it on the host, holding ACTIONS_RUNTIME_TOKEN. The fix is to mount no part of the workspace. Copy the workspace with `tar --exclude=.git` into RUNNER_TEMP and mount the copy read-only. Mount an empty RUNNER_TEMP report folder writable.
- The dotnet/samples metrics action (acb39ce) writes CODE_METRICS.md only at its `-d` and reads no git metadata. So `-d` is the writable report folder, with the copy mounted read-only inside it. `-w` points at the copy, so the report paths stay the same.
- Behavioral test pattern: a fake `docker` (Workflows.Tests/Fakes/PlantingDocker) plants into every mount not marked readonly. Then the test runs real `git submodule foreach` with a token. This reproduces the escape without a runner.
- The auto-mode classifier denies building a third-party image locally. Real-docker checks with local alpine and a wrapper that swaps the image are allowed.
- Green 6d31abe. The ADR 0016 addendum is on Application_Factory#226.

- 2026-12-01, PR #165 r1 revision (head 7053b48): removed Assert.SkipWhen from LinkFakeShfmt (#2 bans Skip in changed test projects); body now gives TRX Counters (Unit 3133, Integration 641, Workflows 863, all passed, notExecuted 0) and ticks the shfmt v3.14.1 and green-CI boxes citing run 46676979073. Learnings: in this shell `rm` is aliased to gio trash, which fails on /tmp, so a `rm -rf dir && loop` chain silently skips the loop and leaves stale files; write each rerun to a fresh, SHA-named folder. The pre-push hook refuses a branch behind origin/main, so fetch and merge right before pushing. .github/hooks/pre-push.d/ is not Template-owned (ADR 0016), so changing it needs no #226 port note.

### 2026-12-01: PR #168 round-1 revision (#163, stalled auto-merge)

- Pinned `autoMergeStalledFor`'s StatusContext branch with a test where a status set 7 minutes ago (check 9, armed 10) merges and the notice reads "at least 7 minute(s)". The `check.completedAt`-only mutant now fails, because a status has no completedAt and the time becomes NaN.
- Pinned the MERGEABLE check with a `mergeable: "UNKNOWN"` + CLEAN case in the "isn't CLEAN and MERGEABLE" test. `skippedArmed` asserts the skip line, so the mutant fails even though the later merge check would still stop the merge.
- Learning: when a PR branch is checked out in another agent's worktree, work on a local branch and push with `HEAD:<branch>`. Rename the resulting merge commit to the PR branch's name before pushing, because its subject goes into the PR body's Commits list.
- Learning: pr-automerge is Template-owned (ADR 0016). Its port note is a comment on Application_Factory#226; I edited the existing #168 comment rather than adding a new one.
- Head 03737ed. Node suite 472 pass; PrAutomergeJobsTests 7 pass. Evidence is in /tmp/kaylee-168.

## 2026-12-01 — #175 Claude-only reviews (PR #176, draft)

- Removed every Copilot path from claude-review.yml (gate step, sha/base outputs, noted.txt) and pr-automerge.yml (ask/request/count/remove-label code). PR Auto-Merge now adds review:claude itself when no Claude review covers the head; a thread Claude Review didn't open (Copilot's included) holds at exhaustion.
- Learnings:
  - Every Claude review is paid, so loops of 4+ Claude reviews hit the #100 cap. Tests converted from Copilot fixtures need cap-aware expectations.
  - callInClaude reads label events, so a "reads events only at exhaustion" test needs review:claude already on.
  - A regex strip of `noted: [],` left a trailing space that dotnet format caught at pre-push. Grep for " $" after scripted C# edits.
  - Workflows.Tests reads files from RepoRoot baked in at build, so build a scratch copy before running mutants with --no-build.
- Results: Node 371/371, Workflows.Tests 785/785, 12 of 12 mutants killed (/tmp/kaylee-175/mutants.txt).

- #175 scope add (PR #176, commit d8efd5b): `review:changes` on PRs held by unresolved threads. At an exhausted loop, Claude's leftover threads move to one follow-up issue (marker `<!-- pr-followup:#PR -->`) with one "Tracked in #N" reply each, then a resolve. Person threads still hold. All writes use GITHUB_TOKEN with issues: write on both jobs; no PAT call was added. Node 383/383, Workflows 785/785, a second set of 14 mutants all killed.
- Learnings:
  - The Edit tool turns a `​` escape into a literal zero-width space in the file. Use String.fromCharCode in YAML-embedded JS and grep -P "\x{200b}" after edits.
  - A test fake for github.graphql must route `mutation` queries apart from reads.
  - A follow-up-issue reply by github-actions has the opener's own login, so unrepliedClaudeThreads must count it as a reply explicitly.

- 2026-12-01 #176 round 1: built Mal's three fixes test-first as local commit bc56b92 (node 390/390, Workflows.Tests 785/785, 8 of 8 mutants killed; evidence in /tmp/kaylee-175/mutants3.txt). The push was rejected because Zoe had already pushed d544e2e for the same round under reviewer lockout, so I didn't push. Learning: before revising a PR after a REJECT, check the remote branch and `git worktree list` for a lockout reassignment. To test races, run two evaluate() calls in a shared fake world with meeting barriers, and release a meeting when a run ends so it can't deadlock.

- 2026-12-01 #176 pr176-ai-r1 (242dbee): before its PAT add of review:claude, callInClaude now reads the PR again (the PAT's add is the owner's, so it can restart an exhausted loop). A refused auto-merge turn-off fails the run only while auto-merge is still on. The pytest map marks the cases #175 removed as DROPPED, and a test checks every mapped case exists. Learnings:
  - mergeIfReady reads the PR twice before judging it, so a callInClaude re-read is the third snapshot in the test.
  - Three paid reviews hit the cap whenever the loop is exhausted, so assert the logged reason to tell exhaustion from the cap apart.

- 2026-12-01 #176 round 2 for Claude's review (0801cae): a closed follow-up issue is now reopened when new threads are listed on it. Bullets escape & < >, and the marker counts only on the first line of the body. Added non-target-PR tests, a stronger ResolvedThreads test, and SECRETS/PROCESS docs for the disarm job. Learnings:
  - Model text that goes into a GitHub body needs the same escaping as quoted(), or it can forge markers.
  - Match a marker only at a fixed position.
  - In this shell, `rm` is aliased to gio trash, which fails under /tmp, so scratch cleanup must use /bin/rm.

### 2026-12-01: PR #188 (#69) revision after Mal's round-1 REJECT (successor to Zoe)

- TrimBlankLines (.github/scripts/ReleasePost.cs) now drops a leading line only when it holds just spaces and tabs (`Trim(' ', '\t')`), matching CommonMark and SanitizeMarkdown mid-document. End trim keeps Py.IsSpace so an all-whitespace body still says "No PR description was provided."
- New theory in ReleasePostTests.Lint.cs: NBSP, \f, \v, U+0085, U+2028, \x1c and NBSP-then-spaces before `    code` render as a paragraph (body unchanged; the NBSP+spaces case keeps two trailing spaces via TidyLines MD009). All 7 failed before the fix; scratch-copy mutant restoring Py.Strip fails exactly those 7.
- Lesson: the Edit tool turned ` `/` ` escapes in new_string into literal characters, breaking the C# literal; fix with perl and check with `grep -P '[\x80-\xff]'`.
- Tests: ReleasePost 774/774, parity 414/414, Workflows.Tests 792/792. Head 773ff8a; PR body updated, passes check-pr-description.sh; still draft.

- 2026-12-01 PR #192 (closes #189, successor to Zoe after Mal r1 REJECT): made .github/ci/check-pr-size.sh fail closed (exit 2) on an INDEX it can't read (no header, unknown row, file before piece, unknown or out-of-range batch, rows after excluded/held headings, empty) and on 0 pieces while a changed file isn't Copilot-excluded (git diff --name-only BASE...HEAD, core.quotePath=true, compared to INDEX's excluded rows). Tests first in PrSizeTests (9 INDEX cases red at 1843f7c; failing-step and no-INDEX tests pin their messages). 12 mutants on a scratch copy all killed; a no-header fixture needed two piece rows so the file-before-piece guard didn't mask the header check. Commit 9c4f225, merged origin/main as 228c399, pushed; Workflows.Tests 862/862; body has Review rounds row, still draft.

- 2026-12-01 PR #192, River's security Low: a failed diff step's log in check-pr-size.sh now follows #165's NotALogCommand/ForLog (sed: `##[` -> `#\x23[` globally, `./` before a line that starts with `::` after blanks). Test with a fake failing step (fails at 1843f7c); 4 mutants killed (the `/g` one needed two `##[` on a line). Commit 63355ec, merged origin/main (#191, #194), head 7d14c07; Workflows.Tests 856/856; Review rounds row added; still draft.

- 2026-12-01 PR #195 (#8, python3 to node in the hooks), successor to Zoe after Mal's r1 REJECT. Fixed at 673fea1: the helpers need node 14.18, or 16 or later (require's node: prefix; 15 never has it), now checked first in node_run with the version named; every message and comment says so; real node 14.17/14.18/16.0 in docker confirmed. pre-push.test.sh runs the BSD script(1) branch through a stub that fails --version and wraps util-linux's script -c, and says CI never runs a real BSD script. 11 mutants killed on scratch copies. Body has the Review rounds row; still a draft, re-review pending. Learned: a stub node that execs the real one with --require of a process.versions override tests a version check without old nodes installed.

- 2026-12-01 #7 part A, draft PR #198 (head fd1c2bd): merged origin/main (#191, #192, #195) with no conflicts. Part A was 11 Claude Review pieces, because notes.jsonl was 206 KB. StepRecordings.MaxKept dropped from 16 KiB to 4 KiB, and parts over that are kept as SHA-256 and length. Re-recorded from the unchanged Python, and checked that only parts over 4 KiB changed. notes.jsonl is now 38 KB and the PR is 6 pieces. A new test (written first, and red before the change) holds each recording to the diff step's MAX_PIECE_BYTES. Reverting MaxKept to 16 KiB on a scratch copy fails 4 ReviewNotesTests, so that mutant is killed. Results: Workflows.Tests 943/943, Scripts.Tests.Unit 3213/3213, parity 620/620, all 8 .github/ci/tests suites pass, and actionlint, zizmor and yamllint are clean. Processes.Run keeps python3 (setsid) until part E, since the tests still run all six heredocs. The PR body asks part B whether to match the three Python-traceback recordings (check git error, resolved failed read, resolved timeout) or exempt their stderr. Learnings: a stale ignored .venv-tests/ left in a worktree after #6 fails pre-push markdownlint, because #6 removed its .gitignore line, so delete it. In this shell `--filter-class` needs a wildcard that matches the class name (`*ParityTests`).

- 2026-12-01, PR #198 (#7 part A), Claude Review finding: the recording size test compared raw .jsonl bytes with MAX_PIECE_BYTES, ignoring the "+" per line and the diff/hunk headers, so notes.jsonl (39,697 bytes) still split. Fixed in 02088d8: the test runs claude-review.yml's own diff step (DiffRepo.Split) on the recordings added as new files and fails when INDEX lists one "(part n of m)". notes.jsonl was brought under the bound by leaving the `Workflows.Tests.` namespace out of each recorded test name (StepRecordings.TestName), down to 38,337 bytes. Red first, then green. Both scratch mutants were killed (padding to 39,800; MAX_PIECE_BYTES 38,500). PR is now 7 pieces (was 6; notes.jsonl now packs whole). Thread replied and resolved. Learned: to measure a diff piece, run the real diff step rather than modelling its overhead. When re-recording after changing the test key, delete the old .jsonl first: Write only drops the earlier lines under the new key.

- 2026-12-01, PR #198 (#7 part A), Claude Review (2): JsonElement.GetString(), JsonProperty.Name and NameEquals throw InvalidOperationException on an unpaired surrogate escape ("\ud800"); Python's json accepts it. Fixed in e69ea54 with PyJson.Text/PyJson.Name (GetString, falling back to decoding the raw token escape by escape), used for every string or key read in claude_review_steps.cs. A notes section holding a lone surrogate still fails in both (Python section.encode(), .NET strict UTF-8), but stderr differs, so it is not recorded. Recordings now live one file per test method under Recorded/<step>/ (StepRecordings.FileName) so none outgrows one 40,000-byte diff piece. 7 pieces; Workflows.Tests 968 and Scripts.Tests.Unit 3213 pass. Lesson: JsonNode can't write a lone surrogate, so write raw JSON text in tests.

### 2026-12-01: #7 part B, PR #203 (draft)

- Ported claude-review.yml's `check` step (merge-from-main) and `resolved` step to claude_review_steps.cs. Both are wired through the base's build with `has <step>` and fall back to the Python. Head 1b1b1d1, 7 pieces.
- The merge-from-main job now builds the base's script with the review job's three build steps, word for word, each with continue-on-error. Its timeout went from 15 to 25 minutes.
- #201 was real: Gh.Run waited on gh's exit with a deadline, but not on its pipe reads. A fake gh with FAKE_ORPHAN showed the hang. The fix is Task.WhenAll(exit, stdout copy, stderr copy).Wait(timeout).
- Owner question still open: must traceback runs match stderr byte for byte? Until it's answered, three runs hold only exit code, stdout and files to the recording: Check_WhenGitErrors, ResolvedStep_AFailedRead and ResolvedStep_AHungRead. Their stderr has a droppable check, Steps.AssertTheSameError, which only requires the same error type name.
- Lesson: the first round of mutants found three Python behaviours the tests didn't pin. Python's text mode turns a `\r` in git paths into `\n`, the comment cut counts code points, and the thread sort compares code points. A Python-recorded test now covers each.

- Q31 a applied to #203 (head 2561395, still 7 pieces). Tracebacks only: the 3 traceback runs hold exit code, stdout and files via Steps.RunStepWithATraceback, with no error-name check. StepRecordings.ExemptStderr fails any run whose recorded stderr isn't exactly one traceback.

- 2026-12-01 PR #202 (#190), successor after River's final REJECT at 5bafcb3: check-pr-description.sh's Review rounds fence is now CommonMark's. It records the opener's character and run length, closes only on up to 3 spaces, the same character at least that many times, then only whitespace, rejects a backtick opener with a backtick in its info string, and a fence never closed runs to the end. Added 14 tests first (9 red). The suite is 243/243 under gawk, gawk --posix and gawk --traditional. Killed 6 scratch mutants (length, character, trailing text, indent none/any, info backtick). Fix cc9ffe5, merged origin/main as d6099bd, pushed. The body got the Final row, row 2 Approved at 5bafcb3 and a Kaylee round 2 clean row. It is 2 pieces and still a draft. Live #202 and #206 pass; #203 fails on its known old header. Learned: the shell's rm safety check blocks `rm -rf` inside a function, so use a fresh mkdir per mutant.

- 2026-12-01, PR #206 (closes #204) round 1 fix after Simon's REJECT at 137a8b9, pushed as 213d331, still a draft. When a PR's title names a forbidden term (WritePost checks the title as given and its README row with the pins), the post, its file name and its README row use "PR #<n>" (file `<date>-pr-<n>-pr-<n>.md`), with a warning. A removed line keeps its fence marker only on a real fence (tilde, or a backtick run with no later backtick). Added tests: the title (plain and split by an HTML comment), #165's real fixture path, the false fence, and Simon's sibling-post probe. The scratch mutants for no title check, the old fence regex, no docs/blogs links and title-only were killed. Row-only survived; the two checks are equivalent in practice. Run 46822241331's 10 summaries were all kept, and 74 posts pass check-blog-posts. The body now says 11 posts are owed and up to 5 may go without a summary (#195, #196, #198, #205, #206). Diff is 1 piece. Lesson: check-blog-posts reads docs/blogs/README.md, so a title fix must cover the index row and the slug, not only the post.

- 2026-12-01 #7 part C (diff writer), worktree ~/github/wt-7c-kaylee, branch chore/claude-review-python-to-csharp-c, nothing committed or opened. Recorded the diff step's 123 runs (88 test methods) from the unchanged Python, wired `has diff` with the Python fallback, and restored two determinism fixes from part A's first commit that its rework dropped: sorted SHIM_DIR/stems.N lines and fixed GIT_AUTHOR_DATE/GIT_COMMITTER_DATE in DiffRepo, plus a relative symlink in the context test. Recordings replay stably (104/104 twice). They total 863 KB and the PR is 28 pieces before any C#. Even with no hashed-part runs and no pr.diff it's about 341 KB (around 9 pieces). So I proposed a split to the lead before porting. Lesson: measure the recordings' piece count with check-pr-size.sh on a commit-tree commit (a temp GIT_INDEX_FILE) before writing the port.

- 2026-12-02: #7 part C1 opened as draft PR #210 (head d6da5cb), tests only. DiffParityTests: 41 methods, 46 runs (40 small, 6 at the real limits), recorded from the unchanged Python. Parts over 4 KiB and pr.diff are kept as SHA-256 and length. 8 pieces. 151 mutants run, 147 killed. Survivors: PA2 (unreachable, Q32), PA3 and CX7 (equivalent), USERS_TIMEOUT (C2's defaults test must pin it). Lesson: one production-limit run per limit is needed to kill its off-by-one mutants, so 2–3 runs were not enough.

- 2026-12-02 PR #212 (closes #200, Zoe's 1st backup), draft, head ef87669, 1 piece. The claim was real: release.yml's and backfill-blog-posts.yml's check step failed the whole summarize job on a zero-turn error result (num_turns != 1 came before the error skip). The sweep found three more: an error result with no init event, a zero-turn success, and a stream cut mid-line by the call's timeout or kill (jq -s couldn't read it). The fix makes jq read line by line (jq -R -s, try fromjson), runs every tool check on the readable lines first, then checks num_turns > 1 (fail), then skips bad lines, no result and error results; a good result with no init event still fails; a good result that isn't one turn skips. Deliberate change: a malformed line with exit 0 now skips instead of failing, and the PR body says so. Budget logic is unchanged. Tests: the Skipped theory covers 15 endings over both workflows with PRs 7 and 99 around PR 42, pinning each warning; a new end-to-end claude-then-check test covers timeout 124 and kill 137 with a hanging stand-in; 13 tests were red on main. All 19 scratch mutants were killed; Workflows.Tests passes 1104/1104. Lesson: a call killed mid-write leaves a cut last line, so a slurping jq turns every timeout into a job-wide failure. Read untrusted NDJSON line by line.

### 2026-12-02: #213 release card and tables vs the #197 pin (PR #215)

- A pin that exempts `docs/blogs` must also allow the blocks ReleasePost copies from a post: `RELEASES` in README.md/docs/README.md, and the first `RELEASES_HTML`/`BLOGS_HTML` in docs/index.html. Exempt only those blocks (`unmatched_but_releases`), never the whole file. Mirror `ReplaceBetween`/`UpdateReadme` exactly: line-start anchor, non-greedy match, first block only in the index, all blocks in the READMEs.
- In a bash self-test, capture `code=$?` right after the call. An `if [[ ]]` before `result ... $?` reads the test's status, which makes every case pass. Running the group under the grep-exit-128 shim (`grep_failed_groups`) exposed this.
- `pull_request` CI tests the merge ref, so a fix on main reaches the docs PR only on a new run. A re-run reuses the old merge SHA. The release docs job force-pushes `docs/release-notes` on every main push.
- PR bodies are checked against the term pins: don't write the D4 word, and avoid words matching the #197 pattern even though it isn't a term pin.

### 2026-12-02: body re-review of #208 (REJECT at b9cae55) and #216 (APPROVE at bb927f9)

- Learning: check claims about a tool against its config or a probe, not a source comment. .yamllint.yml doesn't ignore .claude/agents/, and squad-cli 2.0.0 `init` writes no flat .squad/casting-*.json (`upgrade` does). Both survived three rounds.
- Run `squad init`/`upgrade` probes in an empty scratch repo with HOME pointed at scratch.

### 2026-12-02: PR #216 final-review fix (successor after Simon's REJECT at bb927f9)

- Fix 9c26439: removed the archive's 9 doubled blank lines (8 inner runs from c2045a5, 1 blank last line from nap's join + '\n'). Now 1,296,499 bytes, 10,809 lines. The diff is 9 empty-line deletions, `cmp`-equal to bb927f9's file with those 9 lines deleted. A scratch lint with no ignores reports 0 MD012 (9 before), and every other rule's count is unchanged. config-pins passes 284/0.
- Body: nap.js (squad-cli 2.0.0) archives entries more than 30 days old first (DECISION_MAX_AGE_DAYS, daysAgo > 30) and keeps the rest whatever their size. The 20 KB walk is only its fallback when nothing is old. Its date is the first YYYY-MM-DD in the `###` line.
- Learning: when a defect class is fixed in one PR of a split pair (#208 b9cae55), sweep the sibling PR's files for the same class too. Files moved between PRs mid-review escape the sweep.
- Learning: to change a few lines of a 1.3 MB Markdown file under the Write/Edit rule, Read with offset/limit and use Edit with a heading-anchored old_string, then check against a sed-built expected file with `cmp`.

### 2026-12-02: PR #208 final review (Q52 a): APPROVE at b9cae55

- Round-4 claims fixed. Every body claim verified against cb388a7..b9cae55: path lists exact, 14 pieces, config-pins 295/0 (main 284/0), all mutant counts re-run and matching, privacy counts 0 (two false positives). No must-fix items under Q55/Q57. Advisory: decision ID 92103598 can't be found, so it's dropped from the suggested merge message. Report: /tmp/lr208/final.md.
- Learning: `gh pr view` run inside a `git clone --shared` scratch copy targets the local clone's remote, not GitHub. It prints nothing, so PR_BODY was empty and check-pr-description.sh passed on an empty body. Pass `-R owner/repo` and check the body length before trusting a local description check.

- 2026-12-02 #7 part C2 (diff step port), branch chore/claude-review-python-to-csharp-c2, pushed and held at the 3-open-PR cap.
  - Branch names: a chore/ slug must start with a letter (scripts/check-branch-name.sh). #7 parts use chore/claude-review-python-to-csharp-<part>.
  - Python 3.14.3+ sets tempfile.TMP_MAX to 20, not os.TMP_MAX. gettempdir's probe moves to the next folder on any OSError except EEXIST at the open, and always unlinks the probe.
  - A /dev/full stream returned from a create seam makes a probe write fail with ENOSPC on flush, without needing root.
  - config-pins' hand-back pin matches "handed back" in any tracked comment.
  - The mutant run covered only Workflows *Diff* tests, so accessor mutants that only unit tests pin show as survivors. Run the unit project too.
  - The pre-push-review skill folder and its scripts are gone from the checkout, so I ran rounds by hand with pre-push-reviewer.

### 2026-12-02: PR #223 round 3 (successor after River's REJECT at 4794e09, decision cb7c6694)

- 4aef75a (tests, red first) and 3b58556 (fix): `finalApproval` now lists the SHAs River's Final rows approve, and `riverHolds` needs one of them to cover the head through `reviewCovering`. River's row can still sit anywhere. All 7 mutants are killed. The first-row-only and last-row-only mutants survived until I added a case with two River rows.
- Learning: a boolean "some row is X's" gate loses which commit X reviewed. Carry the SHA and check it with the same coverage rule as the main gate.
- Learning: on Node 24, `node --test <dir>/` loads the directory as a module and fails with MODULE_NOT_FOUND. Pass a glob (`<dir>/*.test.mjs`).
- Learning: `dotnet test <csproj>` with SDK 11 needs `--project`, and `git ls-files` also matches the parity fixture copies of Workflows.Tests.csproj. Use tests/Workflows.Tests/Workflows.Tests.csproj.

### 2026-12-02: PR #237 round 2 (Copilot 40WU, 40Xa at 954416f)

- 2648725 (tests, red first), 6c402e4 (fix), 076235b (40Xa). `Script.Start` replaces `Script.Which` in claude_review_steps.cs for git, gh and the check step's git. It tries each absolute PATH folder, goes on past any start failure, and throws the first errno that isn't ENOENT/ENOTDIR, else the last. Relative folders are still skipped. All 10 mutants were killed, River's S13 included. Workflows 1164, Scripts unit 3507, integration 651, ci sh 8/8.
- Learning: CPython's subprocess (`_posixsubprocess.c` child_exec) goes on past EVERY exec error, EACCES and ENOEXEC included, not just ENOENT. Only the reported error is chosen by errno. Probe with `PATH=bad:/usr/bin python3 -c subprocess.run` before trusting a brief's summary.
- Learning: a git that can't start from the outset makes the diff step's Python traceback at its unguarded ls-tree, and Q31 a exempts that stderr, so the error name goes unpinned. To pin it, break git only after `--name-only`. Re-arm it from an exported bash function (`BASH_FUNC_git%%`), which runs before each of the Python's and C#'s runs and which neither sees. The recording harness restores file content between runs, not modes.
- Learning: a recorded parity test stops at the first run whose C# differs, so record with the fix in place, then stash the fix to show the full recording fails.
- Learning: check-pr-description.sh accepts one SHA per Review rounds row; name the head that holds every fix.
- `post_claude_review.cs`, `Gh.cs` and `SecurityAudit.cs` still use the first-candidate `Which`; possible follow-up.

## 2026-12-02: #7 part D, the answer check ported to post_claude_review.cs (PR #262)

- The branch hook's chore/ pattern is `^chore/[a-z][a-z0-9]*(-[a-z0-9]+)*$`: no leading digit, so `chore/7-...` is refused. #7's parts use `chore/claude-review-python-to-csharp-<part>`.
- System.Text.Json can't stand in for Python's json in a parity port: it refuses NaN and Infinity, and it rejects or replaces lone surrogates. A small scanner (PyValue) with an OrderedDictionary (first place, last value) matched the 71 recordings at the first try.
- .NET's string.Normalize throws on a lone surrogate. Normalize the runs between surrogates instead: no character composes with one, so the result matches Python.
- Python 3.14 words TypeError differently: "cannot use 'list' as a dict key (unhashable type: 'list')". A traceback test should check that the C#'s message is contained in the Python's last line, not equal to it.
- Failing-first with a stub that exits 1 lets the traceback tests (exit 1, empty stdout) pass. Compare the exception message too.
- A mutant runner that edits the script must restore it and `cmp` the file afterwards. A mutant that leaves unreachable code fails to build (warnings are errors), which is not a kill.
- The Edit tool writes ` ` as the raw character, which ends a C# raw string literal. Write such escapes in a regular string with doubled backslashes.

- 2026-12-02 PR #253 R2 (Zoe, decision 4bf09453, lockout successor for Mal/Wash): an ADR must not state an open PR's numbers as settled. Fixed at 2c9533a by dropping #261's byte counts and saying it is open with an 8 KiB margin plus a guard test; settled figures (#223's 153,547, the 131,072 limit) stay. Learned: run `squad lockout submit` from the main checkout, because a /tmp worktree's .squad has no lockout record. The pre-push hook takes over 10 minutes, so run the push in the background.

### 2026-12-03: PR #249 round 2 (successor to Zoe after River's 64ffba9b and Mal's 839c6871 REJECTs at 22bd38c)

- 3f74550 (tests, red first) and 341611b (fix), with main's #269 merged in at 4fbccac. RequiredChecksRule now counts every `**Required checks:**` (in an HTML comment or code block too) and makes more than one a finding; it strips nothing. CheckRequiredChecksDocsEntryTests runs the built entry (exit 0 on this repo's list, exit 1 with PR size left out). `Run_ACommaBeforeTheLastAnd_Passes` pins ", and". E1, R7 and 5 bullet-count mutants were all killed; both probes exited 0 before the fix and exit 1 after. Unit 3625, Integration 653, Workflows 1355.
- Learning: a unit test of a script's Run() can't see its entry file's `return`. Pin the exit code CI acts on with a child-process run of the built entry. `EntryScripts.RunAsync(script, args, cwd, ct)` in Scripts.Tests.Integration does that for any script (#271 can use it). A cwd outside the repo needs a copy of global.json.
- Learning: when a guard reads "the first match", it's safer to count the label anywhere than to strip comments and fences. Stripping errors (such as an inline `` `<!--` `` code span) can hide a second bullet, which is fail-open. Counting only over-reports, which is fail-closed.
- Learning: when another agent's worktree holds the branch, use `git worktree add --detach` plus a local branch, and push with `HEAD:refs/heads/<branch>`. The pre-push hook checks the remote ref's name. `squad lockout submit` needs `--author <name>`.

### 2026-12-03: PR #272 round 1 (successor to Simon after Zoe's 44a21f2b + 3921218a and River's 485121e4 REJECTs at ff492b7)

- 394f273 (tests, red first: 292/56), ce02629 (fix), b6f8169 (main's #270 merged), 69de72e (PROCESS.md), 1960ba3 (tab case). Head 1960ba3: check-pr-description suite 368/0. Of the 45 mutants, 44 are killed and `\n` dropped from the set is equivalent.
- The check's awk trims each cell, and leads River, with JS trim()/\s's set as whole UTF-8 byte sequences in a dynamic regex string (`"\302\240|\342\200\200|..."`), never in a bracket expression. It reads the same under gawk, gawk --posix, C and C.UTF-8. Test each case in all four with PATH awk shims plus LC_ALL.
- Learning: a mutant runner that builds its patterns from source lines silently skips the items at the line ends (no `|` after them). Have it report BAD PATTERN loudly, and count the mutants it ran against the mutants planned.
- Learning: a "set" mutant (one item dropped) finds unpinned old behaviour too. The tab was trimmed before the PR, but no case pinned it.
- Learning: bash `${!name}` indirection trips ShellCheck SC2034 on every variable. Use `declare -A` and `${WS[$k]}`.
- Learning: check `git merge-base --is-ancestor origin/main HEAD` again before committing. main moved (#270) between my first fetch and the fix.
- Before writing a case, check its expectation against the real `finalApproval`, cut from pr-automerge.yml (River's /tmp/river-272-probe/parser.js does this).

### 2026-12-03: PR #272 round 4 (successor to Simon after Zoe's 79a775e8 REJECT, F11, at e0e56a3)

- c162770 (tests: a delimiter row indented 4 spaces, and one indented a tab, under a header and Final row that aren't indented), 5dc8064 (PROCESS.md A2: a record line indented 4+ columns fails). Head 5dc8064: suite 392/0. Mutant C2 (L[2]'s leading spaces and tabs stripped before cells()) gives 390/2, exactly the two new cases. The script was restored and cmp-checked. River's /tmp/river-272-probe/parser.js agrees: null for 4 spaces and for a tab, an approval for 0 and 3 spaces. Pre-push hook: 14 ran, 2 skipped. watch-pr --once: exit 1, no output (quiet).
- Learning: a guard that several callers share needs one case per caller (Zoe's S2 rule). Indenting the whole table only tests the first caller, because the header fails first and hides the delimiter's own path.
- Learning: /pre-push-review merged to main in #276, but it wasn't in my skill list. It also needs pre-push-reviewer subagents, which a squad member may not spawn. Say so in the handover rather than run a partial version.
- Learning: `scripts/watch-pr.sh --once` printing nothing with exit 1 means quiet, not an error. Exit 0 means the session is needed, and exit 2 means it failed.
- Learning: in Review rounds, the Fix commit is the fix's own commit, not the merge of main that follows it.

### 2026-12-03: #268, own time limits for Claude Review's base builds (branch fix/268-review-build-timeouts, PR not opened, cap)

- 7d1a665 (tests, red: 1345 passed / 2 failed), 52276c6 (fix: review-steps build 5, post-script build 3, job 110 -> 120). Workflows.Tests 1347/0. 7 of 7 mutants killed, workflow restored and cmp-checked. yamllint, actionlint and zizmor clean.
- Learning: claude-review.yml has steps with the same names in merge-from-main and review. A text anchor on a step name finds merge-from-main's step first, and that one already has a limit. Scope the scan to the review job (slice from "\n  review:\n"). The remove-limit mutant shows whether the scoping works.
- Learning: to time a step across runs, use `gh run view <id> --json jobs` and steps[].startedAt/completedAt. Confirm from the log that the step did real work and didn't take its early exit.

### 2026-12-03: PR #249 body-only revision (R3 recorded under Q115 1; head stays 86587f5)

- Body edited and applied: Limits, fail-open now lists R3 (R3a, an escaped `\<!--`; R3b, an opener split by a blank line), tracked in #291 with River's SurelyHidden fix. The old "every other fail-open is fixed" line was corrected. Review rounds: Mal's Final row now reads `Approved at 86587f5 (decision b80ba295)`, River's R2 Final row's Re-review is `Rejected at 86587f5`, and a new round-11 River R3 row is pending. main's check-pr-description.sh exited 0. #291 comment: https://github.com/mpaulosky/Auth0_Management/issues/291#issuecomment-7387462092
- Learning: run `gh pr view` inside a repo checkout. From /tmp, the `$(gh ...)` env vars came back empty, and the check still exited 0 on PR_AUTHOR, PR_TITLE and PR_COMMITS that were blank, which was a false pass. Echo the vars, or count them, before you trust the exit code.
- Learning: before `gh pr edit --body-file`, cmp the live body against the copy you pulled, to catch a concurrent edit. A cmp afterward differs only by the trailing newline that `gh -q` adds.

### 2026-12-03: PR #249 final body edit (River approved at 86587f5, decision 79af7aa0; head stays 86587f5)

- Review rounds: River's R2 row moved from Round `Final` to `10`, Re-review `Approved at 86587f5`. Round 11 R3's Re-review went from `pending` to `Approved at 86587f5`. New row `| Final | River | Approved at 86587f5 (decision 79af7aa0) | none | n/a |` added after Mal's Final row. Diff against the live copy: exactly those 3 rows. No `pending` is left, and the only Final rows are Mal's and River's. main's check-pr-description.sh (main at e8096f5) exited 0 with the vars checked first: an author, a title, 48 commits and a 68789-byte body. The live body was cmp-unchanged before `gh pr edit`, and the applied body matches mine apart from gh's trailing newline.
- Learning: when a row's round changes from `Final` to a number, a reviewer's Final row has to be added to replace it. Otherwise that reviewer's approval is missing from the Final rows, which the auto-merge reading looks for.
