#!/usr/bin/env bash
# This repo's branch policy (decision D1: no dev branch; main is the only
# long-lived branch; Squad's squad/ branches don't apply), checked against
# scripts/check-branch-name.sh. scripts/tests/check-branch-name.test.sh covers
# the standard itself, and pre-push.test.sh the hook's refusal of pushes to
# main and dev; these pin the branch names this repo must refuse, in the push
# and --pr forms, so an edit that loosens them fails the pre-push hook.
# Usage: bash .github/ci/tests/branch-policy.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
CHECK="$ROOT/scripts/check-branch-name.sh"

PASSED=0
FAILED=0

# expect <allowed|refused> <args...>
expect() {
  local outcome="$1" status
  shift
  bash "$CHECK" "$@" > /dev/null 2>&1
  status=$?
  if [[ "$outcome" == allowed && $status -eq 0 ]] || [[ "$outcome" == refused && $status -eq 1 ]]; then
    PASSED=$((PASSED + 1))
    echo "ok   - $* is $outcome"
  else
    FAILED=$((FAILED + 1))
    echo "FAIL - $* should be $outcome: exit $status"
  fi
}

for name in dev insiders main preview squad/12-add-login squad/add-login squad/; do
  expect refused "$name"
  expect refused --pr "$name"
done
expect allowed chore/standardize-baseline
expect allowed --pr feature/12-add-login

echo
echo "branch policy: $PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
