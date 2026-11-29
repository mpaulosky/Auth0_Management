#!/usr/bin/env bash
# Checks the release blog posts: that they name nothing config-pins.test.sh forbids, and that each relative link
# reaches a file from the post's own folder. The release workflow writes a post from a PR's title, description and
# commits, and its blog PR is docs-only, so CI's build and tests skip it. Lint Markdown's markdownlint job, a required
# check on every PR, runs this, so a bad post fails its own blog PR rather than reaching main.
# Usage: bash .github/ci/check-blog-posts.sh [<root>]   (default <root>: this repo)
# Checks <root>/docs/blogs/*.md. Exit 0 when every post passes, 1 when one fails or there's no <root>/docs/blogs.
set -uo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "${1:-$HERE/../..}" 2> /dev/null && pwd)" || ROOT="${1:-}"
BLOGS="$ROOT/docs/blogs"
if [[ ! -d "$BLOGS" ]]; then
  echo "::error::There's no docs/blogs folder under ${ROOT:-.}."
  exit 1
fi
mapfile -t posts < <(find "$BLOGS" -maxdepth 1 -type f -name '*.md' | sort)

failed=0

# The forbidden terms: config-pins' own pins, run over a scratch repo that tracks only the posts, at their own paths.
scratch="$(mktemp -d)" || exit 1
trap 'rm -rf "$scratch"' EXIT
mkdir -p "$scratch/docs/blogs"
if ((${#posts[@]} > 0)); then
  cp -- "${posts[@]}" "$scratch/docs/blogs/"
fi
git -C "$scratch" init -q && git -C "$scratch" add -A || exit 1
if ! terms="$(bash "$HERE/tests/config-pins.test.sh" --terms-only "$scratch")"; then
  echo "A blog post names a term the config pins forbid:"
  # A pin prints its hits before its result line, so each hit is held and printed under the FAIL it belongs to.
  awk '/^     (named|matched) in: / { held = held $0 "\n"; next }
    /^FAIL - / { printf "%s\n%s", $0, held } { held = "" }' <<< "$terms"
  failed=1
fi

# The links: each relative target, without its #anchor, must be a file read from docs/blogs/.
for post in "${posts[@]}"; do
  while IFS= read -r target; do
    path="${target%%#*}"
    [[ -z "$path" || "$path" =~ ^[A-Za-z][A-Za-z0-9+.-]*: ]] && continue
    if [[ "$path" == /* || ! -f "$BLOGS/$path" ]]; then
      echo "${post#"$ROOT"/}: the link ($target) doesn't resolve from docs/blogs/"
      failed=1
    fi
  done < <(grep -oP '\]\(\K[^)\s]+' -- "$post")
done

if ((failed)); then
  echo "::error::A release blog post fails the checks above. Reword it, or fix the link relative to docs/blogs/."
  exit 1
fi
echo "✅ ${#posts[@]} blog post(s) pass the config pins and resolve their links."
