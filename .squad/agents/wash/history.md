# Wash — History

## Core Context

- **Role:** Blazor Frontend Engineer
- **Joined:** 2026-11-28

## Learnings

<!-- Append new learnings below -->

- 2026-11-28 (chore/write-context-docs revision): Docs must describe the code as it is today (Auth0Options still defaults RoleClaimType to the template URL) and cite primary sources for external claims; and a test that scans .cs files will flag its own broken-link fixtures, so split such literals.

## 2026-11-28: Phase 3 docs correction (commit 9ae436c, chore/write-context-docs)

- Learning: before writing "CI always runs X", check the job's `if:` and `needs:`. In ci.yml, build (and every test job after it) runs only when `needs.changes.outputs.code == 'true'`, so docs-only PRs and Dependabot Actions bumps skip E2E. lint-actions.yml has no paths filter, so actionlint and zizmor really do always run.
- Learning: the pre-push hook's first step (10-repo-tests.sh) runs only `.github/ci/tests/*.test.sh`. The hook and step tests (`.github/hooks/tests/pre-push*.test.sh`) run only in CI's hook-tests job.

- 2026-11-28 (chore/port-script-tests, R2/R3): Ported test comments must stand alone. Don't name source files that aren't in the repo (test_*.py, "the pytest's order", "pytest's tmp_path", capsys), and don't point at other repos' issues. Describe the case itself instead. Don't guess at the purpose of tests that only the port has: "tests that only the C# port needs" is safe. To check that only comments changed, run `git diff -U0 | grep '^[+-][^+-]' | grep -v '^[+-]\s*//'` and confirm it prints nothing. mpaulosky is the author/login in fixtures and stays as it is.

- 2026-11-29: Fixed the integration plan's push claims after Simon's REJECT (lockout plan-status). `git ls-remote origin` showed `chore/fix-pnpm-workspace` was never pushed. Its commits (e.g. 9704668) are ancestors of origin/chore/standardize-baseline and reached main only via the #11 squash. Learning: before writing "every branch was pushed", check `git ls-remote`. A squash merge means `merge-base --is-ancestor` against main fails even when the content landed. Amended to f988201.

- 2026-11-29: Rebased #15 (`chore/integration-plan`) from f988201 onto origin/main f88a352. The new tip is `cf77987`, pushed with `--force-with-lease=...:28ee95d`. The merge-base was already 60da47c, so `rebase --onto origin/main 60da47c` replayed the plan commit alone; check the merge-base before choosing `<base>`. The repo config has `rerere.enabled=true`, so pass `-c rerere.enabled=false` on the rebase command. Proof: the stat shows only the plan file, and the content diff against f988201 is empty. The hook passed with 16 steps run and 3 skipped (pytest skips when no script changes; actionlint and zizmor are off by default). After a force-push, `gh pr view` can show the old head for a few seconds, so check again before reporting.

- 2026-11-29: Fixed the plan's stale status statements on #15 (Q18 A) in commit `83bf828`, a fast-forward from cf77987, and the hook passed. Every fact was checked with gh/git before I wrote it: the PR states, the merge commits, the reviewed head 42ea885, the tag targets (v0.0.1 is 60da47c and v0.0.2 is b071067), the Dependabot alerts, `allow_auto_merge=false` and the deleted remote branches. Status lines are now dated "as of `main` at <sha>" so later merges don't falsify them. The pre-push hook prints its full log during `git push`, so filter for `..` to see the push result.

## 2026-11-29 - README badges (chore/readme-badges)

- Added the 17 badges from README.badges.md under the README title; all 5 workflow files exist, LICENSE (MIT) exists, net10.0 matches Directory.Build.props. Longest badge line is 196 chars, under the MD013 limit of 200, so no lint config handling was needed. markdownlint: 0 issues.
- Commit b135c1a, not pushed: the pre-push step 10 config-pins.test.sh fails 11 checks, all in docs/blogs/ posts from release-blog commit 8303d12 (#22). origin/main fails the same way without my change. Learning: config-pins scans docs/blogs/, which markdownlint ignores, so generated release blogs that quote PR bodies can break the hook for every branch.

## 2026-11-29 - PR #36 revision (ADR 0015 auto-merge wording)

- Replaced Kaylee's two flagged sentences with team-lead's exact wording; PR #36 tip f295534, still a draft. Mal's commits kept (rebased onto 450a786 after #37 merged mid-push).
- Learnings: the pre-push hook checks the LOCAL branch name against feature/fix/hotfix/{issue}-{slug} or chore/{slug}, so when another worktree holds the PR branch, use a chore/ local branch and push with HEAD:<remote-branch>. The hook also refuses a push that's behind origin/main, so a merge landing during the 5-minute hook means rebase and rerun. Pin --force-with-lease to the expected remote SHA when the local branch name differs from the remote one.

- 2026-11-30 (#55 README relink, owner's override): Relink kept a target as written whenever docs/blogs/ held a same-named file, so [README](README.md) linked the blog index. Fix at ef953d5: the docs/blogs/ shortcut applies only when the repo root names nothing (`&& !Path.Exists(Path.Combine(root, path))`). Learning: the test repo (LinkRepo) had no docs/blogs/README.md, so the collision never showed. A fixture has to hold the real neighbours (the index) for a "resolves from here" shortcut to be tested. WritePost renders the post before UpdateBlogIndex writes the index, so the fixture has to add it. Code inside quotes and lists is safe for prose() only because SanitizeMarkdown hoists every block to a top-level fence. Six WritePost+real-check guards now pin that. `gh pr view --json body` returned trailing blank lines, so trim them before `--body-file`.

- 2026-11-30: Retitled PR #132 to "fix(ci): Count a UsesTestEnv Condition MSBuild may read otherwise as unevaluable (#118)" after Mal rejected the old title (decision 8023f97f); learning: a PR title must name the whole change, not one rule; check it with scripts/check-pr-title.sh and run .github/ci/check-pr-description.sh with PR_TITLE/PR_BODY/PR_COMMITS taken from gh.

- 2026-11-30 (#132 value fix, River c4a2f671 + Mal 289030f0): An applicable UsesTestEnv declaration whose value isn't exactly true or false (any ASCII case) now makes UsesTestEnv false with a warning naming its file. Commit 13b83b8, merged with origin/main as ea31c40, pushed; the hook passed. Parity cases 67 and 68 added. Learning: probe MSBuild before choosing a value rule. `dotnet msbuild -getProperty` and `'$(X)' == 'true'` show that MSBuild keeps the whitespace around a value (' true ' isn't true, and as a Condition it's MSB4113) and compares case-insensitively. Learning: discover_tests parity cases that warn have to use --list, because --output stdout is compared byte for byte and the warning holds a temp path. So a "warn but don't fail closed" mutant survives parity, and only unit rows kill it. Learning: run every mutant against the exact rows you expect it to hit. The newline-padded row didn't kill the Trim mutant because PrintableAscii rejects it first.

## 2026-12-01 PR #165 round 2 (check_gh_repo deadline test)

- A deadline faked through an injected seam (a thrown TimeoutException) proves nothing about the real Process code. Test it with a real fake child: a sleeping script, a 1 s timeout, a bounded sleep (20 s), and `[Fact(Timeout = 60_000)]` on an async test so a regression fails, not hangs.
- To check the tree kill, have the fake fork the sleep (`sleep 20 & echo "$$ $!" > pids; wait`) and poll both pids for up to 5 s (reaping is asynchronous). Clean them up in `finally`.
- Mutants killed: wait-forever (Mal's), no Kill, unbounded output wait. A mutant that leaves unreachable code fails the build with CS0162 (warnings are errors), so the old binary runs. Check the build line, or the mutant run proves nothing.
- `squad lockout submit` reads the main checkout's .squad, not a worktree's. Run it from the repo root.
- Wall-clock tests go in CheckGhRepoTimingTests, which runs alone in the ReleasePostTimingTests collection.

## 2026-12-01 PR #176 disarm job (successor, lockout pr176-disarm-perms)

- GitHub refuses GraphQL disablePullRequestAutoMerge to a GITHUB_TOKEN without contents: write + pull-requests: write. Added disarm-auto-merge (auto_merge_enabled only, same-repo by `head.repo.full_name == github.repository`, no PAT/env/checkout) running the shared script, which branches on `context.payload.action` (the script may read only payload and repo). judge-pr-event keeps contents: read. Head 8291ed7.
- A refused turn-off now setFailed in disarm-auto-merge and merge-when-ready; judge-pr-event only warns (its refusal is expected).
- Run mutant sweeps on a scratch copy (rsync the worktree to /tmp, without bin/obj/.git), never in the worktree: editing the worktree while a sweep runs can lose or ship a mutant.
- zizmor on a write-scoped pull_request_target job raised only help-level undocumented-permissions (all jobs share it), so no suppression was needed. Check with `--persona auditor` before adding an ignore.
- The clean-merge cover rule is pinned by "merges a clean merge of main into a reviewed commit without a new review" (pr-automerge.test.mjs); killing reviewCovering's merge walk fails 17 tests.
- `gh pr edit` must run inside a git checkout, or pass -R.

- 2026-12-01 PR #186 (successor to Mal, lockout pr186-labels): resolved Kaylee's REJECT. Added a `## Labels` section to docs/agents/issue-tracker.md (create a missing label with `gh label create` before applying it; skill-created issues also get `squad` plus a `type:` label: map type:epic, research/prototype/grilling type:spike, task type:feature/bug/chore/docs; Mal's triage adds `squad:<member>`) and a pointer in triage-labels.md. The nine skill labels already exist on the repo (decision dee538f4). PR body updated, left as draft.

- 2026-12-01: PR #188 (#69) revision after Simon's round-2 REJECT. ReleasePost.TrimBlankLines now drops up to 3 leading spaces from the first kept line unless it is indented code (4+ columns, tab to next multiple-of-4 stop). Tests: " a", "   # H", "  - item" were red before; code-boundary cases pinned. Mutants (boundary 5, TrimStart() all whitespace) killed on scratch copy. Merged origin/main; unit 3213, parity 620, Workflows 827 pass. Head fa99770, still draft. Lesson: when replacing a whole-text strip, keep its effect on the first line except where it changes meaning.

- 2026-12-01: Added "## Review rounds" table to PR #188 body (decision f33e9792): Mal r1 fixed in 773ff8a (approved), Simon r2 fixed in ecd632f (pending). Body passes check-pr-description.sh; all lines under 200 columns.

- 2026-12-01, PR #192 (closes #189), Simon r2 fixes, head 50a2dd3: pinned check-pr-size.sh's `-e` and pipefail with a Theory (`false`, `false | cat` before a valid INDEX; both exit 2 "diff step failed"), pinned the "its reviews read 32 of them" line in the 34-piece test, and reworded the comment (the runner's default is `bash -e {0}`; pipefail is deliberately stricter so the check fails closed). On a scratch copy, the new tests killed three mutants: no -e, no pipefail, and the total printed. Workflows.Tests 858/858, .github/ci/tests all pass, and shellcheck, shfmt, actionlint and zizmor are clean. Updated the body's Review rounds table and it stays a draft. Lesson: when a test pins a shell flag, run a case where a later command still writes the valid output, so it fails only because of the flag.

- 2026-12-01 PR #195 (#8), Copilot thread at pre-push.test.sh:431: the BSD stub's generated real=/log= paths were bare single-quoted, so a TMPDIR with ' broke both BSD cases (95/2 under TMPDIR=.../owner's). Added sh_quote ('\'' escaping, as the stub's command words) and put the stub under $WORK/owner's so the suite pins it every run (red with old quoting, 97/0 with fix, normal and apostrophe TMPDIR). Fix 58948ed, merged origin/main, head 5f4f1d9; thread replied and resolved; Review rounds row added (pending); PR kept draft.

- PR #202 (#190), round 2 fix at 06c637b: the Review rounds check accepts an empty section (bare heading, then next heading, end, or only the Claude Code footer), as open PR #203's body needs. Tests first (5 red), mutants on a scratch copy killed (empty, footer, "done" Re-review, "edit" Fix). Docs/PROCESS.md updated.
