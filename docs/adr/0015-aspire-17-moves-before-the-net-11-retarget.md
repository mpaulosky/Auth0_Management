# 0015. Aspire 17 moves before the .NET 11 retarget

- **Status:** Accepted
- **Date:** 2026-11-29
- **Amends:** [ADR 0004](0004-target-dotnet-11-csharp-15-and-aspire-17.md) (the order of the move, and how the Aspire deprecations are handled)

## Context

ADR 0004 moves to `net11.0`, C# 15 and Aspire 17.0.0 in one chore: first the smallest bump that builds, with the Aspire 17 deprecation
warnings suppressed, then a second chore that moves the AppHost off the deprecated APIs.

Dependabot's #20 bumped Aspire to 17.0.0 on its own and failed the Release build: `AddProject<T>` is obsolete in Aspire 17 (CS0618), and
warnings are errors. Aspire 17.0.0 still supports `net10.0`, so the Aspire step doesn't need the retarget. The owner's other Aspire
repos each moved to Aspire 17 by itself, migrating straight off the deprecated APIs.

## Decision

Split the move into two chores, in this order:

1. **Aspire 17, on `net10.0` (done: #24, merged as `9588144`).** `Aspire.Hosting.AppHost` and `Aspire.Hosting.Testing` moved to 17.0.0.
   The AppHost became a `Microsoft.NET.Sdk` project that registers the UI with `AddDotnetProject` from `Aspire.Hosting.Dotnet`. The build
   gets the Aspire CLI bundle through `dnx`, which `.github/ci/expose-dnx.sh` puts on `PATH` in CI. Nothing is suppressed: the migration
   off `Aspire.AppHost.Sdk` and `AddProject` was part of this chore, not a later one.
   Dependabot's ignore of `Aspire.*` major updates only waited for this move. A separate chore, #34
   (`chore/remove-aspire-ignore`), removes it from `.github/dependabot.yml`.
2. **.NET 11 and C# 15 (`chore/upgrade-net11`), next.** Every project moves to `net11.0` and C# 15, dropping the explicit
   `LangVersion`, with the `Microsoft.AspNetCore.*` 11.0.0 packages and a test that pins the target framework.
   Done on 2026-11-30: #108 merged as `dad02bf`, closing #107.

Both still come before any Auth0 feature work. The rest of ADR 0004 stands.

## Consequences

- No deprecation suppression is added or tracked; ADR 0004's consequence about scoped suppressions no longer applies.
- Aspire's major updates reach Dependabot again since #34 (`chore/remove-aspire-ignore`) merged. `dependabot-auto-merge.yml` never arms auto-merge for them,
  and `pr-automerge.yml` holds them for a person since #35 merged as `58f68ce`, so each one is reviewed by hand; the ignore came off only after #35.
- The framework pin test comes with the .NET 11 chore, not with #24. Resolved on 2026-11-30: `TargetFrameworkTests` came with #108 (`dad02bf`).
- Until the .NET 11 chore lands, the projects stay on `net10.0` while `global.json` pins the 11.0.100 SDK.
  Resolved on 2026-11-30: #108 (`dad02bf`) moved every project to `net11.0`, with C# 15 as the default language.
