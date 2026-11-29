# 0002. Target .NET 11 and C# 15, with Aspire 17

- **Status:** Accepted (the retarget is planned, not yet done)
- **Date:** 2026-11-28

## Context

`global.json` pins the .NET SDK 11.0.100, but the projects still target `net10.0` with `LangVersion` 14, as generated.
.NET 11 is generally available (SDK 11.0.100, released 2026-11-10) and is a Standard Term Support release. C# 15 is the default language
for `net11.0`. Aspire 13.6.5 has no `net11.0` target; Aspire 17.0.0 (released 2026-11-18) adds one, and deprecates `Aspire.AppHost.Sdk`,
`AddProject` and `AddCSharpApp`.

## Decision

Move every project to `net11.0` and C# 15, dropping the explicit `LangVersion`, with the `Microsoft.AspNetCore.*` 11.0.0 packages and Aspire 17.0.0.
Do it as one chore before any Auth0 feature work: first the smallest bump that builds, with the deprecation warnings suppressed only in the
affected projects, then a second chore that moves the AppHost off the deprecated APIs and removes the suppressions.

## Consequences

- A test pins the target framework, so a project can't drift back.
- Warnings are errors, so the deprecation suppressions are scoped and tracked until the migration chore removes them.
- .NET 11 is supported for a shorter time than an LTS release, so the next upgrade comes sooner.
