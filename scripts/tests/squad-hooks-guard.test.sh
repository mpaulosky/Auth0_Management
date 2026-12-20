#!/usr/bin/env bash
# Tests for the check that no Squad hook can run (#316, design revision 3 §3.2): hooks_problem and squad_hook_markers in
# scripts/lib/squad-hooks-guard.sh, and hooksProblem, their Node port in scripts/squad-state-cutover.mjs. Both ports run
# the same cases, so they can't drift apart.
#
# The mutants each case is there to kill are named beside it (N1-*, S3-*). A mutant is the function with one line
# changed; the suite has to fail on it.
# Usage: scripts/tests/squad-hooks-guard.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
LIB="$ROOT/scripts/lib/squad-hooks-guard.sh"
CUTOVER="$ROOT/scripts/squad-state-cutover.mjs"
BASH_BIN="$(command -v bash)"

command -v node > /dev/null 2>&1 || {
  echo "squad-hooks-guard.test.sh needs node" >&2
  exit 1
}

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
trap 'chmod -R u+rwx "$WORK" 2> /dev/null; rm -rf "$WORK"' EXIT

# Keep the developer's git config out of every git call here.
export HOME="$WORK" GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_NOSYSTEM=1 GIT_CEILING_DIRECTORIES="$WORK"
unset GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_COMMON_DIR

# The marker, built from two parts as the library builds it (A1): no tracked file may hold it at the start of a line.
MARK='# --- squad-'"sync-hook ---"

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

# new_repo <name> [hooksPath]: a repository with one commit and a .github/hooks directory, with core.hooksPath set to
# .github/hooks unless a second argument gives another value ("" leaves it unset).
new_repo() {
  local dir="$WORK/$1"
  mkdir -p "$dir/.github/hooks"
  git init --quiet -b main "$dir"
  git -C "$dir" -c user.name=t -c user.email=t@example.com commit --quiet --allow-empty -m init
  if [[ $# -lt 2 ]]; then
    git -C "$dir" config core.hooksPath .github/hooks
  elif [[ -n "$2" ]]; then
    git -C "$dir" config core.hooksPath "$2"
  fi
  echo "$dir"
}

# installer_hook <file>: what Squad's installer writes, reduced to what matters here: a shell hook holding the marker.
installer_hook() {
  printf '#!/bin/sh\n%s\nsquad sync\n' "$MARK" > "$1"
  chmod +x "$1"
}

# run_port <port> <fn> <dir> [PATH]: runs one port's check from <dir>. Sets OUTPUT and STATUS.
#   bash: sources the library and calls <fn> (hooks_problem or squad_hook_markers).
#   node: imports the cutover and calls hooksProblem; it has no markers-only form, so <fn> must be hooks_problem.
run_port() {
  local port="$1" fn="$2" dir="$3" path="${4:-$PATH}"
  case "$port" in
    bash)
      # shellcheck disable=SC2016 # the inner shell expands them
      OUTPUT="$(cd "$dir" && PATH="$path" LIB="$LIB" FN="$fn" "$BASH_BIN" -c 'source "$LIB" && "$FN"' 2>&1)"
      STATUS=$?
      ;;
    node)
      # The path goes in through the environment: the cutover runs its main only when it is node's script argument.
      # shellcheck disable=SC2016 # the JavaScript is meant literally
      OUTPUT="$(cd "$dir" && PATH="$path" CUTOVER="$CUTOVER" node --input-type=module -e '
        const { hooksProblem } = await import(process.env.CUTOVER);
        const lines = hooksProblem(process.cwd());
        for (const l of lines) console.log(l);
        process.exit(lines.length ? 1 : 0);
      ' 2>&1)"
      STATUS=$?
      ;;
  esac
}

# expect <port> <label> <dir> clean|problem [text...]: problem means exit 1 and every text in the output.
expect() {
  local port="$1" label="$2" dir="$3" want="$4"
  shift 4
  run_port "$port" hooks_problem "$dir"
  check_result "$port" "$label" "$want" "$@"
}

check_result() {
  local port="$1" label="$2" want="$3" problems=() t
  shift 3
  if [[ $want == clean ]]; then
    [[ $STATUS -eq 0 ]] || problems+=("exit $STATUS, want 0")
    [[ -z $OUTPUT ]] || problems+=("want no output")
  else
    [[ $STATUS -eq 1 ]] || problems+=("exit $STATUS, want 1")
    for t in "$@"; do
      [[ $OUTPUT == *"$t"* ]] || problems+=("output lacks: $t")
    done
  fi
  if [[ ${#problems[@]} -eq 0 ]]; then
    pass "$port: $label"
  else
    fail "$port: $label" "${problems[@]}" "output: $OUTPUT"
  fi
}

# count <text>: how many lines of OUTPUT hold <text>.
count() { grep -cF -- "$1" <<< "$OUTPUT"; }

# --- fixtures, made once and shared by both ports (each case only reads them) ---

clean="$(new_repo clean)"
dotslash="$(new_repo dotslash ./.github/hooks/)"
absolute="$(new_repo absolute)"
git -C "$absolute" config core.hooksPath "$absolute/.github/hooks"
unset_repo="$(new_repo unset "")"

# N1-no-common: hooks in <common-dir>/hooks are dormant while core.hooksPath is set, and live the moment it's unset.
common_marker="$(new_repo common-marker)"
installer_hook "$common_marker/.git/hooks/pre-push"

tracked_marker="$(new_repo tracked-marker)"
installer_hook "$tracked_marker/.github/hooks/post-commit"

# N1-first-only: a fresh clone after the installer ran: the mismatch and the marker are both reported.
fresh="$(new_repo fresh "")"
for h in pre-commit pre-push post-checkout post-commit post-merge post-rewrite; do installer_hook "$fresh/.git/hooks/$h"; done

# A linked worktree: --git-path hooks and --git-common-dir resolve to the main repository's directories.
wt_main="$(new_repo wt-main)"
installer_hook "$wt_main/.git/hooks/post-merge"
git -C "$wt_main" worktree add --quiet -b linked "$WORK/wt-linked"
mkdir -p "$WORK/wt-linked/.github/hooks"

# S3-no-follow: a hook that is a symlink is run through the link, so the check reads the target, not the link text.
symlinked="$(new_repo symlinked)"
mkdir -p "$WORK/elsewhere/dir"
installer_hook "$WORK/elsewhere/pre-push"
installer_hook "$WORK/elsewhere/dir/50-sync.sh"
ln -s "$WORK/elsewhere/pre-push" "$symlinked/.github/hooks/pre-push"
symlinked_dir="$(new_repo symlinked-dir)"
ln -s "$WORK/elsewhere/dir" "$symlinked_dir/.github/hooks/pre-push.d"

# A marker in a step under pre-push.d: pre-push runs those.
nested="$(new_repo nested)"
mkdir -p "$nested/.github/hooks/pre-push.d"
installer_hook "$nested/.github/hooks/pre-push.d/50-sync.sh"

# The marker between NUL bytes: the check reads binary files as text.
binary="$(new_repo binary)"
printf '\0\1%s\0' "$MARK" > "$binary/.github/hooks/post-rewrite"

# The marker between bytes that are no UTF-8 (FF FE before, C0 after): the check reads bytes, whatever the locale.
not_utf8="$(new_repo not-utf8)"
printf '#!/bin/sh\n\377\376%s\300\nsquad sync\n' "$MARK" > "$not_utf8/.github/hooks/post-merge"

# A git older than 2.31: rev-parse has no --path-format there, and exits 129.
mkdir -p "$WORK/old-git-bin"
cat > "$WORK/old-git-bin/git" << EOF
#!$BASH_BIN
case " \$* " in *" --path-format="*)
  echo "usage: git rev-parse [<options>] -- [<args>...]" >&2
  exit 129
  ;;
esac
exec "$(command -v git)" "\$@"
EOF
chmod +x "$WORK/old-git-bin/git"
# A git that resolves the hooks directory and fails only --git-common-dir, so the second of the two messages is
# reached (R34): the stub above stops every run at the first.
mkdir -p "$WORK/no-common-dir-bin"
cat > "$WORK/no-common-dir-bin/git" << EOF
#!$BASH_BIN
case " \$* " in *" --git-common-dir "*)
  echo "usage: git rev-parse [<options>] -- [<args>...]" >&2
  exit 129
  ;;
esac
exec "$(command -v git)" "\$@"
EOF
chmod +x "$WORK/no-common-dir-bin/git"

# Near misses: the marker's words without the marker.
near="$(new_repo near)"
printf '#!/bin/sh\n# squad-sync-hook is not here\n' > "$near/.github/hooks/pre-push"

missing="$(new_repo missing)"
rmdir "$missing/.github/hooks"
mkdir -p "$WORK/not-a-repo"

dangling="$(new_repo dangling)"
ln -s "$WORK/no-such-file" "$dangling/.github/hooks/post-merge"

# Neither a file nor a directory: reading it could block, so it's a problem, not a skip.
fifo="$(new_repo fifo)"
mkfifo "$fifo/.github/hooks/post-commit"

# A link loop: followed until the depth cap, then a problem.
loop="$(new_repo loop)"
mkdir -p "$loop/.github/hooks/d"
ln -s .. "$loop/.github/hooks/d/up"

# The depth cap: a file under 8 nested directories is read, one under 9 is beyond the cap and unread.
deep_repo() {
  local dir d i
  dir="$(new_repo "deep-$1")"
  d="$dir/.github/hooks"
  for ((i = 1; i <= $1; i++)); do d+="/d$i"; done
  mkdir -p "$d"
  installer_hook "$d/hook"
  echo "$dir"
}
deep7="$(deep_repo 7)"
deep8="$(deep_repo 8)"
deep9="$(deep_repo 9)"

# Names a careless glob or loop would miss or split: dotfiles, a leading dash, a space, a newline, a glob
# character. Each repository holds the marker in that one file only.
odd_names=(".hidden" "..dotdot" "-n" "a b" $'new\nline' "*")
odd_repos=()
for i in "${!odd_names[@]}"; do
  odd_repos+=("$(new_repo "odd-$i")")
  installer_hook "${odd_repos[i]}/.github/hooks/${odd_names[i]}"
done

# Two markers and an unreadable entry: every problem is reported, not the first.
several="$(new_repo several)"
installer_hook "$several/.github/hooks/pre-push"
installer_hook "$several/.github/hooks/post-merge"
ln -s "$WORK/no-such-file" "$several/.github/hooks/post-commit"

unreadable_file="$(new_repo unreadable-file)"
installer_hook "$unreadable_file/.github/hooks/pre-push"
chmod 000 "$unreadable_file/.github/hooks/pre-push"
unreadable_dir="$(new_repo unreadable-dir)"
mkdir -p "$unreadable_dir/.github/hooks/pre-push.d"
chmod 000 "$unreadable_dir/.github/hooks/pre-push.d"
can_lock=1
[[ -r "$unreadable_file/.github/hooks/pre-push" ]] && can_lock=0

# G3 (Q27 A's R4): a hooks directory that can't be listed (mode 311: entered, not read) holding a Squad hook. No name in
# it can be seen, so nothing in it is found, and it must read as a problem, never as clean. One repository locks
# <common-dir>/hooks, whose hook git runs the moment core.hooksPath is unset; the other locks the directory git runs.
unlistable_common="$(new_repo unlistable-common)"
installer_hook "$unlistable_common/.git/hooks/pre-commit"
chmod 311 "$unlistable_common/.git/hooks"
unlistable_used="$(new_repo unlistable-used)"
installer_hook "$unlistable_used/.github/hooks/pre-commit"
chmod 311 "$unlistable_used/.github/hooks"

# --- both ports ---

for port in bash node; do
  expect "$port" "hooksPath .github/hooks with no marker is clean" "$clean" clean
  expect "$port" "hooksPath ./.github/hooks/ is clean (the directory git runs, not the setting's text)" "$dotslash" clean
  expect "$port" "an absolute hooksPath to .github/hooks is clean" "$absolute" clean
  # N1-used-dir: the check compares the directory git runs hooks from.
  expect "$port" "hooksPath unset is a problem" "$unset_repo" problem "git runs hooks from" "core.hooksPath .github/hooks"
  expect "$port" "a marker in .git/hooks while hooksPath is set is a problem (N1-no-common)" "$common_marker" problem \
    "Squad sync hook found" "$common_marker/.git/hooks" "pre-push"
  expect "$port" "a marker in .github/hooks is a problem" "$tracked_marker" problem "Squad sync hook found" "post-commit"
  if [[ $port == bash ]]; then
    # A caller's SHELLOPTS=noglob reaches bash at startup; the walk's patterns would stay literal and skip every entry.
    # shellcheck disable=SC2016 # the inner shell expands them
    OUTPUT="$(cd "$tracked_marker" && LIB="$LIB" env SHELLOPTS=noglob "$BASH_BIN" -c 'source "$LIB" && hooks_problem' 2>&1)"
    STATUS=$?
    check_result "$port" "a marker in .github/hooks is a problem with SHELLOPTS=noglob" problem "Squad sync hook found"
  fi
  expect "$port" "a fresh clone after the installer reports the mismatch and the marker (N1-first-only)" "$fresh" problem \
    "git runs hooks from" "Squad sync hook found"
  # A5: with hooksPath unset, the directory git runs is <common-dir>/hooks; it's scanned once, not twice.
  if [[ $STATUS -eq 1 && $(count "Squad sync hook found") -eq 1 ]]; then
    pass "$port: the directory git runs is scanned once when it is <common-dir>/hooks (A5)"
  else
    fail "$port: the directory git runs is scanned once when it is <common-dir>/hooks (A5)" "output: $OUTPUT"
  fi
  expect "$port" "a marker in the main repository's .git/hooks is a problem from a linked worktree" "$WORK/wt-linked" \
    problem "Squad sync hook found" "$wt_main/.git/hooks"
  expect "$port" "a symlinked hook whose target holds the marker is a problem (S3)" "$symlinked" problem \
    "Squad sync hook found" "pre-push"
  expect "$port" "a symlinked directory whose files hold the marker is a problem (S3)" "$symlinked_dir" problem \
    "Squad sync hook found" "50-sync.sh"
  expect "$port" "a marker in a pre-push.d step is a problem" "$nested" problem "Squad sync hook found" "50-sync.sh"
  expect "$port" "a marker between NUL bytes is a problem" "$binary" problem "Squad sync hook found" "post-rewrite"
  for lc in C.UTF-8 C; do
    LC_ALL=$lc expect "$port" "a marker between bytes that are no UTF-8 is a problem under LC_ALL=$lc" "$not_utf8" problem \
      "Squad sync hook found" "post-merge"
  done
  # scripts/check-git-hooks.sh stays silent in a Claude Code cloud session and in GitHub Actions. That exemption is the
  # warning's alone (ADR 0019): the guard reads neither variable.
  CLAUDE_CODE_REMOTE=true GITHUB_ACTIONS=true expect "$port" \
    "a marker is a problem with CLAUDE_CODE_REMOTE and GITHUB_ACTIONS set" "$tracked_marker" problem "Squad sync hook found"
  CLAUDE_CODE_REMOTE=true GITHUB_ACTIONS=true expect "$port" \
    "hooksPath unset is a problem with CLAUDE_CODE_REMOTE and GITHUB_ACTIONS set" "$unset_repo" problem "git runs hooks from"
  # The cause is named: on such a git every commit and push is refused, and "can't resolve" alone doesn't say why.
  run_port "$port" hooks_problem "$common_marker" "$WORK/old-git-bin:$PATH"
  check_result "$port" "a git without rev-parse --path-format is a problem that names the git it needs" problem \
    "git can't resolve the hooks directory it runs" "git 2.31 or later" "--path-format=absolute"
  run_port "$port" hooks_problem "$common_marker" "$WORK/no-common-dir-bin:$PATH"
  check_result "$port" "a git that can't resolve the common git directory is a problem that names the git it needs" problem \
    "git can't resolve the common git directory (this takes git 2.31 or later: rev-parse --path-format=absolute)"
  expect "$port" "the marker's words without the marker are clean" "$near" clean
  expect "$port" "a missing .github/hooks is a problem" "$missing" problem ".github/hooks is missing"
  expect "$port" "outside a work tree is a problem" "$WORK/not-a-repo" problem "not in a git work tree"
  expect "$port" "a dangling symlink is a problem: the check can't read it" "$dangling" problem "couldn't" "post-merge"
  expect "$port" "a FIFO is a problem, read without blocking" "$fifo" problem "couldn't" "post-commit"
  expect "$port" "a link loop is a problem once the depth cap is reached" "$loop" problem "couldn't"
  expect "$port" "a marker under 7 directories is found" "$deep7" problem "Squad sync hook found" "d7/hook"
  expect "$port" "a marker under 8 directories, the cap, is found" "$deep8" problem "Squad sync hook found" \
    "d8/hook"
  expect "$port" "a directory under 9 is past the cap: unread, a problem" "$deep9" problem "couldn't" "d8/d9"
  if [[ $OUTPUT != *"Squad sync hook found"* ]]; then
    pass "$port: ... and nothing past the cap is read"
  else
    fail "$port: ... and nothing past the cap is read" "output: $OUTPUT"
  fi
  # The bash port reports line by line, so it names a file with a newline by the name's first line: still found.
  for i in "${!odd_names[@]}"; do
    expect "$port" "a marker in a file named $(printf '%q' "${odd_names[i]}") is found" "${odd_repos[i]}" problem \
      "Squad sync hook found" "${odd_names[i]%%$'\n'*}"
  done
  expect "$port" "two markers and an unreadable entry are all reported in one run" "$several" problem \
    "couldn't" "post-commit" "pre-push" "post-merge"
  if [[ $can_lock -eq 1 ]]; then
    expect "$port" "an unreadable hook is a problem" "$unreadable_file" problem "couldn't"
    expect "$port" "an unreadable directory under the hooks is a problem" "$unreadable_dir" problem "couldn't"
    expect "$port" "a <common-dir>/hooks that can't be listed is a problem, not clean (G3)" "$unlistable_common" problem \
      "couldn't read everything in $unlistable_common/.git/hooks (.)"
    expect "$port" "a hooks directory git runs that can't be listed is a problem, not clean (G3)" "$unlistable_used" problem \
      "couldn't read everything in $unlistable_used/.github/hooks (.)"
  else
    echo "skip - $port: running as a user who can read a mode-000 file, so the unreadable cases can't be set up"
  fi
done

# --- the bash port only ---

# Git missing is a problem: nothing in the function reads an error as clean. The scan itself needs no tool but bash, so
# there's no grep to fail: a read that fails is the unreadable cases above.
mkdir -p "$WORK/no-git-bin"
run_port bash hooks_problem "$clean" "$WORK/no-git-bin"
check_result bash "git missing is a problem" problem "not in a git work tree"
run_port bash squad_hook_markers "$common_marker" "$WORK/no-git-bin"
check_result bash "squad_hook_markers with git missing is a problem" problem "can't resolve"

# The scan runs on bash alone: with only git on PATH (no grep, tr or find), it still finds the marker.
mkdir -p "$WORK/git-only-bin"
ln -s "$(command -v git)" "$WORK/git-only-bin/git"
run_port bash hooks_problem "$symlinked" "$WORK/git-only-bin"
check_result bash "the scan needs nothing but bash and git" problem "Squad sync hook found" "pre-push"

# squad_hook_markers is the part the hooks call: the marker scan alone, since a hook git runs is already in the
# directory git runs, and a test harness can run it from a repository with no .github/hooks of its own.
run_port bash squad_hook_markers "$unset_repo"
check_result bash "squad_hook_markers ignores the hooks directory setting" clean
run_port bash squad_hook_markers "$missing"
check_result bash "squad_hook_markers ignores a missing .github/hooks" clean
run_port bash squad_hook_markers "$common_marker"
check_result bash "squad_hook_markers finds a marker in .git/hooks" problem "Squad sync hook found"
run_port bash squad_hook_markers "$WORK/wt-linked"
check_result bash "squad_hook_markers finds a marker in the main repository's hooks from a linked worktree" problem \
  "$wt_main/.git/hooks"

# The library is sourced, so it sets no shell options and leaves the caller's alone.
# shellcheck disable=SC2016 # the inner shell expands them
OUTPUT="$("$BASH_BIN" -c 'set -euo pipefail; before="$-"; source "$1"; [[ "$-" == "$before" ]] && echo same' _ "$LIB" 2>&1)"
if [[ $OUTPUT == same ]]; then
  pass "sourcing the library leaves the caller's shell options alone"
else
  fail "sourcing the library leaves the caller's shell options alone" "output: $OUTPUT"
fi

echo
echo "$PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
