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
# case checks that. A run three deep (SCRATCH_DIRS_DEPTH) exits 4 before its guards, so losing that stop can't recurse without
# end; cases check that, that the depth is exported, and that an inherited value other than 0 or 1 stops it the same way without
# being evaluated. The suites run under this script's own bash. A last case holds SUITES to the tree: every suite that makes a
# top-level scratch directory must be listed, or exempt with its reason in EXEMPT.
# Usage: bash .github/ci/tests/scratch-dirs.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
MESSAGE="::error::could not make a scratch directory"
ENTER="::error::could not enter the scratch directory"
NESTED="::error::scratch-dirs: SCRATCH_DIRS_NESTED is set, so this run checks nothing"
DEEP="::error::scratch-dirs: nested "
SUITES=(
  .github/ci/tests/check-blog-posts.test.sh
  .github/ci/tests/check-coverage.test.sh
  .github/ci/tests/check-pr-description.test.sh
  .github/ci/tests/expose-dnx.test.sh
  .github/ci/tests/prepare.test.sh
  .github/ci/tests/scratch-dirs.test.sh
  .github/ci/tests/squad-hooks.test.sh
  .github/hooks/tests/pre-commit.test.sh
  .github/hooks/tests/pre-push.d.test.sh
  .github/hooks/tests/pre-push.test.sh
  scripts/tests/check-git-hooks.test.sh
  scripts/tests/squad-hooks-guard.test.sh
  scripts/tests/squad-state-cutover.test.sh
  scripts/tests/squad-state-sync.test.sh
  scripts/tests/watch-pr.test.sh
)
# A bound that doesn't depend on the stop after the trap: a run is at most two deep (the top level and the runs it starts).
# Without that stop, the inherited case's run would start another without end, so the third level exits 4 and the parents fail.
# The inherited value is matched as a string and never evaluated, since bash arithmetic runs a command in an array subscript;
# anything but unset, empty, 0 or 1 stops here, and the line is constant, so it never echoes the value.
case "${SCRATCH_DIRS_DEPTH:-0}" in
  0) SCRATCH_DIRS_DEPTH=1 ;;
  1) SCRATCH_DIRS_DEPTH=2 ;;
  *)
    echo "${DEEP}3 deep, so the stop after the trap is gone"
    exit 4
    ;;
esac
export SCRATCH_DIRS_DEPTH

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
# has_line <line> <text>: whether <text> holds <line> as a whole line. A substring check would also match a nested run's own
# report, whose FAIL detail quotes the line.
has_line() {
  [[ $'\n'"$2"$'\n' == *$'\n'"$1"$'\n'* ]]
}

# The bound only holds if each run passes its depth on, so the runs this one starts must see SCRATCH_DIRS_DEPTH as 1. Without
# that, and without the stop after the trap, the inherited case below would start runs without end, so a failure here ends
# the run before any of the cases that start one.
problems=()
seen="$(printenv SCRATCH_DIRS_DEPTH)"
[[ "$seen" == 1 ]] || problems+=("its runs see SCRATCH_DIRS_DEPTH as \"$seen\", not 1")
report "scratch-dirs.test.sh passes its depth to the runs it starts" ${problems[@]+"${problems[@]}"}
((FAILED == 0)) || {
  echo
  echo "scratch dirs: $PASSED passed, $FAILED failed"
  exit 1
}

# A mktemp that succeeds but names a folder that doesn't exist, so the suite's cd -P step is the one that fails. It works the
# folder out from its own path at run time, so WORK (under TMPDIR, which could hold "$(...)") is never written into the script.
mkdir -p "$WORK/bin"
# shellcheck disable=SC2016 # The $ signs are the stub's own, expanded when it runs.
printf '#!/bin/sh\nprintf "%%s\\n" "$(dirname -- "$0")/../no-such-dir"\n' > "$WORK/bin/mktemp"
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
has_line "$NESTED" "$out" || problems+=("it printed no line \"$NESTED\"")
[[ "$out" != *" passed, "* ]] || problems+=("it ran its cases")
report "scratch-dirs.test.sh, with SCRATCH_DIRS_NESTED inherited, fails" ${problems[@]+"${problems[@]}"}

# Run as a third level, this suite must stop before its guards with DEEP and exit 4. TMPDIR is under its own file, so a bound
# that came after the first guard would stop there with exit 1 instead. SCRATCH_DIRS_NESTED is set too, so a run without the
# bound stops at the trap at the latest, rather than starting another.
SELF_TMPDIR="$ROOT/.github/ci/tests/scratch-dirs.test.sh/no-such-dir"
out="$(cd "$WORK" && SCRATCH_DIRS_DEPTH=2 SCRATCH_DIRS_NESTED=1 TMPDIR="$SELF_TMPDIR" \
  "$BASH" "$ROOT/.github/ci/tests/scratch-dirs.test.sh" 2>&1)"
status=$?
problems=()
[[ $status == 4 ]] || problems+=("it exited $status, not 4")
has_line "${DEEP}3 deep, so the stop after the trap is gone" "$out" || problems+=("it printed no \"${DEEP}3 deep\" line")
[[ "$out" != *" passed, "* ]] || problems+=("it ran its cases")
report "scratch-dirs.test.sh, run three deep, stops before its guards" ${problems[@]+"${problems[@]}"}

# Run two deep, this suite must pass 2 on, so a third level stops. A stub mktemp records the depth it sees and fails, so the run
# stops at its first guard, before it can start another.
mkdir -p "$WORK/depth-bin"
# shellcheck disable=SC2016 # The $ signs are the stub's own, expanded when it runs.
printf '#!/bin/sh\nprintenv SCRATCH_DIRS_DEPTH > "$(dirname -- "$0")/seen"\nexit 1\n' > "$WORK/depth-bin/mktemp"
chmod +x "$WORK/depth-bin/mktemp"
out="$(cd "$WORK" && SCRATCH_DIRS_DEPTH=1 SCRATCH_DIRS_NESTED=1 PATH="$WORK/depth-bin:$PATH" \
  "$BASH" "$ROOT/.github/ci/tests/scratch-dirs.test.sh" 2>&1)"
status=$?
seen="$(cat "$WORK/depth-bin/seen" 2> /dev/null)"
problems=()
[[ $status == 1 ]] || problems+=("it exited $status, not 1")
[[ "$out" == *"$MESSAGE"* ]] || problems+=("it printed no \"$MESSAGE\"")
[[ "$seen" == 2 ]] || problems+=("its runs see SCRATCH_DIRS_DEPTH as \"$seen\", not 2")
report "scratch-dirs.test.sh, run two deep, passes its depth to the runs it starts" ${problems[@]+"${problems[@]}"}

# An inherited SCRATCH_DIRS_DEPTH is matched as a string, never evaluated: in bash arithmetic, an array subscript in it runs a
# command. Any value but 0 or 1 must stop the run before its guards, as three deep does, and run nothing. The touch in the first
# two values writes into the folder the run starts in, so a run that evaluated one leaves the file behind.
n=0
# shellcheck disable=SC2016 # The $( ) in the first two values is the payload, kept literal.
for value in 'BASH_VERSINFO[$(touch pwned)]' 'ROOT[$(touch pwned)]' 08 '1 1' -1 9223372036854775807; do
  n=$((n + 1))
  dir="$WORK/depth-$n"
  mkdir -p "$dir"
  out="$(cd "$dir" && SCRATCH_DIRS_DEPTH="$value" SCRATCH_DIRS_NESTED=1 TMPDIR="$SELF_TMPDIR" \
    "$BASH" "$ROOT/.github/ci/tests/scratch-dirs.test.sh" 2>&1)"
  status=$?
  problems=()
  [[ $status == 4 ]] || problems+=("it exited $status, not 4")
  has_line "${DEEP}3 deep, so the stop after the trap is gone" "$out" || problems+=("it printed no \"${DEEP}3 deep\" line")
  [[ ! -e "$dir/pwned" ]] || problems+=("it ran the command in the value")
  report "scratch-dirs.test.sh, with SCRATCH_DIRS_DEPTH=\"$value\" inherited, stops before its guards and runs nothing" \
    ${problems[@]+"${problems[@]}"}
done

# Listing itself is what holds its own guards to the checks above.
problems=()
[[ " ${SUITES[*]} " == *" .github/ci/tests/scratch-dirs.test.sh "* ]] || problems+=("SUITES doesn't list it")
report "scratch-dirs.test.sh lists itself" ${problems[@]+"${problems[@]}"}

# SUITES is kept by hand, so a case holds it to the tree: every suite under the three test folders that makes its scratch
# directory at the top level (a column-0 NAME="$(mktemp -d)") must be in SUITES or in EXEMPT, and each EXEMPT entry must still be
# such a suite, so an exemption can't go stale.
EXEMPT=(
  # Each is guarded, but prints its own message rather than MESSAGE and ENTER, and was left out of #105's scope; listed in
  # SUITES, each would fail only the message checks.
  scripts/tests/cleanup.test.sh
  scripts/tests/lint-edited-file.test.sh
  scripts/tests/work-issue.test.sh
)
SCRATCH_ASSIGN='^[A-Za-z_][A-Za-z0-9_]*="\$\(mktemp -d\)"'
problems=()
found=()
while IFS= read -r path; do
  found+=("${path#"$ROOT"/}")
done < <(find "$ROOT/.github/ci/tests" "$ROOT/.github/hooks/tests" "$ROOT/scripts/tests" -name '*.test.sh' -type f \
  -exec grep -lE "$SCRATCH_ASSIGN" {} + | sort)
((${#found[@]} > 0)) || problems+=("it found no suite that makes a scratch directory")
for suite in ${found[@]+"${found[@]}"}; do
  [[ " ${SUITES[*]} " == *" $suite "* || " ${EXEMPT[*]-} " == *" $suite "* ]] \
    || problems+=("$suite makes a scratch directory but isn't in SUITES or EXEMPT")
done
for suite in ${EXEMPT[@]+"${EXEMPT[@]}"}; do
  [[ " ${found[*]-} " == *" $suite "* ]] || problems+=("EXEMPT lists $suite, which makes no top-level scratch directory")
  [[ " ${SUITES[*]} " != *" $suite "* ]] || problems+=("$suite is in both SUITES and EXEMPT")
done
report "every suite that makes a top-level scratch directory is in SUITES or EXEMPT" ${problems[@]+"${problems[@]}"}

echo
echo "scratch dirs: $PASSED passed, $FAILED failed"
# The case above fails when SUITES is empty, and a run that passed nothing fails too.
[[ $FAILED -eq 0 && $PASSED -gt 0 ]]
