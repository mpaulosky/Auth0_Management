#!/usr/bin/env bash
# Checks a PR's title, description and commit subjects, which the release workflow copies into the PR's blog post, while
# the PR is open: that they name nothing config-pins.test.sh forbids, and that each docs/adr/ path they name is a
# record, and that each relative ADR link they write in code resolves from docs/blogs/. A post that fails those checks
# fails its blog PR, or main's AdrLinkTests, after the PR has merged, when its text can't be fixed in review (#51). The
# relative links in prose aren't checked here: ReleasePost.RepoLinks rewrites them so they resolve from docs/blogs/.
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

# The ADR links in code: RepoLinks leaves code as written, and AdrLinkTests.MarkdownFiles_RelativeAdrLinks_
# ResolveFromTheLinkingFile reads the post with its code, so each relative link to an adr/ record (its
# RelativeAdrLinkPattern) a part writes in code must resolve from docs/blogs/ as written. Code is what
# check-blog-posts.sh --prose drops, as it reads the post: a code span, one that wraps over lines, a fence or indented
# code. A link is in code when a part writes it more often than its prose does, or when it sits on a line indented 4 or
# more columns (a tab is 4) once its leading quote markers (>) and list markers (-, +, *, 1. or 1)), each with up to 3
# spaces before it and one after, are stripped. prose() reads such a line as prose when it follows a heading, a quote
# line with text or a list marker, but CommonMark can read it as indented code there (a list item whose content opens 5
# or more columns past its marker), which the post fences. So any such line fails, which fails some prose too (a
# 4-column line that continues a paragraph): ../adr/ passes in both.
link='\]\(\K(?:[A-Za-z0-9._-]+/)*\d{4}-[A-Za-z0-9.-]+?\.md(?=[)#])'
for part in "$scratch"/docs/blogs/*.md; do
  prose="$(bash "$HERE/check-blog-posts.sh" --prose "$part")" || exit 1
  indented="$(perl -ne 's/^(?: {0,3}(?:>|[-+*]|\d{1,9}[.)])(?= |\t|$) ?)+//; print if /^(?: {4}| {0,3}\t)/' -- "$part")" || exit 1
  while IFS= read -r target; do
    [[ "$target" == adr/* || "$target" == */adr/* ]] || continue
    [[ -f "$(realpath -m -- "$ROOT/docs/blogs/$target")" ]] && continue
    written="$(grep -oP "$link" -- "$part" | grep -cxF -- "$target")"
    read_as_prose="$(grep -oP "$link" <<< "$prose" | grep -cxF -- "$target")"
    on_indented_line="$(grep -oP "$link" <<< "$indented" | grep -cxF -- "$target")"
    if ((written > read_as_prose || on_indented_line > 0)); then
      echo "${part#"$scratch"/}: the link ($target) is in code, which the post keeps as written, and doesn't resolve from docs/blogs/"
      failed=1
    fi
  done < <(grep -oP "$link" -- "$part" | sort -u)
done

if ((failed)); then
  echo "::error::The PR's text fails the checks above, and its release blog post would copy it. Reword the title, the description or the commit, name the ADR record in full, or write a link in code from docs/blogs/ (../adr/NNNN-*.md)."
  exit 1
fi
echo "✅ The PR's title, description and commit subjects pass the config pins and name only ADR records that exist."
