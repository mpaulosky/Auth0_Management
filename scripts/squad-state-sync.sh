#!/usr/bin/env bash
# The only way squad-state reaches a remote (#316; design revision 3, §2; ADR 0019). It scans everything a push of the
# local squad-state branch would publish, and pushes only the commit it scanned, as a fast-forward, with a reviewed tag.
#
#   0. Refuse unless the hooks directory git uses is .github/hooks and no Squad sync hook can run (hooks_problem).
#   1. Refuse any squad-state/* sub-branch, here or on the remote.
#   2. Resolve the local tip once (SHA), and the remote's (BASE, empty on a first push). The remote tip must be here
#      and an ancestor of SHA, so the push is a fast-forward the lease then holds.
#   3. List every object in SHA ^BASE. A missing one refuses. Every blob is written out, and their count is checked.
#   4. Write what a push publishes besides content: author and committer names, messages, and every path name in every
#      commit in the range (git ls-tree -r per commit, S1; rev-list --objects names a blob once, and not at all when
#      the remote already has it).
#   5. Scan the tree at SHA, the blobs and the names with git grep -a -P for each pattern: a home path, an address
#      outside the allowlist, a token, a secret. Exit 1 passes; a match or a grep that couldn't run refuses. Then any
#      blob holding a NUL byte refuses, and so does any author or committer address that isn't a GitHub noreply one.
#   6. --scan-only stops here. Otherwise push SHA to the branch, with a lease on BASE, and a reviewed tag, atomically,
#      and check that the remote has both at SHA.
#
# Every git read runs with GIT_NO_REPLACE_OBJECTS=1 (S2): a replace ref would show the scans an object pack-objects
# doesn't send. The home and email patterns are the ones .github/ci/tests/config-pins.test.sh pins the repository with:
# each is read from its one assignment line there, and the script refuses if it can't read exactly one. Output names a
# pattern and a place, never the text that matched.
#
# Usage: scripts/squad-state-sync.sh [--scan-only] [<remote>]   (remote defaults to origin)
set -uo pipefail
export GIT_NO_REPLACE_OBJECTS=1

die() {
  echo "squad-state-sync: $*" >&2
  exit 1
}

SCAN_ONLY=
REMOTE=origin
case $# in
  0) ;;
  1 | 2)
    if [[ $1 == --scan-only ]]; then
      SCAN_ONLY=1
      shift
    fi
    [[ $# -eq 0 ]] || REMOTE="$1"
    ;;
  *) REMOTE=--too-many ;;
esac
[[ $REMOTE != -* ]] || die "usage: squad-state-sync.sh [--scan-only] [<remote>]"

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd -P)" || die "can't find the script's own directory"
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
TOKEN_RE='(?:gh[pousr]_[A-Za-z0-9]{36}|github_pat_[A-Za-z0-9_]{22,}|AKIA[0-9A-Z]{16}|-----BEGIN [A-Z ]*PRIVATE KEY-----|sk-ant-[A-Za-z0-9_-]{20,}|xox[abprs]-[A-Za-z0-9-]{10,})'
SECRET_RE='(?i)(?:client_?secret|api_?key|password)\s*[:=]\s*\S{8,}'
NAMES=(home email token secret)
PATTERNS=("$HOME_RE" "$EMAIL_RE" "$TOKEN_RE" "$SECRET_RE")

# 1. Sub-branches: Squad's per-agent layout, which this backend doesn't use and the scan doesn't cover.
locals="$(git for-each-ref --format='%(refname)' 'refs/heads/squad-state/')" || die "for-each-ref failed"
[[ -z $locals ]] || die "a local squad-state/* sub-branch exists: $(tr '\n' ' ' <<< "$locals")"

# 2. One SHA, read once: the push sends this commit whatever the branch does meanwhile.
SHA="$(git rev-parse --verify -q 'refs/heads/squad-state^{commit}')" || die "no local squad-state branch"
line="$(git ls-remote --exit-code "$REMOTE" refs/heads/squad-state)"
rc=$?
case $rc in
  0) BASE="${line%%$'\t'*}" ;;
  2) BASE= ;;
  *) die "git ls-remote $REMOTE failed ($rc)" ;;
esac
subs="$(git ls-remote "$REMOTE" 'refs/heads/squad-state/*')" || die "git ls-remote $REMOTE failed"
[[ -z $subs ]] || die "the remote has a squad-state/* sub-branch: $(cut -f2 <<< "$subs" | tr '\n' ' ')"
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

# 4. Names, messages, and every path name in every commit in the range (S1).
git log --format='%an%n%cn%n%B' "${RANGE[@]}" > "$work/meta/messages" || die "git log failed"
commits="$(git rev-list "${RANGE[@]}")" || die "git rev-list failed"
: > "$work/meta/paths"
while read -r c; do
  git ls-tree -r -t -z --full-tree --name-only "$c" | tr '\0' '\n' >> "$work/meta/paths"
  [[ ${PIPESTATUS[0]} -eq 0 ]] || die "git ls-tree $c failed"
done <<< "$commits"

# 5. grep_one <label> <pattern> <rev | dir>: a match, or a grep that couldn't run, refuses. -a, never -I (N2): the
# attributes of the clone running this can't make a file binary and skip it.
grep_one() {
  local label="$1" re="$2" where="$3" out rc
  if [[ -d $where ]]; then
    out="$(cd "$where" && git grep --no-index -l -a -P -e "$re" -- .)"
  else
    out="$(git grep -l -a -P -e "$re" "$where" -- .)"
  fi
  rc=$?
  case $rc in
    0) die "the $label pattern matches: $(tr '\n' ' ' <<< "$out")" ;;
    1) ;;
    *) die "git grep failed ($rc) scanning for $label" ;;
  esac
}
for i in "${!NAMES[@]}"; do
  grep_one "${NAMES[i]} (tree at $SHA)" "${PATTERNS[i]}" "$SHA"
  grep_one "${NAMES[i]} (pushed blobs)" "${PATTERNS[i]}" "$work/blobs"
  grep_one "${NAMES[i]} (messages, names, paths)" "${PATTERNS[i]}" "$work/meta"
done

# A NUL byte: a real binary, which state never is.
out="$(cd "$work/blobs" && git grep --no-index -l -a -P -e '\x00' -- .)"
rc=$?
case $rc in
  0) die "binary blob(s), with a NUL byte: $(tr '\n' ' ' <<< "$out")" ;;
  1) ;;
  *) die "the NUL check failed: git grep exited $rc" ;;
esac

ids="$(git log --format='%ae%n%ce' "${RANGE[@]}")" || die "git log failed reading identities"
while IFS= read -r id; do
  [[ $id =~ ^[A-Za-z0-9._+-]+@users\.noreply\.github\.com$ ]] \
    || die "a commit's author or committer address isn't a GitHub noreply address"
done <<< "$ids"

echo "scan clean: $SHA (base ${BASE:-none}, $nblobs blobs)"
[[ -z $SCAN_ONLY ]] || exit 0

# 6. The scanned SHA, as a fast-forward of BASE, and its reviewed tag: both or neither.
TAG="squad-state-reviewed/$(date -u +%Y-%m-%d)-${SHA:0:12}"
git push -q --no-verify --atomic --force-with-lease="refs/heads/squad-state:$BASE" \
  "$REMOTE" "$SHA:refs/heads/squad-state" "$SHA:refs/tags/$TAG" || die "push refused"
got="$(git ls-remote "$REMOTE" refs/heads/squad-state)" || die "git ls-remote $REMOTE failed after the push"
[[ ${got%%$'\t'*} == "$SHA" ]] || die "$REMOTE's squad-state isn't at $SHA after the push"
got="$(git ls-remote "$REMOTE" "refs/tags/$TAG")" || die "git ls-remote $REMOTE failed after the push"
[[ ${got%%$'\t'*} == "$SHA" ]] || die "$REMOTE's tag $TAG isn't at $SHA after the push"
echo "published $SHA to $REMOTE as $TAG (base ${BASE:-none})"
