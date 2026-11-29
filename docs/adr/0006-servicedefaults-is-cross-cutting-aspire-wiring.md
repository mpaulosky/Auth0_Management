# 0006. ServiceDefaults is cross-cutting Aspire wiring

- **Status:** Accepted. Recorded retroactively on 2026-11-28 from what the code and architecture tests enforce.
- **Date:** 2026-11-28 (the original decision came with the Blazor-Server Template; its date and rationale are not recorded here, beyond the tests citing issue #246)

## Context

The app runs under Aspire, and its host needs the same telemetry and health-check setup as any Aspire service.
`tests/Architecture.Tests/UiTests.cs` cites this ADR, with ADR 0005's amendment and issue #246, for why the UI project may reference
`ServiceDefaults`.

## Decision

`src/ServiceDefaults` is an Aspire shared project (`IsAspireSharedProject`) that wires a Generated App's host:

- `AddServiceDefaults` adds OpenTelemetry logging, metrics and tracing, and a `self` health check tagged `live`. It exports over OTLP only
  when `OTEL_EXPORTER_OTLP_ENDPOINT` is set, which the AppHost does, and it doesn't trace requests to the health endpoints.
- `MapDefaultEndpoints` maps `/health` (every check) and `/alive` (only the `live` checks), in Development only. A deployed app adds its
  own protected endpoints when its host needs them.

`ServiceDefaults` references no project in `src/` (`ServiceDefaultsTests`), and the UI project may reference it as well as `Domain`
([ADR 0005](0005-feature-slices-live-in-the-ui-project.md)).

## Consequences

- The UI's `Program.cs` calls `AddServiceDefaults` and `MapDefaultEndpoints`, and the feature slices don't set up telemetry themselves.
- Production has no unauthenticated health endpoints.
- `ServiceDefaults` stays free of app code, so it can't create a cycle with the UI project.
