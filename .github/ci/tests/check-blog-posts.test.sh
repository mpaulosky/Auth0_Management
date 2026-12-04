#!/usr/bin/env bash
# Tests for .github/ci/check-blog-posts.sh, the check that a release blog post stays within the repo's config pins
# and links only to files it can reach. The release workflow writes the posts from a PR's title, description and
# commits, and its blog PR is docs-only, so CI skips the build and tests on it. Lint Markdown's required markdownlint
# job runs this check instead, so a bad post fails its own blog PR rather than reaching main.
#
# The contract these cases pin down:
#
#   .github/ci/check-blog-posts.sh [<root>]
#
#   - Checks every <root>/docs/blogs/*.md (default <root>: the repo the script is in).
#   - Forbidden terms: the posts are run through config-pins.test.sh --terms-only, so a post fails on any term
#     config-pins forbids, and the two can't drift apart. No post is exempt.
#   - Links: every relative Markdown link target in a post (no scheme, not just an #anchor) must name a file that
#     exists when read from the post's own folder, after dropping its #anchor. A reference definition's destination
#     ([r]: path, with or without a title) is a target too; a footnote's text isn't. An escaped bracket (\]) closes
#     no link, and an escaped backslash before one (\\]) leaves it a link. A repo-root path (docs/adr/...) or an
#     absolute one (/docs/...) fails; ../adr/... passes when the record exists. Links inside code spans and fenced
#     blocks (``` with no other ` after it on the line, or ~~~) aren't read; links inside <code> elements are, a
#     <pre><code> line's too, and a target that holds an entity (&#47;) is cut at its "#", so it names no file. A
#     backslash-escaped backtick (\`) doesn't open a code span. A code span can wrap onto the next lines of its
#     paragraph; a blank line or a fence ends the paragraph, and a backtick still open there opens no span. Indented
#     code (a line indented 4 or more columns where no paragraph is open) isn't read either; a 4-column line that
#     continues a paragraph is. The leading YAML front matter (a --- on the first line, up to the next ---) isn't
#     read for links, so a link-shaped post_title passes (#99).
#   - ADR paths: every docs/adr/NNNN-*.md a post names, linked or not, must be a record in <root>/docs/adr, as
#     AdrLinkTests.RepositoryFiles_AdrFileLinks_ResolveToARecord requires of every file (#30's post named an elided
#     docs/adr/0004-...md). The front matter is read for them too.
#   - Exit 0 when every post passes, or when <root>/docs/blogs holds none. Exit 1 when:
#     - a post fails, naming the post and the term's pin or the link;
#     - a post's front matter is never closed, or holds a line that is only ..., naming the post: its links can't be
#       read, so it fails as a fault in the post, not a tool failure;
#     - perl, grep or sort fails reading a post, or config-pins.test.sh can't run (any exit but 0, or 1 with no
#       FAIL line);
#     - a post can't be read, naming the post, as a tool failure: perl -ne exits 0 on a file it can't open (#93). It
#       gets that one error: it's left out of config-pins' copy, so cp never fails on it;
#     - cp can't copy the readable posts into config-pins' scratch repo, without naming a post (#166);
#     - the posts can't be listed (find or sort fails);
#     - a post's name has a character outside [A-Za-z0-9._-], read in the C locale whatever the run's locale (é fails
#       under en_US.UTF-8 too), reported without the name;
#     - <root>/docs/blogs doesn't exist.
#     A tool failure closes with an error that says to rerun the job, not "Reword it".
#
# Each case writes fixture posts in a temp folder, so nothing in the repo is read or changed, except the last cases,
# which check the repo's own posts and Lint Markdown's workflow.
# Usage: bash .github/ci/tests/check-blog-posts.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
SCRIPT="$ROOT/.github/ci/check-blog-posts.sh"
WORKFLOW="$ROOT/.github/workflows/lint-markdown.yml"
# Two checked steps, and the trap only after both (#105): a failed mktemp -d or cd stops the suite before it writes anywhere.
tmp="$(mktemp -d)" || {
  echo "::error::could not make a scratch directory"
  exit 1
}
TMP="$(cd -P -- "$tmp" && pwd -P)" || {
  echo "::error::could not enter the scratch directory $tmp"
  rm -rf "$tmp"
  exit 1
}
trap 'rm -rf "$TMP"' EXIT

PASSED=0
FAILED=0
OUTPUT=""
STATUS=0
pass() {
  PASSED=$((PASSED + 1))
  echo "ok   - $1"
}
fail() {
  FAILED=$((FAILED + 1))
  echo "FAIL - $1: $2"
  while IFS= read -r line; do echo "       | $line"; done <<< "$OUTPUT"
}

if [[ ! -f "$SCRIPT" ]]; then
  echo "note: $SCRIPT doesn't exist yet, so every case below fails"
fi

# site <name> <post body>...: a fixture root holding docs/adr/0004-a-record.md and one post per body, as
# docs/blogs/2026-01-0<n>-pr-<n>-post.md. Prints the root.
site() {
  local root="$TMP/$1" n=0 body
  shift
  mkdir -p "$root/docs/adr" "$root/docs/blogs"
  echo "# A record" > "$root/docs/adr/0004-a-record.md"
  for body in "$@"; do
    n=$((n + 1))
    printf -- '---\npost_title: "A post"\n---\n# A post\n\n%s\n' "$body" > "$root/docs/blogs/2026-01-0$n-pr-$n-post.md"
  done
  echo "$root"
}

# run <root>: the script from another folder, its output in OUTPUT and its exit in STATUS.
run() {
  OUTPUT="$(cd "$TMP" && bash "$SCRIPT" "$1" 2>&1)"
  STATUS=$?
}

# expect_pass <name> <root>
expect_pass() {
  run "$2"
  if [[ $STATUS -eq 0 ]]; then pass "$1"; else fail "$1" "exit $STATUS, want 0"; fi
}

# expect_fail <name> <root> <text the output must name>...
expect_fail() {
  local name="$1" root="$2" text
  shift 2
  run "$root"
  if [[ $STATUS -ne 1 ]]; then
    fail "$name" "exit $STATUS, want 1"
    return
  fi
  for text in "$@"; do
    if ! grep -qF -- "$text" <<< "$OUTPUT"; then
      fail "$name" "the output doesn't name $text"
      return
    fi
  done
  pass "$name"
}

expect_pass "a post with an https link and a ../adr/ link that resolves passes" \
  "$(site clean 'See [ADR 0004](../adr/0004-a-record.md) and [the PR](https://github.com/o/r/pull/1).')"
expect_pass "a link with an #anchor resolves without it, and an #anchor-only link is skipped" \
  "$(site anchors 'See [ADR 0004](../adr/0004-a-record.md#context) and [below](#commits).')"
expect_pass "a sibling post link resolves from docs/blogs/" \
  "$(site sibling 'Before: [the first post](2026-01-01-pr-1-post.md).')"

# The forbidden-term fixtures: one per kind of config-pins pin. A fixed-text one, a case-insensitive regex, and the
# other-repo regexes, the kinds #22's posts hit. Each term is split in two, so config-pins doesn't find it in this file.
D4_WORD="Sand""castle"
GATE_SH="gate"".sh"
GATE_CHECKS="gate""-checks"
DOTFILES="mpaulosky/""dotfiles"
HB_WORD="hand""-back"
TICKETS="Ticket""Manager"
OTHER_REPO_URL="https://github.com/""mpaulosky/Articles"
expect_fail "a post naming the D4 workflow fails, and the output names the post and the pin" \
  "$(site d4-workflow "We removed the $D4_WORD workflow.")" \
  docs/blogs/2026-01-01-pr-1-post.md "names $D4_WORD"
expect_fail "a post naming the D4 label in lower case fails (the second pin is case-blind)" \
  "$(site d4-label "We dropped the ${D4_WORD,,}:needs-human label.")" \
  docs/blogs/2026-01-01-pr-1-post.md "in any case"
expect_fail "a post naming the old gate script fails" "$(site gate "Drop scripts/$GATE_SH.")" docs/blogs/2026-01-01-pr-1-post.md
expect_fail "a post naming the owner's dotfiles repo fails" "$(site dotfiles "See $DOTFILES.")" "$DOTFILES"
expect_fail "a post with the uppercase hand-off word fails (the pin is case-insensitive)" \
  "$(site hand-off "The ${HB_WORD^^} is gone.")" "$HB_WORD"
expect_fail "a post naming another of the owner's repos fails" "$(site other-repo "Done as in $TICKETS.")" "$TICKETS"
expect_fail "a post linking another mpaulosky repo fails" \
  "$(site other-link "See [it]($OTHER_REPO_URL).")" "links another mpaulosky repo"
expect_fail "only the bad post of several is named" \
  "$(site one-bad 'A clean post.' "Done as in $TICKETS.")" docs/blogs/2026-01-02-pr-2-post.md
run "$(site one-bad-again 'A clean post.' "Done as in $TICKETS.")"
if grep -qF docs/blogs/2026-01-01-pr-1-post.md <<< "$OUTPUT"; then
  fail "the clean post of several isn't named" "the output names docs/blogs/2026-01-01-pr-1-post.md"
else
  pass "the clean post of several isn't named"
fi

# The link fixtures: #22's root-relative ADR link, and the other ways a link misses from docs/blogs/.
expect_fail "a post with a repo-root docs/adr/ link fails, naming the post and the target" \
  "$(site root-relative 'See [ADR 0004](docs/adr/0004-a-record.md).')" \
  docs/blogs/2026-01-01-pr-1-post.md docs/adr/0004-a-record.md
expect_fail "a post with an absolute /docs/ link fails" \
  "$(site absolute 'See [ADR 0004](/docs/adr/0004-a-record.md).')" /docs/adr/0004-a-record.md
expect_fail "a post with a ../adr/ link to a missing record fails" \
  "$(site missing 'See [ADR 0099](../adr/0099-missing.md#context).')" ../adr/0099-missing.md
expect_fail "a post with a broken image link fails" "$(site image '![a chart](images/chart.png)')" images/chart.png

# A reference definition's destination is a link target too, so it must resolve from docs/blogs/ as an inline one does. ReleasePost's
# RepoLinks relinks the same definitions, so the two read the same links. A footnote's text and a line that only looks like a definition
# (no title in quotes or parentheses after the destination) are text.
expect_fail "a reference definition to a repo-root path fails, naming the target" \
  "$(site definition $'See [ADR 0004][r].\n\n[r]: docs/adr/0004-a-record.md')" "(docs/adr/0004-a-record.md)"
expect_fail "a reference definition with a title fails on its destination" \
  "$(site definition-title $'See [A][s].\n\n[s]: src/A.cs "t"')" "(src/A.cs)"
expect_fail "a reference definition in a quote fails" "$(site definition-quote $'> See [A][q].\n>\n> [q]: src/A.cs')" "(src/A.cs)"
expect_pass "a reference definition that resolves passes, with or without a title" \
  "$(site definition-ok $'See [ADR 0004][r] and [it][s].\n\n[r]: ../adr/0004-a-record.md\n[s]: ../adr/0004-a-record.md \'t\'')"
expect_pass "a footnote's text and a definition-shaped line with no title aren't link targets" \
  "$(site definition-text $'See this.[^1]\n\n[^1]: Read src/A.cs first.\n\n[x]: hello world')"
expect_pass "a reference definition inside a fenced block isn't read" "$(site definition-fence $'```text\n[r]: src/A.cs\n```')"
# A definition's destination can sit on the next line of its paragraph, in a quote too, as CommonMark reads it. A "[r]:" line with a
# blank line after it is text, so the next paragraph's first line isn't read as its destination.
expect_fail "a reference definition with its destination on the next line fails" \
  "$(site definition-next-line $'See [A][r].\n\n[r]:\nsrc/A.cs')" "(src/A.cs)"
expect_fail "a reference definition in a quote with its destination on the next line fails" \
  "$(site definition-next-line-quote $'> See [A][q].\n>\n> [q]:\n> src/A.cs')" "(src/A.cs)"
expect_pass "a reference definition with its destination on the next line that resolves passes" \
  "$(site definition-next-line-ok $'See [ADR 0004][r].\n\n[r]:\n  ../adr/0004-a-record.md \'t\'')"
# The next paragraph is the path alone, so only the blank line prose() prints after each paragraph keeps it from reading as the destination.
expect_pass "a \"[r]:\" line followed by a blank line reads no destination" \
  "$(site definition-next-paragraph $'See [A][r].\n\n[r]:\n\nsrc/A.cs')"

# front_matter_site <name> <front matter> <post body>: a fixture root like site's, with one post whose front matter holds
# <front matter> between the --- that opens it on the first line and a --- after it. Prints the root.
front_matter_site() {
  local root="$TMP/$1"
  mkdir -p "$root/docs/adr" "$root/docs/blogs"
  echo "# A record" > "$root/docs/adr/0004-a-record.md"
  printf -- '---\n%s\n---\n# A post\n\n%s\n' "$2" "$3" > "$root/docs/blogs/2026-01-01-pr-1-post.md"
  echo "$root"
}

# The front matter is YAML, not Markdown, and never renders as a link, so a link-shaped PR title in post_title isn't one
# (#99). The same link in the body still fails. Only a --- on the first line opens front matter, and only --- closes it.
expect_pass "a link-shaped post_title in the front matter isn't a link" \
  "$(front_matter_site title-link 'post_title: "docs: update [guide](docs/guide.md)"' 'A clean post.')"
expect_fail "the post_title's link in the body still fails" \
  "$(front_matter_site title-link-body 'post_title: "A post"' 'docs: update [guide](docs/guide.md)')" "(docs/guide.md)"

# A front matter that is never closed, or that holds a line that is only ..., can't be read as front matter: GitHub may
# render what follows as Markdown, links included. So the post fails, as a fault in the post rather than in perl: the
# output names the post and the fault, and says neither "perl failed" nor that a tool failed.
# expect_post_fail <name> <root> <text the output must name>
expect_post_fail() {
  local name="$1" root="$2" text="$3"
  run "$root"
  if [[ $STATUS -eq 1 && "$OUTPUT" == *docs/blogs/2026-01-01-pr-1-post.md*"$text"* && "$OUTPUT" != *"perl failed"* &&
    "$OUTPUT" != *"A tool failed"* ]]; then
    pass "$name"
  else
    fail "$name" "exit $STATUS, want 1, the output naming the post and $text, and no perl or tool failure"
  fi
}
# unclosed_site <name> <post>: a fixture root like site's, with one post written exactly as <post>. Prints the root.
unclosed_site() {
  local root="$TMP/$1"
  mkdir -p "$root/docs/adr" "$root/docs/blogs"
  printf -- '%s\n' "$2" > "$root/docs/blogs/2026-01-01-pr-1-post.md"
  echo "$root"
}
expect_post_fail "a front matter that is never closed fails the post" \
  "$(unclosed_site title-unclosed $'---\npost_title: "A post"\n# A post\n\nA clean post.')" "never closed"
expect_post_fail "a link after a front matter that is never closed fails the post" \
  "$(unclosed_site title-unclosed-link $'---\npost_title: "A post"\n# A post\n\nSee [x](src/A.cs).')" "never closed"
expect_post_fail "a ... line in the front matter fails the post" \
  "$(front_matter_site title-dots $'post_title: "A post"\n...\nSee [x](src/A.cs).' 'A clean post.')" "holds a '...' line"
expect_post_fail "a link before a ... line in the front matter fails the post" \
  "$(unclosed_site title-dots-hidden $'---\n[x](src/A.cs)\n...\n# A post\n\nA clean post.')" "holds a '...' line"
expect_fail "a --- after the first line opens no front matter, so a link after it still fails" \
  "$(site title-rule $'Before.\n\n---\n[x](src/A.cs)\n---')" "(src/A.cs)"
# The ADR scan still reads the whole post, front matter included.
expect_fail "a post_title naming a missing docs/adr/ record still fails" \
  "$(front_matter_site title-adr 'post_title: "docs: see docs/adr/0099-missing.md"' 'A clean post.')" docs/adr/0099-missing.md

# A reported target is printed with anything but letters, digits and ._/#- masked, so it can't move the cursor, colour the log or
# write over a line: the PR text it came from is anyone's.
run "$(site masked $'See [x](a\e[2K\e[1G::error::spoof%0Ab).')"
if [[ $STATUS -ne 1 ]]; then
  fail "a reported target is masked" "exit $STATUS, want 1"
elif [[ "$OUTPUT" == *$'\e'* ]]; then
  fail "a reported target is masked" "the output holds an escape character"
elif ! grep -qF -- "the link (a??2K??1G??error??spoof?0Ab) doesn't resolve" <<< "$OUTPUT"; then
  fail "a reported target is masked" "the output doesn't name the masked target"
else
  pass "a reported target is masked"
fi

# An escaped "]" closes no link, so the text after it is no target; after an escaped backslash (an even run), the "]" is real.
expect_pass "an escaped bracket makes no link" "$(site escaped-bracket '\[x\](src/A.cs) is text.')"
expect_fail "a link after an escaped backslash still fails" "$(site escaped-backslash '[x\\](src/A.cs)')" "(src/A.cs)"

# The ADR path fixtures: #30's elided path, and a full one.
expect_pass "a post naming a docs/adr/ record that exists passes" \
  "$(site adr-path 'Changed: docs/adr/0004-a-record.md (+1 / -1).')"
expect_fail "a post naming an elided docs/adr/ path fails, naming the post and the path" \
  "$(site adr-elided 'Changed: docs/adr/0004-...md, its Status line.')" \
  docs/blogs/2026-01-01-pr-1-post.md docs/adr/0004-...md
expect_fail "a post naming a missing docs/adr/ record fails" \
  "$(site adr-missing 'See docs/adr/0099-missing.md.')" docs/adr/0099-missing.md

# Code isn't a link: the release workflow copies a PR's description into its post as written, and a code span or a
# fenced block can hold text shaped like a link. Only the links outside them are checked (#31's review).
FENCE='```'
TICK='`'
expect_pass "a link-shaped call inside a code span isn't a link" \
  "$(site span "Calls ${TICK}handlers[i](args)${TICK} and ${TICK}${TICK}a[0](b) c${TICK}${TICK} in turn.")"
expect_pass "a link-shaped call inside a fenced block isn't a link" \
  "$(site fence "$(printf 'Before.\n\n%sjs\nhandlers[i](args);\n%s\n\nAfter.' "$FENCE" "$FENCE")")"
expect_pass "a link-shaped call inside a ~~~ fence isn't a link" \
  "$(site tilde-fence "$(printf 'Before.\n\n~~~\nmap[k](v)\n~~~\n\nAfter.')")"
expect_fail "a bad link after a code span and a fenced block still fails" \
  "$(site code-then-link "$(printf '%shandlers[i](args)%s\n\n%s\nx[0](y)\n%s\n\nSee [ADR](docs/adr/0004-a-record.md).' \
    "$TICK" "$TICK" "$FENCE" "$FENCE")")" "the link (docs/adr/0004-a-record.md)"
run "$(site code-only-names-link "$(printf '%shandlers[i](args)%s and [ADR](notes.md).' "$TICK" "$TICK")")"
if grep -qF '(args)' <<< "$OUTPUT" || ! grep -qF '(notes.md)' <<< "$OUTPUT"; then
  fail "only the link outside the span is reported" "want notes.md reported and args not"
else
  pass "only the link outside the span is reported"
fi
# A run of 3 backticks with another backtick after it on the line is a code span, not a fence, so it hides nothing
# after it. A <code> element isn't code to the check: ReleasePost writes the symbols inside it as entities.
expect_fail "a link after an inline triple-backtick span on the same line still fails" \
  "$(site inline-triple "${FENCE}x${FENCE} then [y](missing.md).")" "the link (missing.md)"
expect_fail "a link in a later paragraph after an inline triple-backtick span still fails" \
  "$(site inline-triple-later "$(printf '%sx%s then more.\n\nLater, [y](missing.md).' "$FENCE" "$FENCE")")" \
  "the link (missing.md)"
expect_fail "a link inside a <code> element still fails" \
  "$(site code-element '<code>[x](missing.md)</code>')" "the link (missing.md)"
# ReleasePost writes a code block that names a home path as one line of <pre><code>, every symbol and line break an
# entity (#226). The line is prose to the check, and it holds no link, because no bracket is left in it. One that did
# hold a link would still fail.
expect_pass "a <pre><code> line with every symbol as an entity holds no link" \
  "$(site pre-code '<pre><code>cd &#47;tmp&#47;x&#10;handlers&#91;i&#93;&#40;args&#41;</code></pre>')"
expect_fail "a link inside a <pre><code> line still fails" \
  "$(site pre-code-link '<pre><code>[x](missing.md)</code></pre>')" "the link (missing.md)"
# ReleasePost writes a relative target into a folder named home with the slash after it as an entity (#226). The check
# decodes no entity and drops a target's #anchor, so the entity's "#" cuts the path at "../home&", which names no file,
# though the file is there: the post is held. The same target with the slash resolves, which shows the entity is what
# holds it.
ENTITY_ROOT="$(site entity-target '[a](../home&#47;user/x.md)')"
mkdir -p "$ENTITY_ROOT/docs/home/user"
echo "# A file" > "$ENTITY_ROOT/docs/home/user/x.md"
expect_fail "a target with an entity for a slash names no file, though the file exists" \
  "$ENTITY_ROOT" "home?#47?user/x.md) doesn't resolve from docs/blogs/"
SLASH_ROOT="$(site slash-target '[a](../home/user/x.md)')"
mkdir -p "$SLASH_ROOT/docs/home/user"
echo "# A file" > "$SLASH_ROOT/docs/home/user/x.md"
expect_pass "the same target with the slash resolves" "$SLASH_ROOT"
# A backslash-escaped backtick is a literal backtick, not a span's opener, so a link after it is read. Inside a span a
# backslash is literal, so a backslash before the span's closing backtick doesn't escape it, and an escaped backslash
# before a backtick leaves that backtick free to open a span (#38's review).
expect_fail "a link after an escaped backtick still fails" \
  "$(site escaped-tick "\\${TICK}[y](missing.md)${TICK} and more.")" "the link (missing.md)"
expect_fail "a link after a span that ends in a backslash still fails" \
  "$(site span-backslash "${TICK}a\\${TICK}[y](missing.md)${TICK}")" "the link (missing.md)"
expect_pass "a link-shaped text in a span after an escaped backslash isn't a link" \
  "$(site escaped-backslash "\\\\${TICK}[y](missing.md)${TICK}")"
# A code span can wrap onto the next lines of its paragraph, as a PR description's prose does, so the text inside is
# code there too. A blank line or a fence ends the paragraph, so a backtick left open before one opens no span (#51).
expect_pass "a link-shaped call in a code span that wraps onto the next line isn't a link" \
  "$(site span-wraps "$(printf 'Calls %shandlers[i](args)\nfor each%s in turn.' "$TICK" "$TICK")")"
expect_pass "a link-shaped call on a code span's later line isn't a link" \
  "$(site span-later-line "$(printf 'Calls %sx\ny\nhandlers[i](args)%s too.' "$TICK" "$TICK")")"
expect_fail "a link after a code span that wrapped still fails" \
  "$(site after-wrapped "$(printf 'Calls %sx\ny%s then [y](missing.md).' "$TICK" "$TICK")")" "the link (missing.md)"
expect_fail "a backtick a blank line leaves open opens no span, so the link after it still fails" \
  "$(site blank-ends-span "$(printf 'Calls %sx\n\nThen [y](missing.md)%s.' "$TICK" "$TICK")")" "the link (missing.md)"
expect_fail "a backtick a fence leaves open opens no span, so the link after the fence still fails" \
  "$(site fence-ends-span "$(printf 'Calls %sx\n%s\ncode\n%s\nThen [y](missing.md)%s.' "$TICK" "$FENCE" "$FENCE" "$TICK")")" \
  "the link (missing.md)"
# Indented code is code, as ReleasePost.RepoLinks reads it, so the text in it is left as written there and isn't read
# here. A 4-column line that continues a paragraph, and the line after indented code, are prose.
expect_pass "a link-shaped call in indented code isn't a link" \
  "$(site indented "$(printf 'Before.\n\n    handlers[i](args)\n\n\tmap[k](v)\n\nAfter.')")"
expect_fail "a link on a 4-column line that continues a paragraph still fails" \
  "$(site indented-continues "$(printf 'Before\n    [y](missing.md)')")" "the link (missing.md)"
expect_fail "a link on the line after indented code still fails" \
  "$(site after-indented "$(printf 'Before.\n\n    code\n[y](missing.md)')")" "the link (missing.md)"
# A dropped code span leaves a space, so the text either side of it doesn't join into a link that isn't in the post.
expect_pass "a code span between a ] and a ( makes no link" \
  "$(site span-between "$(printf 'x]%sy%s(missing.md)' "$TICK" "$TICK")")"

# Substrings aren't the term: a post lists every file its PR changed, so a path that only holds an old script's name
# inside a longer word passes (#31's review). The old names themselves still fail.
expect_pass "file paths that hold the old gate script's name inside a longer word pass" \
  "$(site decoys "Changed: ${TICK}scripts/navigate.sh${TICK}, ${TICK}src/aggregate.sh${TICK}, lib/propagate.sh, ci/aggregate-checks.yml.")"
expect_fail "the old gate script's own path still fails" "$(site gate-path "Changed: ${TICK}.github/ci/$GATE_SH${TICK}.")" "$GATE_SH"
expect_fail "the old gate checks' name still fails" \
  "$(site old-checks-name "Removed $GATE_CHECKS.sh.")" "$GATE_CHECKS"

expect_fail "a root without docs/blogs fails" "$TMP/nowhere" docs/blogs

# A perl, grep or sort that fails fails the post, rather than reading as a post with no links or ADR paths. Each shim
# fails one command, named by <tool> and an argument that matches <glob>, and passes every other call to the real one;
# the case must exit 1 and print its own message, so a shim that breaks something else can't pass it. The closing
# error then blames the tool, not the post: it says to rerun the job, and doesn't say to reword the post.
SHIMMED="$(site shimmed 'See [ADR 0004](../adr/0004-a-record.md) and docs/adr/0004-a-record.md.')"
# run_shimmed <tool> <glob> <status>: the script on SHIMMED, with <tool> exiting <status> on an argument matching <glob>.
run_shimmed() {
  local tool="$1" glob="$2" status="$3" shim="$TMP/shim-$1"
  rm -rf "$shim" && mkdir -p "$shim"
  # The shebang names the real bash, resolved before the shim folder goes on PATH: a shim named bash that ran through
  # env would find itself and loop.
  # shellcheck disable=SC2016 # the shim's own $arg and $@, written as they are
  printf '#!%s\nfor arg; do [[ "$arg" == %s ]] && exit %d; done\nexec %q "$@"\n' "$(type -P bash)" "$glob" "$status" \
    "$(type -P "$tool")" > "$shim/$tool"
  chmod +x "$shim/$tool"
  OUTPUT="$(cd "$TMP" && PATH="$shim:$PATH" bash "$SCRIPT" "$SHIMMED" 2>&1)"
  STATUS=$?
}
TOOL_FAILED="A tool failed reading a blog post"
# expect_shim_fail <name> <tool> <glob> <text the output must name>
expect_shim_fail() {
  local name="$1" text="$4"
  run_shimmed "$2" "$3" 2
  if [[ $STATUS -eq 1 && "$OUTPUT" == *"$text"* && "$OUTPUT" == *"$TOOL_FAILED"* && "$OUTPUT" != *"Reword it"* ]]; then
    pass "$name"
  else
    fail "$name" "exit $STATUS, want 1, the output naming $text and the tool-failure closing error, and no Reword it"
  fi
}
expect_shim_fail "a grep that fails reading a post's links fails the post" grep -ozP "grep failed reading its links"
# prose() is the only perl call whose script holds "sub flush", and only its guard prints "perl failed reading its
# prose", so this case passing proves the shim hit prose().
expect_shim_fail "a perl that fails reading a post's prose fails the post" perl '*"sub flush"*' "perl failed reading its prose"
expect_shim_fail "a grep that fails reading a post's ADR paths fails the post" grep '*"docs/adr/\K"*' \
  "grep failed reading its ADR paths"
expect_shim_fail "a sort that fails reading a post's ADR paths fails the post" sort -u "sort failed reading its ADR paths"
# A post that can't be read fails with its own error, not by coupling: perl -ne warns on a file it can't open and exits
# 0, which would read as a post with no links (#93). Root reads a chmod 000 file, so when the post stays readable the
# case fails rather than skips: a skip would pass a run that never checked the guard. The guard runs before prose(), so
# perl never warns "Can't open", and the post's later checks skip it. It's left out of the cp into config-pins' scratch
# repo too (#166), so it gets exactly one ::error:: before the closing one: every ::error:: line is counted, not only
# those naming the post, so a cp error for it fails the case.
UNREADABLE="$(site unreadable 'See [ADR 0004](../adr/0004-a-record.md) and docs/adr/0004-a-record.md.')"
chmod 000 "$UNREADABLE/docs/blogs/2026-01-01-pr-1-post.md"
if [[ -r "$UNREADABLE/docs/blogs/2026-01-01-pr-1-post.md" ]]; then
  OUTPUT="EUID $EUID"
  fail "an unreadable post fails with its own error" "chmod 000 left the post readable (run as root?), so the guard can't be checked"
  fail "an unreadable post gets one error, before perl reads it" "chmod 000 left the post readable (run as root?)"
else
  run "$UNREADABLE"
  if [[ $STATUS -eq 1 && "$OUTPUT" == *"docs/blogs/2026-01-01-pr-1-post.md: it can't be read, so it wasn't checked"* &&
    "$OUTPUT" == *"$TOOL_FAILED"* && "$OUTPUT" != *"Reword it"* ]]; then
    pass "an unreadable post fails with its own error"
  else
    fail "an unreadable post fails with its own error" \
      "exit $STATUS, want 1, the output naming the post as unreadable and the tool-failure closing error, and no Reword it"
  fi
  errors="$(grep '^::error::' <<< "$OUTPUT" | grep -vF "::error::$TOOL_FAILED")"
  error_count="$(grep -c . <<< "$errors")"
  if [[ "$errors" == "::error::docs/blogs/2026-01-01-pr-1-post.md: "* && "$error_count" == 1 &&
    "$OUTPUT" != *"Can't open"* ]]; then
    pass "an unreadable post gets one error, before perl reads it"
  else
    fail "an unreadable post gets one error, before perl reads it" \
      "$error_count ::error:: lines before the closing one, want 1, naming the post, and no Can't open from perl"
  fi
fi
chmod 644 "$UNREADABLE/docs/blogs/2026-01-01-pr-1-post.md"
# An unreadable post among readable ones is left out of the cp, so cp neither fails nor prints an error, and the
# readable post still reaches config-pins: its forbidden term is reported (#166).
UNREADABLE_PAIR="$(site unreadable-pair 'A post.' "Done as in $TICKETS.")"
chmod 000 "$UNREADABLE_PAIR/docs/blogs/2026-01-01-pr-1-post.md"
if [[ -r "$UNREADABLE_PAIR/docs/blogs/2026-01-01-pr-1-post.md" ]]; then
  OUTPUT="EUID $EUID"
  fail "an unreadable post gets no cp error, and a readable one is still checked for terms" \
    "chmod 000 left the post readable (run as root?)"
else
  run "$UNREADABLE_PAIR"
  errors="$(grep '^::error::' <<< "$OUTPUT" | grep -vF "::error::$TOOL_FAILED")"
  error_count="$(grep -c . <<< "$errors")"
  if [[ $STATUS -eq 1 && "$OUTPUT" != *"cp:"* && "$OUTPUT" != *"cp couldn't"* && "$error_count" == 1 &&
    "$errors" == "::error::docs/blogs/2026-01-01-pr-1-post.md: it can't be read"* &&
    "$OUTPUT" == *"docs/blogs/2026-01-02-pr-2-post.md"* && "$OUTPUT" == *"$TICKETS"* ]]; then
    pass "an unreadable post gets no cp error, and a readable one is still checked for terms"
  else
    fail "an unreadable post gets no cp error, and a readable one is still checked for terms" \
      "exit $STATUS and $error_count errors before the closing one, want 1 and 1, no cp error, and the readable post's term hit"
  fi
fi
chmod 644 "$UNREADABLE_PAIR/docs/blogs/2026-01-01-pr-1-post.md"
# config-pins.test.sh that can't run (an exit other than 0) is a tool failure, not a term hit.
expect_shim_fail "a config-pins run that fails leaves the terms unchecked and fails the check" bash '*config-pins.test.sh' \
  "terms weren't checked"
if [[ "$OUTPUT" == *"names a term the config pins forbid"* ]]; then
  fail "a config-pins run that fails isn't reported as a term hit" "the output says a post names a forbidden term"
else
  pass "a config-pins run that fails isn't reported as a term hit"
fi
# A cp that fails copying the posts into config-pins' scratch repo fails the check with its own error, as a tool
# failure, rather than leaving a post it didn't copy out of the terms check unreported (#166). The shim fails the cp
# whose argument is the scratch docs/blogs/ folder, the only one that ends in it, so no chmod is needed and the case
# runs the same as root. The error names no post: a post's name is printed only once it passes safe_name.
expect_shim_fail "a cp that fails copying the posts for config-pins fails the check" cp '*/docs/blogs/' \
  "cp couldn't copy the posts into config-pins' scratch repo"
if [[ "$OUTPUT" == *"2026-01-01-pr-1-post"* ]]; then
  fail "a cp that fails copying the posts names no post" "the output names the post"
else
  pass "a cp that fails copying the posts names no post"
fi
# Exit 1 is a term hit only with a FAIL line: config-pins runs set -u, and a variable it can't read aborts it, with
# exit 1 on some bash versions and no FAIL line.
run_shimmed bash '*config-pins.test.sh' 1
if [[ $STATUS -eq 1 && "$OUTPUT" == *"terms weren't checked"* && "$OUTPUT" == *"$TOOL_FAILED"* &&
  "$OUTPUT" != *"Reword it"* && "$OUTPUT" != *"names a term"* ]]; then
  pass "a config-pins exit 1 with no FAIL line is a tool failure, not a term hit"
else
  fail "a config-pins exit 1 with no FAIL line is a tool failure, not a term hit" \
    "exit $STATUS, want 1, terms weren't checked and the tool-failure closing error, and no Reword it or names a term"
fi
# A git grep that fails inside config-pins (exit 128, as a git without PCRE gives on grep -P) makes it exit 2: a tool
# failure, not a term hit (#94).
run_shimmed git grep 128
if [[ $STATUS -eq 1 && "$OUTPUT" == *"couldn't run (exit 2)"* && "$OUTPUT" == *"$TOOL_FAILED"* &&
  "$OUTPUT" == *"git grep"*"failed (exit 128)"* && "$OUTPUT" != *"Reword it"* && "$OUTPUT" != *"names a term"* ]]; then
  pass "a git grep that fails in config-pins is a tool failure, not a term hit"
else
  fail "a git grep that fails in config-pins is a tool failure, not a term hit" \
    "exit $STATUS, want 1, config-pins' exit 2, its git grep error and the tool-failure closing error, and no Reword it"
fi
# A find or sort that fails listing the posts ends the run before any post is read, as there's no list to read.
# expect_list_fail <name> <tool> <glob> <status>
expect_list_fail() {
  run_shimmed "$2" "$3" "$4"
  if [[ $STATUS -eq 1 && "$OUTPUT" == *"Couldn't list the posts"* ]]; then
    pass "$1"
  else
    fail "$1" "exit $STATUS, want 1 and the output naming Couldn't list the posts"
  fi
}
expect_list_fail "a find that fails listing the posts fails the check" find '*' 1
expect_list_fail "a sort that fails sorting the post list fails the check" sort -z 2

# A docs/blogs with no posts passes, and says so.
mkdir -p "$TMP/empty/docs/blogs"
expect_pass "a docs/blogs with no posts passes" "$TMP/empty"
if [[ "$OUTPUT" == *"0 blog post(s)"* ]]; then
  pass "a docs/blogs with no posts reports 0 posts"
else
  fail "a docs/blogs with no posts reports 0 posts" "the output doesn't name 0 blog post(s)"
fi

# A post's name is printed in the log, so a name with anything but letters, digits, '.', '_' or '-' fails the run
# before any post is read, and the error doesn't print it: a line break in one could start a workflow command.
REJECTED="has a name with a character other than"
INJECTED_SITE="$(site injected-name 'A clean post.')"
printf '# A post\n\nSee [x](missing.md).\n' > "$INJECTED_SITE/docs/blogs/2026-01-02-pr-2-a"$'\n'"::warning::injected.md"
run "$INJECTED_SITE"
warnings="$(grep -c '^::warning::' <<< "$OUTPUT")"
if [[ $STATUS -eq 1 && "$OUTPUT" == *"$REJECTED"* && $warnings -eq 0 && "$OUTPUT" != *injected* ]]; then
  pass "a post named with a line break and a workflow command is rejected without printing its name"
else
  fail "a post named with a line break and a workflow command is rejected without printing its name" \
    "exit $STATUS and $warnings ::warning:: lines, want 1, the rejection, 0 and no 'injected'"
fi
NEWLINE_SITE="$(site newline-name 'A clean post.')"
printf '# A post\n\nA clean post.\n' > "$NEWLINE_SITE/docs/blogs/2026-01-02-pr-2-a"$'\n'"b.md"
expect_fail "a post named with a line break, read whole, is rejected" "$NEWLINE_SITE" "$REJECTED"
# The name check reads [A-Za-z0-9] in the C locale: under en_US.UTF-8 a bracket range matches é too. The case needs
# that locale, so it fails, rather than skips, where it's missing (ubuntu-latest ships it).
ACCENT_NAME="2026-01-02-pr-2-caf"$'\xc3\xa9'".md"
if ! locale -a 2> /dev/null | grep -qiE '^en_US\.utf-?8$'; then
  OUTPUT="$(locale -a 2>&1)"
  fail "a post named with é is rejected under en_US.UTF-8" "the en_US.UTF-8 locale isn't installed, so this case can't run"
else
  ACCENT_SITE="$(site accent-name 'A clean post.')"
  printf '# A post\n\nA clean post.\n' > "$ACCENT_SITE/docs/blogs/$ACCENT_NAME"
  OUTPUT="$(cd "$TMP" && LC_ALL=en_US.UTF-8 bash "$SCRIPT" "$ACCENT_SITE" 2>&1)"
  STATUS=$?
  if [[ $STATUS -eq 1 && "$OUTPUT" == *"$REJECTED"* && "$OUTPUT" != *"$ACCENT_NAME"* && "$OUTPUT" != *caf* ]]; then
    pass "a post named with é is rejected under en_US.UTF-8"
  else
    fail "a post named with é is rejected under en_US.UTF-8" "exit $STATUS, want 1, the rejection, and no name"
  fi
fi

# The repo itself: its own posts pass, and the required markdownlint job runs the check.
run "$ROOT"
if [[ $STATUS -eq 0 ]]; then
  pass "the repo's own posts pass"
else
  fail "the repo's own posts pass" "exit $STATUS, want 0"
fi
OUTPUT="$(cd "$TMP" && bash "$SCRIPT" 2>&1)"
STATUS=$?
if [[ $STATUS -eq 0 ]]; then
  pass "with no <root>, the script checks the repo it's in"
else
  fail "with no <root>, the script checks the repo it's in" "exit $STATUS, want 0"
fi
OUTPUT=""
# It runs the base's copy, taken into RUNNER_TEMP, over the PR's tree (#256); BaseCheckerTests runs the two steps.
if awk '/^  markdownlint:/ { job = 1; next } /^  [a-z]/ { job = 0 }
  job && /run: bash "\$RUNNER_TEMP\/base\/\.github\/ci\/check-blog-posts\.sh" "\$GITHUB_WORKSPACE"$/ { found = 1 }
  END { exit !found }' "$WORKFLOW"; then
  pass "Lint Markdown's markdownlint job runs the base's copy of .github/ci/check-blog-posts.sh"
else
  fail "Lint Markdown's markdownlint job runs the base's copy of .github/ci/check-blog-posts.sh" "no such step in $WORKFLOW"
fi
if grep -qF -e "$D4_WORD" -e "$TICKETS" "$SCRIPT" 2> /dev/null; then
  OUTPUT="$(grep -nF -e "$D4_WORD" -e "$TICKETS" "$SCRIPT")"
  fail "check-blog-posts.sh holds no copy of config-pins' terms" "it names one"
else
  pass "check-blog-posts.sh holds no copy of config-pins' terms"
fi

echo
echo "check blog posts: $PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
