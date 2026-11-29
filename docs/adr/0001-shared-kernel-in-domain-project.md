# 0001. The Shared Kernel is in the Domain project

- **Status:** Accepted. Recorded retroactively on 2026-11-28 from what the code and architecture tests enforce.
- **Date:** 2026-11-28 (the original decision came with the Blazor-Server Template; its date and rationale are not recorded here)

## Context

The app came from the Blazor-Server Template, which generates apps from one shared starting point. Every Generated App needs a few
building blocks no matter what it does or where it stores data: operation outcomes, and the names the Template itself relies on.
`tests/Architecture.Tests/DomainTests.cs` and `src/Domain/README.md` cite this ADR for where those building blocks live.

## Decision

The Shared Kernel is its own project, `src/Domain`, rather than a folder beside the feature slices. It holds:

- `Abstractions/Result.cs`: `Result` and `Result<T>`, which handlers return for expected failures instead of throwing.
- `Constants/ApplicationConstants.cs`: the Admin policy and role names, the Theme and Palette cookie names, and the Aspire resource name
  of the UI project.

The Shared Kernel depends on nothing. `Domain` references no other project and no package, and `DomainTests` fails if any of its types
depends on `UI`, `ServiceDefaults`, `Microsoft.AspNetCore` or `MongoDB`. It holds no business concepts and no persistence.

## Consequences

- Any Generated App can use the Shared Kernel, whatever its data store.
- Entities, feature logic and validators go in the UI project's feature slices ([ADR 0005](0005-feature-slices-live-in-the-ui-project.md)),
  not in `Domain`.
- The Auth0 SDKs stay out of `Domain`, so the Auth0 work adds no dependency to it.
