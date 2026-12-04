#!/usr/bin/env bash
# The tracked hooks keep Squad's sync hook dead (#316; design revision 3, §3.3, layers 1 to 3).
#
# Squad's installer (squad upgrade, init --state-backend, install-hooks) writes six hooks, each a block after a marker
# line that runs squad sync, into core.hooksPath. Here that is .github/hooks, where every one of the six names is
# tracked, so the installer appends to our file instead, and our file's last line is a top-level exit: what it appends
# never runs. pre-commit and pre-push also refuse while the marker is anywhere git could run it from; the three post-*
# hooks and post-checkout warn. scripts/lib/squad-hooks-guard.sh has that check, with its own suite.
#
# These pins hold the tree to that:
#   - each of the six is tracked, executable, parses, and its last non-blank line is `exit` at the start of a line
#   - no tracked file under .github/hooks holds the marker, and no tracked file holds it at the start of a line (A1:
#     Squad's force strip anchors there, and a match would cut our own code)
# and each hook, copied into a scratch repository with the installer's block appended, never runs that block: the
# pre-hooks refuse, the post-hooks warn and exit 0. A post-hook copied without the library beside it warns and exits 0.
# Usage: bash .github/ci/tests/squad-hooks.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
HOOKS=(pre-commit pre-push post-checkout post-commit post-merge post-rewrite)
PRE_HOOKS=(pre-commit pre-push)
POST_HOOKS=(post-checkout post-commit post-merge post-rewrite)
# Two parts, as the guard builds it (A1).
MARK='# --- squad-'"sync-hook ---"

PASSED=0
FAILED=0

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

pass() {
  PASSED=$((PASSED + 1))
  echo "ok   - $1"
}

fail() {
  FAILED=$((FAILED + 1))
  echo "FAIL - $1"
  shift
  local line
  for line in "$@"; do echo "       | $line"; done
}

# check <label> <command...>: passes when the command succeeds.
check() {
  local label="$1"
  shift
  if "$@"; then pass "$label"; else fail "$label"; fi
}

# --- layers 1 and 3: the tracked files ---

cd "$ROOT" || exit 1

for h in "${HOOKS[@]}"; do
  f=".github/hooks/$h"
  check "$f is tracked" git ls-files --error-unmatch -- "$f" > /dev/null 2>&1
  check "$f is executable in the index" test "$(git ls-files -s -- "$f" | cut -c1-6)" = 100755
  check "$f parses" bash -n "$f"
  last="$(grep -v '^[[:space:]]*$' "$f" | tail -n 1)"
  if [[ $last =~ ^exit($|[[:space:]]) ]]; then
    pass "$f ends in a top-level exit, so what an installer appends never runs"
  else
    fail "$f ends in a top-level exit, so what an installer appends never runs" "last line: $last"
  fi
done

hits="$(git grep -l -F -e "$MARK" -- .github/hooks)"
rc=$?
if [[ $rc -eq 1 ]]; then
  pass "no tracked file under .github/hooks holds the Squad marker"
else
  fail "no tracked file under .github/hooks holds the Squad marker" "git grep exit $rc: $hits"
fi
hits="$(git grep -l -e '^# --- squad-sync-hook ---')"
rc=$?
if [[ $rc -eq 1 ]]; then
  pass "no tracked file holds the Squad marker at the start of a line (A1)"
else
  fail "no tracked file holds the Squad marker at the start of a line (A1)" "git grep exit $rc: $hits"
fi

# --- layer 2: each hook, with the installer's block appended, in a scratch repository ---

export HOME="$WORK" GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_NOSYSTEM=1 GIT_CEILING_DIRECTORIES="$WORK"
unset GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_PREFIX GIT_COMMON_DIR

# scratch <name> <hook | all> [no-lib]: a repository with one commit, core.hooksPath .github/hooks, the six hooks
# copied in, the installer's block (it prints SQUAD-RAN and exits 3) appended to <hook> only, or to each with all, and
# the guard library beside them unless no-lib is given.
scratch() {
  local dir="$WORK/$1" h
  git init --quiet -b main "$dir"
  git -C "$dir" -c user.name=t -c user.email=t@example.com -c core.hooksPath=/dev/null commit --quiet --allow-empty -m init
  git -C "$dir" config core.hooksPath .github/hooks
  mkdir -p "$dir/.github/hooks" "$dir/scripts/lib"
  for h in "${HOOKS[@]}"; do
    cp "$ROOT/.github/hooks/$h" "$dir/.github/hooks/$h"
    [[ $2 != all && $2 != "$h" ]] || printf '\n%s\necho SQUAD-RAN\nexit 3\n' "$MARK" >> "$dir/.github/hooks/$h"
  done
  [[ ${3:-} == no-lib ]] || cp "$ROOT/scripts/lib/squad-hooks-guard.sh" "$dir/scripts/lib/"
  echo "$dir"
}

# run <dir> <hook>: runs the copied hook from <dir>, with nothing on stdin, and sets OUTPUT and STATUS.
run() {
  OUTPUT="$(cd "$1" && bash ".github/hooks/$2" < /dev/null 2>&1)"
  STATUS=$?
}

# Each hook in a repository where only it has the block: the refusal names that hook and no other, so a guard
# that named every hook, or none, fails here.
for h in "${PRE_HOOKS[@]}"; do
  run "$(scratch "appended-$h" "$h")" "$h"
  if [[ $STATUS -eq 1 && $OUTPUT == *"Squad sync hook found in "*": $h (remove it"* && $OUTPUT != *SQUAD-RAN* ]]; then
    pass "$h with the installer's block appended refuses, naming itself, and never runs the block"
  else
    fail "$h with the installer's block appended refuses, naming itself, and never runs the block" \
      "exit $STATUS" "output: $OUTPUT"
  fi
  # scripts/check-git-hooks.sh stays silent in a Claude Code cloud session and in GitHub Actions. That exemption is the
  # warning's alone (ADR 0019): the pre-hooks read neither variable, and refuse there as anywhere.
  OUTPUT="$(cd "$WORK/appended-$h" && CLAUDE_CODE_REMOTE=true GITHUB_ACTIONS=true bash ".github/hooks/$h" < /dev/null 2>&1)"
  STATUS=$?
  if [[ $STATUS -eq 1 && $OUTPUT == *"Squad sync hook found in "*": $h (remove it"* && $OUTPUT != *SQUAD-RAN* ]]; then
    pass "$h refuses the same with CLAUDE_CODE_REMOTE and GITHUB_ACTIONS set"
  else
    fail "$h refuses the same with CLAUDE_CODE_REMOTE and GITHUB_ACTIONS set" "exit $STATUS" "output: $OUTPUT"
  fi
done
for h in "${POST_HOOKS[@]}"; do
  run "$(scratch "appended-$h" "$h")" "$h"
  if [[ $STATUS -eq 0 && $OUTPUT == *"Squad sync hook found in "*": $h (remove it"* && $OUTPUT != *SQUAD-RAN* ]]; then
    pass "$h with the installer's block appended warns, exits 0, and never runs the block"
  else
    fail "$h with the installer's block appended warns, exits 0, and never runs the block" "exit $STATUS" "output: $OUTPUT"
  fi
done

no_lib="$(scratch no-lib all no-lib)"
for h in "${POST_HOOKS[@]}"; do
  run "$no_lib" "$h"
  if [[ $STATUS -eq 0 && $OUTPUT == *"can't check for a Squad sync hook"* && $OUTPUT != *SQUAD-RAN* ]]; then
    pass "$h without the guard library beside it warns and exits 0"
  else
    fail "$h without the guard library beside it warns and exits 0" "exit $STATUS" "output: $OUTPUT"
  fi
done

# A clean clone: the post-hooks say nothing about Squad. Copies without the appended block.
clean="$WORK/clean"
git init --quiet -b main "$clean"
git -C "$clean" -c user.name=t -c user.email=t@example.com -c core.hooksPath=/dev/null commit --quiet --allow-empty -m init
git -C "$clean" config core.hooksPath .github/hooks
mkdir -p "$clean/.github/hooks" "$clean/scripts/lib"
for h in "${HOOKS[@]}"; do cp "$ROOT/.github/hooks/$h" "$clean/.github/hooks/$h"; done
cp "$ROOT/scripts/lib/squad-hooks-guard.sh" "$clean/scripts/lib/"
for h in "${POST_HOOKS[@]}"; do
  run "$clean" "$h"
  if [[ $STATUS -eq 0 && $OUTPUT != *Squad* ]]; then
    pass "$h in a clean clone exits 0 and says nothing about Squad"
  else
    fail "$h in a clean clone exits 0 and says nothing about Squad" "exit $STATUS" "output: $OUTPUT"
  fi
done

# post-rewrite reads all of what git pipes to it: a hook that exits without reading leaves git writing to a closed
# pipe. Five megabytes, far past a pipe's buffer, and the writer must finish without SIGPIPE.
# shellcheck disable=SC2016 # the inner shell expands it
OUTPUT="$(cd "$clean" && bash -c 'head -c 5000000 /dev/zero | bash .github/hooks/post-rewrite; echo "codes ${PIPESTATUS[*]}"' 2>&1)"
if [[ $OUTPUT == "codes 0 0" ]]; then
  pass "post-rewrite reads a 5 MB payload to the end: the writer never sees a closed pipe"
else
  fail "post-rewrite reads a 5 MB payload to the end: the writer never sees a closed pipe" "output: $OUTPUT"
fi

# post-checkout keeps all six executable, as it does core.hooksPath.
chmod -x "$clean"/.github/hooks/*
run "$clean" post-checkout
missing=()
for h in "${HOOKS[@]}"; do [[ -x "$clean/.github/hooks/$h" ]] || missing+=("$h"); done
if [[ ${#missing[@]} -eq 0 ]]; then
  pass "post-checkout makes all six hooks executable again"
else
  fail "post-checkout makes all six hooks executable again" "still not executable: ${missing[*]}"
fi

echo
echo "$PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
