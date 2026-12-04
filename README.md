# Auth0 Management

[![Build and Test Suite](https://github.com/mpaulosky/Auth0_Management/actions/workflows/ci.yml/badge.svg)](https://github.com/mpaulosky/Auth0_Management/actions/workflows/ci.yml)
[![CodeQL](https://github.com/mpaulosky/Auth0_Management/actions/workflows/codeql-analysis.yml/badge.svg)](https://github.com/mpaulosky/Auth0_Management/actions/workflows/codeql-analysis.yml)
[![.NET code metrics](https://github.com/mpaulosky/Auth0_Management/actions/workflows/code-metrics.yml/badge.svg)](https://github.com/mpaulosky/Auth0_Management/actions/workflows/code-metrics.yml)
[![Lint Markdown](https://github.com/mpaulosky/Auth0_Management/actions/workflows/lint-markdown.yml/badge.svg)](https://github.com/mpaulosky/Auth0_Management/actions/workflows/lint-markdown.yml)
[![Lint YAML](https://github.com/mpaulosky/Auth0_Management/actions/workflows/lint-yaml.yml/badge.svg)](https://github.com/mpaulosky/Auth0_Management/actions/workflows/lint-yaml.yml)

[![Codecov](https://img.shields.io/codecov/c/github/mpaulosky/Auth0_Management?logo=codecov)](https://codecov.io/gh/mpaulosky/Auth0_Management)
[![Latest release](https://img.shields.io/github/v/release/mpaulosky/Auth0_Management)](https://github.com/mpaulosky/Auth0_Management/releases/latest)
[![License](https://img.shields.io/github/license/mpaulosky/Auth0_Management)](https://github.com/mpaulosky/Auth0_Management/blob/main/LICENSE)
[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/11.0)

[![Open issues](https://img.shields.io/github/issues/mpaulosky/Auth0_Management)](https://github.com/mpaulosky/Auth0_Management/issues)
[![Closed issues](https://img.shields.io/github/issues-closed/mpaulosky/Auth0_Management)](https://github.com/mpaulosky/Auth0_Management/issues?q=is%3Aissue+is%3Aclosed)
[![Open PRs](https://img.shields.io/github/issues-pr/mpaulosky/Auth0_Management)](https://github.com/mpaulosky/Auth0_Management/pulls)
[![Closed PRs](https://img.shields.io/github/issues-pr-closed/mpaulosky/Auth0_Management)](https://github.com/mpaulosky/Auth0_Management/pulls?q=is%3Apr+is%3Aclosed)
[![Stars](https://img.shields.io/github/stars/mpaulosky/Auth0_Management)](https://github.com/mpaulosky/Auth0_Management/stargazers)

A Blazor Server app, run with Aspire, for the administrators of one Auth0 tenant. It signs in with Auth0 and, through the Auth0
Management API, will let an Admin view users and roles and assign or unassign roles for a user. It does not create, update or delete
users or roles ([ADR 0003](docs/adr/0003-scope-is-viewing-users-and-assigning-roles.md)).

The words used here (Auth0 tenant, M2M application, Role assignment, Local gate, and so on) are defined in [CONTEXT.md](CONTEXT.md),
and the decisions behind the design are in [docs/adr](docs/adr/README.md).

## Projects

| Project | What it is |
| --- | --- |
| `src/AppHost` | The Aspire AppHost: starts the UI and passes it the Auth0 settings |
| `src/UI` | The Blazor Server app, organized in feature slices under `Components/Features/` ([ADR 0005](docs/adr/0005-feature-slices-live-in-the-ui-project.md)) |
| `src/Domain` | The Shared Kernel: `Result<T>` and the application constants, with no dependencies ([ADR 0001](docs/adr/0001-shared-kernel-in-domain-project.md)) |
| `src/ServiceDefaults` | Aspire service defaults: health checks and OpenTelemetry ([ADR 0006](docs/adr/0006-servicedefaults-is-cross-cutting-aspire-wiring.md)) |
| `tests/*` | Architecture, unit, bUnit, integration, AppHost and Playwright E2E tests (xUnit v3) |

## Prerequisites

- **.NET SDK**: the version pinned in [global.json](global.json).
- **pnpm**: the version in the `packageManager` field of [package.json](package.json) (enable it with Corepack, or install that version).
  pnpm installs the Tailwind CSS CLI the UI build uses.
- **Aspire**: the AppHost runs with `dotnet run`; the Aspire CLI (`aspire run`) also works, and [aspire.config.json](aspire.config.json)
  points it at the AppHost. From Aspire 17, building a C# AppHost needs the Aspire CLI bundle (the dashboard and DCP)
  ([Aspire 17.0.0 release notes](https://github.com/microsoft/aspire/releases/tag/v17.0.0)): the AppHost sets
  `AspireCliInvocationMode` to `DnxPinned`, so the build always gets it through `dnx aspire.cli@<the AppHost's Aspire version>`,
  and needs `dnx` (in the .NET SDK's folder) on `PATH`. An installed [Aspire CLI](https://aspire.dev/get-started/install-cli/)
  is only for `aspire run`; the build never uses it. CI puts the SDK folder on `PATH` in `.github/ci/expose-dnx.sh`.
- **An Auth0 tenant** with a Sign-in application, and a Post-Login Action that adds the user's roles under your role claim namespace.

## First run

1. Install the Node packages from the lockfile, at the repo root:

   ```bash
   pnpm install --frozen-lockfile
   ```

2. Set the Auth0 settings in the UI project's user-secrets (the AppHost shares the same secrets store). Use your own values in place of
   the placeholders. Never put real values in `appsettings*.json`, source or docs
   ([ADR 0010](docs/adr/0010-auth0-settings-live-in-the-ui-user-secrets.md)).

   ```bash
   dotnet user-secrets set "Auth0:Domain" "<your-tenant-host>" --project src/UI
   dotnet user-secrets set "Auth0:ClientId" "<sign-in-app-client-id>" --project src/UI
   dotnet user-secrets set "Auth0:ClientSecret" "<sign-in-app-client-secret>" --project src/UI
   dotnet user-secrets set "Auth0:RoleClaimType" "<your-role-claim-namespace>" --project src/UI
   ```

   `Auth0:Domain` is the tenant's host only, with no scheme or path. The Management API work will add the M2M application's settings
   here too, with their own key names.

3. Build, run and test:

   ```bash
   dotnet build -warnaserror
   dotnet run --project src/AppHost/AppHost.csproj
   dotnet test
   ```

   `dotnet run` starts the Aspire dashboard, which links to the UI. To run one test project, pass it, for example
   `dotnet test --project tests/Architecture.Tests/Architecture.Tests.csproj`.

   The Playwright E2E tests need no separate browser install. Before they start, their fixture (`WebAppFixture`) installs Chromium
   through Playwright's own installer, which does nothing when Chromium is already there. So the first E2E run downloads Chromium,
   and the tests stop with an error saying so if the install takes longer than 10 minutes.

## After every pull

Run `pnpm install` at the repo root whenever a pull or an edit changes `pnpm-lock.yaml` or any `package.json`. pnpm is set to fail rather
than reinstall when the dependencies are stale, so until you do, `dotnet build` fails: `dotnet test` shows only an `MSB3073` error, and
`pnpm exec` shows `ERR_PNPM_VERIFY_DEPS_BEFORE_RUN` ([ADR 0011](docs/adr/0011-pnpm-fails-on-stale-dependencies.md)).

## Releases

Every PR merged to `main` is cut as a Release, except Dependabot PRs (a bump goes out in the next Release) and PRs whose title has the
`[skip-release]` marker, as the automated blog PRs do. `release.yml` adds a row here for each Release, with a link to its Blog post (see
[CONTEXT.md](CONTEXT.md)).

<!-- RELEASES_START -->

| Version | Date | Title | Blog post |
| ------- | ---- | ----- | --------- |
| [v0.0.117](https://github.com/mpaulosky/Auth0_Management/releases/tag/v0.0.117) | 2026-12-04 | fix(ci): Keep home paths in a PR body's prose and code blocks out of its release post | [Post](https://github.com/mpaulosky/Auth0_Management/blob/main/docs/blogs/2026-12-04-pr-370-fix-ci-keep-home-paths-in-a-pr-body-s-prose-and-code-blocks-out-of-its-release-post.md) |
| [v0.0.116](https://github.com/mpaulosky/Auth0_Management/releases/tag/v0.0.116) | 2026-12-04 | fix(scripts): Name a fix/ branch for an issue labelled type:bug | [Post](https://github.com/mpaulosky/Auth0_Management/blob/main/docs/blogs/2026-12-04-pr-384-fix-scripts-name-a-fix-branch-for-an-issue-labelled-type-bug.md) |
| [v0.0.115](https://github.com/mpaulosky/Auth0_Management/releases/tag/v0.0.115) | 2026-12-04 | fix(ci): Run the lint checks with the base's config, not the PR's | [Post](https://github.com/mpaulosky/Auth0_Management/blob/main/docs/blogs/2026-12-04-pr-369-fix-ci-run-the-lint-checks-with-the-base-s-config-not-the-pr-s.md) |
| [v0.0.114](https://github.com/mpaulosky/Auth0_Management/releases/tag/v0.0.114) | 2026-12-04 | chore(squad): Make Fable the team's default model | [Post](https://github.com/mpaulosky/Auth0_Management/blob/main/docs/blogs/2026-12-04-pr-361-chore-squad-make-fable-the-team-s-default-model.md) |
| [v0.0.113](https://github.com/mpaulosky/Auth0_Management/releases/tag/v0.0.113) | 2026-12-04 | fix(ci): Run main's copy of the change classifier and test discovery | [Post](https://github.com/mpaulosky/Auth0_Management/blob/main/docs/blogs/2026-12-04-pr-352-fix-ci-run-main-s-copy-of-the-change-classifier-and-test-discovery.md) |
| [v0.0.112](https://github.com/mpaulosky/Auth0_Management/releases/tag/v0.0.112) | 2026-12-04 | test(ci): Fail when a required check runs the PR's copy of a repo script | [Post](https://github.com/mpaulosky/Auth0_Management/blob/main/docs/blogs/2026-12-04-pr-356-test-ci-fail-when-a-required-check-runs-the-pr-s-copy-of-a-repo-script.md) |
| [v0.0.111](https://github.com/mpaulosky/Auth0_Management/releases/tag/v0.0.111) | 2026-12-04 | fix(ci): Stop check_gh_repo reading gh followed by a bracket as a gh command | [Post](https://github.com/mpaulosky/Auth0_Management/blob/main/docs/blogs/2026-12-04-pr-345-fix-ci-stop-check-gh-repo-reading-gh-followed-by-a-bracket-as-a-gh-command.md) |
| [v0.0.110](https://github.com/mpaulosky/Auth0_Management/releases/tag/v0.0.110) | 2026-12-04 | fix(tests): Stop tests writing an executable in the test host and then running it | [Post](https://github.com/mpaulosky/Auth0_Management/blob/main/docs/blogs/2026-12-04-pr-309-fix-tests-stop-tests-writing-an-executable-in-the-test-host-and-then-running-it.md) |
| [v0.0.109](https://github.com/mpaulosky/Auth0_Management/releases/tag/v0.0.109) | 2026-12-04 | fix(ci): Exempt no release block in a file that isn't UTF-8 | [Post](https://github.com/mpaulosky/Auth0_Management/blob/main/docs/blogs/2026-12-04-pr-348-fix-ci-exempt-no-release-block-in-a-file-that-isn-t-utf-8.md) |
| [v0.0.108](https://github.com/mpaulosky/Auth0_Management/releases/tag/v0.0.108) | 2026-12-04 | fix(tests): Bound ReleasePost scans by CPU time, not the wall clock | [Post](https://github.com/mpaulosky/Auth0_Management/blob/main/docs/blogs/2026-12-04-pr-318-fix-tests-bound-releasepost-scans-by-cpu-time-not-the-wall-clock.md) |

<!-- RELEASES_END -->

[All releases →](https://github.com/mpaulosky/Auth0_Management/releases)

## Contributing

- Every change is made on its own branch, in its own worktree off `main`; there is no `dev` branch
  ([ADR 0008](docs/adr/0008-no-dev-branch-and-worktrees-off-main.md)).
- Nothing is pushed until the local gate passes ([ADR 0009](docs/adr/0009-the-local-gate-mirrors-ci-on-every-push.md)). The repo's
  pre-push hook, `.github/hooks/pre-push`, runs it on every push once you set `git config core.hooksPath .github/hooks` in your clone.
  It refuses pushes to a protected branch (`main`, `preview`, `dev`), bad branch names, an unclean tree, a branch behind
  `origin/main`, and any push while a Squad sync hook could run in the clone
  ([ADR 0019](docs/adr/0019-squad-state-moves-to-the-orphan-backend.md)), then runs its steps in `.github/hooks/pre-push.d/`: the script tests, `prepare.sh`, `dotnet format`, the Release
  build with warnings as errors, every test including E2E, the 95% coverage check, markdownlint and yamllint
  ([ADR 0014](docs/adr/0014-auth0-management-owns-its-ci-hooks-and-checks.md)). Never skip it with `--no-verify`. The one
  exception is `scripts/squad-state-sync.sh`, which pushes the `squad-state` branch that way after its own scans
  ([ADR 0019](docs/adr/0019-squad-state-moves-to-the-orphan-backend.md)).
- The hook's opt-outs and opt-ins, all per clone:
  - `git config --local prepush.e2e false` leaves out the E2E tests (or `PREPUSH_E2E=0` for one push). Coverage below the threshold then
    only warns. CI runs E2E on every PR that changes code, and has no opt-out.
  - `git config --local prepush.actionlint true` and `git config --local prepush.zizmor true` turn on the optional workflow lints, which CI
    always runs.
- New behaviour is written test-first, red then green.
- [docs/PROCESS.md](docs/PROCESS.md) has the hook setup, the branch and worktree commands, and the commit, PR and release rules.
  [docs/CONTRIBUTING.md](docs/CONTRIBUTING.md) has the general guidelines.

## Licences

The project is under the [MIT License](LICENSE).

The tests use FluentAssertions 8, which Xceed licenses free for open-source and non-commercial use; commercial use needs a paid licence.
This project is non-commercial, so it uses FluentAssertions under those terms. Using it commercially would need a licence, or a switch
to another assertion library.
