#!/usr/bin/env bash
# This repo's Adapt decisions on Owned Baseline files, which a re-Apply of the
# repo-ci-baseline Template overwrites: D6 (coverage threshold 95), D11 (the
# Squad ignores stay) and D4 (no Sandcastle workflow). A re-Apply that drops
# one fails the local gate, so it is re-added in the same PR.
# Usage: bash .github/ci/tests/baseline-adaptations.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
PASSED=0
FAILED=0
result() {
  if [[ "$2" == 0 ]]; then
    PASSED=$((PASSED + 1))
    echo "ok   - $1"
  else
    FAILED=$((FAILED + 1))
    echo "FAIL - $1"
  fi
}
# has <file> <line>...: true when the file holds each line, whole.
has() {
  local file="$ROOT/$1" line
  shift
  for line in "$@"; do grep -qxF -- "$line" "$file" || return 1; done
}

[[ "$(tr -d '[:space:]' < "$ROOT/.github/ci/coverage-threshold")" == 95 ]]
result "D6: .github/ci/coverage-threshold is 95" $?
has .gitignore .squad/orchestration-log/ .squad/log/ .squad/decisions/inbox/ .squad/sessions/ .squad-workstream "*.local-backup"
result "D11: .gitignore keeps the Squad runtime block" $?
has .markdownlint-cli2.jsonc '    ".squad/**",' '    ".github/skills/**",' '    ".github/agents/**",' '    ".claude/agents/**",'
result "D11: markdownlint ignores the Squad-owned files" $?
has .yamllint.yml '  .squad/' '  .github/workflows/squad-heartbeat.yml' '  .github/workflows/squad-issue-assign.yml' \
  '  .github/workflows/squad-triage.yml' '  .github/workflows/sync-squad-labels.yml'
result "D11: yamllint ignores .squad/ and the Squad workflows" $?
grep -q '^\[{\.squad/\*\*,' "$ROOT/.editorconfig"
result "D11: .editorconfig leaves the Squad-owned files alone" $?
[[ ! -e "$ROOT/.github/workflows/sandcastle.yml" ]]
result "D4: there is no Sandcastle workflow" $?

echo
echo "baseline adaptations: $PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
