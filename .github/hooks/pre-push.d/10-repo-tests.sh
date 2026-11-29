#!/usr/bin/env bash
# The repo's own script tests: each .github/ci/tests/*.test.sh, run with bash. Every one runs, then any failure fails.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

ran=0
failed=()
for test in .github/ci/tests/*.test.sh; do
  [[ -f "$test" ]] || continue
  echo "── $test"
  bash "$test" || failed+=("$test")
  ran=$((ran + 1))
done

((ran > 0)) || step_skip "There are no .github/ci/tests/*.test.sh to run."
((${#failed[@]} == 0)) || step_fail "Repo tests failed: ${failed[*]}"
echo "✅ ${ran} repo test file(s) passed."
