## Learnings

<!-- Append new learnings below -->
- 2026-11-28 (F1 red): every test project that hosts repository-file tests references UI.csproj, so before the pnpm fix the tests only compile with an external no-op targets file (`-p:CustomAfterMicrosoftCommonTargets=/tmp/...` that redefines EnsurePnpmPackages/BuildTailwindCss/CopyTailwindCss). `DesignTimeBuild=true` doesn't work because it skips UI's compile (CS0006). The pnpm YAML contract tests live in Architecture.Tests (PnpmWorkspaceTests and the Rules/PnpmYaml line parser).
- 2026-11-28 (#1 E2E networkidle): in Debug builds the .NET 11 SDK injects a Hot Reload JS initializer whose settings fetch 404s outside `dotnet watch` and never reads the body, so Playwright networkidle never arrives, and it logs a real console error that `load` waits only catch by race. Release (what CI runs) has no initializer. Static SSR Blazor has no public "started" signal (Blazor.start resolves immediately), so the deterministic wait is `load` + `window.Blazor`.
- 2026-11-28 (pre-push runner + check-coverage red, cf9d594/ba0e08e on chore/standardize-baseline): write red shell tests so that "fail" cases assert an exact exit 1, not just a non-zero one. Otherwise a missing script (exit 127) makes every refusal case pass by accident. For runner tests, use one generic fake step that takes its name from its file name, logs one line per run (pwd, PREPUSH_OUT, env leaks), exits as STEP_EXIT says, and always ends with `exit` and `cd /`. That one step then catches sourcing, a wrong cwd and leaked exports all at once. Check new test suites against a throwaway reference implementation in /tmp, then restore or remove it before committing.
- 2026-11-28 (pre-push steps, chore/standardize-baseline): To test shell steps that call outside tools, run each step with `env -i` and a PATH made of only stub tools plus a sandbox of symlinked system utilities. Then "tool missing" means really missing, and a download tool (npx, uvx, docker, curl) can be a stub that logs FORBIDDEN. Compare switches as sorted groups (a switch with its value is one group), so order doesn't matter but values do. Check hygiene on every run: never exit 127, no FORBIDDEN or install calls, tools ran from the repo root, `git status` unchanged. Prove the suite with throwaway implementations plus one-line mutants. Agent history is runtime state: append it through squad_state_append and never commit .squad/agents/*/history.md in a worktree.


## 2026-11-28: Ported the Factory's script tests (chore/port-script-tests)

- Unit: tests/Scripts.Tests.Unit links .github/scripts/*.cs (not the 8 entry files) with BASELINE_TESTS. Integration: tests/Scripts.Tests.Integration runs the 384 parity cases as processes (build once, `dotnet run --no-build`, fake gh on PATH).
- Parity fixtures must not live under tests/. Their fixture .csproj and Directory.Packages.props files broke discover_tests.cs (malformed XML) and polluted check_central_pins.cs, so they live in .github/scripts/parity/ (a dot folder, which neither walker reads).
- `dotnet test --coverage` instruments child processes through CORECLR_PROFILER*, CODE_COVERAGE_* and MicrosoftInstrumentationEngine_*. Strip these when a test spawns code that must stay out of coverage. Excluding the test assembly is not enough.
- Factory parity count is 384, not 402: `ls -a` lists ./ and ../ in every suite.
- Pre-existing failure: Architecture.Tests ContextMarkdown_ReleaseTerm_IsDefined fails because CONTEXT.md is missing at base 7a542ab.

- 2026-11-28: Release term fix (chore/write-context-docs, 63b23d9). The thing that decides which PRs get a Release is ReleaseQueue.Owed (ReleaseQueue.cs:143-148). It skips any PR whose title has `[skip-release]` (blog PRs are one case of this), Dependabot PRs, PRs that already have a Release, and merges already inside the cutoff tag. release.yml:180 checks the `[skip-release]` marker again. Lesson: before documenting "every X except Y", read the predicate in the code, not the comment about one case. CONTEXT.md lines are capped at 200 characters (MD013), so split a long term across lines and match the split in the pinning test.

- 2026-11-29: Reviewed the integration plan at 93968dd (REJECT) and phase 3's feb6773 (APPROVE). The plan's status table was right, but its older scope rows still carried the Factory's 402 parity count and a 1426 unit count. The branch has 384 parity cases (396 integration tests) and 1427 unit tests. Lesson: when a doc is updated with a new status section, check every number elsewhere in it against a live run, not just the new section. Stale figures survive in the rows nobody re-edited. Stack recipe: clone into /tmp, use a chore/ branch, merge with --no-ff and `-c rerere.enabled=false`, run `pnpm install --frozen-lockfile` before markdownlint or dotnet test, then `/usr/bin/rm -rf` the clone.

- 2026-11-29: Re-reviewed the integration plan at 28ee95d (Zoe's revision) and approved it. I confirmed the harness split with `dotnet test --list-tests`: 384 `_RecordedCase_` tests plus 12 StderrPatternsTests make 396. Counting by test-name pattern proves a "one per case plus N" claim faster than reading the code.

- 2026-11-29: Reviewed the integration plan at 11596b2 (Kaylee's revision after #11) and rejected it. "Every branch was pushed" was false, because chore/fix-pnpm-workspace is not on origin, and section 2.2 still said origin was "still empty". Lesson: check a claim about remote state with `git ls-remote origin` for each branch the doc names, and grep the whole doc for the old state's wording ("empty", "nothing is pushed", "first push"), not just the lines in the diff. Useful sources of truth: `gh api repos/O/R/rulesets/<id>` shows allowed_merge_methods and strict_required_status_checks_policy, and the closing comments on PRs (`gh pr view --json comments`) record "included" closures.

- 2026-11-29: Re-reviewed the integration plan at f988201 (Wash's revision) and approved it. Both push-claim fixes match `git ls-remote --heads origin`. When a fix narrows a universal claim ("every branch"), grep again for the old phrase and for lookalikes ("other branches"), then read each remaining hit in context: "every branch above" at line 524 described a local stack run, not a push, so it was fine.

- 2026-11-29: Fixed PR #13's Claude Review findings on the parity cases (d0a7ecf, 0a2dfa0, 55111f2, 42ea885, pushed as a fast-forward). Two of the four findings (cases 26 and 76) were false. The fixture files the review called missing were tracked, and mutants proved both cases already catch their bug. Lesson: before "fixing" a review finding, run the mutant it implies against the unchanged branch. A finding that names absent files may be reading a truncated diff. Harness pattern: a case can't hold a path in git (':', '?', '"', '\', a tab, a case-only pair, over 260 characters), so check it in under a plain name. Then let setup.sh rename it in the run's folder and expected.setup.sh rename it in a copy of expected.tree/. Prove the harness both ways: drop expected.setup.sh (an "Only in cwd" diff), and add a stray-write mutant (the tree check still fires). Still open, per Q16 B: 278 gh fixtures with '?' in 115 cases, tracked for a follow-up issue.

- 2026-11-29: Triaged Claude Review's second pass on PR #13 at 42ea885. All 3 findings were false, so nothing was committed. Case 55: tree/sub/x.txt is tracked, setup really makes 2 FIFOs, and the read-a-FIFO and blocking-open mutants each fail case 55 only. Case 25's User pin: App.csproj.user.txt references it, and the unanchored-extension mutant fails case 25. The port copied the case byte for byte, and the ported unit test uses the same name, so there was never a bare `.user` decoy to restore. A `|user`-in-the-regex mutant goes uncaught, but that is outside the case's scope. Case 76: unchanged since 77868ed, and its mutant still fails 76 only. Lesson: this reviewer keeps flagging tracked fixture files as missing. Answer with `git ls-files` plus a mutant, not with a change.

- 2026-11-29: Reviewed #15's status update cf77987..83bf828 (Wash, Q18 A) and rejected it. The new #20 sentence repeated the coordinator's "phase 6a" for the Aspire 17 move, but the plan's own table puts the net11 and Aspire 17 bump in phase 6, while 6a only migrates the deprecated APIs. Lessons: a doc that quotes a decision faithfully can still contradict itself, so check every new sentence against the doc's other sections, not just against its source. To check an "as of <sha>" snapshot, compare the merge time of that sha and of the next main commit with each PR's createdAt and its ready_for_review event (`gh api .../issues/N/timeline`).

- 2026-11-29: Re-reviewed #15 at 0209260 (Mal's one-word fix, phase 6a → phase 6, rebased onto 08faff3) and approved it. After a rebase, `git range-diff old^..old new^..new` showing `=` proves the content survived, so only the new commit needs reading. A cross-reference ("see D12 and phase 6a") is fine as long as the section it points to states the facts correctly. Only a direct claim has to name the right phase.

- 2026-11-29: Post-merge review of #24 (Aspire 17, 9588144): REJECT. 17 of 18 mutants were caught. The survivor was `root="$candidate"` in expose-dnx.sh, which drops the `pwd -P` resolution. The suite tested a link outside the checkout that points in, but not a link inside that points out. Lesson: when a script checks a resolved path but writes another value, test that the value written is the one checked, in both link directions. AddDotnetProject has a ProjectResourceOptions overload (ExcludeLaunchProfile, LaunchProfileName), which gives cheap launch-profile mutants. AppHost.Tests.Integration runs in about 15s with DOTNET_LAUNCH_PROFILE=http. Note: ci.yml runs only check-coverage.test.sh from .github/ci/tests. The rest run only through pre-push 10-repo-tests.


## 2026-11-29 — Red tests: pr-automerge Dependabot hold (chore/automerge-hold-dependabot, d8e5846)
- `evaluate()`'s fake sorts GITHUB_TOKEN createComment calls by marker: exhaustion goes to exhaustionPosts and everything else goes to `asked`, the Copilot-ask record. A new token-posted comment type needs its own branch and its own result array, or it pollutes `asked`. I added `holdPosts` for DEPENDABOT_HOLD_MARKER.
- `posted` only holds PAT comments. A comment posted with GITHUB_TOKEN never shows up there, and its author is github-actions (`github-actions[bot]` in REST, `github-actions` in GraphQL), not POSTER.
- To make a "posted once" test independent of which read the fix uses, put the existing marker in both REST `comments` (user.login) and GraphQL `pr.comments` (author.login).
- Before handing red tests over, I prototype the fix in a scratch copy (cp -R .github to /tmp, patch, run node --test, delete the copy). This proves the tests can be satisfied and that no existing test breaks.
- The pre-push hook doesn't run the node tests, so pushing red node tests isn't blocked. The node suite only runs in CI ("Auto-merge tests").

- 2026-11-29 (#21, fix/21-windows-safe-fixture-paths): FakeGh now maps a key to a file name by percent-encoding % first, then < > : " | ? * \ and U+0001-U+001F as %XX in upper-case hex. The logged key is unchanged, so no expected calls.log had to change. 278 fixtures in 115 cases were renamed with git mv, and a Python check against the base confirmed it: all R100, same folder, each new name decodes back to the old one. Mutants: the identity mapping fails exactly 115 cases, and dropping the %25 step fails post_claude_review 27 and 63. The guard is Architecture.Tests WindowsPathRule plus WindowsPathTests, which runs `git ls-files -z` with no exemptions. It also checks that no folder prefix differs from another only in case. Lesson: config-pins' still_named silently skips paths that aren't tracked, so a rename that misses an exemption list fails nothing. Grep config-pins for the old names after any fixture rename. The hook stops at its first failing step. When one step is known red, run the rest with PREPUSH_ONLY=<every other step>.

- 2026-11-29 PR #40 re-review: REJECT. The #24 symlink mutant is now killed and the shell tests are solid. But the regex-based MSBuild property pin (`<Prop>value</Prop>`) misses a Condition on the element or its PropertyGroup: two mutants survived while msbuild evaluated Path. Learning: to pin an MSBuild property, parse it with XDocument, assert a single occurrence, assert no Condition in AncestorsAndSelf, then check the value. A bare-element regex isn't enough.

- 2026-11-29: Rebased draft #16 (fix/1-e2e-networkidle-timeout) onto 117af73 as one commit, add855d. The 9 red checks were not test failures. The branch was still stacked on b11a06f plus the pnpm commits that were squash-merged in #11, so the PR conflicted, and CI's jobs ran scripts and paths that only exist on main (exit 127, missing .github/scripts/tests). `git rebase --onto origin/main 9704668` applied with no textual conflicts. The fix is a Playwright route stub for /_framework/dotnet-browser-tools/hot-reload-settings.json, which only Debug builds fetch. On main in Debug both HomeDiagnosticsTests reproduce the 30 s networkidle timeout, and with the stub E2E passes 16/16. Mutants: a pattern that doesn't match brings the timeout back, a stubbed 404 fails HasNoConsoleErrors, and a console.error 200 ms after load is still caught. Lessons: the hook runs Release, so this bug shows only in a plain Debug `dotnet test`. origin/main can move between a rebase and `git reset --soft origin/main`, and squashing onto the new tip silently reverts what landed in between, so pin the base sha and diff --stat before committing. pr-automerge has no hold label: once green and reviewed by Copilot or Claude, a ready PR merges without the team reviewer.

- 2026-11-29: Revised draft #55 after Mal's REJECT (lockout pr55-pr-description-check), tip 0c34185. check-pr-description.sh now fails a relative adr/ link in code that doesn't resolve from docs/blogs/, using AdrLinkTests' RelativeAdrLinkPattern. A link counts as in code when the raw part writes it more times than `check-blog-posts.sh --prose` does. RepoLinks skips CommonMark indented code (from ScanBlocks blocks), and prose() skips a 4-column or tab line where no paragraph is open. Lessons: SanitizeMarkdown already fences every code block in a description, so indented code never reaches RepoLinks in a real post. Test the function directly to get a red case, and pin the end-to-end path as green. A heuristic shared by two readers must err the same safe way in both: perl reading too much as code only loosens check-blog-posts and only over-fails the description check. The pre-push hook rejects a local branch name off the standard (simon/...), so name the worktree branch fix/... from the start. Reword an unpushed merge commit whose subject names the local branch, because commit subjects become the release post.

- 2026-11-30: Narrowed #54 per Q43 A (tip 34f9a72, red c365d18): TidyLines leaves every line a multi-line code span touches as written, and the <code> path is main's SpanText again. A tab makes a span <code> only when the span is on one line. ParagraphStart, JoinCodeSpans, Containers, Column and AfterQuoteMarkers are gone. 6befe2a (the ScanBlocks prefix for hard breaks) stayed because it never touched spans. Lessons: Mal's harness compares input with output, not with main, so "byte-identical to main" shows up as main's own SpanText cases on the san path (#68). Prove it by running the probe on origin/main with a pass-through TidyLines stub and cmp'ing san.txt. A case starting with a tab is indented code, not a list, so it tests nothing about spans. rm is aliased to gio trash here, so use /usr/bin/rm.

### 2026-11-30: Review-escape analysis (read-only), report at .squad/.scratch/review-escape-analysis.md

- 37 Claude Review threads on 13 PRs: 24 valid (21 needed a change), 13 not a gap or outdated, mostly from a partial-diff read.
- Claude's valid findings cluster in ENV (off-Linux: case-insensitive FS, PATHEXT, MAX_PATH, C.UTF-8), WF (Actions semantics),
  MD (Markdown shapes) and TB. Local REJECTs (56 raised locally) cluster in DOC (26), TEST (11) and MD (10). The local review
  rarely checks ENV or WF.
- 10 of 21 fixes of a Claude finding drew another thread or REJECT; re-reviews must cover the fix's blast radius.
- 3 escapes had been seen locally and graded down (#54 WRYS Advisory, #64 WGqP "doesn't bite today", #55 ov_- fixed in a sibling only).
- Tooling: `gh api graphql --paginate` needs the variable named `$endCursor`, or it loops on page 1 forever. The state backend
  refuses the key `scratch/...`; `.scratch/...` works. `rm` here is aliased to a trash command that fails under /tmp.


## 2026-11-30: #74, pin_email drops evil.com (PR #97, draft)

- The branch standard (.github/hooks pre-push) takes feature|fix|hotfix/<issue>-<slug> or chore/<slug>, and chore/ with a number is refused. squad/ is retired. #74 went out on fix/74-reserved-example-domain.
- check-blog-posts.sh runs config-pins --terms-only, pin_email included, over every released post. So narrowing a pin can fail an old post, and the next release push with it. That post was fixed with a minimal edit plus a dated note. An exemption would have turned off the pin for the whole post.
- A blanket `sed` on the pattern text also changed the mutant line that re-adds it. The allowlist check's self-test (a mutant that has to fail) caught it. Keep a self-test on every structural check, and grep the diff without filtering out the changed variable's name.
- ReleasePost reads EMAIL_OUTSIDE_ALLOWLIST from config-pins.test.sh. After an allowlist change, run Scripts.Tests.Unit too.
- check-pr-description.sh lives only in PR #55's worktrees until #55 merges. Run it from there against this tree's root.

### 2026-11-30: PR #55 round 3 (successor to Kaylee, lockout pr55-pr-description-check)

- Added 2 cases to check-blog-posts.test.sh at 8a79d8c (74 pass): a config-pins shim exiting 1 with no FAIL line, and a post named with é under LC_ALL=en_US.UTF-8. Each kills its mutant alone (73/1): dropping `&& grep -q '^FAIL - '`, `elif ((pins > 1))`, and dropping `local LC_ALL=C`.
- Learning: a test that depends on a locale must fail loudly, not skip, when `locale -a` lacks it (I checked by shimming `locale`). ubuntu-latest (ubuntu-26.04 image) ships en_US.UTF-8, and the case ran in the Hook tests job.
- Learning: write non-ASCII fixture names as byte escapes ($'\xc3\xa9'), not $'é', because \u depends on the locale bash parses in.
- Learning: run plain `shfmt -d` so it picks up .editorconfig (-sr -bn); passing -i/-ci flags by hand overrides it and gives false diffs.
- Learning: the /tmp/wt55s local branch is fix/51-blog-posts-simon, so push with `git push origin HEAD:fix/51-blog-posts-pass-repo-checks`. `squad lockout submit` needs `--author`.

### #97 local review round 1 (fed7fac red, fd788f1 green)

- To pin a regex, compare the whole pattern, built from reviewed parts, with the one in the file, rather than pulling out a group and normalising it. The old allowlist_of, which reduced the group to lower case with sed, let a second lookahead group, an extra lookahead, a [Qg] class and an [Eg] class through.
- shellcheck 0.11 started reporting SC2319 on old `[[ ]]; result ... $?` lines once enough new top-level code was added, even though none of those lines changed. Putting the new top-level calls inside functions (allowlist_cases, pin_email_definition) cleared it. Run shellcheck on the whole file before pushing a config-pins change, because CI runs it with default severity.
- The PR body is copied into the release post, which pin_email checks. Don't write a disallowed address in the body, even as a test value: write "an address at Qithub.com".

### #97 local review round 2 (ebf0e1a red, 440df64 green, 9aefd59 merge of origin/main)

- In bash, `readonly VAR` and `readonly -f fn`, placed right after the definition, protect it in every mode. You can show it works with a mutant that runs only under --terms-only (`[[ $TERMS_ONLY == true ]] && printf -v ...` or `eval` redefinition), against a scratch repo holding a disallowed address. With readonly the run fails 24/1; without it, it passes 25/0.
- Guard a single test's mktemp so a failure records a FAIL (M14 is TMPDIR=/nonexistent). The gaps in the other mktemp -d calls are tracked as #102.
- When the pre-push hook refuses a branch that is behind origin/main, merge origin/main in. Don't rebase. Then count everything again at the merge commit: the merge can add tests (#55 added check-pr-description and more ReleasePost tests).


## 2026-11-30: #102, config-pins scratch mktemp records a FAIL (PR #104, draft)

- To test a suite's own failure path, have it run itself once under the failing condition (TMPDIR=/nonexistent), with an env guard (CONFIG_PINS_SCRATCH_RUN) so the inner run doesn't start another. Assert a non-zero exit and one named FAIL line per site, so reverting any one site fails the test. The inner run costs under a second, because the groups stop early.
- Eleven other suites assign `X="$(mktemp -d)"` at the top level with no guard. That's a different shape from the `|| return` one; I reported it for a follow-up.


## 2026-11-30: #104 round 1 and #105 (PR #106, draft, expose-dnx first)

- Don't put a self-run behind an env var switch. An inherited variable silently skips the check, in CI too. Call each group directly in a $( ) subshell instead, with zeroed counts and TMPDIR="${BASH_SOURCE[0]}/no-such-dir" (a child of a regular file fails even as root). Assert exactly one counted failure plus the named FAIL line. That catches a "printed but not counted" mutant too.
- shellcheck SC2030/SC2031 fire when globals are assigned directly inside a $( ) subshell. A small helper function (zero_counts) does the same thing without the warnings.
- bash 5.2 (ubuntu-24.04, the runner's version): `cd ""` succeeds, but `cd -P -- ""` fails. Local docker images ubuntu:24.04 (5.2), bash:5.1 and bash:3.2 are available for version-specific repros. Run them on a copy of the files, never by mounting the work tree.
- A separate suite (.github/ci/tests/scratch-dirs.test.sh) runs other suites from a sentinel folder with an impossible TMPDIR. No suite has to recurse into itself, and the hook picks it up through the glob.


## 2026-11-30: #106 rounds 1-2, ten-suite branch for #105

- A mutant that survives on one platform may be the environment, not the shell version. pre-push.d.test.sh's jq check sat after the
  scratch guard, so in a bare ubuntu:24.04 image (no jq) a dropped guard-2 exit stopped at the jq exit before " passed, ". Rule:
  prerequisite checks go above the scratch guard, so a guard that goes on is always visible.
- A "nested run stops here" check that exits 0 is a bypass when the variable is inherited (#104's class). Exit with a status no
  guard uses (3) and print an ::error:: line; the parent rejects that status. Deleting the stop entirely recursed without end (N3),
  which Mal rejected in final review: the hook has no timeout, so a depth bound is needed too.
- When reusing someone's sed line-number mutant runner on my own file, shift the numbers and print the target lines first to verify.
- Unguarded `X="$(mktemp -d)"` suites with mktemp failing run every case with X empty: 21-409 misleading FAILs, no cause given.


## 2026-11-30: #3 (PR #115), tests/Workflows.Tests

- Branch names: only feature|fix|hotfix/<n>-<slug> or chore/<slug> pass scripts/check-branch-name.sh; test/<n>-... is refused.
- New test projects under AnalysisMode=All: support types must be internal (CA1515); a class named Tools clashes with
  Microsoft.Testing.Platform.Tools (CA1724); xUnit2029 wants Assert.DoesNotContain(collection, predicate) over Assert.Empty(Where).
- The hook runs every test project with --coverage, so a new one needs Microsoft.Testing.Extensions.CodeCoverage.
- pytest node IDs for a parity map: install .github/scripts/requirements-tests.txt with --require-hashes in a /tmp venv and run
  --collect-only -q; diff the map's first column against it.
- Mutation runs on workflow files: commit green first, then mutate and restore with git checkout, so uncommitted edits aren't lost.
- claude-review.yml's diff step runs `git --attr-source=... diff`, not a literal "git diff".


