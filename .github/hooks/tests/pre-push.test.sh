#!/usr/bin/env bash
# Tests for .github/hooks/pre-push: its guards and its step runner. The steps
# themselves (.github/hooks/pre-push.d/) are tested on their own.
#
# Each case runs the hook in a throwaway repo, with the refs git would pass on
# stdin. The repo holds a copy of scripts/check-branch-name.sh and fake steps in
# .github/hooks/pre-push.d/ that log each run to $STEP_LOG (outside the repo)
# and exit as STEP_EXIT says, so no build, test or network access is needed.
#
# The guards, which run before any step:
#   - first, a Squad sync hook in the hooks directory git runs or in .git/hooks refuses the push, and so does a
#     scripts/lib/squad-hooks-guard.sh the hook can't load (#316)
#   - a push that only deletes branches, or only pushes tags, runs no step
#   - deleting or pushing main, preview or dev is refused
#   - a pushed branch scripts/check-branch-name.sh rejects is refused
#   - a pushed branch whose commit isn't HEAD is refused
#   - an uncommitted or untracked change in the working tree is refused
#   - a branch behind origin/main is refused (after fetching main, when it can)
#   - run by hand (stdin a terminal, or empty), the hook checks HEAD's branch
#
# The runner contract:
#   - It runs each .github/hooks/pre-push.d/[0-9][0-9]-*.sh in name order with
#     `bash "$step"` (so a step needn't be executable) from the repo root, each
#     in its own process: a step's cd, exports or exit don't reach the next one,
#     and the hook's GIT_DIR and GIT_INDEX_FILE don't reach any step.
#   - Other files in pre-push.d (helper.sh, 5-x.sh, 100-x.sh, 40-x.txt,
#     40-x.sh.off) are ignored.
#   - Before each step it prints "▶ <name>", where <name> starts with the file
#     name's NN-word part (for example "▶ 10-first" or "▶ 10-first.sh").
#   - A step's exit 0 passes it. Exit 78 skips it: the step's own output (its
#     reason) is shown and the push goes on. Any other exit fails the push: the
#     hook stops there, runs no later step, exits non-zero and names the step
#     that failed (on a line besides its "▶" line).
#   - PREPUSH_OUT is a temp folder made once per run, the same for every step,
#     and removed when the hook ends, whether the steps passed or failed.
#   - PREPUSH_ONLY=NN,NN (only those steps) and PREPUSH_FAST=1 (passed to the
#     steps, which decide what fast means) are honoured on a run by hand, and a
#     real push with either one set is refused, naming it, before any step.
#   - A PREPUSH_ONLY that isn't two-digit numbers ("1,a") or that names a step
#     that doesn't exist is refused before any step.
#   - It fails closed: a pre-push.d with no NN-*.sh step, or no pre-push.d at
#     all, refuses the push (the steps are the checks; none means nothing was
#     checked).
#   - A step killed by a signal fails the push.
#   - A PREPUSH_OUT the caller set is replaced, not reused, and not deleted.
#   - PREPUSH_E2E is not a run-by-hand setting: a real push with PREPUSH_E2E=0
#     is allowed, and the steps get it.
#
# The case run by hand from a terminal needs script(1) (util-linux's or the
# BSD one macOS has) for its pseudo-terminal, and is skipped, saying so,
# without it.
# Usage: bash .github/hooks/tests/pre-push.test.sh
set -uo pipefail

HOOK="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/pre-push"
SCRIPTS="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)/scripts"
ZERO="0000000000000000000000000000000000000000"
SHA="1111111111111111111111111111111111111111"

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

REPO="$WORK/repo"
export STEP_LOG="$WORK/steps.log"

unset GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_PREFIX
# The caller may be running the hook by hand with these set; the cases set what they need.
unset PREPUSH_ONLY PREPUSH_FAST PREPUSH_OUT PREPUSH_E2E STEP_EXIT
export GIT_AUTHOR_NAME=test GIT_AUTHOR_EMAIL=test@example.com
export GIT_COMMITTER_NAME=test GIT_COMMITTER_EMAIL=test@example.com

git init -q -b main "$REPO"
mkdir -p "$REPO/scripts" "$REPO/.github/hooks/pre-push.d"
cp "$SCRIPTS/check-branch-name.sh" "$REPO/scripts/"

# The fake step. It logs
#   ran <name> pwd=<cwd> out=<PREPUSH_OUT> shared=<yes|no> fast=<PREPUSH_FAST> e2e=<PREPUSH_E2E> leak=<LEAK> gitdir=<GIT_DIR> index=<GIT_INDEX_FILE>
# where shared says whether an earlier step's file is in PREPUSH_OUT, then
# writes its own file there, cds away, exports LEAK, and exits with the code
# STEP_EXIT gives it ("20-second=1,30-third=78"), else 0; KILL or TERM there kills
# the step with that signal instead. Its output never
# contains its own name, so a line naming it is the hook's.
# shellcheck disable=SC2016 # the step's code, expanded when it runs
STEP='#!/usr/bin/env bash
name="$(basename "${BASH_SOURCE[0]}")"
name="${name%%.*}"
shared=no
if [[ -n "${PREPUSH_OUT:-}" && -d "$PREPUSH_OUT" ]]; then
  [[ -z "$(ls -A "$PREPUSH_OUT")" ]] || shared=yes
  echo shared > "$PREPUSH_OUT/from-$name"
fi
echo "ran $name pwd=$PWD out=${PREPUSH_OUT:-} shared=$shared fast=${PREPUSH_FAST:-} e2e=${PREPUSH_E2E:-} leak=${LEAK:-} gitdir=${GIT_DIR:-} index=${GIT_INDEX_FILE:-}" >> "$STEP_LOG"
code=0
IFS=, read -ra rules <<< "${STEP_EXIT:-}"
for rule in "${rules[@]}"; do
  [[ "${rule%%=*}" != "$name" ]] || code="${rule#*=}"
done
case "$code" in
  KILL | TERM)
    echo "step output: killed"
    kill -s "$code" $$
    ;;
  0) echo "step output: all good" ;;
  78) echo "step output: nothing to check here" ;;
  *) echo "step output: broken" ;;
esac
export LEAK=leaked
cd / || true
exit "$code"'
STEPS_DIR="$REPO/.github/hooks/pre-push.d"
# Written out of name order, so a hook that runs them as the directory lists them can't pass by chance.
for step in 30-third.sh 10-first.sh 20-second.sh helper.sh 5-short.sh 100-long.sh 40-text.txt 40-off.sh.off 4x-bad.sh; do
  printf '%s\n' "$STEP" > "$STEPS_DIR/$step"
  chmod +x "$STEPS_DIR/$step"
done
# Run with bash "$step", so a step that isn't executable still runs.
chmod -x "$STEPS_DIR/20-second.sh"
git -C "$REPO" add .
git -C "$REPO" commit -q -m init
git -C "$REPO" update-ref refs/remotes/origin/main main
# An annotated tag, so a tag pushed to a branch has a tag object to peel.
git -C "$REPO" tag -a v1.0.0 -m v1.0.0

PASSED=0
FAILED=0
OUTPUT=""
STATUS=0

# switch_to <branch>: check out the branch, creating it from origin/main if new.
# Existing branches keep their commits.
switch_to() {
  git -C "$REPO" switch -q "$1" 2> /dev/null || git -C "$REPO" switch -q -c "$1" origin/main
}

# run_hook <checked-out branch> <stdin>
# In <stdin>, @HEAD@ becomes the checked-out commit and @TAG@ the v1.0.0 tag
# object, so a case can push exactly what is checked out.
run_hook() {
  switch_to "$1"
  : > "$STEP_LOG"
  local stdin="${2//@HEAD@/$(git -C "$REPO" rev-parse HEAD)}"
  stdin="${stdin//@TAG@/$(git -C "$REPO" rev-parse v1.0.0)}"
  OUTPUT="$(cd "$REPO" && bash "$HOOK" <<< "$stdin" 2>&1)"
  STATUS=$?
}

# run_hook_without_stdin <checked-out branch>: a run by hand.
run_hook_without_stdin() {
  switch_to "$1"
  : > "$STEP_LOG"
  OUTPUT="$(cd "$REPO" && bash "$HOOK" < /dev/null 2>&1)"
  STATUS=$?
}

# push_stdin <branch>: the refs line for pushing the checked-out <branch>.
push_stdin() {
  echo "refs/heads/$1 @HEAD@ refs/heads/$1 $ZERO"
}

pass() {
  PASSED=$((PASSED + 1))
  echo "ok   - $1"
}

fail() {
  FAILED=$((FAILED + 1))
  echo "FAIL - $1: $2"
  while IFS= read -r line; do echo "       | $line"; done <<< "$OUTPUT"
}

# skip <name> <why>: a case this machine can't run, said as such (it counts as neither).
skip() {
  echo "skip - $1: $2"
}

# ran_steps: the names of the steps that ran, in order, space-separated.
ran_steps() {
  sed -n 's/^ran \([^ ]*\) .*/\1/p' "$STEP_LOG" | tr '\n' ' ' | sed 's/ $//'
}

# expect <name> <allowed|refused> <steps-ran|steps-skipped|any> [message]
# steps-ran means 10, 20 and 30 ran, in that order, and nothing else did.
expect() {
  local name="$1" verdict="$2" steps="$3" message="${4:-}"

  if [[ "$verdict" == "allowed" && $STATUS -ne 0 ]]; then
    fail "$name" "expected the push to be allowed, exit $STATUS"
    return
  fi
  if [[ "$verdict" == "refused" && $STATUS -eq 0 ]]; then
    fail "$name" "expected the push to be refused"
    return
  fi
  if [[ "$steps" == "steps-ran" && "$(ran_steps)" != "10-first 20-second 30-third" ]]; then
    fail "$name" "expected steps 10-first 20-second 30-third to run, ran: '$(ran_steps)'"
    return
  fi
  if [[ "$steps" == "steps-skipped" && -s "$STEP_LOG" ]]; then
    fail "$name" "expected no step to run, ran: '$(ran_steps)'"
    return
  fi
  if [[ -n "$message" ]] && ! grep -qF -- "$message" <<< "$OUTPUT"; then
    fail "$name" "expected output to contain '$message'"
    return
  fi
  pass "$name"
}

# check <name> <condition...>: a case that passes when the command succeeds.
check() {
  local name="$1"
  shift
  if "$@"; then pass "$name"; else fail "$name" "'$*' was false; steps ran: '$(ran_steps)'"; fi
}

# ── Guards: deleting and protected branches ────────────────────────────────
run_hook main "(delete) $ZERO refs/heads/feature/1-x $SHA"
expect "deleting a feature branch from main skips the checks" allowed steps-skipped

run_hook main "(delete) $ZERO refs/heads/main $SHA"
expect "deleting main is refused" refused steps-skipped "Deleting 'main' is not allowed."

run_hook feature/1-x "(delete) $ZERO refs/heads/preview $SHA"
expect "deleting preview is refused" refused steps-skipped "Deleting 'preview' is not allowed."

run_hook feature/1-x "(delete) $ZERO refs/heads/dev $SHA"
expect "deleting dev is refused" refused steps-skipped "Deleting 'dev' is not allowed."

run_hook main "refs/heads/main $SHA refs/heads/main $ZERO"
expect "pushing main is refused" refused steps-skipped "Direct pushes to 'main' are not allowed."

run_hook feature/1-x "refs/heads/feature/1-x $SHA refs/heads/preview $ZERO"
expect "pushing to preview is refused" refused steps-skipped "Direct pushes to 'preview' are not allowed."

run_hook feature/1-x "refs/heads/main $SHA refs/heads/dev $ZERO"
expect "pushing to dev from a feature branch is refused" refused steps-skipped "Direct pushes to 'dev' are not allowed."

run_hook feature/1-x "refs/tags/v1.0.0 $SHA refs/heads/main $ZERO"
expect "pushing a tag to main is refused" refused steps-skipped "Direct pushes to 'main' are not allowed."

# ── Guards: branch names ───────────────────────────────────────────────────
run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "pushing a feature branch runs the steps" allowed steps-ran

run_hook feature/1-x "HEAD $SHA refs/heads/bad-name $ZERO"
expect "pushing to a badly named branch is refused" refused steps-skipped "Branch name 'bad-name' does not match"

# The branch standard: feature/, fix/ and hotfix/ carry an issue number;
# chore/ doesn't. squad/ and sprint/ are retired.
for branch in fix/2-y hotfix/3-z chore/tidy-up; do
  run_hook "$branch" "$(push_stdin "$branch")"
  expect "pushing a $branch branch runs the steps" allowed steps-ran
done
for branch in feature/no-issue chore/1-numbered squad/4-old Feature/5-caps; do
  run_hook feature/1-x "HEAD $SHA refs/heads/$branch $ZERO"
  expect "pushing to $branch is refused" refused steps-skipped "Branch name '$branch' does not match"
done

run_hook feature/1-x "refs/tags/v1.0.0 $SHA refs/tags/v1.0.0 $ZERO
refs/heads/bad-name $SHA refs/heads/bad-name $ZERO"
expect "a mixed tag and badly named branch push is refused" refused steps-skipped "Branch name 'bad-name' does not match"

# ── Guards: tags ───────────────────────────────────────────────────────────
run_hook feature/1-x "refs/tags/v1.0.0 $SHA refs/tags/v1.0.0 $ZERO"
expect "a tag-only push skips the checks" allowed steps-skipped

run_hook main "(delete) $ZERO refs/tags/v1.0.0 $SHA"
expect "deleting a tag skips the checks" allowed steps-skipped

run_hook feature/1-x "refs/tags/v1.0.0 $SHA refs/tags/v1.0.0 $ZERO
$(push_stdin feature/1-x)"
expect "a mixed tag and branch push checks the branch" allowed steps-ran

run_hook feature/1-x "refs/tags/v1.0.0 @TAG@ refs/heads/feature/1-x $ZERO"
expect "pushing a tag of the checked-out commit to a feature branch runs the steps" allowed steps-ran

# ── Guards: the pushed commit is HEAD ──────────────────────────────────────
run_hook main "refs/heads/feature/1-x $SHA refs/heads/feature/1-x $ZERO"
expect "pushing a branch that isn't checked out is refused" refused steps-skipped "is not the checked-out commit"

# ── Guards: a clean tree ───────────────────────────────────────────────────
switch_to feature/1-x
echo 'uncommitted' > "$REPO/stray.cs"
run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "an untracked file refuses the push before the steps" refused steps-skipped "uncommitted or untracked changes"
rm "$REPO/stray.cs"

switch_to feature/1-x
echo '# edited' >> "$REPO/.github/hooks/pre-push.d/10-first.sh"
run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "an unstaged edit refuses the push before the steps" refused steps-skipped "uncommitted or untracked changes"
git -C "$REPO" checkout -q -- .github/hooks/pre-push.d/10-first.sh

switch_to feature/1-x
echo '# staged' >> "$REPO/.github/hooks/pre-push.d/10-first.sh"
git -C "$REPO" add .github/hooks/pre-push.d/10-first.sh
run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "a staged but uncommitted edit refuses the push before the steps" refused steps-skipped "uncommitted or untracked changes"
git -C "$REPO" reset -q --hard

# ── Guards: up to date with origin/main ────────────────────────────────────
# The harness repo has no origin remote, so the hook's fetch fails and it checks
# against the existing origin/main, as it does offline.
MAIN_BEFORE="$(git -C "$REPO" rev-parse origin/main)"
# advance_main: a new commit on origin/main, as if another PR had merged.
advance_main() {
  local tree commit
  tree="$(git -C "$REPO" rev-parse "origin/main^{tree}")"
  commit="$(git -C "$REPO" commit-tree -p origin/main -m "landed on main" "$tree")"
  git -C "$REPO" update-ref refs/remotes/origin/main "$commit"
}
switch_to feature/10-behind
advance_main
run_hook feature/10-behind "$(push_stdin feature/10-behind)"
expect "a branch behind origin/main is refused before the steps" refused steps-skipped "1 commit(s) behind origin/main"
expect "the refusal says how to bring main in" refused steps-skipped "git merge origin/main"
run_hook_without_stdin feature/10-behind
expect "a branch behind origin/main is refused when run by hand" refused steps-skipped "behind origin/main"
git -C "$REPO" merge -q --no-edit origin/main
run_hook feature/10-behind "$(push_stdin feature/10-behind)"
expect "a branch that merged origin/main runs the steps" allowed steps-ran
git -C "$REPO" update-ref refs/remotes/origin/main "$MAIN_BEFORE"
git -C "$REPO" switch -q feature/1-x

# Without an origin/main (a fork's first push, say) there is nothing to compare,
# so the check is skipped and the steps still run.
git -C "$REPO" update-ref -d refs/remotes/origin/main
run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "without an origin/main the check is skipped and the steps run" allowed steps-ran "No origin/main"
git -C "$REPO" update-ref refs/remotes/origin/main "$MAIN_BEFORE"

# The hook fetches main first, so it sees what merged since the last fetch. The
# origin is a local bare repo: nothing is downloaded.
git init -q --bare "$WORK/origin.git"
git -C "$REPO" push -q "$WORK/origin.git" "$MAIN_BEFORE:refs/heads/main"
git -C "$REPO" remote add origin "$WORK/origin.git"
switch_to feature/11-stale-fetch
advance_main
git -C "$REPO" push -q origin "origin/main:refs/heads/main"
git -C "$REPO" update-ref refs/remotes/origin/main "$MAIN_BEFORE"
run_hook feature/11-stale-fetch "$(push_stdin feature/11-stale-fetch)"
expect "a branch behind main is refused even before origin/main was fetched" refused steps-skipped "behind origin/main"
git -C "$REPO" remote remove origin
git -C "$REPO" update-ref refs/remotes/origin/main "$MAIN_BEFORE"
git -C "$REPO" switch -q feature/1-x

# ── Guards: run by hand ────────────────────────────────────────────────────
run_hook_without_stdin main
expect "without stdin, a main checkout is refused" refused steps-skipped "Direct pushes to 'main' are not allowed."

run_hook_without_stdin feature/1-x
expect "without stdin, a feature checkout runs the steps" allowed steps-ran

# Run by hand from a terminal, the hook reads no refs: stdin is the terminal, and reading it would wait for Ctrl-D. Run on a
# pseudo-terminal made by script(1), with a 30-second deadline kept by polling (macOS has no timeout(1)), after which script is
# killed and STATUS is 124, so a hook that waits fails the case instead of hanging the suite.
#   - util-linux's script takes the command as one string (-c), run by $SHELL, so SHELL is /bin/sh and the paths go in as
#     environment variables, never quoted into the string. The BSD script (macOS, FreeBSD) takes the command after the typescript
#     file. util-linux's answers --version; the BSD one doesn't have it. CI runs on Linux only, so no CI run uses a real BSD
#     script: on Linux the BSD branch runs against a stub (below) that takes the BSD form and hands it to util-linux's script, and
#     a run on macOS is the only one against the real thing.
#   - The hook's exit status is written to a file by the shell script runs, since the BSD script's own status isn't the command's
#     on every release.
#   - script's stdin is a FIFO held open for reading and writing (fd 9), so it never reaches end of file: util-linux's script would
#     pass that on to the terminal as Ctrl-D, which would end the very read this case is there to catch.
# run_hook_on_tty <checked-out branch>
run_hook_on_tty() {
  switch_to "$1"
  : > "$STEP_LOG"
  local fifo="$WORK/tty-in" pid waited=0
  # shellcheck disable=SC2016 # expanded by the shell script runs
  local run='bash "$PTY_HOOK"; echo $? > "$PTY_STATUS"'
  rm -f "$fifo" "$WORK/tty-status"
  mkfifo "$fifo"
  exec 9<> "$fifo"
  if script --version > /dev/null 2>&1; then
    (cd "$REPO" && PTY_HOOK="$HOOK" PTY_STATUS="$WORK/tty-status" SHELL=/bin/sh exec script -q -c "$run" /dev/null) <&9 > "$WORK/tty-out" 2>&1 &
  else
    (cd "$REPO" && PTY_HOOK="$HOOK" PTY_STATUS="$WORK/tty-status" exec script -q /dev/null /bin/sh -c "$run") <&9 > "$WORK/tty-out" 2>&1 &
  fi
  pid=$!
  while kill -0 "$pid" 2> /dev/null && ((waited < 300)); do
    sleep 0.1
    waited=$((waited + 1))
  done
  if kill -0 "$pid" 2> /dev/null; then
    kill -KILL "$pid" 2> /dev/null
    wait "$pid" 2> /dev/null
    STATUS=124
  else
    wait "$pid"
    # No status file: the hook never finished (script failed to start it, or it was killed), which no case counts as a pass.
    STATUS="$(cat "$WORK/tty-status" 2> /dev/null || echo 1)"
  fi
  exec 9>&-
  rm -f "$fifo"
  OUTPUT="$(cat "$WORK/tty-out")"
}
if ! command -v script &> /dev/null; then
  skip "run by hand from a terminal, the hook checks HEAD" "script(1) isn't installed"
else
  run_hook_on_tty main
  if [[ $STATUS -eq 124 ]]; then
    fail "run by hand from a terminal, the hook doesn't wait for stdin" "it was still waiting after 30 seconds"
  else
    expect "run by hand from a terminal on main, the hook checks HEAD and refuses" refused steps-skipped "Direct pushes to 'main' are not allowed."
  fi
  run_hook_on_tty feature/1-x
  if [[ $STATUS -eq 124 ]]; then
    fail "run by hand from a terminal, the hook doesn't wait for stdin" "it was still waiting after 30 seconds"
  else
    expect "run by hand from a terminal on a feature branch, the hook runs the steps" allowed steps-ran
  fi
fi
# Quote a word for sh in single quotes, each embedded ' written as '\''.
sh_quote() {
  printf "'%s'" "$(printf '%s' "$1" | sed "s/'/'\\\\''/g")"
}
# The BSD branch, run here by a stub script first on PATH: it fails --version, as the BSD one does, takes only the BSD form
# (script -q <file> <command...>), logs it, and runs the command through util-linux's script -c, each word quoted. So the branch's
# argument order, the paths it passes in the environment and its status file are all used, as they would be on macOS.
# The stub and its log sit under a directory with an apostrophe in its name, so the paths written into the stub are quoted
# as a TMPDIR like that would need (#195).
if ! script --version > /dev/null 2>&1; then
  skip "the BSD script(1) branch, run through a stub" "the stub needs util-linux's script, and this one is the BSD one"
else
  BSD_DIR="$WORK/owner's"
  BSD_BIN="$BSD_DIR/bsd-script"
  BSD_LOG="$BSD_DIR/bsd-script.log"
  mkdir -p "$BSD_BIN"
  {
    printf '#!/bin/sh\nreal=%s\nlog=%s\n' "$(sh_quote "$(command -v script)")" "$(sh_quote "$BSD_LOG")"
    cat << 'STUB'
[ "$1" = --version ] && exit 1
if [ "$1" != -q ] || [ $# -lt 3 ]; then
  echo "stub BSD script: want script -q <file> <command...>, got: $*" >&2
  exit 64
fi
file=$2
shift 2
echo "script -q $file $*" >> "$log"
cmd=
for word in "$@"; do
  cmd="$cmd '$(printf '%s' "$word" | sed "s/'/'\\\\''/g")'"
done
SHELL=/bin/sh exec "$real" -q -c "$cmd" "$file"
STUB
  } > "$BSD_BIN/script"
  chmod +x "$BSD_BIN/script"
  for branch in main feature/1-x; do
    : > "$BSD_LOG"
    PATH="$BSD_BIN:$PATH" run_hook_on_tty "$branch"
    if [[ "$(cat "$BSD_LOG")" != "script -q /dev/null /bin/sh -c "* ]]; then
      fail "the BSD script(1) branch runs the hook on $branch" "the stub wasn't run in the BSD form: '$(cat "$BSD_LOG")'"
    elif [[ $STATUS -eq 124 ]]; then
      fail "the BSD script(1) branch runs the hook on $branch" "it was still waiting after 30 seconds"
    elif [[ "$branch" == main ]]; then
      expect "through the BSD script(1) branch, a terminal run on main is refused" refused steps-skipped \
        "Direct pushes to 'main' are not allowed."
    else
      expect "through the BSD script(1) branch, a terminal run on a feature branch runs the steps" allowed steps-ran
    fi
  done
  rm -r "$BSD_DIR"
fi
switch_to feature/1-x

# ── Runner: order, discovery and isolation ─────────────────────────────────
run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "the runner runs the NN-*.sh steps in name order, and only those" allowed steps-ran
check "it runs a step that isn't executable (bash \"\$step\")" grep -q '^ran 20-second ' "$STEP_LOG"
check "it ignores helper.sh, 5-short.sh, 100-long.sh, 4x-bad.sh, 40-text.txt and 40-off.sh.off" \
  test "$(grep -cE '^ran (helper|5-short|100-long|4x-bad|40-text|40-off) ' "$STEP_LOG")" -eq 0
check "it prints ▶ before each step, in order" \
  test "$(grep -oE '▶ (10-first|20-second|30-third)' <<< "$OUTPUT" | tr '\n' ' ')" = "▶ 10-first ▶ 20-second ▶ 30-third "
check "the step's own output is shown" grep -qF 'step output: all good' <<< "$OUTPUT"
check "every step runs from the repo root, though the one before it cd'd away" \
  test "$(grep -c "^ran [^ ]* pwd=$REPO out=" "$STEP_LOG")" -eq 3
check "a step's export doesn't reach the next step (each runs in its own process)" \
  test "$(grep -c ' leak= ' "$STEP_LOG")" -eq 3

# git runs hooks with GIT_DIR set (and GIT_INDEX_FILE in a linked worktree).
# The steps must not inherit them, or a test that runs git in a temp folder
# reads this repo instead.
switch_to feature/1-x
: > "$STEP_LOG"
stdin="$(push_stdin feature/1-x)"
stdin="${stdin//@HEAD@/$(git -C "$REPO" rev-parse HEAD)}"
OUTPUT="$(cd "$REPO" && GIT_DIR="$REPO/.git" GIT_INDEX_FILE="$REPO/.git/index" bash "$HOOK" <<< "$stdin" 2>&1)"
STATUS=$?
expect "with the hook's GIT_DIR and GIT_INDEX_FILE set, a feature push runs the steps" allowed steps-ran
check "the steps don't inherit the hook's GIT_DIR or GIT_INDEX_FILE" \
  test "$(grep -c ' gitdir= index=$' "$STEP_LOG")" -eq 3

# ── Runner: PREPUSH_OUT ────────────────────────────────────────────────────
# out_dirs: the distinct PREPUSH_OUT values the steps saw, one per line.
out_dirs() {
  sed -n 's/^ran [^ ]* pwd=[^ ]* out=\([^ ]*\) .*/\1/p' "$STEP_LOG" | sort -u
}
run_hook feature/1-x "$(push_stdin feature/1-x)"
OUT_DIR="$(out_dirs)"
check "every step gets the same PREPUSH_OUT" test "$(out_dirs | grep -c .)" -eq 1 -a -n "$OUT_DIR"
check "PREPUSH_OUT is shared: a later step sees an earlier step's file" \
  grep -q '^ran 20-second .* shared=yes ' "$STEP_LOG"
check "PREPUSH_OUT starts empty: the first step sees no file" grep -q '^ran 10-first .* shared=no ' "$STEP_LOG"
check "PREPUSH_OUT is removed after a passing run" test -n "$OUT_DIR" -a ! -e "$OUT_DIR"

# ── Runner: failures and skips ─────────────────────────────────────────────
STEP_EXIT=20-second=1 run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "a step that exits 1 fails the push" refused any "step output: broken"
check "the hook stops at the failed step: the steps after it don't run" test "$(ran_steps)" = "10-first 20-second"
check "the hook names the failed step (besides its ▶ line)" \
  test "$(grep -v '▶' <<< "$OUTPUT" | grep -c '20-second')" -ge 1
OUT_DIR="$(out_dirs)"
check "PREPUSH_OUT is removed after a failed run" test -n "$OUT_DIR" -a ! -e "$OUT_DIR"

STEP_EXIT=10-first=2 run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "a step that exits 2 (not only 1) fails the push" refused any
check "a first step that fails stops the run there" test "$(ran_steps)" = "10-first"

STEP_EXIT=30-third=1 run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "a failing last step fails the push" refused any
check "the hook names the failed last step" test "$(grep -v '▶' <<< "$OUTPUT" | grep -c '30-third')" -ge 1

STEP_EXIT=20-second=78 run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "a step that exits 78 is skipped, and the push goes on" allowed steps-ran
check "a skipped step's reason is shown" grep -qF 'step output: nothing to check here' <<< "$OUTPUT"

STEP_EXIT=10-first=78,20-second=78,30-third=78 run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "a push whose steps are all skipped goes on" allowed steps-ran

STEP_EXIT=10-first=78,30-third=1 run_hook feature/1-x "$(push_stdin feature/1-x)"
expect "a skip doesn't hide a later failure" refused any
check "the hook names the failed step after a skip" test "$(grep -v '▶' <<< "$OUTPUT" | grep -c '30-third')" -ge 1

# ── Runner: PREPUSH_ONLY and PREPUSH_FAST ──────────────────────────────────
switch_to feature/1-x
: > "$STEP_LOG"
OUTPUT="$(cd "$REPO" && PREPUSH_ONLY=10,30 bash "$HOOK" < /dev/null 2>&1)"
STATUS=$?
expect "run by hand, PREPUSH_ONLY=10,30 is honoured" allowed any
check "PREPUSH_ONLY=10,30 runs only steps 10 and 30" test "$(ran_steps)" = "10-first 30-third"

: > "$STEP_LOG"
OUTPUT="$(cd "$REPO" && PREPUSH_ONLY=20 bash "$HOOK" < /dev/null 2>&1)"
STATUS=$?
check "PREPUSH_ONLY=20 runs only step 20" test "$STATUS" -eq 0 -a "$(ran_steps)" = "20-second"

: > "$STEP_LOG"
OUTPUT="$(cd "$REPO" && PREPUSH_FAST=1 bash "$HOOK" < /dev/null 2>&1)"
STATUS=$?
expect "run by hand, PREPUSH_FAST=1 is honoured" allowed steps-ran
check "PREPUSH_FAST=1 reaches the steps" test "$(grep -c ' fast=1 ' "$STEP_LOG")" -eq 3

stdin="$(push_stdin feature/1-x)"
stdin="${stdin//@HEAD@/$(git -C "$REPO" rev-parse HEAD)}"
: > "$STEP_LOG"
OUTPUT="$(cd "$REPO" && PREPUSH_ONLY=10 bash "$HOOK" <<< "$stdin" 2>&1)"
STATUS=$?
expect "a real push with PREPUSH_ONLY set is refused before any step" refused steps-skipped "PREPUSH_ONLY"

: > "$STEP_LOG"
OUTPUT="$(cd "$REPO" && PREPUSH_FAST=1 bash "$HOOK" <<< "$stdin" 2>&1)"
STATUS=$?
expect "a real push with PREPUSH_FAST set is refused before any step" refused steps-skipped "PREPUSH_FAST"

# ── Runner: PREPUSH_ONLY that runs nothing ─────────────────────────────────
for only in 1,a 10,a 1 10,,20; do
  : > "$STEP_LOG"
  OUTPUT="$(cd "$REPO" && PREPUSH_ONLY="$only" bash "$HOOK" < /dev/null 2>&1)"
  STATUS=$?
  expect "a malformed PREPUSH_ONLY=$only is refused before any step" refused steps-skipped "PREPUSH_ONLY"
done

: > "$STEP_LOG"
OUTPUT="$(cd "$REPO" && PREPUSH_ONLY=40 bash "$HOOK" < /dev/null 2>&1)"
STATUS=$?
expect "PREPUSH_ONLY=40, naming no step, is refused" refused steps-skipped "40"

: > "$STEP_LOG"
OUTPUT="$(cd "$REPO" && PREPUSH_ONLY=10,40 bash "$HOOK" < /dev/null 2>&1)"
STATUS=$?
expect "PREPUSH_ONLY=10,40, one of them naming no step, is refused before any step" refused steps-skipped "40"

# 5-short.sh and 100-long.sh aren't steps, so 05 doesn't name one.
: > "$STEP_LOG"
OUTPUT="$(cd "$REPO" && PREPUSH_ONLY=05 bash "$HOOK" < /dev/null 2>&1)"
STATUS=$?
expect "PREPUSH_ONLY=05 doesn't pick up 5-short.sh, and is refused" refused steps-skipped

# ── Runner: a step killed by a signal ──────────────────────────────────────
for sig in KILL TERM; do
  STEP_EXIT="20-second=$sig" run_hook feature/1-x "$(push_stdin feature/1-x)"
  expect "a step killed by SIG$sig fails the push" refused any "step output: killed"
  check "the run stops at the step killed by SIG$sig" test "$(ran_steps)" = "10-first 20-second"
  check "the hook names the step killed by SIG$sig" test "$(grep -v '▶' <<< "$OUTPUT" | grep -c '20-second')" -ge 1
done

# ── Runner: a caller's PREPUSH_OUT ─────────────────────────────────────────
CALLER_OUT="$WORK/caller-out"
mkdir -p "$CALLER_OUT"
echo keep > "$CALLER_OUT/caller-file"
switch_to feature/1-x
: > "$STEP_LOG"
OUTPUT="$(cd "$REPO" && PREPUSH_OUT="$CALLER_OUT" bash "$HOOK" < /dev/null 2>&1)"
STATUS=$?
expect "with PREPUSH_OUT set by the caller, the steps still run" allowed steps-ran
check "the steps get a PREPUSH_OUT of their own, not the caller's" \
  test "$(out_dirs | grep -c .)" -eq 1 -a "$(out_dirs)" != "$CALLER_OUT"
check "the steps' PREPUSH_OUT starts empty, though the caller's had a file" grep -q '^ran 10-first .* shared=no ' "$STEP_LOG"
check "the caller's PREPUSH_OUT isn't deleted" test -f "$CALLER_OUT/caller-file"
check "nothing is written to the caller's PREPUSH_OUT" test "$(ls -A "$CALLER_OUT")" = caller-file

stdin="$(push_stdin feature/1-x)"
stdin="${stdin//@HEAD@/$(git -C "$REPO" rev-parse HEAD)}"
: > "$STEP_LOG"
OUTPUT="$(cd "$REPO" && PREPUSH_OUT="$CALLER_OUT" bash "$HOOK" <<< "$stdin" 2>&1)"
STATUS=$?
expect "a real push with PREPUSH_OUT set runs the steps" allowed steps-ran
check "on a real push too, the steps don't get the caller's PREPUSH_OUT" test "$(out_dirs)" != "$CALLER_OUT"
check "on a real push too, the caller's PREPUSH_OUT isn't deleted" test "$(ls -A "$CALLER_OUT")" = caller-file

# ── Runner: PREPUSH_E2E is allowed on a real push ──────────────────────────
: > "$STEP_LOG"
OUTPUT="$(cd "$REPO" && PREPUSH_E2E=0 bash "$HOOK" <<< "$stdin" 2>&1)"
STATUS=$?
expect "a real push with PREPUSH_E2E=0 is allowed" allowed steps-ran
check "PREPUSH_E2E=0 reaches the steps" test "$(grep -c ' e2e=0 ' "$STEP_LOG")" -eq 3

# ── Runner: fail closed without steps ──────────────────────────────────────
# A branch whose pre-push.d holds only files that aren't steps, then one with no pre-push.d at all.
switch_to feature/20-no-steps
git -C "$REPO" rm -q .github/hooks/pre-push.d/10-first.sh .github/hooks/pre-push.d/20-second.sh .github/hooks/pre-push.d/30-third.sh
git -C "$REPO" commit -q -m "no steps"
run_hook feature/20-no-steps "$(push_stdin feature/20-no-steps)"
expect "a pre-push.d with no NN-*.sh step refuses the push" refused steps-skipped
run_hook_without_stdin feature/20-no-steps
expect "a pre-push.d with no NN-*.sh step is refused when run by hand too" refused steps-skipped

switch_to feature/21-no-dir
git -C "$REPO" rm -rq .github/hooks/pre-push.d
git -C "$REPO" commit -q -m "no pre-push.d"
run_hook feature/21-no-dir "$(push_stdin feature/21-no-dir)"
expect "no pre-push.d at all refuses the push" refused steps-skipped
git -C "$REPO" switch -q feature/1-x

# ── Guard: no Squad hook can run (#316) ────────────────────────────────────
# Squad's installer writes a hook that runs squad sync, after a marker line, into core.hooksPath or else .git/hooks.
# One in .git/hooks is dormant while core.hooksPath is .github/hooks and live the moment it's unset, so the push is
# refused before any other guard or step. The marker is built from two parts, as the guard builds it (A1).
SQUAD_MARK='# --- squad-'"sync-hook ---"
printf '#!/bin/sh\n%s\nsquad sync\n' "$SQUAD_MARK" > "$REPO/.git/hooks/post-commit"
run_hook feature/22-squad-hook "$(push_stdin feature/22-squad-hook)"
expect "a Squad sync hook in .git/hooks refuses the push before the steps" refused steps-skipped \
  "Squad sync hook found in $REPO/.git/hooks: post-commit"
run_hook_without_stdin feature/22-squad-hook
expect "a Squad sync hook in .git/hooks refuses a run by hand too" refused steps-skipped "Squad sync hook found"
run_hook main "$(push_stdin main)"
expect "the Squad sync hook refusal comes before the protected-branch guard" refused steps-skipped "Squad sync hook found"
rm "$REPO/.git/hooks/post-commit"
run_hook feature/22-squad-hook "$(push_stdin feature/22-squad-hook)"
expect "with the Squad sync hook gone, the push runs the steps" allowed steps-ran

# The hook loads the check from scripts/lib beside it; a copy that can't find it refuses rather than skip the check.
mkdir -p "$WORK/lone/.github/hooks"
cp "$HOOK" "$WORK/lone/.github/hooks/pre-push"
REAL_HOOK="$HOOK" HOOK="$WORK/lone/.github/hooks/pre-push"
run_hook feature/22-squad-hook "$(push_stdin feature/22-squad-hook)"
expect "a pre-push that can't load the Squad hook check refuses the push" refused steps-skipped \
  "can't check for a Squad sync hook"
HOOK="$REAL_HOOK"

echo
echo "$PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
