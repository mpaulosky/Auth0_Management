#!/usr/bin/env bash
# Claude Code's SessionStart hook (.claude/settings.json): warns when this
# clone's core.hooksPath isn't .github/hooks, because then git never runs
# .github/hooks/pre-push and a push skips the gate without a word.
#
#   scripts/check-git-hooks.sh
#
# Checks the repository the session starts in. Prints nothing when the hooks
# are on. The warning is JSON: systemMessage shows it to the person, and
# additionalContext tells the agent. Always exits 0, so it never stops a
# session: outside a git repository, or without git, it prints nothing. It also
# stays silent where git can't write its config and no config.lock is there (a
# read-only sandbox; a lock held or left behind counts as writable, and warns), and in
# Claude Code cloud sessions and GitHub Actions runs, where hooks are meant to be off.
# Uses only bash builtins and git, so a missing tool can't make it fail.
set -uo pipefail

# Claude Code cloud sessions (CLAUDE_CODE_REMOTE=true) push claude/... branches,
# which the branch check rejects once the hooks are on, and CI runs of Claude
# Code gate in their own job. Turning the hooks on is wrong in both.
# CLAUDE_CODE_REMOTE and GITHUB_ACTIONS are trusted: whoever starts the session
# sets them, so the exemption only spares that person a warning they asked not
# to see. It is no boundary against them, and the pre-push gate doesn't read them.
[[ "${CLAUDE_CODE_REMOTE:-}" == true || -n "${GITHUB_ACTIONS:-}" ]] && exit 0

command -v git > /dev/null 2>&1 || exit 0
[[ "$(git rev-parse --is-inside-work-tree 2> /dev/null)" == true ]] || exit 0

# Git runs the hooks in the directory --git-path resolves, which takes
# core.hooksPath into account in any spelling (trailing slash, ./, absolute,
# relative to a linked worktree), so compare directories, not the setting's text.
# An empty core.hooksPath makes this fail; git runs no hooks then, so warn.
hooks="$(git rev-parse --path-format=absolute --git-path hooks 2> /dev/null)" || hooks=
top="$(git rev-parse --show-toplevel 2> /dev/null)" || exit 0
have=
[[ -n "$hooks" ]] && have="$(cd "$hooks" 2> /dev/null && pwd -P)"
want="$(cd "$top/.github/hooks" 2> /dev/null && pwd -P)"
if [[ -n "$want" && "$have" == "$want" ]]; then
  exit 0
fi

# A sandbox may mount .git/config read-only and push with hooks off on
# purpose. Telling an agent there to turn them on is wrong and can't work, and
# neither can a person who can't write the config. Ask git itself whether it can
# write the setting: it writes config.lock and renames it over config, so the
# config file's mode says nothing about it. The probe key is removed again.
#
# The write also fails while another process holds config.lock: a git command, or this probe in a session started at
# the same moment. The config is writable then, so the warning must stay: a lock that is there after a failed write
# counts as writable. A write that failed with no lock there is tried again, in case the lock was dropped in between;
# three failures with no lock in sight is a config git can't write. A lock left behind in a read-only sandbox reads as
# writable too, and warns where nothing can be done about it, which costs a line and hides nothing.
lock="$(git rev-parse --path-format=absolute --git-path config 2> /dev/null).lock"
wrote=
for _ in 1 2 3; do
  if git config --local checkGitHooks.probe 1 > /dev/null 2>&1; then
    wrote=key
    break
  fi
  if [[ -e "$lock" ]]; then
    wrote=locked
    break
  fi
done
[[ -n "$wrote" ]] || exit 0
# The removal can meet the same lock, so it is tried as often. Whether the key is still there is read back from the
# config, not taken from what --unset returned: a session started at the same moment writes and removes the same key,
# and then --unset exits 5 here over a key that is already gone. --get exits 1 for a key that isn't set; anything else
# keeps the note: 0 is the key, read, and the note says the check left it; another status is a config that can't be
# read just now, and the note says the check may have left it.
left=
if [[ "$wrote" == key ]]; then
  for _ in 1 2 3; do
    git config --local --unset checkGitHooks.probe > /dev/null 2>&1
    git config --local --get checkGitHooks.probe > /dev/null 2>&1
    left=$?
    [[ $left -eq 1 ]] && break
  done
  case $left in
    1) left= ;;
    0) left=" The check left a probe key in .git/config; remove it with: git config --local --unset checkGitHooks.probe" ;;
    *) left=" The check may have left a probe key in .git/config; remove it with: git config --local --unset checkGitHooks.probe" ;;
  esac
fi

# Kept free of double quotes and backslashes, so it goes into the JSON as is.
message="Git hooks are off in this clone: core.hooksPath isn't .github/hooks, so the pre-push gate won't run on a push. Turn them on with: git config core.hooksPath .github/hooks${left}"

printf '{"systemMessage": "⚠️ %s", "hookSpecificOutput": {"hookEventName": "SessionStart", "additionalContext": "%s"}}\n' \
  "$message" "$message"
exit 0
