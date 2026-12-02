# Secrets

The workflows' secrets live in GitHub environments, not at repository level (#52). An environment's deployment branches limit which refs can
read its secrets, so a workflow on a branch or in a pull request can't reach a secret its ref isn't allowed. A job reads a secret only when it
names the environment that holds it. `GITHUB_TOKEN` is the one exception: GitHub issues it to every job, and no environment can hold it.

As of 2026-11-30, repository-level copies of `CLAUDE_CODE_OAUTH_TOKEN`, `RELEASE_PR_PAT` and `TEST_ENV` still exist. Merging #52's first
pull request (#81) doesn't delete them. The owner deletes them only after its rollout's steps 2 to 4 pass: the merge's own release run on
`push`, the first admitted run of pr-automerge's `merge-when-ready` (a `workflow_run` run since #83), and reruns of Claude Review, Test Suite and
code-metrics publish. Right after the delete, they rerun a release or backfill, Claude Review, Test Suite, a pr-automerge merge and
code-metrics publish, to show each reads its environment's copy. The change that drops them from `.github/security-audit.json` (#85) removes
this paragraph.

| Environment | Deployment branches | Secrets |
| --- | --- | --- |
| `release` | `main` | `RELEASE_PR_PAT`, `CLAUDE_CODE_OAUTH_TOKEN`, `COPILOT_ASSIGN_TOKEN` (optional) |
| `review` | `refs/pull/*/merge` | `CLAUDE_CODE_OAUTH_TOKEN` |
| `ci` | `main`, `refs/pull/*/merge` | `TEST_ENV` |
| `security-audit` | `main` | `SECURITY_AUDIT_TOKEN` |

`EnvironmentSecretsTests` in `tests/Scripts.Tests.Unit/Ci/` holds the same map. It fails when a job reads a secret
its environment doesn't hold, reads one outside any environment, or names an environment through an expression. It reads a secret's name in
any case, as GitHub does (`SECRETS.X` and `secrets.x` are `secrets.X`). It also fails when this table and its map differ, so change both
together.

## Who reads each secret

- **`RELEASE_PR_PAT`** (`release`):
  - release.yml's `release` job, to push the tag
  - release.yml's `docs` job, to push the blog branch and open its PR
  - backfill-blog-posts.yml's `backfill` job, the same for the backfill PR
  - pr-automerge.yml's `merge-when-ready` job, for the calls that must start a workflow or come from a person
  - code-metrics.yml's `publish` job, to open the metrics PR
- **`CLAUDE_CODE_OAUTH_TOKEN`**:
  - claude-review.yml's `review` job, from `review`
  - release.yml's and backfill-blog-posts.yml's `summarize` jobs, from `release`, for the blog posts' AI summaries (#52). Only the step
    that runs Claude Code names it. The job checks nothing out, builds nothing and runs no action but the artifact ones, and
    `ReleaseSummaryJobTests` pins that.
- **`COPILOT_ASSIGN_TOKEN`** (`release`): squad-issue-assign.yml's `assign-work` job, to assign an issue to Copilot's coding agent. It isn't
  set, so a `squad:copilot` assignment fails with a message saying so.
- **`TEST_ENV`** (`ci`): ci.yml's `test` job, which `load_test_env.cs` reads. The job loads it only for a test project that opts in with
  `<UsesTestEnv>true</UsesTestEnv>` in its `.csproj` (`discover_tests.cs` emits the flag as `uses_test_env`, #118):
  only the tests whose subject is the UI, `UI.Tests.E2E` and `UI.Tests.Integration`. Every other project's job, such as
  `Workflows.Tests`, never has it in its environment. A unit test pins that set as a merge gate, not a block at run time: a PR that adds
  an opt-in runs with the secret in that PR's own CI run, and the pin fails the run, so the PR can't merge.
- **`SECURITY_AUDIT_TOKEN`** (`security-audit`): security-audit.yml's `audit` job (#9).

No workflow reads `ANTHROPIC_API_KEY` since #52's PR B, which moved the blog summary to `CLAUDE_CODE_OAUTH_TOKEN`.

## What each environment admits

- **`release`, `main` only.** GitHub checks every `pull_request` run against an environment as `refs/pull/<number>/merge`, a merged
  PR's `closed` run included. A probe merged throwaway PR #91 into a branch-limited environment's branch and was refused with
  `Branch "refs/pull/91/merge" is not allowed to deploy`. So release.yml runs on a push to main and on a dispatch from main, both with
  `GITHUB_REF` `refs/heads/main`, and finds the merged PR from the pushed commit. A test fails if a workflow with a job in `release` runs on
  `pull_request`, `pull_request_review` or `pull_request_review_comment`.
  - A squash merge's commit message holds every commit's message, so a skip marker in any of a PR's commits (`[skip ci]`, `[ci skip]`,
    `[no ci]`, `[skip actions]` or `[actions skip]`) starts no push run for its merge. That PR goes out with the next release run's sweep,
    or by a dispatch with its number.
  - pr-automerge.yml's `merge-when-ready` runs on a push to main, the schedule and a dispatch from main, all `refs/heads/main`, and on
    `workflow_run`. Its `workflow_run` runs, and squad-issue-assign.yml's `issues` runs, are documented as the default branch but unproven
    here. Its `if:` keeps `pull_request_target` out (#83): those runs go to `judge-pr-event`, which names no environment, so no environment
    can refuse them. From 2026-12-02, GitHub blocks `pull_request_target` in public repositories unless an Actions event policy allows it
    (pr-automerge.yml and dependabot-auto-merge.yml use it). GitHub's changelog of 2026-11-02 says a blocked run is created as failed,
    with an error annotation, and doesn't execute, and its failed check makes the PR unstable, which the sweeps don't merge.
  - A manual run dispatched from another branch is skipped by the job's `if:`.
- **`review`, PR merge refs only.** Claude Review runs on `pull_request`, which the probe above shows is checked as
  `refs/pull/<number>/merge`, and `review` admitted #81's own review run (one deployment, at e5bc315, while the PR was ready for review).
  A fork's PR and Dependabot's get no secrets, so the review skips with a notice.
- **`ci`, `main` and PR merge refs.** A push to main and every PR, a fork's or Dependabot's included, are admitted. A fork's PR gets no
  `TEST_ENV`. ci.yml dispatched from another branch is refused at its `test` job.

Every job that names an environment adds a deployment to it, which shows in the repository's Environments list. The `review` and `ci`
deployments come from a PR's own runs, so they also show on its timeline. `release`'s and `security-audit`'s run on main, and show on no PR's.
No environment has a required reviewer or a wait timer, so a deployment never waits for an approval.

## What the environments don't limit

- **A same-repository branch can read `review`'s and `ci`'s secrets.** A PR from a branch in this repository can edit a workflow, and its
  run on `refs/pull/<number>/merge` is admitted to both. That is by design and the same exposure as before: only people with push access
  can open such a branch.

No job a `pull_request_target` run can start names an environment or reads a secret but `GITHUB_TOKEN` (#83), and `EnvironmentSecretsTests`
fails when one does. Such a run handles any PR's event, a fork's included, and reads what the PR's author controls. pr-automerge's
`judge-pr-event` takes those runs: it judges the PR with `GITHUB_TOKEN` and leaves each call that needs `RELEASE_PR_PAT` (the merge,
update-branch, `@dependabot rebase` and adding `review:claude`) to `merge-when-ready`'s next run. Every type
of PR event it runs on also starts a workflow that `merge-when-ready`'s `workflow_run` trigger lists.
`disarm-auto-merge` takes the `pull_request_target` runs of `auto_merge_enabled` and `synchronize`, for same-repo PRs only
(its `if:` keeps a fork's out). It holds `contents: write` and `pull-requests: write`, which turning off auto-merge takes, names
no environment and reads no secret but `GITHUB_TOKEN`. It only turns off a person's auto-merge while the PR isn't ready to
merge (no clean AI review of the head, Claude's or Copilot's, or no final approval of the head; #175, #217), and does nothing else.

The split keeps the PAT out of `pull_request_target` runs, not away from the PR's data. `merge-when-ready` still reads what the PR's
author controls (title, body, labels, branch name, checks and reviews) through the API while it holds `RELEASE_PR_PAT`, on its
`workflow_run`, push, schedule and dispatch runs. That's accepted because it checks nothing out, so only main's script runs; its
expressions read only the event's name and ref, so none of that data becomes code; and each merge is pinned to the head SHA it judged.

## Rotating a secret

`gh secret set` without `--body` prompts for the value, so it stays out of the shell's history:

```sh
gh secret set RELEASE_PR_PAT --env release --repo mpaulosky/Auth0_Management
```

`CLAUDE_CODE_OAUTH_TOKEN` has two copies, one in `release` and one in `review`. Rotating it means setting both:

```sh
gh secret set CLAUDE_CODE_OAUTH_TOKEN --env release --repo mpaulosky/Auth0_Management
gh secret set CLAUDE_CODE_OAUTH_TOKEN --env review --repo mpaulosky/Auth0_Management
```

GitHub can't return a secret's value, so keep the new value at hand until both are set.
