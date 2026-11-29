# 0010. Auth0 settings live in the UI project's user-secrets

- **Status:** Accepted (removing the role claim fallback is planned, not yet done)
- **Date:** 2026-11-28

## Context

The app needs the tenant domain, the Sign-in application's client id and secret, the role claim namespace and, later, the M2M application's
credentials. The repository is public. The generated code also has a hard-coded fallback for the role claim namespace:
`Auth0Options.DefaultRoleClaimType`, the template URL that `RoleClaimType` defaults to when the setting is missing.

## Decision

All Auth0 settings are set in the UI project's .NET user-secrets, which the AppHost shares, and the code reads them from configuration.
No real value goes in `appsettings*.json`, source, tests, docs or Squad state, and nobody reads or prints the secret values.
The role claim namespace comes from configuration too, never from a hard-coded URL. The template fallback is removed, not replaced
by another URL, in the phase 7 rebrand chore (D10).

## Consequences

- A fresh clone does not sign in until its user-secrets are set; the [README](../../README.md) lists the key names, with placeholder values.
- The options are validated on start, so a missing `Auth0:Domain`, `Auth0:ClientId` or `Auth0:ClientSecret` fails with an error that
  names the setting. A missing `Auth0:RoleClaimType` does not fail yet: it falls back to the template URL until the phase 7 chore
  removes the default, and from then on it fails the same way.
- Tests use fake values, and CI uses repository secrets only for opt-in live tests.
