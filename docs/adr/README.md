# Architecture Decision Records

Each record is one decision, with its Context, Decision and Consequences. A decision that changes is replaced by a new record, not edited away.
The terms are defined in [CONTEXT.md](../../CONTEXT.md).

The numbers keep the meaning the code already cites. ADRs 0001, 0002, 0005, 0006 and 0007 came with the Blazor-Server Template, and the
architecture tests and `src/Domain/README.md` cite them, so they are recorded retroactively from what the code enforces. The decisions
made for this app take 0003, 0004 and 0008 onward. `AdrLinkTests` fails if a cited ADR file or number has no record.

| ADR | Decision | Status |
| --- | --- | --- |
| [0001](0001-shared-kernel-in-domain-project.md) | The Shared Kernel is in the Domain project | Accepted (retroactive) |
| [0002](0002-unattended-sandcastle-on-a-hosted-runner.md) | Unattended Sandcastle on a hosted runner | Superseded by 0013 |
| [0003](0003-scope-is-viewing-users-and-assigning-roles.md) | The scope is viewing users and roles, and assigning roles | Accepted |
| [0004](0004-target-dotnet-11-csharp-15-and-aspire-17.md) | Target .NET 11 and C# 15, with Aspire 17 | Accepted (done in #108, amended by 0015) |
| [0005](0005-feature-slices-live-in-the-ui-project.md) | Feature slices live in the UI project, including the Auth0 adapter | Accepted (retroactive, extended) |
| [0006](0006-servicedefaults-is-cross-cutting-aspire-wiring.md) | ServiceDefaults is cross-cutting Aspire wiring | Accepted (retroactive) |
| [0007](0007-ui-security-holds-cross-cutting-code.md) | UI.Security holds cross-cutting security code | Accepted (retroactive) |
| [0008](0008-no-dev-branch-and-worktrees-off-main.md) | No dev branch; every change in a worktree off main | Accepted |
| [0009](0009-the-local-gate-mirrors-ci-on-every-push.md) | The local gate mirrors CI and runs on every push | Accepted (amended by 0014 and 0019) |
| [0010](0010-auth0-settings-live-in-the-ui-user-secrets.md) | Auth0 settings live in the UI project's user-secrets | Accepted (fallback removal planned) |
| [0011](0011-pnpm-fails-on-stale-dependencies.md) | pnpm fails on stale dependencies instead of reinstalling | Accepted |
| [0012](0012-squad-is-kept-alongside-the-baseline.md) | Squad is kept alongside the Baseline | Accepted (amended by 0014) |
| [0013](0013-no-sandcastle-for-now.md) | No Sandcastle for now | Accepted |
| [0014](0014-auth0-management-owns-its-ci-hooks-and-checks.md) | Auth0_Management owns its CI, hooks and checks; nothing is re-applied from a Template | Accepted (0016's amendment superseded by 0017) |
| [0015](0015-aspire-17-moves-before-the-net-11-retarget.md) | Aspire 17 moves before the .NET 11 retarget | Accepted |
| [0016](0016-fixes-to-template-owned-files-are-tracked-for-the-port.md) | Fixes to Template-owned files are made here and tracked for the port | Superseded by 0017 |
| [0017](0017-fixes-made-here-are-not-ported-to-the-template.md) | Fixes made here are not ported to the Template | Accepted |
| [0018](0018-the-held-file-classifier-exists-once-in-csharp.md) | The held-file classifier exists once, in C#, and both workflows call it | Accepted |
| [0019](0019-squad-state-moves-to-the-orphan-backend.md) | Squad's mutable state moves to the orphan backend, behind guards that merge first | Accepted |
