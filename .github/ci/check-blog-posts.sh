#!/usr/bin/env bash
# Checks the release blog posts: that they name nothing config-pins.test.sh forbids, that each relative link
# reaches a file from the post's own folder, and that each docs/adr/ path they name is a record. The release workflow writes a post from a PR's title, description and
# commits, and its blog PR is docs-only, so CI's build and tests skip it. Lint Markdown's markdownlint job, a required
# check on every PR, runs the base's copy of this (#256), so a bad post fails its own blog PR rather than reaching main.
# Usage: bash .github/ci/check-blog-posts.sh [<root>]   (default <root>: this repo)
# Checks <root>/docs/blogs/*.md. Exit 0 when every post passes (or there are none). Exit 1 when a post fails, its front
# matter never closed or holding a '...' line included; when a post can't be read; when perl, grep or sort fails
# reading one, cp can't copy the readable ones for config-pins.test.sh, or config-pins.test.sh can't run; when the posts
# can't be listed; when a post's name has a character outside [A-Za-z0-9._-]; or when there's no <root>/docs/blogs.
set -uo pipefail

# prose <post>: the post without its fenced blocks, indented code and code spans, so text shaped like a link inside
# code (handlers[i](args)) isn't read as one. A fence opens with 3 or more ~, or 3 or more ` with no other ` after them on
# the line (```x``` is a span), and closes with a run of the same character at least as long; a span closes with a
# backtick run as long as the one that opened it, within its paragraph, so it can wrap onto the next lines (#51). A
# paragraph ends at a blank line or a fence, and a backtick still open there opens no span. Outside a span, a
# backslash escapes a backtick or a backslash, so \` opens no span and \\ leaves the next backtick free to open one;
# inside a span a backslash is literal. The paragraph is read left to right, an escape kept and a span dropped. A
# <code> element is prose: ReleasePost writes the symbols inside it as entities, so a link-shaped text in one is a real
# link. Indented code is a line indented 4 or more columns (a tab is 4) where no paragraph is open: after a blank line,
# a fence, other indented code or the start. A 4-column line that continues a paragraph is prose. ReleasePost.RepoLinks
# leaves indented code as written, as it reads it by CommonMark, which also finds it in a quote or after a heading with
# no blank line, and this reads those as prose. A post holds neither, because ReleasePost writes every code block in the
# PR text as a fence, or as one line of <pre><code> when it names a home path (#226), and check-pr-description.sh fails
# any repo-relative ADR link in a PR's text wherever it is, so this reading doesn't have to find them. A dropped span
# leaves a space, so the text either side of it can't join into a link that isn't there (x]`y`(z.md)). Each paragraph
# is printed with a blank line after it, so a reading that crosses a line break stays within its paragraph. Generated
# posts hold only top-level fences, because ReleasePost's SanitizeMarkdown hoists every code block, in a quote or a
# list item too, to one, or to that <pre><code> line, which is prose here and holds every symbol as an entity, so no
# link. The leading YAML front matter, from a --- on the first line to the next ---, is dropped too: it isn't Markdown
# and never renders as a link, and its post_title is the PR title as written, which RepoLinks doesn't relink (#99).
# Only --- closes it, as only --- closes the front matter ReleasePost writes and reads. A front matter that is never
# closed exits 200, and one that holds a line that is only ... exits 201: a renderer may read the rest as Markdown,
# links included, so the post fails rather than having its links skipped. The codes sit above any errno a perl die
# exits with and below the 255 it falls back to, so a perl that fails can't pass for either. The ADR scan below still
# reads the whole post.
prose() {
  perl -ne '
    if ($. == 1 && /^---\s*$/) { $front = 1; next }
    if ($front) {
      if (/^\.\.\.\s*$/) { undef $front; exit 201 }
      undef $front if /^---\s*$/;
      next;
    }
    sub flush {
      $para =~ s/\\[\\`]|(`+)(?!`)[\s\S]*?(?<!`)\1(?!`)/defined $1 ? " " : $&/ge;
      print $para, "\n" if $para ne "";
      $para = "";
    }
    if (defined $fence) {
      undef $fence if /^ {0,3}(`{3,}|~{3,})\s*$/ && substr($1, 0, 1) eq substr($fence, 0, 1) && length($1) >= length($fence);
      next;
    }
    if (/^ {0,3}(`{3,})(?!.*`)/ || /^ {0,3}(~{3,})/) { flush(); $fence = $1; next }
    if (/^\s*$/) { flush(); next }
    next if $para eq "" && /^(?: {4}| {0,3}\t)/;
    $para .= $_;
    END { flush(); $? = 200 if $front }
  ' -- "$1"
}

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "${1:-$HERE/../..}" 2> /dev/null && pwd)" || ROOT="${1:-}"
BLOGS="$ROOT/docs/blogs"
if [[ ! -d "$BLOGS" ]]; then
  echo "::error::There's no docs/blogs folder under ${ROOT:-.}."
  exit 1
fi
scratch="$(mktemp -d)" || exit 1
trap 'rm -rf "$scratch"' EXIT

# The posts, listed NUL-separated through a file, so a name with a line break in it stays one name, and a find or sort
# that fails ends the run rather than reading as no posts. A post's name is printed in the log, so one with anything but
# letters, digits, '.', '_' or '-' ends the run, unprinted: a line break in it could start a workflow command.
if ! find "$BLOGS" -maxdepth 1 -type f -name '*.md' -print0 > "$scratch/posts" \
  || ! sort -z -o "$scratch/posts" -- "$scratch/posts"; then
  echo "::error::Couldn't list the posts in docs/blogs."
  exit 1
fi
mapfile -d '' -t posts < "$scratch/posts"
# safe_name <name>: whether <name> holds only letters, digits, '.', '_' and '-', in the C locale.
safe_name() {
  local LC_ALL=C
  [[ "$1" =~ ^[A-Za-z0-9._-]+$ ]]
}
for post in "${posts[@]}"; do
  if ! safe_name "${post##*/}"; then
    echo "::error::A post in docs/blogs has a name with a character other than a letter, digit, '.', '_' or '-', so no post was checked. Rename it; a release post is named <date>-pr-<n>-<slug>.md."
    exit 1
  fi
done

failed=0
# tool_failed: a tool failed reading a post, so the closing error blames the run rather than the post.
tool_failed=0
# unreadable: the posts the link scan found it can't read, which it has failed, so the ADR scan skips them (#93).
declare -A unreadable=()

# The forbidden terms: config-pins' own pins, run over a scratch repo that tracks only the posts, at their own paths.
# Only the readable posts are copied: an unreadable one fails below with its own error, once (#93). A cp that fails is
# a tool failure: a post it didn't copy would skip the terms check unreported (#166). The error names no post; cp's own,
# above it, names only posts that passed safe_name.
readable=()
for post in "${posts[@]}"; do
  [[ -r "$post" ]] && readable+=("$post")
done
mkdir -p "$scratch/docs/blogs"
if ((${#readable[@]} > 0)) && ! cp -- "${readable[@]}" "$scratch/docs/blogs/"; then
  echo "::error::cp couldn't copy the posts into config-pins' scratch repo, so their terms weren't all checked."
  failed=1
  tool_failed=1
fi
git -C "$scratch" init -q && git -C "$scratch" add -A -- docs/blogs || exit 1
# A term hit is exit 1 with a FAIL line; any other non-zero exit means the pins couldn't run, a tool failure.
terms="$(bash "$HERE/tests/config-pins.test.sh" --terms-only "$scratch")"
pins=$?
if ((pins == 1)) && grep -q '^FAIL - ' <<< "$terms"; then
  echo "A blog post names a term the config pins forbid:"
  # A pin prints its hits before its result line, so each hit is held and printed under the FAIL it belongs to.
  awk '/^     (named|matched) in: / { held = held $0 "\n"; next }
    /^FAIL - / { printf "%s\n%s", $0, held } { held = "" }' <<< "$terms"
  failed=1
elif ((pins != 0)); then
  echo "::error::config-pins.test.sh --terms-only couldn't run (exit $pins), so the posts' terms weren't checked."
  failed=1
  tool_failed=1
fi

# The links: each relative target outside code, without its #anchor, must be a file read from docs/blogs/. A target is
# what follows "](" up to a ")" or space, where an even run of backslashes (none included) comes before the "]": "\]"
# is an escaped bracket, which closes no link. A reference definition's destination is one too: it follows "[label]:"
# at the start of a line, after any quote or list markers, on that line or the next one (after its quote markers), when
# the rest of its line is empty or a title in quotes or parentheses. A footnote's text ("[^1]: ...") isn't one.
# ReleasePost.RepoLinks reads the same targets (PostLinkTarget, PostDefinition), so what it relinks is what this checks.
# prose's output is read whole (grep -z), so a definition can reach its next line; a blank line ends each paragraph, and
# nothing else here crosses a line break. A target is printed with anything but letters, digits and ._/#- masked: it's
# from the PR text, and an escape sequence in it could rewrite the log.
LINK_TARGET='(?<!\\)(?:\\\\)*\]\(\K[^)\s]+'
DEFINITION_DESTINATION='^(?:[ \t]*(?:>|(?:[-*+]|\d{1,9}[.)])(?=[ \t])))*[ \t]*\[(?!\^)(?:[^\[\]\\\n]|\\.)+\]:[ \t]*(?:\n(?>(?:[ \t]*>)*)[ \t]*)?\K\S+(?=(?:[ \t]+(?:\x22[^\x22\n]*\x22|\x27[^\x27\n]*\x27|\([^()\n]*\)))?[ \t]*$)'
# prose's output and grep's matches go through files, not a pipe in a process substitution, so a perl or grep that
# fails (grep's status 2; 1 is no match) fails the post rather than reading as a post with no links. The ADR scan below
# does the same with its grep and sort, and each tool failure sets tool_failed. prose's 200 and 201 are faults in the
# post, not in perl, so they fail the post without setting tool_failed.
for post in "${posts[@]}"; do
  # perl -ne warns on a file it can't open and exits 0, which would read as a post with no links, so a post that
  # can't be read fails here with its own error (#93), once: its later checks skip it. Its name passed safe_name
  # above, so it's safe to print.
  if [[ ! -r "$post" ]]; then
    echo "::error::${post#"$ROOT"/}: it can't be read, so it wasn't checked."
    unreadable["$post"]=1
    failed=1
    tool_failed=1
    continue
  fi
  prose "$post" > "$scratch/prose"
  read_status=$?
  if ((read_status == 200)); then
    echo "::error::${post#"$ROOT"/}: its front matter opened on line 1 is never closed, so its links weren't checked. Close it with a --- line."
    failed=1
    continue
  elif ((read_status == 201)); then
    echo "::error::${post#"$ROOT"/}: its front matter holds a '...' line, so its links weren't checked. Only --- closes a post's front matter."
    failed=1
    continue
  elif ((read_status != 0)); then
    echo "::error::${post#"$ROOT"/}: perl failed reading its prose, so its links weren't checked."
    failed=1
    tool_failed=1
    continue
  fi
  grep -ozP -- "(?m)$LINK_TARGET|$DEFINITION_DESTINATION" "$scratch/prose" > "$scratch/targets"
  if (($? > 1)); then
    echo "::error::${post#"$ROOT"/}: grep failed reading its links, so they weren't checked."
    failed=1
    tool_failed=1
    continue
  fi
  while IFS= read -r -d '' target; do
    path="${target%%#*}"
    [[ -z "$path" || "$path" =~ ^[A-Za-z][A-Za-z0-9+.-]*: ]] && continue
    if [[ "$path" == /* || ! -f "$BLOGS/$path" ]]; then
      echo "${post#"$ROOT"/}: the link (${target//[^A-Za-z0-9._\/#-]/?}) doesn't resolve from docs/blogs/"
      failed=1
    fi
  done < "$scratch/targets"
done

# The ADR paths: each docs/adr/NNNN-*.md a post names, linked or not, must be a record, as
# AdrLinkTests.RepositoryFiles_AdrFileLinks_ResolveToARecord requires of every file. Same pattern as its AdrPathPattern.
for post in "${posts[@]}"; do
  [[ -n "${unreadable["$post"]:-}" ]] && continue
  grep -oP 'docs/adr/\K\d{4}-[A-Za-z0-9.-]+?\.md' -- "$post" > "$scratch/records"
  if (($? > 1)); then
    echo "::error::${post#"$ROOT"/}: grep failed reading its ADR paths, so they weren't checked."
    failed=1
    tool_failed=1
    continue
  fi
  if ! sort -u -o "$scratch/records" -- "$scratch/records"; then
    echo "::error::${post#"$ROOT"/}: sort failed reading its ADR paths, so they weren't checked."
    failed=1
    tool_failed=1
    continue
  fi
  while IFS= read -r record; do
    if [[ ! -f "$ROOT/docs/adr/$record" ]]; then
      echo "${post#"$ROOT"/}: docs/adr/$record names no record in docs/adr"
      failed=1
    fi
  done < "$scratch/records"
done

if ((tool_failed)); then
  echo "::error::A tool failed reading a blog post, so it wasn't fully checked; see above. Rerun the job; if it fails again, read the tool's error above: the runner is at fault, or the post is one the tool can't read, such as one past grep's PCRE backtracking limit."
  exit 1
fi
if ((failed)); then
  echo "::error::A release blog post fails the checks above. Reword it, fix the link relative to docs/blogs/, or name the ADR record in full."
  exit 1
fi
echo "✅ ${#posts[@]} blog post(s) pass the config pins and resolve their links."
