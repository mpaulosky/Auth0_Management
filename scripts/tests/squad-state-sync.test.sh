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
#   grep-noindex  git grep --no-index with -P, but not the NUL pattern nor the -q locale probe, exits 2
#   grep-nul      git grep for the NUL byte exits 2
#   batch-dup     cat-file --batch-check prints every line twice
#   push-race     before the push, another clone moves the remote branch
#   push-write    before the push, the local squad-state branch moves to a commit holding a home path
#   push-ff       before the push, the remote moves to RACE_SHA, an ancestor of the local tip: only the lease refuses
#   lock-blobs    git ls-tree first takes every permission off the run's blobs directory under TMPDIR
#   ls-tree-fail  git ls-tree exits 2
#   lock-for-nul  the LOCK_AFTER-th git grep of the meta directory (the last pattern's) runs, then takes every permission
#                 off the blobs directory, so only the NUL check that follows finds it locked
#   probe-miss    git grep -q (the locale probe) exits 1, as in a system with no UTF-8 locale
#   objects-fail  git rev-list --objects exits 2          commits-fail  git rev-list without --objects exits 2
#   batch-fail    git cat-file --batch-check exits 2      blob-fail     git cat-file blob exits 2
#   commit-fail   git cat-file commit exits 2             log-fail      git log exits 2
STUBS="$WORK/stubs"
mkdir -p "$STUBS"
cat > "$STUBS/git" << EOF
#!/usr/bin/env bash
real="$REAL_GIT"
args=" \$* "
sub=\$1
i=1 # the subcommand comes after any -C <dir> and -c <setting>
while [[ \$sub == -C || \$sub == -c ]]; do
  i=\$((i + 2))
  sub=\${!i:-}
done
case "\${STUB:-}:\$sub" in
  grep-tree:grep) [[ \$args == *" --no-index "* ]] || { echo "git grep: stub" >&2; exit 2; } ;;
  grep-noindex:grep) [[ \$args != *" --no-index "* || \$args == *'\\x00'* || \$args == *" -q "* ]] || { echo "git grep: stub" >&2; exit 2; } ;;
  grep-nul:grep) [[ \$args != *'\\x00'* ]] || { echo "git grep: stub" >&2; exit 2; } ;;
  batch-dup:cat-file) [[ \$args != *" --batch-check"* ]] || { "\$real" "\$@" | sed p; exit "\${PIPESTATUS[0]}"; } ;;
  push-race:push) "\$real" -C "\$RACE_CLONE" push -q --no-verify origin HEAD:refs/heads/squad-state ;;
  push-write:push) "\$real" update-ref refs/heads/squad-state "\$WRITE_COMMIT" ;;
  push-ff:push) "\$real" push -q --no-verify origin "\$RACE_SHA:refs/heads/squad-state" ;;
  lock-blobs:ls-tree) chmod 000 "\$TMPDIR"/*/blobs ;;
  ls-tree-fail:ls-tree) exit 2 ;;
  objects-fail:rev-list) [[ \$args != *" --objects "* ]] || exit 2 ;;
  commits-fail:rev-list) [[ \$args == *" --objects "* ]] || exit 2 ;;
  batch-fail:cat-file) [[ \$args != *" --batch-check"* ]] || exit 2 ;;
  blob-fail:cat-file) [[ \$args != *" cat-file blob "* ]] || exit 2 ;;
  commit-fail:cat-file) [[ \$args != *" cat-file commit "* ]] || exit 2 ;;
  log-fail:log) exit 2 ;;
  probe-miss:grep) [[ \$args != *" -q "* ]] || exit 1 ;;
  lock-for-nul:grep)
    if [[ \$args == *"/meta grep "* ]]; then
      n=\$((\$(cat "\$TMPDIR/meta-greps" 2> /dev/null || echo 0) + 1))
      echo "\$n" > "\$TMPDIR/meta-greps"
      if ((n == LOCK_AFTER)); then
        "\$real" "\$@"
        rc=\$?
        chmod 000 "\$TMPDIR"/*/blobs
        exit "\$rc"
      fi
    fi
    ;;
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
  # SYNC_ENV: one NAME=value for the script's environment that this shell can't hold itself, such as SHELLOPTS.
  OUT="$(cd "$W" && PATH="$path" env ${SYNC_ENV:+"$SYNC_ENV"} bash "${SYNC_SCRIPT:-$SCRIPT}" "$@" 2>&1)"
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
  [[ $tags == *"$sha refs/tags/squad-state-reviewed/"[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]"-${sha:0:12}"* ]] \
    || problems+=("no reviewed tag at $sha: $tags")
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

# tag_dates: today's UTC date and tomorrow's, so a case that names the script's tag still does if midnight passes.
tag_dates() {
  local now
  now="$(date -u +%s)"
  date -u +%Y-%m-%d
  date -u -d "@$((now + 86400))" +%Y-%m-%d 2> /dev/null || date -u -r "$((now + 86400))" +%Y-%m-%d
}

fresh tag-elsewhere # R1-atomic
state decisions.md "a"
sha="$(local_tip)"
other="$(git -C "$W" commit-tree "$(git -C "$W" rev-parse 'squad-state^{tree}')" -m other)"
for day in $(tag_dates); do
  git -C "$W" push -q --no-verify "$O" "$other:refs/tags/squad-state-reviewed/$day-${sha:0:12}"
done
expect_refused "a reviewed tag of the same name at another commit refuses, and the branch doesn't move (R1-atomic)" \
  "push refused"

fresh tag-same
state decisions.md "a"
sha="$(local_tip)"
for day in $(tag_dates); do
  git -C "$W" push -q --no-verify "$O" "$sha:refs/tags/squad-state-reviewed/$day-${sha:0:12}"
done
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

fresh verify-tag # M-verify, the tag half
state decisions.md "a"
moved="$(git -C "$W" commit-tree "$(git -C "$W" rev-parse 'squad-state^{tree}')" -m "tag moved by the remote")"
git -C "$W" push -q --no-verify "$O" "$moved:refs/heads/elsewhere"
cat > "$O/hooks/post-receive" << EOF
#!/bin/sh
while read -r old new ref; do
  case \$ref in refs/tags/squad-state-reviewed/*) git update-ref "\$ref" $moved ;; esac
done
EOF
chmod +x "$O/hooks/post-receive"
sync
if [[ $STATUS -ne 0 && $OUT == *"tag squad-state-reviewed/"*"isn't at"* ]]; then
  pass "a remote that moves the reviewed tag after the push fails the run (M-verify)"
else
  fail "a remote that moves the reviewed tag after the push fails the run (M-verify)" "exit $STATUS" "output: $OUT"
fi

# The remote deletes the branch after the push (R33). There is no tip to fetch then, so the run says the branch is
# gone, and doesn't give the advice for a tip that isn't in this clone.
fresh verify-gone
state decisions.md "a"
printf '#!/bin/sh\ngit update-ref -d refs/heads/squad-state\n' > "$O/hooks/post-receive"
chmod +x "$O/hooks/post-receive"
sync
gone="isn't at $(local_tip) after the push: it is gone"
if [[ $STATUS -ne 0 && $OUT == *"$gone"* && $OUT != *"isn't here"* && $OUT != *"fetch it"* && -z "$(remote_tip)" ]]; then
  pass "a remote that deletes the branch after the push fails the run, saying the branch is gone"
else
  fail "a remote that deletes the branch after the push fails the run, saying the branch is gone" "exit $STATUS" \
    "remote tip: $(remote_tip)" "output: $OUT"
fi

# Another clone may push on top of the commit just published, before the check after the push reads the remote. The
# push did publish then, and the run must not read as one to do again. But this run scanned nothing past the commit it
# pushed, so it doesn't end as a success either: when the remote's new tip is here and holds the published commit, the
# run stops, says the commit was published and tagged, and says the commits after it were not scanned by this run.
fresh verify-moved-on
state decisions.md "a"
sha="$(local_tip)"
later="$(git -C "$W" commit-tree "$(git -C "$W" rev-parse 'squad-state^{tree}')" -p "$sha" -m "pushed on top, from elsewhere")"
git -C "$W" push -q --no-verify "$O" "$later:refs/heads/elsewhere"
printf '#!/bin/sh\ngit update-ref refs/heads/squad-state %s\n' "$later" > "$O/hooks/post-receive"
chmod +x "$O/hooks/post-receive"
sync
tags="$(git -C "$O" for-each-ref --format='%(objectname)' 'refs/tags/squad-state-reviewed/')"
said="$sha was published to origin and its tag squad-state-reviewed/"
unscanned="has since moved on to $later: the commits from $sha to $later were not scanned by this run"
if [[ $STATUS -ne 0 && $OUT == *"$said"*" is at it"* && $OUT == *"$unscanned"* && $OUT != *"published $sha to"* && $tags == "$sha" ]]; then
  pass "a remote that fast-forwards past the published commit after the push stops the run: published, tagged, the rest not scanned"
else
  fail "a remote that fast-forwards past the published commit after the push stops the run: published, tagged, the rest not scanned" \
    "exit $STATUS" "tags: $tags" "output: $OUT"
fi
# The same with the local branch at the later commit too by the time the check runs (this clone made it): the run
# still scanned only the commit it resolved at the start, and says so.
fresh verify-moved-on-local
state decisions.md "a"
sha="$(local_tip)"
later="$(git -C "$W" commit-tree "$(git -C "$W" rev-parse 'squad-state^{tree}')" -p "$sha" -m "pushed on top, from here")"
git -C "$W" push -q --no-verify "$O" "$later:refs/heads/elsewhere"
printf '#!/bin/sh\ngit update-ref refs/heads/squad-state %s\ngit --git-dir=%q update-ref refs/heads/squad-state %s\n' \
  "$later" "$W/.git" "$later" > "$O/hooks/post-receive"
chmod +x "$O/hooks/post-receive"
sync
unscanned="the commits from $sha to $later were not scanned by this run"
if [[ $STATUS -ne 0 && $OUT == *"$unscanned"* && "$(local_tip)" == "$later" && "$(remote_tip)" == "$later" ]]; then
  pass "... and with the local squad-state at the later commit as well, the run still stops and names the commits it didn't scan"
else
  fail "... and with the local squad-state at the later commit as well, the run still stops and names the commits it didn't scan" \
    "exit $STATUS" "local $(local_tip), remote $(remote_tip), later $later" "output: $OUT"
fi
# The message says the tag is set, so the tag is read straight after the branch and before any message is chosen: a
# remote that moved on and moved the tag too is told as a tag that isn't where it should be, not as a published and
# tagged commit.
fresh verify-moved-on-tag
state decisions.md "a"
sha="$(local_tip)"
later="$(git -C "$W" commit-tree "$(git -C "$W" rev-parse 'squad-state^{tree}')" -p "$sha" -m "pushed on top, from elsewhere")"
git -C "$W" push -q --no-verify "$O" "$later:refs/heads/elsewhere"
cat > "$O/hooks/post-receive" << EOF
#!/bin/sh
while read -r old new ref; do
  case \$ref in
    refs/heads/squad-state) git update-ref "\$ref" $later ;;
    refs/tags/squad-state-reviewed/*) git update-ref "\$ref" $later ;;
  esac
done
EOF
chmod +x "$O/hooks/post-receive"
sync
if [[ $STATUS -ne 0 && $OUT == *"tag squad-state-reviewed/"*"isn't at $sha"* && $OUT != *"was published"* ]]; then
  pass "a remote that moved on and moved the tag isn't reported as published and tagged"
else
  fail "a remote that moved on and moved the tag isn't reported as published and tagged" "exit $STATUS" "output: $OUT"
fi
# After the push the run scans nothing: the commits past the published one are named, not scanned (R50, R51). The
# wrapper notes the push. Before it, it lists each read a scan makes (grep, rev-list, ls-tree, log, and cat-file of a
# blob, a commit or a batch), which shows it saw the scan. After it, it lists every git call but the three the check
# after the push makes, each of which reads a ref or an object's place in history and no content: ls-remote,
# cat-file -e and merge-base --is-ancestor. So a second scan by any route (show, diff, archive, cat-file -p) is listed.
fresh verify-moved-on-scan
state decisions.md "a"
sha="$(local_tip)"
later="$(git -C "$W" commit-tree "$(git -C "$W" rev-parse 'squad-state^{tree}')" -p "$sha" -m "pushed on top, from elsewhere")"
git -C "$W" push -q --no-verify "$O" "$later:refs/heads/elsewhere"
printf '#!/bin/sh\ngit update-ref refs/heads/squad-state %s\n' "$later" > "$O/hooks/post-receive"
chmod +x "$O/hooks/post-receive"
mkdir -p "$D/bin"
cat > "$D/bin/git" << EOF
#!/usr/bin/env bash
if [[ -e "$D/pushed" ]]; then
  case "\$*" in
    "ls-remote "* | "cat-file -e "* | "merge-base --is-ancestor "*) ;;
    *) printf '%s\n' "\$*" >> "$D/after-push" ;;
  esac
else
  case " \$* " in
    *" push "*) : > "$D/pushed" ;;
    *" grep "* | *" rev-list "* | *" ls-tree "* | *" log "* | *" cat-file blob "* | *" cat-file commit "* | *" cat-file --batch"*)
      printf '%s\n' "\$*" >> "$D/before-push"
      ;;
  esac
fi
exec "$(command -v git)" "\$@"
EOF
chmod +x "$D/bin/git"
PATH="$D/bin:$PATH" sync
if [[ $STATUS -ne 0 && $OUT == *"were not scanned by this run"* && -e "$D/pushed" && -s "$D/before-push" && ! -e "$D/after-push" ]]; then
  pass "a remote that moved on is not scanned again: after the push git only reads refs and ancestry"
else
  fail "a remote that moved on is not scanned again: after the push git only reads refs and ancestry" "exit $STATUS" \
    "other git calls after the push: $(cat "$D/after-push" 2> /dev/null)" "reads before it: $(wc -l < "$D/before-push" 2> /dev/null)" \
    "output: $OUT"
fi
# When the new tip isn't here, the script can't tell whether it holds the published commit: it stops, and says to fetch
# and check, not that the push failed. It reads the tag there too, and says where it is.
fresh verify-moved-away
state decisions.md "a"
cat > "$O/hooks/post-receive" << 'EOF'
#!/bin/sh
while read -r old new ref; do
  case $ref in refs/heads/squad-state)
    git update-ref "$ref" "$(git commit-tree "$new^{tree}" -p "$new" -m "pushed on top, from elsewhere")"
    ;;
  esac
done
EOF
chmod +x "$O/hooks/post-receive"
sync
if [[ $STATUS -ne 0 && $OUT == *"isn't here"* && $OUT == *"fetch it and check"* && $OUT == *"Don't publish again"* &&
  $OUT != *"isn't at"* && "$(git -C "$O" rev-parse 'refs/heads/squad-state^')" == "$(local_tip)" ]]; then
  pass "a remote tip that isn't here after the push stops the run, saying to fetch and check, not to publish again"
else
  fail "a remote tip that isn't here after the push stops the run, saying to fetch and check, not to publish again" \
    "exit $STATUS" "output: $OUT"
fi
tagged="The reviewed tag squad-state-reviewed/"
if [[ $OUT == *"$tagged"*" is at $(local_tip)."* && $OUT != *"is not at"* ]]; then
  pass "... and it says the reviewed tag is at the published commit"
else
  fail "... and it says the reviewed tag is at the published commit" "output: $OUT"
fi
# The same, with the tag moved or deleted as well: the message says so, and doesn't claim the tag is set.
for how in moved deleted; do
  fresh "verify-moved-away-tag-$how"
  state decisions.md "a"
  # shellcheck disable=SC2016 # the hook's commands are meant literally
  if [[ $how == moved ]]; then tag_cmd='git update-ref "$ref" "$tip"'; else tag_cmd='git update-ref -d "$ref"'; fi
  cat > "$O/hooks/post-receive" << EOF
#!/bin/sh
while read -r old new ref; do
  case \$ref in refs/heads/squad-state)
    tip="\$(git commit-tree "\$new^{tree}" -p "\$new" -m "pushed on top, from elsewhere")"
    git update-ref "\$ref" "\$tip"
    ;;
  esac
done
for ref in \$(git for-each-ref --format='%(refname)' refs/tags/squad-state-reviewed/); do
  $tag_cmd
done
EOF
  chmod +x "$O/hooks/post-receive"
  sync
  if [[ $how == moved ]]; then where="it is at $(remote_tip)"; else where="it is missing"; fi
  if [[ $STATUS -ne 0 && $OUT == *"isn't here"* && $OUT == *"$tagged"*" is not at $(local_tip): $where"* ]]; then
    pass "a remote tip that isn't here, with the reviewed tag $how, says the tag is not at the published commit"
  else
    fail "a remote tip that isn't here, with the reviewed tag $how, says the tag is not at the published commit" \
      "exit $STATUS" "output: $OUT"
  fi
done

# The race above is a non-fast-forward, which git refuses with or without the lease. Here the remote moves to an
# ancestor of the local tip, so the push would be a fast-forward: only the lease on BASE refuses it.
fresh lease
state decisions.md "a"
sync
state decisions.md "b"
mid="$(local_tip)"
state decisions.md "c"
STUB=push-ff RACE_SHA="$mid" sync
if [[ $STATUS -ne 0 && $OUT == *"push refused"* && "$(remote_tip)" == "$mid" ]]; then
  pass "a remote that fast-forwards between the check and the push refuses: only the lease stops it"
else
  fail "a remote that fast-forwards between the check and the push refuses: only the lease stops it" "exit $STATUS" \
    "remote $(remote_tip), mid $mid" "output: $OUT"
fi

# ls-remote matches its pattern as a path tail: refs/heads/a/refs/heads/squad-state isn't the remote's squad-state.
fresh tail-ref
state decisions.md "a"
git -C "$W" push -q --no-verify "$O" "$(git -C "$W" commit-tree "$(git -C "$W" rev-parse 'squad-state^{tree}')" \
  -m unrelated):refs/heads/a/refs/heads/squad-state"
expect_published "a remote ref that only ends in refs/heads/squad-state isn't taken for it"

# The same for the sub-branch check: refs/heads/a/refs/heads/squad-state/b isn't a squad-state/* sub-branch.
fresh tail-sub
state decisions.md "a"
git -C "$W" push -q --no-verify "$O" "$(local_tip):refs/heads/a/refs/heads/squad-state/b"
expect_published "a remote ref that only ends in refs/heads/squad-state/<name> isn't taken for a sub-branch"

# An awk that fails while reading ls-remote's output: the remote's tip or its sub-branches are then unknown, so the run
# refuses and says why, rather than reading the empty output as "none". AWK_FAIL=ref fails the remote-tip read (the
# awk given -v), AWK_FAIL=sub the sub-branch filter (the awk that calls index); every other awk runs.
AWK_STUB="$WORK/awk-stub"
mkdir -p "$AWK_STUB"
# shellcheck disable=SC2016 # the stub's script is meant literally
printf '#!/usr/bin/env bash\ncase "${AWK_FAIL:-}:$*" in\n  ref:*-v*|sub:*index\\(*) exit 2 ;;\nesac\nexec %q "$@"\n' \
  "$(command -v awk)" > "$AWK_STUB/awk"
chmod +x "$AWK_STUB/awk"
for which in ref sub; do
  fresh "awk-$which"
  state decisions.md "a"
  PATH="$AWK_STUB:$PATH" AWK_FAIL=$which expect_refused "an awk that fails reading the remote's refs ($which) refuses" \
    "awk failed" --scan-only
done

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

fresh args
state decisions.md "clean"
expect_refused "<remote> --scan-only refuses: the option comes first, and nothing is pushed" "usage" origin --scan-only
expect_refused "a second remote refuses" "usage" origin extra
expect_refused "--scan-only twice refuses" "usage" --scan-only --scan-only
expect_refused "three arguments refuse" "usage" --scan-only origin extra
expect_refused "an empty remote refuses" "usage" ""
# git ls-remote would read a dash-led remote as its own option, and prints a usage of its own: the script's must refuse first.
expect_refused "a remote that starts with a dash refuses before git reads it" "usage: squad-state-sync.sh" "--upload-pack=touch $D/ran"
if [[ -e "$D/ran" ]]; then fail "a dash-led remote runs nothing" "$D/ran exists"; else pass "a dash-led remote runs nothing"; fi

fresh named-remote
state decisions.md "clean"
git init -q --bare "$D/mirror.git"
git -C "$W" remote add mirror "$D/mirror.git"
sync --scan-only mirror
if [[ $STATUS -eq 0 && $OUT == *"scan clean"* && -z "$(git -C "$D/mirror.git" rev-parse -q --verify refs/heads/squad-state)" ]]; then
  pass "--scan-only <remote> scans against that remote and pushes nothing"
else
  fail "--scan-only <remote> scans against that remote and pushes nothing" "exit $STATUS" "output: $OUT"
fi
sync mirror
mirror_tip="$(git -C "$D/mirror.git" rev-parse -q --verify refs/heads/squad-state)"
if [[ $STATUS -eq 0 && $mirror_tip == "$(local_tip)" && -z "$(remote_tip)" ]]; then
  pass "<remote> publishes to that remote, not origin"
else
  fail "<remote> publishes to that remote, not origin" "exit $STATUS" "output: $OUT"
fi

fresh no-library
state decisions.md "clean"
mkdir -p "$D/bare-copy"
cp "$SCRIPT" "$D/bare-copy/"
SYNC_SCRIPT="$D/bare-copy/squad-state-sync.sh" expect_refused "a guard library that can't be loaded refuses" "can't load"

fresh ls-tree
state decisions.md "clean"
STUB=ls-tree-fail expect_refused "a git ls-tree that fails refuses" "git ls-tree"
# Each of the other git reads the scan stands on: one that fails must refuse, not hand the scan an empty list, an empty
# blob or no commits to read. Every case is a full run on clean state, so a read that is skipped would publish.
for case in "objects-fail|git rev-list --objects|git rev-list failed" \
  "batch-fail|git cat-file --batch-check|git cat-file --batch-check failed" \
  "blob-fail|git cat-file blob|git cat-file blob " \
  "commits-fail|git rev-list of the commits|git rev-list failed" \
  "commit-fail|git cat-file commit|git cat-file commit " \
  "log-fail|git log, reading the identities,|git log failed reading identities"; do
  IFS='|' read -r stub what text <<< "$case"
  fresh "$stub"
  state decisions.md "clean"
  state decisions.md "clean 2"
  STUB=$stub expect_refused "a $what that fails refuses" "$text"
done

# A scan directory git can't enter must not pass for "no match": git grep's exit 1. chmod 000 locks nothing for root,
# so the two cases run only where a lock holds.
mkdir "$WORK/lock-probe"
chmod 000 "$WORK/lock-probe"
can_lock=1
[[ -r "$WORK/lock-probe" ]] && can_lock=0
chmod 700 "$WORK/lock-probe"
if [[ $can_lock == 1 ]]; then
  fresh locked
  state decisions.md "clean"
  mkdir -p "$D/tmp"
  STUB=lock-blobs TMPDIR="$D/tmp" expect_refused "a blobs directory the scan can't enter refuses" "git grep failed"
  chmod -R u+rwx "$D/tmp"

  # The same for the NUL check alone: the directory is locked only after the last pattern scan. Five pattern scans of
  # the meta directory (home, home bytes, email, token, secret); the text proves the lock fell where it should (one
  # early, and a pattern scan reports it; one late, and the run passes).
  fresh locked-nul
  state decisions.md "clean"
  mkdir -p "$D/tmp"
  STUB=lock-for-nul LOCK_AFTER=5 TMPDIR="$D/tmp" expect_refused \
    "a blobs directory only the NUL check can't enter refuses" "the NUL check failed"
  chmod -R u+rwx "$D/tmp"
else
  echo "skip - running as root: chmod 000 locks no directory, so the two locked-directory cases can't run"
fi

# No UTF-8 locale in which \w is Unicode: the home pattern would miss a non-ASCII name, so the run refuses.
fresh no-locale
state decisions.md "clean"
STUB=probe-miss expect_refused "no UTF-8 locale the probe accepts refuses" "no UTF-8 locale" --scan-only

# A script directory that starts with a dash: cd must take it as a directory, not an option.
fresh dash-dir
state decisions.md "clean"
mkdir -p "$W/-d/scripts/lib" "$W/-d/.github/ci/tests"
cp "$SCRIPT" "$W/-d/scripts/"
cp "$ROOT/scripts/lib/squad-hooks-guard.sh" "$W/-d/scripts/lib/"
cp "$ROOT/.github/ci/tests/config-pins.test.sh" "$W/-d/.github/ci/tests/"
OUT="$(cd "$W" && bash -- -d/scripts/squad-state-sync.sh --scan-only 2>&1)"
STATUS=$?
if [[ $STATUS -eq 0 && $OUT == *"scan clean"* ]]; then
  pass "a script directory that starts with a dash still finds its library"
else
  fail "a script directory that starts with a dash still finds its library" "exit $STATUS" "output: $OUT"
fi

# CDPATH: run by a relative path, cd must not find the script's directory through it, nor print it.
fresh cdpath
state decisions.md "clean"
mkdir -p "$W/scripts/lib" "$W/.github/ci/tests" "$D/decoy/scripts/lib"
cp "$SCRIPT" "$W/scripts/"
cp "$ROOT/scripts/lib/squad-hooks-guard.sh" "$W/scripts/lib/"
cp "$ROOT/.github/ci/tests/config-pins.test.sh" "$W/.github/ci/tests/"
printf 'hooks_problem() { echo decoy library; return 1; }\n' > "$D/decoy/scripts/lib/squad-hooks-guard.sh"
OUT="$(cd "$W" && CDPATH="$D/decoy" bash scripts/squad-state-sync.sh --scan-only 2>&1)"
STATUS=$?
if [[ $STATUS -eq 0 && $OUT == *"scan clean"* ]]; then
  pass "a CDPATH holding another scripts/ doesn't change which library is loaded"
else
  fail "a CDPATH holding another scripts/ doesn't change which library is loaded" "exit $STATUS" "output: $OUT"
fi

# An inherited GIT_DIR (a hook, an alias) must not point the scans at another repository.
fresh git-dir
state decisions.md "$HOME_PLANT"
git clone -q --bare "$W" "$D/other.git"
git -C "$D/other.git" update-ref refs/heads/squad-state "$(git -C "$W" rev-parse main)"
GIT_DIR="$D/other.git" GIT_INDEX_FILE="$D/index" expect_refused "an inherited GIT_DIR doesn't redirect the scan" \
  "home (tree at"

# The other variables that point git at other objects, refs or a namespace, each set for the script's run alone (the
# checks after it read the real repositories). sync_with <var=value>...: sync, with those in the script's environment.
sync_with() {
  OUT="$(cd "$W" && env "$@" bash "$SCRIPT" 2>&1)"
  STATUS=$?
}
# published_with <label> <var=value>...: the run succeeds and the remote branch is at the local tip.
published_with() {
  local label="$1"
  shift
  sync_with "$@"
  if [[ $STATUS -eq 0 && "$(remote_tip)" == "$(local_tip)" ]]; then
    pass "$label"
  else
    fail "$label" "exit $STATUS" "remote $(remote_tip), local $(local_tip)" "output: $OUT"
  fi
}
fresh object-dir
state decisions.md "clean"
mkdir -p "$D/empty-objects/info" "$D/empty-objects/pack"
published_with "an inherited GIT_OBJECT_DIRECTORY doesn't redirect the object reads" GIT_OBJECT_DIRECTORY="$D/empty-objects"
fresh common-dir
state decisions.md "clean"
git init -q --bare "$D/other.git"
published_with "an inherited GIT_COMMON_DIR doesn't redirect the ref reads" GIT_COMMON_DIR="$D/other.git"
fresh namespace
state decisions.md "clean"
published_with "an inherited GIT_NAMESPACE doesn't push into a namespace" GIT_NAMESPACE=elsewhere
fresh work-tree
state decisions.md "clean"
mkdir -p "$D/elsewhere"
published_with "an inherited GIT_WORK_TREE doesn't move the work tree" GIT_WORK_TREE="$D/elsewhere"
# git sets GIT_PREFIX for an alias or a hook and reads no inherited one to choose a repository or a path, so this case
# kills no mutant: dropping GIT_PREFIX from the script's unset passes it too. It stays to catch a git that starts to.
fresh prefix
state decisions.md "clean"
published_with "an inherited GIT_PREFIX changes nothing" GIT_PREFIX=sub/
# The same holds for GIT_INDEX_FILE: no git call the script makes reads the index (every scan reads a revision or a
# directory outside the repository), so a file that is no index changes nothing, and dropping GIT_INDEX_FILE from the
# script's unset passes this case and the suite. It stays to catch a script that starts to read the index.
fresh index-file
state decisions.md "clean"
printf 'not an index\n' > "$D/index"
published_with "an inherited GIT_INDEX_FILE that is no index changes nothing" GIT_INDEX_FILE="$D/index"
# G1 (Q37 B): an inherited GIT_SHALLOW_FILE naming the tip as shallow cuts the history the scan walks at the tip, so a
# secret in an earlier commit of the push would go unread: the scan would print "scan clean" over the tip's one blob.
fresh shallow-file
state decisions.md "$SECRET_PLANT"
state decisions.md "clean"
local_tip > "$D/shallow"
sync_with GIT_SHALLOW_FILE="$D/shallow"
if [[ $STATUS -ne 0 && $OUT == *"secret (pushed blobs)"* && $OUT != *"scan clean"* && -z "$(remote_tip)" ]]; then
  pass "an inherited GIT_SHALLOW_FILE doesn't hide an earlier commit's secret from the scan"
else
  fail "an inherited GIT_SHALLOW_FILE doesn't hide an earlier commit's secret from the scan" "exit $STATUS" \
    "remote: $(remote_tip)" "output: $OUT"
fi
# A blob only an alternate object store holds is missing from this clone, and a push can't send it: the scan must not
# read it from the alternate and pass.
fresh alternates
git init -q --bare "$D/alt.git"
alt_blob="$(printf 'clean\n' | git -C "$D/alt.git" hash-object -w --stdin)"
alt_tree="$(printf '100644 blob %s\tdecisions.md\n' "$alt_blob" | git -C "$W" mktree --missing)"
git -C "$W" update-ref refs/heads/squad-state "$(git -C "$W" commit-tree "$alt_tree" -m 'squad-state: initial import')"
sync_with GIT_ALTERNATE_OBJECT_DIRECTORIES="$D/alt.git/objects"
if [[ $STATUS -ne 0 && $OUT == *"missing"* && -z "$(remote_tip)" ]]; then
  pass "an inherited GIT_ALTERNATE_OBJECT_DIRECTORIES doesn't supply an object the clone lacks"
else
  fail "an inherited GIT_ALTERNATE_OBJECT_DIRECTORIES doesn't supply an object the clone lacks" "exit $STATUS" \
    "output: $OUT"
fi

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

fresh follow-tags # push.followTags would send a local annotated tag in the range, which no scan reads
state decisions.md "clean"
git -C "$W" config push.followTags true
git -C "$W" tag -a unscanned -m "a tag message no scan reads" "$(local_tip)"
expect_published "push.followTags set: the publish still succeeds"
if git -C "$O" rev-parse -q --verify refs/tags/unscanned > /dev/null; then
  fail "push.followTags set: no other tag reaches the remote" "refs/tags/unscanned is on the remote"
else
  pass "push.followTags set: no other tag reaches the remote"
fi

# G2 (Q27 A's R5): the push skips the pre-push gate (--no-verify; ADR 0019's exception to ADR 0009). Every other
# fixture's pre-push exits 0, so it can't tell. This one refuses every push and records that it ran: the publish must
# succeed, and the hook must not have run.
fresh no-verify
state decisions.md "clean"
printf '#!/bin/sh\ntouch %q\nexit 1\n' "$D/pre-push-ran" > "$W/.github/hooks/pre-push"
expect_published "with a tracked pre-push that refuses every push, a clean push still publishes (--no-verify)"
if [[ ! -e "$D/pre-push-ran" ]]; then
  pass "... and that pre-push never runs"
else
  fail "... and that pre-push never runs" "output: $OUT"
fi
# The fixture can tell: the same hook does stop a push that doesn't skip it.
if git -C "$W" push -q origin "$(local_tip):refs/heads/probe" 2> /dev/null || [[ ! -e "$D/pre-push-ran" ]]; then
  fail "... and the same hook refuses a push that doesn't skip it, so the case can tell"
else
  pass "... and the same hook refuses a push that doesn't skip it, so the case can tell"
fi

fresh allowed
state decisions.md "mail 1+k@users.noreply.github.com, see ~/notes and /home/runner/work, a@example.com"
expect_published "noreply and example addresses, ~/ and /home/runner paths are allowed"

# Every alternative of the token and secret patterns, and each quantifier at n-1 and n, from parts. scan_case <label>
# <refuse | clean> <content>: --scan-only on one commit holding <content>.
rep() {
  local s='' i
  for ((i = 0; i < $2; i++)); do s+=$1; done
  printf '%s' "$s"
}
scan_case() {
  fresh "scan-$((N + 1))"
  state decisions.md "$3"
  if [[ $2 == refuse ]]; then
    expect_refused "$1 refuses" "(tree at" --scan-only
  else
    sync --scan-only
    if [[ $STATUS -eq 0 ]]; then pass "$1 passes"; else fail "$1 passes" "exit $STATUS" "output: $OUT"; fi
  fi
}
for p in ghp gho ghu ghs ghr; do scan_case "${p}_ with 36 characters" refuse "${p}""_$(rep a 36)"; done
scan_case "ghp_ with 35 characters" clean "ghp""_$(rep a 35)"
scan_case "github_pat_ with 22 characters" refuse "github""_pat_$(rep a 22)"
scan_case "github_pat_ with 21 characters" clean "github""_pat_$(rep a 21)"
scan_case "AKIA with 16 characters" refuse "AK""IA$(rep A 16)"
scan_case "AKIA with 15 characters" clean "AK""IA$(rep A 15)"
scan_case "a private key header" refuse "-----BEGIN RSA PRIV""ATE KEY-----"
scan_case "a bare private key header" refuse "-----BEGIN PRIV""ATE KEY-----"
scan_case "a public key header" clean "-----BEGIN PUBLIC KEY-----"
scan_case "sk-ant- with 20 characters" refuse "sk-""ant-$(rep a 20)"
scan_case "sk-ant- with 19 characters" clean "sk-""ant-$(rep a 19)"
for p in a b p r s; do scan_case "xox$p- with 10 characters" refuse "xo""x$p-$(rep a 10)"; done
scan_case "xoxb- with 9 characters" clean "xo""xb-$(rep a 9)"
# Each member of each token's character class, and both ends of each of its ranges, as the whole fill: a class that
# loses a member or shrinks a range lets a real token through. (The cases above fill with a, or A for AKIA.)
for c in A Z z 0 9 1; do scan_case "ghp_ filled with $c" refuse "ghp""_$(rep "$c" 36)"; done
for c in A Z z 0 9 1 _; do scan_case "github_pat_ filled with $c" refuse "github""_pat_$(rep "$c" 22)"; done
for c in Z 0 9 1; do scan_case "AKIA filled with $c" refuse "AK""IA$(rep "$c" 16)"; done
for c in A Z z 0 9 1 _ -; do scan_case "sk-ant- filled with $c" refuse "sk-""ant-$(rep "$c" 20)"; done
for c in A Z z 0 9 1 -; do scan_case "xoxb- filled with $c" refuse "xo""xb-$(rep "$c" 10)"; done
scan_case "api_key with 8 characters" refuse "api""_key = $(rep a 8)"
scan_case "apikey with 8 characters" refuse "api""key = $(rep a 8)"
scan_case "apikey with 7 characters" clean "api""key = $(rep a 7)"
scan_case "PASSWORD: with 8 characters" refuse "PASS""WORD: $(rep a 8)"
scan_case "clientsecret= with 8 characters" refuse "client""secret=$(rep a 8)"
# Quoted keys and other separators: an app's secrets file, YAML and prose.
scan_case "a quoted JSON ClientSecret key" refuse '{"Auth0:Client''Secret": "'"$(rep a 8)"'"}'
scan_case "a quoted JSON password key" refuse '{"pass''word": "'"$(rep a 8)"'"}'
scan_case "a single-quoted api_key key" refuse "{'api""_key': '$(rep a 8)'}"
scan_case "client-secret: in YAML" refuse "client-""secret: $(rep a 8)"
scan_case "Client Secret: in prose" refuse "Client ""Secret: $(rep a 8)"
# What the floor of 8 counts: one unbroken run of characters that aren't white space, starting straight after the
# separator and any white space that follows it (the cases for white space inside a value are further down). The
# pattern's opening quote is optional, so the run can start at it: both quotes of a quoted value and a punctuation
# mark straight after a value are each one of the 8 (R52).
scan_case "a quoted value of 6 characters, 8 with its quotes" refuse "pass""word: \"$(rep 1 6)\""
scan_case "a quoted value of 5 characters, 7 with its quotes" clean "pass""word: \"$(rep 1 5)\""
scan_case "a value of 7 characters and a semicolon" refuse "pass""word=$(rep 1 7);"
scan_case "a value of 6 characters and a semicolon" clean "pass""word=$(rep 1 6);"
# A signed web token: three base64url parts, the first two starting as an encoded JSON object does. Each part at 9, 10
# and 11 characters, and each class's members.
jwt() { printf '%s.%s.%s' "ey""J$(rep "${4:-a}" "$1")" "ey""J$(rep "${4:-a}" "$2")" "$(rep "${4:-a}" "$3")"; }
scan_case "a web token with parts of 10, 10 and 10 characters" refuse "token $(jwt 10 10 10)"
scan_case "a web token with parts of 11, 11 and 11 characters" refuse "token $(jwt 11 11 11)"
scan_case "a web token whose first part has 9 characters" clean "token $(jwt 9 10 10)"
scan_case "a web token whose second part has 9 characters" clean "token $(jwt 10 9 10)"
scan_case "a web token whose third part has 9 characters" clean "token $(jwt 10 10 9)"
scan_case "two web token parts and no third" clean "token ey""J$(rep a 10).ey""J$(rep a 10)"
for c in A Z z 0 9 _ -; do scan_case "a web token filled with $c" refuse "token $(jwt 10 10 10 "$c")"; done
# A bearer credential: the word, in any case, white space, and 20 characters or more of a token's alphabet.
scan_case "Bearer with 20 characters" refuse "Authorization: Bear""er $(rep a 20)"
scan_case "Bearer with 21 characters" refuse "Authorization: Bear""er $(rep a 21)"
scan_case "Bearer with 19 characters" clean "Authorization: Bear""er $(rep a 19)"
scan_case "bearer in lower case" refuse "bear""er $(rep a 20)"
scan_case "BEARER in upper case" refuse "BEAR""ER $(rep a 20)"
scan_case "Bearer, a tab and 20 characters" refuse "Bear""er"$'\t'"$(rep a 20)"
scan_case "Bearer with no space before 20 characters" clean "Bear""er$(rep a 20)"
scan_case "Bearer in prose" clean "a Bear""er token is sent with each request to the Management API"
for c in A Z z 0 9 . _ '~' + / -; do scan_case "Bearer filled with $c" refuse "Bear""er $(rep "$c" 20)"; done
# The other names a secret is kept under, each with 7, 8 and 9 characters after it.
for kw in passwd secret_key secretkey "secret key" access_key "access-key" private_key access_token auth_token \
  refresh_token bearer_token api_token "refresh token" connection_string "connection string" ConnectionString; do
  scan_case "$kw with 8 characters" refuse "$kw = $(rep a 8)"
  scan_case "$kw with 9 characters" refuse "$kw: $(rep a 9)"
  scan_case "$kw with 7 characters" clean "$kw = $(rep a 7)"
done
scan_case "token and key alone, which name nothing" clean "token = $(rep a 8), key = $(rep a 8), string: $(rep a 8)"
# The names this repository's own credentials are kept under in an environment: upper case, ending in _TOKEN or
# _SECRET, whatever comes before, then = or : and 8 characters or more.
for name in "AUTH0_MGMT_TOK""EN" "GH_TOK""EN" "SQUAD_SIGNING_SEC""RET" "X_SEC""RET"; do
  scan_case "$name= with 8 characters" refuse "$name=$(rep a 8)"
  scan_case "$name: with 9 characters" refuse "$name: $(rep a 9)"
  scan_case "$name= with 7 characters" clean "$name=$(rep a 7)"
done
scan_case "an exported _TOKEN name with a quoted value" refuse "export AUTH0_MGMT_TOK""EN=\"$(rep a 8)\""
scan_case "a _TOKEN name with no = or : after it" clean "AUTH0_MGMT_TOK""EN is rotated weekly by the owner"
scan_case "a name that goes on after _TOKEN" clean "AUTH0_MGMT_TOK""EN_TTL=$(rep 1 8)"
scan_case "a name that goes on after _SECRET" clean "SQUAD_SEC""RETS=$(rep a 8)"
scan_case "TOKEN and SECRET with nothing before them" clean "TOK""EN=$(rep a 8) SEC""RET=$(rep a 8)"
scan_case "a lower-case name ending in _token" clean "mgmt_tok""en=$(rep a 8)"
# A Basic credential: the word, in any case, white space, and a base64 run of 16 characters or more.
scan_case "Basic with 16 characters" refuse "Authorization: Bas""ic $(rep a 16)"
scan_case "Basic with 17 characters" refuse "Authorization: Bas""ic $(rep a 17)"
scan_case "Basic with 15 characters" clean "Authorization: Bas""ic $(rep a 15)"
scan_case "Basic with no Authorization before it" refuse "Bas""ic $(rep a 16)"
scan_case "basic in lower case" refuse "bas""ic $(rep a 16)"
scan_case "BASIC in upper case" refuse "BAS""IC $(rep a 16)"
scan_case "Basic, a tab and 16 characters" refuse "Bas""ic"$'\t'"$(rep a 16)"
scan_case "Basic with no space before 16 characters" clean "Bas""ic$(rep a 16)"
scan_case "Basic in prose" clean "Bas""ic authentication is off for the Management API"
scan_case "Basic before 16 characters that a hyphen splits" clean "Bas""ic $(rep a 8)-$(rep a 8)"
for c in A Z z 0 9 + /; do scan_case "Basic filled with $c" refuse "Bas""ic $(rep "$c" 16)"; done
scan_case "/home/user/ and /home/u/" clean "see /home/user/x and /home/u/y"
scan_case "a home directory named users" refuse "see /home""/users/x"

# \w in HOME_PATH_PATTERN is Unicode only in a UTF-8 locale; the script picks one whatever the caller's is.
fresh locale-c
state decisions.md "see /home""/"$'\xc3\x89'"mile/x"
LC_ALL=C expect_refused "a non-ASCII home path refuses under LC_ALL=C" "home (tree at" --scan-only
fresh locale-c-history
state decisions.md "see /home""/"$'\xc3\x89'"mile/x"
state decisions.md "clean"
LC_ALL=C expect_refused "a non-ASCII home path only in history refuses under LC_ALL=C" "home (pushed blobs)" --scan-only
fresh invalid-utf8
state decisions.md "caf"$'\xe9'$'\n'"$HOME_PLANT"
expect_refused "a home path on the line after an invalid UTF-8 byte refuses" "home (tree at" --scan-only
fresh invalid-utf8-line
state decisions.md "caf"$'\xe9'" $HOME_PLANT"
expect_refused "a home path on the same line as an invalid UTF-8 byte refuses" "home (tree at" --scan-only
# In a UTF-8 locale an invalid byte matches nothing, so \w can't take it as the name's first character; the byte scan
# (a C locale, /home/ then any byte above 0x7f) does, in each of the three places.
INVALID_HOME="see /home""/"$'\xe9'"mile/x"
fresh invalid-utf8-name
state decisions.md "$INVALID_HOME"
expect_refused "a home directory whose name starts with an invalid UTF-8 byte refuses" "home (tree at" --scan-only
# The byte range's two ends: 0x80, the first byte that isn't ASCII, and 0xff, the last.
fresh invalid-utf8-x80
state decisions.md "see /home""/"$'\x80'"mile/x"
expect_refused "... 0x80, the lowest such byte, too" "home (tree at" --scan-only
fresh invalid-utf8-xff
state decisions.md "see /home""/"$'\xff'"mile/x"
expect_refused "... and 0xff, the highest" "home (tree at" --scan-only
fresh invalid-utf8-history
state decisions.md "$INVALID_HOME"
state decisions.md "clean"
expect_refused "... and only in history" "home (pushed blobs)" --scan-only
# commit-tree would re-encode the byte as Latin-1 into valid UTF-8, so the commit object is written whole.
fresh invalid-utf8-message
state decisions.md "clean"
raw="$(printf 'tree %s\nauthor k <%s> 0 +0000\ncommitter k <%s> 0 +0000\n\n%s\n' \
  "$(git -C "$W" rev-parse 'squad-state^{tree}')" "$NOREPLY" "$NOREPLY" "$INVALID_HOME" \
  | git -C "$W" hash-object -t commit -w --stdin)"
git -C "$W" update-ref refs/heads/squad-state "$raw"
expect_refused "... and only in a commit message" "(messages, names, paths)" --scan-only
scan_case "/home/runner/ and /home/u/ followed by a non-ASCII byte" clean \
  "see /home/runner/caf"$'\xe9'" and /home/u/"$'\xe9'"x"
# An exempt name followed at once by a non-ASCII byte: in the UTF-8 locale the invalid byte ends the exemption's word,
# so the home pattern takes the name for runner, user or u. The byte scan reads past the ASCII name characters.
for name in u user username runner alice; do
  scan_case "/home/$name followed by an invalid UTF-8 byte" refuse "see /home""/$name"$'\xe9'"/x"
done
# 0x7f, the last ASCII byte, is no name character, and the byte scan starts at 0x80.
scan_case "/home/ followed by 0x7f" clean "see /home""/"$'\x7f'"x"
# Three more shapes the scan passes, which ADR 0019 lists among its known limits. The scan reads a line at a time, so
# a value on the line after its name and separator is not that name's value.
scan_case "a value on the line after its name" clean "pass""word:"$'\n'"$(rep a 20)"
scan_case "a bearer credential on the line after Bearer" clean "Authorization: Bear""er"$'\n'"$(rep a 20)"
scan_case "a Basic credential on the line after Basic" clean "Authorization: Bas""ic"$'\n'"$(rep a 16)"
# A name that isn't on the list at all, with a separator and a long value.
scan_case "a bare secret: with 20 characters" clean "sec""ret: $(rep a 20)"
scan_case "a bare token: with 20 characters" clean "tok""en: $(rep a 20)"
scan_case "passphrase= with 20 characters" clean "pass""phrase=$(rep a 20)"
# A byte that isn't valid UTF-8 where a pattern needs a character. In the UTF-8 locale it matches nothing, so no
# pattern matches across it, and only the home pattern has a byte scan: after a secret's separator, after a bearer
# credential's white space, and before an address's @.
scan_case "a secret's value after an invalid UTF-8 byte" clean "pass""word="$'\xff'"$(rep a 20)"
scan_case "a bearer credential after an invalid UTF-8 byte" clean "Bear""er "$'\xff'"$(rep a 20)"
scan_case "an address with an invalid UTF-8 byte before its @" clean "write to bob"$'\xff'"@""corp.io"
# White space inside a value, which ADR 0019 lists among its known limits. The 8 after a name are one unbroken run of
# characters that aren't white space, starting straight after the separator and its white space: white space ends the
# run, and nothing after it is counted. The run at 7, 8 and 9, with more of the value after a space.
scan_case "a first word of 7 characters, a space and 20 more" clean "pass""word: $(rep a 7) $(rep b 20)"
scan_case "a first word of 8 characters, a space and 20 more" refuse "pass""word: $(rep a 8) $(rep b 20)"
scan_case "a first word of 9 characters, a space and 20 more" refuse "pass""word: $(rep a 9) $(rep b 20)"
scan_case "a first word of 7 characters, a tab and 20 more" clean "pass""word=$(rep a 7)"$'\t'"$(rep b 20)"
scan_case "a passphrase of four words of 7, 5, 7 and 6 characters" clean \
  "pass""word: $(rep a 7) $(rep b 5) $(rep c 7) $(rep d 6)"
scan_case "a word of 2 characters before a value of 20" clean "pass""word: is $(rep a 20)"
# The opening quote is the run's first character.
scan_case "a quote, a first word of 6 characters, a space and 20 more" clean "pass""word: \"$(rep a 6) $(rep b 20)\""
scan_case "a quote, a first word of 7 characters, a space and 20 more" refuse "pass""word: \"$(rep a 7) $(rep b 20)\""
scan_case "a quote, a space and a value of 20" clean "pass""word: \" $(rep a 20)\""
# The 20 after Bearer and the 16 after Basic are each one unbroken run of the pattern's own characters, starting
# straight after the white space: a space, a quote or any other character outside the set ends the run.
scan_case "Bearer, 19 characters, a space and 20 more" clean "Bear""er $(rep a 19) $(rep b 20)"
scan_case "Bearer, 20 characters, a space and 5 more" refuse "Bear""er $(rep a 20) $(rep b 5)"
scan_case "Bearer, 19 characters, = and 20 more" clean "Bear""er $(rep a 19)=$(rep b 20)"
scan_case "Bearer and a quoted credential of 20 characters" clean "Bear""er \"$(rep a 20)\""
scan_case "Bearer, a word of 2 characters and a credential of 20" clean "Bear""er is $(rep a 20)"
scan_case "Basic, 15 characters, a space and 16 more" clean "Bas""ic $(rep a 15) $(rep b 16)"
scan_case "Basic, 16 characters, a space and 5 more" refuse "Bas""ic $(rep a 16) $(rep b 5)"
scan_case "Basic and a quoted credential of 16 characters" clean "Bas""ic \"$(rep a 16)\""
scan_case "Basic, a word of 2 characters and a credential of 16" clean "Bas""ic is $(rep a 16)"
# The run's letters and digits are ASCII: a letter outside ASCII ends the run like any other character outside the set.
scan_case "Bearer, 10 characters, a non-ASCII letter and 19 more" clean "Bear""er $(rep a 10)é$(rep b 19)"
scan_case "Bearer, 20 characters and a non-ASCII letter" refuse "Bear""er $(rep a 20)é"
scan_case "Basic, 8 characters, a non-ASCII letter and 15 more" clean "Bas""ic $(rep a 8)é$(rep b 15)"
scan_case "Basic, 16 characters and a non-ASCII letter" refuse "Bas""ic $(rep a 16)é"
# Between a name and its separator, which ADR 0019 lists among its known limits: the separator comes straight after
# the name, with at most one quote and then white space between them. Anything else there, and the name has no
# separator.
scan_case "a name, a quote, a space and the separator" refuse "pass""word\" : $(rep a 8)"
scan_case "a _TOKEN name, a quote, a space and the separator" refuse "AUTH0_MGMT_TOK""EN' = $(rep a 8)"
scan_case "a name in Markdown emphasis before the separator" clean "**pass""word**: $(rep a 20)"
scan_case "a name in backticks before a colon" clean "\`pass""word\`: $(rep a 20)"
scan_case "a _TOKEN name in backticks before =" clean "\`AUTH0_MGMT_TOK""EN\` = $(rep a 20)"
scan_case "a bracketed word between the name and the separator" clean "pass""word (prod): $(rep a 20)"
scan_case "two words between the name and the separator" clean "pass""word for db: $(rep a 20)"
scan_case "a bracket between the name and the separator" clean "pass""word]: $(rep a 20)"
scan_case "two quotes between the name and the separator" clean "pass""word\"\": $(rep a 20)"
scan_case "white space and then a quote before the separator" clean "pass""word \": $(rep a 20)"
# The state files' own label form: the emphasis that closes after the colon is a short word before the value.
scan_case "a label in Markdown emphasis closed after its colon" clean "**Pass""word:** $(rep a 20)"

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

# Every commit in the range, not the tip: each plant sits in an earlier commit, under a clean tip.
fresh path-history # S1-paths
state "bob@""corp.io.md" "x"
clean="$(printf 'clean' | git -C "$W" hash-object -w --stdin)"
tree="$(printf '100644 blob %s\tdecisions.md\n' "$clean" | git -C "$W" mktree)"
git -C "$W" update-ref refs/heads/squad-state "$(git -C "$W" commit-tree "$tree" -p "$(local_tip)" -m "drop it")"
state decisions.md "clean 2"
expect_refused "an address in a path name only an earlier commit has refuses (S1)" "(messages, names, paths)"

fresh message-history
state decisions.md "a" "merged by hand on $HOME_PLANT"
state decisions.md "b"
expect_refused "a home path in an earlier commit's message refuses" "(messages, names, paths)"

fresh name-history
GIT_COMMITTER_NAME="$TOKEN_PLANT" state decisions.md "a"
state decisions.md "b"
expect_refused "a token in an earlier commit's committer name refuses" "(messages, names, paths)"

fresh author-history
GIT_AUTHOR_EMAIL="k@""example.com" state decisions.md "a"
state decisions.md "b"
expect_refused "an earlier commit authored without a noreply address refuses" "noreply"

# What the push sends is the raw commit object, not git log's rendering of it.
fresh raw-header
state decisions.md "clean"
raw="$(git -C "$W" cat-file commit "$(local_tip)")"
extra="${raw%%$'\n\n'*}"$'\n'"x-note $HOME_PLANT"$'\n\n'"${raw#*$'\n\n'}"
git -C "$W" update-ref refs/heads/squad-state "$(printf '%s\n' "$extra" | git -C "$W" hash-object --literally -t commit -w --stdin)"
expect_refused "a home path in an extra commit header refuses" "(messages, names, paths)"

fresh log-encoding
state decisions.md "clean" "merged by hand on $HOME_PLANT"
git -C "$W" config i18n.logOutputEncoding UTF-16
expect_refused "i18n.logOutputEncoding can't re-encode a message past the scan" "(messages, names, paths)"

# ── Identities ───────────────────────────────────────────────────────────────

# The raw commits are scanned for addresses too, so these use ones the allowlist passes: only the noreply check,
# and its anchors, can refuse them.
fresh author
state decisions.md "a"
GIT_AUTHOR_EMAIL="k@""example.com" state decisions.md "b"
expect_refused "a commit authored without a noreply address refuses" "noreply"

fresh committer
state decisions.md "a"
GIT_COMMITTER_EMAIL="k@""example.com" state decisions.md "b"
expect_refused "a commit committed without a noreply address refuses" "noreply"

fresh anchor # M-id-anchor
GIT_AUTHOR_EMAIL="1+k@users.noreply.github.com"".example.com" state decisions.md "a"
expect_refused "an address that only starts like a noreply one refuses (M-id-anchor)" "noreply"

fresh anchor-start # M-id-anchor
GIT_COMMITTER_EMAIL="x!""1+k@users.noreply.github.com" state decisions.md "a"
expect_refused "an address that only ends like a noreply one refuses (M-id-anchor)" "noreply"

# The addresses checked are the ones in the commit objects, which is what a push sends: no mailmap rewrites them. A
# mailmap that maps an address to a noreply one must not pass a commit that holds the first.
# These two cases pin the format and the flag together, not each alone: the sync reads %ae and %ce, which git never
# maps, beside --no-mailmap. A mutant that drops only the flag survives and is equivalent; one that reads the mapped
# %aE and %cE is killed here, with or without the flag (in git 2.56 the flag doesn't stop those two).
fresh mailmap
state decisions.md "a"
GIT_AUTHOR_EMAIL="k@""example.com" state decisions.md "b"
printf '<%s> <k@%s>\n' "$NOREPLY" "example.com" > "$W/.mailmap"
git -C "$W" config log.mailmap true
expect_refused "a .mailmap that maps an author's address to a noreply one doesn't pass the commit" "noreply"
fresh mailmap-file
state decisions.md "a"
GIT_COMMITTER_EMAIL="k@""example.com" state decisions.md "b"
printf '<%s> <k@%s>\n' "$NOREPLY" "example.com" > "$D/map"
git -C "$W" config mailmap.file "$D/map"
git -C "$W" config log.mailmap true
expect_refused "a mailmap.file that maps a committer's address to a noreply one doesn't pass the commit" "noreply"
# log.showSignature prints a line about a signed commit's signature among the addresses, which then aren't addresses:
# a signed commit would refuse for no fault of its own. It takes a signed commit to see, so it takes ssh-keygen, and a
# git that signs with an ssh key (gpg.format=ssh, git 2.34). Where the case is skipped, nothing in this suite fails
# without -c log.showSignature=false in the sync, and the skip line says so.
git_version="$(git version)"
git_version="${git_version#git version }"
IFS=. read -r git_major git_minor _ <<< "$git_version"
if ! [[ $git_major =~ ^[0-9]+$ && $git_minor =~ ^[0-9]+$ ]] || ((git_major < 2 || (git_major == 2 && git_minor < 34))); then
  echo "skip - git $git_version can't sign with an ssh key (that takes 2.34), so the log.showSignature case can't be" \
    "set up: nothing here pins the sync's log.showSignature=false"
elif command -v ssh-keygen > /dev/null 2>&1 && ssh-keygen -q -t ed25519 -N '' -f "$WORK/signing-key" < /dev/null > /dev/null 2>&1; then
  fresh show-signature
  state decisions.md "clean"
  signed="$(git -C "$W" -c gpg.format=ssh -c user.signingkey="$WORK/signing-key.pub" commit-tree -S \
    "$(git -C "$W" rev-parse 'squad-state^{tree}')" -p "$(local_tip)" -m "signed")"
  git -C "$W" update-ref refs/heads/squad-state "$signed"
  git -C "$W" config log.showSignature true
  shown="$(git -C "$W" log --format='%ae' squad-state 2> /dev/null | head -1)"
  expect_published "log.showSignature in the clone's config puts no signature lines among a signed commit's addresses"
  if [[ -n $signed && $shown != *@* ]]; then
    pass "... and git log there does print one, so the case can tell"
  else
    fail "... and git log there does print one, so the case can tell" "signed: $signed" "first line: $shown"
  fi
else
  echo "skip - no ssh-keygen here to sign a commit with, so the log.showSignature case can't be set up:" \
    "nothing here pins the sync's log.showSignature=false"
fi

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

# scripts/check-git-hooks.sh stays silent in a Claude Code cloud session and in GitHub Actions. That exemption is the
# warning's alone (ADR 0019): the guard reads neither variable, so the sync refuses there as anywhere.
fresh hooks-cloud
state decisions.md "clean"
printf '#!/bin/sh\n%s\nsquad sync\n' "$MARK" > "$W/.git/hooks/pre-push"
CLAUDE_CODE_REMOTE=true GITHUB_ACTIONS=true expect_refused \
  "a marker refuses with CLAUDE_CODE_REMOTE and GITHUB_ACTIONS set" "Squad sync hook found"
fresh hooks-cloud-off
state decisions.md "clean"
git -C "$W" config --unset core.hooksPath
CLAUDE_CODE_REMOTE=true GITHUB_ACTIONS=true expect_refused \
  "core.hooksPath unset refuses with CLAUDE_CODE_REMOTE and GITHUB_ACTIONS set" "git runs hooks from"

fresh hooks-tracked
state decisions.md "clean"
printf '\n%s\n' "$MARK" >> "$W/.github/hooks/pre-push"
expect_refused "a marker in .github/hooks refuses" "Squad sync hook found"

fresh hooks-noglob # a caller's SHELLOPTS=noglob would leave the walk's patterns literal and every entry skipped
state decisions.md "clean"
printf '#!/bin/sh\n%s\nsquad sync\n' "$MARK" > "$W/.git/hooks/pre-push"
SYNC_ENV=SHELLOPTS=noglob expect_refused "a marker refuses with SHELLOPTS=noglob from the caller" "Squad sync hook found"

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
