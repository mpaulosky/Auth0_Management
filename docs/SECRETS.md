# Secrets

The workflows' secrets live in GitHub environments, not at repository level (#52). An environment's deployment branches limit which refs can
read its secrets, so a workflow on a branch or in a pull request can't reach a secret its ref isn't allowed. A job reads a secret only when it
names the environment that holds it. `GITHUB_TOKEN` is the one exception: GitHub issues it to every job, and no environment can hold it.

Until both of #52's pull requests have merged, the repository-level copies still exist too. The owner deletes them then, and reruns each job
below to show it reads its environment's copy.

| Environment | Deployment branches | Secrets |
| --- | --- | --- |
| `release` | `main` | `RELEASE_PR_PAT`, `CLAUDE_CODE_OAUTH_TOKEN`, `COPILOT_ASSIGN_TOKEN` (optional) |
| `review` | `refs/pull/*/merge` | `CLAUDE_CODE_OAUTH_TOKEN` |
| `ci` | `main`, `refs/pull/*/merge` | `TEST_ENV` |
| `security-audit` | `main` | `SECURITY_AUDIT_TOKEN` |

`EnvironmentSecretsTests` in `tests/Scripts.Tests.Unit/Ci/` holds the same map. It fails when a job reads a secret its environment doesn't hold,
reads one outside any environment, or names an environment through an expression. Change both together.

## Who reads each secret

- **`RELEASE_PR_PAT`** (`release`):
  - release.yml's `release` job, to push the tag
  - release.yml's `docs` job, to push the blog branch and open its PR
  - backfill-blog-posts.yml's `backfill` job, the same for the backfill PR
  - pr-automerge.yml's `merge-when-ready` job, for the calls that must start a workflow or come from a person
  - code-metrics.yml's `publish` job, to open the metrics PR
- **`CLAUDE_CODE_OAUTH_TOKEN`**:
  - claude-review.yml's `review` job, from `review`
  - from `release`: nothing yet. #52's PR B moves the release blog summary to it.
- **`COPILOT_ASSIGN_TOKEN`** (`release`): squad-issue-assign.yml's `assign-work` job, to assign an issue to Copilot's coding agent. It isn't
  set, so a `squad:copilot` assignment fails with a message saying so.
- **`TEST_ENV`** (`ci`): ci.yml's `test` job, which `load_test_env.cs` reads.
- **`SECURITY_AUDIT_TOKEN`** (`security-audit`): security-audit.yml's `audit` job (#9).

release.yml's `docs` job and backfill-blog-posts.yml's `backfill` job still read `ANTHROPIC_API_KEY`, which isn't set anywhere, so their posts
have no AI summary. PR B removes those reads.

## What each environment admits

- **`release`, `main` only.** release.yml runs on a merged PR's `pull_request: closed` event, whose `GITHUB_REF` is `refs/heads/main`.
  The first release after the change confirms it. If the ref were anything else, the jobs would be refused and the release would fail, not
  run without the limit.
  pr-automerge.yml's triggers (push to main, `pull_request_target`, `workflow_run`, the schedule) and squad-issue-assign.yml's `issues` trigger
  all run with `refs/heads/main` too. A manual run dispatched from another branch is refused.
- **`review`, PR merge refs only.** Claude Review runs on `pull_request`, whose `GITHUB_REF` is `refs/pull/<number>/merge`. A fork's PR and
  Dependabot's get no secrets, so the review skips with a notice.
- **`ci`, `main` and PR merge refs.** A push to main and every PR, a fork's or Dependabot's included, are admitted. A fork's PR gets no
  `TEST_ENV`. ci.yml dispatched from another branch is refused at its `test` job.

Every job that names an environment adds a deployment to it, which shows in the repository's Environments list and on a PR's timeline. No
environment has a required reviewer or a wait timer, so a deployment never waits for an approval.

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
