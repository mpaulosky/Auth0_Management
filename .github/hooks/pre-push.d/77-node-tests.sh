#!/usr/bin/env bash
# The Node tests in .github/scripts/tests, as CI's Auto-merge tests job runs them: node --test over every *.test.mjs
# there, in name order (#53). A helper module without .test is no suite. With none at all the step skips.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

suites=()
for suite in .github/scripts/tests/*.test.mjs; do
  [[ -f "$suite" ]] && suites+=("$suite")
done
((${#suites[@]} > 0)) || step_skip "There are no .github/scripts/tests/*.test.mjs to run."

need_tool node "Install Node.js 22 or later, the version CI's Auto-merge tests job uses: https://nodejs.org/en/download"
node --test "${suites[@]}" || step_fail "The Node tests failed (shown above): ${suites[*]}"
