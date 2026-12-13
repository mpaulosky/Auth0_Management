# Auth0 Management: context and glossary

Auth0 Management is a Blazor Server app, run with Aspire, that lets an administrator see the users and roles in one Auth0 tenant
and assign or remove roles for those users. This file names the things the code, the tests and the team talk about, so everyone uses
the same word for the same thing. The decisions behind them are in the [ADRs](docs/adr/README.md).

## Scope

The app does four things, and only these:

- view users (a list, and one user's detail);
- view roles (a list, and one role's members);
- assign roles to a user;
- unassign (remove) roles from a user.

It does not create, update, block or delete users, and it does not create, update or delete roles or their permissions.
Unassigning a role removes it from one user; the role itself is kept. See [ADR 0003](docs/adr/0003-scope-is-viewing-users-and-assigning-roles.md).

## Auth0 terms

**Auth0 tenant**:
The Auth0 account space that holds the users, roles and applications this app manages. Each environment points at one tenant
through the `Auth0:Domain` setting, the tenant's host name with no scheme.
_Avoid_: Account, directory, org

**Sign-in application**:
The Auth0 application that users sign in to this app with (OpenID Connect, through `Auth0.AspNetCore.Authentication`).
Its settings are `Auth0:Domain`, `Auth0:ClientId`, `Auth0:ClientSecret` and `Auth0:RoleClaimType`.
_Avoid_: Auth0 app, client (on its own)

**Management API**:
Auth0's Management API v2, the HTTP API for reading and changing a tenant's users and roles. The app calls it through the official
`Auth0.ManagementApi` SDK, and only for the calls in [Scope](#scope).
_Avoid_: Auth0 API, Graph, admin API

**M2M application**:
A separate machine-to-machine Auth0 application, authorized for the Management API, whose client-credentials token the app uses
to call it. It is never the Sign-in application, and it gets only the Management scopes the Scope needs. A dev M2M application exists.
_Avoid_: Service account, API key, backend app

**Management scope**:
A permission granted to the M2M application on the Management API, such as `read:users`, `read:roles` and `read:role_members`.
Assigning and removing a user's roles needs `update:users` and/or the `*:role_members` scopes (`create:role_members`,
`delete:role_members`), to be settled on the dev tenant before S0 sign-off. Whatever the set, the app's own ports, not the scopes,
are what keep it to viewing and assignment.
_Avoid_: Permission (that word is for Role permissions, which are out of scope), grant

**User**:
A person's account in the Auth0 tenant, identified by its Auth0 user id (which can contain a pipe character, so it is URL-encoded in links).
The app reads users; it never creates, edits, blocks or deletes them.
_Avoid_: Account, member (except as a Role's member), customer

**Role**:
A named set of permissions defined in the Auth0 tenant, such as `Admin`. The app lists roles and their members; it never creates,
edits or deletes them.
_Avoid_: Group, permission set

**Role assignment**:
The link between one User and one Role. Assigning creates it; unassigning removes it and leaves the Role in place.
This is the only change the app makes in the tenant.
_Avoid_: Role deletion (for unassigning), membership change, grant

**Admin**:
The Role that may use this app. Every Management page requires the `AdminOnly` policy, and a signed-in Admin will not be able to remove their own `Admin` role.
_Avoid_: Superuser, owner

**Role claim namespace**:
The claim type that Auth0's Post-Login Action adds a user's roles under, so the app can read them as ASP.NET Core roles.
It is a namespaced URL set in the `Auth0:RoleClaimType` setting, in the UI project's user-secrets. The code still falls back to the
template's hard-coded URL when the setting is missing; removing that fallback is planned for the phase 7 rebrand (D10,
[ADR 0010](docs/adr/0010-auth0-settings-live-in-the-ui-user-secrets.md)).
_Avoid_: Roles claim, role URL

## App terms

**Generated App**:
An app generated from the Blazor-Server template. Auth0 Management is one; its Shared Kernel, feature slices and Release footer come from there.
_Avoid_: Template (that is the source it was generated from), scaffold

**Shared Kernel**:
The `src/Domain` project: the building blocks every part of the app needs (such as `Result<T>` and the application constants), with no business
concepts, no persistence and no package references. See [ADR 0001](docs/adr/0001-shared-kernel-in-domain-project.md).
_Avoid_: Core, common, shared library

**Feature slice**:
A folder under `src/UI/Components/Features/<Feature>/` that holds everything one use case needs (pages, handlers, validators, adapters) and
depends on no other slice. The Management API adapter goes in its own slice folder, `Features/Auth0Management/`. See [ADR 0005](docs/adr/0005-feature-slices-live-in-the-ui-project.md).
_Avoid_: Module, layer, component (that is a Razor component)

**Port**:
A small interface the app owns, such as a user or role directory, that a feature slice depends on instead of SDK types. The ports expose only
the reads and role assignment in the Scope.
_Avoid_: Repository, service (on its own)

**Service defaults**:
The `src/ServiceDefaults` project: the Aspire wiring for telemetry and health checks that the UI host calls on start, with no reference to
any other project. See [ADR 0006](docs/adr/0006-servicedefaults-is-cross-cutting-aspire-wiring.md).
_Avoid_: Shared Kernel (that is `src/Domain`), infrastructure

**Cross-cutting security code**:
Code in the UI project's `UI.Security` namespace, such as `LocalReturnUrl`, that feature slices may use and that depends on no slice.
See [ADR 0007](docs/adr/0007-ui-security-holds-cross-cutting-code.md).
_Avoid_: Shared slice, security slice

**Theme**:
The visitor's chosen rendering mode: Light, Dark or System, which follows the OS `prefers-color-scheme` and is the default.
It is kept in the `theme` cookie and set through the `Features/Themes/` slice.
_Avoid_: Dark mode (that is one Theme), Palette (that is the accent hue)

**Palette**:
The accent-colour hue the visitor picks for the UI, one of Tailwind's hue scales other than the grays, with Blue as the default.
It is kept in the `palette` cookie and set through the `Features/Palettes/` slice.
_Avoid_: Theme (that is light or dark), colour scheme

**Release**:
A published, versioned snapshot of the Generated App (`vX.Y.Z`), cut for every PR merged to `main` except `[skip-release]` PRs and Dependabot PRs.
The automated blog PRs carry the `[skip-release]` title marker, and a Dependabot bump goes out in the next Release.
The footer shows the Release the running build is, or the nearest Release before it.
_Avoid_: Version, build, deploy

**Blog post**:
The release-notes post `release.yml`'s docs job writes for each Release, as `docs/blogs/<date>-pr-<n>-<slug>.md`, from the merged PR's
title, description and commits (with an AI summary the summarize job writes with Claude Code). One blog PR holds every post not yet on `main`, and
the posts are listed in `docs/blogs/README.md`, `docs/index.html` and the root README's Releases table.
_Avoid_: Changelog, release notes (those are the GitHub Release's text), article

## Process terms

**Baseline**:
The CI, release and git-hook setup that came from the owner's Template for .NET repos: copied once, owned here. It was copied into this repo
in phase 2 and is changed and tested here like any other code; nothing re-applies it from the Template. It includes the workflows, the hooks
and [docs/PROCESS.md](docs/PROCESS.md), which describes how a change reaches `main`.
See [ADR 0014](docs/adr/0014-auth0-management-owns-its-ci-hooks-and-checks.md).
_Avoid_: CI template, boilerplate, Owned file (there is no Owned-file list here)

**Primary checkout**:
The clone at `Auth0_Management/`, which stays on `main`. It is used for pulls, dry runs and Squad team state; nobody commits there.
_Avoid_: Main repo, root worktree

**Worktree**:
A git worktree for one branch, made off `main` in `../Auth0_Management-worktrees/<branch with / replaced by ->`. Every change is made
in its own worktree, and there is no `dev` branch. See [ADR 0008](docs/adr/0008-no-dev-branch-and-worktrees-off-main.md).
_Avoid_: Clone, checkout, sandbox

**Local gate**:
The checks that must pass before anything is pushed, mirroring `ci.yml`: the build with warnings as errors, every test including the
Playwright E2E suite, the coverage threshold, and the Markdown and YAML lints. The Pre-push hook runs it on every push.
See [ADR 0009](docs/adr/0009-the-local-gate-mirrors-ci-on-every-push.md).
_Avoid_: Pre-commit check, CI (that is the remote copy), smoke test, gate script (the Template's, which isn't used here)

**Pre-push hook**:
`.github/hooks/pre-push`, which git runs on every push once a clone sets `core.hooksPath` to `.github/hooks`. It refuses a push to a
protected branch, a bad branch name, an unclean tree, a branch behind `origin/main`, or any push while a Squad sync hook could run in
the clone, then runs the Pre-push steps in order and stops at the first that fails. See
[ADR 0014](docs/adr/0014-auth0-management-owns-its-ci-hooks-and-checks.md) and
[ADR 0019](docs/adr/0019-squad-state-moves-to-the-orphan-backend.md).
_Avoid_: Gate script, pre-push review (there is none)

**Pre-push step**:
One check the Pre-push hook runs: a `.github/hooks/pre-push.d/NN-name.sh` file, run in number order, which passes, fails or skips (exit 78,
saying why). The steps are the repo's script tests, `prepare.sh`, `dotnet format`, the build, the tests, coverage, markdownlint and yamllint;
actionlint and zizmor are optional steps, off by default. A new check is a new step file.
_Avoid_: Stage, job (that is a CI job)

**E2E opt-out**:
The per-clone switch that leaves the E2E tests out of the Pre-push hook: `git config --local prepush.e2e false`, or `PREPUSH_E2E=0` for one
push. E2E runs by default; with it off, coverage below the threshold only warns. CI runs E2E on every
PR that changes code, and has no opt-out.
_Avoid_: Skip flag, `GATE_SKIP_E2E` (the planned gate's switch, never built)

**Coverage threshold**:
The minimum merged line coverage, 95, in `.github/ci/coverage-threshold`. `.github/ci/check-coverage.sh` enforces it in CI and in the
Pre-push hook, and fails when the file is missing or its value isn't a number from 0 to 100.
_Avoid_: Coverage target, coverage goal

**Squad**:
The team of AI agents that works on this repo alongside the Baseline. Its shared state lives in `.squad/` in the Primary checkout.
See [ADR 0012](docs/adr/0012-squad-is-kept-alongside-the-baseline.md).
_Avoid_: Bots, the agents (when the team is meant)

**Squad sync hook**:
A block that Squad's own installer writes into a git hook, after a marker line, to run `squad sync`, which pushes Squad's state with
nothing scanning it. This repo never installs one: the Pre-push hook and the pre-commit hook refuse while one could run in the clone.
See [ADR 0019](docs/adr/0019-squad-state-moves-to-the-orphan-backend.md).
_Avoid_: Sync hook (alone), Squad hook (when the tracked hooks in `.github/hooks` are meant)
