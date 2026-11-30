# Auth0 Management: integration plan

- **Author:** Mal (Lead / Architect)
- **Date:** 2026-11-28
- **Status:** Approved. The user answered the open questions and approved D4 to D12 on 2026-11-28 (see [Decisions](#10-decisions)).
  Only the Auth0 scope questions remain, deferred to the Auth0 phase (section 11).
- **Updated:** 2026-11-28, for the later decisions that make the repo self-contained: the Baseline is copied once and owned here, a slim
  repo-owned pre-push hook replaces the Template's gate script, E2E runs by default, `check-coverage.sh` fails without a threshold,
  `release.yml` is kept (option A), and the script tests are ported here ([ADR 0014](../adr/0014-auth0-management-owns-its-ci-hooks-and-checks.md)).
- **Updated:** 2026-11-29, for progress since then. As of `main` at `f88a352`: phases 1, 2, 3 and 5 are merged in #11
  (`60da47c`), the script-test port in #13 (`b071067`), and the markdownlint-cli2 0.24.2 bump in #17 (`f88a352`); this plan (#15)
  and phase 4 (#16) are open PRs. `main` and every phase branch except `chore/fix-pnpm-workspace` were pushed on 2026-11-29.
  Phase 1's commits are in phase 2 and reached `main` in #11 (section 12.1).
  The pre-push hook gained more default-on steps, including an interim pytest step (section 6.2). The pytest suites
  move to xUnit v3 under issues #2 to #8, once phases 1 to 6 have merged; the port, the other precondition, merged in #13.
- **Scope:** Planning only. This document is the only file the review created.

The Fact Checker has checked the .NET 11, C# 15, Aspire 17, Auth0 SDK and scope, zizmor and FluentAssertions claims (2026-11-28),
and the plan uses their results. Claims still marked **(to verify)** have not been checked.

## 1. Summary

The app is a working Aspire 13.6 Blazor Server app with Auth0 sign-in, an Admin role policy, Tailwind CSS v4 and a strong test suite
(about 660 tests, 99.3% line coverage over the non-E2E projects). It was generated from the `Blazor-Server` template and then lost some of
the files that template relies on, and the repo-ci-baseline was only partly applied. The result:

1. **A fresh checkout does not build**: the pnpm workspace does not include `src/UI`, so the Tailwind CLI is never installed (F1).
2. **CI would fail on its first run**: the workflows call 25 scripts and hooks that are not in the repo (F6), and `prepare.sh` is one of them (F2).
3. **The project targets .NET 10, not .NET 11**: `net10.0` and C# 14, built by the .NET 11 SDK (F3). Fixed in #108, merged as `dad02bf`:
   the projects target `net11.0`, with C# 15 by default.
4. **Three tests fail**: one architecture test needs the missing `CONTEXT.md` (F4), and two E2E tests time out (F5).
5. **There was no local gate**: no hooks and no local checks, and `origin` was added but empty (F7). Phase 2 added the gate, and `main`
   was pushed on 2026-11-29.
6. **Squad and the repo-ci-baseline overlap**: on branch names, `.gitignore` ownership and workflow linting (section 4.2).

No Management API code exists yet. The users-and-roles feature starts from a clean slate (section 9), and it comes last: the user decided that
Auth0 integration waits until all other work in this plan is done.

Decided: no `dev` branch (all work in worktrees branched off `main`, under `../Auth0_Management-worktrees/`), a public repo at
`github.com/mpaulosky/Auth0_Management` (pushed on 2026-11-29, once the gate existed), Squad's GitHub workflows kept and hardened,
the Baseline copied in once by hand and owned here (nothing re-applied from the Template, nothing run from outside the repo), a slim
repo-owned pre-push hook with E2E on by default, .NET 11 / C# 15 and Aspire 17 before feature work, 95% coverage enforced by the repo's
`check-coverage.sh`, `release.yml` kept as it is (option A), new `CONTEXT.md` and ADRs, Auth0 settings in user-secrets, and a
users-and-role-assignment-only scope.

## 2. Current state

### 2.1 Inventory

| Project | Kind | References | Notes |
| --- | --- | --- | --- |
| `src/AppHost` | Aspire AppHost (`Aspire.AppHost.Sdk/13.6.5`) | UI, Domain (not a resource) | Auth0 parameters from config (`Auth0:*`), secret for ClientSecret; shares UI's `UserSecretsId` |
| `src/ServiceDefaults` | Aspire shared project | OpenTelemetry 1.21.0 | Health, OTLP, resilience defaults |
| `src/Domain` | Class library (shared kernel) | none | `Result`/`Result<T>`, `ResultErrorCode`, `ApplicationConstants` |
| `src/UI` | Blazor Server (interactive server) | Domain, ServiceDefaults; Auth0.AspNetCore.Authentication 1.12.0, FluentValidation 12.2.0 | Feature slices under `Components/Features/` |
| `tests/Domain.Tests.Unit` | xUnit v3 | Domain | 30 tests |
| `tests/Architecture.Tests` | xUnit v3 + NetArchTest 1.3.2 | Domain, ServiceDefaults, UI | 129 tests: layering, CPM, Aspire config, Tailwind class rules |
| `tests/UI.Tests.Unit` | xUnit v3 + bUnit 2.15.2 + NSubstitute 6.2.0 | UI | 391 tests: components, handlers, validators, CSS |
| `tests/UI.Tests.Integration` | xUnit v3 + `WebApplicationFactory` | UI | 89 tests: endpoints, auth policy, cookies, secret leaks, health |
| `tests/AppHost.Tests.Integration` | xUnit v3 + Aspire.Hosting.Testing 13.6.5 | AppHost, Domain | 5 tests: resource startup, launch profiles, role-claim forwarding |
| `tests/UI.Tests.E2E` | xUnit v3 + Playwright 1.64.1 over the AppHost | AppHost, Domain | 16 tests: auth links, navigation, theme, palette, styling |

The build and tooling files are `Auth0_Management.slnx`, `global.json` (SDK `11.0.100`, `latestMinor`, Microsoft Testing Platform runner),
`Directory.Build.props` (`net10.0`, `LangVersion 14.0` at review time, and `net11.0` with no `LangVersion` since #108 merged as `dad02bf`;
`AnalysisMode All`, warnings as errors, XML docs) and `Directory.Packages.props`
(CPM with transitive pinning).
The rest are `NuGet.config` (nuget.org only, with source mapping), `aspire.config.json`, `GitVersion.yml` (Mainline), `codecov.yml`,
root `package.json` (markdownlint-cli2 0.24.2 as of `main` at `f88a352`, after #17; 0.24.0 at review time; pnpm 12.6.0),
`src/UI/package.json` (`@tailwindcss/cli ^4.3.5`) and the lint configs.

Auth0 today is **sign-in only**: OIDC authorization-code flow through `Auth0.AspNetCore.Authentication`, a cookie session with tokens not saved,
`RoleClaimsTransformation` mapping a custom role claim to `ClaimTypes.Role`, and an `AdminOnly` policy (role `Admin`) guarding `AdminPage`.
`Auth0Options` is validated on start. No Auth0 Management API package or code exists.

### 2.2 Toolchain on this machine

| Tool | Version found | Notes |
| --- | --- | --- |
| .NET SDK | 10.0.404, 11.0.100 | Runtimes 10.0.15 and 11.0.0 (Microsoft.NETCore.App and AspNetCore.App) |
| node / pnpm | v24.22.3 / 12.6.0 | `corepack` not on `PATH` |
| markdownlint-cli2 | 0.23.3 global, 0.24.0 via `pnpm exec` (0.24.2 as of `main` at `f88a352`, after #17) | The gate must use the pinned one |
| yamllint | 1.38.0 | |
| actionlint | 1.7.12 | Same as CI's pin |
| zizmor | 1.33.1 | CI pins 1.30.1 |
| shellcheck, shfmt, ruff, uv | present | At review time, needed only by the Template's gate, which this repo doesn't use. Since 2026-11-28 the hook's `72-shellcheck`, `74-shfmt` and `76-ruff` steps run the first three (section 6.2) |
| Docker | running | Not needed by the current AppHost, which has project resources only |
| Playwright browsers | chromium 1234/1243/1248 cached | |
| Git | repo on `main`, one commit `b11a06f`, **no remote**, no `core.hooksPath` | At review time. Since then `origin` has been added (phase 0a), first pushed on 2026-11-29, after phase 2 added the gate |

### 2.3 Build, test and lint results

The build in the checkout fails (F1), so the tests ran in a scratch copy in the system temp folder, outside the repo, with one change:
`pnpm-workspace.yaml` got `packages: [src/UI]` and `allowBuilds: {'@parcel/watcher': false}`, followed by `pnpm install`.

| Command | Where | Outcome |
| --- | --- | --- |
| `dotnet build Auth0_Management.slnx -warnaserror` | checkout | **Failed**: `UI.csproj(72,3): The Tailwind CSS CLI isn't installed in src/UI/node_modules` |
| `pnpm install` with only `packages: [src/UI]` added | scratch | **Failed**: `ERR_PNPM_IGNORED_BUILDS` for `@parcel/watcher@2.6.0` |
| `dotnet build Auth0_Management.slnx -warnaserror` | scratch, after the fix | Succeeded, 0 warnings |
| `dotnet test --project tests/Domain.Tests.Unit/...` | scratch | 30/30 passed |
| `dotnet test --project tests/Architecture.Tests/...` | scratch | **128/129**: `ReleaseDomainTermTests.ContextMarkdown_ReleaseTerm_IsDefined`, `Could not find file '<root>/CONTEXT.md'` |
| `dotnet test --project tests/UI.Tests.Unit/...` | scratch | 391/391 passed |
| `dotnet test --project tests/UI.Tests.Integration/...` | scratch | 89/89 passed |
| `dotnet test --project tests/AppHost.Tests.Integration/...` | scratch | 5/5 passed (17 s) |
| `dotnet test --project tests/UI.Tests.E2E/...` | scratch | **14/16**: `HomeDiagnosticsTests` `Home_Loaded_HasNoConsoleErrors` and `Home_Loaded_HidesReconnectModal` fail, reproducibly |
| `dotnet test ... --coverage --coverage-output-format cobertura` (Domain, UI unit, UI integration, AppHost) | scratch | Merged line coverage 877/883 = **99.3%** (AppHost, Domain, ServiceDefaults 100%; UI 99.2%) |
| `dotnet format Auth0_Management.slnx --verify-no-changes --no-restore` | scratch | Clean (exit 0) |
| `pnpm exec markdownlint-cli2 "**/*.md"` | checkout | **2 errors** in `CLAUDE.md`: MD041 (first line `## Squad`), MD013 (361 characters) |
| `yamllint -c .yamllint.yml .` | checkout | Clean |
| `actionlint` | checkout | Clean |
| `zizmor --offline --min-severity medium .github/workflows` | checkout | **1 high, 4 medium**, all in Squad workflows (F8) |

The two failing E2E tests both fail with `Timeout 30000ms exceeded ... navigating to "http://localhost:<port>/", waiting until "networkidle"`.
The UI's lines left uncovered are one line each in `Button.razor`, `Badge.razor`, `Card.razor` and `PaletteExtensions.cs`, and two in
`RoleClaimsTransformation.cs`.

Side effect of the review: the failed checkout build ran its own `pnpm install --frozen-lockfile`, which created a root `node_modules/`
(git-ignored). The review removed it afterwards, and no tracked file changed.

### 2.4 Findings

| ID | Severity | Finding | Fix (owner) |
| --- | --- | --- | --- |
| F1 | Blocker | `pnpm-workspace.yaml` has no `packages:` list, and `pnpm-lock.yaml` has only the `.` importer, so `pnpm install` never installs `@tailwindcss/cli` into `src/UI`. `src/UI/node_modules/@tailwindcss/cli` is a dangling symlink to a `4.3.3` store entry, an older version than the `^4.3.5` the project asks for. pnpm 12 also needs an explicit `allowBuilds` entry for `@parcel/watcher`. | Add `packages: [src/UI]` and `allowBuilds`, regenerate the lockfile, add a test that the lockfile has a `src/UI` importer (Zoe, Simon) |
| F2 | Blocker (CI) | With `CI=true` the UI skips `EnsurePnpmPackages` and expects `.github/ci/prepare.sh` to install pnpm packages. The script is missing. | Seed `prepare.sh`: `corepack enable pnpm` (or `pnpm/action-setup`), `pnpm install --frozen-lockfile` and the Tailwind CLI check, for `build` and every `test` job. The pre-push hook's prepare step calls the same script (section 6.3) (Zoe) |
| F3 | High | **Framework mismatch.** `global.json` pins SDK 11.0.100, but `Directory.Build.props` targets `net10.0` with `LangVersion 14.0`, and the ASP.NET test packages are 10.0.15, so the output lands in `bin/Debug/net10.0`. The user's stack is .NET 11 / C# 15. On CI, `setup-dotnet` with `global-json-file` installs the 11 SDK; whether that image also has a 10.0 runtime for the `net10.0` test executables is unverified **(to verify)**. The Template's `global.json` uses `rollForward: latestPatch`, but this repo has `latestMinor` (drift). | **Approved (D8), facts checked:** .NET 11 is GA (SDK 11.0.100, runtime 11.0.0, released 2026-11-10) and is an STS release; C# 15 is the default language for `net11.0`, so drop the explicit `LangVersion`. Retarget to `net11.0` and bump the `Microsoft.AspNetCore.*` pins to 11.0.0. **Aspire 13.6.5 has no `net11.0` target**, so this also needs Aspire 17.0.0 (released 2026-11-18), which moved first, on its own, in #24 (phase 6a, D12, [ADR 0015](../adr/0015-aspire-17-moves-before-the-net-11-retarget.md)); the retarget is phase 6 (Kaylee, Zoe). **Fixed in #108**, merged as `dad02bf`: `net11.0`, C# 15 by default, the `Microsoft.AspNetCore.*` 11.0.0 packages and `TargetFrameworkTests` |
| F4 | High | `CONTEXT.md` is missing, so an architecture test fails. Also missing: `README.md`, `docs/README.md`, `docs/adr/0001-*`, `0002-*`, `0005-*`, `docs/plans/palette-tint.md`, `ui-restyle.md`, `sandcastle-workflow.md`, `docs/index.html`, which source comments and tests refer to. | **Decided (Q7):** write a new `CONTEXT.md` (including the Release term the test pins) and new ADRs for Auth0_Management, not template restores; then fix or retire the references to the missing files (Mal, Scribe) |
| F5 | High | 2 E2E tests time out waiting for `networkidle` on Home. This reproduces every run on this machine. Blazor Server keeps a live circuit connection, so `networkidle` may never settle, but the root cause has not been diagnosed. | Diagnose (systematic-debugging), then wait on a specific condition (the Blazor-started marker or a locator) instead of `networkidle` (Simon) |
| F6 | Blocker (CI) | The Baseline was applied only in part. Workflows call files that do not exist: `.github/scripts/{detect_changes,discover_tests,load_test_env,draft_release,release_queue,post_claude_review,backfill_blog_posts}.py`, `.github/scripts/tests/`, `.github/hooks/{pre-commit,pre-push}` and their tests, `scripts/{gate,check-branch-name,check-pr-title}.sh` and their tests, `.github/ci/{prepare.sh,coverage-threshold}` and the config folder `sandcastle.yml` reads. Also missing are `.github/dependabot.yml` (while `dependabot-auto-merge.yml` exists), the PR template, the issue templates and `docs/PROCESS.md`. | Copy the Baseline in once, by hand, and own it here (D11 as superseded): restore the files `ci.yml` calls first (section 6.3); see section 4.2 for the Squad conflict. The C# scripts are kept and their Python copies dropped (Zoe) |
| F7 | High | No `origin` remote, no `core.hooksPath`, no hooks. Nothing enforces "pass locally before push" yet. | **Partly done (phase 0a):** the public repo `github.com/mpaulosky/Auth0_Management` exists and `origin` is added. Phase 2 added the hooks and sets `git config core.hooksPath .github/hooks`; `main` and every phase branch except `chore/fix-pnpm-workspace` were pushed on 2026-11-29, phase 1's commits are in phase 2, and phase 2 merged in #11 (Zoe) |
| F8 | Medium | The Squad workflows are excluded from yamllint and markdownlint but not from actionlint and zizmor. zizmor reports `dangerous-triggers` (high) for `pull_request_target` in `squad-heartbeat.yml:16`, and `artipacked` (medium) in `squad-heartbeat.yml:32`, `squad-issue-assign.yml:34`, `squad-triage.yml:17` and `sync-squad-labels.yml:22`. The `Lint Actions` zizmor job would fail. | **Decided (Q2, D2):** keep the Squad workflows and harden them until zizmor passes: replace or guard `pull_request_target`, set `persist-credentials: false` on checkout, least-privilege `permissions:`, pinned action SHAs. Fix rather than ignore: add `persist-credentials: false` to the 4 checkouts (3 are pinned at `actions/checkout` v4; consider bumping them), and switch `squad-heartbeat` from `pull_request_target` to `pull_request`, or keep it with a branch filter plus a repository guard (`github.repository == ...`) and never check out PR code. Only a finding that can't be fixed goes in `.github/zizmor.yml` (`rules: <id>: ignore: [file.yml:line]`), each with a reason (Zoe) |
| F9 | Medium | `CLAUDE.md` (Squad-generated) fails markdownlint MD041/MD013. | Add `CLAUDE.md` to the markdownlint ignores as Squad-owned, or rewrite it with an H1 and wrapped lines, if `squad upgrade` leaves it alone **(to verify)** (Zoe) |
| F10 | Medium | Template leftovers: `Solution Name : Blazor-Server` headers in about 40 files, `ApplicationConstants.AppName = "Blazor Server"`, `Auth0Options.DefaultRoleClaimType = "https://blazor-server-template/roles"`, `src/Domain/README.md` talking about the "Template" and "Generated App". | **Approved (D10):** one rebrand chore after the baseline is green. The role claim namespace is not replaced by another hard-coded URL: the template default is removed, and the value comes from configuration (user-secrets) (Wash, Kaylee) |
| F11 | Medium | The `.gitignore` written for the baseline commit covers `bin/`, `obj/`, `TestResults/`, `node_modules/` and `.env*`, but not `.aspire/`, `.claude/settings.local.json`, `.claude/scheduled_tasks.lock`, the Template's security-review folder (with its README kept), `.pnpm-store/`, `.nuget/`, `.dotnet/`, `*.binlog`, `*.log`, `artifacts/`, `__pycache__/`, `*.pyc`, `.pytest_cache/`, `*.DotSettings.user`, `.tmp-test-results/`, `docs/coverage/` or `!.env.example`. | Take the Template `.gitignore` once, in phase 2, with a Squad block added. It is this repo's file from then on; nothing re-applies it (Zoe). Phase 2 then dropped the security-review folder and its rule: it recorded a review script this repo doesn't have |
| F12 | Low | The empty `TestResults/` folder at the root is now ignored, but still on disk. | Delete it locally (anyone) |
| F13 | Low | `.directory` (KDE) was on disk but is ignored now. `.vscode/settings.json` (Squad's `chat.newSession.defaultMode`) is committed. | Keep `.vscode/settings.json`: the Baseline `.gitignore` allows it |
| F14 | Low | `.github/ci/coverage-threshold` is missing, so CI falls back to 80%, far below the measured 99.3%. | Seed the threshold at 95 (approved, D6); the repo's `check-coverage.sh` replaces CI's inline check and fails with no threshold file, so there is no default (Zoe, Simon) |
| F15 | Info | FluentAssertions 8.11.0 prints Xceed's licence notice. FluentAssertions 8 (Xceed) is free for open-source and non-commercial use and needs a paid licence for commercial use; the package sets `requireLicenseAcceptance=true` (checked by the Fact Checker). | **Decided (Q5), confirmed:** the repo is public and non-commercial, so keeping FluentAssertions is fine. Record the licence terms, and the condition that commercial use would need a licence, in `CONTEXT.md` or `README.md` (phase 3) |
| F16 | Info | No committed secrets found. The only secret-like literal is the placeholder client secret in `tests/UI.Tests.Integration/Fixtures/UiWebApplicationFactory.cs`. `SecretLeakTests` already guard the rendered output. | None |

## 3. Baseline commit (done)

The baseline commit exists: `b11a06f chore: initial commit of Aspire Blazor app, tests, and Squad tooling` (390 files). The coordinator made it
at the user's request, with `docs/` left out. Worktrees can branch from `main` now.

There is **no `dev` branch** (user decision). `main` is the only long-lived branch, and every change is made in a git worktree on a short-lived
branch cut from `main`. The Squad dev-first workflow and its `squad/` branch prefix do not apply to this repo.

Follow-ups for that commit:

1. Check that nothing generated slipped in: `git ls-files | grep -E '(^|/)(bin|obj|node_modules|TestResults)/'` is empty today (checked).
2. Do not amend or rewrite `b11a06f` now that `origin` exists. Every later change goes through a worktree branch off `main` and a PR.
3. This plan goes in on its own `chore/` branch (`chore/integration-plan`), cut from `main` on 2026-11-29. It was pushed on 2026-11-29,
   once phase 2's gate existed, together with every other phase branch except `chore/fix-pnpm-workspace`, and is PR #15.

## 4. Integration of the added files

### 4.1 Per-file verdicts

| Path | Verdict | Action |
| --- | --- | --- |
| `src/`, `tests/`, `Auth0_Management.slnx`, `Directory.*.props`, `NuGet.config`, `aspire.config.json` | Keep | Fix F1, F3, F4 in their own PRs |
| `global.json` | Keep, fix | Align `rollForward` with the Template's `latestPatch` in phase 2; keep the MTP runner block |
| `.editorconfig`, `.markdownlint-cli2.jsonc`, `.yamllint.yml`, `codecov.yml` | Keep (copied once, owned here) | The Squad ignores are ordinary local config; nothing overwrites them (D11 as superseded) |
| `.gitignore` | Fix | F11 |
| `.gitattributes` | Keep | Squad `merge=union` rules. Add the Baseline line-ending rules if the Template has any **(to verify)** |
| `GitVersion.yml` | Remove | Nothing references it; removed in phase 2 |
| `LICENSE` | Keep | Copied with the Baseline; it stays as it is |
| `package.json`, `pnpm-workspace.yaml`, `pnpm-lock.yaml` | Keep, fix | F1. Do not merge in the Template Seed's `allowBuilds: {esbuild: false}`: `sandcastle.yml`'s runner is not adopted (D4) |
| `src/UI/package.json`, `src/UI/.gitignore`, `src/UI/.editorconfig` | Keep | `wwwroot/css/app.css` stays generated and ignored |
| `.github/workflows/ci.yml`, `lint-*.yml`, `codeql-analysis.yml`, `code-metrics.yml`, `pr-title.yml` | Keep | They work once the Baseline scripts exist (F6) |
| `.github/workflows/release.yml`, `backfill-blog-posts.yml` | Keep as they are (D5, option A) | Release per merge (except `[skip-release]` and Dependabot PRs), `semver:`/`release:` labels, the release-notes blog PR, and the C# release scripts, tested in `tests/Scripts.Tests.*`. Phase 2 adds `docs/index.html`, `docs/blogs/README.md` and `docs/.nojekyll`; phase 3 adds the README Releases markers. Live after phase 8 |
| `pr-automerge.yml`, `claude-review.yml`, `dependabot-auto-merge.yml` | Keep, defer (D5) | They need `origin`, secrets and repo settings, applied by a script or `gh` commands in this repo. They stay off in effect until the first green PR on `origin` (phase 8) |
| `owned-files.yml`, the Owned-files check script and its tests, the Owned logic in `check_gh_repo.py` | Remove | There is no Owned-file list or check: the copy is owned here (D11 as superseded) |
| The Python copies `release_queue.py`, `draft_release.py`, `release_post.py`, `backfill_blog_posts.py`, and `post_claude_review.py` with its tests | Remove | No workflow runs them; the C# scripts are the ones used and tested |
| `.github/workflows/sandcastle.yml` | Remove (D4) | The config folder it reads doesn't exist, and D4 doesn't adopt it for now |
| `.github/workflows/squad-*.yml` (including `squad-label-enforce.yml`, added in phase 5), `sync-squad-labels.yml` | Keep, harden (D2) | The user wants Squad's GitHub issue triage. Fix the zizmor findings (F8) and check that nothing assumes a `dev` branch or `squad/` branches |
| `.github/agents/squad.agent.md`, `.github/skills/**`, `.github/copilot-instructions.md` | Keep as tooling | Squad-owned and already excluded from markdownlint. The Baseline's copilot-review sync generates `copilot-instructions.md` only when a code-review skill exists, so check for a clash (to verify) |
| `.squad/**`, `.claude/agents/**`, `.claude/settings.json`, `.claude/.squad-*.json`, `.mcp.json`, `.copilot/mcp-config.json`, `CLAUDE.md` | Keep as tooling | Squad state and agent wiring; committed. Runtime state is ignored. `CLAUDE.md` needs F9 |
| `.vscode/settings.json` | Keep | |
| `TestResults/`, `.directory` | Ignore and delete locally | F12, F13 |

### 4.2 Squad and the repo-ci-baseline together

Both want to own the same things. The `repo-ci-baseline` skill says to run `remove-squad` before Standardizing, and
`apply.sh --dry-run` reports the conflict: "squad is still installed". The user chose Squad for this project, so this plan keeps Squad as the
**agent orchestration layer** and adopts the Baseline as the **repository process layer**. These rules apply (all decided):

| Topic | Squad default | Baseline | Rule |
| --- | --- | --- | --- |
| Branch names | `squad/{issue}-{slug}` from `dev` (`.github/skills/git-workflow`) | `feature/`, `fix/`, `hotfix/{issue}-{slug}`, `chore/{slug}` from `main`; `squad/` retired | **Decided (D1): Baseline, no `dev` branch.** All work is in worktrees branched off `main`. Record a Squad decision overriding the git-workflow skill. There is no `dev` or `insiders` branch here |
| Worktrees | `.claude/worktrees/` or Squad's worktree mode | `../Auth0_Management-worktrees/<branch-with-dashes>` via `scripts/work-issue.sh` | **Decided (D9): Baseline location** (section 7). Phase 1 is the one exception: it was already running under `.claude/worktrees/` |
| Team state in worktrees | worktree-local or main-checkout strategy | n/a | **Decided (D9): main-checkout** for `.squad/` (one session at a time writes decisions), with agents resolving TEAM ROOT to the primary checkout |
| GitHub workflows | `squad-heartbeat`, `squad-triage`, `squad-issue-assign`, `sync-squad-labels` | Not part of the Baseline | **Decided (D2): keep and harden.** The user wants Squad's GitHub issue triage. Fix them until actionlint and zizmor pass (F8) |
| Lint ignores | `.squad/**`, `.github/skills/**` and the rest excluded | Configs copied once into this repo | **Decided (D11, as superseded):** the Squad ignores are ordinary local config in this repo's own configs; nothing re-applies them |
| `.gitignore` | Squad block | Copied once | Template file plus the Squad block, owned here (F11) |

Standardize mechanics: `apply.sh` refuses while Squad is installed. The options were:

1. **Copy by hand**: copy the missing files listed by `apply.sh --dry-run` into a `chore/standardize-baseline` worktree, and keep
   the Squad ignores.
2. **Teach the Template about Squad**: change `apply.sh` in the Factory so that it skips Squad paths instead of refusing.
   This is work outside this repo.
3. **Remove Squad** (the Baseline's default). Rejected: the user keeps Squad, including its GitHub workflows (D2).

**Decided (D11, as superseded on 2026-11-28):** option 1, once. The copied files are this repo's own from then on: there is no Apply,
first or repeated, no Owned-file check and no Factory issue ([ADR 0014](../adr/0014-auth0-management-owns-its-ci-hooks-and-checks.md)).

## 5. Test gap analysis

Coverage is already very high, so the gaps are **broken or missing tests**, **untested behaviour paths** and **tests for things not built yet**.
The priorities: P0 blocks the gate, P1 is the next increment, P2 is good hygiene.

| Project | Gap | Priority |
| --- | --- | --- |
| Architecture.Tests | `ReleaseDomainTermTests` fails without `CONTEXT.md` (F4) | P0 |
| UI.Tests.E2E | Two `HomeDiagnosticsTests` time out on `networkidle` (F5) | P0 |
| Architecture.Tests | No test pins the pnpm workspace (a `src/UI` importer in `pnpm-lock.yaml`, and `pnpm-workspace.yaml` listing `src/UI`), which is the regression in F1 | P0 |
| Architecture.Tests | No test pins `TargetFramework` and `LangVersion` to the SDK major in `global.json`, which is the drift in F3. **Done:** `TargetFrameworkTests` came with #108 (`dad02bf`) | P1 |
| UI.Tests.Unit | `RoleClaimsTransformation`: two uncovered lines (malformed JSON array, or empty elements, by inspection) | P1 |
| UI.Tests.Unit | `Button`, `Badge`, `Card`: one uncovered branch each (an enum default or fallback arm, by inspection); `PaletteExtensions`: one line | P2 |
| UI.Tests.Unit / Integration | `AuthenticationFeature`, `PaletteFeature`, `ThemeFeature` (DI registration) and `RepositoryLink` have no tests named after them; they are covered only indirectly through the factory | P2 |
| AppHost.Tests.Integration | No test that `auth0-client-secret` is a secret parameter, and none that the AppHost fails clearly when a parameter is missing | P1 |
| AppHost.Tests.Integration | A Management API M2M parameter set does not exist yet (section 9). Its forwarding tests come with slice S0 | P1 (with S0) |
| UI.Tests.E2E | Signed-in flows (Admin page, Profile, role-gated nav) are not covered end to end, because E2E runs with a placeholder tenant. Add a test-only auth scheme or a fake OIDC server for E2E **(design to agree)** | P1 |
| Domain.Tests.Unit | Complete for the current kernel. New domain types for users and roles (ids, paging, role assignment results) come with S1 to S5 | with slices |
| (new) Management API adapter | No tests, since there is no code yet. Contract tests against a fake `IUsersClient`/`IRolesClient`, plus opt-in tests against a real dev tenant, come with S0 | with slices |
| CI and release scripts | The hook and shell-script tests come with phase 2. The C# scripts' tests (`detect_changes`, `discover_tests`, `load_test_env`, `check_central_pins` and the release and blog scripts) are ported from the Factory: 1427 xUnit tests into `tests/Scripts.Tests.Unit`, and 384 parity cases, one folder each under `.github/scripts/parity/` across the nine scripts, which `tests/Scripts.Tests.Integration` runs as CLI tests (process-based, with a fake `gh`), renamed to `Method_Scenario_Expected`. Tests that read the Template's gate script or assume the Owned model are dropped or rewritten. The scripts stay out of the coverage figure (D6). **Done:** merged in #13 (`b071067`), approved through `91a723a`, reviewed head `42ea885`. As of `main` at `f88a352`, all 1427 `Scripts.Tests.Unit` tests and all 396 `Scripts.Tests.Integration` tests pass, the 396 being one test per parity case (384) plus 12 tests of the parity harness (section 12.1) | phase 2 |

Coverage policy: keep line coverage at 95% or more (D6). Each slice also checks its own new files reach 100% line coverage on the code it adds,
the same way this review merged the Cobertura files (an agent check, not a CI rule).

## 6. Local quality gate (the pre-push hook)

### 6.1 Design

**Updated 2026-11-28.** The local gate is a slim, repo-owned `.github/hooks/pre-push` with a directory of steps, replacing the Template's gate
script, which this repo doesn't use or keep. Everything it runs lives in this repo and has its own tests, and nothing is called from outside
the repo or downloaded at push time ([ADR 0014](../adr/0014-auth0-management-owns-its-ci-hooks-and-checks.md)). All the pieces below were
copied in once or written here, and are owned here:

| Piece | File |
| --- | --- |
| Hook switch, once per clone | `git config core.hooksPath .github/hooks` |
| Pre-commit: refuse commits in the primary checkout; markdownlint on staged Markdown | `.github/hooks/pre-commit` |
| Pre-push guards: protected branches, branch name, the pushed commit is `HEAD`, clean tree, up to date with `origin/main`; then the steps in order | `.github/hooks/pre-push` |
| Pre-push steps, one check each, run in number order; exit 0 passes, 78 skips, anything else fails | `.github/hooks/pre-push.d/NN-*.sh` (helpers in `lib.sh`) |
| Setup for CI and the hook: `pnpm install --frozen-lockfile` and the Tailwind CLI check | `.github/ci/prepare.sh` |
| Test project discovery, shared by CI and the hook | `.github/scripts/discover_tests.cs` (tests in `tests/Scripts.Tests.Unit`) |
| Change detection for CI | `.github/scripts/detect_changes.cs` (tests in `tests/Scripts.Tests.Unit`) |
| Coverage threshold, and the one check CI and the hook both run | `.github/ci/coverage-threshold`, `.github/ci/check-coverage.sh` |
| Lint configs | `.markdownlint-cli2.jsonc`, `.yamllint.yml`, `.editorconfig` |
| Markdown rules for writers | `.github/instructions/markdown.instructions.md` |

Tool versions the hook should use, matching CI:

| Tool | Version | Source |
| --- | --- | --- |
| .NET SDK | `global.json` (11.0.100, roll forward to the latest patch) | dotnetup |
| Aspire CLI | The bundle matching Aspire 17.0.0, which C# AppHosts require from Aspire 17 on (phase 6a, #24): the build uses the `aspire` CLI on `PATH`, or sets it up with `dnx aspire.cli`, and CI's `prepare.sh` puts `dnx` on `PATH` with `.github/ci/expose-dnx.sh` | `dnx`, in the .NET SDK |
| markdownlint-cli2 | 0.24.2 via `pnpm exec`, as of `main` at `f88a352` (#17) (CI: `markdownlint-cli2-action` v25.0.0) | root `package.json` |
| yamllint | 1.38.0 here; CI runs `ibiqlik/action-yamllint` v3.1.1, whose yamllint version is unknown **(to verify)** | pip or pipx |
| actionlint | 1.7.12 | CI docker pin |
| zizmor | 1.30.1 in CI, 1.33.1 here: align them. An optional step, off by default | |
| shellcheck | 0.11.0 | CI's hook-tests job |
| Python | 3.12 in CI; 3.12 or later here, with the `venv` module, for the interim `78-pytest` step (until #6) | system |
| pnpm | 12.6.0 (`packageManager`) | corepack or system |

### 6.2 The pre-push steps

1. `10-repo-tests`: the repo's own script tests, `.github/ci/tests/*.test.sh`.
2. `12-central-pins` and `14-copilot-sync`: `check_central_pins.cs` and `sync-copilot-review.sh --check`, as CI runs them.
3. `20-prepare`: `.github/ci/prepare.sh build`, the same setup step CI runs. It does `pnpm install --frozen-lockfile` and checks that
   `src/UI/node_modules/@tailwindcss/cli/package.json` exists (F1 guard), so the pnpm and Tailwind setup lives in one place.
4. `30-format`: `dotnet format <solution> --verify-no-changes`. It ran clean at review time, so it costs nothing (D3).
5. `40-build`: the Release build with `-warnaserror`.
6. `50-test`: every test project `discover_tests.cs` finds, with CI's coverage switches.
7. `60-coverage`: the Cobertura files merged as CI merges them, then `.github/ci/check-coverage.sh`.
8. `70-markdownlint`, `72-shellcheck`, `74-shfmt`, `76-ruff` and `80-yamllint`.
9. `78-pytest`: the Python tests, as CI's python-tests job runs them, in a git-ignored `.venv-tests/` built with the job's hashed
   `pip install`. It runs only when the branch changes `.github/scripts/`, `.github/workflows/` or `.github/ci/`; `prepush.pytest`
   (`PREPUSH_PYTEST`) turns it off.
10. `85-actionlint` and `86-zizmor`: optional, off by default (`git config prepush.actionlint true`, `git config prepush.zizmor true`);
    CI always runs them.

**Updated 2026-11-29.** The user made CI's remaining checks default-on steps (`12`, `14`, `72`, `74` and `76`) and added `78-pytest`, both
on 2026-11-28. `76-ruff` and `78-pytest` are interim: issue #6 removes them with pytest, ruff and the rest of the Python test tooling.

A new check is a new step file; the hook itself doesn't change.

**E2E in the hook** (decided, Q6 and D3, updated 2026-11-28): the E2E tests run **by default on every push** (about 80 s here). A clone
without browsers opts out with `git config --local prepush.e2e false`, or one push with `PREPUSH_E2E=0`. With E2E off, coverage below the
threshold only warns, since the figure isn't comparable to CI's. CI runs E2E on every PR that
changes code, and has no opt-out.

### 6.3 `ci.yml` is the reference pipeline

`.github/workflows/ci.yml` is the reference for building and testing (user decision). The pre-push hook mirrors what it does, and
does not keep its own list of projects. What `ci.yml` does, and what the hook copies:

| Step | `ci.yml` | Pre-push hook |
| --- | --- | --- |
| Find the solution | The build job requires exactly one `*.slnx` at the repo root and fails on zero or several. `SOLUTION_NAME` defaults to the repo name plus `.slnx` (`Auth0_Management.slnx`) | The same rule: exactly one root `*.slnx`, no hard-coded name |
| Set up | `bash .github/ci/prepare.sh build` before the build, `prepare.sh test <name>` before each test project | The same script (`20-prepare`) |
| Build | `dotnet build "$SOLUTION_FILE" --configuration Release` | The same build, with `-warnaserror` (`40-build`) |
| Find test projects | `.github/scripts/discover_tests.cs` resolves `IsTestProject` for each project under `tests/` and writes the matrix | **The same script** (`50-test`). `IsTestProject=true` comes from `Directory.Build.props` for every project whose name contains `.Tests`, so a new test project joins both CI and the hook with no list to edit |
| Run tests | One matrix job per test project: `dotnet test` with `--coverage --coverage-output-format cobertura`, giving one Cobertura file per project | Each discovered project in turn, with the same switches, E2E included unless opted out |
| Coverage | ReportGenerator merges the per-project files, then `.github/ci/check-coverage.sh` checks them against `.github/ci/coverage-threshold` (95, D6), with no default | The same merge and the same script (`60-coverage`) |

Both use `discover_tests.cs` and `check-coverage.sh`, so local and CI can't drift on which projects run or what coverage passes.
`lint-markdown.yml`, `lint-yaml.yml` and `lint-actions.yml` mirror the hook's lint steps.

**`ci.yml` runs with one change.** Phase 2 restores the files `ci.yml` calls, instead of rewriting the workflow to work without them, and
replaces its inline coverage check (and its default of 80) with `check-coverage.sh`:

1. The C# file-based scripts `.github/scripts/discover_tests.cs`, `detect_changes.cs`, `load_test_env.cs` and `check_central_pins.cs`,
   with their tests ported into `tests/Scripts.Tests.Unit` and `tests/Scripts.Tests.Integration`.
2. `.github/ci/prepare.sh`, with the pnpm install and Tailwind CLI check (F2), for the `build` and `test` modes.
3. `scripts/check-branch-name.sh` and `scripts/tests/check-branch-name.test.sh` (the PR branch check).
4. `.github/hooks/pre-commit`, `.github/hooks/pre-push`, `.github/hooks/pre-push.d/` and `.github/hooks/tests/*.test.sh`.
5. `.github/ci/check-coverage.sh` and its test.

The rest of F6 (the release and blog scripts for `release.yml`, and the Claude review script) follows in the same PR, C# only. After that,
the remaining work is F8 (hardening the Squad workflows for zizmor) and the required checks in the `main-rules` ruleset, set by a script or
`gh` commands in this repo after the first push (phase 8).

### 6.4 Rule

Nothing goes to `origin` unless the pre-push hook passed **on the commit being pushed**. The hook enforces it, and CI re-checks it.
Agents never pass `--no-verify`; an agent that cannot get the gate green stops and reports.

## 7. Worktree workflow

- **No `dev` branch** (decided). Every worktree branches off `main`, and every PR targets `main`.
- **Primary checkout** (the `Auth0_Management` clone itself) stays on `main`. It is used for pulls, dry runs and Squad team state.
  Nobody commits there; the pre-commit hook refuses it.
- **Worktrees** (decided, D9): `../Auth0_Management-worktrees/<branch with / replaced by ->/`, beside the primary checkout.
  The one exception is phase 1 (`chore/fix-pnpm-workspace`), which was already running in a Claude Code worktree under `.claude/worktrees/`
  when D9 was approved; it finishes there. Every later phase uses the D9 location.
- **Branches** (Baseline standard, checked by `scripts/check-branch-name.sh`): `feature/<issue>-<slug>`, `fix/<issue>-<slug>`,
  `hotfix/<issue>-<slug>`, `chore/<slug>`, with lowercase slugs in `a-z0-9-`. The rules must match the decision (no `dev` branch, worktrees
  off `main`): `main` is the only long-lived branch, and `check-branch-name.sh` rejects `dev`, `insiders` and `squad/*` names. The restored
  script's tests must cover those cases. If the copied script still allows any of them, fix it here.
- **Creating a worktree**: with an issue, run `wt="$(scripts/work-issue.sh 42)" && cd "$wt"`. Without one, run
  `git worktree add --no-track -b chore/<slug> ../Auth0_Management-worktrees/chore-<slug> origin/main`.
- **First steps inside a fresh worktree**: run `pnpm install --frozen-lockfile`, then `dotnet build`. The worktree has its own `node_modules`
  and `bin/obj`, and the hooks fire from that worktree's `.github/hooks`, because `core.hooksPath` is relative.
- **Agents**: the coordinator creates the worktree and passes its path as WORKDIR, and the primary checkout as TEAM ROOT.
  An agent edits only inside its worktree and reads and writes `.squad/` state through `squad_state`, against TEAM ROOT.
  Each slice gets one worktree, owned by one implementer at a time. Simon may add tests in the same worktree in turn, never concurrently.
- **Running the checks**: `.github/hooks/pre-push < /dev/null` from the worktree root, by hand while working (`PREPUSH_ONLY=40,50` runs only
  those steps, `PREPUSH_FAST=1` a fast variant; neither is allowed on a real push), and automatically on `git push -u origin HEAD`.
- **Cleanup**: after the PR merges, run `scripts/cleanup.sh` in the primary checkout. It removes the merged branch, its worktree and the remote branch.

## 8. TDD workflow (xUnit v3)

Every behaviour change follows red, green, refactor, with one test per commit cycle where practical:

1. **Red.** Simon (or the implementer) writes the smallest failing test in the right project, following the layering in section 5:
   Domain logic goes in `Domain.Tests.Unit`, components and handlers in `UI.Tests.Unit` (bUnit, NSubstitute), HTTP and auth in
   `UI.Tests.Integration` (`UiWebApplicationFactory`, `TestAuthHandler`), wiring in `AppHost.Tests.Integration`, and user journeys in `UI.Tests.E2E`.
   Run only that test, for example `dotnet test --project tests/UI.Tests.Unit/UI.Tests.Unit.csproj --filter-method "*UserList*"`
   **(to verify: MTP xUnit v3 filter switch names)**, and confirm it fails for the expected reason, not a compile error or setup fault.
2. **Green.** Write the least production code that passes. Rerun the test, then its whole project.
3. **Refactor.** Clean up with all tests green, warnings as errors and `dotnet format` clean.
4. **Gate.** Before pushing, run `.github/hooks/pre-push < /dev/null`, or let the push run it.

Conventions already used in the repo: `Method_Scenario_Expected` test names, `// Arrange // Act // Assert` comments, FluentAssertions,
`[Theory]` with `TheoryData<>`, `TestContext.Current.CancellationToken` for async tests, and collection fixtures for the AppHost and Playwright.
Reviewers check that a test fails when its behaviour is removed (the `test-discipline` skill), and a PR without a red-first test for new behaviour is sent back.

## 9. Auth0 users and roles roadmap

**Scope (decided, Q8):** view users, view roles, and assign or unassign roles to users. Nothing else: no creating, updating, blocking or
deleting users, and no creating, updating or deleting roles. **Timing (decided, Q4):** this work starts only after every other phase in
section 12 is done. A dev Auth0 M2M application already exists for it.

### 9.1 Architecture

```text
Browser ── Blazor Server (UI) ──► Features/Users, Features/Roles (pages, handlers, validators)
                                      │ IAuth0UserDirectory / IAuth0RoleDirectory (app-owned ports)
                                      ▼
                             Management adapter (Auth0.ManagementApi ManagementClient)
                                      │ M2M client-credentials token (cached, auto-refreshed)
                                      ▼
                             Auth0 Management API v2 (tenant)
```

- **SDK**: `Auth0.ManagementApi` (official), **pinned at 10.7.0** (the latest stable, per the Fact Checker; the local cache has only 10.6.0).
  Its public surface (read from the 10.6.0 XML docs; recheck on 10.7.0) includes `ManagementClient`,
  `ManagementClientOptions` (`Domain`, `TokenProvider`, `HttpClient`, `Timeout`, `MaxRetries`), `IUsersClient.ListAsync`/`GetAsync`,
  `IRolesClient.ListAsync`/`GetAsync`, `Users.IRolesClient.ListAsync`/`AssignAsync`/`DeleteAsync` and `Roles.IUsersClient.ListAsync`/`AssignAsync`.
  These are the only calls in scope. Here `Users.IRolesClient.DeleteAsync` removes a role from a user; it does not delete the role.
  The app-owned ports expose no user or role write operations other than assignment.
- **Tokens**: use the SDK's `ClientCredentialsTokenProvider`, which caches the M2M token and refreshes it. It is `IDisposable`, so register it
  as a **singleton** and let the container dispose it. Still unverified **(to verify)**: paging shapes, and rate-limit and 429 handling.
- **Consistency**: the users `ListAsync` (search) endpoint is eventually consistent, and Auth0 says it is not suited to critical paths.
  Use it only for the S1 list and search page. Anything that must be current, such as the user detail page or the re-read after a role change,
  uses `GetAsync` by user id or the user's roles endpoint.
- **Ports in the app**: the UI depends on small interfaces of its own (for example `IAuth0UserDirectory`), never on SDK types. This keeps
  handlers unit-testable with NSubstitute, and isolates the SDK's major-version churn. Results use the existing `Result<T>` and `ResultErrorCode`
  (`NotFound`, `Validation`, `Conflict`, `Unauthorized`).
- **Where the code lives**: follow the existing feature-slice convention (`src/UI/Components/Features/<Feature>/`), from the missing ADR-0005;
  one of the new ADRs (Q7) records it again. The Management adapter goes in a `Features/Auth0Management/` infrastructure folder in `src/UI`
  (decided, D7), not a separate project. The architecture tests must allow it and must keep `Domain` free of the SDK.
- **Credentials**: a **separate M2M application** in Auth0 (a dev one exists, Q4), authorized for the Management API with least-privilege scopes:
  `read:users`, `read:roles`, `read:role_members` and **`update:users`**. Auth0's docs require `update:users` both to assign roles to a user and
  to remove them, so it is not optional, even though it would also allow profile edits; the app-owned ports are what keep the app to assignment
  only. The docs are ambiguous on whether an endpoint listing several scopes needs all of them or any one, so **settle the minimum set
  empirically on the dev tenant** (grant, call, remove a scope, call again) and record the result before S0 is signed off.
  Do not reuse the sign-in app's client secret.
- **Secrets**: the AppHost gets new parameters (`auth0-mgmt-client-id`, `auth0-mgmt-client-secret` with `secret: true`, and optionally `auth0-mgmt-audience`)
  from `AddParameterFromConfiguration`, read from the UI project's user-secrets (the shared `UserSecretsId`, where the sign-in `Auth0:*`
  settings and the role claim namespace already live) and forwarded as `Auth0Management__*` env vars.
  The UI binds them to a validated `Auth0ManagementOptions` with `ValidateOnStart`. Nothing goes in `appsettings*.json` or the repo.
  CI uses the `TEST_ENV` secret only for opt-in live tests.
- **Authorization**: every Management page and endpoint requires the existing `AdminOnly` policy. Role changes are POSTs with antiforgery,
  and the server re-checks the policy. A user can't remove their own `Admin` role (guard rail, S5).
- **Auditing and safety**: log each mutation with the actor, target user id and role ids, never tokens or PII beyond the user id. Show confirmation
  dialogs for removals.
- **Testing strategy**: unit tests on the handlers with fake ports; contract tests on the adapter against a stub `HttpMessageHandler`
  (requests shaped as the API expects, 404 and 429 mapped to `Result` codes); integration tests through `UiWebApplicationFactory` with the port replaced;
  E2E with a fake port registered in the AppHost test builder; optional live smoke tests behind a trait and the `TEST_ENV` secret.

### 9.2 Backlog (small slices)

Each slice is one issue, one branch (`feature/<n>-<slug>`) off `main`, one worktree and one PR, built TDD. Mal reviews every PR. Simon writes
the failing tests first, with the implementer. No slice starts before phase 8 of section 12 is done.

| Slice | Scope | Owner | Acceptance criteria |
| --- | --- | --- | --- |
| S0 | Management API plumbing: `Auth0.ManagementApi` 10.7.0 pin, `Auth0ManagementOptions` with validation, AppHost parameters, singleton `ClientCredentialsTokenProvider`, adapter skeleton, health of config | Kaylee (Zoe for AppHost/CI) | Minimum scopes settled on the dev tenant and recorded (sign-off condition); App fails at start with a named error when a Management setting is missing; secret parameter marked secret (AppHost test); no secret in rendered output (extend `SecretLeakTests`); architecture test: only the adapter references `Auth0.ManagementApi` |
| S1 | List users: paged, sortable by created or last login, search by email or name. Users `ListAsync` is eventually consistent, so this page may lag recent changes; nothing else depends on it | Kaylee (port, adapter), Wash (page) | `/admin/users` requires Admin (integration: 401/403 for others); shows the first page with a total count; next/previous paging; empty and error states rendered; API failure shows a friendly message, not a stack trace |
| S2 | User detail (read-only): profile fields, identities, last login, blocked state, assigned roles | Kaylee, Wash | `/admin/users/{id}` renders the fields with no edit controls; unknown id shows the NotFound page; ids are URL-encoded (Auth0 user ids contain a pipe character) |
| S3 | List roles, plus role detail with members (read-only) | Kaylee, Wash | `/admin/roles` lists name and description; the detail page lists members, paged; no create, edit or delete controls |
| S4 | Assign roles to a user | Kaylee, Wash | Multi-select of roles not yet assigned; antiforgery-protected POST; success refreshes the role list; already-assigned and unknown-role cases return `Conflict`/`NotFound` and display inline |
| S5 | Unassign a role from a user (the role itself is not deleted) | Kaylee, Wash | Confirmation step; removal reflected; the signed-in admin can't remove their own `Admin` role (guard test); audit log entry written |
| S6 | Resilience: token caching (through `ClientCredentialsTokenProvider`), 429 backoff, timeouts | Kaylee | Adapter contract tests: one token request for N calls within its lifetime; 429 retried with backoff up to a limit, then `Result` failure **(to verify: SDK built-ins)** |
| S7 | E2E signed-in journeys with a fake directory | Simon (Wash) | Playwright: admin signs in (test scheme), lists users, opens one, assigns and removes a role; non-admin sees Access Denied |
| S8 | Optional live smoke tests against the dev tenant's existing M2M app | Simon, Zoe | Skipped unless `TEST_ENV` holds Management credentials; read-only (list users and roles) |

Out of scope (Q8), and removed from the backlog: user create, update, block, unblock and delete; role create, update and delete; role permissions.
An architecture test should pin this: the app-owned ports expose only read calls and role assignment.

## 10. Decisions

All decisions are made. The user answered the open questions and approved D4 to D12 as proposed, on 2026-11-28; these are now team decisions.

| ID | Decision | Outcome |
| --- | --- | --- |
| D1 | Repo process standard | **Approved, as modified; amended 2026-11-28.** Adopt a one-time copy of the repo-ci-baseline process (branch names, hooks, CI, releases), owned here, alongside Squad. There is **no `dev` branch**: all work is in git worktrees branched off `main`, and Squad's dev-first workflow and `squad/` branches do not apply |
| D2 | Squad's GitHub workflows | **Replaced by Q2.** Keep `squad-heartbeat`, `squad-triage`, `squad-issue-assign` and `sync-squad-labels`, add `squad-label-enforce` (phase 5), and harden them until actionlint and zizmor pass (F8). The earlier proposal to remove them is withdrawn |
| D3 | Gate composition | **Approved, with E2E on every push; updated 2026-11-28.** A slim, repo-owned `.github/hooks/pre-push` with steps in `.github/hooks/pre-push.d/` replaces the Template's gate script: script tests, `prepare.sh` (pnpm guard), `dotnet format --verify-no-changes`, build `-warnaserror`, all test projects with E2E on by default, `check-coverage.sh`, markdownlint, yamllint; actionlint and zizmor optional. The E2E opt-out is `git config --local prepush.e2e false` or `PREPUSH_E2E=0`, and with it coverage only warns. No pre-push review step |
| D4 | Sandcastle | **Approved.** Not now: remove `sandcastle.yml` and skip the `.sandcastle/` files until it is wanted |
| D5 | GitHub automation (auto-merge, Claude Review, release, Dependabot) | **Approved; amended 2026-11-28.** Turn on after the first green PR on `origin` (phase 8). Repository settings are applied by a script or documented `gh` commands in this repo, not the Template's `github-settings.sh`. Releases use option A: the existing `release.yml` as it is, with release-per-merge (except `[skip-release]` and Dependabot PRs), `semver:`/`release:` labels, the release-notes blog PR and `backfill-blog-posts.yml` |
| D6 | Coverage threshold | **Approved; amended 2026-11-28.** 95% line in `.github/ci/coverage-threshold` (measured 99.3%), enforced by the repo-owned `.github/ci/check-coverage.sh` in CI and the pre-push hook. It fails when the file is missing, isn't a number, or is over 100; there is no default. The scripts' own test projects stay out of the figure |
| D7 | Where the Management adapter lives | **Approved.** A feature-slice infrastructure folder in `src/UI` (`Features/Auth0Management/`), matching the feature-slice convention; no separate project |
| D8 | Target framework | **Approved.** Move to `net11.0` and C# 15 (the default for `net11.0`), with the `Microsoft.AspNetCore.*` 11.0.0 packages, as a dedicated chore PR before any feature work. It needs Aspire 17.0.0, since Aspire 13.6.5 has no `net11.0` target; that moved first, in #24 (D12, [ADR 0015](../adr/0015-aspire-17-moves-before-the-net-11-retarget.md)) |
| D9 | Worktree location and Squad team-state strategy | **Approved.** `../Auth0_Management-worktrees/<branch-with-dashes>`; Squad state in the primary checkout (main-checkout strategy). Phase 1 finishes in the Claude Code worktree under `.claude/worktrees/` where it was already running; every later phase uses the D9 location |
| D10 | Rebrand | **Approved.** Replace the Blazor-Server leftovers (F10) in one chore PR. The template role claim namespace default is removed, not replaced by another hard-coded URL: the value comes from configuration |
| D11 | Baseline apply mechanics (split out of the old D2) | **Superseded 2026-11-28.** The Baseline was copied in by hand once (phase 2) and is owned here: no Apply, first or repeated, no Owned-file list or check, no Factory issue. The upstream issues filed in the Template's repo and in Squad's are informational only ([ADR 0014](../adr/0014-auth0-management-owns-its-ci-hooks-and-checks.md)) |
| D12 | Aspire 17 deprecations | **Approved, amended by [ADR 0015](../adr/0015-aspire-17-moves-before-the-net-11-retarget.md).** Aspire 17.0.0 deprecates `Aspire.AppHost.Sdk`, `AddProject` and `AddCSharpApp`, and needs the Aspire CLI bundle for C# AppHosts. #20 showed the bump fails the build on `AddProject` (CS0618, since warnings are errors), so there is no minimum bump with `NoWarn`: Aspire 17 moved on its own, on `net10.0`, straight off the deprecated APIs, in phase 6a (#24). That is before the .NET 11 retarget (phase 6) and before the Auth0 work, because S0 adds AppHost parameters. #34 (`chore/remove-aspire-ignore`) then removed Dependabot's `Aspire.*` major-update ignore |
| Q1 | Repository visibility and remote | **Public, at `github.com/mpaulosky/Auth0_Management`.** The repo is created and `origin` is added. The first push waited until the local gate existed and passed (after phase 2): `main` and every phase branch except `chore/fix-pnpm-workspace` were pushed on 2026-11-29; phase 1's commits are in phase 2 and reached `main` in #11 |
| Q4 | Auth0 tenant and timing | A dev Auth0 M2M application exists. **Auth0 integration waits until all other work is done** |
| Q5 | FluentAssertions | **Not commercial use, so keep FluentAssertions.** Confirmed by the Fact Checker: free for open-source and non-commercial use. Note the licence in `CONTEXT.md` or `README.md` |
| Q7 | Missing docs | **Write a new `CONTEXT.md` and new ADRs** for Auth0_Management; no restores from the Blazor-Server template. Include the FluentAssertions licence note |
| Q8 | Management scope | **Users and role assignment only.** No user or role create, update or delete; those slices are removed (section 9.2) |
| Q9 | Auth0 settings | **User-secrets.** The Auth0 settings, including the role claim namespace, live in the UI project's user-secrets and are read from configuration. Nothing Auth0-specific is hard-coded or committed (this answers the old rebrand URL question, with D10) |

## 11. Open questions

1. **Auth0 scopes and production.** Which Management API scopes may the dev M2M application have, and should a production tenant start
   read-only? Deferred to the Auth0 phase (phase 9, settled before S0 is signed off).

## 12. Phased execution order

Each phase lands as PRs from worktrees branched off `main`, gate green, reviewed by Mal. Later phases depend on earlier ones.
The order follows the decisions: .NET 11 comes before any feature work, and Auth0 integration comes last.

| Phase | Work | Owner | Depends on |
| --- | --- | --- | --- |
| 0 | Baseline commit on `main` | Coordinator | done (`b11a06f`) |
| 0a | Create the public repo `github.com/mpaulosky/Auth0_Management` and add `origin` (Q1). The push of `main` waited until after phase 2, so the gate existed first | User | done (pushed 2026-11-29) |
| 1 | `chore/fix-pnpm-workspace`: F1 fix plus the lockfile test (TDD: the test first). Built in a Claude Code worktree under `.claude/worktrees/`, the only phase outside the D9 location; approved (section 12.1) | Zoe, Simon | 0 |
| 2 | `chore/standardize-baseline`: first the files `ci.yml` calls (section 6.3): the C# `discover_tests.cs`, `detect_changes.cs`, `load_test_env.cs`, `check_central_pins.cs`, `prepare.sh` (pnpm and Tailwind), `scripts/check-branch-name.sh` (no `dev`, `squad/` or `insiders`) and its tests. Then the slim pre-push hook and its `pre-push.d/` steps with their tests (section 6), `check-coverage.sh` with its test (replacing `ci.yml`'s inline check), the rest of F6, the Template `.gitignore` plus the Squad block, dependabot, PR and issue templates; `core.hooksPath` set. **Removals:** the Template's gate script and its checks file, `owned-files.yml`, the Owned-files check script and the Owned logic in `check_gh_repo.py`, the Python script copies and `post_claude_review.py` with its tests, `GitVersion.yml`, `sandcastle.yml` (D4), the pre-push review steps in `docs/PROCESS.md`. **Docs files:** `docs/index.html`, `docs/blogs/README.md`, `docs/.nojekyll` and the `[docs/index.html]` `.editorconfig` section. **Script-test port** (`chore/port-script-tests`): 1427 xUnit tests into `tests/Scripts.Tests.Unit` (AnalysisMode Default for now), and 384 parity cases under `.github/scripts/parity/`, which `tests/Scripts.Tests.Integration` runs as 396 tests (one per case, plus 12 harness tests). The Squad workflows stay. Merged into `main` in #11 (`60da47c`), with phases 1, 3 and 5; the port merged in #13 (`b071067`) | Zoe, Simon | 1 |
| 3 | `chore/write-context-docs`: a new `CONTEXT.md` (with the Release term, the Pre-push hook and its steps, and the Blog post) and new ADRs and README for Auth0_Management (Q7), including the FluentAssertions licence note, the README Releases markers and ADR 0014; architecture test green | Mal, Scribe | 2 |
| 4 | `fix/<n>-e2e-networkidle-timeout`: diagnose and fix F5, so E2E can run in the gate on every push | Simon | 2 |
| 5 | `chore/harden-squad-workflows`: fix the zizmor findings in the Squad workflows (F8, D2) and the `CLAUDE.md` lint (F9), and add `squad-label-enforce.yml`, hardened the same way (no checkout step, pinned `actions/github-script`, top-level `permissions: {}`, `issues: write` per job) | Zoe | 2 |
| 6a | #24, `chore/aspire-17` (D12, [ADR 0015](../adr/0015-aspire-17-moves-before-the-net-11-retarget.md)): Aspire 13.6.5 to 17.0.0 on `net10.0`; the AppHost moves to `Microsoft.NET.Sdk` and `AddDotnetProject`, the build gets the Aspire CLI bundle through `dnx` (`.github/ci/expose-dnx.sh`), and nothing is suppressed. **Merged** as `9588144`. #34 (`chore/remove-aspire-ignore`) followed, after #35, removing Dependabot's `Aspire.*` major-update ignore and its test | User; Zoe (the ignore) | done |
| 6 | `chore/upgrade-net11` (D8, F3, [ADR 0015](../adr/0015-aspire-17-moves-before-the-net-11-retarget.md)): `net11.0`, C# 15 by default, `Microsoft.AspNetCore.*` 11.0.0, plus the framework pin test. The first PR once the gate is fully green, and before any feature work. **Merged** as `dad02bf` (#108, closing #107) | Kaylee, Zoe | done |
| 7 | `chore/rebrand-auth0-management` (F10, D10): remove the template role claim namespace default and read it from configuration (Q9); point the `HomePage.razor` "View on GitHub" link at this repo instead of `mpaulosky/Blazor-Server`; reword the `src/Domain/README.md` line that calls the kernel the Template's. Phase 2 already rewords the `src/UI/UI.csproj` comment at line 38 that cited another repo's issue | Wash, Kaylee | 6 |
| 8 | GitHub settings and required checks, applied by a script or `gh` commands kept in this repo; auto-merge on; release (D5, option A) with the `semver:`/`release:`/`docs-only` labels; the user sets the `RELEASE_PR_PAT` and `ANTHROPIC_API_KEY` secrets; GitHub Pages for `docs/index.html` is optional | Zoe, user (secrets) | 2, first green PR |
| 9 | Auth0 integration, last: S0, then S1 to S3 in parallel worktrees, then S4, S5, then S6 and S7, then S8 | Kaylee, Wash, Simon; Mal reviews | 1 to 8 all done, including 6a (S0); S0 (rest) |

This plan came in as PR #15, from `chore/integration-plan` (a worktree off `main`), and merged as `97b6c61`. A docs-only PR skips the build in CI.

**Merge order** (user decision Q14 A, 2026-11-29; it replaces the earlier merge-order notes). The PRs merge into `main` in this order:

1. #11, `chore/standardize-baseline`: phases 1, 2, 5 and 3. **Merged** as `60da47c`
2. #13, the script-test port, `chore/port-script-tests`. **Merged** as `b071067`
3. #15, this plan, `chore/integration-plan`. **Merged** as `97b6c61`
4. #16, phase 4, `fix/1-e2e-networkidle-timeout` (#1)

Outside this order, as of `main` at `399f999`: Dependabot's #17 (markdownlint-cli2 0.24.2) merged as `f88a352` and #18 (pyyaml)
as `08faff3`; #19 was closed. #20 (Aspire 17) was closed because `AddProject`'s obsoletion (CS0618) failed the warnings-as-errors
build; Aspire 17 then moved on its own in #24, merged as `9588144`, and [ADR 0015](../adr/0015-aspire-17-moves-before-the-net-11-retarget.md) (#27, `399f999`) amends
[ADR 0004](../adr/0004-target-dotnet-11-csharp-15-and-aspire-17.md) to match. The Dependabot major-update gate, #23, merged as
`8028f92`, CodeQL on every pull request, #26, as `635fe75`, and the release blogs, #22 and #29, as `8303d12` and `e682282`.
Then #35 (`chore/automerge-hold-dependabot`) merged as `58f68ce`, and #34 (`chore/remove-aspire-ignore`) after it.
Auto-merge is on for the repo. `dependabot-auto-merge.yml` arms it only for Dependabot's semver-patch and semver-minor updates (#23),
and `release.yml` and `backfill-blog-posts.yml` arm it for their own docs PRs. `pr-automerge.yml` squash-merges any other same-repo PR
once its required checks pass, its head is reviewed and its threads are resolved. As of `399f999` that included a Dependabot major
update once Copilot had reviewed it; #35 (`chore/automerge-hold-dependabot`, `58f68ce`) holds those for a person, so it merged before
`chore/remove-aspire-ignore` (#34).

Phases 5 and 3 were folded into #11 because phase 2 couldn't pass the required checks alone: zizmor raised `dangerous-triggers` on
`squad-heartbeat.yml`'s `pull_request_target`, which phase 5 fixes, and the Test Suite needed phase 3's `CONTEXT.md`. Both were
cherry-picked onto phase 2, and their own PRs, #12 (phase 5) and #14 (phase 3), were closed as included in #11.

The `main` ruleset allows squash merges only and requires the checks to pass on a branch that is up to date with `main`, so each PR
rebases onto `main` after the one before it merges.

### 12.1 Status (2026-11-29)

As of `main` at `f88a352`. `main` and every phase branch except `chore/fix-pnpm-workspace` were pushed on 2026-11-29; phase 1's
commits are in phase 2 and reached `main` in #11. `sandcastle.yml` is gone from `main`. Phases 1, 2, 3 and 5 are merged in #11
(`60da47c`) and the port in #13 (`b071067`); releases v0.0.1 and v0.0.2 were cut on those two merges. Their branches
`chore/standardize-baseline`, `chore/write-context-docs`, `chore/harden-squad-workflows` and `chore/port-script-tests` are deleted on
GitHub. This plan is open as #15 and phase 4 as #16, both drafts. Issue #21 is open, for the fake-`gh` fixtures whose paths contain
`?`, which Windows can't check out. The shas below are the approved tips, from the review verdicts in the team's decisions, kept as
the review trail; #11's and #13's squash commits replace those of phases 1, 2, 3 and 5 and of the port on `main`.

| Phase | Branch | Approved at | Notes |
| --- | --- | --- | --- |
| 1 | `chore/fix-pnpm-workspace` | `9704668` | `pnpm-workspace.yaml` sets `verifyDepsBeforeRun: error`, so a build fails on stale dependencies instead of rewriting the lockfile. After a lockfile or `package.json` change, run `pnpm install` before `dotnet build` |
| 2 | `chore/standardize-baseline` | `d308918` | Approved at `8f55b24`. The `78-pytest` step was then approved at `eb29894`, and its follow-ups at `751495c`: the venv is rebuilt when `python3` changes, and the step's header says it is interim. Then config-pins exempts the ADRs, this plan and two parity cases file by file, as literal paths (`eb48812`, `d308918`), and the Code of Conduct, CONTRIBUTING.md and SECURITY.md take reports through GitHub only (`a2c7eb5`). The branch's history was rewritten to drop a personal email address; the shas here are the rewritten ones |
| 2 (port) | `chore/port-script-tests` | `91a723a` | Rebased onto `d308918`. Includes the timing-test and ETXTBSY fixes below. Claude Review's fixes then took the reviewed head to `42ea885`, merged in #13 as `b071067` |
| 3 | `chore/write-context-docs` | `feb6773` | First approved at `ddf4d98`, then the docs update at `63b23d9`. `feb6773` then applies the README release-sentence wording the user chose, and Simon approved it. ADR 0014 describes phase 2's and the port's results in the present tense. Folded into #11, phase 3 reached `main` before the port, so ADR 0014 described the port's tests ahead of them until #13 merged |
| 4 | `fix/1-e2e-networkidle-timeout` | `87196c0` | Issue #1 (F5): the E2E tests keep `networkidle`, and the fixture stubs the Hot Reload settings fetch that never settled in Debug |
| 5 | `chore/harden-squad-workflows` | `63bce82` | `0ec3b24` and `8248b40` (F8, F9), then the hardened `squad-label-enforce.yml` |

Before #11, a merge of `main` and every branch above, this plan included, passed the full pre-push hook: config-pins 123/0, all 8
test projects, 99.3% coverage, and clean actionlint and zizmor runs.

Phases 6 to 9 haven't started. (2026-11-30: phase 6 has since merged, as `dad02bf` in #108; phases 7 to 9 haven't started.)
Phase 3's `CONTEXT.md` is on `main` since #11, so
`ReleaseDomainTermTests.ContextMarkdown_ReleaseTerm_IsDefined`, the known failure on branches without it, passes on any branch rebased
onto `60da47c`.

- **Timing tests (port).** The five parallel wall-clock tests moved into the non-parallel timing collection:
  CheckCentralPins' `Check_GlobalJsonAtItsCap_ReadsItInBoundedTimeAndMemory` and `Check_LargeText_ReadsItInLinearTime`,
  PostClaudeReview's `VetAndDefuseSuggestions_LongInput_TakesLinearTime`, and Redaction's `RedactCredentials_LongInput_TakesLinearTime`
  and `Redact_PathPastTheLimit_GetsTheFullRule`. The two script test projects reference `Microsoft.Testing.Extensions.TrxReport` 2.5.2, so
  the hook and CI, which use xunit's own TRX option, can name a failing test.
- **ETXTBSY (port).** `FailingGh`'s fake `gh` runs from a checked-in file instead of one written per test. A script written and then run
  can fail with ETXTBSY while a concurrent fork still holds its write handle. The hook tests' fakes for `78-pytest` are checked in for the
  same reason.
- **pytest to xUnit v3.** Filed as #2 (the parent), with sub-issues #3 to #6 and follow-ups #7 and #8. It starts only after phases 1 to 6
  have merged; the port, the other precondition, merged in #13. #6 removes pytest, ruff, `requirements-tests.txt` and the python-tests job.
- **`78-pytest` is interim**, as is `76-ruff`: both stay until #6 removes them (section 6.2).
- **Links.** This plan links [ADR 0014](../adr/0014-auth0-management-owns-its-ci-hooks-and-checks.md), which phase 3 added. It is on
  `main` since #11, so the links resolve on this branch.
