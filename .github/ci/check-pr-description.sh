#!/usr/bin/env bash
# Checks a PR's title, description and commit subjects, which the release workflow copies into the PR's blog post, while
# the PR is open: that they name nothing config-pins.test.sh forbids, that each docs/adr/ path they name is a record,
# that they hold no repo-relative ADR link, and that any other relative ADR link resolves from docs/blogs/. A post that
# fails those checks fails its blog PR, or main's AdrLinkTests, after the PR has merged, when its text can't be fixed in
# review (#51).
# The PR Description workflow's "PR description" job runs this on every PR. A PR that gets no post passes with a notice,
# matched by the Dependabot and title-marker rules of ReleaseQueue.Owed: one by dependabot[bot] (PR_AUTHOR, the exact
# login), or one whose title holds [skip-release] (case-sensitive). Every other PR is checked, a PR from this repo's
# docs/release-notes branch too, which Owed also leaves out.
# Usage: PR_NUMBER=<n> PR_AUTHOR=<login> PR_TITLE=<title> PR_BODY=<description> PR_COMMITS=<subjects, one per line> \
#          bash .github/ci/check-pr-description.sh [<root>]
# <root> holds the docs/adr records (default: this repo). Exit 0 when all of it passes; 1 when a part fails, when grep
# or sort fails reading one, when config-pins.test.sh can't run (any exit but 0, or 1 with no FAIL line), or when the
# scratch repo can't be made; 2 when PR_NUMBER isn't a number.
set -uo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "${1:-$HERE/../..}" 2> /dev/null && pwd)" || ROOT="${1:-}"
NUMBER="${PR_NUMBER:-}"
if [[ ! "$NUMBER" =~ ^[0-9]+$ ]]; then
  echo "::error::PR_NUMBER (${NUMBER}) isn't a PR number."
  exit 2
fi

# ReleaseQueue.Dependabot and ReleaseQueue.SkipMarker, which release.yml's [skip-release] check matches too.
if [[ "${PR_AUTHOR:-}" == "dependabot[bot]" ]]; then
  echo "::notice::A Dependabot PR gets no release post (ReleaseQueue.Owed), so its text isn't checked."
  exit 0
fi
if [[ "${PR_TITLE:-}" == *"[skip-release]"* ]]; then
  echo "::notice::A [skip-release] PR gets no release post (ReleaseQueue.Owed), so its text isn't checked."
  exit 0
fi

failed=0

# The parts, each at docs/blogs/pr-<n>-<part>.md in a scratch repo, where a post would be, so config-pins reads them
# as it reads a post, and each hit names the part that holds it.
scratch="$(mktemp -d)" || exit 1
trap 'rm -rf "$scratch"' EXIT
mkdir -p "$scratch/docs/blogs"
printf '%s\n' "${PR_TITLE:-}" > "$scratch/docs/blogs/pr-$NUMBER-title.md"
printf '%s\n' "${PR_BODY:-}" > "$scratch/docs/blogs/pr-$NUMBER-description.md"
printf '%s\n' "${PR_COMMITS:-}" > "$scratch/docs/blogs/pr-$NUMBER-commits.md"
git -C "$scratch" init -q && git -C "$scratch" add -A || exit 1

# The forbidden terms: config-pins' own pins, with its list rather than a copy of it. A term hit is exit 1 with a FAIL
# line; any other non-zero exit (2 when a git grep fails, #94) means the pins couldn't run, which no rewording fixes.
terms="$(bash "$HERE/tests/config-pins.test.sh" --terms-only "$scratch")"
pins=$?
if ((pins == 1)) && grep -q '^FAIL - ' <<< "$terms"; then
  echo "The PR names a term the config pins forbid, which its blog post would copy:"
  # A pin prints its hits before its result line, so each hit is held and printed under the FAIL it belongs to.
  awk '/^     (named|matched) in: / { held = held $0 "\n"; next }
    /^FAIL - / { printf "%s\n%s", $0, held } { held = "" }' <<< "$terms"
  failed=1
elif ((pins != 0)); then
  echo "::error::config-pins.test.sh --terms-only couldn't run (exit $pins), so the PR's terms weren't checked."
  exit 1
fi

# matches <perl-regex> <file>: grep -oP's matches, one per line, sorted and unique through sort -u, in MATCHES. A grep
# that fails (status 2; 1 is no match) or a sort that fails fails the check, so an error can't read as a clean part.
matches() {
  MATCHES="$(grep -oP -- "$1" "$2")"
  if (($? > 1)); then
    echo "::error::grep failed on ${2#"$scratch"/}, so the check can't read it"
    exit 1
  fi
  if ! MATCHES="$(sort -u <<< "$MATCHES")"; then
    echo "::error::sort failed on ${2#"$scratch"/}, so the check can't read it"
    exit 1
  fi
}

# The ADR paths: each docs/adr/NNNN-*.md a part names, linked or not, must be a record, as
# AdrLinkTests.RepositoryFiles_AdrFileLinks_ResolveToARecord requires of the post. Same pattern as check-blog-posts.sh.
for part in "$scratch"/docs/blogs/*.md; do
  matches 'docs/adr/\K\d{4}-[A-Za-z0-9.-]+?\.md' "$part"
  while IFS= read -r record; do
    [[ -n "$record" ]] || continue
    if [[ ! -f "$ROOT/docs/adr/$record" ]]; then
      echo "${part#"$scratch"/}: docs/adr/$record names no record in docs/adr"
      failed=1
    fi
  done <<< "$MATCHES"
done

# The repo-relative ADR links (Q45 A). RepoLinks rewrites a relative link in the post's prose so it resolves from
# docs/blogs/, but leaves code as written, and AdrLinkTests.MarkdownFiles_RelativeAdrLinks_ResolveFromTheLinkingFile
# reads the post with its code. What the post reads as code (spans, fences and indented code, inside lists and quotes)
# can't be told reliably from the PR text, so the check doesn't try: any docs/adr/ path written from the repo root, with
# or without a leading ./ or /, fails wherever it is, as an inline link, a reference definition, in angle brackets or
# bare, in prose or in code. A docs/adr/ path inside a URL or another folder (https://github.com/.../docs/adr/,
# ../docs/adr/) isn't one. The author links the ADR with its full GitHub URL or names it in words. A match keeps the
# "](", "]:" or "<" before it, so a bare path is reported as a path; only a bare path needs no word or path character
# before it, so a reference definition with no space after its colon ([a]:docs/adr/...) is one too. The PR text is
# untrusted and the log runs workflow commands, so a reported path prints only path characters, each other one as "?",
# and no closing punctuation.
relative='(?:\]\(<?|\]:[ \t]*<?|<|(?<![\w.:/~-]))(?:\.?/)?docs/adr/[^\s)<>"'"'"'`\]#]*'
for part in "$scratch"/docs/blogs/*.md; do
  matches "$relative" "$part"
  while IFS= read -r found; do
    [[ -n "$found" ]] || continue
    kind="path"
    [[ "$found" == [\]\<]* ]] && kind="link"
    target="docs/adr/${found#*docs/adr/}"
    while [[ "$target" == *[.,\;:!?] ]]; do target="${target%?}"; done
    target="${target//[^A-Za-z0-9._\/-]/?}"
    echo "${part#"$scratch"/}: a repo-relative ADR $kind ($target), which the post may keep as written, where it doesn't resolve. Use the ADR's full GitHub URL or name it in words."
    failed=1
  done <<< "$MATCHES"
done

# Any other relative link to an adr/ record (AdrLinkTests' RelativeAdrLinkPattern), wherever it is, must resolve from
# docs/blogs/ as written, where AdrLinkTests reads the post: ../adr/NNNN-*.md does, adr/ and ../docs/adr/ don't.
link='\]\(\K(?:[A-Za-z0-9._-]+/)*\d{4}-[A-Za-z0-9.-]+?\.md(?=[)#])'
for part in "$scratch"/docs/blogs/*.md; do
  matches "$link" "$part"
  while IFS= read -r target; do
    [[ "$target" == adr/* || "$target" == */adr/* ]] || continue
    [[ "$target" == docs/adr/* || "$target" == ./docs/adr/* ]] && continue # failed above
    [[ -f "$(realpath -m -- "$ROOT/docs/blogs/$target")" ]] && continue
    echo "${part#"$scratch"/}: the link ($target) doesn't resolve from docs/blogs/, where the post's links are read"
    failed=1
  done <<< "$MATCHES"
done

if ((failed)); then
  echo "::error::The PR's text fails the checks above, and its release blog post would copy it. Reword the title, the description or the commit: link an ADR with its full GitHub URL, or name it in words."
  exit 1
fi
echo "✅ The PR's title, description and commit subjects pass the config pins and name only ADR records that exist."
