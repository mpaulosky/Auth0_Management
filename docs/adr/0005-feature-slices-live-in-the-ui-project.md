# 0005. Feature slices live in the UI project

- **Status:** Accepted. Recorded retroactively on 2026-11-28 from what the code and architecture tests enforce, then extended
  with the Auth0 Management API adapter (D7).
- **Date:** 2026-11-28 (the original decision came with the Blazor-Server Template; its date and rationale are not recorded here)

## Context

The app came from the Blazor-Server Template. Its UI project is organized in feature slices,
`src/UI/Components/Features/<Feature>/` (today `Admin`, `Authentication`, `Home`, `Palettes`, `Profile` and `Themes`), and
`tests/Architecture.Tests/UiTests.cs` cites this ADR for those rules. The Shared Kernel is in its own project
([ADR 0001](0001-shared-kernel-in-domain-project.md)). The Auth0 Management API adapter needs a home: a separate project, or a folder in
the UI project.

## Decision

Feature slices live in the UI project, not in projects of their own:

- Each slice holds everything its use case needs (entities, feature logic, validators, components and endpoints), and depends on no
  other slice. `UiTests` fails on any dependency from one slice's namespace on another's.
- The UI project references only `Domain`, the Shared Kernel. Amendment: it may also reference `ServiceDefaults`
  ([ADR 0006](0006-servicedefaults-is-cross-cutting-aspire-wiring.md)). Any other project reference must be allowed deliberately.
- Only the `Authentication` slice depends on the Auth0 sign-in SDK, `Auth0.AspNetCore.Authentication`.

The Management API adapter is a slice folder too, `src/UI/Components/Features/Auth0Management/`, not a separate project. The user and
role slices depend on its app-owned ports, never on `Auth0.ManagementApi` types, and the ports expose only the reads and role assignment
that [ADR 0003](0003-scope-is-viewing-users-and-assigning-roles.md) allows.

## Consequences

- The solution keeps its shape, and the existing slice and project-reference rules cover the new code.
- Code that more than one slice needs, and that is not a business concept, goes in the Shared Kernel or in cross-cutting UI code
  ([ADR 0007](0007-ui-security-holds-cross-cutting-code.md)), never in another slice.
- The architecture tests must allow the adapter folder, keep `Auth0.ManagementApi` out of every other slice, and keep `Domain` free of the SDK.
- If the adapter is ever needed by a second app, moving it to its own project needs a new ADR.
