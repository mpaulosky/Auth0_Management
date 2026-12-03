# River — History

## Core Context

- **Role:** Security Engineer
- **Joined:** 2026-11-29

## 2026-11-29: Baseline security audit before the first push

- **Tools:** gitleaks and trufflehog aren't installed. Secrets were scanned with a custom Python blob scanner over `git rev-list --objects` for every branch. It reports path:line, type and length only.
  - Every credential-shaped hit was a synthetic test vector. These are the redaction parity fixtures under `.github/scripts/parity/post_claude_review/*/env.d/FINDINGS`, LoadTestEnv's `mongodb://u:…@host`, and the secret-handling SKILL.md pattern table.
  - Shape checks (maxrun ≥35, or a short length) told them apart without printing a value. Reuse that approach.
- **Origin was empty** at audit time, despite the brief saying main was pushed. Check `gh api repos/R/commits` before assuming anything is live.
- **Ruleset main-rules** (28320511) already exists on ~DEFAULT_BRANCH, with no bypass actors.
- **Origin settings at audit time:**
  - Secret scanning and push protection are on, and so are Dependabot security updates.
  - Non-provider patterns and validity checks are off.
  - `sha_pinning_required` is false. The fork PR approval policy is first_time_contributors.
  - No secrets are set.
- **zizmor:**
  - The default persona at low is clean on the integrated stack, apart from one obfuscation help.
  - `--persona auditor` adds workflow-level write permissions on pr-automerge and dependabot-auto-merge, and secrets-outside-env.
  - Online mode needs `SSL_CERT_DIR=/etc/ssl/certs`, because the user's environment points at an aspnet dev-cert directory and zizmor crashes.
- **Trust boundaries were intact on the phase 2 tip:**
  - gh-repo runs the base checker with `git show BASE_SHA:...` into mktemp and `python3 -I`.
  - The Claude post job builds `HEAD^1:post_claude_review.cs` in mktemp with the base's global.json.
  - The 7 `<<'PY'` heredocs are quoted and contain no `${{ }}`.
  - The Claude step has Bash, WebFetch and Edit disallowed.
- **Hooks:** PREPUSH_ONLY and PREPUSH_FAST are refused on a real push (verified by running the hook with fake refs). The E2E and pytest opt-outs are allowed by decision. `--no-verify` is inherent, so CI and the ruleset are the real gate.
- **Dependencies:**
  - `dotnet list --vulnerable` is clean on the phase 2 and port tips (run in git-archive copies under /tmp, not the worktrees).
  - pnpm audit found re2js (high, ReDoS) and katex (low). Both are dev-only, via markdownlint-cli2.
- **Branch content:** the integration plan (5700605) names /home/<user> absolute paths. The docs carry a personal outlook.com contact address.

## 2026-11-29: L3 follow-up — does sha_pinning_required accept docker:// digests?

- **The docs don't say.**
  - GitHub's docs source (github/docs data/reusables/actions/actions-use-policy-settings.md) says only that "all actions must be pinned to a full-length commit SHA", and that "Reusable workflows can still be referenced by tag."
  - There is nothing on docker:// references, and nothing in the REST docs either.
  - Rated 🔍. Settle it with a live run.
- **Use the docs source, not web-fetch.** web-fetch subagent reports didn't reach my context in this session, twice. `gh api repos/github/docs/contents/<path>` plus `gh search code --repo github/docs` worked; use that next time.
- **The only exception on the stacked tips:** the single non-40-hex `uses:` is `docker://rhysd/actionlint@sha256:…` at lint-actions.yml:30 (phase 2 and port) and :29 (phase 5 and main).
  - Nested uses in the composite actions are all SHA-pinned: claude-code-action uses oven-sh/setup-bun, codecov uses github-script, zizmor-action uses codeql upload-sarif.
  - The Docker actions' `image:` values are not `uses:` references: EnricoMi's is a tag plus sha256, and dotnet/samples builds from a Dockerfile.

## 2026-11-29: Security review of phase 2 c810929..82b5c9d — APPROVE with advisories

- **Docs fact-checks:** read docs.github.com pages from their source with `gh api repos/github/docs/contents/content/<path>.md`. The docs URL path matches the file path.
  - communities/maintaining-your-safety-on-github/reporting-abuse-or-spam.md exists.
  - Private vulnerability reports are visible to the maintainers and to the reporter, who is added as a collaborator.
- **How config-pins exemptions work:** `unnamed()` builds exact `:!path` pathspecs, so a directory entry exempts everything under it.
  - `still_named()` checks only that an exemption is still needed. Skipping untracked entries never widens what passes.
- **Branch state:** chore/port-script-tests still carries the personal address at its tip, so it must be rebased onto the rewritten phase 2.

## 2026-11-29: Security review of phase 2 82b5c9d..0dcf6b1 — APPROVE

- **Glob characters in exclude pathspecs:** a `:!path` exclude is a glob, `?` matches any one character, and it matches `/` too. I tested this in a scratch repo.
  - `:(exclude,literal)path` excludes only the literal path. Use it whenever an exempt path holds `?`, `*` or `[`.
- **Support form URL:** the contact-form URL in github/docs reporting-abuse-or-spam.md is https://support.github.com/contact/report-abuse?category=report-abuse&report=other&report_type=unspecified

## 2026-11-29: Dependabot #17–#20 review — APPROVE #17, #18, #19; REJECT #20 (close)

- **Checking action pins:** `gh api repos/O/R/git/ref/tags/T`, peeling annotated tags through `git/tags/<sha>`, then `compare/<sha>...HEAD` with behind_by=0 proves the commit is on the default branch, so it's not an impostor commit.
- **Checking pip and npm locks:** compare the requirements hashes with PyPI's `/pypi/<pkg>/<ver>/json` `.urls[].digests.sha256`, and pnpm integrity with registry.npmjs.org `.dist.integrity`. Use a generic User-Agent.
- **Auditing a PR's lockfile:** fetch package.json, pnpm-lock.yaml, pnpm-workspace.yaml and the member package.json files at the PR head into /tmp, then run `pnpm audit --json` there.
- **katex via markdownlint is not_used:** markdownlint imports only micromark-extension-math's `math()` syntax, and katex is used only by `mathHtml()`.
- **github-script v9 breaking changes:** `require('@actions/github')`, and const or let `getOctokit`. v8 is Node 24.
- **Dependabot `ignore` also suppresses security-update PRs** (dependabot-options-reference shows both icons on `ignore`).
- **Origin state now:** origin has content, main is at 60da47c, and allow_auto_merge is true. dependabot-auto-merge has no semver-major gate.

- 2026-11-29: PR #23 (Dependabot major gate) APPROVE. Learnings:
  - fetch-metadata v3.1.0 (25dd0e34) checks the PR author and only commits[0] for author and verified signature, then calls setFailed. Its update-type is maxSemver across the group.
  - calculateUpdateType treats 0.x minor bumps as minor.
  - For a pin check: when the tag ref's object type is `commit`, the tag is lightweight and no peeling is needed.
  - For a pytest file added mid-migration, flag it into #3's port scope; the migration plan's 1,580-row count goes stale.

- 2026-11-29: Dependabot PR #25 (replaces #19, adds zizmor-action 0.9.1) APPROVE. Learnings:
  - When I review a merge gate, I trace every workflow that can merge, not just the one being changed. pr-automerge.yml merges Dependabot PRs with the PAT once Copilot has reviewed them, which bypassed #23's hold on majors. I missed that on #23.
  - zizmor-action pins its zizmor versions through hashed lock files in support/locks. Our `version: 1.30.1` pin keeps the findings stable across action bumps.
  - A Dependabot replacement PR: compare a sorted diff of the `uses:` lines against the old PR, and check that the call-site files haven't changed between the two bases.

- 2026-11-29: PR #26 (CodeQL on every PR) APPROVE. Learnings:
  - The code_scanning ruleset rule blocks while the required tool has no analysis. Check with `code-scanning/analyses?ref=refs/pull/N/merge`: an empty list explains a BLOCKED docs PR.
  - build-mode none analyzes the whole tree, so any PR gets an analysis.
  - require_extra_approval_for_unattributed_changes is for unattributed Copilot PRs only, and has no effect at 0 required approvals.
  - Open PRs need a new pull_request event after a workflow change on main before they pick it up.

- 2026-11-29: Aspire 17 build-time `dnx aspire.cli@<AppHost version> setup` (DnxPinned) is OK under ADR 0014. Learnings:
  - Aspire.Hosting.AppHost.targets takes the CLI version from the AppHost package's own version, so it is tied to the CPM pin.
  - NuGet lock files don't cover dnx tool runs.
  - The repo has a NuGet.config that source-maps everything to nuget.org. I should check a brief's "there's no X" against main before relying on it.
  - Test jobs export TEST_ENV to GITHUB_ENV before the build, so build-time tools run with those values in their environment.
  - For nuget.org metadata, use the registration5-gz-semver2 and catalog endpoints, plus the search API for owners and verified status.

- 2026-11-29: PR #47 (markdownlint-cli2-action in release docs and backfill jobs) APPROVE. Learnings:
  - markdownlint-cli2 0.24.x loads directory config (.markdownlint-cli2.{jsonc,yaml,cjs,mjs}, .markdownlint.*) only from the base dir, from dirs that hold matched non-ignored files, and from their parents (enumerateFiles/enumerateParents). It imports the .cjs/.mjs files and customRules/markdownItPlugins unless noImport is set, and the action never sets it. Root `ignores` become negated globby patterns, so an ignored dir's config is never read.
  - Release post filenames come from ReleasePost.cs Slugify ([a-z0-9-] only), so generated output can't plant a config file.
  - RELEASE_PR_PAT carries workflow scope (release.yml:299). A leak means workflow pushes and from there every secret. Advisory: persist-credentials false plus a token for the push step only.

- 2026-11-30: PR #50 re-review at b0bbd44: APPROVE-pending-the-commit-subjects. Learnings:
  - To prove a revision didn't touch a file set, compare `git diff <merge-base> <old-head> -- <paths>` with `git diff origin/main <new-head> -- <paths>`. Only the index lines should differ, and that holds even after merges of main.
  - `config-pins.test.sh --terms-only <worktree>` greps tracked files in the work tree, so a mutation only needs to be appended. Revert it with git checkout.
  - Check the PR's draft state myself rather than trusting the brief. #50 had been marked ready, so pr-automerge could have merged it before a pending user decision. When that happens, warn the lead right away.
  - Commit subjects reach the release post through pulls/{n}/commits (ReleasePost.cs:58), so a squash merge never cleans them.

- 2026-11-29: PR #56 (scheduled security audit, #9) at 0ddfee0: REJECT. The baseline allowlists two unset secrets, misses the 3 required checks #46 added, and doesn't audit the CodeQL thresholds or environment branch policies. Learnings:
  - The fine-grained PAT permission map is github/docs `src/github-apps/data/fpt-2022-11-28/fine-grained-pat-permissions.json`, as {perm: {title, permissions:[{verb, requestPath, access}]}}. Listing environments and their branch policies needs Actions: read. Environment secrets need Environments: read, and rulesets need Metadata: read. Listing Codespaces secrets needs write.
  - When I review a baseline-diff audit, I diff the baseline against live origin state, not just against my old audit. A baseline entry for something that doesn't exist is a silent allowlist.
  - A rule-presence check isn't enough. The parameters can neuter a rule (code_scanning thresholds set to none, a required check with integration_id removed).
  - An audit whose own token sits behind an environment must also audit that environment's deployment branch policy.
  - A local `--audit` run of the PR's script with my own gh login (GH_TOKEN unset) is read-only and safe, and it shows the real state.

- 2026-11-30: PR #55 security re-check at be13140: APPROVE. Learnings:
  - `git diff <old-head> <new-head> -- .github/workflows` picks up changes merged in from main (#59 here). To show the PR's own workflow diff is unchanged, diff each head against its merge-base and compare the two diffs.
  - zizmor's suppressed count on a whole directory moves with main. Compare it against origin/main's count, not against an earlier single-file run.
  - A new `var=$(perl ...)` without `|| exit 1` turns its check off silently if perl fails. Check whether an earlier step already fails on that same failure.

- 2026-11-29: PR #64 (AI summary email redaction, #57) at b77ef68: REJECT. Learnings:
  - The release post is not the only output. ReadBlogPosts -> PostExcerpt -> PlainText (which strips markup and decodes entities with SafeUnescape) -> docs/index.html. That file is pushed and published, and check-blog-posts.sh doesn't scan it. Any summary or description check has to run on PlainText of the sanitized text too.
  - Probe method: a throwaway theory test in the clone that runs ReleasePost.Run with a fake summary, then applies pin_email's own regex to the post, docs/index.html and the log. 30 payloads finished in under 1s.
  - git grep -P \b follows the locale: under C it differs from .NET for non-ASCII letters, and under C.UTF-8 they agree (git 2.56.1).
  - `rm` here is aliased to gio trash, which fails on /tmp. Use `command rm`.

- 2026-11-29: PR #56 (scheduled security audit, #9) re-review at 05aaae4: APPROVE. The baseline matches origin's main-rules 28320511, R1 to R4 are fixed, and the checks were proven by probes. Learnings:
  - To probe a baseline-diff audit quickly, write a tightened copy of the baseline with `python3 -I` into a temp dir. Run the PR's `--audit` with my own login against that copy, then grep the report for the findings I expect.
  - To check a PR's text with `config-pins --terms-only`, make a `git worktree add --detach` (the PR branch is already checked out in the clone) and write the scratch post into it. `gh pr view` writes a `gh event listen` hint to stderr, so keep stderr out of the scratch file.
  - An environment that isn't in a baseline but has no secrets is only state, so check that a baseline's "add only after review" comment matches what the code enforces.

- 2026-11-29: PR #64 re-check at 1cf4afa: APPROVE (956988d7). Learnings:
  - To check what the rendered post shows, render it with markdown-it from the npx cache (~/.npm/_npx/*/node_modules/markdown-it), strip the tags, decode entities and apply pin_email's regex with the JS i flag. That found reference links, nested-paren destinations and spaced code spans, which PlainText misses.
  - CommonMark's flanking rules keep `L***@***D` and `L_@_D` from becoming emphasis, so they show as written.
  - Shorten can turn an allowed address into a pin_email match ("x@users.norep…") when a paragraph opens with a token of 199 or more characters.
  - To probe the fail-closed paths, write a broken pin file into the run root: an unparsable pattern, two definitions, a double-quoted assignment, bad UTF-8, an empty file, a directory.


- 2026-11-30: #52 PR B plan (Kaylee) APPROVE (0c50b621). Learnings:
  - The claude CLI 2.1.332 has `--safe-mode`, which turns off CLAUDE.md, hooks, plugins, MCP and skills and keeps OAuth. That's a stronger alternative to `--bare` when the auth is an OAuth token. `--restricted` and `--include-hook-events` exist too.
  - Managed settings apply whatever `--setting-sources` says. On a hosted runner that's acceptable, and the structure test should pin runs-on to hosted.
  - The runner parses workflow commands on stderr as well as stdout. When untrusted model text runs through a CLI, redirect both streams to files.
  - upload-artifact with `if-no-files-found: ignore` creates no artifact, so a download by name then fails. I should check hand-offs for the empty case.
  - Mal's #52 amendment exists nowhere in writing. My b84dcb32 record is the only trace of it.

- 2026-11-30: PR #56 at a9ee41d, thread PRRT_kwDOV_wei869WpP-: REJECT (eeb1648d), superseding my 6a105ab7 approval. On a public repo the issue and run summary leak alert details and admin-only inventory. Learnings:
  - When I review anything that writes an issue, a comment or a job summary, I should first check whether the repo is public, then what each line discloses.
  - GitHub docs: any signed-in user can see workflow runs, summaries included, on a public repo. A summary can only be removed by deleting the run. Issue edit history is public too, so a redaction must land before the first post.
  - Anonymous API calls on a public repo can read `rules/branches/<b>`, `environments` (with their policy flags) and `rulesets`, but not bypass_actors. Alerts, keys, hooks and actions/permissions return 401. That separates settings findings that are already public from ones that aren't.
  - A merge-only head is verified when `git merge-tree --write-tree <approved> <main parent>` matches the head's tree.

- 2026-11-30: PR #56 re-review at c2c866c: APPROVE (f8679bc5), superseding eeb1648d. Thread PRRT_kwDOV_wei869WpP- is fixed. Learnings:
  - Wider sentinel probe: a throwaway theory that appends one payload (a backtick, @mention, link, image, \n::error::, U+2028, U+202E, a bare URL) to every string in every fixture response, with a lenient fake that returns a 403 carrying the payload for unknown paths. Then mask the code spans with "`[^`\n]*`" and grep what's left. It covers every API-sourced field in one go.
  - In .NET regex, `$` matches before a final \n. A guard regex on an input has to use `\z`. Probe it with InlineData("o/r\n").
  - `environments/{name}/deployment-branch-policies` returns 200 anonymously on a public repo, so the type:name policies are already public.
  - A heredoc with   written in it reached the C# file as the literal character, and C# treats that as a newline in a string ("Newline in constant"). Build the character with (char)0x2028.

- 2026-11-30: PR #64 re-review at 89a31f9: REJECT (9af6debe), superseding 2514e71b. Thread PRRT_kwDOV_wei869WGqP: REJECT, keep it open. Learnings:
  - `(?i)[a-z]` isn't ASCII-only. .NET IgnoreCase folds U+212A (Kelvin sign) but not U+017F (long s), PCRE2 in UTF mode (git grep -P under a UTF-8 locale) folds both, and C folds neither. These are the only two code points whose simple case fold is an ASCII letter. To make an email pin agree across engines, drop (?i) and spell [A-Za-z].
  - Agreement probe: write a corpus with one candidate per line from a theory test, along with .NET's matching line numbers. Then diff those against `git grep --no-index -n -P` run under C, C.UTF-8 and en_US.UTF-8. It finished in seconds and found what the 4000-case fuzz missed, because that fuzz only checked with .NET.
  - Sanity-check `config-pins.test.sh --terms-only` with a planted file under two locales. That proves the real script shows the split.

- 2026-11-30: PR #55 re-check at 1bd904c: REJECT, superseding 991dc922. Relink can write a bare scheme link past SanitizeMarkdown when a docs/blogs entry's name starts with "x:", IsImage is O(n²) on commit subjects with no length bound, and check-blog-posts.sh prints targets unmasked. Learnings:
  - A link rewriter that runs after a sanitizer has to re-check its output for schemes. GetRelativePath can turn a path into "javascript:...". Probe it by creating the file in the probe repo.
  - When a PR claims its input is bounded ("about 65k"), check every source that feeds the function. RepoLinks covers the Commits section, and commit subjects have no limit. Time it through RenderCommits at 65k, 130k and 260k to show it's quadratic.
  - `git stash -u` in a throwaway clone also stashes the probe file, so run the probes before stashing.

- 2026-11-30: PR #64 re-check at 6a7cddb: APPROVE, superseding 9af6debe. Thread PRRT_kwDOV_wei869WGqP is fixed. Learnings:
  - A full code-point scan is cheap. Write U+0080 to U+10FFFF one per line (skip the surrogates) and run `git grep --no-index -cIP '^(?:CLASS)$'` for each of the pattern's classes, in each locale. Add (?i)[a-z] as a positive control: it should give 2 hits under UTF-8 and 0 under C. 20 templates per code point (22M lines) still finish in minutes.
  - Use the old pattern on the same fuzz corpus as the control for an agreement fix. Main's (?i) pattern gave 1610 hits under C and 1678 under C.UTF-8, and the fix gives 1610 everywhere.
  - Write (char)0x2028 for the line separators. The Write tool turns "\uXXXX" escapes in C# source into literal characters, and literal U+2028/U+2029 break the build.
  - Pre-existing in pin_email: soft hyphens or ZWSP inside an address hide it from every engine, and evil.com is allowlisted.

- 2026-11-30: PR #56 re-check at 24c337b: APPROVE (01fdbc05), superseding ebe74fd6. Thread PRRT_kwDOV_wei869Xrjd (`Open alert #N` cross-referenced this repo's issues) is fixed. Learnings:
  - Cross-reference probe: in the full Track body, mask the code spans, then grep for #digit, GH-digit, owner/repo#N, @word, hex SHAs with at least one letter, and /issues/, /pull/ and /commit/ URLs. Run the old code as the positive control.
  - xUnit's Assert.DoesNotContain(string, string) is culture-sensitive, so an ignorable character like U+202E is "found" at position 0 of any string. Use Contains(..., StringComparison.Ordinal) instead.
  - `rm` here is aliased to gio trash, which fails under /tmp. Use /bin/rm.

- 2026-11-30: Checked the first security-audit run (46366079862) and #76 against my live audit. Every finding was correct, nothing was missed against the baseline, and nothing leaked. Learnings:
  - The audit reads only open alerts, so a dismissed alert disappears without a finding. When I compare, list all alerts, not just the open ones.
  - Copying a secret into an environment protects nothing while the repository-level copy still exists and no job names the environment. Check both lists.
  - #9 was closed automatically when #56 merged, before its first run. Check an issue's state before drafting a closing comment.

- 2026-11-30: PR #81 (#52 PR A) at 0bb2b37: APPROVE. It had no threads. Learnings:
  - download-artifact v8.0.2 unzips through unzip-stream. That rewrites `..` segments to `.` and writes only files and folders (no links), and a non-zip download uses basename(). So I check the artifact folder for stray entries, not for an escape out of it.
  - Probe a shell check step by extracting its `run:` with python3 -I and yaml, then running it against many folder layouts. Use /bin/rm between cases: the aliased rm silently left the previous case in place and gave false "copied" results.
  - An environment secret takes precedence over a repo secret of the same name. So once every reader names an environment, the repo-level copy is dead and can be deleted. Waiting longer only leaves it readable from any branch.
  - When repo-level secrets are deleted, the audit baseline must drop them too, or a re-added copy raises no finding.
  - Evidence that a branch policy admits PR runs: the deployments API shows the environment deployment from the PR's own run.

- 2026-11-30: PR #82 (#71 baseline for ci, release and review) at bb8fc51: APPROVE. It had no threads. Learnings:
  - The audit's environment policy check is an exact set comparison in both directions. So a baseline pattern broader than origin's can't pass silently: the run reports origin as missing it. A baseline mutant (release + branch:*) failed 77 tests.
  - Anonymously, `environments/{e}/secrets` returns 401 while the environments and their branch policies return 200. Only the env-to-secret mapping is new information in a public baseline, and the workflows' `environment:` plus `secrets.X` reveal it anyway.
  - Before predicting "the next run is clean", re-read every audited setting live, not just the ones the PR touches.

- 2026-11-30: PR #82 at cc89ebf, threads YyVu and YyV0: APPROVE replying with a comment (4b368d08). Learnings:
  - Don't let the audit raise a temporary finding for a state the owner accepts and an issue tracks. It keeps the findings issue open and trains the owner to ignore it. Use a baseline comment that names the tracking issue instead.
  - When a reviewer asks for my "recorded review", the environments plan review is in decisions.md under "2026-11-30T01-29-18: #52 environments plan (Zoe, revised)", approved part 3. That heading has no short ID, so cite the timestamp.
  - In TEST_ENV, the fixtures' `??=` lets real Auth0 credentials replace the placeholders, so the secret's privilege is unknown to me. I shouldn't call a secret low-privilege unless I know what's in it; ask the owner instead.
  - A required reviewer on an environment doesn't stop an agent session that pushes as the owner. That token can approve the pending deployment through the API.

- 2026-11-30: #81 re-review at ac9556c (Wash's revision): APPROVE, replacing 78968b2f. Learnings:
  - To show a revision left the workflows alone, diff the old head's patch (from its merge base) against the new head's `origin/main...HEAD` patch. If they're identical, any later main merges added nothing.
  - YamlDotNet's YamlStream resolves aliases, so a `*anchor` reuse is seen in the job that reuses it. My throwaway theory in a partial class of the test (deleted afterwards) proved it in one filtered run.

- 2026-11-30: I was wrong on #81 thread Zfv3. Mal's probe (edbfb876, run 46434077524) showed that a merged PR's pull_request closed run is checked against the environment as refs/pull/N/merge, even though the docs say GITHUB_REF is then the base branch. Learnings:
  - GITHUB_REF and the ref the deployment-branch check uses can differ. Don't infer one from the other.
  - When the docs conflict and the result decides a design, ask for a cheap probe before the merge rather than accepting "the first real run is the test". Failing closed kept it safe, but the probe settled it with no outage.
  - When my web budget runs out mid-check, say the evidence is incomplete and lean toward a probe, not toward the reading I prefer.

- 2026-11-30, #55 at ef953d5 (Relink root-first guard): APPROVE (c5f5727f), carrying 2133a505 forward. Learning: an existence probe (File/Path.Exists) on a PR-supplied path is safe when it sits behind the earlier rejects (\ < > NUL, scheme, "//", leading "/"). Those rejects make the path relative and NUL-free, so Path.Combine can't jump to an absolute path and GetFullPath can't throw. The probe's result only picks a branch, and the later fromRoot "../" check still bounds the output to the repo. The only side channel is whether a folder exists next to the checkout on a hosted runner, which is public image layout: Info, not a finding. When a re-check adds a branch condition, check that the guards before it still dominate the new call.

- 2026-11-30, #55 thread ov_- (check-blog-posts.sh link scan fails open through `< <()`): Low and non-blocking (cc7cae11). Learnings:
  - Rate a fail-open by what the gate actually controls. This scan skips scheme links, so the worst outcome is a broken link, not an unsafe one.
  - When asking whether PR text can force a regex-engine error, run the real patterns at about 30 times the PR-body cap rather than reasoning about them.
  - Check grep's binary-file suppression too: it exits 0 and hides the output, so a "grep > 1" check wouldn't catch it.
  - In this shell, a bare `grep` goes to ugrep unless the flags include z or Z. Use `command grep` to be sure you're testing GNU grep.

- 2026-11-30, #55 at dca43d0, local Opus review S1-S3, C2 and C3 (a19f888b): none blocks, and the APPROVE carries. Learnings:
  - Git stores no read bits, so an "unreadable file" fail-open isn't reachable from PR content.
  - A newline-split file list lets a crafted filename name any runner path for the scan to read. Before rating it, check what the scan prints (masked or not) and the job's token and checkout (`persist-credentials`, permissions).

- 2026-11-30 #97 local review round 2: In bash, `readonly VAR` and `readonly -f fn` pin a value and a function in every mode. A later printf -v, read, VAR[0]=, unset, `local VAR`, or a function redefinition errors and leaves it unchanged (no set -e needed), and readonly on a nameref makes its target readonly. It doesn't stop tampering *before* the assignment (readonly or declare -l set earlier), so a value check still has to run after it. A guard placed inside the function it guards is self-defeating, because the redefinition drops it. Before changing pin_email's shape, check ReleasePost's `^pin_email\(\) \{ unmatched "\$` and `^NAME='...'$` parsers. When a locale test leg runs code that sets `local LC_ALL=C` itself, it's circular: delete it rather than install the locale in CI.

- 2026-11-30, #97 at 9aefd59 (final security review): APPROVE (c3f7de58). The round-2 readonly fix landed as specified, and the #55 merge keeps calling config-pins --terms-only the same way, now failing closed. Learnings:
  - A mutant's planted value can match the planted input by accident. I used `printf -v VAR %s x` against an address with an x in it, so the run failed for the wrong reason. Use a value that can't match (QQQnomatchQQQ) and check the unprotected run first: it must pass 25/0.
  - /tmp/river97r2 isn't a git clone. Its repo/ subfolder is the clone, with Simon's worktree as its origin. Add a detached `git worktree` from it for each new head, so the planted test commit stays untouched.
  - To show a merge from main left the PR alone, diff `main...HEAD` against the patch I reviewed last time. Then grep the merged callers for the exact command line (`config-pins.test.sh --terms-only "$scratch"`), not just the file name.

- 2026-11-30, #104 local review round 1, C1/S1: an env-var recursion guard (CONFIG_PINS_SCRATCH_RUN) is inherited by every run, so an exported value silently skips the check, in CI too. Reproduced: 256 passed against 257, exit 0. Ruled Low but fix before merge, with a private --scratch-run argument parsed in the same if/elif as --terms-only. Learnings:
  - A recursion guard should be a command-line argument, which only the explicit caller can pass, not environment that any parent can leak.
  - Test it by running with the old variable pre-set and CI=true, and assert the guarded result line is still printed.
  - `cd ""` differs by bash version: 5.2+ errors ("null directory"), so `WORK="$(cd "$(mktemp -d)" && pwd -P)"` gives an empty WORK and "$WORK/bin" becomes /bin. Older bash (macOS 3.2) stays in cwd, so the EXIT trap rm -rf's the caller's directory. My interactive shell's cd wrapper sends "" to HOME, so verify under `env -i bash --norc --noprofile`, not the user's shell.

- 2026-11-30 PR #104 local round 2 (decision b35b0988): Mal's no-self-run design satisfies my round-1 ruling 4a33d4df, because no variable gates scratch_failures and only --terms-only skips it. For S1 I ruled to move the CONFIG_PINS_SCRATCH_RUN name pin into term_pins (terms-only 25 to 26, full suite stays 261). Learning: every "no tracked file names X" pin belongs in term_pins. A name pin outside it is skipped by check-blog-posts.sh and check-pr-description.sh, so a post can pass them and then fail the full suite later. Shown in /tmp/river104s. Rule on the goal of a past ruling, not the mechanism it suggested. Scratch learning: rm -rf on an existing /tmp dir can fail here (gio trash), and a && chain then runs in the primary checkout. Use set -e, a fresh dir name, and test ! -e first.

- 2026-11-30, #81 at 91096d6 (re-review of the local-review fixes C1/C2/D7): APPROVE (f5335ea1). 15 workflow mutants killed. The test's distinct-expression body check is sound because its regex is non-greedy. Learnings:
  - A mutant runner needs a control. My first run "killed" the identity mutant: `dotnet test` run outside the source root misses global.json (the MTP runner) and fails on an MSBuild switch. Run it with cwd set to the source root, and treat a surviving identity mutant as the sign the runner works.
  - An `env: INPUT_<NAME>` on an action step can't bring back an input the test forbids. actions/runner merges every input declared in action.yml (with its default, or an empty one) and AddInputsToEnvironment writes INPUT_* over the step env. Check that the action declares the input before you call such a mutant equivalent.
  - To read secret placement, list each job's secrets and environment by scanning the YAML, then compare with the live environment secrets and branch policies from gh api (names only). That's a quick cross-check against EnvironmentSecretsTests.
  - git archive into /tmp is a clean read-only copy for build and mutant runs. Nothing gets written to the author's worktree or its .git.

- 2026-11-30, #104 at 56ed8f4 (final security review): APPROVE. The name pin moved into term_pins (terms-only 26, full 261). A post naming the variable fails --terms-only (25/1). No variable or argument skips scratch_failures, and a mutant group fails the suite and prints its output. Learnings:
  - To check that a "nothing skips it" claim holds, list every uppercase variable the script reads (grep `\$\{?[A-Z_]`) and confirm each is assigned in the script or only sits inside a literal string. Then run with the old variable, CI=true, the script's own state names (TERMS_ONLY, PASSED) and unknown arguments set, and count the guarded result lines.
  - Diagnostic output printed only on failure is an injection risk only if untrusted text reaches it. Here --terms-only, the one path that reads posts and PR bodies, exits before it.
  - A clone of the worktree has a stale origin/main, so diff --stat against main must run in the real worktree. A wrapped rm can fail on /tmp files, so I'll write every temp file under the agreed scratch dir, even one-off compare files.

- 2026-11-30, #106 at a15ab37 (final security review): APPROVE. SCRATCH_DIRS_NESTED with any non-empty value only fails (exit 3). Nothing else in the environment and no argument skips the checks, the rm -rf targets come only from mktemp, the ::error:: lines are constant, and no workflow changed. Learnings:
  - A stub generated with printf '...echo "%s"...' "$WORK" is a code template. If a path holding $(...) reaches it through TMPDIR, the command runs (reproduced). Rate it by who controls that input. Here only the environment does, and the environment can already run code through BASH_ENV, PATH or BASH_FUNC_*, so it's Info. The cheap fix is a stub that works its path out from "$0".
  - SHELLOPTS=noexec (and BASH_ENV) make any bash suite, and the runner too, exit 0 with no output. That's repo-wide and already true on main, and no code inside the script can close it. When a brief says "no environment variable can make it skip", separate the generic shell hijacks from the script's own variables, and say which one I'm ruling on.
  - docker run --rm --network none -v copy:/w:ro ubuntu:24.04 is a quick way to get bash 5.2 for a re-check, and it can't write to the copy.

- 2026-11-30, #108 at d677c70 (net11.0 retarget, final security review): APPROVE. Learnings:
  - A package with no group for the target framework (Auth0 1.12.0 has net10.0 at most) gets its dependencies from the nearest group. Transitive pinning is what lifts OpenIdConnect 10.0.15 to 11.0.0, so check src/UI's project.assets.json, not just the test project that references it directly.
  - Restored nupkgs sit in ~/.nuget/packages/<id>/<ver>/ with the files beside them. `dotnet nuget verify --all <nupkg>` shows the Microsoft author signature and the nuget.org repository signature.
  - When tests move to a replacement API (IStartupValidator to IAsyncStartupValidator), check with a small file-based app that the host calls the same implementation. On .NET 11, StartupValidator implements both interfaces and Host.StartAsync calls ValidateAsync.
  - For a framework retarget, match the official breaking-change lists (aspnet/core/breaking-changes/NN/overview and dotnet/core/compatibility/NN) against the app's auth, config and telemetry paths. Then run the integration tests that cover each match, rather than reasoning from memory.

- 2026-11-30, #106 at 48d8e08 (re-review after Mal's N3 and Zoe's depth bound): REJECT. `$((${VAR:-0} + 1))` on an inherited variable runs code: VAR='BASH_VERSINFO[$(cmd)]' runs cmd on bash 5.2 and 5.3. No value skips the checks with exit 0. I1 (TMPDIR in the stub) is closed, NESTED only fails, and rm -rf targets only mktemp output. Learnings:
  - Bash arithmetic on an environment value is a code-execution sink, through array subscripts that hold $(...). `$((VAR+1))`, `((VAR<=2))` and `[[ VAR -le 2 ]]` all evaluate it. Check the value against the literal string first (case 0|1|2, or `[[ $v =~ ^[0-9]$ ]]`) and only then use it in arithmetic.
  - A probe of `a[$(cmd)]` under set -u can show a false "safe": the unset name `a` errors before bash evaluates the subscript. Probe with a name that's set (BASH_VERSINFO, PATH, a variable the script assigned earlier).
  - A failed arithmetic assignment leaves the raw value in the variable, and the next (( )) evaluates it again. Don't echo raw inherited values into ::error:: lines.
  - My shell's rm goes to gio trash, which fails on /tmp. Use `command rm` in probe loops.

- 2026-11-30, P97-W1 post-merge ruling (b57ea343): Low. Mal's pins_intact closes only his own plants. Eight more in-file one-liners keep the email pin green: FAILED=0, trap 'exit 0' EXIT, term_pins redefinition, PATH or hash -p git, export GIT_DIR, an extdebug DEBUG trap, and a readonly definition planted BEFORE the original. Ruled: keep readonly -f and the honest comment, drop the "ran as reviewed" claim, and make CODEOWNERS plus required review the control. Learnings:
  - readonly -f protects only against later lines. A plant that defines and locks the function first wins, because without set -e the original definition just errors and the script carries on.
  - `type -t git == file` doesn't catch PATH or `hash -p` shadowing. GIT_DIR/GIT_* exports redirect `git -C` without touching ROOT.
  - When a check's exit status gates the callers, the EXIT trap and the counter variables are the cheapest bypass. Probe them first, before any clever one.

- 2026-11-30, #119 F2 ruling (CodeMetricsTests runs workflow run: text in a temp folder): clearing the environment is required but not enough, and also needs bash -u. Probe /tmp/river-119/probe.sh: with RUNNER_TEMP unset, `"$RUNNER_TEMP/"*` globs `/` (it would be rm -rf /* as the dev user); -u fails it closed. A child with a cleared environment still reads the parent's secrets from /proc/$PPID/environ, so Clear() is fidelity, not a secret boundary. Running the text on the CI test host is acceptable (no new capability: the same PR can edit the tests). An allowlist is rejected, a sandbox is advisory, and the secret boundary belongs in #118's opt-in. Learnings:
  - When you clear the environment for a child shell, also turn on nounset. Clearing creates unset variables, and an empty variable in front of `/` or `/*` turns a path into the root.
  - Never write the revert test for that as rm on the variable: use echo, so reverting the fix is harmless.
  - A cleared environment never hides the parent's environment from a child with the same uid (/proc/PPID/environ).

- 2026-11-30, #119 at 6ccd4e3 (final security review): APPROVE. My ruling 16f26bde (Clear, -u, honest "not a boundary" wording) is honoured. Control 28/28; dropping -u and dropping Clear() each fail one test; my own mutant (a real workflow step writing $GITHUB_PATH) fails the main test. Learnings:
  - git archive gives no .git, so tests that call git ls-files need a scratch clone (git clone --no-hardlinks of the worktree, then checkout the SHA). The clone is still read-only to the author.
  - For a reviewed revert-test list, add one mutant on the path the author didn't plant (GITHUB_PATH where they tested GITHUB_ENV). It's cheap and shows the rule is general, not fitted to one test.
  - A "Done when" item that only a post-merge run can show (dispatch from main) is not a known gap if the PR lists it under After merge.

- 2026-11-30, #127 at 8535204 (Copilot fix, UsesTestEnv operands with a property reference): REJECT (ba4256e5). The $( case is closed and the mutants reproduce (control 55/55, M1 4 fail, M2 1, M3 2). It's still open for %XX escapes and @()/%() references: discovery gives the excluded project TEST_ENV with no warning. Learnings:
  - MSBuild unescapes %XX in condition literals and in property-function arguments, so 'Excl%75ded' equals "Excluded". A reader that takes the literal text must treat '%' as unevaluable, the same as '$'.
  - @(Item) and %(Meta) in a property condition are MSBuild errors (MSB4099, MSB4191). A literal reader turns them into "holds" for !=. When the fix closes one character class, check the whole set of MSBuild expansion sigils ($ @ %).
  - To ground truth an MSBuild condition, use a bare `<Project>` with no Sdk, a Message target and `dotnet msbuild -t:P`. It runs in seconds and needs no restore.
  - When a wrapper file `#:include`s the library, its "parity" is the same code. Check that once and spend the time on the operand forms.

- 2026-11-30, #132 at 5787c68 (Simon's fix for ba4256e5): REJECT, Low (26ee091f). The '$', '@' and '%' requirement is met, IsTestProject is unchanged and nothing else slipped in. Control 65/65 and 67/67; M1 and M5 reproduce. It's still open for invisible characters: MSBuild's StartsWith and EndsWith are culture-sensitive (ICU ignores U+00AD, U+200B, U+200D and U+FEFF) and discovery's are Ordinal, so `!StartsWith('Excl&#xAD;uded')` hands TEST_ENV to Excluded.Tests with no warning. Learnings:
  - MSBuild string property functions call the .NET overload with no comparison argument. StartsWith and EndsWith are culture-sensitive, Contains is ordinal. A literal reader has to fail closed on non-ASCII text, not just on expansion sigils.
  - To compare culture and Ordinal over a character range, a 10-line file-based app (`dotnet run x.cs`) works. Put it in a folder with no .proj, or dotnet run asks which project to use.
  - Run the xunit v3 test exe directly with `-class '*Name'`. `dotnet run -- --filter-class` fails with "unknown option".
  - For a case-folding mismatch, work out which project it fails open toward before rating it. If it only opts in the project the author named, it's Info.

- 2026-11-30, #132 at 3541353 (Kaylee's fix for 26ee091f): APPROVE (50deafa0). Non-printable-ASCII operand or name, culture-ambiguous StartsWith/EndsWith, number/boolean operands all turn UsesTestEnv off with a warning; invariant-globalization mode fails closed. IsTestProject unchanged; UI.Tests.E2E and UI.Tests.Integration still opt in. Control 93/93; MA (Literal without the ASCII check) 4 fail, MB (no cultures -> false) 1 fail. Learnings:
  - When a check asks "does any culture disagree with Ordinal" but leaves out the invariant culture, probe the invariant one on its own: with ICU it agrees with Ordinal over all printable ASCII up to 2 by 2 characters (906 named cultures, 4 s in a file-based app). So leaving it out is no gap.
  - A rule that is broader than MSBuild (trimming, extra number forms) is fine when its only effect is to turn the opt-in off. Check which way it fails, not whether it matches MSBuild exactly.
  - The run log isn't available from gh run view --log until the whole run finishes. To check the matrix, run discovery on a scratch clone of the head instead.

- 2026-11-30, #122 at 25bcfe5 (Zoe, closes #100, Claude review cap and clean-review label removal): APPROVE (a14dc952). `capped` only takes the label off and stops the call-in, and it releases no merge hold. The clean rule only removes the label. An unreadable state leaves capped and exhausted false. There is no new expression or shell sink. actionlint and zizmor are clean. Control 428/428; mutants "callInClaude ignores capped" (5 fail) and "no !loop.unreadable guard" (1 fail) reproduce. Advisory, pre-existing: review identity is github-actions[bot] plus a body marker, so a same-repo PR's own workflow could forge one. Learnings:
  - When a PR adds a second trigger to a restart walk (a cap hit next to the dirty-run hit), check which way an earlier anchor moves the generation. Here a restart only drops rounds, so `exhausted` (the one state that loosens merging) can't grow except under the new loop's own rules.
  - For label-only rules (removing a paid-review label), first ask whether any merge decision reads the label. If none does, forging the input only costs a review, so it's fail-closed.

- 2026-11-30, #132 at f36b6cb (Kaylee's opt-out fix for Copilot's finding at 3541353): REJECT, Low (c4a2f671). Every Condition ordering fails closed: inexact then exact, exact then inexact, inherited against local, and an imported parent. Parity 51-63 changed only the warning text. IsTestProject is unchanged. Control 102/102; M1 fails 6 and M2 fails 1. Still open: a UsesTestEnv opt-out whose value is empty or $(X) is skipped, because the text filter takes only true/false. MSBuild evaluates it to "", so an inherited true gives TEST_ENV with no warning. Learnings:
  - When a fix closes "an opt-out discovery can't read" for Conditions, check the value side too. Empty text and property references are opt-outs MSBuild applies, and a true/false text filter drops them without a word.
  - A quick ordering matrix: write tiny trees under /tmp, run `dotnet run --no-build --file <script> -- --output out` from each, and grep uses_test_env. Each case takes seconds once the script is built.

- 2026-11-30, #132 at ea31c40 (Wash's value-rule fix for c4a2f671): REJECT, Low (ba324a3b). Values that aren't exactly true or false now fail closed and warn. IsTestProject is unchanged and only E2E and Integration opt in. Control 115/115; MX (unknown value reads as false) fails 8 and MY (the old silent skip) fails 9. Still open: discovery reads only the top-level PropertyGroups, so an opt-out in Choose/When, a non-parent Import, Directory.Build.targets or a child-element value fails open (MSBuild false, discovery true, no warning). Recommended a whitelist: honour only one unconditioned top-level true in the project's own csproj, and treat any other mention of UsesTestEnv as false. Learnings:
  - When each round closes one form of "the reader misreads MSBuild", stop listing forms and probe the structure: Choose, Import, .targets and mixed content. A whitelist of the one accepted shape ends the class. A blacklist of Conditions doesn't.
  - XElement text before the first child isn't MSBuild's value. MSBuild uses InnerText when the element holds only text and comments, and InnerXml otherwise.

- 2026-11-30, #122 at 3db0c35 (Zoe's fix for Copilot's two findings at 25bcfe5): APPROVE (0c7dcf94). A re-add counts as a restart only when a writer makes it (event actor, bots rejected, permission API; an unreadable permission or event list sets unreadable and holds the merge). The Auto-Merge exclusion is decided from the history's shape, not the login. Zoe's open point (a merge on the old clean review of the head after a re-add) meets f053cc75 and isn't in #100's scope. Control 435/435; M2 fails 1, M3 fails 2. actionlint and zizmor are clean. Learnings:
  - When an exclusion is decided from the history's shape rather than an identity (here "the next review is of the same commit"), ask who can forge that shape. If only someone who could take the privileged action directly can forge it (a push to a same-repo branch means write access), forging it isn't an escalation.
  - On a cap or restart change, check which way a suppressed restart fails. Keeping old paid reviews counted only brings the cap sooner. A clean round before the add means a missed restart can't add to the dirty streak.

- 2026-11-30, #122 at 8babe14 (Zoe's fix for Copilot's stale-dirty finding): APPROVE (24dc76c7). A generation is now built from its own reviews: the rounds and their order are the same, and only dirty flags can go from dirty to clean, so `exhausted` can only shrink. The restart, unreadable and paid paths are unchanged. Control 438/438; m1 fails 1; my mutant (oldRounds without its lower bound) survives, but it only over-documents (Info). Learnings:
  - When a fix changes how rounds are grouped, first check whether the set and order of rounds change or only their flags. If only the flags change, and only in one direction, the proof is short: follow the flag to the one state that loosens merging.
  - When a mutant survives, find which consumer reads the field before rating it. Here oldRounds feeds only documentation, which can hold but never merge.

- 2026-11-30, #142 at faba213 (Zoe, closes #125, an exhausted loop holds a head no review covers): APPROVE (d4ecc3f4). The only merge call comes after both !reviewedHead branches, and each returns. The cap and restart paths don't reach the merge without reviewedHead. A quota note never counts as cover. askCopilotOnce is unchanged. actionlint and zizmor are clean. Control 445/445; mutant "revert to the old bug" fails 41 and "quota notes count as reviews" fails 45. Pre-existing advisory: a same-repo workflow could forge a marked Claude review and the ask record. Learnings:
  - For a "never merge X" fix, list every merge call site first (here one, sha-pinned), then check that each path to it passes the guard. Proving that reaches further than following each state.
  - When the hold's comment goes out early, check whether a later review re-documents it. A review of a merge commit adds no round, so `documented` stays true and the stale "held" text becomes the record of a merge (Info, documentation only).

- 2026-11-30, #145 part 1 at 4ff3db8 (Simon, readonly -f on result/unmatched, closes #123): REJECT, Low. Comment says a later definition "fails loudly", but a planted result() after the readonly line prints "readonly function" to stderr, is refused, and the run still exits 0 with 277 passed, 0 failed (no set -e). trap 'exit 0' EXIT residual confirmed (exit 0 with 1 failed). No new way to pass the pin; fixtures are placeholders. Learnings:
  - When a comment says a guard "fails loudly", run the blocked line and check the exit code and the pass/fail counts, not only stderr. In a script without set -e a refused definition is a message, not a failure.
  - PR #145 ed87143: after a REJECT on wording, re-verify with the same plant plus a real violation: the refusal printed "readonly function", exit 0, and the original pin still caught a planted email.

- 2026-11-30, #132 at ca6e753 (Simon's option-b rule, d1607253): REJECT, Low (cb7b93e7). The targets and Choose forms are closed, and malformed XML exits 1.
  Still open: Directory.Build.rsp (-p:UsesTestEnv=false) and a tracked obj/<proj>.csproj.*.targets both give MSBuild false and discovery true, with no warning.
  The header's list claims to be exhaustive and omits the body's "not read" line. Learnings:
  - A whitelist of a file's contents isn't the whole surface. MSBuild also reads files nobody imports by name: Directory.Build.rsp (global -p wins over the csproj)
    and obj/$(MSBuildProjectFile).*.targets (imported after the body). The *.props variant is imported before the body, so it doesn't override.
  - `dotnet msbuild <csproj> -getProperty:X` needs no restore and gives MSBuild's value in seconds. Use it as the oracle beside each discovery plant.
  - This shell aliases rm to gio trash, which fails under /tmp. Use /bin/rm in scratch scripts, or the output files keep appending.

- 2026-11-30, #132 at 845a374 (Zoe, rsp and obj/ rules): REJECT, Low. Directory.Build.rsp and obj/ text-naming plants are now caught. Open: "import outside NuGetPackageRoot" is checked on literal text only.
  - A csproj that redefines NuGetPackageRoot, or an Import of $(NuGetPackageRoot)$(X) with X=../.., makes discovery true while MSBuild says false (A and C in /tmp/river-132g).
  - When a rule trusts a path prefix that is a property, ask who can set that property. A literal check of $(Prop) text isn't the value MSBuild resolves.

- 2026-11-30, #132 at 943dbb7 (Zoe, obj/ rules removed, Sdk allow-list on every file read): APPROVE. Mal's Sdk repro, an Sdk attribute in .csproj.user and an Sdk element in Directory.Build.targets, and a multi-SDK
  attribute in Directory.Packages.props and in an imported file all give false with a warning; MSBuild errors on each (SDK not found). Allowed Sdk gives true. rsp still false. Header and body name obj/ as unread.
  - A shared check function called from each reader (SdkProblems) closes "checked in one file only" for good. Plant each reader once to confirm. CI was still pending at review time.
- 2026-11-30 #132 7d92a79: re-review APPROVE; plant Imports (plain-path nested, Sdk, obj, bin transitive, outside repo, malformed, symlink) on a scratch clone; all warn and count false.

- 2026-12-01, #159 at b7da46a (Zoe, PAT out of the pull_request_target job, #83): REJECT, Low (5e14d222). The split holds: P1, P2, P3, P5, P6 and P7 each fail.
  Open: ExcludesPullRequestTarget counts parens inside '...' literals, so `guard && (x != '(') || (y != ')')` passes the generic test. Learnings:
  - A text guard that balances parentheses must skip string literals first. Plant `('(') || (')')` against any "top-level &&" checker.
  - To check a YAML alias, load it with PyYAML (`a is b`), then plant `${{ github.event.pull_request.title }}` in the anchor.
    actionlint reports it once and zizmor once per job.
  - `gh api repos/{o}/{r}/actions/secrets` shows names only. A repository-level copy beside the environment's means the move is only in code until it's deleted.

- PR #159 re-review at 685bece: APPROVE. Planted quoted-paren guard on dependabot-auto-merge in a scratch clone now fails PullRequestTargetJobs test; CI all green.

- 2026-12-01, #143 at ed23993 (Zoe, code-metrics sandbox, closes #96): REJECT, Medium (3ebd28ec). The flags, digest, copy check and cache gate hold.
  Plants (docker.sock, --env GITHUB_TOKEN, --env-file) each fail 1 of 57. Open: the workspace is mounted read-write with .git, and Post Checkout runs git on the host.
  - A sandboxed container with a writable .git isn't sandboxed: actions/checkout's post step always runs `git submodule foreach --recursive`. That fires a
    planted core.fsmonitor with process.env, runtime token included. Plain `git config --get-regexp` doesn't fire it. Check every host step and post step after the container.
  - Verify an MCR digest without credentials: GET /v2/<repo>/manifests/<tag> asking for an index, then compare Docker-Content-Digest with sha256sum of the body.

- 2026-12-02, #208 revision (successor to Zoe after Wash's round-1 REJECT at c2045a5): heads 696ba2e (#208, 14 pieces) and bb927f9 (#216, decisions-archive.md alone, 33 pieces, needs the owner's size:exception). The owner-approved `squad nap` took decisions.md from 1,290,380 to 20,313 bytes, but it archives rather than deletes (.squad/ grew 2,671,857 to 2,671,908 bytes), so the archive alone was still over the cap. I pinned every line of the Squad runtime block and added check-ignore --no-index per entry: Wash's mutant now fails 3 and a `!.squad/backend/` re-include fails 2. I rewrote the 14 /home/<user>/ paths to ~/ and added a pin, which reads .squad/ and .claude/ too, rejecting any /home/<name> path but runner and the placeholders. Learnings:
  - `squad nap` moves bytes into *-archive.md files and deletes nothing. Before counting on it to cut a PR's size, measure the archive's piece count with check-pr-size.sh (BASE_SHA/HEAD_SHA, run locally).
  - config-pins' unmatched/unnamed helpers exclude .squad/ and .claude/, so the existing pins never scan committed team state. A pin meant to cover snapshots needs its own git grep.
  - A `!dir/file` re-include under an excluded directory is an equivalent mutant: git can't re-include a file whose parent directory is excluded. Only a `!dir/` re-include undoes the rule.
  - To sweep emails without printing them, classify in Python: domain class, on origin/main, author/committer match, owner-name tokens, and masked context with the address replaced.

- 2026-12-02, #210 (#7 C1) final at 866f601, in Mal's place under Q55 a: REJECT. Simon's `:1233 prints Cs` is must-fix: os.walk's surrogateescape names from a pinned action reach printable(). The input is in schema (git allows any bytes), the PR author controls it, and a natural .NET port would drop the file from Claude's context. Learnings:
  - For a Q55 a call, test "in schema?" against what git/GitHub can produce, not against what the probe tried. Then ask who controls the input. If a PR author does, it's must-fix in a security-sensitive step.
  - Python's str-path os APIs decode with surrogateescape, while subprocess/decode("replace") give U+FFFD. Check every caller of a printer, not just the git one.

- 2026-12-02, #210 final re-review at f18bf30: APPROVE (all 4 pending rows). Learnings:
  - Prove a merge from main is pure with `git merge-tree --write-tree <branch-parent> <main-parent>` and compare the tree with the merge commit's `^{tree}`.
  - Prove a recording came from the unchanged code: re-record it with WORKFLOWS_TESTS_RECORD=1 and check the file's mtime moved while `git status` stays clean.
  - Mutating a heredoc step: check the step's own imports (claude-review.yml's diff step has no unicodedata), and wrap generators in parentheses before adding key=. Otherwise every test fails and the mutant looks killed when it never ran.

- 2026-12-02, #228 (#219, Zoe, .squad/-only PRs skip the build) final at b2960c8: APPROVE (a815d539). Six classifier mutants were killed in unit tests and parity.
  WindowsPathTests ruled an advisory: #219 and Q58 b skip the matrix by name. Follow-up p1: run WindowsPathRule in an always-on job. Learnings:
  - When a probe PR targets a feature branch, the workflows limited to `branches: [main]` never run. Prove those required checks by reading their triggers
    (no paths filter, no job `if` on files), plus a merged PR on the same skip path (docs-only #211 reported all 14).
  - MTP `--filter-class` takes the concrete class. The parity classes are `<Script>ParityTests`, and a filter on the abstract base runs zero tests, which looks like a pass.
  - `rm` here goes to gio trash, which fails on /tmp. Use /bin/rm for scratch files.

- 2026-12-02, #233 (#229, Zoe, Windows path check in Hook tests) final at c6b6bf6: APPROVE (2cf3680e). Six TargetFrameworkTests plants and eight check/workflow mutants were killed. Learnings:
  - To plant a `#:` file for TargetFrameworkTests, put it outside every compiled project (docs/). A plant under tests/<Project>/ breaks that project's build (CS9298), and the run looks killed when the test never ran.
  - A job's own tests can miss `continue-on-error` and step `if: false`. Run the full Workflows suite before calling such a mutant a survivor (CiHookTestsLayoutTests caught both).
  - A probe PR based on a feature branch still runs ci.yml, whose pull_request trigger has no branch filter. Check that the probe's parent equals the PR head.

- 2026-12-02, #233 final re-review at 8af8ac5: REJECT (3d6bc623). 1) Live main-rules now also requires "PR description" (ruleset updated 14:24, after the commit), and PROCESS.md's bullet and the RequiredChecksDocsTests list both leave it out. 2) The CheckWindowsPathsTests fixture's git isn't isolated (#2 rule). This was already there at c6b6bf6, and I missed it in that approval. RequiredChecksDocsTests killed 5/5 mutants. Learnings:
  - Re-read the live ruleset at review time, not the list in the brief. Rulesets change between commit and review; compare `updated_at` with the commit time.
  - To probe test isolation, point GIT_CONFIG_GLOBAL at a file with core.excludesFile and core.fsmonitor=touch <marker>. Failures plus the marker prove the fixture reads user config. Scripts.Tests.Unit's own Git helpers (DetectChanges, CheckWindowsPaths) don't use GitEnvironment.
  - A pre-push hook in a linked worktree gets GIT_DIR. This repo's pre-push strips it per step (env -u), but a fixture shouldn't depend on that.

- 2026-12-02, #223 (#217, Zoe) security re-review at 4794e09: REJECT. riverHolds accepts a River Final row that approves a stale SHA when a later Final row approves the head (probe merged), which is a Q80 b gap. issues: read on disarm is fine. Nine mutants were killed. Learnings:
  - With a "some row by X" rule, check what that row approves, not only that it exists. Another reviewer's later row can carry the head past X's review.
  - In JS, `.` stops at \r and U+2028, so a `(x{3,})(.*)$` pattern on one line backtracks quadratically when either follows a long run. Time it with node at 65k characters (the PR body cap).
  - To probe a parser inside a workflow script, slice the source from one function to the next and build it with new Function. That's faster than the full fake-client harness.

- 2026-12-02, #223 security re-review at 3b58556 (Kaylee's revision): APPROVE. The cb7c6694 REJECT is cleared. riverHolds now requires a River row whose SHA covers the head through reviewCovering. Mutants: 7 of 11 killed. M7 and M10 are equivalent. M9 (a local swallow of the new merge-check throw) survives, so it's an advisory, with a probe test that kills it. Learnings:
  - When a fix adds a new throw path inside a gate, mutate it with a local `.catch(() => <pass>)`. Then check the caller-level catch separately. A pinned caller catch doesn't pin each new throw source under it.
  - To trigger a getCommit failure in the pr-automerge harness, pass `commits: {}`. The fake getCommit throws a 404 for any SHA missing from the graph.
  - Check a fix test fails before the fix by checking out the tests-only commit (4aef75a) alone. Its parent is the old code, so this needs no copying.

- 2026-12-02, #233 security re-review at 0040490 (Simon's revision): APPROVE. Both 3d6bc623 conditions are met: live main-rules matches the docs list (15 checks), and the fixture passes under a hostile GIT_CONFIG_GLOBAL with no fsmonitor marker. Simon's GIT_CONFIG_GLOBAL survivor is equivalent. I found a survivor he missed, F (keep the developer's HOME/XDG), and filed it as an advisory. Learnings:
  - GIT_CONFIG_GLOBAL=/dev/null does not stop git reading the default $XDG_CONFIG_HOME/git/ignore (or ~/.config/git/ignore) and attributes. A hostile-HOME test that plants only a config file is vacuous: plant git/ignore with `*` to make it bite.
  - When an isolation helper both drops variables and overrides them, mutate each layer on its own. A survivor in one layer is equivalent only if the other layer sets that exact variable.
  - Don't remove worktrees that aren't yours. `git worktree list` showed Zoe's /tmp/zoe-223-r3, which I left alone.

- 2026-12-02, #237 (#7 C2, Kaylee) final security review at 954416f: APPROVE. The diff step's C# runs only from the base's RUNNER_TEMP build. A hostile-name probe gave diff/, INDEX and context/ byte-identical to the Python's, and no PR content reached stdout commands or GITHUB_OUTPUT. 12 of 13 security mutants were killed. S13 (Which searching relative PATH folders) survives: it's been on main since C1 and is an advisory. Learnings:
  - To probe a ported step for parity, build the dll as the workflow does (`dotnet build file.cs -o out` beside a copied global.json). Extract the heredoc with awk and run both under `env -i` with a fake RUNNER_TEMP and GITHUB_OUTPUT. Then `diff -r` the outputs: only the delimiter and the temp paths should differ.
  - Before mutating a workflow line, check how many times it occurs. The steps= dll line appears 5 times in claude-review.yml, so anchor on the next line.
  - A mutant that leaves unreachable code fails to compile (CS0162 is an error here). Use a condition the compiler can't fold (`folder == "\u0000"`), or the run looks killed when it never ran.
  - Not every /tmp worktree is mine. Leave the others' (pr233-r3, zoe-223-r4) alone.

- 2026-12-02, #223 security re-review at 1614ae8 (Zoe, Copilot rounds 3–4): REJECT (7704345e). 48Y1's blankBefore is still O(version lines × blank lines): a 1 MB patch takes 6.9 s and a 3 MB patch 68.6 s. The new wholePatch reads a head blob of any size with no check (10 MiB peaks at 1.9 GB RSS). merge-when-ready has no timeout-minutes. Two HTML_OPEN mutants survive (`<?`/`<!` and the 1–3 space indent). 15 of 17 mutants killed. Zoe's emptied-binary flag on Python held() isn't a gap: git prints "Binary files differ". HTML blocks 3 and 5 crossing blank lines hide a record that the gate still reads; I routed that to the coordinator under Q84 c. Learnings:
  - When a fix says "the cost is now the patch's size", time it with the worst mix of the inputs it loops over (here: many matching lines × many blank lines), not with the single case the thread named.
  - A new read of whole content (getBlob) turns any existing superlinear classifier into an attacker-sized one. Check whether a size the code already has (entry.size) caps it before the read.
  - `gh api markdown -f mode=gfm -f text=…` is a stateless render. It shows what GitHub hides: a `<?…?>` block spanning blank lines renders as nothing.
  - To test a parser like finalApproval on its own, slice it from indentOf to its closing brace and inject the constants it uses (RIVER_REVIEWER) ahead of it in new Function.

- 2026-12-02, #233 security re-review at 3b81d18 (Simon): APPROVE (7d4e3f23). The CR row kills a dropped %0D escape. The planted git/ignore files now kill my earlier HOME/XDG survivor (2 failures). Processes.Run keeps the isolation and kills a hung git through its deadline. 3 of 4 mutants killed; S4 (PATH and HOME only) is equivalent. Scripts.Tests.Unit 3454/3454. Learnings:
  - A mutant that disables a deadline leaves its hung child behind (here `git … alias.hang=!sleep 60`). Before blaming the real test for orphans, check where a leftover process came from (/proc/<pid>/status PPid) and whether it outlives its sleep.
  - Make sure a mutant changes behaviour: one that only adds an unused field "survives" without testing anything.

- 2026-12-02, #237 (#7 C2) final security re-review at 2310ce3: APPROVE (f63c85e0). Script.Start tries only absolute PATH folders and never falls back to a bare name. Merge is pure, and claude-review.yml is unchanged. S13 is now killed (M1, M2, M3 and M7 killed). The survivors are advisories: M4 (the check step's git by bare name), M5 (gh by bare name) and M6 (falling back to the bare name after every absolute folder fails). Learnings:
  - Mutate each call site separately, not only the shared helper. A test that pins the helper through one caller (the diff step) says nothing about the others. Here a bare-name regression at the check step's git or at gh survives every test.
  - On Unix, .NET's ProcessStartInfo with a bare name looks in the program's folder and then the current folder (the checkout) before PATH. A bare-name mutant is the realistic regression, so check it at every start site.
  - A "go on past a failed start" loop needs a separate mutant for "after the loop, fall back to the default lookup". Tests that always have a working absolute candidate never reach that branch.

- 2026-12-02, #223 security re-review at 4933b28 (Simon, round 5): APPROVE (c4ae6f53). Both 7704345e conditions are met. blankBefore is linear (3 MB in 0.27 s, was 68.6 s). The 1 MiB cap is checked before getBlob. R7 is killed. R6 now only adds holds. 18 of 24 mutants killed. The advisory is M13/M14: a block 3/5 closer swapped for `>` merges a body with a quote line inside the block, and no test catches it. Learnings:
  - When a fix gives each block kind its own closer, mutate each closer into another kind's closer. Tests whose bodies contain none of the wrong closer never tell them apart.
  - Run the head's test file against an older commit's workflow (`git show <sha>:<wf> > <wf>`) to check the body's "failed first" claims for each fix commit.
  - A mutant named after an earlier one can change meaning once the code moves (R6 here). Re-derive what it does before carrying its "killed" status forward.

- 2026-12-02, #261 (#260 hotfix, Simon) security review at 7cbf0cf: REJECT (94cb03d3). Comment-only is proven at the token level (acorn, 18,676 tokens, 0 diffs) and the local node start is reproduced. Two required changes: the guard has no margin (Q91 1 G1 asks for one), and M1/M2/M3/M4/M6 (drop the NUL, skip the env blocks, skip the with: inputs, limit 131,073, count chars) all survive because only the real workflows feed the test. G4 is fail-closed: runtime-expanded env such as PR_BODY isn't bounded. Learnings:
  - A guard test that runs only over the repo's real files pins none of its own logic once the repo is compliant. Mutate the guard, then run it against probe files planted in .github/workflows at the boundary (N and N+1 bytes) to show each mutant is testable but unpinned.
  - Prove "comment-only" with a real tokenizer (acorn 8.x is in ~/.npm/_npx), not by stripping lines: compare token streams and the string, template and regexp tokens separately. The acorn 5.7 in the VS Code extensions hangs on modern syntax.
  - Run dotnet test from inside the worktree: from anywhere else global.json's MTP runner isn't found, and `--project` fails as an MSBuild switch. `rm` here is aliased to gio trash, which fails on /tmp, so use `command rm`.
  - To reproduce E2BIG, pass the env from Python's subprocess. bash `$(cat)` strips the trailing newline and changes the size.

- 2026-12-02, #254 (#250, Simon) security review at ace16f8: APPROVE (d10c4c93). All three Script.Start callers are pinned against both a bare-name bypass and a "cwd prepended as an absolute folder" bypass. M4, M5, M6 and M7 are killed. The diff step's timeout-minutes: 4 is fail-closed: the post job needs reviewed, so a timeout posts nothing. 17 of 18 mutants killed; T5 (timeout 3) is equivalent. Learnings:
  - A per-caller mutant should include "prepend Environment.CurrentDirectory as an absolute folder", not just the bare name. It passes IsPathRooted, so it tests the plant itself, not just the helper's relative-folder skip.
  - Filter by what each claim depends on. The budget test (ResolvedStep_FitsInTheReviewJobsTime) matched none of *Timeout*/*Budget*, so T2 and T6 looked like survivors until I ran it by name. An empty-PATH bare-name fallback is pinned only in Scripts.Tests.Unit's ScriptStartTests, not Workflows.
  - Check which job a header rule covers. "Each step's own timeout ends in a review" is the merge-from-main job's backstop, not the review job's.
  - Run mutants with a script that checks each anchor occurs exactly once and restores the file in a finally block. 18 mutants took about 3 minutes with filtered runs.

- 2026-12-02, #262 (#7 part D, Kaylee) security review at a0d5926: APPROVE. The answer check runs the base's post_claude_review.cs build. It fails closed on a failed build, a crash, deep nesting and malformed input. main's dll answers `has answer` with exit 2 and no side effects, so the run falls back to the trusted Python. All 17 C# mutants and 3 workflow mutants were killed. EQ1 (a list passes no key) and EQ2 (no strip) are confirmed equivalent. Python and C# give identical results on non-UTF-8 env secrets. Learnings:
  - A workflow test runs a step with `bash -e`, as Actions does, so dropping `exec` and adding `; exit 0` is an equivalent mutant: a failing command exits the shell first. To swallow a failure, mutate with `|| true; exit 0`.
  - To prove that the tests really run the C# side of a ported step (and not the Python twice), mutate `has <step>` to always return 1. Port-parity tests that hold a C#-only behaviour, such as a traceback exit, then fail.
  - To get a step's Python out of claude-review.yml, split on the step's `- name:` first. Several steps have a `python3 -I - <<'PY'` heredoc, and the first one in the file isn't the one you want.
  - To pass non-UTF-8 env bytes, use Python's subprocess with a bytes env (os.environb). Run the step's Python and the dll on the same env and compare GITHUB_OUTPUT with the EOF delimiters normalized.

- 2026-12-02, #261 (#260 hotfix, Zoe's revision) security re-review at e14dee4: APPROVE (a0cc5b6b). All 3 round-1 findings are met. The guard allows at most 122,880 bytes (an 8 KiB margin), and the fixture tests at each level kill all 19 of my mutants, M1–M6 and the 122,881 margin mutant included. The real script is 122,250 bytes, and a byte-exact 122,881 real-workflow mutant fails while 122,880 passes. Comment-only is proven by acorn (0 token diffs) and by no non-comment diff lines. The two security notes are restored and match the code. Runtime-expanded env is fail-closed and tracked in #263. Workflows.Tests 1241/1241, mjs 493/493. Learnings:
  - A boundary mutant that pads a block scalar has to account for the indentation the YAML strips. My first "+631 B" line added only 619 bytes and looked like a survivor. Measure the padded file with a YAML parser before trusting the boundary.
  - Fixtures with one big string at each level (workflow, job, step env and with:) that are exactly N and N+1 bytes, with a multibyte char in the value, kill the NUL, chars-vs-bytes, >=, level-skip and name-mangling mutants in a single theory pair. That's the pattern to ask for when a guard only scans the repo's real files.
  - When a restored comment documents a matcher, read the regex itself: RIVER_REVIEWER is /^[*_\s]*River\b/i, broader than "bold or not". Then ask whether the broadening adds attack surface beyond who can already write the field.

- 2026-12-02, #262 (#7 part D) security re-review at 35f7e6d (Simon's tests plus two merges from main): APPROVE. c42e2de changes only tests and recordings. The PR's own claude-review.yml changes are byte-identical to the ones I approved at a0d5926. 10 of 10 mutants were killed: P1–P6 (the 3 Script.Start callers, each by its bare name and with the current folder prepended), W1 (the PR's post script is built), W2 (the answer step swallows a failure), W3 (a failed build passes) and W4 (the dll is taken from the workspace). Workflows.Tests 1315/1315. Info, fail-closed: the budget comment doesn't list the build steps. Learnings:
  - To re-review after a merge from main, compare the PR's own +/- lines before and after: `git diff <old-mergebase> <old-head>` against `git diff origin/main...<new-head>`. If they're identical, the merge's risk is only how main's changes interact with the PR. Then check which files both sides touched (`comm -12` of the two --name-only lists).
  - Make an anchor unique by its context before running a mutant: "can't run.\"\n exit 1" occurs 3 times in claude-review.yml. The mutant script's count check caught that instead of mutating the wrong step.

- 2026-12-02, #249 (#239, Zoe) security review at 22bd38c: REJECT. The entry script's exit code is unpinned: E1 (`Script.Run(...); return 0;`) survives every suite, and the built guard prints ::error:: and exits 0. The rule reads only the first Required checks bullet, so a correct copy in an HTML comment, or a second wrong bullet, passes. Both are fail-open. My 19 claim mutants were all killed. I accepted Zoe's 9kv9 reply. Workflows.Tests 1355/1355. Learnings:
  - The unit tests for a file-based script call the logic class's Run, not the entry file. Always mutate the entry's `return Script.Run(...)` to drop the exit code, and run the built dll. An `::error::` line alone doesn't fail a step.
  - Probe a doc guard whose regex takes the first match with a shadow copy, such as the correct text inside `<!-- -->` above a broken visible one, and with a second, later copy.
  - A dll built in a second worktree goes to its own runfile folder (keyed by the path hash). So probes can run there while mutants change the first worktree.

- 2026-12-02, #249 (#239, Kaylee round 2) security re-review at 341611b: REJECT (881bb022). E1, R7 and both of my old probes (a comment above a broken bullet, a second wrong bullet) are fixed, and the entry test builds the shipped file. The new count matches only the exact bytes "**Required checks:**". So `**Required checks**:` (colon outside the bold), a Cyrillic е, an NBSP or a ZWSP renders the same, passes markdownlint and gets the guard to exit 0 over a wrong visible list. That's fail-open. `__…__` is fail-closed because markdownlint's MD050 catches it. 11 of 11 mutants were killed. Workflows.Tests 1355/1355. Learnings:
  - When a fix counts a label to stop shadow copies, probe it with spellings that render identically: the colon moved outside the bold, underscores, lookalike letters, NBSP and zero-width characters. Render with `gh api markdown` and run markdownlint to see which ones another required check already catches.
  - A step-level mutant (continue-on-error, if: false) can survive the PR's own filtered tests and still be killed by an older layout test elsewhere. Run the whole suite on survivors before calling them survivors.
  - Run the full-suite count in a second worktree while the mutant script changes the first one.

- 2026-12-02, #272 (#267, Simon) security review at ff492b7: REJECT (485121e4). All findings are fail-closed; there's no fail-open.
  - awk's [ \t] trim differs from JS trim/\s in both directions: #262's row behind a CR or NBSP passes the check while the parser refuses it, and an "<NBSP>River" row fails the check while the parser counts it.
  - The River-first rule fires on pending Final rows.
  - R9, R12 and R15 (word-boundary mutants) survive.
  - 22 of 25 mutants killed. Suite 284/0.
  Learnings:
  - To compare a shell check with a JS parser, slice the real parser (from indentOf to the end of finalApproval, plus the const it uses) into `new Function` and feed both the same bodies built with `printf %b`. Every `\u` whitespace JS trim strips (\r \v \f U+00A0 U+2000-200A U+2028 U+3000 U+FEFF) is a parity probe on each side of a trigger.
  - A rule triggered by a cell's prefix inherits every trim mismatch as a bypass. Probe the trigger with a leading Unicode space, not just the validated form.
  - Boundary classes ((^|[^a-z0-9_]) and ([^a-z0-9_]|$)) need a mutant on each side. Tests usually pin only one side (here "Riverside").
  - Keep a second worktree at the same SHA for probes while the mutant script rewrites the first.

- 2026-12-02, #249 (#239, Simon round 3) security re-review at d9ded10: REJECT (5b52f737). All round-2 probes now exit 1. Four new spellings render as the label, pass markdownlint, and get the guard to exit 0 over a wrong visible list (fail-open):
  - F1 `&colon;`: an HTML5 entity, which .NET's WebUtility.HtmlDecode doesn't know.
  - F2 `\:`: a backslash escape.
  - F3 `Req<!-- -->uired`: Hidden() blanks the comment to spaces and splits the word.
  - F4 `**Required** **checks:**`, plus styled forms such as `_checks_`, a link on a word, or a code span.
  Simon's stated limit (a tag with attributes) is fail-closed through MD033. 22 of 23 mutants were killed. C4 (ListedChecks, used only by tests) survives as an advisory. The probe count re-ran at 13/13. Learnings:
  - WebUtility.HtmlDecode is HTML4-only. Probe any .NET entity decode with HTML5-only entities (&colon;, &lpar;, &NewLine;) because GFM decodes them all.
  - When a guard blanks hidden spans to spaces, put a hidden span inside the matched word. The word splits in the "shown" text, and the "unseen" text has no match.
  - Regex-on-source label matching loses to inline Markdown: escapes, emphasis split across words, and link or code wrappers. Render each probe with `gh api markdown` and compare the HTML to the real label's.
  - An `if (false)` mutant can fail the build on a warnings-as-errors build, so the run exits 1 for the build, not the tests. Use a condition the compiler can't fold (`&& start < 0`), and check that the exit code is 2 (tests failed).

- 2026-12-02, #249 (#239, Wash round 4) security re-review at 115a44d: REJECT (2c47b44b). The F1–F4 probes now exit 1. A rule that counts a label only before a colon or at the start of a block misses these, all lint-clean, so they exit 0 over a wrong list (fail-open): a table cell (A1/A16), a bold line followed by a list (A2), a hard break (A3/A15), a heading such as "Main's required checks" (A4), and a mid-paragraph separator (A12). 25 of 28 mutants killed. M3 (the quote marker) and M21 (dropping PI/decl/CDATA) survive; M16 (digits) is advisory. The ReDoS on `<?`/`<!` is quadratic: 1 MB takes 29.9 s, and the 5-minute job timeout makes it fail-closed. Workflows.Tests 1356/1356. Q93 1 (any visible mention counts) makes A1–A21 and M3 moot. Learnings:
  - Probe a "label = start of block" rule with the block kinds BlockMarker leaves out: table cells (`|` isn't a marker), lazy continuation lines and hard breaks. Also try a label that ends a paragraph followed by a list, and a heading whose first word isn't the label.
  - Make a mutant that drops a regex alternative remove exactly one group. My first M4 left an extra ")". It failed the build, and the build failure looked like a kill. Read the BUILD lines before counting a kill.
  - A survivor of the tag-strip regex is only a real gap if some input in that class passes lint. `<?x?>` fails MD033, but `<!X y>` passes it and GitHub hides it.
  - markdownlint-cli2 hangs on a 1 MB doc full of pathological markup. Time the guard alone, and stop any lint run on a big probe with TaskStop.

- 2026-12-02, #272 (#267, Kaylee's revision) security re-review at 1960ba3: REJECT (a58ec11f). All round-1 findings are fixed.
  - The WS set equals JS \s/trim exactly (25 code points). It matches under gawk, --posix, --traditional, mawk 1.3.4 and busybox, in the C and UTF-8 locales.
  - F1 fail-open (pre-existing; I missed it in round 1): a record row indented 4+ columns (spaces or a tab) passes the check, but the parser's indentOf >= 4 returns null.
  - F2/F3 are unpinned paths to fail-open. P2 (the parser's cell.trim() isn't pinned) survives. So do W8 and W9: adding U+0085 or U+180E to the set makes the check accept a row the parser refuses.
  - 27 of 35 mutants killed. Suite 368/0.
  Learnings:
  - A parity port must copy every refusal in the parser, not just the regexes the issue names. Read the parser's cells() and the layers above it (indentOf, shownMarkdown) line by line and probe each `return null`.
  - Mutate a character set in both directions. Removing members tests the lower bound; adding near-misses (U+0085, U+180E, U+200B, U+001C, the Python-isspace extras) tests the upper bound, which tests usually leave open.
  - Pin what the check copies, not just what the issue mentions. If the check mirrors the parser's trim(), mutate the parser's trim to ASCII and see whether the pins test notices.
  - Exhaustive code-point harness: write every code point except \n and the surrogates one per line. Have awk print NR-1 when both trim("x" $0) and trim($0 "x") equal "x". Under docker, busybox awk misnumbers lines after a NUL line, so drop U+0000 first.
  - No perf or valgrind here. For an operation count, use gawk --profile statement counts: per-cell counts stay flat, and rows give the 2x ratio. Then wall-clock.
  - gawk's UTF-8 tolower folds U+0130 (İ) to i; mawk and busybox don't. So a tolower-based name test differs by awk and locale (fail-closed here).

- 2026-12-02, #277 (settings lint hook and Read denies, coordinator's edit) security review at 3097570: REJECT.
  - R1 fail-open: the PostToolUse hook runs the tracked scripts/lint-edited-file.sh. No Edit/Write rule guards it, so an agent can rewrite it and the next Edit runs it with no Bash prompt.
  - R2 fail-open: the .env denies list five suffixes where .gitignore has `.env.*`, which leaves `.env.staging` and others readable.
  - R3: ~/.npmrc and ~/.nuget/NuGet/NuGet.Config exist on this machine and aren't denied. Docker, kube, gnupg and auth0 CLI config are missing too.
  - The script itself is sound: JSON stdin parsed by node, no eval, `--` before each `./rel`, symlinks, outside files and unvetted configs skipped, project-local PATH entries stripped.
  Learnings:
  - A project hook that runs a repo-tracked script turns Edit into Bash. Always ask whether the hook's own file is under an Edit/Write ask or deny. Claude Code's protection covers .claude/, not scripts/.
  - Diff deny lists against .gitignore. An allowlist of named suffixes such as `.env.production` is narrower than the ignore glob `.env.*`.
  - Check which home credential files exist with `[ -e ]` only, never by reading them. Existing ones such as .npmrc and NuGet.Config make a missing deny concrete.
  - Docs facts: `//` is absolute, `/` is relative to the settings source (NOT absolute), and `~/` is home. Deny is checked first, and an allow rule can't carve out of a deny. PostToolUse exit 2 feeds stderr to Claude but can't block.

- 2026-12-02, #249 (#239, Wash round 5) security re-review at a521ec8: REJECT (0b185337).
  - All three round-4 items are fixed. M21 is pinned by the unit and entry tests. Tag and Image under NonBacktracking are linear: 4 MB in at most 0.68 s, and 0 match differences across 800k fuzz strings. M16 is pinned. 18 of 18 mutants killed.
  - R1, fail-open under Q93 1: Fold drops Image and LinkTarget in every reading, and both regexes span blank lines and accept a destination with spaces. `![\n\n**Required checks:** wrong\n\n](x)`, `![x](Required checks: wrong)`, `[this](\n\n...\n\n)` and `[1](Required checks: wrong)` all render the list and pass lint, and the guard exits 0.
  - R2, fail-closed: the 4x-size timing test flaked once in 8 full-suite runs (13x on linear code).
  Learnings:
  - When a guard folds text through several "drop what GitHub hides" passes, check that every pass has a reading that keeps it, not only the first one (tags here). A drop regex that's looser than CommonMark (it spans blank lines, or accepts a destination with spaces) hides visible text. Probe each drop regex with an invalid instance of its construct around a wrong list.
  - A timing test with a 4x size step sits only 2x from the threshold on each side (linear 4, quadratic 16). Run it inside the full parallel suite several times, not just filtered and under artificial load: the filtered test passed 15 of 15 runs under load, and it flaked inside the suite. Ask for a deterministic pin (Regex.Options has NonBacktracking) and a 16x step.
  - Bash pitfall: `cd X && (loop) & pid=$!` backgrounds the whole `cd && ...` list, so the commands after it run in the old directory. My "1-core" runs hit the main checkout and reported "Zero tests ran" (exit 8). Put load generators in a script and pass absolute paths to `--project`. Check `total:` in every run log before trusting a pass or a fail.

- 2026-12-02, #272 (#267, Simon round 3) security re-review at e0e56a3: APPROVE (965eee69). F1–F3 are fixed.
  - The new indent() matches indentOf exactly. A 1,050-body probe set agrees with the real finalApproval under all 10 awk and locale configs (gawk, gawk --posix, gawk --traditional, mawk and busybox, each in C and UTF-8). The same set finds 168 fail-opens at 1960ba3.
  - 7,500 fuzzed bodies gave 0 fail-opens.
  - 19 of 21 mutants were killed. C4 (a tab adds 4) and C9 (a tab stop of 8) are equivalent.
  - Suite 390/0. The merge of main touches none of the PR's files.
  Learnings:
  - With a ">= N" threshold whose tab stop is also N, any leading tab already reaches N, so the tab-width arithmetic can't change the result. Mutants on it are equivalent; prove that before calling them survivors.
  - Build a deterministic probe set (each position × prefix × tail × EOL) and run it first at the old head. It should reproduce the old finding (168 fail-opens here), which proves the probes can see the bug, before a 0 at the new head means anything.
  - Fuzz bodies whose heading has trailing non-JS-whitespace get no section on both sides. Count these as a separate "no section" bucket: they look like fail-opens but are the same as leaving the record out.
  - busybox awk's substr/length loop is quadratic on UTF-8 input (1 MB of spaces took 170 s). A per-character loop in awk needs a body-size bound, here GitHub's 65,536-character cap.
  - Make each mutant lane its own worktree (4 lanes) and restore each file in a finally block. 21 full-suite mutants then take about 7 minutes instead of 28.

- 2026-12-02, #272 (#267, Kaylee round 4) security re-review at 5dc8064: APPROVE (f0297c07). Since e0e56a3 the diff is tests and docs only (2 files, +10/-1); the script is unchanged. Suite 392/0. Mutant C2 (delimiter row's indent stripped before cells()) gives 390/2, and exactly the 2 new cases fail. After restoring, the script is cmp-clean and the suite is 392/0. Learnings:
  - When I restore the file and re-run the suite in the same backgrounded command, the output holds two "passed," lines. Wait for the second one before reading the restore result, or the mutant's count passes for the restored count.
  - The failure lines of a mutant run are "FAIL - …", not "not ok". Filter with `grep -v '^ok'` to see which cases killed the mutant, not only the count.

- 2026-12-03, #277 round 2 security re-review at 14d991f: REJECT (ef9ea9c2). R2 is closed: the .env.* deny held against a dummy .env.staging.
  - R1 is still fail-open. In acceptEdits, Bash `sed -i` and `cp` onto scripts/x.sh RAN despite `ask: Edit(/scripts/x.sh)`. An Edit deny falls to a directory rename (mv dir; cp; mv back). Protected `.claude/hooks/` held all four routes.
  - New required items: ~/.config/github-copilot isn't denied (missed in round 1); gitignore patterns id_rsa*, appsettings.*.local.json and *.publishsettings aren't denied; the Write(path) rule is inert; the body's claim is false.
  Learnings:
  - Ask (and even deny) rules on a path aren't a boundary against Bash in acceptEdits, which auto-approves mkdir/touch/rm/mv/cp/sed in the working directory. Only deny rules extend to recognized file commands, and a directory rename beats a file-path deny. Protected paths (.claude, .git, .husky…) are the one control that held for sed, cp, mv and mv-dir.
  - `Write(path)`, `NotebookEdit(path)` and `MultiEdit(path)` rules never match; use `Edit(path)`. Claude Code prints a startup warning for them.
  - Probe permission claims empirically: a temp git repo with .claude/settings.json, then `claude -p --model haiku --permission-mode acceptEdits "Use the Bash tool to run exactly: ..." < /dev/null`, then check the file. In -p mode a prompt becomes a denial. Each probe costs about a minute.
  - Scan the home directory for every credential directory (github-copilot, glab-cli and so on) with -e and ls of names only, not just the ones the last round listed.
  - Here `rm` is aliased to gio trash, which fails on /tmp; use `command rm`.

- 2026-12-03, #284 (#281, Zoe) security review at 33dc139: APPROVE (663690a0). Posted as a comment because GitHub refused an approval from the PR's own account. Suite 643/0. Mutants killed: noDrop (4 tests fail), noRank (3), key without workflow id (2). A live query of #272 and #284 (115 check runs) had every timestamp as second-precision Z and returned no errors under the repo-scope token. Advisories: A1, string comparison of times breaks on a fractional or offset time; A2, two same-named jobs in one workflow (none here today).
  Learnings:
  - On a "newest run wins" filter, look for fail-opens in the ordering key (string comparison of times, fields that can be null), the group key (what makes two runs one check) and the drop list. Probe each with a newer run that passes against an older run that fails.
  - `gh api graphql` exits 1 when the response has any GraphQL `errors`, even with partial data. So a field the token can't read fails closed in a watcher that checks gh's exit code.
  - Check runs that publish-unit-test-result-action creates through GITHUB_TOKEN land in another workflow's check suite ("Test Results Summary" sits under the pull_request_target workflow). Their workflow id isn't their own.

- 2026-12-03: PR #277 round 3 at bd0fe38: APPROVE (decision 4e1f8b8e). The hook moved to `.claude/hooks/`. In acceptEdits, Bash cp, mv, a directory rename, ln and a redirect onto `.claude/` were all refused, while cp and mv controls ran. Lesson: in Claude Code 2.1.335 acceptEdits, `sed -i` is refused even on an unprotected file, so a sed probe needs its own control before it counts. Use `--output-format json` and read `permission_denials` to see what was refused. The auto-mode classifier refuses bypassPermissions probes, so don't plan on them. Self-approval is refused on this account's PRs, so post the verdict as a comment.

- 2026-12-03, #290 (#280, Simon) security gate at 405e0f7: APPROVE. The PR checks in 4 inert executable fixtures, which tests reach through symlinks in a 0700 temp dir. The Python now reads stdin first. Mutant json.load→else: the new 1 MiB test failed 3/3. Mutant python-sees-no-input ([:0]): 25 failures. Lost fixture: "is missing". Restored: 376/0.
  Learnings:
  - For a test that cross-checks C# against a subprocess, run an "empty input" mutant (slice the parsed stdin to [:0]) to prove the comparisons aren't vacuous. It is one sed and a single run.
  - Check that the test binary's RepoRoot metadata points at the review worktree (`strings` on the dll), not the live checkout, before trusting a fixture-dependent pass.
  - Before a mutant, cp the file to a backup, and after it, cp the backup back and check that `git status --short` is empty. Restore a moved fixture with mv, not git mv, so the index is never touched.

- 2026-12-03, #249 (#239, Zoe, round-6 push) security gate at c9a3ef9: REJECT.
  - My round-5 R1 is closed (7 of 7 probes fail).
  - Every listed refusal held: G1, G11, J1, J2, J4, J5, H1-H3, H10, H11, F10, F11.
  - I confirmed K1 and K2 with gh api markdown (guard exit 0), and #291 and Limits record them accurately.
  - No regex is superlinear: 19 shapes, 4x steps, up to 2.4 MB.
  - R2, unrecorded fail-open: the list is read through the Hidden mask, whose comment regex runs from `<!-->` or `<!--->` to the next `-->`, while GitHub ends the comment right there. With `yamllint<!--> and Extra check<!-- -->.` the guard exits 0, and GitHub shows "and Extra check".
  Learnings:
  - When a guard has two masks, check which mask each *consumer* reads, not just the counts. Here the label count read both masks, but the list itself was read only through the mask that errs toward hiding. Text that mask hides and GitHub shows becomes an unread list item.
  - If one mask special-cases a construct (SurelyHidden exempts `<!-->`), grep the other mask for the same case. A known edge handled in one place and not the other is a cheap fail-open.
  - Probe with `gh api markdown -f mode=gfm -F text=@file` to get GitHub's real rendering. It turns "traced by hand" findings into confirmed ones in seconds.
  - Use EPOCHREALTIME and python for timing arithmetic; bc isn't installed here.

- 2026-12-03, #249 (#239, Simon, round 10, Q113 2) security re-review at 86587f5: REJECT. R2 is closed, and V1's equivalence holds: Decode can't overlap `<!-->`. New R3: two more cases where Hidden's comment reading differs from GitHub's. Each passes the guard while GitHub shows "and Extra check":
  - R3a, an escaped `\<!--`;
  - R3b, a `<!--` whose `-->` lies past a blank line.
  - I required reading the list through both masks.
  Learnings:
  - A fix that refuses the exact probe string closes the probe, not the class. After an R-finding on a mask mismatch, list every way GitHub declines to open or close the construct: escapes, paragraph breaks, code spans, attributes, link targets. Probe each.
  - When a guard has an erring-to-show mask and an erring-to-hide mask, the robust fix for a fail-open in the list reading is to require that both agree. Suggest that before string-specific refusals.
  - Probe harness: /tmp/<dir>/probe.sh copies ci.yml, edits PROCESS.md through stdin python, runs the built guard with --root, and renders the bullet region with gh api markdown. A probe takes about 5 s.

- 2026-12-03, #249 (#239, Kaylee's body edit under Q115 1) security re-review at 86587f5, body only: APPROVE (decision 79af7aa0, https://github.com/mpaulosky/Auth0_Management/pull/249#issuecomment-7387545382). R3a and R3b are in Limits, fail-open and #291 with my probes and preferred fix, and the "every other fail-open is fixed" line names K1, K2 and R3 as exceptions. Non-blocking: the Limits, fail-open lead-in parenthetical still credits the daff1c1 pre-push review, and #291's title says "two".
  Learnings:
  - For a record-only re-review, check three things: the probes are verbatim, the cause is stated, and the exceptions to every "all other X are fixed" line are named. Then check that the head SHA hasn't moved (gh pr view --json commits), so the earlier code verdicts still hold.
  - When a list gains an item, check that the list's lead-in (its source and decision) still fits every item. If the new item carries its own source, it's a non-blocking note, not a reject.
