<!-- security-audit -->
# Security audit of `o/r`

**1 finding**: settings that fall short of .github/security-audit.json, or that the audit couldn't read.

## Dependabot alerts

State:

- No open alerts.
- No dismissed alerts.

## Code scanning alerts

State:

- No open alerts.
- No dismissed alerts.

## Secret scanning and push protection

State:

- `secret_scanning`: `enabled`
- `secret_scanning_push_protection`: `enabled`
- `dependabot_security_updates`: `enabled`

## Branch protection and rulesets on main

State:

- Classic branch protection: none (the rulesets protect main).
- Rules on main: `deletion`, `non_fast_forward`, `required_linear_history`, `pull_request`, `required_status_checks`, `code_scanning`.
- Required status checks: `Auto-merge tests`, `Branch name`, `Build Solution`, `Cleanup script tests`, `Hook tests`, `PR title`, `PR watcher script tests`, `Test Suite`, `actionlint`, `markdownlint`, `shellcheck`, `yamllint`, `zizmor`.
- Required approvals: 0.
- Required code scanning tools: `CodeQL` (alerts_threshold `errors`, security_alerts_threshold `high_or_higher`).
- Ruleset `main-rules` (ID `7`): `active`, 0 bypass actors.

## Actions permissions

State:

- Actions enabled: `true`; allowed_actions: `all`; sha_pinning_required: `true`.
- default_workflow_permissions: `read`; can_approve_pull_request_reviews: `false`.
- Fork PR approval_policy: `first_time_contributors`.

## Environments

Findings:

- Couldn't read environment `security-audit`'s deployment branch policies: HTTP 0 `error connecting to api.github.com`. The audit token needs Actions: read.

State:

- Environment `github-pages`: jobs from the branches its policies name can run in it.
- Environment `security-audit`: jobs from the branches its policies name can run in it.
- Environment `github-pages`'s branch policies: `branch:main`.

## Deploy keys and webhooks

State:

- No deploy keys.
- No webhooks.

## Secret names

State:

- Actions secrets: `CLAUDE_CODE_OAUTH_TOKEN`, `RELEASE_PR_PAT`, `TEST_ENV`.
- Dependabot secrets: none.
- Environment `github-pages` secrets: none.
- Environment `security-audit` secrets: `SECURITY_AUDIT_TOKEN`.
