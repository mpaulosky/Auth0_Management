# Auth0 Management

<!-- The squad:begin/squad:end block is written by Squad (squad upgrade,
squad client sync), which keeps the text outside it. Its long line is
Squad's, so MD013 is turned off for the block only. -->
<!-- markdownlint-disable MD013 -->
<!-- squad:begin (managed by Squad; do not edit between markers) -->
## Squad

This project uses Squad through the Squad Claude Code plugin. Install it once (`claude plugin marketplace add github/squad`, then `claude plugin install squad@squad`) and run `claude`: `.claude/settings.json` starts the `squad:squad` coordinator to work with the team defined in `.squad/team.md`. Shared state is served by the plugin's `squad_state` MCP server.
<!-- squad:end -->
<!-- markdownlint-enable MD013 -->

## Agent skills

### Issue tracker

Issues live in this repo's GitHub Issues, used through the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

The five default triage labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human` and `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` at the repo root (created when needed) and `docs/adr/`. See `docs/agents/domain.md`.
