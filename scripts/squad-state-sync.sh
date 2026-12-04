#!/usr/bin/env bash
# The only way squad-state reaches a remote (#316; design revision 3, §2; ADR 0019). It scans everything a push of the
# local squad-state branch would publish, and pushes only the commit it scanned, as a fast-forward, with a reviewed tag.
#
#   0. Refuse unless the hooks directory git uses is .github/hooks and no Squad sync hook can run (hooks_problem).
#   1. Refuse any squad-state/* sub-branch, here or on the remote.
#   2. Resolve the local tip once (SHA), and the remote's (BASE, empty on a first push). The remote tip must be here
#      and an ancestor of SHA, so the push is a fast-forward the lease then holds.
#   3. List every object in SHA ^BASE. A missing one refuses. Every blob is written out, and their count is checked.
#   4. Write what a push publishes besides content: every commit object in the range as git stores it (its headers,
#      names and message, which git log would re-encode or leave out), and every path name in every commit in the
#      range (git ls-tree -r per commit, S1; rev-list --objects names a blob once, and not at all when the remote
#      already has it).
#   5. Scan the tree at SHA, the blobs and the names with git grep -a -P for each pattern: a home path, an address
#      outside the allowlist, a token, a secret, and a second home scan, for a name holding a byte that isn't valid
#      UTF-8 (HOME_BYTE_RE). Exit 1 passes; a match or a grep that couldn't run refuses. Then any blob holding a NUL
#      byte refuses, and so does any author or committer address that isn't a GitHub noreply one.
#   6. --scan-only stops here. Otherwise push SHA to the branch, with a lease on BASE, and a reviewed tag, atomically,
#      and check that the remote has the tag at SHA and the branch at SHA. A branch that has moved on since (another
#      clone pushed on top) ends the run with an error that says SHA was published and what this run didn't scan.
#
# Every git read runs with GIT_NO_REPLACE_OBJECTS=1 (S2): a replace ref would show the scans an object pack-objects
# doesn't send. The variables that would point git at another repository are unset, and so is CDPATH. The scans run in
# a UTF-8 locale, whatever the caller's: \w in the home pattern is Unicode only there, as in CI's pin. The one
# exception is the second home scan, which runs in the C locale so it reads bytes. The home and email patterns are the
# ones .github/ci/tests/config-pins.test.sh pins the repository with: each is read from its one assignment line there,
# and the script refuses if it can't read exactly one. Output names a pattern and a place, never the text that matched.
#
# The push skips the pre-push gate (--no-verify), which ADR 0009 otherwise forbids: the gate refuses the squad-state
# branch name and builds and tests the code, which a state-only push doesn't touch. ADR 0019 records the exception and
# what stands in for the gate: this script's scans, hooks_problem and the leased, atomic push.
#
# Usage: scripts/squad-state-sync.sh [--scan-only] [<remote>]   (remote defaults to origin)
set -uo pipefail
export GIT_NO_REPLACE_OBJECTS=1
unset GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_COMMON_DIR GIT_PREFIX GIT_OBJECT_DIRECTORY \
  GIT_ALTERNATE_OBJECT_DIRECTORIES GIT_NAMESPACE GIT_SHALLOW_FILE CDPATH

die() {
  echo "squad-state-sync: $*" >&2
  exit 1
}

usage() { die "usage: squad-state-sync.sh [--scan-only] [<remote>]"; }
SCAN_ONLY=
if [[ ${1-} == --scan-only ]]; then
  SCAN_ONLY=1
  shift
fi
(($# <= 1)) || usage
REMOTE="${1-origin}"
[[ -n $REMOTE && $REMOTE != -* ]] || usage

here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)" || die "can't find the script's own directory"
# shellcheck source=/dev/null
. "$here/lib/squad-hooks-guard.sh" || die "can't load $here/lib/squad-hooks-guard.sh"

# 0. Hooks first: a Squad sync hook could push squad-state unscanned behind this script's back.
why="$(hooks_problem)" || die "hooks: ${why//$'\n'/; }"
top="$(git rev-parse --show-toplevel)" || die "can't find the work tree"
cd "$top" || die "can't enter the work tree $top"

# pin <name>: the pattern in <name>'s one single-quoted assignment line in config-pins.test.sh.
pins="$here/../.github/ci/tests/config-pins.test.sh"
pin() {
  local lines
  lines="$(sed -n "s/^$1='\(.*\)'\$/\1/p" "$pins" 2> /dev/null)"
  [[ -n $lines && $lines != *$'\n'* ]] || die "can't read exactly one $1 from $pins"
  printf '%s' "$lines"
}
EMAIL_RE="$(pin EMAIL_OUTSIDE_ALLOWLIST)" || exit 1
HOME_RE="$(pin HOME_PATH_PATTERN)" || exit 1
TOKEN_RE='(?:gh[pousr]_[A-Za-z0-9]{36}|github_pat_[A-Za-z0-9_]{22,}|AKIA[0-9A-Z]{16}|-----BEGIN [A-Z ]*PRIVATE KEY-----|sk-ant-[A-Za-z0-9_-]{20,}|xox[abprs]-[A-Za-z0-9-]{10,}|eyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}|(?i:bearer)\s+[A-Za-z0-9._~+/-]{20,}|(?i:basic)\s+[A-Za-z0-9+/]{16,})'
SECRET_RE='(?i)(?:client[_ -]?secret|api[_ -]?key|password|passwd|secret[_ -]?key|access[_ -]?key|private[_ -]?key|(?:access|auth|refresh|bearer|api)[_ -]?token|connection[_ -]?string|(?-i:_(?:TOKEN|SECRET)))[\x22\x27]?\s*[:=]\s*[\x22\x27]?\S{8,}'
# A home directory name holding a byte that isn't valid UTF-8, which no pattern matches in the UTF-8 locale: \w can't
# take it as the name's first character, and after an exempt name (/home/user then the byte) the home pattern sees the
# name end there. Run in the C locale, where the pattern reads bytes and \w is ASCII: /home/, any ASCII name
# characters, then a byte above 0x7f. A slash ends the run, so /home/runner/caf followed by such a byte passes.
HOME_BYTE_RE='/home/\w*[\x80-\xff]'
NAMES=(home home email token secret)
PATTERNS=("$HOME_RE" "$HOME_BYTE_RE" "$EMAIL_RE" "$TOKEN_RE" "$SECRET_RE")
BYTES=('' 1 '' '' '')

# 1. Sub-branches: Squad's per-agent layout, which this backend doesn't use and the scan doesn't cover.
locals="$(git for-each-ref --format='%(refname)' 'refs/heads/squad-state/')" || die "for-each-ref failed"
[[ -z $locals ]] || die "a local squad-state/* sub-branch exists: $(tr '\n' ' ' <<< "$locals")"

# remote_ref <ref>: the remote's id for exactly <ref>, or nothing. ls-remote matches its pattern as a path tail, so
# refs/heads/a/refs/heads/squad-state matches it too: only the line naming <ref> itself counts.
remote_ref() {
  local out
  out="$(git ls-remote "$REMOTE" "$1")" || die "git ls-remote $REMOTE failed"
  awk -F'\t' -v r="$1" '$2 == r { print $1 }' <<< "$out" || die "awk failed reading $REMOTE's $1"
}

# 2. One SHA, read once: the push sends this commit whatever the branch does meanwhile.
SHA="$(git rev-parse --verify -q 'refs/heads/squad-state^{commit}')" || die "no local squad-state branch"
BASE="$(remote_ref refs/heads/squad-state)" || exit 1
out="$(git ls-remote "$REMOTE" 'refs/heads/squad-state/*')" || die "git ls-remote $REMOTE failed"
# The same path-tail match: only a ref under refs/heads/squad-state/ itself is a sub-branch.
subs="$(awk -F'\t' 'index($2, "refs/heads/squad-state/") == 1 { print $2 }' <<< "$out")" \
  || die "awk failed reading $REMOTE's squad-state/* refs"
[[ -z $subs ]] || die "the remote has a squad-state/* sub-branch: $(tr '\n' ' ' <<< "$subs")"
if [[ -n $BASE ]]; then
  git cat-file -e "$BASE^{commit}" 2> /dev/null || die "the remote's squad-state, $BASE, isn't here: fetch it first"
  git merge-base --is-ancestor "$BASE" "$SHA" || die "squad-state diverged from $REMOTE: merge it by hand"
  if [[ $SHA == "$BASE" ]]; then
    echo "nothing to publish: $REMOTE's squad-state is at $SHA"
    exit 0
  fi
  RANGE=("$SHA" "^$BASE")
else
  RANGE=("$SHA")
fi

work="$(mktemp -d)" || die "mktemp failed"
trap 'rm -rf "$work"' EXIT
mkdir "$work/blobs" "$work/meta" || die "mkdir in $work failed"

# 3. Every object the push sends, and every blob's content (history, not just the tip). --missing=print lists a
# missing object as ?<id> rather than stopping, so batch-check reports it and the one check below names it.
git rev-list --objects --missing=print "${RANGE[@]}" > "$work/objects" || die "git rev-list failed"
cut -d' ' -f1 "$work/objects" | git cat-file --batch-check='%(objecttype) %(objectname)' > "$work/types" \
  || die "git cat-file --batch-check failed"
nblobs=0
while read -r type id; do
  # batch-check prints "<id> missing" for an object it can't find.
  [[ $id != missing ]] || die "an object in the push range is missing: $type"
  [[ $type == blob ]] || continue
  git cat-file blob "$id" > "$work/blobs/$id" || die "git cat-file blob $id failed"
  nblobs=$((nblobs + 1))
done < "$work/types"
written="$(find "$work/blobs" -type f | wc -l)"
[[ $written -eq $nblobs ]] || die "the extracted blob count ($written) doesn't match the object list ($nblobs)"

# 4. Every commit object as stored, and every path name in every commit in the range (S1). cat-file prints the raw
# object: no encoding setting re-encodes it, and no header is left out.
commits="$(git rev-list "${RANGE[@]}")" || die "git rev-list failed"
: > "$work/meta/commits"
: > "$work/meta/paths"
while read -r c; do
  git cat-file commit "$c" >> "$work/meta/commits" || die "git cat-file commit $c failed"
  git ls-tree -r -t -z --full-tree --name-only "$c" | tr '\0' '\n' >> "$work/meta/paths"
  [[ ${PIPESTATUS[0]} -eq 0 ]] || die "git ls-tree $c failed"
done <<< "$commits"

# The scans' locale: the first UTF-8 one in which git grep -P itself reads a non-ASCII letter as \w.
printf '\303\211\n' > "$work/probe"
SCAN_LC=
for loc in C.UTF-8 C.utf8 en_US.UTF-8 en_US.utf8; do
  if LC_ALL=$loc git -C "$work" grep --no-index -q -P -e '^\w$' -- probe 2> /dev/null; then
    SCAN_LC=$loc
    break
  fi
done
[[ -n $SCAN_LC ]] || die "no UTF-8 locale here in which git grep -P reads \\w as Unicode: install C.UTF-8"

# 5. grep_one <label> <pattern> <rev | dir> [<locale>]: a match, or a grep that couldn't run, refuses. -a, never -I (N2): the
# attributes of the clone running this can't make a file binary and skip it. git -C, not cd: a directory git can't
# enter exits 128, where a failed cd would exit 1 and pass for no match.
grep_one() {
  local label="$1" re="$2" where="$3" lc="${4:-$SCAN_LC}" out rc
  if [[ -d $where ]]; then
    out="$(LC_ALL=$lc git -C "$where" grep --no-index -l -a -P -e "$re" -- .)"
  else
    out="$(LC_ALL=$lc git grep -l -a -P -e "$re" "$where" -- .)"
  fi
  rc=$?
  case $rc in
    0) die "the $label pattern matches: $(tr '\n' ' ' <<< "$out")" ;;
    1) ;;
    *) die "git grep failed ($rc) scanning for $label" ;;
  esac
}
for i in "${!NAMES[@]}"; do
  lc=$SCAN_LC
  [[ -z ${BYTES[i]} ]] || lc=C
  grep_one "${NAMES[i]} (tree at $SHA)" "${PATTERNS[i]}" "$SHA" "$lc"
  grep_one "${NAMES[i]} (pushed blobs)" "${PATTERNS[i]}" "$work/blobs" "$lc"
  grep_one "${NAMES[i]} (messages, names, paths)" "${PATTERNS[i]}" "$work/meta" "$lc"
done

# A NUL byte: a real binary, which state never is.
out="$(LC_ALL=$SCAN_LC git -C "$work/blobs" grep --no-index -l -a -P -e '\x00' -- .)"
rc=$?
case $rc in
  0) die "binary blob(s), with a NUL byte: $(tr '\n' ' ' <<< "$out")" ;;
  1) ;;
  *) die "the NUL check failed: git grep exited $rc" ;;
esac

# The addresses as stored: no re-encoding, no signature output, no mailmap.
ids="$(git -c i18n.logOutputEncoding=UTF-8 -c log.showSignature=false log --no-mailmap --format='%ae%n%ce' \
  "${RANGE[@]}")" || die "git log failed reading identities"
while IFS= read -r id; do
  [[ $id =~ ^[A-Za-z0-9._+-]+@users\.noreply\.github\.com$ ]] \
    || die "a commit's author or committer address isn't a GitHub noreply address"
done <<< "$ids"

echo "scan clean: $SHA (base ${BASE:-none}, $nblobs blobs)"
[[ -z $SCAN_ONLY ]] || exit 0

# 6. The scanned SHA, as a fast-forward of BASE, and its reviewed tag: both or neither.
TAG="squad-state-reviewed/$(date -u +%Y-%m-%d)-${SHA:0:12}"
# --no-follow-tags: with push.followTags set, git would also send each local annotated tag pointing into the range, and
# no scan reads a tag object's tagger or message.
git push -q --no-verify --no-follow-tags --atomic --force-with-lease="refs/heads/squad-state:$BASE" \
  "$REMOTE" "$SHA:refs/heads/squad-state" "$SHA:refs/tags/$TAG" || die "push refused"
got="$(remote_ref refs/heads/squad-state)" || exit 1
tag_at="$(remote_ref "refs/tags/$TAG")" || exit 1
# Only the branch at SHA and the tag at SHA is a published run. Another clone may have pushed on top of SHA since: the
# push published it then, but the run doesn't end as a success, because it scanned nothing past SHA. The tag is read
# straight after the branch and before any message is chosen, so what a message says about the tag is what the remote
# said when it was read.
if [[ $got != "$SHA" ]]; then
  [[ -n $got ]] || die "$REMOTE's squad-state isn't at $SHA after the push: it is gone"
  if ! git cat-file -e "$got^{commit}" 2> /dev/null; then
    # A tip that isn't here can't be checked: say what to check, not that the push failed.
    if [[ $tag_at == "$SHA" ]]; then
      tagged="is at $SHA."
    else
      tagged="is not at $SHA: it is ${tag_at:+at }${tag_at:-missing}."
    fi
    die "the push of $SHA went through, and $REMOTE's squad-state is now $got, which isn't here: another clone may" \
      "have pushed on top of it. Don't publish again: fetch it and check that $SHA is in its history." \
      "The reviewed tag $TAG $tagged"
  fi
  git merge-base --is-ancestor "$SHA" "$got" \
    || die "$REMOTE's squad-state isn't at $SHA after the push: it is at $got, which doesn't hold $SHA"
  [[ $tag_at == "$SHA" ]] || die "$REMOTE's tag $TAG isn't at $SHA after the push"
  die "$SHA was published to $REMOTE and its tag $TAG is at it, but $REMOTE's squad-state has since moved on to $got:" \
    "the commits from $SHA to $got were not scanned by this run. Read them before anything else is published:" \
    "git log $SHA..$got"
fi
[[ $tag_at == "$SHA" ]] || die "$REMOTE's tag $TAG isn't at $SHA after the push"
echo "published $SHA to $REMOTE as $TAG (base ${BASE:-none})"
