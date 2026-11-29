#!/usr/bin/env bash
# The test projects CI's discover_tests.cs finds, each run with CI's dotnet test switches (from 40-build's build), writing
# TRX and Cobertura files into $PREPUSH_OUT/test-results for 60-coverage. Every project runs, then any failure fails.
#
# E2E is on by default. prepush.e2e=false (git config) or PREPUSH_E2E=0 skips the projects whose folder name has "e2e".
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

skip_if_fast "the tests don't run."
need_dotnet
need_out
e2e="$(e2e_setting)" || exit 1

# Built first, its output on stderr, so --list's stdout holds only the projects' paths.
dotnet build .github/scripts/discover_tests.cs >&2 || step_fail "dotnet build .github/scripts/discover_tests.cs failed (shown above)."
list="$(dotnet run --no-build --file .github/scripts/discover_tests.cs -- --list)" \
  || step_fail "discover_tests.cs --list failed (shown above), so no tests ran."

projects=()
while IFS= read -r project; do
  [[ -z "$project" ]] || projects+=("$project")
done <<< "$list"
((${#projects[@]} > 0)) || step_skip "discover_tests.cs found no test projects under tests/."

ran=0
failed=()
for project in "${projects[@]}"; do
  folder="$(basename "$(dirname "$project")")"
  # The test id as discover_tests.cs makes it: the folder name lower-cased, with . and _ as -.
  id="$(tr '[:upper:]._' '[:lower:]--' <<< "$folder")"
  if [[ "$e2e" == false && "$id" == *e2e* ]]; then
    echo "⏭  Skipping the E2E project $project (prepush.e2e=false or PREPUSH_E2E=0)."
    continue
  fi
  echo "── $project"
  dotnet test "$project" --configuration Release --no-build \
    --results-directory "$PREPUSH_OUT/test-results" \
    --report-xunit-trx --report-xunit-trx-filename "$id.trx" \
    --coverage --coverage-output-format cobertura --coverage-output "$id.cobertura.xml" \
    || failed+=("$project")
  ran=$((ran + 1))
done

((${#failed[@]} == 0)) || step_fail "Test projects failed: ${failed[*]}"
echo "✅ ${ran} test project(s) passed."
