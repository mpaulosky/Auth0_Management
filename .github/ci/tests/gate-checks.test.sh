#!/usr/bin/env bash
# Tests for .github/ci/gate-checks.sh, the repo's own local gate checks (a Seed
# file this repo owns). Each case runs a copy of the script in a throwaway
# folder with a stub prepare.sh, stub test suites and a stub dotnet that log
# their calls, so nothing is built or installed.
# Usage: bash .github/ci/tests/gate-checks.test.sh
set -uo pipefail

SCRIPT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/gate-checks.sh"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

PASSED=0
FAILED=0
pass() {
  PASSED=$((PASSED + 1))
  echo "ok   - $1"
}
fail() {
  FAILED=$((FAILED + 1))
  echo "FAIL - $1"
  [[ -z "${2:-}" ]] || while IFS= read -r line; do echo "       | $line"; done <<< "$2"
}

# new_repo: a folder with the script, one solution, a stub prepare.sh, one
# passing test suite and a stub dotnet. Each logs one line to $LOG.
new_repo() {
  REPO="$TMP/repo-$RANDOM$RANDOM"
  LOG="$REPO/calls.log"
  mkdir -p "$REPO/.github/ci/tests" "$REPO/stubs"
  cp "$SCRIPT" "$REPO/.github/ci/gate-checks.sh"
  : > "$LOG"
  : > "$REPO/Only.slnx"
  cat > "$REPO/.github/ci/prepare.sh" << 'STUB'
echo "prepare.sh $* @ $PWD" >> "$LOG"
[[ "${FAIL_PREPARE:-}" != 1 ]]
STUB
  cat > "$REPO/.github/ci/tests/one.test.sh" << 'STUB'
echo "one.test.sh @ $PWD" >> "$LOG"
STUB
  cat > "$REPO/stubs/dotnet" << 'STUB'
#!/usr/bin/env bash
echo "dotnet $* @ $PWD" >> "$LOG"
[[ "${FAIL_FORMAT:-}" != 1 ]]
STUB
  chmod +x "$REPO/stubs/dotnet"
  git -C "$REPO" init -q
}

# run <args...>: runs the script from the repo root, as scripts/gate.sh does.
run() {
  OUTPUT="$(cd "$REPO" && PATH="$REPO/stubs:$PATH" LOG="$LOG" \
    FAIL_PREPARE="${FAIL_PREPARE:-}" FAIL_FORMAT="${FAIL_FORMAT:-}" \
    bash .github/ci/gate-checks.sh "$@" 2>&1)"
  STATUS=$?
}

expect_status() {
  if [[ $STATUS -eq "$2" ]]; then pass "$1"; else fail "$1" "exit $STATUS (wanted $2): $OUTPUT"; fi
}
expect_output() {
  if [[ "$OUTPUT" == *"$2"* ]]; then pass "$1"; else fail "$1" "output: $OUTPUT"; fi
}
# line_of <exact log line>: its line number in $LOG, empty when absent.
line_of() { grep -nxF -- "$1" "$LOG" | head -1 | cut -d: -f1; }

SUITE="one.test.sh @ "
PREPARE="prepare.sh build @ "
FORMAT="dotnet format Only.slnx --verify-no-changes @ "

new_repo
run abc123
expect_status "the checks pass when every step passes" 0
suite="$(line_of "$SUITE$REPO")"
prepare="$(line_of "$PREPARE$REPO")"
format="$(line_of "$FORMAT$REPO")"
if [[ -n "$suite" ]]; then pass "the repo's own test suites run"; else fail "the repo's own test suites run" "$(cat "$LOG")"; fi
if [[ -n "$prepare" ]]; then pass "prepare.sh build runs, the setup CI's build job runs"; else fail "prepare.sh build runs, the setup CI's build job runs" "$(cat "$LOG")"; fi
if [[ -n "$format" ]]; then pass "dotnet format checks the one root solution"; else fail "dotnet format checks the one root solution" "$(cat "$LOG")"; fi
if [[ -n "$suite" && -n "$prepare" && -n "$format" ]] && ((suite < prepare && prepare < format)); then
  pass "the order is test suites, then the pnpm install, then dotnet format"
else
  fail "the order is test suites, then the pnpm install, then dotnet format" "$(cat "$LOG")"
fi

# Without an origin/main the merge base is empty: every check still runs.
new_repo
run ""
expect_status "an empty merge base still runs every check" 0
if [[ -n "$(line_of "$FORMAT$REPO")" ]]; then pass "an empty merge base still formats"; else fail "an empty merge base still formats" "$(cat "$LOG")"; fi

new_repo
cat > "$REPO/.github/ci/tests/two.test.sh" << 'STUB'
echo "two.test.sh @ $PWD" >> "$LOG"
exit 1
STUB
run abc123
expect_status "a failing repo test suite fails the checks" 1
expect_output "a failing suite is named" "two.test.sh"
if [[ -z "$(line_of "$PREPARE$REPO")" ]]; then pass "a failing suite stops before the install"; else fail "a failing suite stops before the install" "$(cat "$LOG")"; fi

new_repo
FAIL_PREPARE=1 run abc123
FAIL_PREPARE=""
expect_status "a failed prepare.sh fails the checks" 1
if [[ -z "$(line_of "$FORMAT$REPO")" ]]; then pass "a failed prepare.sh stops before dotnet format"; else fail "a failed prepare.sh stops before dotnet format" "$(cat "$LOG")"; fi

new_repo
FAIL_FORMAT=1 run abc123
FAIL_FORMAT=""
expect_status "unformatted code fails the checks" 1
expect_output "unformatted code names the fix" "dotnet format Only.slnx"

new_repo
rm "$REPO/Only.slnx"
run abc123
expect_status "no root solution fails the checks" 1
expect_output "no root solution is named" "exactly one *.slnx"

new_repo
: > "$REPO/Second.slnx"
run abc123
expect_status "two root solutions fail the checks" 1
expect_output "two root solutions are named" "exactly one *.slnx"

echo
echo "gate-checks.sh: $PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
