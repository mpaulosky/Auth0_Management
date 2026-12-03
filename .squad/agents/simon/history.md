# Simon — History

## Core Context

- **Role:** Test Engineer
- **Joined:** 2026-11-28

## 2026-11-30: add-secrets.sh r3 (GitHub_Secrets, lockout add-secrets-validation)

- Value checks that strip only '=' miss whitespace and CR: `TOKEN== `, `TOKEN=<tab>`, `TOKEN==\r` and `TOKEN=" "` all passed, and the token became a secret's name. Strip `[=[:space:]]` instead, and drop one trailing `\r` inside a single `parse_line` that both the check pass and the set loop call, so the two can't drift apart.
- Reuse a teammate's harness without clobbering their baseline: copy run.sh with SB and OUT made overridable, then diff your valid-file outputs against theirs, with the sandbox path normalised. One mismatch (M-tenv) turned out to be my reconstruction of her invocation, not the script.
- Assert on every case: rc, the `secret set` count, the exact list of error line numbers, no fake text in stdout or stderr beyond the repo name, and no `\r` anywhere. That catches both leaks and miscounted lines.
- When the rules allow testing only a copy identical to the live script, no mutants are possible. Cite the reviewer's earlier rc 0 outputs as the red evidence instead.
- Residual gap: a token line with any non-space value (`TOKEN==x`, or a non-breaking space) still passes. It can't be told apart from a real pair.

### #115 local review round 1 (8f78557 red, 2f5b86b green, 6c3e5df merge of origin/main)

- A process deadline must cover the exit, both output pipes and the stdin write together (Task.WhenAll(...).Wait(limit)), with stdin written on its own task. Waiting only on exit lets an orphan holding stdout, or a child that never reads stdin, hang the test past the deadline.
- Git isolation for test repos: hooks off with GIT_CONFIG_COUNT/KEY_0/VALUE_0 core.hooksPath=/dev/null (it overrides a repo's own setting), GIT_ALLOW_PROTOCOL=file, GIT_TERMINAL_PROMPT=0, GIT_CEILING_DIRECTORIES above the work dir, and refuse test env names (GIT_CONFIG_*, GIT_CONFIG_PARAMETERS, NO_PROXY) that would undo it.
- Heredoc regexes: stop at the first line that is the tag alone ((?:(?!tag\n).*\n)*?) without Singleline, or two heredocs with bash between them parse as one body.
- A run stopped at the usage limit left green edits uncommitted on top of a red commit: build and test them first, then commit; the red evidence is the earlier commit's message.

## 2026-11-30 — PR #127 (#118) pin rename, took over from Zoe after Mal's rejection (a75ee69d)

- Renamed `Repo_TestProjectsUsingTestEnv_AreTheOnesThatRunAgainstTheUi` to `..._AreTheOnesWhoseSubjectIsTheUi` (owner decision 4bbec7f9: subject, not runtime target). Head 23b23e1.
- References live beyond the test file: both UI test csproj comments name the pin, and so does the PR body. Use `git grep` plus `gh pr view --json body` for any test rename.
- PR body edit: fetch body to a scratch file, edit, check lines under 200 columns and that only headings start with `#`, then run `.github/ci/check-pr-description.sh` with PR_NUMBER/PR_AUTHOR/PR_TITLE/PR_BODY/PR_COMMITS (include the new commit subject) before `gh pr edit --body-file`.
- `dotnet test --project tests/Scripts.Tests.Unit -- --filter-class '*DiscoverTestsTests'` runs the class alone (50 passed).

## 2026-11-30: PR #115 local review round 2 (checkout guard)

- Outcome: pushed 95e49bf, PR left draft. Red deba807 11/68, green 753a5c2 68/68; extra red 09bb223 4/72, green 95e49bf 72/72.
- Learning: a symlink-resolving path guard must not call Path.GetFullPath first. It collapses ".." lexically, but the kernel follows a
  link before climbing, so `<tmp>/link/..` (link to `<repo>/tests`) is the repo root. Walk parts in order, resolve each link
  (relative targets against the already-resolved parent), then apply "..".
- Learning: rejecting GIT_DIR/GIT_WORK_TREE isn't enough to keep git off another repository; GIT_COMMON_DIR,
  GIT_OBJECT_DIRECTORY and GIT_INDEX_FILE redirect its writes too.

## 2026-11-30: PR #127 operand fail-closed (River rejection ba4256e5, took over from Zoe)

- Outcome: red 2a26daa (unit 7/65 failed, parity 4/67 failed), green 04789a1 (65/65, 67/67), merge of origin/main 5787c68. Local only: PR #127 had already been squash-merged (f79b5c9, head 8535204), and its branch was deleted, so the push and the issue comment waited on the lead.
- Learning: check `gh pr view N --json state,mergedAt` before taking over a PR revision. A takeover can arrive after the merge.
- Learning: merging origin/main after a squash of your own base conflicts on every file that both sides touched. If `git diff <old head> origin/main -- <files>` is empty, take `--ours`.
- Learning: in a bash printf, `%%` in an *argument* (not the format) stays doubled. Check generated parity expected.stderr files for it.
- Learning: a mutant must compile. A dead-code mutant failed with CS0162 under warnings-as-errors and proved nothing. `IndexOfAny` with one char doesn't bind on a span, so use `IndexOf`.
- Mutants for the `$`/`@`/`%` check: dropping `%`, dropping `@`, keeping `$` only, and applying the check to IsTestProject were each killed by at least one unit row, and the first three by parity cases 54 to 57 too.
- Final: as the lead directed, opened draft PR #132 (fix/118-operand-fail-closed, head 5787c68). Its diff against origin/main is River's change only. Posted the follow-up on Application_Factory#226 (issuecomment-7297183491).

### 2026-11-30 — PR #115 Copilot findings (orphan, ceiling link, non-exec PATH)

- .NET Process can't setsid/setpgid the child before exec; a `python3 -I -c "os.setsid(); os.execv(...)"` launcher keeps the pid, so `kill(-pid, SIGKILL)` (DllImport libc) reaches orphans that left the process tree but not the group. LibraryImport needs AllowUnsafeBlocks here; DllImport + DefaultDllImportSearchPaths builds clean under AnalysisMode=All.
- git's GIT_CEILING_DIRECTORIES compares against the physical cwd: derive the ceiling from the link-resolved path, never the lexical one.
- Tool lookup must check execute bits (File.GetUnixFileMode), not File.Exists.
- Revert-to-prove runs can trip CA1823 (unused const) under warnings-as-errors; pass -p:TreatWarningsAsErrors=false for the revert run only and record it.
- Commits: red 0da371c, green 84f38d9, merge 9466eda; 76/76.

- 2026-11-30, PR #115 Copilot round 2: Process.Kill(entireProcessTree: true) SIGSTOPs each process and captures its children before killing it, so run it BEFORE kill(-pgid): a group kill first kills the parent and a setsid child gets reparented out of the tree (reproduced with python os.setsid). Keep the group kill after it for orphans; the kernel won't reuse a pid still naming a live process group. A session child left by an already-exited leader is unreachable either way.
- xUnit v3 collection definitions must be public (xUnit1027), and an empty public class trips CA1515. To avoid a suppression, make the test class itself the [CollectionDefinition] and expose the name as a public const. Guard it with TestContext.Current.TestCollection.TestCollectionClassName == typeof(DefClass).FullName; it is null when the definition isn't found.
- The xunit v3 in-process runner takes -method / -class filters, not --filter-method.

- 2026-11-30 #105 follow-on, PR #136 (draft, head 6f04913): merged origin/main; scratch-dirs.test.sh conflicted add/add with #106's version. Resolved by taking main's whole (depth bound, has_line, run-time stub mktemp) and keeping our 12-suite SUITES list; diffed our side's lost lines first to confirm each was superseded. 35/35 green; mutants (pre-commit guard reverted, watch-pr cd -P removed, nested exit 3 removed) all killed. Learning: when a follow-on branch's new test file is also added on main by the first PR, diff `git show HEAD:<f>` against the resolution and check every `<` line is superseded before committing. Template-owned (ADR 0016): pre-commit/pre-push hook tests and scripts/tests check-git-hooks, sync-copilot-review, watch-pr; port comment posted on Application_Factory#226.

- 2026-11-30 PR #136 round 1 (#105): a hand-kept suite list (scratch-dirs SUITES) needs a completeness case that scans the tree (column-0 `NAME="$(mktemp -d)"` under the three test folders) with a commented EXEMPT list, failing on a stale or doubly-listed exemption too. Red first by adding the case with an empty EXEMPT (b4b9e0d, 35/1), green by filling it (4f0552a, 36/0). Mutate via a copy named `*.mut` beside the original, so the scan doesn't pick up the mutant as an unlisted suite.

- 2026-11-30 (#137, PR #139): Moved GetRoot_WebAppResource_ReturnsOk to tests/UI.Tests.E2E/WebAppResourceTests.cs on WebAppFixture (BaseAddress + plain HttpClient; fixture already waits for WebApp healthy, so no fixture change needed). The pre-push hook rejects `chore/{issue}-{slug}`; chore branches must be `chore/{slug}` (only feature/fix/hotfix carry the issue number). tests/ is not Template-owned under ADR 0016. Stale comment left in DiscoverTestsTests.cs above Repo_TestProjectsUsingTestEnv_AreTheOnesWhoseSubjectIsTheUi ("a follow-up moves that test") to avoid conflicting with #132. UI.Tests.E2E runs locally without passing secrets explicitly (17/17 passed).

### 2026-11-30: #123 config-pins readonly + reserved lookalike host (PR #145, draft)

- `readonly -f` catches only a later second definition. Prove it with a scratch clone that has a tracked `docs/leak.md`: plant the line, run full and `--terms-only`, then revert each readonly line alone to show the plant goes green again.
- A readonly line needs its own pin, or deleting it fails nothing. I widened the existing "pin_email is readonly" check to "result, unmatched and pin_email are readonly", so the count stayed the same (277/26). scratch_failures names that check too, so update it there as well.
- I dropped pins_intact. Each fact it checks has a known residual that defeats it (PATH or hash git, a shadowed type, an eval'd term_pins, GIT_DIR). Review is the control.
- Full mode can look red under a plant only because of the incidental grep-128 case. Read the email line itself, not the exit status.
- A PR body must not contain a real-provider address, because check-pr-description runs the email pin on it. Describe the planted address in words instead.
- The pre-push hook rejects a branch that is behind origin/main. `git merge origin/main` is allowed; rebase is not.
- A loop's fixture with no EXPECT_GH_BASE_REPO can never fail, because the fake gh exits 2. Check that a negative case can go red before trusting it.

### 2026-12-01: PR #132 revised to option (b) (decision d1607253)

- UsesTestEnv is now honoured only as one plain unconditioned `<UsesTestEnv>true</UsesTestEnv>` in a top-level PropertyGroup of the project's own .csproj; everything else (Condition, Choose/Target/item, second declaration, non-plain value, any csproj Import, UsesTestEnv in .user / Directory.Build.props/.targets / Directory.Packages.props up to root or files they import by plain path, unfollowable Imports there) is false with `::warning::<name>: <reason> in <file>; counting UsesTestEnv as false`. Plain false is silent. Commit 58952f9, merge ca6e753.
- Learning: when a fail-closed model keeps leaking, replace "evaluate like MSBuild" with "accept one exact form, warn on everything else" and scan with Descendants(), not top-level Elements(); the old top-level-only read was the root of River's four fail-open forms (mutant M3 reproduces it).
- Learning: parity stdout is compared exactly, so warnings carrying absolute paths only fit `--list` cases (stderr regex); assert uses_test_env values in unit tests.
- Mutants killed: element Condition ignored, .targets not scanned, top-level-only read, value trimmed.

## 2026-11-30 — #5 first half (check_gh_repo tests + parity), branch chore/check-gh-repo-cs

- Parity: 204 cases under .github/scripts/parity/check_gh_repo/, recorded from check_gh_repo.py at d294677 (Python 3.14.10, shfmt v3.14.1) by its record.sh. Validated through the real harness with a throwaway .cs shim that execs the .py: 204/204 green. The harness's SearchPath needed shfmt's folder added.
- Ported 1,013 unit cases (CheckGhRepo/, a throwing stub of the API in CheckGhRepoStub.cs) and 23+1 job tests (Workflows.Tests/GhRepoJobTests.cs). The map has 1,036 rows and drops none.
- Red: unit 1010/1012 fail (NotImplementedException); parity 204/204 fail (no check_gh_repo.cs); job 22/24 fail.
- Learned: config-pins pins ".sandcastle/" and "sandcastle". Any port of a fixture that names it must add the new files to SANDCASTLE_LOWER_EXEMPT and SANDCASTLE_DIR_EXEMPT.
- Learned: pre-push step 50-test refuses red test-first commits. A red-first branch can't be pushed without the implementation (no --no-verify).
- Learned: Python's splitlines() also splits on U+2028 and similar characters, so use split("\n") when aligning generated bodies.

### 2026-11-30: #4 claude-review pytest port (PR #147, draft)

- Ported 528 cases (6 suites) to tests/Workflows.Tests/ClaudeReview. The map is docs/migration/pytest-map-claude-review.tsv. It now has an optional 5th note column, for changed inputs such as fixed strings replacing seeded random.
- The Write tool strips trailing tabs, so TSV rows for Facts must be appended from a shell. Flag this as a deviation.
- JsonSchema.Net 9.x is OSMF EULA; pinned 8.0.5 (MIT) and Dependabot ignores >= 9.
- With jq off PATH, tests failed with misleading assertions. RunStep now calls RequiredTools.Require("jq") when the step or a fake on PATH calls jq.
- dotnet format puts a comment line that follows a trailing `// comment` on a statement at the trailing comment's column. Put comments on their own line.
- check-pr-description.sh forbids naming Application_Factory issues in a PR body; say "the Template's tracking issue".
- The `rm` command in this shell trashes files through gio, which fails under /tmp. Use /usr/bin/rm.

### 2026-11-30: #117 remaining workflow-structure suites port (branch chore/port-remaining-workflow-suites)

- Ported 118 cases (7 suites) at 7e6d0ad, counts equal to the issue's dad02bf table. Map grew 16 to 134, none DROPPED, no note column.
- pytest compared PyYAML-typed values, so structure checks need typed reads: WorkflowFiles.ToJson types plain scalars by the YAML 1.2 core
  schema and keeps quoted/block scalars as strings; Truthy mirrors `not step.get(...)`. A quoted `timeout-minutes: "5"` mutant proves it.
- Python's `list.index(step)` becomes JsonArray.IndexOf, which is by reference: look every step up in the SAME parsed array, or IndexOf is -1.
- After a red run against stubs, rebuild before anything else: a mutation run on the stale stub binary failed every case and looked like a result.
- xunit TRX testName escapes `"` and `\`; unescape before matching map rows' arguments.
- markdownlint-cli2 is required, never skipped: prefer Repo node_modules/.bin (the package.json pin, which CI's prepare.sh installs) then PATH.
- Each worktree needs its own `.venv-tests` (git-ignored) to collect with pytest; build it as 78-pytest.sh does.
- The ci.yml comment at line 367 names test_ci_hook_tests_layout.py; left stale for #6 (no workflow edits in #117).

- #117 (PR #151): Architecture.Tests' AdrLinkTests scans .cs files for `docs/adr/NNNN-*.md`. A test fixture that writes such a path must not hold it as one literal (use a constant for the file name). Run Architecture.Tests before pushing a port with ADR-shaped fixtures.
- #117: check-pr-description.sh reads every commit SUBJECT (CI fetches them from the API), and a repo-relative `docs/adr/` in one fails it. A pushed subject can't be fixed without a rewrite, so never put `docs/adr/` in a commit subject. Run the check with the real PR_COMMITS before every push, not only before opening the PR.

- #117 round 1 (PR #152, Mal): a port PR updates any comment, workflow YAML included, that names the .py it deletes. "No workflow changes" is not a rule. Only claude-review.yml is frozen by #2. Precedent: #115. Grep the deleted names before pushing; only docs/migration, docs/blogs and "Ported from" may remain.

### 2026-11-30: #152 Copilot round (#117)

- YAML-to-JSON helpers must honour explicit tags before implicit typing: YamlDotNet keeps `!!str` as `scalar.Tag == new TagName("tag:yaml.org,2002:str")` on a Plain-style scalar, so a style-only check types `!!str 5` as 5.
- `x as JsonObject ?? []` hides a missing required key. Assert the key exists first, and prove it by deleting the key from the real file (the test passed before the fix).
- A step that runs a repo script needs `RequiredTools.Require` for every non-coreutils tool that script calls (check-blog-posts.sh: git and perl), not only the ones the test names. Running the tests with that tool off PATH (tooloff.sh) shows whether each failure names it.
- To test a check on YAML text, pull the check out as a predicate the real-file test shares, then feed it parsed text through a theory.
- The xUnit v3 native runner writes a TRX with `-trx <file>`; it doesn't take `--report-trx`.

### 2026-12-01: #132 walked non-XML file tests (after Mal rejected b752342)

- A test of a fail-closed exit should cover every file the reviewer's thread names, and both script modes (--list and --output). Under --output, also assert that no output file was written.
- A mutant that swallows `catch (XmlException error)` must drop the variable as well. Otherwise CS0168 (warnings as errors) breaks the build and it only looks like a kill.
- `XmlException(string, Exception)` has no line info, so its Message is exactly the text you pass it, and a StartsWith on the path is stable.
- DiscoverTests parity class: `-class Scripts.Tests.Integration.DiscoverTestsParityTests` (66 cases). The unit class is `Baseline.Tests.DiscoverTestsTests`.
- Gap left open: IsTestProject reading a nearest Directory.Build.props that isn't XML still throws without the path. It was the same on main.

- #132 round 2: auto-merge merged the PR at c5df156 while I was still working on it. My push then recreated the deleted head branch, and `gh pr edit` changed the merged PR's body. Before every push and every body edit, run `gh pr view <n> --json state,isDraft,headRefOid`, and stop if the PR isn't OPEN at the head you expect.

### 2026-12-01: PR #159 round 1 (#83), successor to Zoe after River's rejection

- A paren-counting guard parser must blank quoted strings first. `'(?:[^']|'')*'` and `'[^']*'` blank the same characters, because `''` reads as two adjacent strings. So the escape form is an equivalent mutant, and the simpler regex is enough.
- Each quote kind needs a TRUE row (`(x != ")(")`) as well as a FALSE one. A false row alone passes whether or not that kind is blanked, because the leftover-quote check returns false anyway.
- When a node harness's default event changes, rerun the key behaviours on both events (an onBothEvents helper). On each event, assert what the run does itself and what it leaves to the other job (the leftForPat list).
- pr-automerge's noRequiredCheckState returns null on a PR event, so the noCiCheck and heldForApproval notices can't fire there. Don't write PR-event tests that expect them.
- A node mutation copy needs the whole `.github` directory: the harness reads claude-review.yml too. If it's missing, an unrelated test fails with ENOENT and looks like a kill.
- Append node tests at the end of the file so every `const` helper they use is already defined.

### 2026-12-01: #154 IsTestProject names a props that isn't XML (PR #162, draft)

- The walk's wrapper is now one helper, `NotXml(file, error)`, and IsTestProject's props loop throws it too. 8 new cases (4 placements x --list/--output) went red on main, then green. Unit 142/142, parity 66/66; the repo pin's output was byte-identical to main's.
- To reach a props only through IsTestProject, use `Project(tmp, ...)` (no IsTestProject), not `AppCsproj`, which sets it in the .csproj. IsTestProject runs before Entry, so it throws before the walk ever reads the file.
- Mutant `throw error;` breaks the build (an analyzer), and the test run then uses the previous mutant's binary. Use `throw;`, and delete bin/obj before each mutant build, so a build error can't pass as a kill.
- `gh pr create` with `--label` failed with a GraphQL error. Creating the PR without labels and adding them with `gh pr edit` worked.

### 2026-12-01: #164 IsTestProject names a .csproj that isn't XML (PR #170, draft)

- The .csproj read in IsTestProject now goes through `NotXml`, like the props loop. 8 new cases (alone, nested, sorted after a valid project, under a props that sets IsTestProject true; x --list/--output) were red on main and are now green. Unit 2137/2137 (DiscoverTests class 150), parity 66/66. Repo --list and --output were byte-identical to main's.
- A `{ } value` pattern at method scope clashes with the props loop's `{ } value` (CS0136). Use `own.HasValue`/`own.Value`.
- In this shell `rm` is aliased to gio trash, which fails under /tmp. Use `command rm -rf` for bin/obj in mutant scripts.
- Mutants edited by line number with sed (and catch variable dropped) built clean: rethrow, basename-only, swallow-to-null, swallow-to-false each failed exactly the 8 new cases.

### 2026-12-01: PR #172 round 1 revision (#166), successor to Zoe after Mal's rejection

- check-blog-posts.sh's cp into config-pins' scratch repo runs BEFORE #93's -r guard in the link loop. The fix copies only readable posts (a `readable` array filtered with -r), so an unreadable post keeps #93's one error. Head d5161cf.
- "Exactly one error" tests must count every `::error::` line except the closing one, not only lines naming the post: a run-level error (cp's) names no post and slips past a path-anchored count.
- A pair fixture (unreadable post + readable post naming a forbidden term) proves both halves: no cp error, and the readable post still reaches config-pins.
- Don't assert `!= *"cp"*` on output: mktemp names are random letters and can hold "cp". Match `cp:` and the error's own text.
- shfmt (via .editorconfig, run with no flags) re-indents a `[[ ... &&` continuation after a `"$(...)"` operand. Hoist the command substitution into a variable first.
- A scratch copy of .github without docs/blogs fails the 2 repo-post cases: baseline is 86/2, so a kill is a count above that. Red at 0bfea26 86/2 in-tree; green 88/0; mutants copy-all-posts 84/4, drop-cp-check 85/3.
- The PR branch was checked out in Zoe's worktree, so I worked on a local branch and pushed with `HEAD:refs/heads/<branch>`; the pre-push hook accepted it.

### 2026-12-01: #6 Remove pytest, ruff and the Python test tooling (PR #191, draft, head 7a2e55e)

- 18 files, +83/-963. config-pins now has `no_py_files` (git ls-files '*.py' empty, fails closed when git fails) plus 4 gone-pins (requirements, 76/78 steps and fakes, python-tests job, pip Dependabot entry, venv/pytest_cache ignores). Red 276/5, green 281/0.
- pre-push.d.test.sh: `only_listed_steps` fails on any NN-*.sh not in STEP_FILES. Red 158/1, green 159/0. Mutants: putting main's 76 or 78 back fails it.
- lint-edited-file.test.sh: bad.py and UPPER.PY are left alone, and a *.py exits 0 without git. Red 397/2, green 399/0. The `*.py) kind=shell` mutant is equivalent for bad.py outside scripts/ (a non-.sh shell file exits 0 there). Only the no-git case kills it.
- Workflows.Tests 820/820 after deleting PythonTestsJobTests.cs.
- The branch standard is `chore/{slug}` with no issue number: the lead's `chore/6-...` was refused by the pre-push hook. I renamed it to chore/remove-python-test-tooling.
- YAML edits go through Edit only. A python3 rewrite of ci.yml was denied, as the rule says. Shell files also belong to Write/Edit (script-edits.md), so lint any you change by another route yourself.
- check-pr-description forbids the term `gate.sh` in a PR body (a config pin). A body line that starts with `#165` trips MD018, so write "PR #165".
- Parent #2's grep is still blocked by 21 blog posts plus the index, about 10 provenance comments in tests/ that don't point at docs/migration, and .claude/rules/script-edits.md. All of these are listed in the PR body for the owner.

- #191 round 2: reworded the 10 provenance comments in tests/ that named pytest without pointing at docs/migration ("the Python suite", or the map's path) in 1b65b88, merged main, and pushed e95d0b6, still a draft. The parent's grep now matches outside docs/blogs and .claude only on MergeCheckTests.ClaudeOnly.cs:189,191, the map-reading test (its name and the map's path in code). I left those as pointing at the map. Workflows.Tests 820/820, Scripts.Tests.Integration 646/646.
- The pre-push hook refuses a branch behind origin/main. Merge main (never rebase), then push.

- 2026-12-01 PR #192 (#189 PR size), Claude Review's two findings, f54c93b. size:exception now counts only when the repository owner added it: the sender of the labeled event that adds it, else the PR timeline's latest labeled actor read with `gh api` and the read-only token (pull-requests: read). An unreadable adder fails closed, and the diff step runs without GH_TOKEN. PROCESS.md adds the rule that agents never add the label, since a session posting with the owner's token counts as the owner. The real diff step's held rows already match the parser, and they now have tests: real step plus hand-written. 10 mutants were killed on a scratch copy, and one equivalent survived (`*labeled`: unlabeled clears SIZE_LABEL). Workflows.Tests 878/878. Lesson: the RoutedGh fake with FAKE_GH_ROUTES/FAKE_GH_LOG covers gh calls in shell steps.

- 2026-12-01 PR #192, Copilot's two findings, 5d1c97e. Over the cap, the messages now give INDEX's read and unread counts instead of CAP, because a batch also stops at 300,000 bytes: 33 pieces of about 38,500 bytes give 28 read. PR Size is added to pr-automerge.yml's workflow_run list and to PrAutomergeTriggersTests.CheckedWorkflows. Workflows.Tests 880/880. Lesson: a diff line is the file line plus 1 byte, so to make a piece just under MAX_PIECE_BYTES, size the file lines for the diff's bytes. Open gap: from 9 to 32 pieces the byte limit can still leave pieces unread with only the target warning.

### 2026-12-01: PR #198 (#7 part A) round-1 fix, successor to Kaylee

Mal rejected fd1c2bd because the recording parts over 4 KiB were stored only as SHA-256 plus length, so a mismatch showed two hashes. Fixed with option 1 at 181a8c6. Each hashed UTF-8 part now also keeps `runs`: its text, with any run of one character 8 or more long written as `{c*count}`, cut to the last 1 KiB when longer. `Differences` compares the runs and reports the first line that differs. Tests went red first (6 failing against stubs), then green. A 1 KiB tail would not have fit: notes.jsonl was 38,215 of 40,000 bytes and 13 tails add about 13 KB. The run-length form is complete and fits (39,697 bytes, about 300 to spare). Re-recorded from the unchanged Python. Only the 13 hashed lines changed, each gaining `runs`, with the same hashes. Mal's é→è / €→₤ mutant on a scratch copy now reports `line 3, recorded: "  {é*4000}", this run: "  {è*4000}"`. Still 6 pieces. Learning: when a fixture is limited by size, summarise repeated filler with a run-length form rather than keeping a byte slice of it.

- 2026-12-01 PR #196 round-1 fixes (successor to Zoe): merged origin/main (692844b), then 57dff49 added tests to ReleaseSummaryJobTests.cs pinning backfill's `!cancelled()` if: (W6), release.yml docs/prompts `always() && needs.plan.result == 'success'` (W7), and running the claude step with a stub CLI at $RUNNER_TEMP/claude-cli/package/claude that fails one of three PRs (W1: exits 0, a .status per PR). Each killed its mutant on /tmp/lr196/scratch. Workflows.Tests 931/931, Scripts.Tests.Unit 3238/3238, ci shell suites pass. Body: setting-sources user bullet fixed, release run named as closing #52, Review rounds rows added (pending). 6 pieces. Lesson: a job if: without a status function gets success() added; pin the whole condition string.

- 2026-12-01 PR #198 (#7 part A), Mal's lone-surrogate re-review, successor to Kaylee, head 36cb06a. Steps.RunEach runs a ported step's Python then C# without the recording and hands each run to a check callback (files as the run left them). NotesStep_ALoneSurrogateInTheSection_FailsInBothWithNothingWritten holds both to exit 1, empty stdout, no GITHUB_OUTPUT, and the Python's stderr to a UnicodeEncodeError traceback. 4 C# mutants on /tmp/lr198/simon-mut (lenient UTF-8, write-first, print-first, catch-return-0) all killed. Workflows.Tests 969/969, Scripts.Tests.Unit 3213/3213, 7 pieces. Body: warn 52 runs, part-B question states part A's stderr exemption (Python traceback only), Review rounds row added. Lesson: a run the recordings can't hold (stderr differs) still needs exit code, stdout and files pinned, through an unrecorded run of both implementations.

- 2026-12-01 PR #203 (#7 part B) round-1 R2, successor to Kaylee, head 557d1ff (fix b654ab1, origin/main merged). Two recorded check runs (traceback: true) put a raw 0xFF path into the merge chain's ls-tree, one for the head branch and one for the stale branch. In both, the Python gives a UnicodeDecodeError traceback, exit 1 and no skip, and the C# matched with no change. Mal's widened-catch mutant fails the stale run (skip=true), and a lenient Git.Capture decode fails both. Workflows.Tests 1060/1060, Scripts.Tests.Unit 3238/3238, 7 pieces. Lessons: .NET can't write a non-UTF-8 file name, so create it with `sh -c "... \"$(printf 'raw\\377')\""`, then remove it from the checkout after the merge so the recording's file scan never reads it. An rsync'd scratch of a worktree still shares the worktree's gitdir through its .git file, so don't run git commands in the scratch. R1 (types the schema never gives) is surveyed and waits on the owner (Q32). The check step parses no JSON (jq does), so every difference is in resolved.

- 2026-12-01 PR #203 R1 under team decision Q32 a, head d72d317, 7 pieces. ResolvedThreadsTests.SchemaTypes.cs runs each case the schema never gives through Steps.RunEach, unrecorded: 13 pins of the C#'s exit 1 with an empty GITHUB_OUTPUT, each stating what the Python did. A second theory holds the C# to the Python on 13 nulls and empty lists the schema can give. All 13 already matched, so nothing was ported. The ThreadPages fake gained FAKE_RESPONSE for raw answers, because jq can't write NaN. Sort and path mutants failed 6 pins. Workflows.Tests 1086/1086, Unit 3238/3238. Lessons: `squad lockout submit` finds its record only from the main checkout, not from a worktree. `new JsonArray(null)` is ambiguous, so cast it to `(JsonNode?)null`.

- 2026-12-01 PR #206 (#204) final-review fix, successor after River's REJECT at 213d331, head 48686f3 (tests only, origin/main merged first). 44 mutants of every guard #206 adds to ReleasePost.cs, run on /tmp/simon206mut scratch copies: 41 killed, 3 left. Two can't be reached: git failing in a fresh temp dir, and TermLines' catch. One is equivalent: TitleNamesATerm's pins-exist check. River's :632 is killed by a stub-pins theory covering exit 0/1/2/3/127/128 with and without a FAIL line. River's :732 is killed by root's ai-summary-check.md as a file, a symlink, a dangling symlink and a folder. A stub check-blog-posts.sh records its scratch, which kills the .git link and the scratch-delete no-ops. Scripts.Tests.Unit 3272/3272, 1 piece. Lessons: a mutant `if (false)` fails the build on CS0162 and `;` fails it on CS0642, so use `Environment.TickCount64 < 0` and `{ }`. "Drop the condition" must keep the side-effecting calls in the condition. `pkill -f` on a pattern that matches your own shell kills it; use SIGINT on an anchored pattern so the runner's finally restores the source. A title that names a term only inside an HTML comment (check_owned_files) is the case that separates the title-as-given check from the row check.

- 2026-12-02 PR #206 (#204), Claude review fix at 79acf8d: TermLines and SummaryPassesPostChecks now make their scratch inside the try, delete it best-effort (DeleteScratch), share one catch filter (ScratchFailure), and TryParse hit numbers. New ReleasePostScratchTests (non-parallel collection) set TMPDIR/PATH; a PATH holding a non-executable git/bash (no shebang) is a root-proof way to get a Win32Exception from Process.Start, and a stub that rm -rf's its own scratch is a root-proof failing Directory.Delete. chmod 000 test now probes listability and skips (root). 13 new mutants all killed; 57 total, 55 killed. 2 pieces. Review rounds Round column must be a number, Final, or "Claude Review" (check-pr-description.sh).

- 2026-12-02 #206 Claude re-review (Low, ReleasePost.cs:700): a pin FAIL whose hit list parsed no line was silent. Fixed at b6a68fb: TermLines reports `missed` when hit lists < FAIL lines or an entry isn't `docs/blogs/<n>.md` (the only form config-pins prints for the scratch repo; variants are warned, not parsed); RedactTerms removes what parsed, then warns without quoting output; TitleNamesATerm counts a miss as a hit. 18 new test cases; 11/11 mutants killed. Learnings: run mutant `dotnet test` with cwd at the worktree root (global.json picks the MTP runner, else VSTest build-fails); main's check-pr-description.sh needs its tests/config-pins.test.sh beside it.

- 2026-12-02 PR #206 (Claude review, PRRT_kwDOV_wei86-hF80): SummaryPassesPostChecks checked only the raw post, but the docs/index.html card (PostExcerpt/PlainText, Html.Escape) can join a term written in pieces; term pins git-grep every tracked file, index.html included. Fix 1ee5d4e: the card, as the page writes it, is checked as a second scratch post (ai-summary-check-card.md, under a heading). Only the post and the card publish the summary. Sweep in ReleasePostTests.TermReadings.cs: 22 cases red before the fix (* and ** emphasis, code spans, backslash escapes, numeric entities, &period;, links, images); comments already joined in the post (SanitizeMarkdown drops them); Shorten's mid-word cut can make a term with no markup. 8 mutants on the new code, 7 killed, 1 equivalent (no Html.Escape). Lesson: a test file's comment that names a pin term fails config-pins once staged; stage new files before running the pins.

- 2026-12-02 PR #210 (#7 part C1) round 2 at cf5f5ce: REJECT. A limit mutant made by editing the constant is a false kill when the test builds its inputs from that same constant (DiffStep.Constant): leave the constant line and append `NAME += 1` instead. That left 9 comparisons unpinned from above (PIECE_BYTES, CONTEXT_BYTES, TOTAL_BYTES). Also test .NET-default divergences as Python mutants (byte vs char lengths, `\w` with combining marks, TrimEnd). A recording with a Python temp path fails when the test host sets TMPDIR (the step env doesn't inherit it). Mutate a heredoc without editing YAML: a scratch-only env hook in the C# step loader; run the xunit v3 dll directly with `-class`.

### 2026-12-02 — PR #215 (#213) round 1 revision for Zoe's REJECT (successor to Kaylee), head 066db73

- **Making a pin agree with the code it emulates:** don't patch the one divergence a review found. Emulate the code's output literally, meaning the file as ReleasePost leaves it with its blocks emptied and the markers kept. Then add an oracle test that runs the real code and the real pin over the same layouts, and check across TWO releases. A README START with no END is owed by the next release, not this one.
- **Divergences a regex port hides:**
  - .NET's `\s` is Unicode, so it matches a no-break space; perl matches that only once the text is `utf8::decode`d.
  - ReadText treats a lone `\r` as a newline.
  - The order of substitutions matters when markers nest.
  - An earlier removal step can swallow a later block's START.
- **Mutate both sides:**
  - Shell mutants: the shell suite plus the C# theory.
  - C# mutants of the emulated code: rebuild each one, and clear bin/obj after the last so it isn't left holding a mutant build.
  - Re-run every mutant after adding cases, because the counts shift.
- **Stage new files BEFORE running config pins.** A pin greps tracked files only. My new C# file's field name and a regex literal (`COPILOT_SYNC_PATTERN`) both tripped #197, and only the pre-push hook caught it. Read a pin's pattern via `^[A-Z]+_SYNC_PATTERN=` with `.Single()`, so the test never spells the name.
- **shellcheck SC2319** flags `[[ ]]; result "x" $?` when a later `$?` in the same function follows. The fix is a helper that does the `[[ ]]` and `result` in one place.

## 2026-12-02: PR #210 round-2 re-review at 896949f (REJECT)

- Learning: check each "equivalent" survivor against every caller of the mutated function. `kind_of` gets git's quoted ASCII path from pr.diff but raw paths from `context_files`, so a reason that holds for one caller can be false for another. Prove it with a scratch run that diffs the output with and without the mutant.
- Useful: re-running the author's whole mutant list through their hook in a scratch clone, and re-recording with WORKFLOWS_TESTS_RECORD=1 to confirm the recordings, are both cheap.

### 2026-12-02: PR #208 round-4 body fix (successor to Wash) and PR #216 final review (REJECT)

- #208 body only, head b9cae55, lockout pr208-team-state-r4 submitted. Linters: markdownlint skips `.squad/`, `.claude/agents/` and `.github/agents/`, which together hold all 18 of the PR's Markdown files. yamllint skips `.squad/` but not `.claude/agents/`; a probe confirmed it. The casting paragraph now says `squad upgrade` writes the flat `casting-*.json` (init copies only the manifest entries it doesn't overwrite on upgrade), and that no reader of those flat paths was found. The class sweep also corrected:
  - `.squad/backend/` comes from the opt-in `squad_backend_*` tools (`--experimental-backend` or `SQUAD_EXPERIMENTAL_BACKEND=1`) on the local state backend, and holds `harnesses/` too.
  - nap archives entries more than 30 days old first. The size walk is only a fallback, and it reads the first date in each `###` heading.
  - nap moves the history sections before the last five, Core Context aside, in a history over 15 KB.
  - The pre-push summary's "N ran" includes the skipped steps.
  - More markdownlint rules than line length, headings and lists report.
- #216 final at bb927f9: REJECT. The archive keeps 9 MD012 runs, the class #208 round 2 rejected and b9cae55 fixed only in #208's diff. The body also states nap's fallback as its whole rule.
- Lessons:
  - When a PR is split, the fix for a defect class lands only in the half that was reviewed. Re-check the other half for every class fixed after the split.
  - Read the tool's source for a claimed rule. A comment or a run's outcome can hide a branch the source takes first.
  - `grep` here is ugrep. Long `.{0,N}` context patterns over UTF-8 hit its complexity limit, so use `python3 -I` for masked context.

### 2026-12-02 — PR #215 (#213) Claude review round, two Lows fixed at d6ab983

- F1: `unmatched_but_releases` treated a failed `git ls-files` as "untracked" and skipped the file. Fix: capture its status. On failure, print a `config-pins:` error, add 1 to GREP_FAILED and return 2. The test came first: a git shim whose `$3 == ls-files` exits 128, checking the exit, the message and GREP_FAILED+1 in one substitution (`echo "exit $?, GREP_FAILED $GREP_FAILED" >&2` inside it). Sweep: an unchecked `mkdir -p`. `released_case`'s setup was unchecked too, so a failed `git add` made a pass case pass vacuously. A mutant that fails `add` now fails all 33 cases.
- F2: a static readonly field initializer that reads a file → TypeInitializationException for EVERY test in the partial class (148 failed at 066db73). Now a static method: only the 44 theory rows fail. Lesson: never read files in a static initializer of a big partial test class.
- Proof-mutant gotcha: appending a line AFTER a script's final `[[ $FAILED -eq 0 ]]` changes its exit code and adds a false failure. Insert scratch breakage mid-file.
- Copilot left 3 comments at d6ab983 (I didn't act on them): utf8::decode's result is ignored, so invalid UTF-8 still gets its blocks exempted; a duplicate of F1; and no direct tests for the mktemp/released failure branches.

## 2026-12-02: PR #210 re-review at 866f601 (REJECT)

- "Never yields a surrogate" held for git paths decoded with `replace`, not for `os.walk` names (surrogateescape) reaching the same `printable`. List every source of a function's argument (git, filesystem, env) before accepting an "equivalent" survivor. I missed this one at 896949f.
- .NET lists a non-UTF-8 file name with U+FFFD and can't open it (FileNotFoundException): a standing trap for Python-to-C# ports that walk the filesystem.
- An order case for surrogate names needs a character between U+DC80 and U+FFFD (U+FF21); `é` alone doesn't kill a U+FFFD-order sort.
- `git checkout -- tests` in a scratch copy also reverts a scratch hook kept under tests/; restore paths one by one.


## 2026-12-02: PR #216 final re-review at 9c26439 (APPROVE) and PR #208 body cut

- Verify a "only blank lines removed" claim by rebuilding the new file from the old one and comparing bytes, then lint both with the ignores off and compare per-rule counts.
- Under Q55 a / Q57 a, correct but leftover wording goes to a follow-up issue (#220), not a REJECT.
- Q53 b body cut: keep what the diff shows, test and privacy results, the piece count with the over-target reason (docs/PROCESS.md asks for it) and the Review rounds rows unchanged.
- #208 body edited only (head b9cae55); a size quoted from a sibling PR goes stale when that PR gets a commit, so name the sibling's SHA beside it.

### 2026-12-02 — PR #210 r4 (lockout pr210-7c1-r4): os.walk surrogate names

- A name from os.walk is a str with surrogateescape: a non-UTF-8 byte becomes U+DC80, which git's replace-decoded output never makes. "Only git names reach X" isn't enough to call a printable() mutant equivalent. Check every walk.
- To pin a sort's order for such names, add a name whose code point sits between U+DC80 and U+FFFD, like U+FF21 (Ａ). With é before it, one case separates Python's order from a U+FFFD-replace order and from a UTF-8 byte order.
- The folder sort (dirs[:] = sorted) is the same class as the file sort. Mutate and pin both.
- A mutant `sorted(x for x in y, key=k)` is a SyntaxError. It "kills" every test and proves nothing. Parenthesize the generator, and check that a mutant fails only the expected tests before you count it.
- Check a kill with WORKFLOWS_TESTS_RECORD=1 as well. Then the asserts alone must kill the mutant, not just the recording diff.


### 2026-12-02 — PR #210 Copilot threads fixed at 84ad821 (head b61238d)

- `unshare -r` runs a test as namespace root (uid 0, DAC override on your own files) with no sudo. Use it to probe a "fails as root" claim and to show the skip works.
- A recorder normalization (like StepRecordings.Sorted on stems.N) goes untested until some fixture has more than one line for it to sort. Check that a fixture exercises each normalization, or a mutant that drops it survives.
- Mutant runs must restore fixtures with `git checkout HEAD -- Recorded`, and only after the re-recording is committed. A bare `git checkout -- Recorded` reverted my uncommitted re-record and made a fix-side mutant pass invalid.
- When the branch is checked out in another worktree, use `git worktree add --detach <path> origin/<branch>`, then `git push origin HEAD:refs/heads/<branch>`.

- 2026-12-02 #222 (PR #225, draft, 74a42a5): SanitizeText now sends a code span matching Q38's home-path pattern through CodeHtml. ReleasePost.HomePathPattern is pinned to config-pins.test.sh's home_path_files grep by HomePathPattern_IsThePinsOwn. 17 new tests (8 red first). Killed mutants: no boundary lookahead (4 fail), encode every span (9 fail), pin drift (1 fail). Lessons: SanitizeMarkdown strips a trailing newline, so unit inputs mustn't end in \n. Mutate the runtime Regex, not the const, so the behaviour tests catch it and not just the equality test. pre-push-review can't run as a teammate: no scripts/gate.sh on main, and it needs subagents.

- 2026-12-02 PR #231 (#214, 2bc1f9d): REJECT (decision 04352c7f). A config-pins case that reads only the real index never tests its own logic, because a clean repo passes whatever the logic is. Mutate the glob to match nothing and the filter (drop `grep -x`) and see whether anything fails. Narrow a broad .gitignore rule to `/src/*/` to see whether nested and non-src paths are pinned. In /tmp worktrees `rm` is aliased to gio trash, which fails there, so use `/bin/rm`.
- 2026-12-02 PR #231 (#214) re-review at da73736: APPROVE (decision d171bf90). Zoe's scratch-repo self-tests kill every mutant from 04352c7f. To test git isolation in a test that runs git inside a scratch repo, extract the function and run it alone with GIT_DIR/GIT_INDEX_FILE pointing at a throwaway clone and a hostile GIT_CONFIG_GLOBAL, then compare that clone's index and config. The whole config-pins suite on origin/main already rewrites a foreign index under those variables, so a full-suite probe is too noisy to show anything. A defensive guard whose removal no test catches is an advisory, not a REJECT, unless the issue or a required change asks for it.

- 2026-12-02 PR #233 r2 (after River's REJECT 3d6bc623 at 8af8ac5), head 76b6f49: added "PR description" to RequiredChecksDocsTests (red first) and PROCESS.md (074e010). Added IsolatedGit for Scripts.Tests.Unit (76b6f49): it drops every GIT_* var, then applies Workflows.Tests' GitEnvironment.Isolated (linked into the csproj, not copied) to the process env. It runs in a DisableParallelization collection, because the script runs git in-process via Script.Capture, which inherits the process env. Hostile theory with 6 rows (GLOBAL, HOME, XDG, SYSTEM, PARAMETERS, GIT_DIR): all 6 red against a no-op stub, 5 ran fsmonitor. Lessons:
  - An in-process script's git can only be isolated through the process env, so use a non-parallel collection (same as ReleasePostScratchTests).
  - Once every GIT_* var is dropped and HOME is a temp folder, GIT_CONFIG_GLOBAL=/dev/null is an equivalent mutant. Call it a second guard, not a gap.
  - Put the marker assert first, so the red run shows the side effect and not just a count diff.
  - `squad lockout submit` needs `--author <name>`.

- 2026-12-02 PR #233 r2 threads (head 0040490, origin/main merged at 7eff742):
  - 30FB is fixed in 123f134. RequiredChecksDocsTests now walks up to the nearest "  key:" line. Red came from a synthetic Test Suite job; the mutant was a header above ci.yml's `report:`.
  - 3LVC was already fixed by f2b0af9.
  - 30EW and 30Ev were answered with no change: CI runs these tests only on ubuntu, #2 bans skips, and Script.Which is shared code. I flagged it to the lead as a Windows bug.
  - A new Copilot thread, 4ip1, was right: after the inner isolation scope was disposed, a git call ran fsmonitor under the hostile env, and the marker was checked before that call. Fixed in 0040490; the mutant fails 5 rows.
  - Lessons:
    - Keep every git call inside the isolation scope, and check side-effect markers after the last one.
    - check-pr-description wants the Fix commit cell to be exactly a SHA or `none`, so put reasons in Finding.
    - The pre-push hook rejects a detached HEAD on branch name, so run `git checkout -B <branch>` first.

- 2026-12-02 PR #233 r3 (head 3b81d18): 3 Copilot threads plus River's advisory from 45a3c95f.
  - 469P is fixed in 95e9c34: added a CR row, and stdout must hold no raw \r. The no-%0D mutant passed before and fails after.
  - The advisory is fixed in a466347: the HOME and XDG rows now plant git's default excludes file (<XDG>/git/ignore, <HOME>/.config/git/ignore). Mutant F fails both rows.
  - 4686 is fixed in 3b81d18: the helper now uses Processes.Run, linked into the project. The deadline test was red against the old helper (TimeoutException at 20 s). Gh.cs is #240.
  - 469w is filed as #239.
  - The failed timing test was a flake from before this PR. Lessons:
    - To tell whether my collection caused a CI flake, get the run's TRX artifact (gh run download -n test-results-<id>) and compare start and end times by collection. xUnit v3 runs DisableParallelization collections one after another, after all the parallel ones, so they never overlap.
    - A git config planted under HOME or XDG proves nothing while GIT_CONFIG_GLOBAL=/dev/null is set. Plant the default excludes file, <XDG>/git/ignore, which git reads with no config at all. Keeping only HOME is then an equivalent mutant, because XDG_CONFIG_HOME wins over HOME.
    - Linking Workflows.Tests' RequiredTools into an assembly that isn't marked for Linux and macOS raises CA1416. Suppress it with a type-scoped SuppressMessage, not an assembly-wide SupportedOSPlatform.
    - dotnet format wants a blank line between the System.* using group and the others. Run the PREPUSH_ONLY=30 step before pushing.
    - A `sleep 60` in pgrep may be another session's watcher loop. Compare the before and after PID sets, not just whether any sleep exists.

- 2026-12-02 PR #223 round 5 (successor after River's REJECT 7704345e at 1614ae8), e644a0e + db95ecc, head db95ecc. blankBefore is O(1) via a leading-blank count (1 MB patch 13.4 s → well under 1 s). A moved file's blob over 1 MiB holds before getBlob; a non-base64 blob throws; HTML blocks 3 (`<?`..`?>`) and 5 (CDATA) are HTML to their closer; merge-when-ready has timeout-minutes 15. R6/R7 are pinned. Copilot's 5s-t is fixed: pathReason settles path/mode before any blob read. 19 mutants killed. Lessons:
  - Make a perf test's red unambiguous. My first shape (alternating lines) was only 1064 ms against a 1 s bound. The worst case for a walk-per-query loop puts every item it walks (blank lines) before every query (version lines).
  - Adding a fail-closed cap can regress a path that used to settle without the capped read (a big moved media or excluded file now held as unreadable). Check what the code answers before the capped call.
  - "Mark as HTML" vs "blank" both fail closed in most cases. They differ only when a heading sits inside a block that closes before the real record, so that case is what pins the choice.
  - `squad lockout submit` must run from the team root, not a /tmp worktree ("No lockout record").
  - The pre-push hook refuses a branch behind main, and main can move between your merge and your push. Fetch and merge right before pushing.

- 2026-12-02 PR #223 round 5, kind 4 (2dc5a3b, head 4933b28): `<!` plus a letter is HTML to the first line holding `>`, past blank lines. HTML_OPEN drops `[?!]`. Lessons:
  - Once a dedicated branch handles an opener, the old catch-all alternative for it becomes dead and its mutant survives. Remove the dead alternative and re-point the test, so each rule has one owner.
  - Pin an opener's indentation per branch, not just for the main regex: R7's ` {0,3}` gap recurred in the new kinds 3/4/5 regex (K3 survived until a 3-space case was added).
  - Owner rule Q87 1 for #223's JS classifier: fix only fail-open findings; a fail-closed or polish finding gets a reply naming ADR 0018 H2 and is resolved with no code change.

### 2026-12-02: #250 (PR #254) and the automerge E2BIG hotfix (PR #261, issue #260)

- actions/github-script passes `script:` as INPUT_SCRIPT. Linux caps each "NAME=value" env string at MAX_ARG_STRLEN (131,072 bytes, NUL included), and node fails with E2BIG past it. #223 took pr-automerge.yml's shared script to 153,547 bytes and every job failed open. Guard: `Workflow_NoStepsEnvironmentString_IsPastMaxArgStrlen` checks every step's inputs and env. After the comment trim, headroom is about 3.4 KB.
- pull_request_target runs main's file, so a fix to it can't be proven by its own PR's checks. Prove it locally: start node with the same INPUT_SCRIPT before and after.
- Branch names need an issue number (`hotfix/{issue}-{slug}`). Open the issue before the push, not after the pre-push hook rejects the branch.
- Check a reviewer's claimed limit against the file. Claude Review's "108 > 106" came from a stale comment; the job's limit is 110. The fix was to the comment, not the budget.
- Scripts.Tests.Unit failed once in the pre-push hook, then passed 3524/3524 alone and on the retry. Keep the hook log (`> file`) so a flake's name isn't lost.

- 2026-12-02 PR #262 round 1 (successor after Mal's REJECT at a0d5926): c42e2de adds 4 recorded AnswerBatchesTests (M07 unanswered batch with whole Reads still holds; M11 dedupe keys on body; M03 last result's answer; M25 first malformed reason). Each kills its mutant in both the C# (Mal's /tmp/mal262m) and the Python (my /tmp/simon262y PM*.yml). Head 35f7e6d after merging main twice. Recordings: 69/121 at a0d5926, 73/125 now. Lessons:
  - The zsh/bash `ls` here is aliased with -a, so `ls | wc -l` counts ./ and ../. Count recordings with `git ls-tree <sha> <dir> | wc -l`; that was Mal's 71-vs-69 finding.
  - A sed mutant of a function in claude-review.yml can hit more than one step (answer_in's `reversed(...)` loop appears at 2273 and 2707). Mutate by line number so only the step under test changes.
  - Steps.RunStep runs the Python then the C#, both held to the recording, so one recorded test kills a mutant in either copy. Record with WORKFLOWS_TESTS_RECORD=1 while the yml is unchanged.
  - If the PR branch is checked out in the locked-out author's worktree, `git checkout -B <branch>` fails. Commit on a local `<type>/<issue>-...` branch and push `HEAD:<pr-branch>`; the pre-push hook accepts that.
  - Main moves often (blog commits). Re-run watch-pr after a push, merge what it reports as behind, and keep body SHAs true for the commits they name.

- 2026-12-02 #267 (PR #272, head ff492b7): check-pr-description.sh now applies PR Auto-Merge's Final-row rule. A Final row whose Finding starts with approved (any case, after any * or _) must be `Approved at <SHA>` in the Re-review, or a Finding of exactly `Approved at <SHA>` with an optional ` (decision <id>)`, plus none and n/a. A Final Reviewer that names River must start with River. Tests: 24 red at 68af650, 284/0 at 655f9df and ff492b7. 13 check mutants killed, plus 2 parser-drift mutants killed by grep -F pins of finalApproval's and RIVER_REVIEWER's regexes. Lessons:
  - gawk --posix refuses a function parameter named like a function (fix, rereview); the suite's gawk --posix case catches it.
  - The parser's clean-approval form also requires Fix `none` and Re-review `n/a`, not just the Finding regex, so read the whole condition.
  - When a check can't know the parser's inputs (changed files for River), refuse the form that is always wrong (River named, not first) rather than the condition.
  - `scripts/watch-pr.sh --once` with nothing to report prints nothing and exits 1.

- 2026-12-03 PR #249 round 3 (successor after Mal's F3 and River's F2b REJECTs at 341611b): 4a251a0 (tests red), 35c3a93 (fix), head d9ded10 (main merged). The rule reads the list only outside HTML comments and fences (an open one runs to the end), but counts every label, hidden ones too. Label `(?i)[*_]*required\s+checks[*_]*\s*:` after removing Cf, NFKC, dropping empty tags and decoding entities. Any non-ASCII letter or mark fails. 23 mutants killed. 13 entry probes went from exit 0 to exit 1. Lessons:
  - "Strip, but still count hidden labels" makes over-hiding fail closed. The guard can pass only on one label, and only when that label is visible. Prefer this to a separate "label in a comment" finding, which is redundant on exit code and leaves an equivalent mutant.
  - Find hidden text before decoding entities, or `--&gt;` closes a comment early (M17).
  - A regex anchored at `^- ` already owns indented code blocks. The indented rule and its tab width were equivalent mutants (M7, M8), so I removed them. The same went for a fence's same-character test, which its bare-closer test already covers (M25).
  - Restrict a non-ASCII rule to letters and marks (L*, M*): main brought in a `×` (Sm) the same day. Also cover combining marks, since NFKC composes nothing for q+U+0303.
  - A mutation harness that rewrites a file and restores it at exit: don't edit that file while it runs. Also check its search strings after a refactor: M3 and M5 hit PATTERN COUNT 0 and needed a re-run.
  - `.NET` analyzers: CA1307 wants a StringComparison on IndexOf(char, int), and CA1865 wants a char over a one-character string. Use `text.AsSpan(start).IndexOf('\n')`, which satisfies both.

### 2026-12-02 — PR #272 round 3 (successor to Kaylee), head e0e56a3
- The check now refuses a record line indented 4+ columns, counted the way the parser's indentOf counts them (a tab goes to the next stop of 4). Pinned the parser's line and cell trim() calls and its indentOf refusal in the test suite.
- Learning: never run several mutants in sequence with one shared /tmp/bak while a background job also runs. A cp restore wrote the wrong file over pr-automerge.yml. Give each mutant its own backup, and run `git status` after each batch.
- Learning: a shell-script awk program that sits in single quotes needs '"'"' for every apostrophe, comments included. One raw apostrophe made 351 tests fail.
- Learning: watch-pr.sh --once exits 1 with no output when nothing needs action. The PR number goes last.
- The full suite takes about 2 minutes, so put mutant batches in the background.

- 2026-12-03 #280 (PR #290, head 405e0f7; cleared in pre-push review at 52165ec): two flaky Scripts.Tests.Unit tests fixed at the cause.
  - ETXTBSY: ScriptStartTests now links to checked-in ScriptStart/* fixtures and asserts each exists with the right execute bit (S1).
  - Broken pipe: the redaction Python reads stdin first, and a 1 MiB stdin test pins it (S2).
  - Evidence: a stress test of the real test with 4 fork threads gave 28/3000 at c5d663a and 0/3000 on the fix. Neither the 20-run loop at c5d663a nor the one on the fix showed a target failure. Follow-up for the other write-then-run sites: #283.
  - Lessons:
    - `pgrep -f X` and `pkill -f X` match the very shell whose command line holds X, so an until-wait never ends and pkill kills itself (exit 144). Wait on a PID or use `pgrep -f '[l]oop2.sh'`.
    - A full-suite loop rarely reproduces a race in a microsecond window, so 0/20 at baseline proves nothing. Stress the real test method from a temporary [Fact] with fork threads to get counts for before and after.
    - A symlinked fixture can dangle and still give the expected errno (ENOENT), so assert that the target exists before linking.
    - For a stdin-pipe race, an input bigger than the 64 KB pipe buffer makes an unread stdin fail every time.
    - Put the command and SHA beside every count in a PR body, and say which tree a control ran on when a file was reverted.
    - A wall-clock test (ReleasePostTimingTests) failed in 3 of 40 runs under load. It's a separate flake, not yet filed.

- 2026-12-03, #249 (R2, a88b267): refused `<!-->` and `<!--->` anywhere, raw or decoded, in RequiredChecksRule.RefusedMarkup. I confirmed the probe exited 0 on the guard built at c9a3ef9 before the fix and exits 1 after. Learnings: (1) Each new `Array.FindIndex` refusal needs a line-1 case; `>= 0` to `> 0` survived until I added one. Check this for the other refusals too. (2) A "raw or decoded" check where Decode can't touch the needle (no `&` and no backslash in it) makes removing the raw branch an equivalent mutant. Say so; don't hunt for a killer. (3) `if (false)` mutants hit CS0162, so use a never-true condition such as `x < -1`. (4) Raw `<!-->` in a PR-body table cell hides text on GitHub, so wrap it in backticks. (5) Run check-pr-description.sh from main's copy, with PR_* env vars, not a file argument.
