# Auth0 Management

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
  points it at the AppHost. From Aspire 17, C# AppHosts require the Aspire CLI bundle
  ([Aspire 17.0.0 release notes](https://github.com/microsoft/aspire/releases/tag/v17.0.0)), so the planned move to Aspire 17 makes it a
  requirement ([ADR 0004](docs/adr/0004-target-dotnet-11-csharp-15-and-aspire-17.md)).
- **Playwright browsers**, for the E2E tests only. The Playwright install script ships with the E2E project's build output and needs PowerShell (`pwsh`).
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

4. Before the first E2E run, install the Chromium browser for Playwright, after a build:

   ```bash
   pwsh tests/UI.Tests.E2E/bin/Debug/net10.0/playwright.ps1 install chromium
   ```

   The `net10.0` folder becomes `net11.0` after the .NET 11 retarget.

## After every pull

Run `pnpm install` at the repo root whenever a pull or an edit changes `pnpm-lock.yaml` or any `package.json`. pnpm is set to fail rather
than reinstall when the dependencies are stale, so until you do, `dotnet build` fails: `dotnet test` shows only an `MSB3073` error, and
`pnpm exec` shows `ERR_PNPM_VERIFY_DEPS_BEFORE_RUN` ([ADR 0011](docs/adr/0011-pnpm-fails-on-stale-dependencies.md)).

## Contributing

- Every change is made on its own branch, in its own worktree off `main`; there is no `dev` branch
  ([ADR 0008](docs/adr/0008-no-dev-branch-and-worktrees-off-main.md)).
- Nothing is pushed until the local gate passes. The pre-push hook runs it on every push, including the E2E tests, and it mirrors CI
  ([ADR 0009](docs/adr/0009-the-local-gate-mirrors-ci-on-every-push.md)). Never skip it with `--no-verify`.
- New behaviour is written test-first, red then green.
- The Baseline's [docs/PROCESS.md](docs/PROCESS.md) has the hook setup, the branch and worktree commands, the gate, and the commit, PR
  and release rules. [docs/CONTRIBUTING.md](docs/CONTRIBUTING.md) has the general guidelines.

## Licences

The project is under the [MIT License](LICENSE).

The tests use FluentAssertions 8, which Xceed licenses free for open-source and non-commercial use; commercial use needs a paid licence.
This project is non-commercial, so it uses FluentAssertions under those terms. Using it commercially would need a licence, or a switch
to another assertion library.
