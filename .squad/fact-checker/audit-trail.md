# Fact Checker Audit Trail

> Append-only evidence log. Entries are succinct — verdict + citation, never raw source material.

<!-- Fact Checker appends findings below -->

## 2026-11-28 — Integration plan external claims (docs/plans/2026-11-28-auth0-management-integration-plan.md)

- .NET 11 GA 2026-11-10, STS, SDK 11.0.100; .NET 10 LTS — ✅ dotnet releases-index.json
- C# 15 default for net11.0 — ✅ local SDK 11.0.100 msbuild: LangVersion=15.0
- Microsoft.AspNetCore.Mvc.Testing 11.0.0 GA on nuget.org (2026-11-10) — ✅
- Aspire 13.6.5 lib TFMs net8/9/10 only; Aspire 17.0.0 (2026-11-18) adds net11.0; Aspire.AppHost.Sdk deprecated in 17 in favour of Microsoft.NET.Sdk AppHosts — ✅ nuget nuspec + gh release microsoft/aspire v17.0.0. Plan should name Aspire 17 for D8.
- Auth0.ManagementApi latest 10.7.0 (plan cites 10.6.0 from cache) — ⚠️; ManagementClient, ClientCredentialsTokenProvider (caches+refreshes), Users.Roles List/Assign/Delete, Roles.ListAsync — ✅ 10.7.0 XML docs
- Scopes: GET users/{id}/roles = read:users+read:roles+read:role_members; POST = update:users / create:role_members; DELETE = update:users / delete:role_members; GET roles = read:roles — ⚠️ auth0.com Management API v2 reference; all-vs-any ambiguous, verify on dev tenant
- FluentAssertions 8: free for non-commercial and open-source, paid per-seat for commercial; v7 Apache-2.0; AwesomeAssertions Apache-2.0 — ✅ xceed FAQ + nuspec
- pnpm: packages: needed for subdir; allowBuilds real, onlyBuilt/ignoredBuilt removed in v11; strictDepBuilds default true -> ERR_PNPM_IGNORED_BUILDS — ✅ pnpm.io/pnpm-workspace_yaml, /settings/build
- zizmor dangerous-triggers (error/high) and artipacked (warning/medium) — ✅ local zizmor 1.33.1 + docs.zizmor.sh/audits; config .github/zizmor.yml or zizmor.yml, rules.<id>.ignore: [file:line] — ✅ docs.zizmor.sh/configuration

## 2026-11-28 — Aspire 17 claims in ADR 0004 and README (chore/write-context-docs), recorded by Wash from the release notes

- Aspire 17.0.0 (published 2026-11-18): `AddProject`, `AddCSharpApp` and `Aspire.AppHost.Sdk` "remain available but are deprecated in favor of path-based .NET project registration and standard `Microsoft.NET.Sdk` AppHosts"; "C# AppHosts also require the Aspire CLI bundle"; minimum supported .NET is now .NET 10 — ✅ `gh release view v17.0.0 -R microsoft/aspire`, https://github.com/microsoft/aspire/releases/tag/v17.0.0 (recorded by Wash, not the Fact Checker)

## 2026-11-28: DA review of the pytest-to-xUnit migration issue drafts (parent, #A, #B, #C, #D). Advisory.

Evidence from worktree chore-standardize-baseline at 803a336, and chore-port-script-tests at f924dce. The suite was run read-only (pytest 9.2.0, pyyaml 6.0.3, Python 3.12, throwaway uv environment).

- ❌ "1,573 cases across 11 files": 1580 collected, 1573 passed, 7 skipped; 10 test files plus conftest.py.
- ✅ The 7 skips are one parametrized test, test_claude_review_workflow.py:1288 (`importorskip("jsonschema")`). jsonschema is not in requirements-tests.txt, so they never run in CI.
- ❌ #B "seven test_claude_review_*.py suites (367 test functions)": six files, 344 functions, 528 cases. 367 = 344 + test_ci_gh_repo_job.py's 23.
- ✅ Seven `python3 -I - <<'PY'` heredocs in claude-review.yml (lines 186, 364, 663, 1454, 1673, 2139, 2609).
- ✅ #A function counts 23/6/5 (cases 23/11/5). ✅ #C 201 functions (1013 cases).
- ❌ "CI's ruff job and config": ruff is a step of python-tests (ci.yml:354), run `--isolated`; there is no ruff job and no config file.
- ❌ "workflow-structure" for test_ci_gh_repo_job.py: it runs the gh-repo job's bash against scratch repos with the real check_gh_repo.py and shfmt.
- ⚠️ "YamlDotNet (already pinned)": pinned only on chore/port-script-tests (Directory.Packages.props:29), not on phase 2. Same for tests/Scripts.Tests.* and .github/scripts/parity/.
- ✅ Dependabot pip entry exists (dependabot.yml:103). ✅ Eight entry scripts carry `#!/usr/bin/env dotnet`; config-pins pins the count at 8.
- ⚠️ gh-repo job runs the base branch's checker outside the checkout (ci.yml:226-238); the #C draft does not say how a C# checker keeps that.
- ⚠️ Parity on the port branch is recorded cases run by tests/Scripts.Tests.Integration, not a live old-vs-new run.

## 2026-11-30 PR #147 JsonSchema.Net licence claims
- C1 OK: 8.0.5 exists; nuspec license expression MIT (api.nuget.org/v3-flatcontainer/jsonschema.net/8.0.5/jsonschema.net.nuspec). Last 8.x on NuGet; 9.0.0 is next.
- C2 OK: 9.0.0 to 9.2.1 nuspec has license type=file OSMFEULA.txt, requireLicenseAcceptance=true (not MIT/OSI).
- C3 OK: dependabot.yml nuget ignore ">= 9"; Directory.Packages.props pins 8.0.5.
- Vulns: NuGet vulnerability feed (2026-11-30) and GitHub advisories query show none for JsonSchema.Net.
- TFM: 8.0.5 targets net8.0, net9.0, net10.0, netstandard2.0; net11.0 is covered through netstandard2.0 or net10.0 fallback.
- Not verified: OSMFEULA.txt text, GitHub release notes (not fetched).

## 2026-12-01 .NET 11 / C# 15 research verification (Mal)
- Re-fetched S1, S2, S3, S5, S7, S9, S12, S13, S20 fresh from raw GitHub/devblogs; read repo files narrowly; checked Auth0 SDK 1.12.0 source via gh.
- Verdicts: issues 1 (CA1034, not tested empirically), 2, 4, 5 stand; 3 stands (Auth0 sends max_age only if Auth0WebAppOptions.MaxAge is set; repo never sets it); 6 stands with caveat that `safe` is C# 16 per Roslyn main.
- Corrections: Runtime Async S3 is internally inconsistent on default (S1 does not conflict); OTel 1.21.0 duplicate-tag detection unconfirmed; the CI test step has no step-level timeout, only the job-level 45 minutes.
