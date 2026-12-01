# 0016. Fixes to Template-owned files are made here and tracked for the port

- **Status:** Superseded by [ADR 0017](0017-fixes-made-here-are-not-ported-to-the-template.md)
- **Date:** 2026-11-30
- **Amends:** [ADR 0014](0014-auth0-management-owns-its-ci-hooks-and-checks.md) (no Template issue is filed)

## Context

ADR 0014 made the Baseline this repo's own code. It removed the Apply, the Owned-file list and the Owned check, and it says "No Template
issue is filed, and no work here waits on an upstream change."

The Template still exists in another repo and still lists the files it owns. Fixes made here since phase 2 change many of them: the
workflows, the release scripts, the hooks and their tests. If the Template were applied again, it would revert those fixes. If they never
reach the Template, the next repo that applies it gets the old bugs.

On 2026-11-29 the owner decided (Q36 B) that these fixes keep being made and merged here first, and that one issue in the Template's repo
tracks porting them. Agents reading ADR 0014 took its "No Template issue is filed" to mean no tracking at all.

## Decision

- **Fixes are made and merged here first.** Nothing waits on the Template, as ADR 0014 says.
- **One issue in the Template's repo tracks the port.** It is issue 226 there, titled "repo-ci-baseline: Port Auth0_Management's fixes to
  Owned files into the Template". It lists each Template-owned file changed here, the PR that changed it and what to port.
- **Every PR that changes a Template-owned file adds a comment to that issue.** The comment names the PR, the files and what to port.
- **Nobody applies the Template to this repo again until the port lands.** It would revert the fixes.
- **The port into the Template is a later step.** The owner approves it before any work happens in the Template's repo.
- Still no Owned check and no Owned-file list in this repo. The list below is a reference, not something CI enforces.

### Which files are Template-owned

These are the tracked files here that the Template also owns, read from its Owned folder on 2026-11-30:

- `.github/workflows/`: `backfill-blog-posts.yml`, `ci.yml`, `claude-review.yml`, `code-metrics.yml`, `codeql-analysis.yml`,
  `copilot-review-sync.yml`, `dependabot-auto-merge.yml`, `lint-actions.yml`, `lint-markdown.yml`, `lint-yaml.yml`, `pr-automerge.yml`,
  `pr-review-submitted.yml`, `pr-title.yml` and `release.yml`
- `.github/scripts/`:
  - the C# scripts: `backfill_blog_posts.cs`, `BackfillBlogPosts.cs`, `check_central_pins.cs`, `CheckCentralPins.cs`, `detect_changes.cs`,
    `DetectChanges.cs`, `discover_tests.cs`, `DiscoverTests.cs`, `draft_release.cs`, `DraftRelease.cs`, `Gh.cs`, `HtmlEntities.cs`,
    `load_test_env.cs`, `LoadTestEnv.cs`, `post_claude_review.cs`, `release_post.cs`, `ReleasePost.cs`, `release_queue.cs` and
    `ReleaseQueue.cs`
  - `Directory.Build.props`, `Directory.Build.targets`, `Directory.Packages.props`, `check_gh_repo.py` and `requirements-tests.txt`
  - `tests/`: `conftest.py`, `pr-automerge.test.mjs`, `test_check_gh_repo.py`, `test_ci_gh_repo_job.py`,
    `test_claude_review_copilot_gate.py`, `test_claude_review_merge_check.py`, `test_claude_review_resolved_threads.py`,
    `test_claude_review_review_notes.py`, `test_claude_review_split_diff.py`, `test_pat_calls.py` and `test_pr_automerge_triggers.py`
- `.github/hooks/`: `pre-push`, `pre-commit`, `post-checkout`, `tests/pre-push.test.sh` and `tests/pre-commit.test.sh`
- `.github/ci/coverage-threshold`
- `.github/instructions/`: `blog.instructions.md`, `git-commit-instructions.md` and `markdown.instructions.md`
- `.github/ISSUE_TEMPLATE/`: `bug_report.md`, `chore_request.md`, `config.yml` and `feature_request.md`, and
  `.github/pull_request_template.md`
- `scripts/`: `check-branch-name.sh`, `check-git-hooks.sh`, `check-pr-title.sh`, `cleanup.sh`, `lint-edited-file.sh`,
  `sync-copilot-review.sh`, `watch-pr.sh` and `work-issue.sh`, and each one's test in `scripts/tests/` (`<name>.test.sh`)
- `.claude/rules/markdown-and-yaml-edits.md`, `.claude/rules/script-edits.md` and `.claude/skills/README.md`
- `docs/CODE_OF_CONDUCT.md` and `docs/PROCESS.md`
- at the root: `.editorconfig`, `.gitignore`, `.markdownlint-cli2.jsonc`, `.yamllint.yml`, `codecov.yml` and `global.json`

Every other file is this repo's own and isn't tracked for the port. That includes:

- the pre-push steps in `.github/hooks/pre-push.d/` and their test, `.github/hooks/tests/pre-push.d.test.sh`
- everything in `.github/ci/` but `coverage-threshold`, including `config-pins.test.sh` and `check-blog-posts.sh`
- the workflows this repo added, such as `pr-description.yml`
- `tests/Scripts.Tests.Unit` and `tests/Scripts.Tests.Integration`

A PR that changes both kinds is tracked for its Template-owned files only.

## Consequences

- ADR 0014's "No Template issue is filed" no longer holds. The rest of ADR 0014 stands: the code is this repo's own, it's changed and tested
  here, and nothing it runs comes from outside the repo.
- Opening or merging a PR that changes a Template-owned file means one more step: a comment on the tracking issue.
- The list above is a snapshot. A file the Template adds to or drops from its Owned folder later changes it, and nothing here checks that.
- The issue is in another repo, so this repo's files and its release posts name it only in words, never with a link.
