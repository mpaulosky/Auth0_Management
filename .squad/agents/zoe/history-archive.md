## Learnings

<!-- Append new learnings below -->

- 2026-11-28 (F1, chore/fix-pnpm-workspace): pnpm 12 installs nothing under src/UI unless pnpm-workspace.yaml lists it in `packages:`; @parcel/watcher's install script only builds when npm_config_build_from_source=true (the prebuilt binary is an optional dep), so `allowBuilds: { '@parcel/watcher': false }` is safe. Note that markdownlint-cli2 run inside a .claude/worktrees/ worktree lints only 2 of 156 tracked .md files, because `gitignore: true` matches the parent repo's worktree ignore.
- 2026-11-28 (phase 2, chore/standardize-baseline): The current Template retired discover_tests/detect_changes/load_test_env.py for C# file-based apps, so "ci.yml runs unmodified" means the Owned ci.yml as applied, which calls the .cs scripts. Owned gate.sh can't take a repo coverage step: the shipped pre-push.test.sh pins the plain `dotnet test <proj> --configuration Release` line. Before the first push of main (no origin/main) the gate lints every tracked file and stops at the first failure, so check its later steps in a throwaway clone whose origin/main is local main. Repo-owned script tests live in .github/ci/tests and run from gate-checks.sh, so a re-Apply can't silently undo the D6/D11 adaptations.

- 2026-11-28 (chore/harden-squad-workflows, 63bce82): added a hardened squad-label-enforce.yml. Learning: the branch has two github-script pins. The upstream sync-squad-labels uses 3a2844b # v9, and the issue-event workflows (heartbeat, assign, triage) use f28e40c # v7. Match the sibling's pin, not the newest one, so a hardening pass doesn't change the runtime. The template only uses checkout as dead weight; dropping it leaves issues: write as the only permission needed. Local zizmor 1.33.1 (CI pins 1.30.1) is clean at medium; the pedantic persona flags only an anonymous job and a missing concurrency block, which the siblings share. No workflow pinning or permissions test exists in the repo yet.

### 2026-11-28: repo-owned coverage check, ReportGenerator pin, pre-push runner (chore/standardize-baseline)

- jq handles exact decimal comparison without bc: `jq -n --argjson c "$cov" --argjson t "$th" '$c >= $t'`. Use `jq -er '... | numbers'` so a missing or non-numeric field exits non-zero. `//` treats 0 as present, since only null and false are falsy.
- ReportGenerator 5.6.1 is the version CI's unpinned `dotnet tool install -g` resolved to on this date. It is now pinned in .config/dotnet-tools.json, and CI runs `dotnet tool restore` plus `dotnet tool run reportgenerator`.
- Step runner rules:
  - Find steps with `find -name '[0-9][0-9]-*.sh' | LC_ALL=C sort`.
  - Run each one as `(cd "$ROOT" && exec env -u GIT_DIR -u GIT_INDEX_FILE ... bash "$step" < /dev/null)` so cd, exports, git env and stdin can't leak.
  - Iterate with `${ARR[@]+"${ARR[@]}"}` so an empty array still works under set -u on bash 3.2.
- To split one file's diff across logical commits without `add -p`, write `git diff -U1` to a file, split it per hunk with a script, and run `git apply --cached --recount` for each commit.
- None of the .github/ci/tests/*.test.sh suites ran in CI. check-coverage.test.sh is now a step in the hook-tests job, but the others still don't run there.

### 2026-11-28: pre-push.d steps green (chore/standardize-baseline, a3b0125..7a542ab)

- The steps share `.github/hooks/pre-push.d/lib.sh`, which the runner ignores because it isn't NN-*.sh. Steps source it with `# shellcheck source=SCRIPTDIR/lib.sh` so shellcheck -x follows it. A plain `source=lib.sh` gives SC1091.
- Call settings as `value="$(setting key VAR default)" || exit 1`. step_fail inside `$(...)` exits only the subshell.
- `dotnet tool list --local` reads the manifest, not what is restored, so it can't tell you whether ReportGenerator is restored. Run it and print the `dotnet tool restore` hint when it fails.
- `pnpm exec <missing>` exits 254 with `Command "x" not found`. tee the output into PREPUSH_OUT and grep for that to tell "not installed" from "found problems".
- The runner discovers steps before the guards, so a bad PREPUSH_ONLY or an empty pre-push.d fails before the fetch.
- Smoke run, existing content that fails on this branch:
  - Architecture.Tests ReleaseDomainTermTests needs CONTEXT.md, which is only on other branches.
  - markdownlint flags the root CLAUDE.md (MD041, MD013).
  - zizmor 1.33.1 reports 4 medium and 1 high in the squad-* workflows.
- In this environment the shell's `rm` is aliased to gio trash, which fails under /tmp. Use `command rm`.

### 2026-11-28: phase 2 cleanup (chore/standardize-baseline, 414a48d..b2bf2c2)

- config-pins.test.sh has `gone <paths>` and `unnamed <text> <excluded files>` helpers. `unnamed` runs `git grep -lF` over tracked files, excluding .squad and .claude, so a removal can be pinned as "nothing names X". To commit a red pin after the fix is already in the tree, `git stash push -- <the other files>`, commit the pin, then `git stash pop`.
- When removing a Python copy whose test file also covers a workflow (test_post_claude_review.py held about 127 claude-review.yml step tests), move the workflow tests to their own file (test_claude_review_workflow.py) before deleting it. Otherwise that coverage is lost.
- PR Auto-Merge's tests count label-event reads (`eventsErrorAt`, `eventRequests`). Removing the hand-back read shifted every index by 2, so fix those tests by index, not by deleting them.
- ReleasePost.cs's ReplaceBetween keeps the marker's indent, and its empty-state output is a table-wrap whose tbody holds "No releases yet.", plus `<p class="post-empty">No blog posts yet.</p>`. docs/index.html therefore has to be indented with spaces, so .editorconfig has a `[docs/index.html]` section.
- `git add` on a new docs/.nojekyll needed `-f`, though check-ignore found no rule. Check it with `git status` after adding.
- Leave .squad/templates/**/*.sh out of shfmt runs: they are Squad's files and not formatted to this repo's style.

- 2026-11-28 (chore/port-script-tests, bb61ca6): fixed two header comments Mal rejected. Learning: a header that sums up a test file's stand-ins has to name every kind they fake. In CheckCentralPinsTests, Unlistable makes a call fail, but Small and Regular fake an lstat result to simulate a race. Check each stand-in before you describe them as a group. Also, "X.py's main() in C#" is the "ported from X.py" form that the decision removes. Describe what the C# does instead.

### 2026-11-28 — Wall-clock tests serial + TRX on chore/port-script-tests (9686dda, aa3075e)
- xUnit v3 collections apply per class: the five Stopwatch-limit tests moved to CheckCentralPinsTimingTests and PostClaudeReviewTimingTests, joining `[Collection(nameof(ReleasePostTimingTests))]` (DisableParallelization). Shared helpers made `internal static` and pulled in with `using static`; count stays 1427.
- Microsoft.Testing.Extensions.TrxReport version must match the resolved Microsoft.Testing.Platform (2.5.2 here, from xunit.v3.mtp-v2 4.0.3); 2.5.3 depends on MTP >= 2.5.3 and would lift the platform transitively.
- CI ci.yml and hook 50-test.sh already write TRX for every project through xunit's own `--report-xunit-trx`. The MTP `--report-trx` coexists with it.
- XML comments can't contain `--`, so write "the report-trx option" in csproj comments.
- The TRX named a real non-timing flake straight away: PostClaudeReviewTests.CountLines_Data_CountsNewlinesOnly returned null about once in 40 runs. The likely cause is ETXTBSY: FailingGh writes the fake gh and execs it while parallel tests fork. Not verified.

### 2026-11-28 — ETXTBSY flake fixed (f924dce)
- Confirmed the cause: a test writes an executable and runs it while parallel tests fork. Each forked child inherits the open write handle until its own exec, so running the file fails with Win32Exception 26, "Text file busy". The standalone repro failed 36 of 2000 starts.
- Writing the file once per class or before the test's own process start does NOT fix it. The race is with other tests' forks, not the test's own.
- The deterministic fix is to never run a file the test host wrote. Run a checked-in script (a symlink to it is fine) that sources the per-test body (`. "$0.sh"`). With that change the repro had 0 failures in 4000 starts, and the suite passed 35 of 35 runs, 5 of them during a concurrent build.
- The integration parity harness already avoids this: its FakeGh is checked in and symlinked.

- 2026-11-29: Rebased chore/port-script-tests (b6cc63d) onto phase 2 tip 6d08683 -> bdb5ab0. No conflicts; range-diff all `=`. Learning: a clean rebase isn't proof of a clean branch. Phase 2's new config-pins regex (`IssueTracker|IssueManager|TicketManager|atelier-store|auth0-management-app`) caught two comments the port added in a82b9cc/593a586 (CheckCentralPinsTests.cs:110 "IssueManager's", DiscoverTestsTests.cs:79 "atelier-store"). Always rerun config-pins after stacking a branch on a base that added pins. Stopped for routing rather than fixing. Hook: 10 fails on that, 50 has only the expected Architecture ReleaseTerm failure, 60 can't run alone, and everything else passes.

- 2026-11-29: Fixed the two port comments config-pins caught, as f31dab5 on chore/port-script-tests (comment text only). config-pins now passes 47/47, and the full hook stops only at 50 on ReleaseDomainTermTests. Learning: to check a branch against the pins that are out of the check's reach, take the added lines of `git diff <base>` and grep them for each `unmatched` regex (grep -P) and each `unnamed` string (grep -F) from config-pins.test.sh. Then check each hit's path against the exemptions. Bare `mpaulosky` author handles in parity fixtures are fine.

- 2026-11-29: Final port rebase onto c810929 -> e9e7e24, with all 18 commits `=`. I ran the stacked check (phases 2+port+3+4+5 merged on a throwaway branch off main, never pushed). The merges had no conflicts, but 10-repo-tests failed: phase 2's repo-wide config-pins (Sandcastle, check_owned_files, re-Apply, .sandcastle/) catch phase 3's ADRs 0002/0012/0013/0014/README. Neither branch fails on its own. Learnings: (1) the hook refuses `tmp/*` branch names, so name throwaway check branches `chore/<slug>`. (2) Pins that grep every tracked file break across phases when a later branch adds history docs (ADRs), so stack-check before the first push. (3) After a stop at 10, run `PREPUSH_ONLY=<all later steps>` in one pass so 60-coverage gets 50's reports. The stack was otherwise green: coverage 99.3%, Architecture 154/0, and zizmor found nothing.

- 2026-11-29: Phase 2 literal-pathspec revision (successor to Kaylee): c5cd915 test red 121/2, 5511a50 fix green 123/0. Approved by Mal (152b9d6d) and River (fd5b0d65). Then rewrote the history: backups at refs/backup/pre-rewrite/{chore/standardize-baseline=5511a50, chore/port-script-tests=e9e7e24}. Phase 2 5511a50 -> d308918 (empty tip diff), and the port e9e7e24 -> 91a723a. The address domain is gone from all branches; only the backup refs still reach it. Learnings: (1) to keep committer dates byte for byte, rebuild with `git commit-tree` under GIT_AUTHOR_*/GIT_COMMITTER_* env (taken from --date=raw) and a temporary GIT_INDEX_FILE. A plain rebase resets committer dates, so rebase first and then re-stamp each commit with its original's metadata and the rebased tree. (2) Don't prove a range-diff by printing it when the rewrite is a secret removal, because the range-diff body shows the removed text: count `=`/`!` only. (3) On this machine `rm` is aliased to gio trash and fails on /tmp, so use /bin/rm. (4) rerere is on globally with a cached resolution, so rebase with -c rerere.enabled=false.

- 2026-11-29: Plan revision (lockout plan-counts, successor to Mal): amended chore/integration-plan 93968dd -> 28ee95d (message and authorship kept). Counts: 1427 Scripts.Tests.Unit tests; 384 parity case folders under .github/scripts/parity (9 scripts: 25+80+31+49+31+37+78+28+25); 396 Scripts.Tests.Integration tests = 384 parity tests (one per case) + 12 harness tests. Learnings: count case folders with `git ls-tree -d`, not `ls -a` (which adds . and ..), and exclude the folder's .editorconfig/.gitattributes. In a fresh worktree, markdownlint (step 70) fails with ERR_PNPM_VERIFY_DEPS_BEFORE_RUN until 20-prepare runs, so use PREPUSH_ONLY=20,70.

- 2026-11-29: Second rewrite (Q12 B), replacing the private username form in the C# header word with `mpaulosky` across all 8 refs (122 commits, one pass, each shared commit mapped once). I built it under refs/rewrite/* with git plumbing: per commit, read-tree into a temp index, then sed-substitute each blob that `git grep -z -lF` finds, then update-index, write-tree, and commit-tree with the original raw metadata. Proof: 0 tree mismatches and 0 metadata mismatches; the word-diff holds only the two tokens; the stack is green. The plan's 16 sha tokens (23 occurrences) were refreshed by the new map and folded into the plan's single commit, 0536e75. I moved main with `reset --keep` (the user's 14 M and 8 ?? left untouched) plus 6 worktrees. I held phase 1 because its worktree is under .claude/worktrees/. Learnings: check where every worktree lives before planning `reset --keep` moves; the hook's verify script runs about 5s for 122 commits when you diff trees with `diff-tree -r` rather than walking files.

- 2026-11-29: Q12 was reversed: `Teqslamer` is valid and stays. Q13 A restored the 7 moved refs to refs/backup/pre-rewrite2/* with `reset --keep` (6 worktrees, plus main with its porcelain status byte-identical), deleted refs/rewrite/*, and kept both backup sets until the post-push cleanup. Learning: my completion report and the lead's STOP crossed, because the refs moved in the same turn as the proof. For a history rewrite, pause between "proof passed" and "move refs" and hand the go back to the lead, even when the brief chains them. Backups under refs/backup/* made the reversal a no-risk `reset --keep`.

- 2026-11-29: Q14 A folded phase 5 (3 commits) and phase 3 (17 commits) into chore/standardize-baseline by cherry-pick with rerere off: d308918 -> 8b83d53, no conflicts. Its tree equals the --no-ff merge of main + d308918 + 63bce82 + feb6773 (empty diff). Author, author date and message are kept on all 20. The hook was green (Architecture 154/0 without the port's files, coverage 99.3%, zizmor no findings). Fast-forward pushed to origin. Learning: cherry-pick keeps the author date but not the committer date, so say that when a brief asks to keep the "date".

- 2026-11-29 Dependabot triage #17-#20 (read-only). Learnings: (1) enable-auto-merge failed on all four with GraphQL "Auto merge is not allowed for this repository", and the repo now reports allow_auto_merge=true, so the setting was off when the runs fired. That failure isn't caused by any bump, and a re-run clears it. (2) Grouped all-nuget let Aspire 13.6.5 to 17.0.0 in on its own. That breaks the -warnaserror build (CS0618 AddProject<T>) and contradicts ADR 0004, which says Aspire 17 lands together with net11 in one chore with scoped suppressions. Aspire majors need a dependabot ignore until that chore. (3) A lockfile check needs both alerts compared separately: markdownlint-cli2 0.24.2 lifts re2js to 2.9.1 but leaves katex at 0.16.47 (micromark-extension-math 3.1.0 asks for ^0.16.0, and the fix is in 0.18.2), so the katex fix needs a pnpm override. (4) Verify Dependabot SHA pins by resolving annotated tags through git/tags (the object type is "tag").

- 2026-11-29 Dependabot major gate: draft PR #23 (chore/dependabot-major-gate, tip 00b8d7c). `ci/` branches fail the branch policy, so use `chore/`. fetch-metadata v3.1.0 is the lightweight tag on 25dd0e34. Arming auto-merge is allow-listed to patch and minor, so an empty update-type holds too.
- 2026-11-29 #22 BLOCKED with all 9 required checks green. Cause: main-rules has a code_scanning (CodeQL) rule, which the Template doesn't have, and codeql-analysis.yml's pull_request paths-ignore meant docs-only PRs got no CodeQL results. The lesson: when a PR is BLOCKED and green, query `isRequired(pullRequestNumber:)` over GraphQL and read every ruleset rule type, not just required_status_checks. The fix is local only: chore/codeql-on-every-pr (96201ef test, 945e818 fix), which drops the paths-ignore.

- 2026-11-29 Blog posts vs config pins (Q29 A), branch chore/blog-posts-config-pins. Learnings: (1) release.yml's docs job writes a post only for a Release whose PR has no post yet (HasPost), so it never overwrites. Backfill with regenerate=true rewrites every post from the PR body and commits, which would bring #22's wording back; the new check then fails that PR. (2) Blog PRs are docs-only, so CI skips build and tests, and config-pins and AdrLinkTests ran only in the hook, which the bot never runs. Only the required markdownlint job reliably runs on them, so check-blog-posts.sh runs there. (3) config-pins.test.sh --terms-only <tree> runs only the term pins (now grouped in term_pins()); check-blog-posts.sh runs it over a scratch git repo that tracks only the posts. (4) config-pins prints a pin's hits BEFORE its FAIL line, so read "named in:" as belonging to the next result. The lead's "#24 names mpaulosky/dotfiles" was really the other-repos regex (TicketManager, auth0-management-app); dotfiles was in the #11 post. (5) A test fixture that needs forbidden terms must split them ("Sand""castle"), and a variable name like HANDBACK matches the case-insensitive hand-back regex. (6) fix/ branches need an issue number; use chore/ otherwise. (7) Never leave a stray `cat` reading stdin in a compound command, because it hangs until timeout.

- 2026-11-29 Draft PR #31 (chore/blog-posts-config-pins, tip 02f30aa). While it was open, #30 merged another bad post: the PR #27 post's elided `docs/adr/0004-...md` fails AdrLinkTests.RepositoryFiles_AdrFileLinks_ResolveToARecord. The blog check now also tests ADR paths (AdrPathPattern), and the post is fixed in the same PR. Learning: main moves with every auto-merged blog PR, so fetch and rerun the blog check right before each push. A post that's new on main can break a rule your check doesn't cover yet.

- 2026-11-29 Draft PR #38 (chore/blog-check-false-positives, fa39e6e red, fe35b23 green) fixes #31's two Claude Review threads. (1) The link check now reads each post without its fenced blocks, code spans and <code> elements (a perl prose() filter), while the term and ADR-path checks still read raw text. (2) config-pins' gate.sh and gate-checks pins are whole-name PCRE matches, (?<![\w-])gate\.sh(?!\w), so the change applies to both runs. Learning: decoy fixtures in a test file trip the repo-wide config-pins run too, and that red is useful evidence that the bug is repo-wide. Name fixtures so they don't contain pinned words (gate-checks-name tripped the pin). Next tasks: #32, then #28.

- 2026-11-29 #35 (pr-automerge Dependabot hold): the fix is local on chore/automerge-hold-dependabot at eeeefa7 (Simon's test rebased as d9b85ed, plus 4268b35 test and eeeefa7 fix). pr-automerge tests 406/406, and the local full hook exited 0. The permission classifier DENIED `push --force-with-lease`, because rebasing a teammate's pushed commit means rewriting a shared branch. Stopped and reported. Learning: on someone else's pushed PR branch, don't rebase. Merge origin/main and add commits, so the push stays a fast-forward, or get approval first. The hold uses core.notice "PR #N ... by hand" so callInClaude's existing Dependabot notice tests still hold.

### 2026-11-29: PR #35, Dependabot hold landed without a force-push

- Cherry-picked the test commit and the fix commit onto origin's 579619d and pushed a fast-forward to 5c95534. The PR is still a draft.
- Red then green: 579619d gave 398/404 (6 of Simon's tests fail). With only the test commit, f217f46, it gave 398/406 (8 fail). The tip gives 406/406. pytest: 1583 passed, 7 skipped.
- Learning: the pre-push hook refuses a branch that is behind origin/main. Bring main in with `git merge origin/main`, not a rebase, so the push stays a fast-forward. Then amend the merge commit, before pushing, to add the Co-Authored-By trailer.
- Learning: actionlint and zizmor are off in the hook by default. Turn them on with `PREPUSH_ACTIONLINT=1 PREPUSH_ZIZMOR=1`. The plain `git push` reruns the hook with both skipped.
- The node tests run with `node --test .github/scripts/tests/pr-automerge.test.mjs`, the CI command at ci.yml:448.

### 2026-11-29: #32, the release blog jobs check the posts before pushing (PR #42, draft)

- release.yml's docs job and backfill-blog-posts.yml's backfill job now have a "Check the blog posts" step. It runs `bash .github/ci/check-blog-posts.sh` between the write step (`id: docs`) and the force-push, on the push's `if`.
- Tests are in `.github/scripts/tests/test_blog_post_check_before_push.py`. The step-order and `if` tests are structural. The behaviour tests run the step's `run` with `bash -e -o pipefail` against a temp root that holds a copy of `.github/ci`, with one bad post and one good one. check-blog-posts.sh resolves its own folder, so the copy checks the temp root.
- Learning: each pytest workflow test defines its own `load()` YAML helper. Copy it rather than import across test modules.
- Learning: in this shell, `rm` is aliased to a trash command. It printed "trashed" for a symlink I made and then removed.

### 2026-11-29: #28, CI runs every .github/ci shell suite (PR #44, draft)

- ci.yml's Hook tests job now runs `bash .github/hooks/pre-push.d/10-repo-tests.sh`, the hook's own step, in place of its single `check-coverage.test.sh` step. CI and the hook share one glob.
- The guard test is `.github/scripts/tests/test_ci_runs_every_ci_shell_suite.py`. It stubs every real suite plus a new one in a temp root and runs the step's `run`.
- The suites need only bash, git, perl, jq and shellcheck. They passed with dotnet, pnpm, aspire, gh and node off PATH. I tested that with a /tmp bin directory of /usr/bin symlinks minus those tools; `command -v` returns aliases here, so a list built from it isn't real.
- Learning: `rm` here is a gio trash alias that fails under /tmp. Use `/usr/bin/rm` for scratch dirs.
- main-rules is ruleset 28320511. Its required checks are Build Solution, Test Suite, Branch name, PR title, actionlint, zizmor, shellcheck, markdownlint and yamllint, all with integration_id 15368. Hook tests isn't required. The PR body gives the owner the gh api PUT command to add it.

### 2026-11-29: #35, hold-comment race fixed (d9d2a2d, draft)

- I fixed the race in review thread PRRT_kwDOV_wei869TRjJ (pr-automerge.yml:2235) with both designs:
  - `holdDependabot` waits until dependabot-auto-merge.yml's runs for the head have all completed, then reads the PR again and posts only if it's still open, on the same head and unarmed. A runs read that fails posts nothing.
  - `takeDownHold` deletes github-actions' marked hold comment on a Dependabot PR seen armed.
- Commits: 898b2c0 (tests; red, 6 of 414 fail), 23b5472 (fix; 414/414), and d9d2a2d (a merge of main 0dde869).
- Learning: the test fake's `listWorkflowRuns` now answers by `workflow_id`. The `dependabotRuns` option defaults to one completed run for the asked head, so the older hold tests still pass unchanged.
- Learning: the Claude Review notice test asserted that a Dependabot PR has no `runRequests` at all. It now filters to `claude-review.yml`.

### 2026-11-29: #45, slow shell suites split out of Hook tests (PR #46, draft)

- ci.yml now has three shell test jobs, each on a 5-minute timeout:
  - `hook-tests` "Hook tests", about 1m40s
  - `cleanup-tests` "Cleanup script tests", 1m38s to 2m23s
  - `watch-pr-tests` "PR watcher script tests", about 45s
- I chose the split over raising the timeout or speeding the suites up. The step timings came from `gh api .../actions/jobs/<id>` on run 46321527116.
- The test is `.github/scripts/tests/test_ci_hook_tests_layout.py`. It pins names, timeouts, no if/needs/continue-on-error, a pinned credential-free checkout, no permissions or secrets, and every scripts/tests and .github/hooks/tests suite in exactly one job.
- Learning: a ruleset read-modify-write with `|= (. + [...] | unique_by(.context))` is idempotent; I checked by running the jq twice. main-rules' bypass_actors is [], so the PUT can't drop any.
- Learning: never write a commit SHA into a PR body before the commit exists. I guessed one and had to correct it with `gh pr edit`.

### 2026-11-29: #43, Lint Markdown's markdownlint check before the blog push (PR #47, draft)

- release.yml's docs job and backfill-blog-posts.yml's backfill job get a "Lint the Markdown" step: DavidAnson/markdownlint-cli2-action at lint-markdown.yml's SHA (v25.1.0), with `globs: "**/*.md"`. It runs after "Check the blog posts" and before the force-push, on the same `if`.
- The test is `.github/scripts/tests/test_blog_post_markdownlint_before_push.py`. It checks the same `uses` and `with` as Lint Markdown's step, the order, the `if` and no npx. Its behaviour case runs markdownlint-cli2 on a README that breaks MD018 and skips without markdownlint-cli2, so CI runs only the structural cases.
- Finding: `.markdownlint-cli2.jsonc` ignores `docs/blogs/**`, so a post can't fail markdownlint today. The step guards the README.md and docs/README.md tables. Linting posts would need that ignore removed, a policy call left to the user.
- Mistake, fixed: `git worktree add ... <path to refs/remotes/origin/main>` fails when refs are packed. The `cd` that followed then failed, and `git branch --unset-upstream` ran in the main checkout and unset main's upstream. I restored it with `git branch --set-upstream-to=origin/main main`. Always pass `origin/main` as the ref, and chain the `cd` and the commands after it with `&&`.
- Learning: when a sibling PR merges, its worktree and that worktree's .venv-tests go away. Use the current worktree's own .venv-tests, which the hook builds.


