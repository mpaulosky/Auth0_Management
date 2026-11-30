#!/usr/bin/env bash
# Tests for .github/ci/check-coverage.sh, the repo-owned coverage check that CI's
# coverage job and the pre-push hook's coverage step both run.
#
# The contract these cases pin down:
#
#   .github/ci/check-coverage.sh <Summary.json>
#
#   - <Summary.json> is ReportGenerator's JsonSummary. The line coverage is
#     .summary.linecoverage, or .summary.lineCoverage (both spellings are read),
#     and the coverable lines are .summary.coverablelines or
#     .summary.coverableLines. The script reads them with jq.
#   - The threshold is the file named by COVERAGE_THRESHOLD_FILE, or, when that
#     isn't set, coverage-threshold in the script's own folder
#     (.github/ci/coverage-threshold), wherever the caller's cwd is.
#   - The threshold file holds a whole percentage, 0 to 100, and surrounding
#     whitespace (a trailing newline) is ignored. There is no default: a missing
#     threshold file, or one that isn't a whole number or is over 100, fails.
#   - Exit 0 when the coverage is at or above the threshold, and the output names
#     the figure. Coverage below the threshold exits 2 (the message names both
#     the figure and the threshold, as "<n>%"), so a caller such as the pre-push
#     coverage step can tell it from a broken check. Every other failure exits 1,
#     with a reason: a missing Summary.json (the message names the path), zero or
#     missing coverable lines, a missing line coverage figure, or a bad threshold.
#   - The comparison is exact on decimals (94.6 against 95 fails, no rounding)
#     and doesn't use bc, which isn't on every machine: it runs with a PATH that
#     has no bc.
#
# Each case writes fixture Summary.json and threshold files in a temp folder and
# runs the script from another folder, so nothing in the repo is read or changed.
# Usage: bash .github/ci/tests/check-coverage.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
SCRIPT="$ROOT/.github/ci/check-coverage.sh"
CI_YML="$ROOT/.github/workflows/ci.yml"
# Two checked steps, and the trap only after both (#105): a failed mktemp -d or cd stops the suite before it writes anywhere.
tmp="$(mktemp -d)" || {
  echo "::error::could not make a scratch directory"
  exit 1
}
TMP="$(cd -P -- "$tmp" && pwd -P)" || {
  echo "::error::could not enter the scratch directory $tmp"
  rm -rf "$tmp"
  exit 1
}
trap 'rm -rf "$TMP"' EXIT

PASSED=0
FAILED=0
OUTPUT=""
STATUS=0
pass() {
  PASSED=$((PASSED + 1))
  echo "ok   - $1"
}
fail() {
  FAILED=$((FAILED + 1))
  echo "FAIL - $1: $2"
  while IFS= read -r line; do echo "       | $line"; done <<< "$OUTPUT"
}

if [[ ! -f "$SCRIPT" ]]; then
  echo "note: $SCRIPT doesn't exist yet, so every case below fails"
fi

# The caller's own override must not leak into the cases.
unset COVERAGE_THRESHOLD_FILE

ELSEWHERE="$TMP/elsewhere"
mkdir -p "$ELSEWHERE"

# summary <file> <coverage key> <coverage> <coverable key> <coverable>: a
# ReportGenerator-shaped Summary.json. An empty key leaves that field out.
summary() {
  local file="$1" cov_key="$2" cov="$3" lines_key="$4" lines="$5" fields=""
  fields+="\"generatedon\": \"2026-11-28T00:00:00Z\", \"parser\": \"Cobertura\", \"assemblies\": 1"
  [[ -z "$lines_key" ]] || fields+=", \"$lines_key\": $lines"
  [[ -z "$cov_key" ]] || fields+=", \"$cov_key\": $cov"
  printf '{\n  "summary": { %s },\n  "coverage": { "assemblies": [] }\n}\n' "$fields" > "$file"
}

# threshold <content>: writes the threshold file the cases point the script at.
THRESHOLD="$TMP/coverage-threshold"
threshold() {
  printf '%s' "$1" > "$THRESHOLD"
}

# run <summary> [PATH]: the script from another folder, with COVERAGE_THRESHOLD_FILE set.
run() {
  OUTPUT="$(cd "$ELSEWHERE" && COVERAGE_THRESHOLD_FILE="$THRESHOLD" PATH="${2:-$PATH}" bash "$SCRIPT" "$1" 2>&1)"
  STATUS=$?
}

# expect <name> <pass|below|fail> [text...]: exit 0 for pass, exactly 2 for
# below (the threshold), exactly 1 for fail, and every text in the output.
expect() {
  local name="$1" verdict="$2" text
  shift 2
  if [[ "$verdict" == pass && $STATUS -ne 0 ]]; then
    fail "$name" "expected exit 0, got $STATUS"
    return
  fi
  if [[ "$verdict" == below && $STATUS -ne 2 ]]; then
    fail "$name" "expected exit 2 (below the threshold), got $STATUS"
    return
  fi
  if [[ "$verdict" == fail && $STATUS -ne 1 ]]; then
    fail "$name" "expected exit 1, got $STATUS"
    return
  fi
  for text in "$@"; do
    if ! grep -qF -- "$text" <<< "$OUTPUT"; then
      fail "$name" "expected output to contain '$text'"
      return
    fi
  done
  pass "$name"
}

S="$TMP/Summary.json"

# ── Threshold comparison ───────────────────────────────────────────────────
threshold $'95\n'
summary "$S" linecoverage 95 coverablelines 1000
run "$S"
expect "coverage exactly at the threshold passes" pass "95"

summary "$S" linecoverage 95.0 coverablelines 1000
run "$S"
expect "coverage of 95.0 against a threshold of 95 passes" pass

summary "$S" linecoverage 97.3 coverablelines 1000
run "$S"
expect "coverage above the threshold passes, naming the figure" pass "97.3"

# 100 sorts before 95 as a string, so a text comparison gets this wrong.
summary "$S" linecoverage 100 coverablelines 1000
run "$S"
expect "coverage of 100 passes (not compared as text)" pass

summary "$S" linecoverage 94.9 coverablelines 1000
run "$S"
expect "coverage below the threshold exits 2, naming the figure and the threshold" below "94.9%" "95%"

# Rounding 94.6 to a whole number would make it pass.
summary "$S" linecoverage 94.6 coverablelines 1000
run "$S"
expect "coverage of 94.6 against 95 fails (not rounded)" below "94.6%" "95%"

summary "$S" linecoverage 94.99 coverablelines 1000
run "$S"
expect "coverage of 94.99 against 95 fails" below "94.99%" "95%"

summary "$S" linecoverage 9.5 coverablelines 1000
run "$S"
expect "coverage of 9.5 against 95 fails" below "9.5%" "95%"

summary "$S" linecoverage 0 coverablelines 1000
run "$S"
expect "coverage of 0 fails" below "0%" "95%"

threshold 100
summary "$S" linecoverage 99.99 coverablelines 1000
run "$S"
expect "coverage of 99.99 against a threshold of 100 fails" below "99.99%" "100%"
summary "$S" linecoverage 100 coverablelines 1000
run "$S"
expect "coverage of 100 against a threshold of 100 passes" pass

threshold 0
summary "$S" linecoverage 0 coverablelines 1000
run "$S"
expect "coverage of 0 against a threshold of 0 passes" pass

# ── Key spellings ──────────────────────────────────────────────────────────
threshold 95
summary "$S" lineCoverage 96.1 coverableLines 1000
run "$S"
expect "summary.lineCoverage and summary.coverableLines (camelCase) are read" pass "96.1"

summary "$S" lineCoverage 80.5 coverableLines 1000
run "$S"
expect "a camelCase figure below the threshold fails" below "80.5%" "95%"

summary "$S" linecoverage 96.2 coverableLines 1000
run "$S"
expect "lowercase linecoverage with camelCase coverableLines is read" pass "96.2"

summary "$S" lineCoverage 96.3 coverablelines 1000
run "$S"
expect "camelCase lineCoverage with lowercase coverablelines is read" pass "96.3"

# ── Bad reports ────────────────────────────────────────────────────────────
summary "$S" linecoverage 100 coverablelines 0
run "$S"
expect "zero coverable lines fails" fail
summary "$S" lineCoverage 100 coverableLines 0
run "$S"
expect "zero coverableLines (camelCase) fails" fail
summary "$S" linecoverage 100 "" 0
run "$S"
expect "a report without coverable lines fails" fail
summary "$S" "" 0 coverablelines 1000
run "$S"
expect "a report without a line coverage figure fails" fail

run "$TMP/no-such/Summary.json"
expect "a missing Summary.json fails, naming the path" fail "$TMP/no-such/Summary.json"

OUTPUT="$(cd "$ELSEWHERE" && COVERAGE_THRESHOLD_FILE="$THRESHOLD" bash "$SCRIPT" 2>&1)"
STATUS=$?
expect "no Summary.json argument fails" fail

# ── Bad thresholds ─────────────────────────────────────────────────────────
summary "$S" linecoverage 99 coverablelines 1000
rm -f "$THRESHOLD"
run "$S"
expect "a missing threshold file fails (no default), naming the file" fail "$THRESHOLD"

threshold ""
run "$S"
expect "an empty threshold file fails" fail
threshold "ninety"
run "$S"
expect "a non-numeric threshold fails" fail "ninety"
threshold "95%"
run "$S"
expect "a threshold with a % sign fails" fail
threshold "-5"
run "$S"
expect "a negative threshold fails" fail
threshold "101"
run "$S"
expect "a threshold over 100 fails" fail "101"
threshold "95.5"
run "$S"
expect "a threshold that isn't a whole percentage fails" fail
threshold $'  95  \n\n'
run "$S"
expect "whitespace around the threshold is ignored" pass

# ── Default threshold location ─────────────────────────────────────────────
# Without COVERAGE_THRESHOLD_FILE, the script reads coverage-threshold next to
# itself, not one in the caller's folder.
COPY="$TMP/repo"
mkdir -p "$COPY/.github/ci"
cp "$SCRIPT" "$COPY/.github/ci/check-coverage.sh" 2> /dev/null
printf '90\n' > "$COPY/.github/ci/coverage-threshold"
printf '10\n' > "$ELSEWHERE/coverage-threshold"
mkdir -p "$ELSEWHERE/.github/ci"
printf '10\n' > "$ELSEWHERE/.github/ci/coverage-threshold"
summary "$S" linecoverage 89.5 coverablelines 1000
OUTPUT="$(cd "$ELSEWHERE" && bash "$COPY/.github/ci/check-coverage.sh" "$S" 2>&1)"
STATUS=$?
expect "without COVERAGE_THRESHOLD_FILE the script reads .github/ci/coverage-threshold beside it" below "89.5%" "90%"
summary "$S" linecoverage 90 coverablelines 1000
OUTPUT="$(cd "$ELSEWHERE" && bash "$COPY/.github/ci/check-coverage.sh" "$S" 2>&1)"
STATUS=$?
expect "the default threshold file passes coverage at its threshold" pass
rm "$COPY/.github/ci/coverage-threshold"
OUTPUT="$(cd "$ELSEWHERE" && bash "$COPY/.github/ci/check-coverage.sh" "$S" 2>&1)"
STATUS=$?
expect "without COVERAGE_THRESHOLD_FILE a missing .github/ci/coverage-threshold fails" fail "coverage-threshold"
rm -rf "$ELSEWHERE/.github" "$ELSEWHERE/coverage-threshold"

# ── No bc ──────────────────────────────────────────────────────────────────
# NO_BC links every command on PATH except bc, so a script that compares with bc
# fails here even where bc is installed.
NO_BC="$TMP/no-bc"
mkdir -p "$NO_BC"
IFS=: read -ra path_dirs <<< "$PATH"
for dir in "${path_dirs[@]}"; do
  for cmd in "$dir"/*; do
    name="${cmd##*/}"
    [[ "$name" != bc ]] || continue
    # The first match on PATH wins, as it would for the shell.
    [[ -x "$cmd" && ! -d "$cmd" && ! -e "$NO_BC/$name" ]] && ln -s "$cmd" "$NO_BC/$name"
  done
done
if PATH="$NO_BC" command -v bc > /dev/null 2>&1; then
  fail "the no-bc PATH has no bc" "bc is still found"
else
  threshold 95
  summary "$S" linecoverage 95.5 coverablelines 1000
  run "$S" "$NO_BC"
  expect "without bc, coverage above the threshold passes" pass "95.5"
  summary "$S" linecoverage 94.6 coverablelines 1000
  run "$S" "$NO_BC"
  expect "without bc, coverage below the threshold fails" below "94.6%" "95%"
  if [[ $STATUS -gt 2 ]] || grep -qiE '(^|[^[:alnum:]])bc: (command )?not found|(^|[^[:alnum:]])bc: no such file' <<< "$OUTPUT"; then
    fail "without bc, the script doesn't try to run bc" "the output mentions a missing bc"
  else
    pass "without bc, the script doesn't try to run bc"
  fi
fi

# ── CI runs the same script ────────────────────────────────────────────────
# ci.yml's coverage job calls this script instead of its own inline check, so
# CI and the hook can't disagree, and CI loses its default of 80.
if grep -qF '.github/ci/check-coverage.sh' "$CI_YML"; then
  pass "ci.yml's coverage job runs .github/ci/check-coverage.sh"
else
  fail "ci.yml's coverage job runs .github/ci/check-coverage.sh" "no call to it in $CI_YML"
fi
if grep -qE 'threshold=80|bc -l' "$CI_YML"; then
  fail "ci.yml no longer has its inline check (threshold=80, bc -l)" "$(grep -nE 'threshold=80|bc -l' "$CI_YML")"
else
  pass "ci.yml no longer has its inline check (threshold=80, bc -l)"
fi

echo
echo "$PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
