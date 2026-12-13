#!/usr/bin/env bash
# Tests for scripts/check-git-hooks.sh, the Claude Code SessionStart hook that
# warns when core.hooksPath isn't .github/hooks, and for its wiring: this repo's
# .claude/settings.json runs it at SessionStart (#302), and the wiring cases at the end hold the two together.
# Usage: scripts/tests/check-git-hooks.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
SCRIPT="$ROOT/scripts/check-git-hooks.sh"
BASH_BIN="$(command -v bash)"

# node is what lint-edited-file.sh, the other Claude Code hook, already needs,
# so the JSON checks use it rather than adding jq to the prerequisites.
command -v node > /dev/null 2>&1 || {
  echo "check-git-hooks.test.sh needs node" >&2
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
trap 'chmod -R u+w "$WORK" 2> /dev/null; rm -rf "$WORK"' EXIT

# Keep the developer's git config out of every git call here, the setup ones
# included: commit signing or a global core.hooksPath would break or pollute them.
export HOME="$WORK" GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_NOSYSTEM=1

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

# run_hook <dir> [PATH]: runs the script from <dir> with git's global and
# system config out of the way, no inherited repository variables and no
# CLAUDE_CODE_REMOTE or GITHUB_ACTIONS (CI sets the latter), plus the
# assignments in HOOK_ENV. Sets OUTPUT and STATUS.
HOOK_ENV=(HOOK_TEST=1)
run_hook() {
  local dir="$1" path="${2:-$PATH}"
  OUTPUT="$(cd "$dir" && env -u GIT_DIR -u GIT_WORK_TREE -u GIT_INDEX_FILE -u GIT_PREFIX \
    -u CLAUDE_CODE_REMOTE -u GITHUB_ACTIONS \
    HOME="$WORK" GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_NOSYSTEM=1 \
    GIT_CEILING_DIRECTORIES="$WORK" PATH="$path" "${HOOK_ENV[@]}" "$BASH_BIN" "$SCRIPT" 2>&1)"
  STATUS=$?
}

# new_repo <name> [hooksPath]: a fresh repository with a .github/hooks
# directory, with core.hooksPath set only when a value is given.
new_repo() {
  local dir="$WORK/$1"
  mkdir -p "$dir/.github/hooks"
  git init --quiet "$dir"
  if [[ $# -ge 2 ]]; then
    git -C "$dir" config core.hooksPath "$2"
  fi
  echo "$dir"
}

# has_warning_json <output>: true when the output is JSON with systemMessage
# and hookSpecificOutput.additionalContext.
has_warning_json() {
  node -e 'const d = JSON.parse(process.argv[1]); process.exit(d.systemMessage && d.hookSpecificOutput.additionalContext ? 0 : 1)' -- "$1" > /dev/null 2>&1
}

# expect_warning <label> <dir>: exit 0 and a warning that says the pre-push
# gate won't run and names the fix. Claude Code shows systemMessage to the
# person only when the output parses as JSON.
expect_warning() {
  run_hook "$2"
  local problems=()
  [[ $STATUS -eq 0 ]] || problems+=("exit $STATUS, want 0")
  has_warning_json "$OUTPUT" \
    || problems+=("output isn't JSON with systemMessage and hookSpecificOutput.additionalContext")
  [[ "$OUTPUT" == *"pre-push"* ]] || problems+=("output doesn't mention the pre-push gate")
  [[ "$OUTPUT" == *"won't run"* ]] || problems+=("output doesn't say the gate won't run")
  [[ "$OUTPUT" == *"git config core.hooksPath .github/hooks"* ]] || problems+=("output doesn't name the fix")
  if [[ ${#problems[@]} -eq 0 ]]; then
    pass "$1"
  else
    fail "$1" "${problems[@]}" "output: $OUTPUT"
  fi
}

# expect_silent <label> <dir> [PATH]: exit 0 and no output.
expect_silent() {
  run_hook "$2" "${3:-$PATH}"
  if [[ $STATUS -eq 0 && -z "$OUTPUT" ]]; then
    pass "$1"
  else
    fail "$1" "exit $STATUS and output: $OUTPUT" "want exit 0 and no output"
  fi
}

# --- the hook's behaviour ---

expect_warning "hooksPath unset warns" "$(new_repo unset)"
expect_warning "hooksPath empty warns" "$(new_repo empty "")"
expect_warning "hooksPath .githooks warns" "$(new_repo wrong-value .githooks)"
expect_warning "hooksPath .git/hooks warns" "$(new_repo default-dir .git/hooks)"
expect_silent "hooksPath .github/hooks prints nothing" "$(new_repo correct .github/hooks)"
expect_silent "hooksPath .github/hooks/ (trailing slash) prints nothing" "$(new_repo trailing-slash .github/hooks/)"
expect_silent "hooksPath ./.github/hooks prints nothing" "$(new_repo dot-slash ./.github/hooks)"
repo="$(new_repo absolute)"
git -C "$repo" config core.hooksPath "$repo/.github/hooks"
expect_silent "hooksPath as an absolute path to .github/hooks prints nothing" "$repo"

# The setting is shared by a repository's worktrees, and the session may
# start in a subdirectory.
repo="$(new_repo subdir)"
mkdir -p "$repo/src/deep"
expect_warning "hooksPath unset warns from a subdirectory" "$repo/src/deep"
git -C "$repo" config core.hooksPath .github/hooks
expect_silent "hooksPath .github/hooks prints nothing from a subdirectory" "$repo/src/deep"

# git writes config.lock and renames it over config, so a config file whose mode
# lacks write permission can still take the setting, and the warning stays.
repo="$(new_repo read-only-config-mode)"
chmod a-w "$repo/.git/config"
expect_warning "a .git/config without write permission still warns, since git can replace it" "$repo"
chmod u+w "$repo/.git/config"
if [[ -n "$(cd "$repo" && git config --local --get checkGitHooks.probe)" ]]; then
  fail "the writability probe leaves no key behind in .git/config"
else
  pass "the writability probe leaves no key behind in .git/config"
fi

# Where git can't write its config, as in a read-only sandbox, the warning
# can't be acted on, so the hook stays silent. A git directory without write
# permission is the same for git: it can't create config.lock.
repo="$(new_repo read-only-git-dir)"
chmod a-w "$repo/.git"
if [[ -w "$repo/.git" ]]; then
  echo "skip - running as a user who can write a read-only directory, so the read-only git directory case can't be set up"
else
  expect_silent "a git directory git can't write to prints nothing" "$repo"
fi
chmod u+w "$repo/.git"

# Another git process, or another session's probe, holds .git/config.lock: git can't write the setting right now, but
# the config is writable, so the warning stays. The hook runs at every SessionStart, and sessions start side by side.
repo="$(new_repo config-locked)"
: > "$repo/.git/config.lock"
expect_warning "a .git/config.lock held by another process still warns" "$repo"
if [[ -e "$repo/.git/config.lock" ]]; then
  pass "... and the other process's lock is left alone"
else
  fail "... and the other process's lock is left alone"
fi
rm -f "$repo/.git/config.lock"
if [[ -z "$(cd "$repo" && git config --local --get checkGitHooks.probe)" ]]; then
  pass "... and no probe key is left in .git/config"
else
  fail "... and no probe key is left in .git/config"
fi

# The probe key can't be removed (the lock was taken between the two writes): the warning still prints, and says the
# key was left and how to remove it. A git first on PATH fails only the --unset.
mkdir -p "$WORK/unset-fails"
# shellcheck disable=SC2016 # the stub's script is meant literally
printf '#!/usr/bin/env bash\n[[ " $* " == *" --unset "* ]] && exit 255\nexec %q "$@"\n' "$(command -v git)" \
  > "$WORK/unset-fails/git"
chmod +x "$WORK/unset-fails/git"
repo="$(new_repo unset-fails-repo)"
run_hook "$repo" "$WORK/unset-fails:$PATH"
if [[ $STATUS -eq 0 ]] && has_warning_json "$OUTPUT" && [[ "$OUTPUT" == *"won't run"* &&
  "$OUTPUT" == *"git config --local --unset checkGitHooks.probe"* ]]; then
  pass "a probe key that can't be removed is reported in the warning, with the command that removes it"
else
  fail "a probe key that can't be removed is reported in the warning, with the command that removes it" \
    "exit $STATUS" "output: $OUTPUT"
fi
run_hook "$repo"
if [[ $STATUS -eq 0 && "$OUTPUT" != *"--unset"* && -z "$(cd "$repo" && git config --local --get checkGitHooks.probe)" ]]; then
  pass "... and the next run, with a git that can remove it, removes it and doesn't report it"
else
  fail "... and the next run, with a git that can remove it, removes it and doesn't report it" "exit $STATUS" "output: $OUTPUT"
fi

# The lock was held for the first write and dropped before the script looked for it: the write failed with no lock in
# sight. The script tries again rather than take that for a config git can't write. A git first on PATH fails the first
# probe write only.
mkdir -p "$WORK/first-write-fails"
# shellcheck disable=SC2016 # the stub's script is meant literally
printf '#!/usr/bin/env bash\nif [[ " $* " == *" checkGitHooks.probe 1 "* && ! -e %q ]]; then\n  : > %q\n  exit 255\nfi\nexec %q "$@"\n' \
  "$WORK/first-write-fails/failed" "$WORK/first-write-fails/failed" "$(command -v git)" > "$WORK/first-write-fails/git"
chmod +x "$WORK/first-write-fails/git"
repo="$(new_repo first-write-fails-repo)"
run_hook "$repo" "$WORK/first-write-fails:$PATH"
if [[ $STATUS -eq 0 && -e "$WORK/first-write-fails/failed" ]] && has_warning_json "$OUTPUT" && [[ "$OUTPUT" == *"won't run"* ]]; then
  pass "a probe write that fails once with no lock in sight is tried again, and the warning stays"
else
  fail "a probe write that fails once with no lock in sight is tried again, and the warning stays" "exit $STATUS" "output: $OUTPUT"
fi

# failing_git <name> <text> <count>: a git in $WORK/<name> whose first <count> calls with <text> among their arguments
# exit 255 without reaching the real git; every other call goes to it. $WORK/<name>/calls counts the calls with <text>.
failing_git() {
  mkdir -p "$WORK/$1"
  # shellcheck disable=SC2016 # the stub's script is meant literally
  printf '#!/usr/bin/env bash\nif [[ " $* " == *%q* ]]; then\n  n="$(cat %q 2> /dev/null)"\n  n=$((${n:-0} + 1))\n  echo "$n" > %q\n  ((n <= %q)) && exit 255\nfi\nexec %q "$@"\n' \
    " $2 " "$WORK/$1/calls" "$WORK/$1/calls" "$3" "$(command -v git)" > "$WORK/$1/git"
  chmod +x "$WORK/$1/git"
}
probe_key() { (cd "$1" && git config --local --get checkGitHooks.probe); }

# The write is tried three times, no more and no fewer (R32). Two failures with no lock in sight and then a success is
# still a config git can write; three failures is one it can't, and the script doesn't go on to a fourth try, which
# this stub would let through.
failing_git write-fails-twice "checkGitHooks.probe 1" 2
repo="$(new_repo write-fails-twice-repo)"
run_hook "$repo" "$WORK/write-fails-twice:$PATH"
if [[ $STATUS -eq 0 ]] && has_warning_json "$OUTPUT" && [[ "$OUTPUT" == *"won't run"* && "$OUTPUT" != *"--unset"* ]]; then
  pass "a probe write that fails twice with no lock in sight and then goes through still warns"
else
  fail "a probe write that fails twice with no lock in sight and then goes through still warns" "exit $STATUS" "output: $OUTPUT"
fi
failing_git write-fails-thrice "checkGitHooks.probe 1" 3
repo="$(new_repo write-fails-thrice-repo)"
run_hook "$repo" "$WORK/write-fails-thrice:$PATH"
if [[ $STATUS -eq 0 && -z "$OUTPUT" && "$(cat "$WORK/write-fails-thrice/calls")" == 3 && -z "$(probe_key "$repo")" ]]; then
  pass "a probe write that fails three times with no lock in sight prints nothing, and isn't tried a fourth time"
else
  fail "a probe write that fails three times with no lock in sight prints nothing, and isn't tried a fourth time" \
    "exit $STATUS" "writes tried: $(cat "$WORK/write-fails-thrice/calls")" "output: $OUTPUT"
fi

# The removal is tried three times as well (R32). The stub's failed calls leave the key where it is.
for n in 1 2; do
  failing_git "unset-fails-$n" --unset "$n"
  repo="$(new_repo "unset-fails-$n-repo")"
  run_hook "$repo" "$WORK/unset-fails-$n:$PATH"
  if [[ $STATUS -eq 0 ]] && has_warning_json "$OUTPUT" && [[ "$OUTPUT" == *"won't run"* && "$OUTPUT" != *"--unset"* ]] \
    && [[ -z "$(probe_key "$repo")" ]]; then
    pass "a removal that fails $n time(s) and then goes through leaves no key and no note"
  else
    fail "a removal that fails $n time(s) and then goes through leaves no key and no note" "exit $STATUS" "output: $OUTPUT"
  fi
done
failing_git unset-fails-3 --unset 3
repo="$(new_repo unset-fails-3-repo)"
run_hook "$repo" "$WORK/unset-fails-3:$PATH"
if [[ $STATUS -eq 0 && "$OUTPUT" == *"git config --local --unset checkGitHooks.probe"* ]] \
  && [[ "$(cat "$WORK/unset-fails-3/calls")" == 3 && "$(probe_key "$repo")" == 1 ]]; then
  pass "a removal that fails three times isn't tried a fourth time: the key stays and the note says so"
else
  fail "a removal that fails three times isn't tried a fourth time: the key stays and the note says so" \
    "exit $STATUS" "removals tried: $(cat "$WORK/unset-fails-3/calls")" "output: $OUTPUT"
fi

# Two sessions start together and both write the key. The first one's removal takes it out; the second one's --unset
# then exits 5, because there is nothing to remove. The key is gone, so the note must not tell anyone to remove it
# (R31): the script reads the key back and doesn't go by --unset's status. This git removes the key and exits 5.
mkdir -p "$WORK/unset-says-5"
# shellcheck disable=SC2016 # the stub's script is meant literally
printf '#!/usr/bin/env bash\nif [[ " $* " == *" --unset "* ]]; then\n  %q "$@" > /dev/null 2>&1\n  exit 5\nfi\nexec %q "$@"\n' \
  "$(command -v git)" "$(command -v git)" > "$WORK/unset-says-5/git"
chmod +x "$WORK/unset-says-5/git"
repo="$(new_repo unset-says-5-repo)"
run_hook "$repo" "$WORK/unset-says-5:$PATH"
if [[ $STATUS -eq 0 ]] && has_warning_json "$OUTPUT" && [[ "$OUTPUT" == *"won't run"* && "$OUTPUT" != *"probe key"* ]]; then
  pass "a key that is gone after a removal that exited 5 isn't reported as left behind"
else
  fail "a key that is gone after a removal that exited 5 isn't reported as left behind" "exit $STATUS" "output: $OUTPUT"
fi
# The other way round: a removal that says it worked while the key is still there. The note goes by the key.
mkdir -p "$WORK/unset-lies"
# shellcheck disable=SC2016 # the stub's script is meant literally
printf '#!/usr/bin/env bash\n[[ " $* " == *" --unset "* ]] && exit 0\nexec %q "$@"\n' "$(command -v git)" > "$WORK/unset-lies/git"
chmod +x "$WORK/unset-lies/git"
repo="$(new_repo unset-lies-repo)"
run_hook "$repo" "$WORK/unset-lies:$PATH"
if [[ $STATUS -eq 0 && "$OUTPUT" == *"The check left a probe key"*"git config --local --unset checkGitHooks.probe"* ]] \
  && [[ "$OUTPUT" != *"may have left"* && "$(probe_key "$repo")" == 1 ]]; then
  pass "a key that is still there after a removal that exited 0 is reported as left behind"
else
  fail "a key that is still there after a removal that exited 0 is reported as left behind" "exit $STATUS" "output: $OUTPUT"
fi
# And when the key can't be read back at all, the script can't tell, and says the check may have left it (R48): it
# doesn't state as fact what it didn't read.
mkdir -p "$WORK/get-fails"
# shellcheck disable=SC2016 # the stub's script is meant literally
printf '#!/usr/bin/env bash\n[[ " $* " == *" --get "* ]] && exit 3\nexec %q "$@"\n' "$(command -v git)" > "$WORK/get-fails/git"
chmod +x "$WORK/get-fails/git"
repo="$(new_repo get-fails-repo)"
run_hook "$repo" "$WORK/get-fails:$PATH"
if [[ $STATUS -eq 0 ]] && has_warning_json "$OUTPUT" \
  && [[ "$OUTPUT" == *"The check may have left a probe key"*"git config --local --unset checkGitHooks.probe"* ]] \
  && [[ "$OUTPUT" != *"The check left"* ]]; then
  pass "a key that can't be read back after the removal is reported as one the check may have left"
else
  fail "a key that can't be read back after the removal is reported as one the check may have left" "exit $STATUS" "output: $OUTPUT"
fi

# Linked worktrees are where pushes come from (docs/PROCESS.md). The setting is
# shared, and git resolves a relative core.hooksPath against the worktree's own
# top level, while the config to write is the main repository's.
repo="$(new_repo worktree-main)"
git -C "$repo" -c user.name=t -c user.email=t@example.com commit --quiet --allow-empty -m init
mkdir -p "$repo/.github/hooks"
git -C "$repo" worktree add --quiet -b linked "$WORK/worktree-linked"
mkdir -p "$WORK/worktree-linked/.github/hooks" "$WORK/worktree-linked/src"
expect_warning "hooksPath unset warns from a linked worktree" "$WORK/worktree-linked"
expect_warning "hooksPath unset warns from a linked worktree's subdirectory" "$WORK/worktree-linked/src"
git -C "$repo" config core.hooksPath .github/hooks
expect_silent "hooksPath .github/hooks prints nothing from a linked worktree" "$WORK/worktree-linked"
git -C "$repo" config --unset core.hooksPath
# The config a linked worktree writes is the main repository's, and so is its lock.
: > "$repo/.git/config.lock"
expect_warning "the main repository's .git/config.lock, held, still warns from a linked worktree" "$WORK/worktree-linked"
rm -f "$repo/.git/config.lock"
chmod a-w "$repo/.git"
if [[ -w "$repo/.git" ]]; then
  echo "skip - running as a user who can write a read-only directory, so the read-only common git directory case can't be set up"
else
  expect_silent "a common git directory git can't write to prints nothing from a linked worktree" "$WORK/worktree-linked"
fi
chmod u+w "$repo/.git"

# Cloud sessions and CI runs of Claude Code keep the hooks off on purpose.
repo="$(new_repo remote-session)"
HOOK_ENV=(CLAUDE_CODE_REMOTE=true)
expect_silent "a Claude Code cloud session (CLAUDE_CODE_REMOTE=true) prints nothing" "$repo"
HOOK_ENV=(GITHUB_ACTIONS=true)
expect_silent "a GitHub Actions run (GITHUB_ACTIONS set) prints nothing" "$repo"
HOOK_ENV=(CLAUDE_CODE_REMOTE=false)
expect_warning "CLAUDE_CODE_REMOTE=false still warns" "$repo"
HOOK_ENV=(HOOK_TEST=1)

# Never fails the session.
mkdir -p "$WORK/not-a-repo"
expect_silent "outside a git repository exits 0 without output" "$WORK/not-a-repo"
mkdir -p "$WORK/no-git-bin"
expect_silent "git missing exits 0 without output" "$(new_repo no-git)" "$WORK/no-git-bin"

if [[ -x "$SCRIPT" ]]; then
  pass "scripts/check-git-hooks.sh is executable"
else
  fail "scripts/check-git-hooks.sh is executable"
fi

# --- the wiring (#302) ---
# The header says the script is Claude Code's SessionStart hook, run from .claude/settings.json. Hold the two together:
# settings.json runs it as a SessionStart command, with no matcher (so on startup, resume, clear and compact alike), and
# the header still says so. A header that claimed a hook settings.json doesn't run is how #302 happened.
SETTINGS="$ROOT/.claude/settings.json"
# shellcheck disable=SC2016 # $CLAUDE_PROJECT_DIR is the literal text settings.json holds; Claude Code expands it.
wired="$(node -e '
  const s = JSON.parse(require("fs").readFileSync(process.argv[1], "utf8"));
  const want = "\"$CLAUDE_PROJECT_DIR\"/scripts/check-git-hooks.sh";
  const groups = (s.hooks && s.hooks.SessionStart) || [];
  const hits = groups.filter((g) => !g.matcher && (g.hooks || []).some((h) => h.type === "command" && h.command === want));
  process.stdout.write(String(hits.length));
' -- "$SETTINGS" 2>&1)"
if [[ "$wired" == 1 ]]; then
  pass ".claude/settings.json runs scripts/check-git-hooks.sh once as a SessionStart command, for every source"
else
  fail ".claude/settings.json runs scripts/check-git-hooks.sh once as a SessionStart command, for every source" "found: $wired"
fi
if grep -q "^# Claude Code's SessionStart hook (.claude/settings.json)" "$SCRIPT"; then
  pass "the header still names the SessionStart hook that .claude/settings.json runs"
else
  fail "the header still names the SessionStart hook that .claude/settings.json runs"
fi
# A8: the cloud and CI exemption trusts two environment variables that whoever starts the session sets. The header says
# so, so nobody reads the exemption as a boundary against the person running it.
if grep -q 'CLAUDE_CODE_REMOTE and GITHUB_ACTIONS are trusted' "$SCRIPT"; then
  pass "the header says the cloud and CI exemption trusts CLAUDE_CODE_REMOTE and GITHUB_ACTIONS (A8)"
else
  fail "the header says the cloud and CI exemption trusts CLAUDE_CODE_REMOTE and GITHUB_ACTIONS (A8)"
fi

echo
echo "$PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
