# 0007. pnpm fails on stale dependencies instead of reinstalling

- **Status:** Accepted
- **Date:** 2026-11-28

## Context

The UI build runs the Tailwind CLI through `pnpm exec`, with `pnpm-lock.yaml` as an input. pnpm 12 checks dependencies before `pnpm exec`
and `pnpm run`, and by default installs them when they are stale. That quietly rewrote a stale `pnpm-lock.yaml` during `dotnet build`,
so the lockfile tests, which run after the build, could never fail.

## Decision

`pnpm-workspace.yaml` sets `verifyDepsBeforeRun: error`. A build with stale dependencies fails instead of reinstalling them.
`PnpmWorkspaceTests.PnpmWorkspaceYaml_VerifyDepsBeforeRun_IsError` pins the setting.

## Consequences

- After a pull or edit that changes `pnpm-lock.yaml` or any `package.json`, run `pnpm install` at the repo root before `dotnet build`.
  Otherwise the build fails (`dotnet test` shows only MSB3073; `pnpm exec` shows `ERR_PNPM_VERIFY_DEPS_BEFORE_RUN`).
- A fresh clone is not affected, because the build runs a frozen install when there is no `node_modules`, and CI installs with
  `--frozen-lockfile` before it builds.
- The build never rewrites the lockfile, so a lockfile test failure is real.
