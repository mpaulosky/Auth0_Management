# 0014. Auth0_Management owns its CI, hooks and checks; nothing is re-applied from a Template

- **Status:** Accepted. [ADR 0016](0016-fixes-to-template-owned-files-are-tracked-for-the-port.md), which amended it, is superseded by
  [ADR 0017](0017-fixes-made-here-are-not-ported-to-the-template.md), so this record holds as written: no Template issue is filed and
  nothing is re-applied from the Template
- **Date:** 2026-11-28
- **Amends:** [ADR 0009](0009-the-local-gate-mirrors-ci-on-every-push.md) (how the local gate runs) and
  [ADR 0012](0012-squad-is-kept-alongside-the-baseline.md) (how the Baseline is kept)

## Context

The Baseline (CI, release and git hooks) is kept as a Template in another repo, and its `apply.sh` copies it into a repo and re-copies the
files it calls Owned. Phase 2 copied it into this repo by hand, because `apply.sh` refuses while Squad is installed. The first plan was to keep
that link: re-add the Squad ignores after each Apply, check the Owned files in CI, run the Template's gate script before every push, and
fix gaps (such as the gate not checking coverage) in the Template first.

That left this repo depending on scripts it didn't own and on work in other repos. The owner's rule is that nothing this repo runs may come
from outside it.

## Decision

The Baseline was copied into Auth0_Management once, in phase 2. From then on it is this repo's own code, changed and tested here.

- **No re-Apply and no Owned check.** There is no Apply, no Owned-file list and no check that the copied files match the Template
  (`owned-files.yml`, `check_owned_files.py` and the Owned logic in `check_gh_repo.py` are removed). No Template issue is filed, and no work
  here waits on an upstream change.
- **A slim pre-push hook replaces the Template's gate script.** `.github/hooks/pre-push` runs its guards (no push to `main`, the branch-name rule, the
  pushed commit is `HEAD`, a clean tree, up to date with `origin/main`), then each step in `.github/hooks/pre-push.d/NN-*.sh` in order: the
  repo's script tests, `prepare.sh`, `dotnet format`, the Release build with warnings as errors, the tests, coverage, markdownlint and
  yamllint. actionlint and zizmor are optional steps, off by default. A check is added by adding a step file. The Template's gate script, its
  repo-specific checks file and its `test.sh` are not used and not kept.
- **E2E runs by default.** The test step includes the Playwright E2E suite. A clone can opt out with
  `git config --local prepush.e2e false`, or one push with `PREPUSH_E2E=0`; then the coverage step only warns, because the figure isn't
  comparable to CI's.
- **One coverage check.** `.github/ci/check-coverage.sh` compares the merged line coverage with `.github/ci/coverage-threshold` (95, D6).
  CI and the hook both call it. It fails when the threshold file is missing, isn't a number, or is over 100; there is no default.
- **Releases stay as they are.** `release.yml` (option A) is kept, with its release-notes blog posts, `backfill-blog-posts.yml`,
  `docs/index.html` and `docs/blogs/`. Its C# scripts (`release_queue`, `draft_release`, `ReleasePost`, `backfill_blog_posts`) and the CI
  scripts (`detect_changes`, `discover_tests`, `load_test_env`, `check_central_pins`) are tested here, in `tests/Scripts.Tests.Unit` and
  `tests/Scripts.Tests.Integration`. The Python copies of the scripts, and `post_claude_review.py`, are removed.
- **Nothing runs from outside the repo.** Every script a workflow or hook runs is in this repo. Repository settings (phase 8) are applied by
  a script or documented `gh` commands kept here.
- **The pre-push review is dropped.** No `/pre-push-review` or review record is part of a push.

These outside dependencies are accepted, because they are packages and tools, not scripts copied from another repo:

- NuGet packages from nuget.org, pinned through central package management;
- pnpm packages, pinned by `pnpm-lock.yaml`;
- GitHub Actions, pinned by commit SHA;
- the Squad plugin and Claude Code, which run the agent team;
- ReleasePost's optional AI summary, a call to the Anthropic API made only when the `ANTHROPIC_API_KEY` secret is set.

## Consequences

- A fix to a hook, a CI script or a workflow is made and tested in this repo, and nothing outside it can overwrite it.
- Improvements made to the Template later don't arrive here on their own. Taking one is an ordinary change, copied in and tested.
- The hook's steps and `check-coverage.sh` have their own tests. The hook's first step runs the `.github/ci/tests/` scripts, which include
  `check-coverage.sh`'s tests; the tests of the hook and its steps run only in CI's hook-tests job.
- A push without browsers needs the E2E opt-out, and the coverage it reports is then only a warning. CI runs E2E on every PR
  that changes code, and has no opt-out.
