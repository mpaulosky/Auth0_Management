#!/usr/bin/env bash
# Tests for the steps in .github/hooks/pre-push.d/ (the runner, .github/hooks/pre-push, is tested by pre-push.test.sh).
#
# Each case copies the real step files into a throwaway repo (a fixture with one .slnx, the ReportGenerator manifest, the
# real check-coverage.sh and coverage-threshold, a stub prepare.sh and two fake repo tests) and runs a step there the way
# the runner does: `bash <step>` from the repo root, stdin /dev/null, with PREPUSH_OUT a fresh empty folder. PATH holds
# only stub tools and a sandbox of system utilities (bash, git, jq, coreutils and the like), so a tool that isn't stubbed
# isn't there at all.
#
# The stubs (dotnet, pnpm, yamllint, actionlint, zizmor, shellcheck, shfmt, node) log each call's argv and working folder to $STUB_LOG and exit 1
# when "<tool> <args>" matches one of the newline-separated globs in STUB_FAIL. The pnpm stub's `exec markdownlint-cli2`
# prints $STUB_PNPM_SAYS and exits $STUB_PNPM_EXIT (1 when unset) when either is set; with the exit alone it prints nothing.
# With $STUB_PNPM_FILE it prints that file's bytes instead (for a NUL byte, or more text than a variable holds).
# Six of the pnpm texts are captures of pnpm 12.6.0 (2026-12-04; PR #398 quotes the runs), each marked "captured" at its
# case: no node_modules, a workspace package without its node_modules, allowBuilds changed since the install (taken at
# d7f402e0), no node_modules under FORCE_COLOR=1, and a command pnpm can't find, plain and under FORCE_COLOR=1 (both run
# with another command's name). Every other pnpm text is written by hand for this suite, and no pnpm release is known to
# print it. $ML_RAN is a capture of markdownlint-cli2 0.24.2 run directly, with the Finding: line shortened. The dotnet stub also plays the parts the
# steps lean on: `dotnet run ... discover_tests.cs ... --list` prints the projects in $STUB_TEST_LIST, `dotnet test` writes
# its TRX and Cobertura files where the switches say, and `dotnet tool run reportgenerator` expands -reports: and writes a
# JsonSummary whose line coverage is $STUB_COVERAGE (default 97). Download tools (npx, npm, uvx, pipx, pip, docker, curl,
# wget, corepack) are stubs that log a FORBIDDEN call.
#
# The step contract (.github/hooks/pre-push.d/README.md and the team's design):
#   10-repo-tests  runs each .github/ci/tests/*.test.sh, with bash
#   12-central-pins  dotnet build .github/scripts/check_central_pins.cs, then dotnet run --no-build --file
#                  .github/scripts/check_central_pins.cs -- --root ., the branch's own copy (CI's build job runs the base's)
#   20-prepare     bash .github/ci/prepare.sh build (before the build: pnpm's verifyDepsBeforeRun)
#   30-format      dotnet format <the one *.slnx> --verify-no-changes; exit 1 unless there is exactly one .slnx
#   40-build       dotnet build <slnx> --configuration Release -warnaserror
#   50-test        the projects discover_tests.cs --list prints, each run with CI's dotnet test switches, every project
#                  before failing; E2E on by default, off for *E2E* projects with prepush.e2e=false or PREPUSH_E2E=0
#   60-coverage    dotnet tool run reportgenerator with CI's arguments over $PREPUSH_OUT/**/*.cobertura.xml, then
#                  bash .github/ci/check-coverage.sh "$PREPUSH_OUT/coverage/Summary.json"; when E2E was skipped, its exit 2
#                  (below the threshold) only warns (the figure isn't comparable to CI's) and exits 0; anything else fails
#   70-markdownlint  pnpm exec markdownlint-cli2 "**/*.md" (the glob passed literally, as CI does); a pnpm error (a line that
#                  starts with an ERR_PNPM_ code, escape sequences aside, before markdownlint-cli2's banner) fails with
#                  pnpm's name on it, not as a lint finding, and ERR_PNPM_VERIFY_DEPS_BEFORE_RUN with the command that
#                  fixes it (#394)
#   72-shellcheck  shellcheck over the tracked files Lint Actions' shellcheck job picks (*.sh, scripts/<no extension>,
#                  the git hooks); none at all skips (exit 78)
#   74-shfmt       shfmt -d over the same files but those under .squad/, whose style .editorconfig leaves to Squad
#   77-node-tests  node --test over every .github/scripts/tests/*.test.mjs, sorted, as CI's Auto-merge tests job runs
#                  them; none at all skips (exit 78); a missing node exits 1 with a hint
#   80-yamllint    yamllint -c .yamllint.yml .
#   85-actionlint, 86-zizmor (zizmor --offline --min-severity medium)  off by default (exit 78 with a reason), on with prepush.actionlint /
#                  prepush.zizmor = true or PREPUSH_ACTIONLINT=1 / PREPUSH_ZIZMOR=1; on but missing fails with a hint
# And for every step: a missing tool exits 1 with an install hint (never 127), nothing is downloaded or installed (no
# dlx, npx, uvx, docker, dotnet tool install/restore), the tools run from the repo root, nothing outside $PREPUSH_OUT
# changes in the repo, and PREPUSH_FAST=1 skips 50 and 60 with exit 78.
#
# Usage: bash .github/hooks/tests/pre-push.d.test.sh
set -uo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$HERE/../../.." && pwd)"
STEPS_SRC="$REPO_ROOT/.github/hooks/pre-push.d"

# Checked before the scratch directory (#105): checked after it, a missing jq would stop the suite there and hide a guard that
# didn't stop it.
if ! command -v jq &> /dev/null; then
  echo "pre-push.d.test.sh needs jq (check-coverage.sh reads the report with it)." >&2
  exit 1
fi

# Two checked steps, and the trap only after both (#105): a failed mktemp -d or cd stops the suite before it writes anywhere.
tmp="$(mktemp -d)" || {
  echo "::error::could not make a scratch directory"
  exit 1
}
WORK="$(cd -P -- "$tmp" && pwd -P)" || {
  echo "::error::could not enter the scratch directory $tmp"
  rm -rf "$tmp"
  exit 1
}
trap 'rm -rf "$WORK"' EXIT

PASSED=0
FAILED=0
SKIPPED=0
OUTPUT=""
STATUS=0

pass() {
  PASSED=$((PASSED + 1))
  echo "ok   - $1"
}

fail() {
  FAILED=$((FAILED + 1))
  echo "FAIL - $1: $2"
  [[ -z "$OUTPUT" ]] || while IFS= read -r line; do echo "       | $line"; done <<< "$OUTPUT"
}

skip() {
  SKIPPED=$((SKIPPED + 1))
  echo "skip - $1: $2"
}

# check <name> <command...>: passes when the command succeeds.
check() {
  local name="$1"
  shift
  if "$@"; then pass "$name"; else fail "$name" "'$*' was false (exit $STATUS)"; fi
}

# ── The sandbox: system utilities only, no dotnet, pnpm, node, python or linters ──
SYS="$WORK/sys"
mkdir -p "$SYS"
for util in bash sh env cat ls find sort uniq grep egrep sed awk gawk tr head tail cut wc mkdir rmdir rm cp mv ln \
  dirname basename realpath readlink mktemp printf echo test '[' true false git jq xargs date tee uname id touch chmod \
  stat diff cmp seq sleep timeout nproc tput expr comm paste od; do
  path="$(type -P "$util" 2> /dev/null)" || continue
  ln -s "$path" "$SYS/$util"
done

# ── The stubs ──────────────────────────────────────────────────────────────
STUBS="$WORK/stubs"
mkdir -p "$STUBS"

# The part every stub shares: log the call, then fail when it matches a STUB_FAIL glob.
# shellcheck disable=SC2016 # the stubs' code, expanded when they run
STUB_HEAD='#!/usr/bin/env bash
tool="$(basename "$0")"
{
  printf "%s\t%s" "$tool" "$PWD"
  for arg in "$@"; do printf "\t%s" "$arg"; done
  printf "\n"
} >> "$STUB_LOG"
call="$tool $*"
while IFS= read -r pattern; do
  [[ -n "$pattern" ]] || continue
  # shellcheck disable=SC2053
  if [[ "$call" == $pattern ]]; then
    echo "stub $tool: failing, as STUB_FAIL asked ($pattern)" >&2
    exit 1
  fi
done <<< "${STUB_FAIL:-}"
'

# shellcheck disable=SC2016
DOTNET_BODY='case "${1:-} ${2:-}" in
  "tool run")
    if [[ "${3:-}" != reportgenerator ]]; then
      echo "stub dotnet: no tool ${3:-} in the manifest" >&2
      exit 1
    fi
    if [[ -n "${STUB_NO_REPORTGENERATOR:-}" ]]; then
      echo "Cannot find a tool in the manifest file that has a command named '"'"'reportgenerator'"'"'." >&2
      echo "Run '"'"'dotnet tool restore'"'"' to make the tool available." >&2
      exit 1
    fi
    reports="" target=""
    for arg in "${@:4}"; do
      case "$arg" in
        -reports:*) reports="${arg#-reports:}" ;;
        -targetdir:*) target="${arg#-targetdir:}" ;;
      esac
    done
    shopt -s globstar nullglob
    found=()
    IFS=";" read -ra patterns <<< "$reports"
    for pattern in "${patterns[@]}"; do
      # shellcheck disable=SC2206 # expanding the glob, as ReportGenerator does
      found+=($pattern)
    done
    printf "reportgenerator-matched\t%s\t%s\n" "$PWD" "${#found[@]}" >> "$STUB_LOG"
    if ((${#found[@]} == 0)); then
      echo "No report files specified."
      exit 1
    fi
    [[ -n "$target" ]] || { echo "stub reportgenerator: no -targetdir" >&2; exit 1; }
    mkdir -p "$target"
    printf "{\"summary\":{\"coverablelines\":100,\"coveredlines\":%s,\"linecoverage\":%s}}\n" \
      "${STUB_COVERAGE:-97}" "${STUB_COVERAGE:-97}" > "$target/Summary.json"
    echo "Report generated."
    ;;
  "tool list")
    echo "Package Id                          Version  Commands         Manifest"
    [[ -n "${STUB_NO_REPORTGENERATOR:-}" ]] || echo "dotnet-reportgenerator-globaltool   5.6.1    reportgenerator  $PWD/.config/dotnet-tools.json"
    ;;
  "tool "*) ;;
  "test "*)
    results="" trx="" cobertura=""
    args=("$@")
    for ((i = 0; i < ${#args[@]}; i++)); do
      case "${args[i]}" in
        --results-directory) results="${args[i + 1]:-}" ;;
        --report-xunit-trx-filename) trx="${args[i + 1]:-}" ;;
        --coverage-output) cobertura="${args[i + 1]:-}" ;;
      esac
    done
    if [[ -n "$results" ]]; then
      mkdir -p "$results"
      [[ -z "$trx" ]] || echo "<TestRun/>" > "$results/$trx"
      [[ -z "$cobertura" ]] || echo "<coverage/>" > "$results/$cobertura"
    fi
    echo "stub dotnet test: passed $2"
    ;;
  "run "*)
    for arg in "$@"; do
      if [[ "$arg" == --list ]]; then
        cat "$STUB_TEST_LIST"
        exit 0
      fi
    done
    ;;
  *) ;;
esac
exit 0'

# shellcheck disable=SC2016
PNPM_BODY='if [[ "${1:-}" == exec && "${2:-}" == markdownlint-cli2 && -n "${STUB_NO_MARKDOWNLINT:-}" ]]; then
  echo " ERR_PNPM_RECURSIVE_EXEC_FIRST_FAIL  Command \"markdownlint-cli2\" not found" >&2
  exit 254
fi
# STUB_PNPM_SAYS: what "pnpm exec markdownlint-cli2" prints (on stderr, as pnpm prints its own errors) before it exits
# STUB_PNPM_EXIT (1 when unset). STUB_PNPM_EXIT alone fails with that exit and prints nothing. STUB_PNPM_FILE: a file
# whose bytes it prints instead.
if [[ "${1:-}" == exec && "${2:-}" == markdownlint-cli2 && -n "${STUB_PNPM_FILE:-}" ]]; then
  cat "$STUB_PNPM_FILE" >&2
  exit "${STUB_PNPM_EXIT:-1}"
fi
if [[ "${1:-}" == exec && "${2:-}" == markdownlint-cli2 && -n "${STUB_PNPM_SAYS:-}${STUB_PNPM_EXIT:-}" ]]; then
  [[ -z "${STUB_PNPM_SAYS:-}" ]] || printf "%s\n" "$STUB_PNPM_SAYS" >&2
  exit "${STUB_PNPM_EXIT:-1}"
fi
exit 0'

# shellcheck disable=SC2016
FORBIDDEN_BODY='printf "FORBIDDEN\t%s\t%s\n" "$PWD" "$tool $*" >> "$STUB_LOG"
echo "stub $tool: the steps must not download anything" >&2
exit 99'

printf '%s\n%s\n' "$STUB_HEAD" "$DOTNET_BODY" > "$STUBS/dotnet"
printf '%s\n%s\n' "$STUB_HEAD" "$PNPM_BODY" > "$STUBS/pnpm"
for tool in yamllint actionlint zizmor shellcheck shfmt node; do
  printf '%s\nexit 0\n' "$STUB_HEAD" > "$STUBS/$tool"
done
for tool in npx npm uvx uv pipx pip pip3 docker curl wget corepack; do
  # shellcheck disable=SC2016
  printf '#!/usr/bin/env bash\ntool="$(basename "$0")"\n%s\n' "$FORBIDDEN_BODY" > "$STUBS/$tool"
done
chmod +x "$STUBS"/*

# ── The fixture repo ───────────────────────────────────────────────────────
BASE="$WORK/base"
mkdir -p "$BASE/.github/hooks" "$BASE/.github/ci/tests" "$BASE/.github/scripts" "$BASE/.config" "$BASE/docs" \
  "$BASE/tests/Domain.Tests.Unit" "$BASE/tests/UI.Tests.Integration" "$BASE/tests/UI.Tests.E2E"
if [[ -d "$STEPS_SRC" ]]; then
  cp -R "$STEPS_SRC" "$BASE/.github/hooks/pre-push.d"
else
  mkdir -p "$BASE/.github/hooks/pre-push.d"
fi
: > "$BASE/Fixture.slnx"
cp "$REPO_ROOT/.config/dotnet-tools.json" "$BASE/.config/"
cp "$REPO_ROOT/.github/ci/coverage-threshold" "$BASE/.github/ci/"
# check-coverage.sh is the real one, behind a wrapper that logs its argv.
cp "$REPO_ROOT/.github/ci/check-coverage.sh" "$BASE/.github/ci/check-coverage.real.sh"
# shellcheck disable=SC2016
printf '%s\n' '#!/usr/bin/env bash' \
  'printf "check-coverage\t%s\t%s\n" "$PWD" "$*" >> "$STUB_LOG"' \
  'exec bash "$(dirname "${BASH_SOURCE[0]}")/check-coverage.real.sh" "$@"' > "$BASE/.github/ci/check-coverage.sh"
# shellcheck disable=SC2016
printf '%s\n' '#!/usr/bin/env bash' \
  'printf "prepare\t%s\t%s\n" "$PWD" "$*" >> "$STUB_LOG"' \
  '[[ "prepare $*" != ${STUB_FAIL_PREPARE:-""} ]] || { echo "stub prepare.sh: failing" >&2; exit 1; }' > "$BASE/.github/ci/prepare.sh"
# Two repo tests (one not executable, so it must run with bash) and a helper that isn't a test.
for name in alpha beta; do
  # shellcheck disable=SC2016
  printf '%s\n' '#!/usr/bin/env bash' \
    "printf 'repo-test\t%s\t%s\n' \"\$PWD\" $name >> \"\$STUB_LOG\"" \
    "[[ \"\${STUB_FAIL_REPO_TEST:-}\" != $name ]] || { echo 'repo test $name: FAIL' >&2; exit 1; }" \
    "echo 'repo test $name: ok'" > "$BASE/.github/ci/tests/$name.test.sh"
done
chmod +x "$BASE/.github/ci/tests/alpha.test.sh"
# shellcheck disable=SC2016
printf '%s\n' '#!/usr/bin/env bash' 'printf "repo-test\t%s\thelper\n" "$PWD" >> "$STUB_LOG"' > "$BASE/.github/ci/tests/helper.sh"
: > "$BASE/.github/scripts/discover_tests.cs"
printf 'extends: default\n' > "$BASE/.yamllint.yml"
# The shell files Lint Actions' shellcheck job picks, a Squad one among them, and files it doesn't: a .py, a dotted
# scripts/ file, a nested script without .sh, and a hook folder's README.
mkdir -p "$BASE/scripts/lib" "$BASE/.squad/templates" "$BASE/tools"
printf '#!/usr/bin/env bash\n' | tee "$BASE/scripts/tool" "$BASE/scripts/check.sh" "$BASE/scripts/lib/nested" \
  "$BASE/.github/hooks/pre-commit" "$BASE/.github/hooks/commit-msg" "$BASE/tools/run.sh" "$BASE/.squad/templates/sync.sh" \
  > /dev/null
printf 'print(1)\n' > "$BASE/.github/scripts/x.py"
# Two Node suites and a helper module that isn't one, for 77-node-tests.
mkdir -p "$BASE/.github/scripts/tests"
printf 'export {};\n' | tee "$BASE/.github/scripts/tests/b.test.mjs" "$BASE/.github/scripts/tests/a.test.mjs" \
  "$BASE/.github/scripts/tests/helper.mjs" > /dev/null
printf 'x\n' > "$BASE/scripts/notes.txt"
printf '# Fixture\n' > "$BASE/README.md"
printf '# Doc\n' > "$BASE/docs/doc.md"
for project in Domain.Tests.Unit UI.Tests.Integration UI.Tests.E2E; do
  : > "$BASE/tests/$project/$project.csproj"
done
printf '%s\n' tests/Domain.Tests.Unit/Domain.Tests.Unit.csproj tests/UI.Tests.Integration/UI.Tests.Integration.csproj \
  tests/UI.Tests.E2E/UI.Tests.E2E.csproj > "$WORK/test-list"
git init -q -b main "$BASE"
git -C "$BASE" add -A
git -C "$BASE" -c user.name=test -c user.email=test@example.com commit -q -m fixture

# ── Running a step ─────────────────────────────────────────────────────────
STEP_FILES=(10-repo-tests.sh 12-central-pins.sh 20-prepare.sh 30-format.sh 40-build.sh 50-test.sh
  60-coverage.sh 70-markdownlint.sh 72-shellcheck.sh 74-shfmt.sh 77-node-tests.sh 80-yamllint.sh 85-actionlint.sh 86-zizmor.sh)

# step_file <NN>: the step's file name.
step_file() {
  local file
  for file in "${STEP_FILES[@]}"; do
    [[ "${file:0:2}" != "$1" ]] || {
      echo "$file"
      return
    }
  done
}

# The case settings, reset by each run: MISSING (stubbed tools left off PATH), PREP (a function run on the fresh
# fixture before the step), and CASE_ENV (NAME=value pairs for the step's environment).
MISSING=""
PREP=""
CASE_ENV=()
FIX=""
OUT=""
LOG=""
MISSING_STEP=""
STATUSES=()

# run_steps <NN>...: run the steps in a fresh fixture, in order, sharing one PREPUSH_OUT, stopping at a failure the
# way the runner does. STATUS is the last step's exit; OUTPUT holds every step's output.
run_steps() {
  local n
  n=$((n_runs = ${n_runs:-0} + 1))
  FIX="$WORK/run-$n/repo"
  OUT="$WORK/run-$n/out"
  LOG="$WORK/run-$n/calls.log"
  local bin="$WORK/run-$n/bin" home="$WORK/run-$n/home" tmp="$WORK/run-$n/tmp"
  mkdir -p "$WORK/run-$n" "$OUT" "$bin" "$home" "$tmp"
  cp -R "$BASE" "$FIX"
  : > "$LOG"
  local tool
  for tool in "$STUBS"/*; do
    [[ " $MISSING " == *" ${tool##*/} "* ]] || ln -s "$tool" "$bin/${tool##*/}"
  done
  [[ -z "$PREP" ]] || "$PREP" "$FIX"
  BEFORE_STATUS="$(git -C "$FIX" status --porcelain --untracked-files=all)"

  OUTPUT=""
  STATUS=0
  STATUSES=()
  MISSING_STEP=""
  local nn file out
  for nn in "$@"; do
    file="$(step_file "$nn")"
    if [[ ! -f "$FIX/.github/hooks/pre-push.d/$file" ]]; then
      MISSING_STEP="${MISSING_STEP:+$MISSING_STEP }$file"
      STATUS=255
      STATUSES+=(missing)
      break
    fi
    out="$(cd "$FIX" && env -i PATH="$bin:$SYS" HOME="$home" TMPDIR="$tmp" LANG=C.UTF-8 GIT_CONFIG_NOSYSTEM=1 \
      PREPUSH_OUT="$OUT" STUB_LOG="$LOG" STUB_TEST_LIST="$WORK/test-list" ${CASE_ENV[@]+"${CASE_ENV[@]}"} \
      bash "$FIX/.github/hooks/pre-push.d/$file" < /dev/null 2>&1)"
    STATUS=$?
    STATUSES+=("$STATUS")
    OUTPUT+="${OUTPUT:+$'\n'}$out"
    [[ $STATUS -eq 0 || $STATUS -eq 78 ]] || break
  done
  MISSING=""
  PREP=""
  CASE_ENV=()
}

# expect_status <name> <0|78|1|nonzero>: the last step's exit, and the hygiene every run must keep.
expect_status() {
  local name="$1" want="$2"
  if [[ -n "$MISSING_STEP" ]]; then
    fail "$name" "the step file isn't there: .github/hooks/pre-push.d/$MISSING_STEP"
    return 1
  fi
  local ok=false
  case "$want" in
    nonzero) [[ $STATUS -ne 0 && $STATUS -ne 78 ]] && ok=true ;;
    *) [[ $STATUS -eq $want ]] && ok=true ;;
  esac
  if [[ "$ok" != true ]]; then
    fail "$name" "expected exit $want, got $STATUS (steps: ${STATUSES[*]})"
    return 1
  fi
  local problem
  if problem="$(hygiene_problem)"; then
    fail "$name" "$problem"
    return 1
  fi
  pass "$name"
}

# hygiene_problem: prints what broke the rules every step keeps, and succeeds, when one did.
hygiene_problem() {
  if [[ $STATUS -eq 127 ]]; then
    echo "exit 127: a missing tool must exit 1 with an install hint"
    return 0
  fi
  if grep -q '^FORBIDDEN' "$LOG"; then
    echo "it called a download tool: $(grep '^FORBIDDEN' "$LOG" | cut -f3 | head -n 1)"
    return 0
  fi
  if awk -F'\t' '$1 == "pnpm" && $3 ~ /^(dlx|add|install|i)$/ { found = 1 } END { exit !found }' "$LOG"; then
    echo "it ran pnpm dlx/add/install: nothing may be downloaded at push time"
    return 0
  fi
  if awk -F'\t' '$1 == "dotnet" && $3 == "tool" && $4 ~ /^(install|restore|update)$/ { found = 1 } END { exit !found }' "$LOG"; then
    echo "it ran dotnet tool install/restore/update: nothing may be downloaded at push time"
    return 0
  fi
  local wrong
  wrong="$(awk -F'\t' -v root="$FIX" '$2 != root { print $1 " ran in " $2 }' "$LOG" | head -n 1)"
  if [[ -n "$wrong" ]]; then
    echo "a tool ran outside the repo root: $wrong"
    return 0
  fi
  if [[ "$(git -C "$FIX" status --porcelain --untracked-files=all)" != "$BEFORE_STATUS" ]]; then
    echo "it changed the repo outside PREPUSH_OUT: $(git -C "$FIX" status --porcelain --untracked-files=all | head -n 3 | tr '\n' ' ')"
    return 0
  fi
  return 1
}

# logged <tag>: the third field of the log lines a fixture script (prepare, check-coverage) or the reportgenerator stub
# (reportgenerator-matched, the count of reports its -reports: glob found) wrote.
logged() {
  awk -F'\t' -v tag="$1" '$1 == tag { print $3 }' "$LOG"
}

# calls <tool>: the tool's logged calls, one per line, args tab-separated.
calls() {
  awk -F'\t' -v tool="$1" 'BEGIN { OFS = "\t" } $1 == tool { $1 = ""; $2 = ""; sub(/^\t\t/, ""); print }' "$LOG"
}

# count_calls <tool> <ERE on the tab-separated args>
count_calls() {
  calls "$1" | grep -cE -- "$2"
}

# groups <token>...: the switches, one per line and sorted, a switch with its value ("--configuration Release") as one
# group, each token's leading ./ dropped, so the comparison ignores switch order but not switch values.
groups() {
  local tokens=("${@#./}") i=0 out=()
  while ((i < ${#tokens[@]})); do
    if [[ "${tokens[i]}" == -* && $((i + 1)) -lt ${#tokens[@]} && "${tokens[i + 1]}" != -* ]]; then
      out+=("${tokens[i]} ${tokens[i + 1]}")
      i=$((i + 2))
    else
      out+=("${tokens[i]}")
      i=$((i + 1))
    fi
  done
  ((${#out[@]} == 0)) || printf '%s\n' "${out[@]}" | LC_ALL=C sort
}

# has_call <tool> <positional count> <expected args...>: some call of the tool had exactly these args: the first
# <positional count> in this order, the rest as switches in any order.
has_call() {
  local tool="$1" npos="$2"
  shift 2
  local expected=("${@#./}") want_prefix want_groups line
  want_prefix="${expected[*]:0:npos}"
  want_groups="$(groups "${expected[@]:npos}")"
  while IFS= read -r line; do
    [[ -n "$line" ]] || continue
    local actual=()
    IFS=$'\t' read -ra actual <<< "$line"
    actual=("${actual[@]#"$FIX"/}")
    actual=("${actual[@]#./}")
    [[ "${actual[*]:0:npos}" == "$want_prefix" ]] || continue
    [[ "$(groups "${actual[@]:npos}")" == "$want_groups" ]] && return 0
  done < <(calls "$tool")
  return 1
}

# say <ERE>: the output matches, ignoring case.
say() {
  grep -qiE -- "$1" <<< "$OUTPUT"
}

# not_say <ERE>: the output has no match.
not_say() {
  ! say "$1"
}

no_calls() {
  [[ "$(calls "$1" | grep -c .)" -eq 0 ]]
}

# ── The step files ─────────────────────────────────────────────────────────
for file in "${STEP_FILES[@]}"; do
  OUTPUT=""
  check "pre-push.d has $file" test -f "$STEPS_SRC/$file"
done
# only_listed_steps: true when every NN-*.sh in pre-push.d is one STEP_FILES lists, so a step can't run untested, and one
# that was removed (76 and 78 went with the Python test tooling, #6) can't come back. Prints each step it doesn't list.
only_listed_steps() {
  local path name extra=()
  for path in "$STEPS_SRC"/[0-9][0-9]-*.sh; do
    [[ -e "$path" ]] || continue
    name="${path##*/}"
    [[ " ${STEP_FILES[*]} " == *" $name "* ]] || extra+=("$name")
  done
  [[ ${#extra[@]} -eq 0 ]] || {
    echo "pre-push.d has steps this suite doesn't list: ${extra[*]}"
    return 1
  }
}
OUTPUT=""
check "pre-push.d has no step but the ones listed here: no 76 or 78" only_listed_steps

# ── 10-repo-tests ──────────────────────────────────────────────────────────
run_steps 10
if expect_status "10-repo-tests passes when the repo tests pass" 0; then
  check "10-repo-tests runs every .github/ci/tests/*.test.sh, a non-executable one too" \
    test "$(cut -f3 "$LOG" | grep -cxE 'alpha|beta')" -eq 2
  check "10-repo-tests runs only *.test.sh (not helper.sh)" test "$(grep -c 'helper' "$LOG")" -eq 0
fi

CASE_ENV=(STUB_FAIL_REPO_TEST=beta)
run_steps 10
expect_status "10-repo-tests fails when a repo test fails" nonzero && check "its output shows the failing test" say 'repo test beta: FAIL'

# ── 12-central-pins ────────────────────────────────────────────────────────
run_steps 12
if expect_status "12-central-pins passes when every central pin is used" 0; then
  check "12-central-pins builds the branch's check_central_pins.cs" has_call dotnet 2 build .github/scripts/check_central_pins.cs
  check "12-central-pins runs it with --root ." \
    test "$(calls dotnet | grep -c $'^run\t--no-build\t--file\t.github/scripts/check_central_pins.cs\t--\t--root\t.$')" -eq 1
fi

CASE_ENV=(STUB_FAIL='dotnet run*check_central_pins.cs*')
run_steps 12
expect_status "12-central-pins fails when a central pin is unused" nonzero

CASE_ENV=(STUB_FAIL='dotnet build*check_central_pins.cs*')
run_steps 12
expect_status "12-central-pins fails when check_central_pins.cs doesn't build" nonzero \
  && check "it doesn't run the check then" test "$(calls dotnet | grep -c '^run')" -eq 0

MISSING=dotnet
run_steps 12
expect_status "12-central-pins without dotnet exits 1" 1 && check "with an install hint naming dotnet" say 'install.*dotnet|dotnet.*install'

# ── 20-prepare ─────────────────────────────────────────────────────────────
run_steps 20
expect_status "20-prepare passes when prepare.sh passes" 0 \
  && check "20-prepare runs exactly prepare.sh build" test "$(logged prepare)" = build

CASE_ENV=(STUB_FAIL_PREPARE='prepare build')
run_steps 20
expect_status "20-prepare fails when prepare.sh fails" nonzero

# ── 30-format ──────────────────────────────────────────────────────────────
run_steps 30
expect_status "30-format passes when dotnet format finds nothing" 0 \
  && check "30-format runs dotnet format Fixture.slnx --verify-no-changes" \
    has_call dotnet 2 format Fixture.slnx --verify-no-changes

CASE_ENV=(STUB_FAIL='dotnet format*')
run_steps 30
expect_status "30-format fails when dotnet format finds changes" nonzero

no_slnx() { rm "$1/Fixture.slnx"; }
PREP=no_slnx
run_steps 30
expect_status "30-format exits 1 with no .slnx" 1 && check "it doesn't run dotnet format then" no_calls dotnet

two_slnx() { : > "$1/Other.slnx"; }
PREP=two_slnx
run_steps 30
expect_status "30-format exits 1 with two .slnx" 1 && check "it doesn't run dotnet format then" no_calls dotnet

MISSING=dotnet
run_steps 30
expect_status "30-format without dotnet exits 1" 1 && check "with an install hint naming dotnet" say 'install.*dotnet|dotnet.*install'

# ── 40-build ───────────────────────────────────────────────────────────────
run_steps 40
expect_status "40-build passes when the build passes" 0 \
  && check "40-build runs dotnet build Fixture.slnx --configuration Release -warnaserror" \
    has_call dotnet 2 build Fixture.slnx --configuration Release -warnaserror

CASE_ENV=(STUB_FAIL='dotnet build*')
run_steps 40
expect_status "40-build fails when the build fails" nonzero

PREP=two_slnx
run_steps 40
expect_status "40-build exits 1 with two .slnx" 1 && check "it doesn't run dotnet build then" no_calls dotnet

MISSING=dotnet
run_steps 40
expect_status "40-build without dotnet exits 1" 1 && check "with an install hint naming dotnet" say 'install.*dotnet|dotnet.*install'

# ── 50-test ────────────────────────────────────────────────────────────────
# test_call <project folder>: CI's dotnet test command for the project, its id as discover_tests.cs makes it.
test_call() {
  local id
  id="$(tr '[:upper:]._' '[:lower:]--' <<< "$1")"
  has_call dotnet 2 test "tests/$1/$1.csproj" --configuration Release --no-build \
    --results-directory "$OUT/test-results" --report-xunit-trx --report-xunit-trx-filename "$id.trx" \
    --coverage --coverage-output-format cobertura --coverage-output "$id.cobertura.xml"
}

run_steps 50
if expect_status "50-test passes when every project passes" 0; then
  check "50-test lists the projects with discover_tests.cs --list" \
    test "$(count_calls dotnet $'^run\t.*discover_tests\\.cs.*\t--list(\t|$)')" -ge 1
  for project in Domain.Tests.Unit UI.Tests.Integration UI.Tests.E2E; do
    check "50-test runs $project with CI's switches" test_call "$project"
  done
  check "50-test runs E2E by default" test "$(count_calls dotnet $'^test\t.*E2E')" -eq 1
  check "50-test runs each project once, and nothing else with dotnet test" test "$(count_calls dotnet $'^test\t')" -eq 3
fi

CASE_ENV=(STUB_FAIL='dotnet test tests/Domain.Tests.Unit/*')
run_steps 50
expect_status "50-test fails when a project fails" nonzero \
  && check "50-test runs every project before failing" test "$(count_calls dotnet $'^test\t')" -eq 3

CASE_ENV=(STUB_FAIL='dotnet run *discover_tests*')
run_steps 50
expect_status "50-test fails when the discovery fails" nonzero \
  && check "it runs no tests then" test "$(count_calls dotnet $'^test\t')" -eq 0

CASE_ENV=(PREPUSH_E2E=0)
run_steps 50
if expect_status "50-test with PREPUSH_E2E=0 passes" 0; then
  check "PREPUSH_E2E=0 skips the *E2E* projects" test "$(count_calls dotnet $'^test\t.*E2E')" -eq 0
  check "PREPUSH_E2E=0 still runs the other projects" test "$(count_calls dotnet $'^test\t')" -eq 2
  check "50-test says it skipped E2E" say 'e2e'
fi

e2e_off() { git -C "$1" config --local prepush.e2e false; }
PREP=e2e_off
run_steps 50
if expect_status "50-test with prepush.e2e=false passes" 0; then
  check "prepush.e2e=false skips the *E2E* projects" test "$(count_calls dotnet $'^test\t.*E2E')" -eq 0
  check "prepush.e2e=false still runs the other projects" test "$(count_calls dotnet $'^test\t')" -eq 2
fi

CASE_ENV=(PREPUSH_FAST=1)
run_steps 50
expect_status "50-test with PREPUSH_FAST=1 skips (exit 78)" 78 && check "it runs no tests then" test "$(count_calls dotnet $'^test\t')" -eq 0

MISSING=dotnet
run_steps 50
expect_status "50-test without dotnet exits 1" 1 && check "with an install hint naming dotnet" say 'install.*dotnet|dotnet.*install'

# ── 60-coverage ────────────────────────────────────────────────────────────
# The coverage cases run 50 first, as the runner does, so its reports are in PREPUSH_OUT.
reportgenerator_call() {
  has_call dotnet 3 tool run reportgenerator "-reports:$OUT/**/*.cobertura.xml" "-targetdir:$OUT/coverage" \
    "-reporttypes:Html;Cobertura;JsonSummary" "-filefilters:-**/obj/**/*.cs;-**/*.generated.cs" "$@"
}
# The verbosity isn't CI's business at push time: accept CI's -verbosity:verbose or none.
reportgenerator_called_like_ci() {
  reportgenerator_call || reportgenerator_call -verbosity:verbose
}

run_steps 50 60
if expect_status "60-coverage passes at or above the threshold" 0; then
  check "60-coverage runs dotnet tool run reportgenerator with CI's arguments over PREPUSH_OUT" reportgenerator_called_like_ci
  check "the -reports: glob finds the reports 50-test wrote" test "$(logged reportgenerator-matched)" -ge 3
  check "60-coverage runs check-coverage.sh on \$PREPUSH_OUT/coverage/Summary.json" \
    test "$(logged check-coverage)" = "$OUT/coverage/Summary.json"
fi

CASE_ENV=(STUB_COVERAGE=80)
run_steps 50 60
expect_status "60-coverage fails below the threshold with E2E run" nonzero \
  && check "its output gives the figure and the threshold" say '80.*95'

CASE_ENV=(STUB_COVERAGE=80 PREPUSH_E2E=0)
run_steps 50 60
expect_status "60-coverage below the threshold with PREPUSH_E2E=0 only warns (exit 0)" 0 \
  && check "the warning says the figure isn't comparable to CI's" say 'compar'

PREP=e2e_off
CASE_ENV=(STUB_COVERAGE=80)
run_steps 50 60
expect_status "60-coverage below the threshold with prepush.e2e=false only warns (exit 0)" 0 \
  && check "the warning says the figure isn't comparable to CI's" say 'compar'

CASE_ENV=(PREPUSH_E2E=0)
run_steps 50 60
expect_status "60-coverage above the threshold with E2E skipped passes" 0

no_threshold() { rm "$1/.github/ci/coverage-threshold"; }
PREP=no_threshold
run_steps 50 60
expect_status "60-coverage fails without a threshold file" nonzero

PREP=no_threshold
CASE_ENV=(PREPUSH_E2E=0 STUB_COVERAGE=80)
run_steps 50 60
expect_status "60-coverage fails without a threshold file, E2E skipped too" nonzero

run_steps 60
expect_status "60-coverage fails when there are no coverage reports" nonzero

CASE_ENV=(PREPUSH_E2E=0)
run_steps 60
expect_status "60-coverage fails when there are no coverage reports, E2E skipped too" nonzero

CASE_ENV=(STUB_NO_REPORTGENERATOR=1)
run_steps 50 60
expect_status "60-coverage exits 1 when ReportGenerator isn't restored" 1 \
  && check "with the hint to run dotnet tool restore" say 'dotnet tool restore'

CASE_ENV=(PREPUSH_FAST=1)
run_steps 60
expect_status "60-coverage with PREPUSH_FAST=1 skips (exit 78)" 78 && check "it runs neither dotnet nor check-coverage.sh then" \
  test "$(grep -cE $'^(dotnet|check-coverage)\t' "$LOG")" -eq 0

MISSING=dotnet
run_steps 60
expect_status "60-coverage without dotnet exits 1" 1 && check "with an install hint naming dotnet" say 'install.*dotnet|dotnet.*install'

# ── 70-markdownlint ────────────────────────────────────────────────────────
run_steps 70
expect_status "70-markdownlint passes when markdownlint-cli2 passes" 0 \
  && check "70-markdownlint runs pnpm exec markdownlint-cli2 with the literal glob **/*.md" \
    test "$(calls pnpm)" = $'exec\tmarkdownlint-cli2\t**/*.md'

# What markdownlint-cli2 0.24 prints for a finding, and exits 1 (pnpm 12 passes the exit on and adds no line of its own).
FINDINGS=$'Linting: 2 files\nSummary: 1 issue in 1 file\ndocs/doc.md:2 error MD022/blanks-around-headings Headings should be surrounded by blank lines [Context: "# B"]'
CASE_ENV=(STUB_PNPM_SAYS="$FINDINGS")
run_steps 70
if expect_status "70-markdownlint exits 1 when markdownlint-cli2 finds problems" 1; then
  check "and says that markdownlint-cli2 found problems" say 'markdownlint-cli2 found problems'
  check "and doesn't send the author to pnpm install" not_say 'pnpm install|pnpm failed'
fi

# A finding that quotes pnpm's error code (a doc about this very failure) is still a finding: only a line that starts
# with the code is pnpm's own.
CASE_ENV=(STUB_PNPM_SAYS=$'docs/doc.md:3 error MD034/no-bare-urls Bare URL used [Context: "Error: ERR_PNPM_VERIFY_DEPS_BEFORE_RUN"]\ndocs/doc.md:4:1 error MD013/line-length ERR_PNPM_OUTDATED_LOCKFILE')
run_steps 70
if expect_status "70-markdownlint exits 1 on a finding that quotes a pnpm error code" 1; then
  check "and says that markdownlint-cli2 found problems" say 'markdownlint-cli2 found problems'
  check "and doesn't send the author to pnpm install" not_say 'pnpm install|pnpm failed'
fi

# So is a finding in a file whose name starts with a code: the code ends at white space or the line's end.
for named in ERR_PNPM_NOTES.md ERR_PNPM_VERIFY_DEPS_BEFORE_RUN.md ERR_PNPM_NOTES:1 'ERR_PNPM_NOTES-old.md'; do
  CASE_ENV=(STUB_PNPM_SAYS="$named:1:1 error MD041/first-line-heading First line in a file should be a top-level heading")
  run_steps 70
  if expect_status "70-markdownlint exits 1 on a finding in a file named $named" 1; then
    check "and says that markdownlint-cli2 found problems" say 'markdownlint-cli2 found problems'
    check "and doesn't send the author to pnpm install" not_say 'pnpm install|pnpm failed'
  fi
done

# finding_case <name> <output>: the step exits 1 and calls it markdownlint-cli2's finding, not pnpm's error.
finding_case() {
  CASE_ENV=(STUB_PNPM_SAYS="$2")
  run_steps 70
  if expect_status "70-markdownlint exits 1 on $1" 1; then
    check "and says that markdownlint-cli2 found problems" say 'markdownlint-cli2 found problems'
    check "and doesn't send the author to pnpm" not_say "pnpm install|pnpm failed|pnpm refused|isn't installed"
  fi
}

# Once markdownlint-cli2 has started, the rest of the output is its own, whatever a line looks like: a file's name can
# hold any byte, and only what comes before the banner is pnpm's. ML_RAN is what markdownlint-cli2 0.24.2 prints before
# its findings (captured, the Finding: line shortened); the first finding below is captured too, the rest are written
# by hand.
ML_RAN=$'markdownlint-cli2 v0.24.2 (markdownlint v0.42.2)\nFinding: **/*.md !**/node_modules/** !.squad/**\nLinting: 2 files\nSummary: 3 issues in 1 file\n'
finding_case "a finding in a file named like a code and a space, after the banner" \
  "$ML_RAN"'ERR_PNPM_NOTES old.md:2 error MD022/blanks-around-headings Headings should be surrounded by blank lines [Expected: 1; Actual: 0; Below] [Context: "## B"]'
finding_case "a finding in a file whose name holds a carriage return and then a code, after the banner" \
  "$ML_RAN"$'docs/a.md\rERR_PNPM_VERIFY_DEPS_BEFORE_RUN more.md:1 error MD041/first-line-heading First line in a file should be a top-level heading'
finding_case "a finding in a file whose name holds a bell and then a code, after the banner" \
  "$ML_RAN"$'\aERR_PNPM_VERIFY_DEPS_BEFORE_RUN more.md:1 error MD041/first-line-heading First line in a file should be a top-level heading'
finding_case "a finding in a file whose name holds a colour sequence and then a code, after the banner" \
  "$ML_RAN"$'\e[0mERR_PNPM_VERIFY_DEPS_BEFORE_RUN more.md:1 error MD041/first-line-heading First line in a file should be a top-level heading'
finding_case "a line after the banner that is pnpm's not-found message" \
  "$ML_RAN"$'  × Command "markdownlint-cli2" not found'
finding_case "an older pnpm's own line about the failed command, after the findings" \
  "$ML_RAN"$'docs/doc.md:2 error MD022/blanks-around-headings Headings should be surrounded by blank lines\n ERR_PNPM_RECURSIVE_EXEC_FIRST_FAIL  Command failed with exit code 1: markdownlint-cli2 **/*.md'
finding_case "a finding after a banner that is coloured" \
  $'\e[1mmarkdownlint-cli2 v0.24.2\e[0m (markdownlint v0.42.2)\nERR_PNPM_NOTES old.md:2 error MD022/blanks-around-headings Headings should be surrounded by blank lines'

# A carriage return ends no line, with or without the banner: only a line feed does.
finding_case "a finding in a file whose name holds a carriage return and then a code, with no banner" \
  $'docs/a.md\rERR_PNPM_VERIFY_DEPS_BEFORE_RUN more.md:1 error MD041/first-line-heading First line in a file should be a top-level heading'

# pnpm failing with no output at all (killed, say) is no pass and no pnpm error.
for silent in 1 137; do
  CASE_ENV=(STUB_PNPM_EXIT="$silent")
  run_steps 70
  if expect_status "70-markdownlint exits 1 when pnpm exits $silent and prints nothing" 1; then
    check "and says that markdownlint-cli2 found problems" say 'markdownlint-cli2 found problems'
    check "and doesn't send the author to pnpm install" not_say 'pnpm install|pnpm failed'
  fi
done

# A log the step can't write or read back (a folder is in its place) still fails the push.
log_is_a_folder() {
  mkdir "$OUT/markdownlint.log"
}
PREP=log_is_a_folder
CASE_ENV=(STUB_PNPM_SAYS=$'Error: ERR_PNPM_VERIFY_DEPS_BEFORE_RUN\n')
run_steps 70
expect_status "70-markdownlint exits 1 when pnpm fails and the log can't be read" 1

MISSING=pnpm
run_steps 70
# The step's own line, not the shell's "pnpm: command not found".
expect_status "70-markdownlint without pnpm exits 1" 1 \
  && check "with the step's own install hint for pnpm" say "^❌ pnpm isn't on PATH\. Install pnpm"

# The older form (written by hand): the code and the message on one line, exit 254.
CASE_ENV=(STUB_NO_MARKDOWNLINT=1)
run_steps 70
expect_status "70-markdownlint exits 1 when markdownlint-cli2 isn't installed" 1 \
  && check "with the hint to run pnpm install at the repo root" say "markdownlint-cli2 isn't installed: run pnpm install at the repo root\."

# The same form with exit 1: the text alone says it (written by hand).
CASE_ENV=(STUB_PNPM_SAYS=' ERR_PNPM_RECURSIVE_EXEC_FIRST_FAIL  Command "markdownlint-cli2" not found')
run_steps 70
expect_status "70-markdownlint exits 1 when pnpm can't find markdownlint-cli2 (the one-line form, exit 1)" 1 \
  && check "with the hint to run pnpm install, not a bare pnpm failure" say "markdownlint-cli2 isn't installed: run pnpm install"

# pnpm 12 says the same with exit 1 and the code on a line of its own (captured, with another command's name).
CASE_ENV=(STUB_PNPM_SAYS=$'Error: ERR_PNPM_RECURSIVE_EXEC_FIRST_FAIL\n\n  × Command "markdownlint-cli2" not found\n')
run_steps 70
expect_status "70-markdownlint exits 1 when pnpm 12 can't find markdownlint-cli2" 1 \
  && check "with the hint to run pnpm install, not a bare pnpm failure" say "markdownlint-cli2 isn't installed: run pnpm install"

# And under FORCE_COLOR=1 (captured, with another command's name).
CASE_ENV=(STUB_PNPM_SAYS=$'Error: \e[31mERR_PNPM_RECURSIVE_EXEC_FIRST_FAIL\e[0m\n\n  \e[31m×\e[0m Command "markdownlint-cli2" not found\n')
run_steps 70
expect_status "70-markdownlint exits 1 when pnpm 12 can't find markdownlint-cli2 and colours its error" 1 \
  && check "with the hint to run pnpm install, not a bare pnpm failure" say "markdownlint-cli2 isn't installed: run pnpm install"

# A finding that quotes pnpm's "not found" line is still a finding: only a line that is that message, after spaces, a
# code or pnpm's cross at most, is pnpm's own (all written by hand).
for quoted in \
  'docs/doc.md:3 error MD034/no-bare-urls Bare URL used [Context: "× Command "markdownlint-cli2" not found"]' \
  'Command "markdownlint-cli2" not found.md:1:1 error MD041/first-line-heading First line in a file should be a top-level heading' \
  'docs/doc.md:5 error MD013/line-length Line length [Context: "Error: ERR_PNPM_X"] Command "markdownlint-cli2" not found'; do
  CASE_ENV=(STUB_PNPM_SAYS="$quoted")
  run_steps 70
  if expect_status "70-markdownlint exits 1 on a finding that quotes pnpm's not-found line: ${quoted:0:32}" 1; then
    check "and says that markdownlint-cli2 found problems" say 'markdownlint-cli2 found problems'
    check "and doesn't send the author to pnpm install" not_say "pnpm install|pnpm failed|isn't installed"
  fi
done

# Exit 254 alone says it too, whatever the text.
CASE_ENV=(STUB_PNPM_SAYS='sh: 1: markdownlint-cli2: Permission denied' STUB_PNPM_EXIT=254)
run_steps 70
expect_status "70-markdownlint exits 1 when pnpm exits 254" 1 \
  && check "with the hint to run pnpm install" say "markdownlint-cli2 isn't installed: run pnpm install"

# #394: pnpm refuses to run anything when node_modules is missing or older than the workspace's settings
# (verifyDepsBeforeRun: error). markdownlint never ran, so this is no lint finding: the step still fails, and names
# the command that fixes it. It runs no install itself (expect_status refuses a pnpm install call).
verify_deps_case() {
  local name="$1"
  if expect_status "70-markdownlint exits 1 when $name" 1; then
    check "and names pnpm's error in its own line" say '^❌ .*ERR_PNPM_VERIFY_DEPS_BEFORE_RUN'
    check "and says that no Markdown was linted" say '^❌ .*, so no Markdown was linted\. '
    check "and gives the command that fixes it" say 'run pnpm install --frozen-lockfile at the repo root'
    check "and doesn't say markdownlint-cli2 found problems" not_say 'found problems'
    check "and ran pnpm once, to lint" test "$(calls pnpm)" = $'exec\tmarkdownlint-cli2\t**/*.md'
  fi
}
# pnpm 12.6.0 in a worktree with no node_modules (captured).
CASE_ENV=(STUB_PNPM_SAYS=$'Error: ERR_PNPM_VERIFY_DEPS_BEFORE_RUN\n\n  × Cannot check whether dependencies are outdated\n  help: Run "pnpm install"\n')
run_steps 70
verify_deps_case "pnpm 12 refuses to run without node_modules"

# pnpm 12.6.0 after allowBuilds changed since the install (captured, at d7f402e0).
CASE_ENV=(STUB_PNPM_SAYS=$'Error: ERR_PNPM_VERIFY_DEPS_BEFORE_RUN\n\n  × The value of the allowBuilds setting has changed\n  help: Run "pnpm install"\n')
run_steps 70
verify_deps_case "pnpm 12 refuses to run on stale dependencies"

# The same under FORCE_COLOR=1, which colours the code even through a pipe (captured): the colour is no part of the code.
CASE_ENV=(STUB_PNPM_SAYS=$'Error: \e[31mERR_PNPM_VERIFY_DEPS_BEFORE_RUN\e[0m\n\n  \e[31m×\e[0m Cannot check whether dependencies are outdated\n\e[36m  help: \e[0mRun "pnpm install"\n')
run_steps 70
verify_deps_case "pnpm 12 refuses to run and colours the code"

# Every case from here to the end of the section is written by hand, but the one marked captured (a workspace package
# without its node_modules).
# Colour before "Error:" and around the code, in the one-line form (another release may colour it so).
CASE_ENV=(STUB_PNPM_SAYS=$'\e[1;41m\e[97m ERR_PNPM_VERIFY_DEPS_BEFORE_RUN \e[0m\e[31m Cannot check whether dependencies are outdated\e[39m')
run_steps 70
verify_deps_case "pnpm refuses to run and colours the whole line"

# No escape sequence is part of the code, whatever its kind: the step reads the output with every one of them taken out,
# not only the colours it has seen pnpm print. $1 names the kind, $2 is what pnpm prints.
escape_case() {
  CASE_ENV=(STUB_PNPM_SAYS="$2")
  run_steps 70
  verify_deps_case "pnpm refuses to run and prints $1"
}
V=ERR_PNPM_VERIFY_DEPS_BEFORE_RUN
escape_case "colour in the colon form" $'Error: \e[38:5:196m'"$V"$'\e[0m'
escape_case "an erase-line sequence before the error" $'\e[2K\e[1GError: '"$V"$'\e[K'
escape_case "a show-cursor sequence before the error" $'\e[?25hError: '"$V"
escape_case "a sequence with an intermediate byte (cursor shape)" $'\e[0 qError: '"$V"
escape_case "the code as a hyperlink ended by BEL" $'Error: \e]8;;https://pnpm.io/errors\a'"$V"$'\e]8;;\a'
escape_case "the code as a hyperlink ended by ESC backslash" $'Error: \e]8;;https://pnpm.io/errors\e\\'"$V"$'\e]8;;\e\\'
escape_case "a window title before the error" $'\e]0;pnpm exec\aError: '"$V"
escape_case "a device control string before the error" $'\ePq#0;2;0;0;0\e\\Error: '"$V"
escape_case "a charset sequence around the code" $'Error: \e(B'"$V"$'\e(B\e[m'
escape_case "a save-cursor sequence before the error" $'\e7Error: '"$V"$'\e8'
escape_case "a hyperlink that never ends, then the error on the next line" $'\e]8;;https://pnpm.io\nError: '"$V"
escape_case "a lone ESC at the line's end" $'Error: '"$V"$'\e'
escape_case "a tab after the code, which stays white space" $'Error: '"$V"$'\tin "/repo"'
escape_case "a carriage return after the code, which stays white space" $'Error: '"$V"$'\rin "/repo"'
# The byte caveat below (C.UTF-8 on the host) holds for this one too.
escape_case "a hyperlink whose address holds a byte that is no character" $'Error: \e]8;;https://pnpm.io/\xff\xfe\a'"$V"$'\e]8;;\a'

# Each kind of string sequence (OSC, DCS, SOS, PM, APC, by the byte after ESC) goes with what it holds, ended either
# way. The text it holds is no output text: with the code held and other text after it, the line is no pnpm error.
for kind in ']' P X '^' _; do
  escape_case "a string sequence of kind ESC $kind before the error, ended by ESC backslash" $'\e'"$kind"$'some text\e\\Error: '"$V"
  escape_case "a string sequence of kind ESC $kind before the error, ended by BEL" $'\e'"$kind"$'some text\aError: '"$V"
  finding_case "a line whose string sequence of kind ESC $kind holds a pnpm error code" \
    $'\e'"$kind$V"$' \e\\docs/doc.md:3 error MD034/no-bare-urls Bare URL used'
done

# No control byte before the error hides it, one case a byte: 0x01 to 0x08, 0x0e to 0x1a, 0x1c to 0x1f and 0x7f go,
# and 0x0b and 0x0c are white space, as the tab and the carriage return are. (0x0a ends a line; ESC opens a sequence.)
for n in 1 2 3 4 5 6 7 8 11 12 14 15 16 17 18 19 20 21 22 23 24 25 26 28 29 30 31 127; do
  # shellcheck disable=SC2059 # the format is the byte's octal escape
  byte="$(printf "\\$(printf '%03o' "$n")")"
  escape_case "the control byte $(printf '0x%02x' "$n") before the error" "${byte}Error: $V"
done
# NUL can't ride in a variable, so the stub prints it from a file. The step takes it out itself: bash would drop it
# from the text too, but with a warning.
printf '\0Error: %s\n\0\n' "$V" > "$WORK/nul.txt"
CASE_ENV=(STUB_PNPM_FILE="$WORK/nul.txt")
run_steps 70
verify_deps_case "pnpm refuses to run and prints a NUL byte before the error" \
  && check "and bash had no NUL byte to warn about" not_say 'null byte'

# pnpm's own lines before its error don't hide it, a line that names markdownlint-cli2's version neither: the banner is
# a line that starts with the name, a space and "v".
escape_case "a warning line before the error" $' WARN  Unsupported engine: wanted node >=24\nError: '"$V"
escape_case "a line that mentions markdownlint-cli2's version before the error" $' WARN  deprecated markdownlint-cli2 v0.24.2\nError: '"$V"
escape_case "a line that starts with markdownlint-cli2's name and no version before the error" $'markdownlint-cli2 is deprecated\nError: '"$V"

# pnpm 12.6.0 with the root's node_modules there and a workspace package's missing (captured): pnpm wraps the line.
escape_case "its captured text for a workspace package without node_modules" $'Error: ERR_PNPM_VERIFY_DEPS_BEFORE_RUN\n\n  × Workspace package ui has dependencies but does not have a modules\n  │ directory\n  help: Run "pnpm install"\n'

# A log far larger than a pipe holds (about 1 MB) reads the same: the error first, then the rest.
{
  printf 'Error: ERR_PNPM_RECURSIVE_EXEC_FIRST_FAIL\n\n  × Command "markdownlint-cli2" not found\n'
  for ((i = 0; i < 12000; i++)); do
    printf '  at node:internal/modules/run_main:%05d (a line of filler to make the log long, some 80 bytes)\n' "$i"
  done
} > "$WORK/big-not-found.txt"
CASE_ENV=(STUB_PNPM_FILE="$WORK/big-not-found.txt")
run_steps 70
expect_status "70-markdownlint exits 1 when pnpm 12 can't find markdownlint-cli2 and the log is about 1 MB" 1 \
  && check "with the hint to run pnpm install, not a bare pnpm failure" say "markdownlint-cli2 isn't installed: run pnpm install" \
  && check "the log is over 1 MB" test "$(wc -c < "$WORK/big-not-found.txt")" -gt 1000000
{
  printf 'Error: %s\n' "$V"
  tail -n +2 "$WORK/big-not-found.txt"
} > "$WORK/big-verify-deps.txt"
CASE_ENV=(STUB_PNPM_FILE="$WORK/big-verify-deps.txt")
run_steps 70
verify_deps_case "pnpm refuses to run and the log is about 1 MB"

# The limits the step's header names, each pinned to what the step says today: it fails the push, with the wrong
# reason. None is known to happen.
finding_case "a limit: an 8-bit CSI byte before the code" $'Error: \x9b31m'"$V"$'\x9b0m'
finding_case "a limit: an 8-bit CSI as UTF-8 before the code" $'Error: \xc2\x9b31m'"$V"$'\xc2\x9b0m'
finding_case "a limit: a string sequence that never ends, on the code's own line" $'\e]8;;https://pnpm.io Error: '"$V"
finding_case "a limit: visible text before the code on its line" "pnpm: Error: $V"
finding_case "a limit: a progress line the error overwrites with a carriage return" $'Progress: resolved 1\rError: '"$V"
# With no banner at all (markdownlint-cli2 prints one before any finding), a finding that starts like a pnpm error is
# read as one.
CASE_ENV=(STUB_PNPM_SAYS='ERR_PNPM_NOTES old.md:2 error MD022/blanks-around-headings Headings should be surrounded by blank lines')
run_steps 70
expect_status "70-markdownlint exits 1 on a limit: a finding in a file named like a code and a space, with no banner" 1 \
  && check "and reads it as pnpm's error" say 'pnpm failed with ERR_PNPM_NOTES'

# A byte after the code that is no character in the step's locale doesn't hide the code. The harness runs the step
# under LANG=C.UTF-8; on a host without that locale the step runs in C either way, and this case can't tell a step
# that matches on bytes from one that doesn't.
CASE_ENV=(STUB_PNPM_SAYS=$'Error: ERR_PNPM_VERIFY_DEPS_BEFORE_RUN \xff\xfe in "/repo"')
run_steps 70
verify_deps_case "pnpm refuses to run and the line holds a byte that is no character"

# The one-line form: the code after a space, the message on the same line. It is the form this suite's
# not-found stub has always printed, kept in case a pnpm release prints it.
CASE_ENV=(STUB_PNPM_SAYS=' ERR_PNPM_VERIFY_DEPS_BEFORE_RUN  The value of the allowBuilds setting has changed. Run "pnpm install"')
run_steps 70
verify_deps_case "pnpm refuses to run on stale dependencies (the one-line form)"

# The verify-deps code wins over a missing markdownlint-cli2, by its text or by exit 254: pnpm ran nothing, and the
# install the step names brings markdownlint-cli2 too.
CASE_ENV=(STUB_PNPM_SAYS=$'Error: ERR_PNPM_VERIFY_DEPS_BEFORE_RUN\n\n  × Command "markdownlint-cli2" not found\n')
run_steps 70
verify_deps_case "pnpm refuses to run and also says markdownlint-cli2 is not found"

CASE_ENV=(STUB_PNPM_SAYS=$'Error: ERR_PNPM_VERIFY_DEPS_BEFORE_RUN\n' STUB_PNPM_EXIT=254)
run_steps 70
verify_deps_case "pnpm refuses to run and exits 254"

# With CRLF line endings (Git Bash on Windows).
CASE_ENV=(STUB_PNPM_SAYS=$'Error: ERR_PNPM_VERIFY_DEPS_BEFORE_RUN\r\n\r\n  × Cannot check whether dependencies are outdated\r')
run_steps 70
verify_deps_case "pnpm refuses to run on stale dependencies (CRLF output)"

# With two pnpm errors in the output, the first one is the one the step reads.
CASE_ENV=(STUB_PNPM_SAYS=$'Error: ERR_PNPM_VERIFY_DEPS_BEFORE_RUN\n\nError: ERR_PNPM_OUTDATED_LOCKFILE\n')
run_steps 70
verify_deps_case "pnpm refuses to run on stale dependencies and prints a second error"

# And in the other order the first is still the one: the verify-deps code on a later line names no install.
CASE_ENV=(STUB_PNPM_SAYS=$'Error: ERR_PNPM_OUTDATED_LOCKFILE\n\nError: ERR_PNPM_VERIFY_DEPS_BEFORE_RUN\n')
run_steps 70
if expect_status "70-markdownlint exits 1 when another pnpm error comes before the verify-deps one" 1; then
  check "and names the first error" say 'pnpm failed with ERR_PNPM_OUTDATED_LOCKFILE'
  check "and doesn't name a fix for another failure" not_say 'pnpm install'
fi

# Any other pnpm error is pnpm's too, not a finding: the step names the code and doesn't claim a fix it can't know.
CASE_ENV=(STUB_PNPM_SAYS=$'Error: ERR_PNPM_NO_IMPORTER_MANIFEST_FOUND\n\n  × No package.json was found in "/repo"\n')
run_steps 70
if expect_status "70-markdownlint exits 1 on another pnpm error" 1; then
  check "and names pnpm's error" say 'pnpm failed with ERR_PNPM_NO_IMPORTER_MANIFEST_FOUND'
  check "and doesn't say markdownlint-cli2 found problems" not_say 'found problems'
  check "and doesn't name a fix for another failure" not_say 'pnpm install'
fi

# ── 72-shellcheck, 74-shfmt ────────────────────────────────────────────────
# given <tool> <file>: the tool's one call got the file as an argument, once.
given() {
  [[ "$(calls "$1" | grep -c .)" -eq 1 && "$(calls "$1" | tr '\t' '\n' | grep -cxF -- "$2")" -eq 1 ]]
}
# picks <tool> <with .squad/: yes|no>: the call holds the files Lint Actions' shellcheck job picks, and nothing else.
picks() {
  local tool="$1" path
  for path in .github/hooks/commit-msg .github/hooks/pre-commit scripts/tool scripts/check.sh tools/run.sh \
    .github/hooks/pre-push.d/lib.sh .github/ci/prepare.sh; do
    given "$tool" "$path" || return 1
  done
  for path in scripts/lib/nested scripts/notes.txt .github/scripts/x.py .github/scripts/discover_tests.cs README.md; do
    ! given "$tool" "$path" || return 1
  done
  if [[ "$2" == yes ]]; then given "$tool" .squad/templates/sync.sh; else ! given "$tool" .squad/templates/sync.sh; fi
}
run_steps 72
expect_status "72-shellcheck passes when shellcheck passes" 0 \
  && check "72-shellcheck runs shellcheck on the files Lint Actions picks, .squad/ too" picks shellcheck yes

CASE_ENV=(STUB_FAIL='shellcheck*')
run_steps 72
expect_status "72-shellcheck fails when shellcheck finds problems" nonzero

MISSING=shellcheck
run_steps 72
expect_status "72-shellcheck without shellcheck exits 1" 1 \
  && check "with an install hint naming shellcheck" say 'install.*shellcheck|shellcheck.*install'

# Untracked, not deleted: the steps run from the fixture's checkout.
no_shell_files() {
  git -C "$1" ls-files | grep -E '\.sh$|^scripts/|^\.github/hooks/' | (cd "$1" && xargs git rm -q --cached --)
}
PREP=no_shell_files
run_steps 72
expect_status "72-shellcheck with no shell files skips (exit 78)" 78 && check "it doesn't run shellcheck then" no_calls shellcheck

run_steps 74
expect_status "74-shfmt passes when shfmt finds nothing" 0 \
  && check "74-shfmt runs shfmt -d on the same files but those under .squad/" picks shfmt no \
  && check "74-shfmt passes -d first" test "$(calls shfmt | cut -f1)" = -d

CASE_ENV=(STUB_FAIL='shfmt*')
run_steps 74
expect_status "74-shfmt fails when shfmt would reformat a file" nonzero

MISSING=shfmt
run_steps 74
expect_status "74-shfmt without shfmt exits 1" 1 && check "with an install hint naming shfmt" say 'install.*shfmt|shfmt.*install'

PREP=no_shell_files
run_steps 74
expect_status "74-shfmt with no shell files skips (exit 78)" 78 && check "it doesn't run shfmt then" no_calls shfmt

# ── 77-node-tests ──────────────────────────────────────────────────────────
run_steps 77
expect_status "77-node-tests passes when the Node suites pass" 0 \
  && check "77-node-tests runs node --test over every .github/scripts/tests/*.test.mjs, sorted, and not helper.mjs" \
    test "$(calls node)" = $'--test\t.github/scripts/tests/a.test.mjs\t.github/scripts/tests/b.test.mjs'

CASE_ENV=(STUB_FAIL='node*')
run_steps 77
expect_status "77-node-tests fails when a Node suite fails" nonzero

MISSING=node
run_steps 77
expect_status "77-node-tests without node exits 1" 1 && check "with an install hint naming Node.js" say 'install.*node|node.*install'

no_node_suites() { git -C "$1" rm -q --cached -- .github/scripts/tests/a.test.mjs .github/scripts/tests/b.test.mjs && rm -f -- "$1"/.github/scripts/tests/*.test.mjs; }
PREP=no_node_suites
run_steps 77
expect_status "77-node-tests with no Node suites skips (exit 78)" 78 && check "it doesn't run node then" no_calls node

# CI runs the same suites, so a suite added here runs in both.
OUTPUT=""
check "CI's Auto-merge tests job runs node --test over every .github/scripts/tests/*.test.mjs, as 77-node-tests does" \
  grep -qxF '        run: node --test .github/scripts/tests/*.test.mjs' "$REPO_ROOT/.github/workflows/ci.yml"

# ── 80-yamllint ────────────────────────────────────────────────────────────
run_steps 80
expect_status "80-yamllint passes when yamllint passes" 0 \
  && check "80-yamllint runs yamllint -c .yamllint.yml ." test "$(calls yamllint)" = $'-c\t.yamllint.yml\t.'

CASE_ENV=(STUB_FAIL='yamllint*')
run_steps 80
expect_status "80-yamllint fails when yamllint finds problems" nonzero

MISSING=yamllint
run_steps 80
expect_status "80-yamllint without yamllint exits 1" 1 && check "with an install hint naming yamllint" say 'install.*yamllint|yamllint.*install'

# ── 85-actionlint and 86-zizmor: optional ──────────────────────────────────
optional_step() {
  local nn="$1" tool="$2" setting="$3" var="$4"
  local name="$nn-$tool"

  run_steps "$nn"
  expect_status "$name is off by default (exit 78)" 78 && {
    check "$name says why it skipped" say "$tool"
    check "$name doesn't run $tool when off" no_calls "$tool"
  }

  MISSING="$tool"
  run_steps "$nn"
  expect_status "$name off by default doesn't need $tool (exit 78)" 78

  enable() { git -C "$1" config --local "$OPTIONAL_SETTING" true; }
  OPTIONAL_SETTING="$setting"
  PREP=enable
  run_steps "$nn"
  expect_status "$name with $setting=true passes when $tool passes" 0 \
    && check "$name with $setting=true runs $tool" test "$(calls "$tool" | grep -c '')" -ge 1

  CASE_ENV=("$var=1")
  run_steps "$nn"
  expect_status "$name with $var=1 passes when $tool passes" 0 \
    && check "$name with $var=1 runs $tool" test "$(calls "$tool" | grep -c '')" -ge 1

  CASE_ENV=("$var=1" "STUB_FAIL=$tool*")
  run_steps "$nn"
  expect_status "$name on fails when $tool finds problems" nonzero

  CASE_ENV=("$var=1")
  MISSING="$tool"
  run_steps "$nn"
  expect_status "$name on, without $tool, exits 1" 1 \
    && check "with an install hint naming $tool" say "install.*$tool|$tool.*install"

  OPTIONAL_SETTING="$setting"
  PREP=enable
  MISSING="$tool"
  run_steps "$nn"
  expect_status "$name on by git config, without $tool, exits 1" 1
}
optional_step 85 actionlint prepush.actionlint PREPUSH_ACTIONLINT
optional_step 86 zizmor prepush.zizmor PREPUSH_ZIZMOR

CASE_ENV=(PREPUSH_ZIZMOR=1)
run_steps 86
if expect_status "86-zizmor on runs" 0; then
  check "86-zizmor runs zizmor --offline" test "$(count_calls zizmor $'(^|\t)--offline(\t|$)')" -ge 1
  check "86-zizmor runs zizmor --min-severity medium, as CI does" \
    test "$(count_calls zizmor $'(^|\t)(--min-severity\tmedium|--min-severity=medium)(\t|$)')" -ge 1
fi

echo
echo "$PASSED passed, $FAILED failed, $SKIPPED skipped"
[[ $FAILED -eq 0 ]]
