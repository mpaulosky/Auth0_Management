#!/usr/bin/env bash
# Checks a PR's title, description and commit subjects, which the release workflow copies into the PR's blog post, while
# the PR is open: that they name nothing config-pins.test.sh forbids, that each docs/adr/ path they name is a record,
# that they hold no repo-relative ADR link, and that any other relative ADR link resolves from docs/blogs/. A post that
# fails those checks fails its blog PR, or main's AdrLinkTests, after the PR has merged, when its text can't be fixed in
# review (#51).
# The PR Description workflow's "PR description" job runs this on every PR; no PR is exempt.
# Usage: PR_NUMBER=<n> PR_TITLE=<title> PR_BODY=<description> PR_COMMITS=<subjects, one per line> \
#          bash .github/ci/check-pr-description.sh [<root>]
# <root> holds the docs/adr records (default: this repo). Exit 0 when all of it passes, 1 when a part fails, 2 when
# PR_NUMBER isn't a number.
set -uo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "${1:-$HERE/../..}" 2> /dev/null && pwd)" || ROOT="${1:-}"
NUMBER="${PR_NUMBER:-}"
if [[ ! "$NUMBER" =~ ^[0-9]+$ ]]; then
  echo "::error::PR_NUMBER (${NUMBER}) isn't a PR number."
  exit 2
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

# The forbidden terms: config-pins' own pins, with its list rather than a copy of it.
if ! terms="$(bash "$HERE/tests/config-pins.test.sh" --terms-only "$scratch")"; then
  echo "The PR names a term the config pins forbid, which its blog post would copy:"
  # A pin prints its hits before its result line, so each hit is held and printed under the FAIL it belongs to.
  awk '/^     (named|matched) in: / { held = held $0 "\n"; next }
    /^FAIL - / { printf "%s\n%s", $0, held } { held = "" }' <<< "$terms"
  failed=1
fi

# The ADR paths: each docs/adr/NNNN-*.md a part names, linked or not, must be a record, as
# AdrLinkTests.RepositoryFiles_AdrFileLinks_ResolveToARecord requires of the post. Same pattern as check-blog-posts.sh.
for part in "$scratch"/docs/blogs/*.md; do
  while IFS= read -r record; do
    if [[ ! -f "$ROOT/docs/adr/$record" ]]; then
      echo "${part#"$scratch"/}: docs/adr/$record names no record in docs/adr"
      failed=1
    fi
  done < <(grep -oP 'docs/adr/\K\d{4}-[A-Za-z0-9.-]+?\.md' -- "$part" | sort -u)
done

# The repo-relative ADR links (Q45 A). RepoLinks rewrites a relative link in the post's prose so it resolves from
# docs/blogs/, but leaves code as written, and AdrLinkTests.MarkdownFiles_RelativeAdrLinks_ResolveFromTheLinkingFile
# reads the post with its code. What the post reads as code (spans, fences and indented code, inside lists and quotes)
# can't be told reliably from the PR text, so the check doesn't try: any docs/adr/ path written from the repo root, with
# or without a leading ./ or /, fails wherever it is, as an inline link, a reference definition, in angle brackets or
# bare, in prose or in code. A docs/adr/ path inside a URL or another folder (https://github.com/.../docs/adr/,
# ../docs/adr/) isn't one. The author links the ADR with its full GitHub URL or names it in words.
relative='(?<![\w.:/~-])(?:\.?/)?\Kdocs/adr/[^\s)>"'"'"'`\]#]*'
for part in "$scratch"/docs/blogs/*.md; do
  while IFS= read -r target; do
    echo "${part#"$scratch"/}: a repo-relative ADR link ($target), which the post may keep as written, where it doesn't resolve. Use the ADR's full GitHub URL or name it in words."
    failed=1
  done < <(grep -oP -- "$relative" "$part" | sed -E 's/[.,;:!?]+$//' | sort -u) # a bare path's closing punctuation isn't part of it
done

# Any other relative link to an adr/ record (AdrLinkTests' RelativeAdrLinkPattern), wherever it is, must resolve from
# docs/blogs/ as written, where AdrLinkTests reads the post: ../adr/NNNN-*.md does, adr/ and ../docs/adr/ don't.
link='\]\(\K(?:[A-Za-z0-9._-]+/)*\d{4}-[A-Za-z0-9.-]+?\.md(?=[)#])'
for part in "$scratch"/docs/blogs/*.md; do
  while IFS= read -r target; do
    [[ "$target" == adr/* || "$target" == */adr/* ]] || continue
    [[ "$target" == docs/adr/* || "$target" == ./docs/adr/* ]] && continue # failed above
    [[ -f "$(realpath -m -- "$ROOT/docs/blogs/$target")" ]] && continue
    echo "${part#"$scratch"/}: the link ($target) doesn't resolve from docs/blogs/, where the post's links are read"
    failed=1
  done < <(grep -oP "$link" -- "$part" | sort -u)
done

if ((failed)); then
  echo "::error::The PR's text fails the checks above, and its release blog post would copy it. Reword the title, the description or the commit: link an ADR with its full GitHub URL, or name it in words."
  exit 1
fi
echo "✅ The PR's title, description and commit subjects pass the config pins and name only ADR records that exist."
