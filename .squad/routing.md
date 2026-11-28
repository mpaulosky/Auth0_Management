# Work Routing

How to decide who handles what.

## Routing Table

| Work Type | Route To | Examples |
|-----------|----------|----------|
| Architecture, solution layout, ADRs, scope decisions | Mal | Project structure, auth flow design, API boundaries |
| Issue triage (`squad` label), code review gate | Mal | Triage new issues, approve/reject PRs |
| Auth0 Management API integration, backend services, domain logic | Kaylee | Users/roles/clients/connections services, token handling, Auth0.ManagementApi SDK |
| Data access, configuration, secrets binding | Kaylee | Options pattern, user-secrets, caching of management tokens |
| Blazor UI, components, pages, styling | Wash | User list/detail pages, role assignment UI, forms & validation |
| CI/CD, GitHub Actions, build config, containers, releases | Zoe | Workflows, Directory.Build.props, CPM, Dockerfile, deployment |
| Tests (unit, integration, bUnit, E2E), coverage, test review | Simon | xUnit v3 tests, Auth0 API fakes, bUnit component tests |
| Security-sensitive changes (auth, scopes, secrets) | Kaylee (implement) + Mal (review) | Management API scopes, client credentials, RBAC |
| Responsible-AI / ship review | Rai | Pre-ship review of user-facing artifacts |
| Claim/package/API verification | Fact Checker | Verify Auth0 SDK APIs, endpoint behavior |

## Issue Routing

| Label | Action | Who |
|-------|--------|-----|
| `squad` | Triage: analyze issue, assign `squad:{member}` label | Lead |
| `squad:{name}` | Pick up issue and complete the work | Named member |

### How Issue Assignment Works

1. When a GitHub issue gets the `squad` label, the **Lead** triages it — analyzing content, assigning the right `squad:{member}` label, and commenting with triage notes.
2. When a `squad:{member}` label is applied, that member picks up the issue in their next session.
3. Members can reassign by removing their label and adding another member's label.
4. The `squad` label is the "inbox" — untriaged issues waiting for Lead review.

## Rules

1. **Eager by default** — spawn all agents who could usefully start work, including anticipatory downstream work.
2. **Scribe always runs** after substantial work, always as `mode: "background"`. Never blocks.
3. **Quick facts → coordinator answers directly.** Don't spawn an agent for "what port does the server run on?"
4. **When two agents could handle it**, pick the one whose domain is the primary concern.
5. **"Team, ..." → fan-out.** Spawn all relevant agents in parallel as `mode: "background"`.
6. **Anticipate downstream work.** If a feature is being built, spawn the tester to write test cases from requirements simultaneously.
7. **Issue-labeled work** — when a `squad:{member}` label is applied to an issue, route to that member. The Lead handles all `squad` (base label) triage.

## Work Type → Agent

| Work Type | Primary | Secondary |
|-----------|---------|----------|
| Lead / Architect | Mal | — |
| .NET Backend Engineer | Kaylee | — |
| Blazor Frontend Engineer | Wash | — |
| DevOps Engineer | Zoe | — |
| Test Engineer | Simon | — |
