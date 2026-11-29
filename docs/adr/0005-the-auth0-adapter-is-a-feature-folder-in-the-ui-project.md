# 0005. The Auth0 adapter is a feature folder in the UI project

- **Status:** Accepted
- **Date:** 2026-11-28

## Context

The UI project is organized in feature slices, `src/UI/Components/Features/<Feature>/`, each holding everything its use case needs and
depending on no other slice. The UI project references only `Domain` (the Shared Kernel) and `ServiceDefaults`, and the architecture tests
enforce both rules. The Management API adapter needs a home: a separate project, or a folder in the UI project.

## Decision

Keep feature slices in the UI project. The Management API adapter lives in a feature folder, `src/UI/Components/Features/Auth0Management/`,
not in a separate project. The user and role slices depend on its app-owned ports, never on `Auth0.ManagementApi` types.

## Consequences

- The solution keeps its shape, and the existing slice and project-reference rules cover the new code.
- The architecture tests must allow the adapter folder, keep `Auth0.ManagementApi` out of every other slice, and keep `Domain` free of the SDK.
- If the adapter is ever needed by a second app, moving it to its own project needs a new ADR.
