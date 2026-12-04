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
| Security-sensitive changes (auth, scopes, secrets, workflow permissions, PR-content handling) | Kaylee or Zoe (implement) + River (security review) + Mal (code review) | Management API scopes, client credentials, RBAC, `pull_request_target`, token use |
| Security audits (local and origin), security CI scope, security alert triage | River | "River, audit", Dependabot / code-scanning alerts, zizmor findings, secret-scanning and branch-protection status |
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

## Review Economy (owner decision 6d525bfe, 2026-11-30)

1. **Models and effort (amended by owner decisions 05e63767, c216ed6c, 1deed528 and 269bb517, 2026-12-04).**
   - Authors, local reviews (round 1 and round 2) and final reviews run on Fable, the `defaultModel` in `config.json`. The charters
     of Mal, River, Kaylee, Zoe, Simon, Wash, Rai and Ralph also set `Preferred: fable` (decision 269bb517), which `squad upgrade`
     writes as `model: fable` into each one's `.claude/agents/<member>.md`.
   - Scribe and Fact Checker run on Sonnet, set in `agentModelOverrides` in `config.json`. Their charters name no model.
   - Sonnet for any triage and Haiku for status lookups are the owner's standing directives for those spawns. The coordinator passes
     them as a per-spawn directive, which outranks `agentModelOverrides`, `defaultModel` and the charter. Every other spawn resolves
     from `config.json`, where a member's `agentModelOverrides` entry outranks `defaultModel`.
   - Every spawn of a member runs at medium effort: authors, successors, local and final reviews (decision 1deed528), and Scribe
     and Fact Checker too (decision 269bb517). Squad sets the effort in each member's file: `squad upgrade` writes
     `defaultReasoningEffort` from `config.json` as `effort: medium` into every `.claude/agents/<member>.md`. Claude Code's `Agent`
     tool also takes an `effort` parameter, which would override the member's file for that spawn, so the coordinator passes no
     `effort` on an `Agent` call unless the owner directs one for that spawn. Run `squad upgrade` again after changing
     `defaultReasoningEffort`, and commit only what it changes under `.claude/agents/`: it also rewrites and creates
     `.github/workflows/` files, which this repository keeps as they are, so revert those.
   - A successor after a rejection is an author, so it runs on Fable at medium effort. That replaces Q36 a's Opus at high effort
     (decisions 05e63767 and 1deed528). Q36 a's brief, to sweep the whole class of each finding, stands.
2. **No separate triage.** The local reviewer probes each finding and writes the fix list itself, which goes straight to the author. Mal rules
   only on disputed findings and on scope or owner calls.
3. **River's final review only when security is in scope:** secrets, workflows or their permissions, auth or scopes, PR-content handling, the
   config-pins checks and their callers. Otherwise Mal's final review is the only one.
4. **Sampled evidence.** Reviewers re-run two or three of the author's mutants or tests, not the whole table.
5. **Short reports.** About 150 words, with the detail in a file under `/tmp`.
6. **At most 3 open PRs.** No new issue starts while 3 or more PRs are open. Keep PRs small.
7. **AI review (Q61 a, Q62 a, Q64 c, Q65 a).** Copilot's review of a PR's current head replaces Claude Review's. Claude
   Review covers any head Copilot hasn't reviewed (Q64 c, revisited in #224). Copilot threads are handled like Claude's
   findings. For one the author agrees with, fix it, reply "Fixed in <sha>: <what changed>." and resolve it. For one the
   author declines, reply "Left for the owner." and leave it unresolved. When the Claude Review loop is exhausted, a head
   no Claude review covers waits for a person, even after Copilot reviews it (Q65 a). Auto-merge waits for the team's
   final approval in the PR's `## Review rounds` record (Q54 a).

## Work Type → Agent

| Work Type | Primary | 1st backup | 2nd backup |
|-----------|---------|------------|------------|
| Lead / Architect | Mal | — (River gives Mal's final reviews when he's an author) | — |
| .NET Backend Engineer | Kaylee | Simon | Zoe |
| Blazor Frontend Engineer | Wash | Kaylee | Simon |
| DevOps Engineer | Zoe | Kaylee | River |
| Test Engineer | Simon | Kaylee | Wash |
| Security Engineer | River | Zoe | Mal |

## Backup successors (owner decision Q35 a, 2026-12-02)

When a reviewer rejects work, the coordinator gives the revision to the locked-out author's 1st backup from the table above, then
the 2nd backup.

1. **Skip down the list.** A backup is skipped when they are locked out of that subject, are the rejecting reviewer, or are already
   authoring in another lane. When both backups are skipped, the coordinator picks another member and says why in the spawn
   acknowledgment.
2. **Keep reviewers free.** A member who becomes an author on a PR doesn't review its later rounds. Pick backups so that a reviewer
   for the next round, and a final reviewer, remain. When Mal is an author, River gives the final review.
3. The authors locked out before a lockout record was cleared stay locked out of that subject, even if `squad lockout` lists them as
   eligible again.
