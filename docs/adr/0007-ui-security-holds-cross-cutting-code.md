# 0007. UI.Security holds cross-cutting security code

- **Status:** Accepted. Recorded retroactively on 2026-11-28 from what the code and architecture tests enforce.
- **Date:** 2026-11-28 (the original decision came with the Blazor-Server Template; its date and rationale are not recorded here)

## Context

Several feature slices redirect to a visitor-supplied `returnUrl`: the `Authentication`, `Themes` and `Palettes` endpoints. A slice can't
depend on another slice ([ADR 0005](0005-feature-slices-live-in-the-ui-project.md)), and the check is not a business concept, so it
belongs in neither a slice nor the Shared Kernel. `tests/Architecture.Tests/UiTests.cs` cites this ADR for where that code lives.

## Decision

Cross-cutting security code lives in the UI project's `UI.Security` namespace, `src/UI/Security/`. It holds `LocalReturnUrl`, which
resolves a `returnUrl` to a local path, or `/`, so an endpoint can't be made to redirect off the app.

Feature slices may depend on `UI.Security`, and `UI.Security` never depends on a feature slice. `UiTests` fails on any such dependency,
and on an empty `UI.Security` namespace, so a typo can't pass the rule.

## Consequences

- Every redirect to a visitor-supplied URL goes through `LocalReturnUrl.OrRoot`, so the open-redirect check is in one place.
- New cross-cutting security code goes in `UI.Security`, not in whichever slice needs it first.
