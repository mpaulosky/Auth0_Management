#!/usr/bin/env bash
# Tests for .github/ci/prepare.sh, the repo's CI setup (this repo's own setup).
# Each case runs a copy of the script in a throwaway folder with stub pnpm and
# corepack that log their calls, so nothing is installed.
# Usage: bash .github/ci/tests/prepare.test.sh
set -uo pipefail

SCRIPT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/prepare.sh"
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
pass() {
  PASSED=$((PASSED + 1))
  echo "ok   - $1"
}
fail() {
  FAILED=$((FAILED + 1))
  echo "FAIL - $1"
  [[ -z "${2:-}" ]] || while IFS= read -r line; do echo "       | $line"; done <<< "$2"
}

# A PATH holding only the tools the script and the stubs need, so a case
# can leave pnpm or corepack out whatever the machine has installed.
SYSBIN="$TMP/sysbin"
mkdir -p "$SYSBIN"
for tool in bash env mkdir dirname cat chmod mv rm; do
  ln -s "$(command -v "$tool")" "$SYSBIN/$tool"
done

# new_repo: a fresh folder with the script at .github/ci/prepare.sh and
# stubs in $REPO/stubs. The pnpm stub logs "pnpm <args> @ <cwd>" and, on an
# install, writes the Tailwind CLI's package.json, unless NO_TAILWIND=1.
new_repo() {
  REPO="$TMP/repo-$RANDOM$RANDOM"
  LOG="$REPO/calls.log"
  mkdir -p "$REPO/.github/ci" "$REPO/src/UI" "$REPO/stubs" "$REPO/no-pnpm"
  cp "$SCRIPT" "$REPO/.github/ci/prepare.sh"
  : > "$LOG"
  cat > "$REPO/stubs/pnpm" << 'STUB'
#!/usr/bin/env bash
echo "pnpm $* @ $PWD" >> "$LOG"
if [[ "${FAIL_INSTALL:-}" == 1 ]]; then exit 1; fi
if [[ "$1" == install && "${NO_TAILWIND:-}" != 1 ]]; then
  mkdir -p src/UI/node_modules/@tailwindcss/cli
  echo '{}' > src/UI/node_modules/@tailwindcss/cli/package.json
fi
STUB
  # corepack enable --install-directory <dir> pnpm: writes a pnpm shim into <dir>.
  cat > "$REPO/stubs/corepack" << 'STUB'
#!/usr/bin/env bash
echo "corepack $* @ $PWD" >> "$LOG"
[[ "$1 $2" == "enable --install-directory" && "$4" == pnpm ]] || exit 3
cat "$STUB_DIR/pnpm" > "$3/pnpm"
chmod +x "$3/pnpm"
STUB
  # curl -o <file> <url>: logs its call and writes a stand-in shfmt that prints v3.14.1, or fails when FAIL_DOWNLOAD=1.
  cat > "$REPO/stubs/curl" << 'STUB'
#!/usr/bin/env bash
echo "curl $* @ $PWD" >> "$LOG"
[[ "${FAIL_DOWNLOAD:-}" != 1 ]] || exit 22
while (($#)); do
  if [[ "$1" == -o ]]; then printf '#!/usr/bin/env bash\necho v3.14.1\n' > "$2"; fi
  shift
done
STUB
  # sha256sum -c -: logs the line it was asked to check, and fails when FAIL_CHECKSUM=1.
  cat > "$REPO/stubs/sha256sum" << 'STUB'
#!/usr/bin/env bash
IFS= read -r line
echo "sha256sum $* < $line @ $PWD" >> "$LOG"
[[ "${FAIL_CHECKSUM:-}" != 1 ]]
STUB
  chmod +x "$REPO/stubs/pnpm" "$REPO/stubs/corepack" "$REPO/stubs/curl" "$REPO/stubs/sha256sum"
  # expose-dnx.sh beside the script: logs its run, and fails when FAIL_EXPOSE=1.
  cat > "$REPO/.github/ci/expose-dnx.sh" << 'STUB'
#!/usr/bin/env bash
echo "expose-dnx @ $PWD" >> "$LOG"
[[ "${FAIL_EXPOSE:-}" != 1 ]]
STUB
  cp "$REPO/stubs/corepack" "$REPO/no-pnpm/corepack"
}

# run <path> <args...>: runs the script from a subfolder (so a case shows it
# works from the repo root whatever the caller's folder) with PATH=<path>.
run() {
  local path="$1"
  shift
  OUTPUT="$(cd "$REPO/src" && env -i HOME="$TMP" PATH="$path" LOG="$LOG" STUB_DIR="$REPO/stubs" \
    RUNNER_TEMP="${RUNNER_TEMP_CASE:-$REPO/runner-temp}" ${GITHUB_PATH_CASE:+GITHUB_PATH="$GITHUB_PATH_CASE"} \
    ${FAIL_INSTALL:+FAIL_INSTALL=1} ${NO_TAILWIND:+NO_TAILWIND=1} ${FAIL_EXPOSE:+FAIL_EXPOSE=1} \
    ${FAIL_DOWNLOAD:+FAIL_DOWNLOAD=1} ${FAIL_CHECKSUM:+FAIL_CHECKSUM=1} \
    bash "$REPO/.github/ci/prepare.sh" "$@" 2>&1)"
  STATUS=$?
}

expect_status() {
  if [[ $STATUS -eq "$2" ]]; then pass "$1"; else fail "$1" "exit $STATUS (wanted $2): $OUTPUT"; fi
}
expect_log() {
  if grep -qxF -- "$2" "$LOG"; then pass "$1"; else fail "$1" "log: $(cat "$LOG")"; fi
}
expect_output() {
  if [[ "$OUTPUT" == *"$2"* ]]; then pass "$1"; else fail "$1" "output: $OUTPUT"; fi
}

# The build job: a frozen install at the repo root, then the Tailwind CLI is there.
new_repo
run "$REPO/stubs:$SYSBIN" build
expect_status "build succeeds when the install brings the Tailwind CLI" 0
expect_log "build runs a frozen pnpm install at the repo root" "pnpm install --frozen-lockfile @ $REPO"

# Each test job builds the UI too, so it installs the same way.
new_repo
run "$REPO/stubs:$SYSBIN" test UI.Tests.E2E
expect_status "test <name> succeeds" 0
expect_log "test <name> runs a frozen pnpm install at the repo root" "pnpm install --frozen-lockfile @ $REPO"

# Both jobs build the AppHost, whose build needs dnx or the aspire CLI on PATH, so both run expose-dnx.sh after the install.
new_repo
run "$REPO/stubs:$SYSBIN" build
expect_log "build runs expose-dnx.sh at the repo root" "expose-dnx @ $REPO"
new_repo
run "$REPO/stubs:$SYSBIN" test UI.Tests.E2E
expect_log "test <name> runs expose-dnx.sh at the repo root" "expose-dnx @ $REPO"
new_repo
FAIL_EXPOSE=1 run "$REPO/stubs:$SYSBIN" build
FAIL_EXPOSE=""
expect_status "a failed expose-dnx.sh fails the build job" 1
new_repo
FAIL_EXPOSE=1 run "$REPO/stubs:$SYSBIN" test UI.Tests.E2E
FAIL_EXPOSE=""
expect_status "a failed expose-dnx.sh fails a test job" 1

# verifyDepsBeforeRun: error makes pnpm exec fail on stale node_modules, so the
# install runs even when a Tailwind CLI is already installed (it may be stale).
new_repo
mkdir -p "$REPO/src/UI/node_modules/@tailwindcss/cli"
echo '{}' > "$REPO/src/UI/node_modules/@tailwindcss/cli/package.json"
run "$REPO/stubs:$SYSBIN" build
expect_log "build installs even when node_modules already has the Tailwind CLI" "pnpm install --frozen-lockfile @ $REPO"

new_repo
FAIL_INSTALL=1 run "$REPO/stubs:$SYSBIN" build
FAIL_INSTALL=""
expect_status "a failed pnpm install fails the setup" 1
expect_output "a failed pnpm install is named" "pnpm install --frozen-lockfile failed"

# The F1 guard: an install that leaves src/UI without the Tailwind CLI is refused here, not at the build.
new_repo
NO_TAILWIND=1 run "$REPO/stubs:$SYSBIN" build
NO_TAILWIND=""
expect_status "an install without the Tailwind CLI fails the setup" 1
expect_output "a missing Tailwind CLI is named" "src/UI/node_modules/@tailwindcss/cli/package.json"

new_repo
run "$REPO/stubs:$SYSBIN" deploy
expect_status "an unknown job is a usage error" 2
if [[ ! -s "$LOG" ]]; then pass "an unknown job installs nothing"; else fail "an unknown job installs nothing" "$(cat "$LOG")"; fi

new_repo
run "$REPO/stubs:$SYSBIN"
expect_status "no job is a usage error" 2

# No pnpm on PATH: corepack puts its pnpm shim in a folder of the runner's own, and later steps get it through GITHUB_PATH.
new_repo
GITHUB_PATH_CASE="$REPO/github_path" run "$REPO/no-pnpm:$SYSBIN" build
expect_status "without pnpm, corepack provides it" 0
expect_log "without pnpm, corepack enables it in RUNNER_TEMP" "corepack enable --install-directory $REPO/runner-temp/corepack-bin pnpm @ $REPO"
expect_log "without pnpm, the corepack pnpm runs the install" "pnpm install --frozen-lockfile @ $REPO"
if [[ "$(cat "$REPO/github_path" 2> /dev/null)" == "$REPO/runner-temp/corepack-bin" ]]; then
  pass "without pnpm, the shim folder is added to GITHUB_PATH for the later steps"
else
  fail "without pnpm, the shim folder is added to GITHUB_PATH for the later steps" "$(cat "$REPO/github_path" 2> /dev/null)"
fi
GITHUB_PATH_CASE=""

new_repo
run "$SYSBIN" build
expect_status "with neither pnpm nor corepack the setup fails" 1
expect_output "with neither pnpm nor corepack the fix is named" "corepack"

# The test name comes from a file name in the PR: it is data, never run.
new_repo
# shellcheck disable=SC2016 # the $( is the point: a literal name, not an expansion
run "$REPO/stubs:$SYSBIN" test 'x$(echo pwned > "$LOG")'
if grep -q pwned "$LOG"; then fail "the test name is never evaluated" "$(cat "$LOG")"; else pass "the test name is never evaluated"; fi

# The test jobs that run check_gh_repo.cs get the pinned shfmt release, checked against its SHA-256, in a folder of the runner's own
# that later steps get through GITHUB_PATH.
shfmt_url="https://github.com/mvdan/sh/releases/download/v3.14.1/shfmt_v3.14.1_linux_amd64"
shfmt_sum="76e77641faa025814b77f153b29796b8e6fa2fca03e0c76a691608b86c7ea7bf  shfmt.download"
for name in Scripts.Tests.Unit Scripts.Tests.Integration Workflows.Tests; do
  new_repo
  GITHUB_PATH_CASE="$REPO/github_path" run "$REPO/stubs:$SYSBIN" test "$name"
  expect_status "test $name installs shfmt" 0
  expect_log "test $name downloads the pinned shfmt release" \
    "curl -fsSL --retry 3 --retry-all-errors -o $REPO/runner-temp/shfmt-bin/shfmt.download $shfmt_url @ $REPO"
  expect_log "test $name checks the download against its pinned SHA-256" "sha256sum -c - < $shfmt_sum @ $REPO/runner-temp/shfmt-bin"
  expect_output "test $name prints the installed shfmt's version" "v3.14.1"
  if [[ -x "$REPO/runner-temp/shfmt-bin/shfmt" && "$(cat "$REPO/github_path" 2> /dev/null)" == "$REPO/runner-temp/shfmt-bin" ]]; then
    pass "test $name puts shfmt on GITHUB_PATH for the later steps"
  else
    fail "test $name puts shfmt on GITHUB_PATH for the later steps" "$(cat "$REPO/github_path" 2>&1)"
  fi
  GITHUB_PATH_CASE=""
done

new_repo
run "$REPO/stubs:$SYSBIN" test UI.Tests.Unit
expect_status "a test job that doesn't run shfmt succeeds" 0
if ! grep -q '^curl' "$LOG"; then pass "a test job that doesn't run shfmt downloads nothing"; else fail "a test job that doesn't run shfmt downloads nothing" "$(cat "$LOG")"; fi

new_repo
FAIL_CHECKSUM=1 run "$REPO/stubs:$SYSBIN" test Scripts.Tests.Unit
FAIL_CHECKSUM=""
expect_status "a shfmt download that fails its checksum fails the setup" 1
expect_output "a failed checksum is named" "doesn't match its pinned SHA-256"
if [[ -z "$(ls -A "$REPO/runner-temp/shfmt-bin")" ]]; then
  pass "a shfmt download that fails its checksum isn't installed"
else
  fail "a shfmt download that fails its checksum isn't installed" "$(ls -l "$REPO/runner-temp/shfmt-bin")"
fi

new_repo
FAIL_DOWNLOAD=1 run "$REPO/stubs:$SYSBIN" test Workflows.Tests
FAIL_DOWNLOAD=""
expect_status "a failed shfmt download fails the setup" 1
expect_output "a failed shfmt download is named" "downloading shfmt v3.14.1 failed"

# prepare.sh names the shfmt jobs by hand, so the list is pinned to the repo: each test project under tests/ (its test_name is its
# folder's, as discover_tests.cs gives it) gets shfmt exactly when a C# file of its own names check_gh_repo, the checker that runs it.
repo_root="$(cd "$(dirname "$SCRIPT")/../.." && pwd)"
projects=0
for project in "$repo_root"/tests/*/; do
  project="${project%/}"
  compgen -G "$project/*.csproj" > /dev/null || continue
  name="${project##*/}"
  projects=$((projects + 1))
  if grep -rlq --include='*.cs' --exclude-dir=bin --exclude-dir=obj check_gh_repo "$project"; then want=yes; else want=no; fi
  new_repo
  run "$REPO/stubs:$SYSBIN" test "$name"
  if grep -q '^curl' "$LOG"; then got=yes; else got=no; fi
  if [[ "$got" == "$want" ]]; then
    pass "test $name gets shfmt only if it runs check_gh_repo ($want)"
  else
    fail "test $name gets shfmt only if it runs check_gh_repo" "it runs check_gh_repo: $want; prepare.sh installs shfmt: $got"
  fi
done
if ((projects > 0)); then pass "the repo's test projects were found"; else fail "the repo's test projects were found" "none under $repo_root/tests"; fi

echo
echo "prepare.sh: $PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
