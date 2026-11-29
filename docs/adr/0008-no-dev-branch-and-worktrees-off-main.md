# 0008. No dev branch; every change in a worktree off main

- **Status:** Accepted
- **Date:** 2026-11-28

## Context

Squad's default git workflow has a `dev` branch and `squad/` branches; the Baseline has only `main` and short-lived branches named
`feature/<issue>-<slug>`, `fix/<issue>-<slug>`, `hotfix/<issue>-<slug>` or `chore/<slug>`. Several agents work at once, so changes made
in one shared checkout would collide.

## Decision

`main` is the only long-lived branch. There is no `dev` branch. Every change is made on its own Baseline-named branch, in its own worktree,
at `../Auth0_Management-worktrees/<branch with / replaced by ->`, made off `main`, and it merges back to `main` by PR.

The Primary checkout stays on `main` and holds pulls, dry runs and Squad team state; nobody commits there.

## Consequences

- The branch-name check rejects `dev`, `insiders` and `squad/*` names, and Squad's dev-first workflow does not apply here.
- Each worktree has its own `node_modules` and build output, so it starts with `pnpm install --frozen-lockfile`.
- Agents edit only inside their worktree, and read and write `.squad/` state against the Primary checkout.
- [docs/PROCESS.md](../PROCESS.md), from the Baseline, has the commands for making and removing worktrees.
