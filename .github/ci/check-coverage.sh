#!/usr/bin/env bash
# Fails when the line coverage in a ReportGenerator JsonSummary is below the repo's threshold.
#
#   .github/ci/check-coverage.sh <Summary.json>
#
# The threshold is a whole percentage (0 to 100) in the file COVERAGE_THRESHOLD_FILE names, or in
# coverage-threshold beside this script. There is no default: a missing or malformed threshold fails.
# CI's coverage job and the pre-push hook's coverage step both run this, so they can't disagree.
# Needs jq, not bc. Exits 0 when the coverage is at or above the threshold, 2 when it is below, and 1 on every other
# failure (no report, a bad report or a bad threshold), so a caller such as the pre-push coverage step can tell a low
# figure from a broken check.
set -uo pipefail

# On a GitHub runner, failures are also error annotations. fail <exit code> <message>.
fail() {
  local code="$1"
  shift
  if [[ "${GITHUB_ACTIONS:-}" == true ]]; then echo "::error::$*"; fi
  echo "❌ $*" >&2
  exit "$code"
}
die() { fail 1 "$@"; }

command -v jq > /dev/null 2>&1 || die "jq isn't installed; check-coverage.sh needs it to read the report."

summary="${1:-}"
[[ -n "$summary" ]] || die "Usage: check-coverage.sh <Summary.json>"
[[ -f "$summary" ]] || die "Coverage report not found: $summary"

threshold_file="${COVERAGE_THRESHOLD_FILE:-$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/coverage-threshold}"
[[ -f "$threshold_file" ]] || die "Coverage threshold file not found: $threshold_file (there is no default)."
threshold="$(tr -d '[:space:]' < "$threshold_file")"
if ! [[ "$threshold" =~ ^[0-9]+$ ]] || ((10#$threshold > 100)); then
  die "$threshold_file must hold a whole percentage from 0 to 100, not '$threshold'."
fi
threshold=$((10#$threshold))

# Both spellings ReportGenerator has used for each field.
if ! coverable="$(jq -er '.summary | (.coverablelines // .coverableLines) | numbers' "$summary" 2> /dev/null)"; then
  die "$summary has no coverable line count (summary.coverablelines)."
fi
if ! coverage="$(jq -er '.summary | (.linecoverage // .lineCoverage) | numbers' "$summary" 2> /dev/null)"; then
  die "$summary has no line coverage figure (summary.linecoverage)."
fi
[[ "$coverable" != 0 ]] || die "$summary has no coverable lines, so there is no coverage to check."

# jq compares the numbers exactly as written: 94.6 against 95 fails, with no rounding.
if [[ "$(jq -n --argjson c "$coverage" --argjson t "$threshold" '$c >= $t')" != true ]]; then
  fail 2 "Line coverage ${coverage}% is below the ${threshold}% threshold."
fi
echo "✅ Line coverage ${coverage}% meets the ${threshold}% threshold."
