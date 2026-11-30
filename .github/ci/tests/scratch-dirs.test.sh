#!/usr/bin/env bash
# A suite that makes its scratch directory at the top level must stop with a message when it can't, and remove nothing (#105).
# Each suite below makes it in two checked steps, mktemp -d and then cd -P into it, and sets its EXIT trap only after both.
# Each runs twice, from a folder of its own that holds a sentinel file:
#   - with TMPDIR under the suite's own file, which can't exist (even as root), so mktemp -d fails. It must exit non-zero, print
#     MESSAGE and not ENTER (so it stopped at the first step), and leave the folder in place;
#   - with a stub mktemp that names a folder that doesn't exist, so the cd -P fails. It must exit non-zero, print ENTER, run none
#     of its cases, and leave the folder in place.
# expose-dnx.test.sh came first: before #105, a failed mktemp -d there could leave WORK as the current folder, as a plain cd ""
# succeeds before bash 5.3, and its EXIT trap deleted it. This suite lists itself; its nested runs stop right after the trap with
# exit 3, so its own guards are held to the same checks. Run at the top level with SCRATCH_DIRS_NESTED inherited, it fails, and a
# case checks that. The suites run under this script's own bash.
# Usage: bash .github/ci/tests/scratch-dirs.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
MESSAGE="::error::could not make a scratch directory"
ENTER="::error::could not enter the scratch directory"
NESTED="::error::scratch-dirs: SCRATCH_DIRS_NESTED is set, so this run checks nothing"
SUITES=(
  .github/ci/tests/check-blog-posts.test.sh
  .github/ci/tests/check-coverage.test.sh
  .github/ci/tests/check-pr-description.test.sh
  .github/ci/tests/expose-dnx.test.sh
  .github/ci/tests/prepare.test.sh
  .github/ci/tests/scratch-dirs.test.sh
  .github/hooks/tests/pre-commit.test.sh
  .github/hooks/tests/pre-push.d.test.sh
  .github/hooks/tests/pre-push.test.sh
  scripts/tests/check-git-hooks.test.sh
  scripts/tests/sync-copilot-review.test.sh
  scripts/tests/watch-pr.test.sh
)

tmp="$(mktemp -d)" || {
  echo "$MESSAGE"
  exit 1
}
WORK="$(cd -P -- "$tmp" && pwd -P)" || {
  echo "$ENTER $tmp"
  rm -rf "$tmp"
  exit 1
}
trap 'rm -rf "$WORK"' EXIT
# A nested run of this suite (it lists itself) stops here, once its guards have run, so it never starts another. It exits 3, a
# status no guard uses, so a run that went on past a guard is caught, and a top-level run that inherited the variable fails.
[[ -z "${SCRATCH_DIRS_NESTED:-}" ]] || {
  echo "$NESTED"
  exit 3
}

PASSED=0
FAILED=0
result() {
  if [[ "$2" == 0 ]]; then
    PASSED=$((PASSED + 1))
    echo "ok   - $1"
  else
    FAILED=$((FAILED + 1))
    echo "FAIL - $1"
  fi
}
# report <name> <problem>...: one result for the case, failed when there's any problem, with each problem below it.
report() {
  local name="$1" problem
  shift
  result "$name" "$#"
  for problem in "$@"; do echo "     $problem"; done
}

# A mktemp that succeeds but names a folder that doesn't exist, so the suite's cd -P step is the one that fails.
mkdir -p "$WORK/bin"
printf '#!/bin/sh\necho "%s/no-such-dir"\n' "$WORK" > "$WORK/bin/mktemp"
chmod +x "$WORK/bin/mktemp"

for suite in "${SUITES[@]}"; do
  dir="$WORK/${suite//\//-}"
  mkdir -p "$dir" && : > "$dir/sentinel"

  out="$(cd "$dir" && SCRATCH_DIRS_NESTED=1 TMPDIR="$ROOT/$suite/no-such-dir" "$BASH" "$ROOT/$suite" 2>&1)"
  status=$?
  problems=()
  [[ $status != 0 ]] || problems+=("it exited 0")
  [[ "$out" == *"$MESSAGE"* ]] || problems+=("it printed no \"$MESSAGE\"")
  [[ "$out" != *"$ENTER"* ]] || problems+=("it went on past the failed mktemp")
  [[ $status != 3 ]] || problems+=("it went on past its guards")
  [[ -e "$dir/sentinel" ]] || problems+=("it removed the folder it ran from")
  report "$suite, when mktemp fails, stops with a message and removes nothing" ${problems[@]+"${problems[@]}"}

  out="$(cd "$dir" && SCRATCH_DIRS_NESTED=1 PATH="$WORK/bin:$PATH" "$BASH" "$ROOT/$suite" 2>&1)"
  status=$?
  problems=()
  [[ $status != 0 ]] || problems+=("it exited 0")
  [[ "$out" == *"$ENTER"* ]] || problems+=("it printed no \"$ENTER\"")
  [[ "$out" != *" passed, "* ]] || problems+=("it ran its cases")
  [[ $status != 3 ]] || problems+=("it went on past its guards")
  [[ -e "$dir/sentinel" ]] || problems+=("it removed the folder it ran from")
  report "$suite, when it can't enter the folder mktemp names, stops with a message and removes nothing" \
    ${problems[@]+"${problems[@]}"}
done

# Run at the top level with SCRATCH_DIRS_NESTED inherited, this suite must fail, not skip its checks and exit 0 (#104's class).
out="$(cd "$WORK" && SCRATCH_DIRS_NESTED=1 "$BASH" "$ROOT/.github/ci/tests/scratch-dirs.test.sh" 2>&1)"
status=$?
problems=()
[[ $status != 0 ]] || problems+=("it exited 0")
[[ "$out" == *"$NESTED"* ]] || problems+=("it printed no \"$NESTED\"")
[[ "$out" != *" passed, "* ]] || problems+=("it ran its cases")
report "scratch-dirs.test.sh, with SCRATCH_DIRS_NESTED inherited, fails" ${problems[@]+"${problems[@]}"}

# Listing itself is what holds its own guards to the checks above.
problems=()
[[ " ${SUITES[*]} " == *" .github/ci/tests/scratch-dirs.test.sh "* ]] || problems+=("SUITES doesn't list it")
report "scratch-dirs.test.sh lists itself" ${problems[@]+"${problems[@]}"}

echo
echo "scratch dirs: $PASSED passed, $FAILED failed"
# The case above fails when SUITES is empty, and a run that passed nothing fails too.
[[ $FAILED -eq 0 && $PASSED -gt 0 ]]
