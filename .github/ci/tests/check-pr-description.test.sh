#!/usr/bin/env bash
# Tests for .github/ci/check-pr-description.sh, the check that a PR's title, description and commit subjects stay
# within the repo's config pins while the PR is open. The release workflow copies them into the PR's blog post, and a
# post that names a pinned term fails its blog PR, after the PR has merged and its text can no longer be fixed in
# review (#51; #50 found the commit subjects go into the post too).
#
# The contract these cases pin down:
#
#   PR_NUMBER=<n> PR_TITLE=<title> PR_BODY=<description> PR_COMMITS=<subjects, one per line> \
#     bash .github/ci/check-pr-description.sh [<root>]
#
#   - Forbidden terms: the title, the description and the commit subjects are written to a scratch repo as
#     docs/blogs/pr-<n>-title.md, pr-<n>-description.md and pr-<n>-commits.md, where a post would be, and run through
#     config-pins.test.sh --terms-only, so they fail on any term config-pins forbids, and the two can't drift apart.
#     The output names the part that holds the term.
#   - ADR paths: every docs/adr/NNNN-*.md they name, linked or not, must be a record in <root>/docs/adr (default <root>:
#     the repo the script is in), as AdrLinkTests and check-blog-posts.sh require of the post (#30's post named an
#     elided docs/adr/0004-...md). A repo-relative link in prose isn't checked further: ReleasePost.RepoLinks rewrites
#     it so it resolves from docs/blogs/.
#   - ADR links in code: RepoLinks leaves code as written, and AdrLinkTests.MarkdownFiles_RelativeAdrLinks_
#     ResolveFromTheLinkingFile reads the post with its code, so a relative link to an adr/ record (its pattern) inside
#     a code span, one that wraps over lines, a fence or indented code must resolve from docs/blogs/ as written. Code is
#     what check-blog-posts.sh --prose drops, and any line indented 4 or more columns once its quote and list markers
#     are stripped, which CommonMark can read as code after a heading, in a quote or in a list item.
#   - No PR is exempt, Dependabot's and the release workflow's included.
#   - Exit 0 when all of it passes, 1 when a part fails, 2 when PR_NUMBER isn't a number.
#
# Each case runs the script with fixture text and a fixture root, so nothing in the repo is read or changed, except the
# last cases, which check the script and the workflow that runs it.
# Usage: bash .github/ci/tests/check-pr-description.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
SCRIPT="$ROOT/.github/ci/check-pr-description.sh"
WORKFLOW="$ROOT/.github/workflows/pr-description.yml"
TMP="$(mktemp -d)"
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

# A fixture root with one record, docs/adr/0004-a-record.md.
SITE="$TMP/site"
mkdir -p "$SITE/docs/adr"
echo "# A record" > "$SITE/docs/adr/0004-a-record.md"

# run <title> <description> <commit subjects>: the script from another folder, on PR 7, its output in OUTPUT and its
# exit in STATUS.
run() {
  OUTPUT="$(cd "$TMP" && PR_NUMBER=7 PR_TITLE="$1" PR_BODY="$2" PR_COMMITS="$3" bash "$SCRIPT" "$SITE" 2>&1)"
  STATUS=$?
}

# expect_pass <name> <title> <description> <commit subjects>
expect_pass() {
  run "$2" "$3" "$4"
  if [[ $STATUS -eq 0 ]]; then pass "$1"; else fail "$1" "exit $STATUS, want 0"; fi
}

# expect_fail <name> <title> <description> <commit subjects> <text the output must name>...
expect_fail() {
  local name="$1" text
  run "$2" "$3" "$4"
  shift 4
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

# Each term is split in two, so config-pins doesn't find it in this file.
GATE_SH="gate"".sh"
DOTFILES="mpaulosky/""dotfiles"
TICKETS="Ticket""Manager"
TITLE="fix(ci): Check a thing"
CLEAN="$(printf '## Why\n\nIt was broken. See [ADR 0004](docs/adr/0004-a-record.md#context) and #12.\n')"

expect_pass "a clean title, description and commits pass" "$TITLE" "$CLEAN" "$(printf 'fix(ci): Check a thing\ntest(ci): Pin it')"
expect_pass "an empty description and no commits pass" "$TITLE" "" ""
expect_pass "a repo-relative link to an ADR record passes, which RepoLinks rewrites in the post" \
  "$TITLE" "See [ADR 0004](docs/adr/0004-a-record.md) and docs/adr/0004-a-record.md." ""

expect_fail "a description naming the old gate script fails, naming the part and the pin" \
  "$TITLE" "Drops scripts/$GATE_SH." "" pr-7-description.md "$GATE_SH"
expect_fail "a description naming the owner's dotfiles repo fails" "$TITLE" "See $DOTFILES." "" "$DOTFILES"
expect_fail "a title naming another of the owner's repos fails, naming the title" \
  "fix: Do it as in $TICKETS" "$CLEAN" "" pr-7-title.md "$TICKETS"
expect_fail "a commit subject naming a pinned term fails, naming the commits" \
  "$TITLE" "$CLEAN" "$(printf 'fix(ci): Check a thing\nchore: Drop %s' "$GATE_SH")" pr-7-commits.md "$GATE_SH"
run "$TITLE" "Drops scripts/$GATE_SH." ""
if grep -qF -e pr-7-title.md -e pr-7-commits.md <<< "$OUTPUT"; then
  fail "only the part that holds the term is named" "the output names a clean part"
else
  pass "only the part that holds the term is named"
fi

expect_fail "a description naming an elided docs/adr/ path fails, naming the path" \
  "$TITLE" "Changed: docs/adr/0004-...md, its Status line." "" "docs/adr/0004-...md"
expect_fail "a description naming a missing docs/adr/ record fails" \
  "$TITLE" "See docs/adr/0099-missing.md." "" "docs/adr/0099-missing.md"
expect_fail "a commit subject naming a missing docs/adr/ record fails" \
  "$TITLE" "$CLEAN" "docs: Edit docs/adr/0099-missing.md" "docs/adr/0099-missing.md"
expect_fail "a link to a missing ADR record fails" "$TITLE" "See [it](docs/adr/0099-missing.md)." "" "docs/adr/0099-missing.md"

# A relative ADR link inside code stays as written in the post, where AdrLinkTests reads it from docs/blogs/, so a
# repo-relative one breaks main after the blog PR merges. One that resolves from docs/blogs/ is fine in code.
TICK='`'
FENCE='```'
IN_CODE="is in code"
expect_fail "a repo-relative ADR link in a code span fails, naming the part, the link and the code" \
  "$TITLE" "See ${TICK}[ADR](docs/adr/0004-a-record.md)${TICK} now." "" \
  pr-7-description.md "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_fail "a repo-relative ADR link in a code span that wraps over lines fails" \
  "$TITLE" "$(printf 'Run %sx\n[ADR](docs/adr/0004-a-record.md#context)%s now.' "$TICK" "$TICK")" "" \
  "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_fail "a repo-relative ADR link in a fence fails" \
  "$TITLE" "$(printf 'Before.\n\n%stext\n[ADR](docs/adr/0004-a-record.md)\n%s\n' "$FENCE" "$FENCE")" "" \
  "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_fail "a repo-relative ADR link in indented code fails" \
  "$TITLE" "$(printf 'Before.\n\n    [ADR](docs/adr/0004-a-record.md)\n')" "" "(docs/adr/0004-a-record.md)" "$IN_CODE"
# CommonMark reads indented code right after a heading, and in a quote once its markers are stripped, and ReleasePost
# fences it in the post. The check fails any relative ADR link on a line indented 4 or more columns after its quote
# markers, which fails some prose too (a 4-column line that continues a paragraph): the author writes ../adr/ there.
expect_fail "a repo-relative ADR link in indented code right after a heading fails" \
  "$TITLE" "$(printf '# Heading\n    [ADR](docs/adr/0004-a-record.md)\n')" "" "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_fail "a repo-relative ADR link in indented code in a quote fails" \
  "$TITLE" "$(printf '> Quote\n>\n>     [ADR](docs/adr/0004-a-record.md)\n')" "" "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_fail "a repo-relative ADR link in indented code in a nested quote fails" \
  "$TITLE" "$(printf '> > Quote\n> >\n> >     [ADR](docs/adr/0004-a-record.md)\n')" "" "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_fail "a repo-relative ADR link on a 4-column line that continues a paragraph fails too" \
  "$TITLE" "$(printf 'Before\n    [ADR](docs/adr/0004-a-record.md)\n')" "" "(docs/adr/0004-a-record.md)" "$IN_CODE"
# A list item whose content opens 5 or more columns past its marker holds indented code, which the post fences too, so
# the check strips list markers as well as quote markers before it measures the indent.
expect_fail "a repo-relative ADR link in indented code in a - list item fails" \
  "$TITLE" "$(printf -- '-     [ADR](docs/adr/0004-a-record.md)\n')" "" "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_fail "a repo-relative ADR link in indented code in a 1. list item fails" \
  "$TITLE" "$(printf '1.     [ADR](docs/adr/0004-a-record.md)\n')" "" "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_fail "a repo-relative ADR link in indented code after a tab past the list marker fails" \
  "$TITLE" "$(printf -- '-\t\t[ADR](docs/adr/0004-a-record.md)\n')" "" "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_fail "a repo-relative ADR link in indented code in a nested list item fails" \
  "$TITLE" "$(printf -- '- Item\n  -     [ADR](docs/adr/0004-a-record.md)\n')" "" "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_fail "a repo-relative ADR link in indented code in a list item in a quote fails" \
  "$TITLE" "$(printf '> -     [ADR](docs/adr/0004-a-record.md)\n')" "" "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_pass "a repo-relative ADR link in a list item's prose passes, which RepoLinks rewrites in the post" \
  "$TITLE" "$(printf -- '- See [ADR](docs/adr/0004-a-record.md).\n1. And [ADR](docs/adr/0004-a-record.md).\n')" ""
expect_pass "a repo-relative ADR link 4 columns past a list marker passes, as that is the item's prose" \
  "$TITLE" "$(printf -- '-    [ADR](docs/adr/0004-a-record.md)\n')" ""
expect_pass "an ADR link in indented code after a heading that resolves from docs/blogs/ passes" \
  "$TITLE" "$(printf '# Heading\n    [ADR](../adr/0004-a-record.md)\n')" ""
# Text either side of a dropped code span isn't joined, so it makes no link that would even out the count.
expect_fail "a code span between a ] and a ( makes no link that hides an ADR link in a fence" \
  "$TITLE" "$(printf 'x]%sy%s(docs/adr/0004-a-record.md)\n\n%stext\n[ADR](docs/adr/0004-a-record.md)\n%s\n' "$TICK" "$TICK" "$FENCE" "$FENCE")" "" \
  "(docs/adr/0004-a-record.md)" "$IN_CODE"
expect_fail "an adr/ link in a code span fails" \
  "$TITLE" "See ${TICK}[ADR](adr/0004-a-record.md)${TICK}." "" "(adr/0004-a-record.md)" "$IN_CODE"
expect_pass "a numbered link outside an adr/ folder passes in code, as AdrLinkTests reads only adr/ links" \
  "$TITLE" "See ${TICK}[step](notes/0001-a-step.md)${TICK}." ""
expect_fail "a repo-relative ADR link in a commit subject's code span fails, naming the commits" \
  "$TITLE" "$CLEAN" "docs: Link ${TICK}[ADR](docs/adr/0004-a-record.md)${TICK}" pr-7-commits.md "$IN_CODE"
expect_fail "the same ADR link in prose and in code fails" \
  "$TITLE" "See [ADR](docs/adr/0004-a-record.md), written ${TICK}[ADR](docs/adr/0004-a-record.md)${TICK}." "" "$IN_CODE"
expect_pass "a repo-relative ADR link in prose passes beside code, which RepoLinks rewrites in the post" \
  "$TITLE" "$(printf 'See [ADR](docs/adr/0004-a-record.md) and %sx%s.\n\n%s\nrun\n%s\n' "$TICK" "$TICK" "$FENCE" "$FENCE")" ""
expect_pass "an ADR link in code that resolves from docs/blogs/ passes" \
  "$TITLE" "See ${TICK}[ADR](../adr/0004-a-record.md)${TICK}." ""
run "$TITLE" "See ${TICK}[ADR](docs/adr/0004-a-record.md)${TICK}." ""
if grep -qF -e pr-7-title.md -e pr-7-commits.md <<< "$OUTPUT"; then
  fail "only the part that holds the ADR link in code is named" "the output names a clean part"
else
  pass "only the part that holds the ADR link in code is named"
fi

OUTPUT="$(cd "$TMP" && PR_NUMBER=x PR_TITLE="$TITLE" PR_BODY="" PR_COMMITS="" bash "$SCRIPT" "$SITE" 2>&1)"
STATUS=$?
if [[ $STATUS -eq 2 ]]; then pass "a PR_NUMBER that isn't a number exits 2"; else fail "a PR_NUMBER that isn't a number exits 2" "exit $STATUS"; fi

# The repo itself: with no <root>, the records are the repo's own.
OUTPUT="$(cd "$TMP" && PR_NUMBER=7 PR_TITLE="$TITLE" PR_BODY="" PR_COMMITS="" bash "$SCRIPT" 2>&1)"
STATUS=$?
if [[ $STATUS -eq 0 ]]; then
  pass "with no <root>, the script checks against the repo it's in"
else
  fail "with no <root>, the script checks against the repo it's in" "exit $STATUS, want 0"
fi

# The workflow: a "PR description" job runs the script on every PR's text, with no job-level exemption.
OUTPUT=""
if awk '/^  description:/ { job = 1; next } /^  [a-z]/ { job = 0 } job && /name: PR description$/ { named = 1 }
  job && /run: bash \.github\/ci\/check-pr-description\.sh$/ { runs = 1 } END { exit !(named && runs) }' "$WORKFLOW" 2> /dev/null; then
  pass "the PR Description workflow's \"PR description\" job runs .github/ci/check-pr-description.sh"
else
  fail "the PR Description workflow's \"PR description\" job runs .github/ci/check-pr-description.sh" "no such job in $WORKFLOW"
fi
if awk '/^  description:/ { job = 1; next } /^  [a-z]/ { job = 0 } job && /^    if:/ { found = 1 } END { exit !found }' "$WORKFLOW" 2> /dev/null; then
  fail "the job exempts no PR" "it has an if:"
else
  pass "the job exempts no PR"
fi
if grep -qF -e "$TICKETS" -e "$DOTFILES" "$SCRIPT" 2> /dev/null; then
  OUTPUT="$(grep -nF -e "$TICKETS" -e "$DOTFILES" "$SCRIPT")"
  fail "check-pr-description.sh holds no copy of config-pins' terms" "it names one"
else
  pass "check-pr-description.sh holds no copy of config-pins' terms"
fi

echo "check PR description: $PASSED passed, $FAILED failed"
((FAILED == 0))
