# 0004. Target .NET 11 and C# 15, with Aspire 17

- **Status:** Accepted (the retarget is done: #108, merged as `dad02bf` on 2026-11-30), amended by [ADR 0015](0015-aspire-17-moves-before-the-net-11-retarget.md) (Aspire 17 moves first, on its own)
- **Date:** 2026-11-28

## Context

`global.json` pins the .NET SDK 11.0.100, but the projects still target `net10.0` with `LangVersion` 14, as generated.
.NET 11 is generally available (SDK 11.0.100, released 2026-11-10) and is a Standard Term Support release. C# 15 is the default language
for `net11.0`. Aspire 13.6.5 has no `net11.0` target; Aspire 17.0.0 (released 2026-11-18) adds one. Its
[release notes](https://github.com/microsoft/aspire/releases/tag/v17.0.0) say `AddProject`, `AddCSharpApp` and `Aspire.AppHost.Sdk`
remain available but are deprecated, in favour of path-based .NET project registration and standard `Microsoft.NET.Sdk` AppHosts,
and that C# AppHosts also require the Aspire CLI bundle.

## Decision

Move every project to `net11.0` and C# 15, dropping the explicit `LangVersion`, with the `Microsoft.AspNetCore.*` 11.0.0 packages and Aspire 17.0.0.
Do it as one chore before any Auth0 feature work: first the smallest bump that builds, with the deprecation warnings suppressed only in the
affected projects, then a second chore that moves the AppHost off the deprecated APIs and removes the suppressions.

## Consequences

- A test pins the target framework, so a project can't drift back.
- Warnings are errors, so the deprecation suppressions are scoped and tracked until the migration chore removes them.
- .NET 11 is supported for a shorter time than an LTS release, so the next upgrade comes sooner.
