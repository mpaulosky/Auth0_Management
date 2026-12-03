#!/usr/bin/env bash
# Tests for scripts/squad-state-sync.sh, the only way squad-state reaches a remote (#316; design revision 3, §2).
#
# Each case runs the real script in a fresh clone (W) with a bare origin (O). The clone's .github/hooks is
# core.hooksPath, and its squad-state branch is built with commit-tree, so main's index is never touched. Commit
# identities are GitHub noreply addresses unless a case says otherwise. A `git` wrapper on PATH, driven by STUB, makes
# one git call fail or misbehave, so a case can reach a check that a working git never trips.
#
# The mutants each case is there to kill are named beside it (R1-*, N*-*, S*-*, M-*: design §2 and River's reviews 2
# and 3). A mutant is the script with one check removed or loosened; the suite has to fail on it.
#
# What a case plants (a home path, an address, a token, a secret) is built from parts here, so this file never holds
# one and the repository's own pins stay green.
# Usage: scripts/tests/squad-state-sync.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
SCRIPT="$ROOT/scripts/squad-state-sync.sh"
REAL_GIT="$(command -v git)"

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

export HOME="$WORK" GIT_CONFIG_NOSYSTEM=1 GIT_CONFIG_GLOBAL="$WORK/gitconfig" GIT_CEILING_DIRECTORIES="$WORK"
printf '[init]\n\tdefaultBranch = main\n[advice]\n\tdetachedHead = false\n' > "$GIT_CONFIG_GLOBAL"
unset GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_PREFIX GIT_COMMON_DIR GIT_NO_REPLACE_OBJECTS STUB
NOREPLY='1+k@users.noreply.github.com'
export GIT_AUTHOR_NAME=k GIT_COMMITTER_NAME=k GIT_AUTHOR_EMAIL="$NOREPLY" GIT_COMMITTER_EMAIL="$NOREPLY"

# The plants, from parts.
HOME_PLANT="see /home""/alice/notes"
EMAIL_PLANT="write to bob@""corp.io"
TOKEN_PLANT="ghp_$(printf 'a%.0s' {1..36})"
SECRET_PLANT="client_""secret = s3cr3tvalue99"
MARK='# --- squad-'"sync-hook ---"

# The git wrapper. STUB picks what it does; anything else runs the real git.
#   grep-tree     git grep on a revision (no --no-index) exits 2
#   grep-noindex  git grep --no-index with -P, but not the NUL pattern, exits 2
#   grep-nul      git grep for the NUL byte exits 2
#   batch-dup     cat-file --batch-check prints every line twice
#   push-race     before the push, another clone moves the remote branch
#   push-write    before the push, the local squad-state branch moves to a commit holding a home path
STUBS="$WORK/stubs"
mkdir -p "$STUBS"
cat > "$STUBS/git" << EOF
#!/usr/bin/env bash
real="$REAL_GIT"
args=" \$* "
case "\${STUB:-}:\$1" in
  grep-tree:grep) [[ \$args == *" --no-index "* ]] || { echo "git grep: stub" >&2; exit 2; } ;;
  grep-noindex:grep) [[ \$args != *" --no-index "* || \$args == *'\\x00'* ]] || { echo "git grep: stub" >&2; exit 2; } ;;
  grep-nul:grep) [[ \$args != *'\\x00'* ]] || { echo "git grep: stub" >&2; exit 2; } ;;
  batch-dup:cat-file) [[ \$args != *" --batch-check"* ]] || { "\$real" "\$@" | sed p; exit "\${PIPESTATUS[0]}"; } ;;
  push-race:push) "\$real" -C "\$RACE_CLONE" push -q --no-verify origin HEAD:refs/heads/squad-state ;;
  push-write:push) "\$real" update-ref refs/heads/squad-state "\$WRITE_COMMIT" ;;
esac
exec "\$real" "\$@"
EOF
chmod +x "$STUBS/git"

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

# fresh <name>: a clone W with .github/hooks as core.hooksPath and main committed, and a bare origin O.
N=0
fresh() {
  N=$((N + 1))
  D="$WORK/$N-$1" W="$WORK/$N-$1/w" O="$WORK/$N-$1/o.git"
  git init -q --bare "$O"
  git init -q "$W"
  mkdir -p "$W/.github/hooks"
  printf '#!/bin/sh\nexit 0\n' > "$W/.github/hooks/pre-push"
  chmod +x "$W/.github/hooks/pre-push"
  git -C "$W" add -A
  git -C "$W" -c core.hooksPath=/dev/null commit -qm init
  git -C "$W" remote add origin "$O"
  git -C "$W" config core.hooksPath .github/hooks
}

# state <path> <content> [<message>]: one commit on squad-state that sets <path> to <content>.
state() {
  local parent blob tree c
  parent="$(git -C "$W" rev-parse -q --verify refs/heads/squad-state)"
  blob="$(printf '%s' "$2" | git -C "$W" hash-object -w --stdin)"
  if [[ -n "$parent" ]]; then
    tree="$( (
      git -C "$W" ls-tree "$parent" | awk -F'\t' -v p="$1" '$2 != p'
      printf '100644 blob %s\t%s\n' "$blob" "$1"
    ) | git -C "$W" mktree)"
    c="$(git -C "$W" commit-tree "$tree" -p "$parent" -m "${3:-Update $1}")"
  else
    tree="$(printf '100644 blob %s\t%s\n' "$blob" "$1" | git -C "$W" mktree)"
    c="$(git -C "$W" commit-tree "$tree" -m "${3:-squad-state: initial import}")"
  fi
  git -C "$W" update-ref refs/heads/squad-state "$c"
}

# sync [args]: runs the script from W, with STUB's wrapper first on PATH when STUB is set. Sets OUT and STATUS.
sync() {
  local path="$PATH"
  [[ -z ${STUB:-} ]] || path="$STUBS:$PATH"
  OUT="$(cd "$W" && PATH="$path" bash "${SYNC_SCRIPT:-$SCRIPT}" "$@" 2>&1)"
  STATUS=$?
}

remote_tip() { git -C "$O" rev-parse -q --verify refs/heads/squad-state; }
local_tip() { git -C "$W" rev-parse -q --verify refs/heads/squad-state; }

# expect_refused <label> <text> [args]: the run fails, says <text>, and the remote branch is where it was.
expect_refused() {
  local label="$1" text="$2" before
  shift 2
  before="$(remote_tip)"
  sync "$@"
  local problems=()
  [[ $STATUS -ne 0 ]] || problems+=("exit 0, want a refusal")
  [[ $OUT == *"$text"* ]] || problems+=("output lacks: $text")
  [[ "$(remote_tip)" == "$before" ]] || problems+=("the remote branch moved")
  if [[ ${#problems[@]} -eq 0 ]]; then pass "$label"; else fail "$label" "${problems[@]}" "output: $OUT"; fi
}

# expect_published <label>: the run succeeds, and the remote branch and a reviewed tag are both at the local tip.
expect_published() {
  local label="$1" sha tags
  sync
  sha="$(local_tip)"
  tags="$(git -C "$O" for-each-ref --format='%(objectname) %(refname)' 'refs/tags/squad-state-reviewed/')"
  local problems=()
  [[ $STATUS -eq 0 ]] || problems+=("exit $STATUS")
  [[ "$(remote_tip)" == "$sha" ]] || problems+=("the remote branch isn't at $sha")
  [[ $tags == *"$sha refs/tags/squad-state-reviewed/$(date -u +%Y-%m-%d)-${sha:0:12}"* ]] || problems+=("no reviewed tag at $sha: $tags")
  if [[ ${#problems[@]} -eq 0 ]]; then pass "$label"; else fail "$label" "${problems[@]}" "output: $OUT"; fi
}

# never_says <label> <text>: the last run's output doesn't hold <text> (the script names places, never matched text).
never_says() {
  if [[ $OUT != *"$2"* ]]; then pass "$1"; else fail "$1" "output: $OUT"; fi
}

# ── R1: the push is the reviewed SHA, and only a fast-forward ───────────────

fresh first
state decisions.md "clean"
expect_published "a clean first push publishes the branch and a reviewed tag at the local tip"
state decisions.md "clean 2"
expect_published "a clean fast-forward publishes"
sync
if [[ $STATUS -eq 0 && $OUT == *"nothing to publish"* ]]; then
  pass "with the remote at the local tip there is nothing to publish"
else
  fail "with the remote at the local tip there is nothing to publish" "exit $STATUS" "output: $OUT"
fi

fresh history
state decisions.md "$HOME_PLANT"
state decisions.md "clean"
expect_refused "a home path only in history refuses: every pushed blob is scanned" "home (pushed blobs)"

fresh later-history
state decisions.md "clean"
sync
state decisions.md "$HOME_PLANT"
state decisions.md "clean again"
expect_refused "a home path in history on a later push refuses" "home (pushed blobs)"

fresh diverged # R1-ancestry
state decisions.md "a"
sync
git -C "$W" update-ref -d refs/heads/squad-state
state decisions.md "an unrelated root"
expect_refused "a remote that diverged refuses: the lease alone would allow a non-fast-forward (R1-ancestry)" "diverged"

fresh not-local
state decisions.md "a"
sync
git clone -q --branch squad-state "$O" "$D/other"
git -C "$D/other" commit -q --allow-empty -m "from elsewhere"
git -C "$D/other" push -q --no-verify origin HEAD:refs/heads/squad-state
state decisions.md "b"
expect_refused "a remote tip that isn't here refuses until it's fetched" "fetch it first"

fresh tag-elsewhere # R1-atomic
state decisions.md "a"
sha="$(local_tip)"
other="$(git -C "$W" commit-tree "$(git -C "$W" rev-parse 'squad-state^{tree}')" -m other)"
git -C "$W" push -q --no-verify "$O" "$other:refs/tags/squad-state-reviewed/$(date -u +%Y-%m-%d)-${sha:0:12}"
expect_refused "a reviewed tag of the same name at another commit refuses, and the branch doesn't move (R1-atomic)" \
  "push refused"

fresh tag-same
state decisions.md "a"
sha="$(local_tip)"
git -C "$W" push -q --no-verify "$O" "$sha:refs/tags/squad-state-reviewed/$(date -u +%Y-%m-%d)-${sha:0:12}"
expect_published "a reviewed tag already at the same commit is no collision"

fresh no-branch
expect_refused "no local squad-state refuses" "no local squad-state"

fresh local-sub # M-subbranch
state decisions.md "a"
# git keeps no squad-state beside a squad-state/agent, so the sub-branch is what Squad's per-agent layout leaves.
sub="$(local_tip)"
git -C "$W" update-ref -d refs/heads/squad-state
git -C "$W" update-ref refs/heads/squad-state/agent "$sub"
expect_refused "a local squad-state/* sub-branch refuses (M-subbranch)" "sub-branch"

fresh remote-sub # M-subbranch
state decisions.md "a"
git -C "$W" push -q --no-verify "$O" "$(local_tip):refs/heads/squad-state/agent"
expect_refused "a squad-state/* sub-branch on the remote refuses (M-subbranch)" "sub-branch"

fresh unreachable
state decisions.md "a"
git -C "$W" remote set-url origin "$D/no-such-remote.git"
expect_refused "a remote that can't be reached refuses" "ls-remote"

fresh race
state decisions.md "a"
sync
git clone -q --branch squad-state "$O" "$D/racer"
git -C "$D/racer" commit -q --allow-empty -m "raced in"
state decisions.md "b"
before="$(remote_tip)"
STUB=push-race RACE_CLONE="$D/racer" sync
if [[ $STATUS -ne 0 && $OUT == *"push refused"* && "$(remote_tip)" == "$(git -C "$D/racer" rev-parse HEAD)" ]]; then
  pass "a remote that moves between the check and the push refuses: the lease holds"
else
  fail "a remote that moves between the check and the push refuses: the lease holds" "exit $STATUS" "output: $OUT"
fi

fresh local-write
state decisions.md "a"
scanned="$(local_tip)"
state decisions.md "$HOME_PLANT"
WRITE_COMMIT="$(local_tip)"
git -C "$W" update-ref refs/heads/squad-state "$scanned"
STUB=push-write WRITE_COMMIT="$WRITE_COMMIT" sync
if [[ $STATUS -eq 0 && "$(remote_tip)" == "$scanned" ]]; then
  pass "a local write after the SHA is resolved isn't pushed: the push is the scanned SHA"
else
  fail "a local write after the SHA is resolved isn't pushed: the push is the scanned SHA" "exit $STATUS" \
    "remote $(remote_tip), scanned $scanned" "output: $OUT"
fi

fresh verify # M-verify
state decisions.md "a"
moved="$(git -C "$W" commit-tree "$(git -C "$W" rev-parse 'squad-state^{tree}')" -m "rewritten by the remote")"
git -C "$W" push -q --no-verify "$O" "$moved:refs/heads/elsewhere"
printf '#!/bin/sh\ngit update-ref refs/heads/squad-state %s\n' "$moved" > "$O/hooks/post-receive"
chmod +x "$O/hooks/post-receive"
sync
if [[ $STATUS -ne 0 && $OUT == *"isn't at"* ]]; then
  pass "a remote that rewrites the branch after the push fails the run (M-verify)"
else
  fail "a remote that rewrites the branch after the push fails the run (M-verify)" "exit $STATUS" "output: $OUT"
fi

# ── --scan-only ──────────────────────────────────────────────────────────────

fresh scan-only
state decisions.md "clean"
sync --scan-only
if [[ $STATUS -eq 0 && $OUT == *"scan clean"* && -z "$(remote_tip)" ]]; then
  pass "--scan-only on clean state exits 0 and pushes nothing"
else
  fail "--scan-only on clean state exits 0 and pushes nothing" "exit $STATUS" "output: $OUT"
fi
state decisions.md "$HOME_PLANT"
expect_refused "--scan-only on a plant refuses" "home" --scan-only
expect_refused "an unknown option refuses" "usage" --push-anyway

# ── The patterns, each in the tip; the output names the place, never the text ──

fresh home-tip
state decisions.md "$HOME_PLANT"
expect_refused "a home path in the tip refuses" "home (tree at"
never_says "the refusal doesn't print the home path" "/alice/notes"

fresh email-tip
state decisions.md "$EMAIL_PLANT"
expect_refused "an address outside the allowlist in the tip refuses" "email (tree at"
never_says "the refusal doesn't print the address" "corp.io"

fresh token-tip
state decisions.md "token $TOKEN_PLANT"
expect_refused "a token in the tip refuses" "token (tree at"
never_says "the refusal doesn't print the token" "$TOKEN_PLANT"

fresh secret-tip
state decisions.md "$SECRET_PLANT"
expect_refused "a secret assignment in the tip refuses" "secret (tree at"
never_says "the refusal doesn't print the secret" "s3cr3tvalue99"

fresh allowed
state decisions.md "mail 1+k@users.noreply.github.com, see ~/notes and /home/runner/work, a@example.com"
expect_published "noreply and example addresses, ~/ and /home/runner paths are allowed"

# ── N3: messages, names and paths ────────────────────────────────────────────

fresh message
state decisions.md "clean" "merged by hand on $HOME_PLANT"
expect_refused "a home path in a commit message refuses" "(messages, names, paths)"

fresh author-name
state decisions.md "clean"
GIT_AUTHOR_NAME="$TOKEN_PLANT" state decisions.md "clean 2"
expect_refused "a token in an author name refuses" "(messages, names, paths)"

fresh path-name
state "kaylee-bob@""corp.io.md" "clean"
expect_refused "an address in a path name refuses" "(messages, names, paths)"

# S1: rev-list --objects names each object once, by the first path it met, and not at all when the remote already has it.
fresh rename # S1-paths
state notes.md "clean"
sync
state "alice-bob@""corp.io.md" "clean"
expect_refused "an address in the name of a blob the remote already has refuses (S1, a rename)" "(messages, names, paths)"

fresh duplicate # S1-paths
blob="$(printf 'same' | git -C "$W" hash-object -w --stdin)"
tree="$(printf '100644 blob %s\ta.md\n100644 blob %s\talice-bob@''corp.io.md\n' "$blob" "$blob" | git -C "$W" mktree)"
git -C "$W" update-ref refs/heads/squad-state "$(git -C "$W" commit-tree "$tree" -m init)"
expect_refused "an address in the second name of a duplicated blob refuses (S1, a duplicate)" "(messages, names, paths)"

fresh dir-name # S1-paths
blob="$(printf 'x' | git -C "$W" hash-object -w --stdin)"
inner="$(printf '100644 blob %s\tf.md\n' "$blob" | git -C "$W" mktree)"
tree="$(printf '040000 tree %s\tbob@''corp.io\n' "$inner" | git -C "$W" mktree)"
git -C "$W" update-ref refs/heads/squad-state "$(git -C "$W" commit-tree "$tree" -m init)"
expect_refused "an address in a directory name refuses" "(messages, names, paths)"

# ── Identities ───────────────────────────────────────────────────────────────

fresh author
state decisions.md "a"
GIT_AUTHOR_EMAIL="k@""corp.io" state decisions.md "b"
expect_refused "a commit authored without a noreply address refuses" "noreply"

fresh committer
state decisions.md "a"
GIT_COMMITTER_EMAIL="k@""corp.io" state decisions.md "b"
expect_refused "a commit committed without a noreply address refuses" "noreply"

fresh anchor # M-id-anchor
GIT_AUTHOR_EMAIL="1+k@users.noreply.github.com"".corp.io" state decisions.md "a"
expect_refused "an address that only starts like a noreply one refuses (M-id-anchor)" "noreply"

fresh anchor-start # M-id-anchor
GIT_COMMITTER_EMAIL="k@""corp.io.1+k@users.noreply.github.com" state decisions.md "a"
expect_refused "an address that only ends like a noreply one refuses (M-id-anchor)" "noreply"

# ── N2: attributes can't hide a plant; binaries and missing objects refuse ──

fresh info-attributes
state decisions.md "$HOME_PLANT"
echo '* binary' > "$W/.git/info/attributes"
expect_refused "'* binary' in .git/info/attributes still refuses a home path (N2)" "home (tree at"

fresh attributes-file
state decisions.md "$HOME_PLANT"
echo '*.md -diff' > "$D/attrs"
git -C "$W" config core.attributesFile "$D/attrs"
expect_refused "'*.md -diff' in core.attributesFile still refuses (N2)" "home (tree at"

fresh worktree-attributes
state decisions.md "$HOME_PLANT"
echo '* binary' > "$W/.gitattributes"
expect_refused "'* binary' in the working tree's .gitattributes still refuses (N2)" "home (tree at"

fresh global-attributes
state decisions.md "$HOME_PLANT"
state decisions.md "clean"
echo '* binary' > "$D/gattrs"
cp "$GIT_CONFIG_GLOBAL" "$D/gitconfig.saved"
printf '[core]\n\tattributesFile = %s\n' "$D/gattrs" >> "$GIT_CONFIG_GLOBAL"
expect_refused "'* binary' in the global attributesFile, plant only in history, still refuses (N2)" "home (pushed blobs)"
cp "$D/gitconfig.saved" "$GIT_CONFIG_GLOBAL"

fresh binary
printf 'a\0b' > "$D/bin.dat"
blob="$(git -C "$W" hash-object -w "$D/bin.dat")"
tree="$(printf '100644 blob %s\tx.bin\n' "$blob" | git -C "$W" mktree)"
git -C "$W" update-ref refs/heads/squad-state "$(git -C "$W" commit-tree "$tree" -m init)"
expect_refused "a blob holding a NUL byte refuses" "binary blob"

fresh missing # M-missing-obj
state decisions.md "a"
# Only in history: a blob in the tip would fail the tree scan anyway, and git's own error says "missing" too.
blob="$(git -C "$W" rev-parse 'squad-state:decisions.md')"
state decisions.md "b"
rm -f "$W/.git/objects/${blob:0:2}/${blob:2}"
expect_refused "an object in the push range that's missing refuses (M-missing-obj)" "in the push range is missing"

fresh blob-count # M-blobcount
state decisions.md "a"
STUB=batch-dup expect_refused "an extracted blob count that doesn't match the list refuses (M-blobcount)" "blob count"

# S2: rev-list, cat-file, log and grep <rev> honour replace refs; pack-objects doesn't, so the scan must not either.
fresh replace # S2-replace
state decisions.md "$HOME_PLANT"
bad="$(git -C "$W" rev-parse 'squad-state:decisions.md')"
good="$(printf 'clean' | git -C "$W" hash-object -w --stdin)"
git -C "$W" replace "$bad" "$good"
expect_refused "a replace ref over a planted blob still refuses (S2)" "home"

# ── Scans that can't run fail closed (M-scan-rc, M-nul-rc) ─────────────────

fresh grep-tree # M-scan-rc
state decisions.md "a"
STUB=grep-tree expect_refused "a tree scan git grep can't run refuses (M-scan-rc)" "git grep failed"
fresh grep-noindex # M-scan-rc
state decisions.md "a"
STUB=grep-noindex expect_refused "a blob scan git grep can't run refuses (M-scan-rc)" "git grep failed"
fresh grep-nul # M-nul-rc
state decisions.md "a"
STUB=grep-nul expect_refused "a NUL check git grep can't run refuses (M-nul-rc)" "NUL check failed"

# ── N1: hooks, first ─────────────────────────────────────────────────────────

fresh hooks-off
state decisions.md "clean"
git -C "$W" config --unset core.hooksPath
expect_refused "core.hooksPath unset refuses, before any Squad hook exists" "git runs hooks from"

fresh hooks-installed
state decisions.md "clean"
git -C "$W" config --unset core.hooksPath
for h in pre-commit pre-push post-checkout post-commit post-merge post-rewrite; do
  printf '#!/bin/sh\n%s\nsquad sync\n' "$MARK" > "$W/.git/hooks/$h"
done
expect_refused "a clone after Squad's installer refuses, naming the hooks directory and the marker" "Squad sync hook found"
if [[ $OUT == *"git runs hooks from"* ]]; then
  pass "... and the hooks directory mismatch too"
else
  fail "... and the hooks directory mismatch too" "output: $OUT"
fi

fresh hooks-stale
state decisions.md "clean"
printf '#!/bin/sh\n%s\nsquad sync\n' "$MARK" > "$W/.git/hooks/pre-push"
expect_refused "a marker left in .git/hooks while core.hooksPath is .github/hooks refuses" "Squad sync hook found"

fresh hooks-tracked
state decisions.md "clean"
printf '\n%s\n' "$MARK" >> "$W/.github/hooks/pre-push"
expect_refused "a marker in .github/hooks refuses" "Squad sync hook found"

fresh hooks-symlink # S3
state decisions.md "clean"
printf '#!/bin/sh\n%s\nsquad sync\n' "$MARK" > "$D/dotfile-pre-push"
ln -s "$D/dotfile-pre-push" "$W/.git/hooks/pre-push"
expect_refused "a symlinked .git/hooks/pre-push whose target holds the marker refuses (S3)" "Squad sync hook found"

# ── The patterns come from .github/ci/tests/config-pins.test.sh ──────────────

# copy_script <name> <sed program for the pins file>: the script and its library copied beside a pins file edited
# by <sed program>, so a case can take a pattern away. Sets SYNC_SCRIPT.
copy_script() {
  local dir="$WORK/copy-$1"
  mkdir -p "$dir/scripts/lib" "$dir/.github/ci/tests"
  cp "$SCRIPT" "$dir/scripts/"
  cp "$ROOT/scripts/lib/squad-hooks-guard.sh" "$dir/scripts/lib/"
  sed "$2" "$ROOT/.github/ci/tests/config-pins.test.sh" > "$dir/.github/ci/tests/config-pins.test.sh"
  SYNC_SCRIPT="$dir/scripts/squad-state-sync.sh"
}

fresh no-email
state decisions.md "clean"
copy_script no-email '/^EMAIL_OUTSIDE_ALLOWLIST=/d'
SYNC_SCRIPT="$SYNC_SCRIPT" expect_refused "an EMAIL_OUTSIDE_ALLOWLIST that can't be read refuses" "EMAIL_OUTSIDE_ALLOWLIST"
copy_script two-email '/^EMAIL_OUTSIDE_ALLOWLIST=/p'
SYNC_SCRIPT="$SYNC_SCRIPT" expect_refused "two EMAIL_OUTSIDE_ALLOWLIST assignments refuse" "EMAIL_OUTSIDE_ALLOWLIST"
copy_script no-home '/^HOME_PATH_PATTERN=/d'
SYNC_SCRIPT="$SYNC_SCRIPT" expect_refused "a HOME_PATH_PATTERN that can't be read refuses" "HOME_PATH_PATTERN"
unset SYNC_SCRIPT

# The pin and the script read the same assignment: one line each, and the pin uses the variable.
pins="$ROOT/.github/ci/tests/config-pins.test.sh"
# shellcheck disable=SC2016 # the $ is the pin's own text, matched literally
if [[ $(grep -c "^HOME_PATH_PATTERN='" "$pins") == 1 && $(grep -c "^EMAIL_OUTSIDE_ALLOWLIST='" "$pins") == 1 ]] \
  && grep -q '^readonly HOME_PATH_PATTERN$' "$pins" && grep -q 'grep -lIP -- "\$HOME_PATH_PATTERN"' "$pins"; then
  pass "config-pins.test.sh assigns each pattern once, readonly, and Q38's pin uses HOME_PATH_PATTERN"
else
  fail "config-pins.test.sh assigns each pattern once, readonly, and Q38's pin uses HOME_PATH_PATTERN"
fi

# S2, statically too: the script sets GIT_NO_REPLACE_OBJECTS before any git call.
first_git="$(grep -n -E '(^|[^_A-Za-z])git ' "$SCRIPT" | grep -v -E '^[0-9]+:[[:space:]]*#' | head -1 | cut -d: -f1)"
no_replace="$(grep -n -m1 '^export GIT_NO_REPLACE_OBJECTS=1$' "$SCRIPT" | cut -d: -f1)"
if [[ -n $no_replace && -n $first_git && $no_replace -lt $first_git ]]; then
  pass "the script exports GIT_NO_REPLACE_OBJECTS=1 before its first git call (S2)"
else
  fail "the script exports GIT_NO_REPLACE_OBJECTS=1 before its first git call (S2)" "export line ${no_replace:-none}, first git ${first_git:-none}"
fi

if [[ -x "$SCRIPT" ]]; then pass "scripts/squad-state-sync.sh is executable"; else fail "scripts/squad-state-sync.sh is executable"; fi

echo
echo "$PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
