#!/usr/bin/env bash
# Tests for the steps in .github/hooks/pre-push.d/ (the runner, .github/hooks/pre-push, is tested by pre-push.test.sh).
#
# Each case copies the real step files into a throwaway repo (a fixture with one .slnx, the ReportGenerator manifest, the
# real check-coverage.sh and coverage-threshold, a stub prepare.sh and two fake repo tests) and runs a step there the way
# the runner does: `bash <step>` from the repo root, stdin /dev/null, with PREPUSH_OUT a fresh empty folder. PATH holds
# only stub tools and a sandbox of system utilities (bash, git, jq, coreutils and the like), so a tool that isn't stubbed
# isn't there at all.
#
# The stubs (dotnet, pnpm, yamllint, actionlint, zizmor, shellcheck, shfmt, ruff, node) log each call's argv and working folder to $STUB_LOG and exit 1
# when "<tool> <args>" matches one of the newline-separated globs in STUB_FAIL. The dotnet stub also plays the parts the
# steps lean on: `dotnet run ... discover_tests.cs ... --list` prints the projects in $STUB_TEST_LIST, `dotnet test` writes
# its TRX and Cobertura files where the switches say, and `dotnet tool run reportgenerator` expands -reports: and writes a
# JsonSummary whose line coverage is $STUB_COVERAGE (default 97). Download tools (npx, npm, uvx, pipx, pip, docker, curl,
# wget, corepack) are stubs that log a FORBIDDEN call.
#
# The step contract (.github/hooks/pre-push.d/README.md and the team's design):
#   10-repo-tests  runs each .github/ci/tests/*.test.sh, with bash
#   12-central-pins  dotnet build .github/scripts/check_central_pins.cs, then dotnet run --no-build --file
#                  .github/scripts/check_central_pins.cs -- --root ., as CI's build job does
#   14-copilot-sync  bash scripts/sync-copilot-review.sh --check, as the Copilot Review Sync workflow does
#   20-prepare     bash .github/ci/prepare.sh build (before the build: pnpm's verifyDepsBeforeRun)
#   30-format      dotnet format <the one *.slnx> --verify-no-changes; exit 1 unless there is exactly one .slnx
#   40-build       dotnet build <slnx> --configuration Release -warnaserror
#   50-test        the projects discover_tests.cs --list prints, each run with CI's dotnet test switches, every project
#                  before failing; E2E on by default, off for *E2E* projects with prepush.e2e=false or PREPUSH_E2E=0
#   60-coverage    dotnet tool run reportgenerator with CI's arguments over $PREPUSH_OUT/**/*.cobertura.xml, then
#                  bash .github/ci/check-coverage.sh "$PREPUSH_OUT/coverage/Summary.json"; when E2E was skipped, its exit 2
#                  (below the threshold) only warns (the figure isn't comparable to CI's) and exits 0; anything else fails
#   70-markdownlint  pnpm exec markdownlint-cli2 "**/*.md" (the glob passed literally, as CI does)
#   72-shellcheck  shellcheck over the tracked files Lint Actions' shellcheck job picks (*.sh, scripts/<no extension>,
#                  the git hooks); none at all skips (exit 78)
#   74-shfmt       shfmt -d over the same files but those under .squad/, whose style .editorconfig leaves to Squad
#   76-ruff        ruff check --isolated --no-cache --select F,B --target-version py312 -- .github/scripts, as the
#                  python-tests job runs it
#   77-node-tests  node --test over every .github/scripts/tests/*.test.mjs, sorted, as CI's Auto-merge tests job runs
#                  them; none at all skips (exit 78); a missing node exits 1 with a hint
#   78-pytest      .venv-tests/bin/python -m pytest .github/scripts/tests -q -p no:cacheprovider, in a git-ignored venv
#                  built with CI's pip install from .github/scripts/requirements-tests.txt and rebuilt only when the
#                  stamp written in the venv last (the file's sha256 and python3's cache_tag and hexversion) changes, is
#                  in an older format, or the venv's python doesn't start (-c pass); skips (78) unless the changes since the merge-base
#                  with origin/main touch .github/scripts/, .github/workflows/ or .github/ci/, and runs when that base
#                  can't be found; off (78) with prepush.pytest=false or PREPUSH_PYTEST=0, the variable winning; a missing
#                  python3, or one without venv/ensurepip, exits 1 with a hint; never calls pip, uv or uvx itself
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
  stat diff cmp seq sleep timeout nproc tput expr comm paste od sha256sum shasum; do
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
exit 0'

# shellcheck disable=SC2016
FORBIDDEN_BODY='printf "FORBIDDEN\t%s\t%s\n" "$PWD" "$tool $*" >> "$STUB_LOG"
echo "stub $tool: the steps must not download anything" >&2
exit 99'

printf '%s\n%s\n' "$STUB_HEAD" "$DOTNET_BODY" > "$STUBS/dotnet"
printf '%s\n%s\n' "$STUB_HEAD" "$PNPM_BODY" > "$STUBS/pnpm"
for tool in yamllint actionlint zizmor shellcheck shfmt ruff node; do
  printf '%s\nexit 0\n' "$STUB_HEAD" > "$STUBS/$tool"
done
for tool in npx npm uvx uv pipx pip pip3 docker curl wget corepack; do
  # shellcheck disable=SC2016
  printf '#!/usr/bin/env bash\ntool="$(basename "$0")"\n%s\n' "$FORBIDDEN_BODY" > "$STUBS/$tool"
done
chmod +x "$STUBS"/*
# python3 is a checked-in fake: it makes venvs whose bin/python is the fake venv-python.sh.
ln -s "$HERE/fakes/python3.sh" "$STUBS/python3"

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
printf 'pytest==9.0.1 --hash=sha256:00\n' > "$BASE/.github/scripts/requirements-tests.txt"
mkdir -p "$BASE/.github/scripts/tests"
printf 'def test_ok():\n    pass\n' > "$BASE/.github/scripts/tests/test_ok.py"
printf '.venv-tests/\n' > "$BASE/.gitignore"
# The shell files Lint Actions' shellcheck job picks, a Squad one among them, and files it doesn't: a .py, a dotted
# scripts/ file, a nested script without .sh, and a hook folder's README.
mkdir -p "$BASE/scripts/lib" "$BASE/.squad/templates" "$BASE/tools"
# shellcheck disable=SC2016
printf '%s\n' '#!/usr/bin/env bash' 'printf "copilot-sync\t%s\t%s\n" "$PWD" "$*" >> "$STUB_LOG"' \
  '[[ -z "${STUB_FAIL_COPILOT_SYNC:-}" ]] || { echo "copilot-instructions.md has drifted" >&2; exit 1; }' \
  > "$BASE/scripts/sync-copilot-review.sh"
printf '#!/usr/bin/env bash\n' | tee "$BASE/scripts/tool" "$BASE/scripts/lib/nested" "$BASE/.github/hooks/pre-commit" \
  "$BASE/.github/hooks/commit-msg" "$BASE/tools/run.sh" "$BASE/.squad/templates/sync.sh" > /dev/null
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
STEP_FILES=(10-repo-tests.sh 12-central-pins.sh 14-copilot-sync.sh 20-prepare.sh 30-format.sh 40-build.sh 50-test.sh
  60-coverage.sh 70-markdownlint.sh 72-shellcheck.sh 74-shfmt.sh 76-ruff.sh 77-node-tests.sh 78-pytest.sh 80-yamllint.sh 85-actionlint.sh 86-zizmor.sh)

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

no_calls() {
  [[ "$(calls "$1" | grep -c .)" -eq 0 ]]
}

# ── The step files ─────────────────────────────────────────────────────────
for file in "${STEP_FILES[@]}"; do
  OUTPUT=""
  check "pre-push.d has $file" test -f "$STEPS_SRC/$file"
done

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
  check "12-central-pins builds check_central_pins.cs, as CI does" has_call dotnet 2 build .github/scripts/check_central_pins.cs
  check "12-central-pins runs it with --root ., as CI does" \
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

# ── 14-copilot-sync ────────────────────────────────────────────────────────
run_steps 14
expect_status "14-copilot-sync passes when copilot-instructions.md is in sync" 0 \
  && check "14-copilot-sync runs exactly sync-copilot-review.sh --check" test "$(logged copilot-sync)" = --check

CASE_ENV=(STUB_FAIL_COPILOT_SYNC=1)
run_steps 14
expect_status "14-copilot-sync fails when copilot-instructions.md has drifted" nonzero \
  && check "its output says so" say 'drifted'

no_sync_script() { git -C "$1" rm -q scripts/sync-copilot-review.sh; }
PREP=no_sync_script
run_steps 14
expect_status "14-copilot-sync without scripts/sync-copilot-review.sh exits 1" 1 \
  && check "it names the missing script" say 'sync-copilot-review.sh'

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

CASE_ENV=(STUB_FAIL='pnpm exec markdownlint-cli2*')
run_steps 70
expect_status "70-markdownlint fails when markdownlint-cli2 finds problems" nonzero

MISSING=pnpm
run_steps 70
expect_status "70-markdownlint without pnpm exits 1" 1 && check "with an install hint naming pnpm" say 'pnpm'

CASE_ENV=(STUB_NO_MARKDOWNLINT=1)
run_steps 70
expect_status "70-markdownlint exits 1 when markdownlint-cli2 isn't installed" 1 \
  && check "with the hint to run pnpm install" say 'pnpm install'

# ── 72-shellcheck, 74-shfmt, 76-ruff ───────────────────────────────────────
# given <tool> <file>: the tool's one call got the file as an argument, once.
given() {
  [[ "$(calls "$1" | grep -c .)" -eq 1 && "$(calls "$1" | tr '\t' '\n' | grep -cxF -- "$2")" -eq 1 ]]
}
# picks <tool> <with .squad/: yes|no>: the call holds the files Lint Actions' shellcheck job picks, and nothing else.
picks() {
  local tool="$1" path
  for path in .github/hooks/commit-msg .github/hooks/pre-commit scripts/tool scripts/sync-copilot-review.sh tools/run.sh \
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

run_steps 76
expect_status "76-ruff passes when ruff passes" 0 \
  && check "76-ruff runs CI's ruff check over .github/scripts" \
    test "$(calls ruff)" = $'check\t--isolated\t--no-cache\t--select\tF,B\t--target-version\tpy312\t--\t.github/scripts'

CASE_ENV=(STUB_FAIL='ruff*')
run_steps 76
expect_status "76-ruff fails when ruff finds problems" nonzero

MISSING=ruff
run_steps 76
expect_status "76-ruff without ruff exits 1" 1 && check "with an install hint naming ruff" say 'install.*ruff|ruff.*install'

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

# ── 78-pytest ──────────────────────────────────────────────────────────────
REQ=.github/scripts/requirements-tests.txt
VENV=.venv-tests
STAMP="$VENV/.requirements.sha256"
# commit_in <repo> <path>: commit a change to the path.
commit_in() {
  mkdir -p "$1/$(dirname "$2")"
  echo "change" >> "$1/$2"
  git -C "$1" add -A
  git -C "$1" -c user.name=test -c user.email=test@example.com commit -q -m change
}
# A branch off origin/main, with one commit touching $GATE_PATH (none when it's empty).
branch_touching() {
  git -C "$1" update-ref refs/remotes/origin/main HEAD
  [[ -z "$GATE_PATH" ]] || commit_in "$1" "$GATE_PATH"
}
# sha_of <repo> <file>
sha_of() {
  (cd "$1" && sha256sum "$2" | cut -d' ' -f1)
}
# The fake python3's identity (sys.implementation.cache_tag and hexversion) unless STUB_PYTHON_ID says otherwise.
PY_ID="cpython-312 30c00f0"
# stamp_text <repo> [<python3 identity>]: the stamp 78-pytest writes for the repo's requirements file.
stamp_text() {
  printf 'requirements-sha256 %s\npython %s' "$(sha_of "$1" "$REQ")" "${2:-$PY_ID}"
}
# A venv as 78-pytest leaves one, stamped for the requirements file and the fake python3.
built_venv() {
  mkdir -p "$1/$VENV/bin"
  ln -s "$HERE/fakes/venv-python.sh" "$1/$VENV/bin/python"
  printf '%s\n' "$(stamp_text "$1")" > "$1/$STAMP"
}
pytest_ran() {
  has_call venv-python 2 -m pytest .github/scripts/tests -q -p no:cacheprovider
}
pip_installed_like_ci() {
  has_call venv-python 3 -m pip install --require-hashes --no-deps --only-binary=:all: -r "$REQ"
}
venv_made() {
  test "$(count_calls python3 $'^-m\tvenv\t')" -eq 1
}
# stamp_is_current [<python3 identity>]
stamp_is_current() {
  [[ -f "$FIX/$STAMP" && "$(cat "$FIX/$STAMP")" == "$(stamp_text "$FIX" "${1:-$PY_ID}")" ]]
}

# The path gate: each path the python-tests job covers runs it; anything else skips.
for GATE_PATH in .github/scripts/x.py .github/workflows/ci.yml .github/ci/tests/alpha.test.sh "$REQ"; do
  PREP=branch_touching
  run_steps 78
  expect_status "78-pytest runs when the branch changes $GATE_PATH" 0 && check "it runs pytest then" pytest_ran
done
GATE_PATH=docs/doc.md
PREP=branch_touching
run_steps 78
expect_status "78-pytest skips (exit 78) when the branch changes only docs/doc.md" 78 && {
  check "it says why" say 'origin/main'
  check "it runs no python then" test "$(grep -cE $'^(python3|venv-python)\t' "$LOG")" -eq 0
}
GATE_PATH=""
PREP=branch_touching
run_steps 78
expect_status "78-pytest skips (exit 78) when the branch has no changes past origin/main" 78
# Once every suite is ported to xUnit, pytest would collect nothing and fail (exit 5), so the step skips.
no_python_tests() {
  git -C "$1" rm -q .github/scripts/tests/test_ok.py
  git -C "$1" -c user.name=test -c user.email=test@example.com commit -q -m "port the last suite"
}
PREP=no_python_tests
run_steps 78
expect_status "78-pytest skips (exit 78) when .github/scripts/tests has no test file left" 78 && {
  check "it says why" say 'no Python test files'
  check "it runs no python then" test "$(grep -cE $'^(python3|venv-python)\t' "$LOG")" -eq 0
}
# A change still in the working tree counts too.
uncommitted_script_change() {
  git -C "$1" update-ref refs/remotes/origin/main HEAD
  echo "change" >> "$1/.github/scripts/x.py"
}
PREP=uncommitted_script_change
run_steps 78
expect_status "78-pytest runs for an uncommitted change under .github/scripts/" 0 && check "it runs pytest then" pytest_ran

# Fail closed: without a base to compare with, it runs.
run_steps 78
expect_status "78-pytest runs when there is no origin/main" 0 && {
  check "it runs pytest then" pytest_ran
  check "it says it couldn't find the base" say 'origin/main'
}
unrelated_main() {
  local tree commit
  tree="$(git -C "$1" hash-object -t tree /dev/null)"
  commit="$(git -C "$1" -c user.name=test -c user.email=test@example.com commit-tree "$tree" -m unrelated)"
  git -C "$1" update-ref refs/remotes/origin/main "$commit"
}
PREP=unrelated_main
run_steps 78
expect_status "78-pytest runs when the branch has no merge-base with origin/main" 0 && check "it runs pytest then" pytest_ran

# The opt-out, and its precedence: the variable wins over git config.
CASE_ENV=(PREPUSH_PYTEST=0)
run_steps 78
expect_status "78-pytest with PREPUSH_PYTEST=0 skips (exit 78)" 78 && {
  check "it says how to turn it back on" say 'prepush\.pytest|PREPUSH_PYTEST=1'
  check "it runs no python then" test "$(grep -cE $'^(python3|venv-python)\t' "$LOG")" -eq 0
}
pytest_off() { git -C "$1" config --local prepush.pytest false; }
PREP=pytest_off
run_steps 78
expect_status "78-pytest with prepush.pytest=false skips (exit 78)" 78 && check "it says how to turn it back on" say 'prepush\.pytest'
PREP=pytest_off
CASE_ENV=(PREPUSH_PYTEST=1)
run_steps 78
expect_status "78-pytest with PREPUSH_PYTEST=1 runs over prepush.pytest=false" 0 && check "it runs pytest then" pytest_ran
pytest_on() { git -C "$1" config --local prepush.pytest true; }
PREP=pytest_on
CASE_ENV=(PREPUSH_PYTEST=0)
run_steps 78
expect_status "78-pytest with PREPUSH_PYTEST=0 skips over prepush.pytest=true" 78
CASE_ENV=(PREPUSH_PYTEST=maybe)
run_steps 78
expect_status "78-pytest with PREPUSH_PYTEST=maybe exits 1" 1

# The venv: built on a miss, with CI's install, stamped; reused on a hit.
run_steps 78
if expect_status "78-pytest with no venv builds one and passes" 0; then
  check "it makes the venv with python3 -m venv $VENV" has_call python3 3 -m venv "$VENV"
  check "it installs with CI's pip switches, from the venv's python" pip_installed_like_ci
  check "it stamps the venv with the requirements file's sha256 and python3's identity" stamp_is_current
  check "it runs pytest -q -p no:cacheprovider from the venv" pytest_ran
fi
PREP=built_venv
run_steps 78
if expect_status "78-pytest with a current stamp passes" 0; then
  check "a current stamp makes no venv" test "$(count_calls python3 $'^-m\tvenv')" -eq 0
  check "a current stamp installs nothing" test "$(count_calls venv-python $'^-m\tpip')" -eq 0
  check "a current stamp still runs pytest" pytest_ran
  check "a current stamp first checks the venv's python starts (-c pass)" has_call venv-python 2 -c pass
  check "it says it reuses the venv" say 'Reusing'
fi
stale_stamp() {
  built_venv "$1"
  echo 0000 > "$1/$STAMP"
}
PREP=stale_stamp
run_steps 78
expect_status "78-pytest with a stale stamp rebuilds the venv and passes" 0 \
  && check "it makes the venv again" venv_made && check "it installs again" pip_installed_like_ci \
  && check "it stamps the new hash" stamp_is_current
requirements_changed() {
  built_venv "$1"
  echo 'pyyaml==6.0.3 --hash=sha256:11' >> "$1/$REQ"
  git -C "$1" -c user.name=test -c user.email=test@example.com commit -q -am bump
}
PREP=requirements_changed
run_steps 78
expect_status "78-pytest rebuilds the venv after requirements-tests.txt changes" 0 \
  && check "it makes the venv again" venv_made && check "it installs again" pip_installed_like_ci \
  && check "it stamps the new hash" stamp_is_current
venv_without_python() {
  built_venv "$1"
  rm "$1/$VENV/bin/python"
}
PREP=venv_without_python
run_steps 78
expect_status "78-pytest rebuilds a stamped venv that has no bin/python" 0 && check "it makes the venv again" venv_made

# The interpreter: a python3 upgrade leaves bin/python resolving and the requirements unchanged, so the stamp names
# python3 too, and a venv whose python doesn't start is rebuilt.
NEW_PY_ID="cpython-313 30d00f0"
built_venv_with_leftover() {
  built_venv "$1"
  : > "$1/$VENV/leftover"
}
PREP=built_venv_with_leftover
CASE_ENV=(STUB_PYTHON_ID="$NEW_PY_ID")
run_steps 78
if expect_status "78-pytest rebuilds the venv after python3 changes version" 0; then
  check "it says python3 changed" say 'python3'
  check "it deletes the old venv first" test ! -e "$FIX/$VENV/leftover"
  check "it makes the venv again" venv_made
  check "it installs again" pip_installed_like_ci
  check "it stamps the new python3" stamp_is_current "$NEW_PY_ID"
  check "it runs pytest" pytest_ran
fi
old_format_stamp() {
  built_venv "$1"
  sha_of "$1" "$REQ" > "$1/$STAMP"
}
PREP=old_format_stamp
run_steps 78
expect_status "78-pytest rebuilds a venv whose stamp is the old format (the requirements sha256 alone)" 0 \
  && check "it makes the venv again" venv_made && check "it installs again" pip_installed_like_ci \
  && check "it stamps the new format" stamp_is_current
broken_venv_python() {
  built_venv "$1"
  rm "$1/$VENV/bin/python"
  ln -s "$(type -P false)" "$1/$VENV/bin/python"
}
PREP=broken_venv_python
run_steps 78
if expect_status "78-pytest rebuilds a stamped venv whose python doesn't start" 0; then
  check "it says the venv's python didn't start" say "start"
  check "it makes the venv again" venv_made
  check "it installs again" pip_installed_like_ci
  check "it stamps the venv" stamp_is_current
  check "it runs pytest from the new venv" pytest_ran
fi
CASE_ENV=(STUB_FAIL='python3 -c*')
PREP=built_venv
run_steps 78
expect_status "78-pytest fails when python3 can't report its version" 1 && {
  check "it says python3 couldn't report its version" say 'python3.*version'
  check "it leaves the venv alone" test -L "$FIX/$VENV/bin/python"
  check "it doesn't run pytest then" test "$(count_calls venv-python $'^-m\tpytest')" -eq 0
}

# A failed install leaves no stamp, so the next run rebuilds.
CASE_ENV=(STUB_PIP_PARTIAL=1)
run_steps 78
expect_status "78-pytest fails when pip's install fails partway" 1 && {
  check "it shows pip's output" say 'DO NOT MATCH THE HASHES'
  check "a partial install leaves no stamp" test ! -e "$FIX/$STAMP"
  check "it doesn't run pytest then" test "$(count_calls venv-python $'^-m\tpytest')" -eq 0
}
PREP=stale_stamp
CASE_ENV=(STUB_PIP_PARTIAL=1)
run_steps 78
expect_status "78-pytest fails when the rebuild's install fails" 1 \
  && check "the old stamp doesn't survive the failed rebuild" test ! -e "$FIX/$STAMP"
PREP=built_venv
CASE_ENV=(STUB_PYTHON_ID="$NEW_PY_ID" STUB_PIP_PARTIAL=1)
run_steps 78
expect_status "78-pytest fails when the rebuild after a python3 change fails" 1 \
  && check "it leaves no stamp, so the next run rebuilds" test ! -e "$FIX/$STAMP"
PREP=broken_venv_python
CASE_ENV=(STUB_PIP_PARTIAL=1)
run_steps 78
expect_status "78-pytest fails when the rebuild of a venv whose python doesn't start fails" 1 \
  && check "it leaves no stamp, so the next run rebuilds" test ! -e "$FIX/$STAMP"

# Missing tools.
MISSING=python3
run_steps 78
expect_status "78-pytest without python3 exits 1" 1 && check "with an install hint naming python3" say 'install.*python3|python3.*install'
CASE_ENV=(STUB_NO_VENV=1)
run_steps 78
expect_status "78-pytest with a python3 that has no venv or ensurepip exits 1" 1 && {
  check "with a hint naming python3-venv" say 'python3-venv'
  check "it leaves no stamp" test ! -e "$FIX/$STAMP"
}
CASE_ENV=(STUB_FAIL='python3 -m venv*')
run_steps 78
expect_status "78-pytest fails when python3 -m venv fails" 1 && check "it leaves no stamp" test ! -e "$FIX/$STAMP"

# pytest failing fails the step.
CASE_ENV=(STUB_FAIL='venv-python -m pytest*')
run_steps 78
expect_status "78-pytest fails when pytest fails" 1 && check "the venv stays stamped, so the next run reuses it" stamp_is_current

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
