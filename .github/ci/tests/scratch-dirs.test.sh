#!/usr/bin/env bash
# A suite that makes its scratch directory at the top level must stop with a message when it can't, and remove nothing (#105).
# Each suite below runs from a folder of its own, holding a sentinel file, with TMPDIR under the suite's own file, which can't
# exist (even as root), so its mktemp -d fails. It must exit non-zero, print the message, and leave that folder in place.
# expose-dnx.test.sh came first: before #105 a failed mktemp -d there left WORK as the current folder (cd "" succeeds before
# bash 5.3), and its EXIT trap deleted it. The suites run under this script's own bash, which is CI's.
# Usage: bash .github/ci/tests/scratch-dirs.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
MESSAGE="::error::could not make a scratch directory"
SUITES=(
  .github/ci/tests/expose-dnx.test.sh
)

tmp="$(mktemp -d)" || {
  echo "$MESSAGE"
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
result() {
  if [[ "$2" == 0 ]]; then
    PASSED=$((PASSED + 1))
    echo "ok   - $1"
  else
    FAILED=$((FAILED + 1))
    echo "FAIL - $1"
  fi
}

for suite in "${SUITES[@]}"; do
  dir="$WORK/${suite//\//-}"
  mkdir -p "$dir" && : > "$dir/sentinel"
  out="$(cd "$dir" && TMPDIR="$ROOT/$suite/no-such-dir" "$BASH" "$ROOT/$suite" 2>&1)"
  status=$?
  problems=()
  [[ $status != 0 ]] || problems+=("it exited 0")
  [[ "$out" == *"$MESSAGE"* ]] || problems+=("it printed no \"$MESSAGE\"")
  [[ -e "$dir/sentinel" ]] || problems+=("it removed the folder it ran from")
  result "$suite, without a scratch directory, stops with a message and removes nothing" "${#problems[@]}"
  for problem in ${problems[@]+"${problems[@]}"}; do echo "     $problem"; done
done

echo
echo "scratch dirs: $PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
