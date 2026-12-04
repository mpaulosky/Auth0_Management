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
#     elided docs/adr/0004-...md).
#   - Repo-relative ADR links (Q45 A): any link to a docs/adr/ path written from the repo root, with or without a
#     leading ./ or /, fails wherever it is: inline, a reference definition, in angle brackets or bare, in prose or in
#     code. RepoLinks leaves code as written and AdrLinkTests reads the post with its code, and what the post reads as
#     code is too hard to work out from the PR text, so the check doesn't try. The author links the ADR with its full
#     GitHub URL or names it in words.
#   - Any other relative link into an adr/ folder (its AdrLinkTests pattern) must resolve from docs/blogs/ as written,
#     anywhere: ../adr/NNNN-*.md passes, adr/NNNN-*.md and ../docs/adr/NNNN-*.md fail.
#   - Review rounds (#190): the description's "## Review rounds" section is optional, and checked on every PR, an
#     exempt one too. If present, it's the only one, and its first block (up to a blank line) is "None yet." alone or
#     the table | Round | Reviewer | Finding | Fix commit | Re-review | with its delimiter row and any number of rows,
#     none too. No block, or only the footer, is an empty section, as None yet. is. Prose may follow the block (Fixes #n, a footer), but a table row may not. A row has 5 cells: its Round
#     is a number from 1, Final, or Claude Review with an optional (n); its Reviewer and Finding are free text, not
#     empty; its Fix commit is a lowercase commit SHA (7 to 40 hex characters, in backticks or not) or body edit, either
#     with an optional (name), or none; its Re-review is Approved at <SHA>, Rejected at <SHA> with optional text after
#     it, pending or n/a. A heading in a fence isn't the section; any other heading whose text starts with review round
#     (any case and trailing text, anything but ASCII letters before the words, anything but ASCII letters and digits
#     between them, HTML entities and tags; ATX at any level, quoted, listed, indented or with no space, setext, or an
#     HTML <h1> to <h6>) fails unless it is "## Review rounds", naming the heading with only safe characters kept, cut
#     at 80, and its line, a setext heading's being its paragraph's first (#279, widened by the owner on 2026-12-04).
#     Any other failure names the row and the cell, never the PR's text.
#   - Final rows (#267): a Final row PR Auto-Merge won't read fails. One whose Finding starts with approved (any case,
#     after any * or _), or whose Re-review is n/a and Finding isn't pending, approves in its form: Approved at <SHA> in
#     the Re-review, or a Finding of exactly Approved at <SHA> with an optional " (decision <id>)", a none Fix commit
#     and an n/a Re-review. An approving one whose Reviewer names River (_ ends the word) starts with River. Each cell is
#     trimmed of the whitespace JavaScript's trim() takes, as the parser trims it, under gawk and gawk --posix in the C
#     and C.UTF-8 locales. The parser's regexes in pr-automerge.yml are pinned, so a change there fails here.
#   - Exempt, with a notice: a PR by dependabot[bot] (PR_AUTHOR) or whose title holds [skip-release], matched
#     case-sensitively, as ReleaseQueue.Owed matches them, since neither gets a post. Every other PR is checked, and the
#     job has no if:, so the required check reports on every PR.
#   - Exit 0 when all of it passes; 1 when a part fails, when grep, sort or awk fails reading one, when
#     config-pins.test.sh can't run (any exit but 0, or 1 with no FAIL line: a tool failure, with no Reword), or when
#     the scratch repo can't be made; 2 when PR_NUMBER isn't a number.
#
# Each case runs the script with fixture text and a fixture root, so nothing in the repo is read or changed, except the
# last cases, which check the script and the workflow that runs it.
# Usage: bash .github/ci/tests/check-pr-description.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
SCRIPT="$ROOT/.github/ci/check-pr-description.sh"
WORKFLOW="$ROOT/.github/workflows/pr-description.yml"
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
URL="https://github.com/octo/demo/blob/main/docs/adr/0004-a-record.md"
CLEAN="$(printf '## Why\n\nIt was broken. See [ADR 0004](%s#context) and #12.\n' "$URL")"

expect_pass "a clean title, description and commits pass" "$TITLE" "$CLEAN" "$(printf 'fix(ci): Check a thing\ntest(ci): Pin it')"
expect_pass "an empty description and no commits pass" "$TITLE" "" ""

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

# Q45 A: any repo-relative ADR link fails, wherever it is, so the check doesn't have to work out what the post reads as
# code. A full GitHub URL, or an ADR named in words, passes.
TICK='`'
FENCE='```'
RELATIVE="a repo-relative ADR link (docs/adr/0004-a-record.md)"
RELATIVE_PATH="a repo-relative ADR path (docs/adr/0004-a-record.md)"
A="[ADR](docs/adr/0004-a-record.md)"

# Every form, in prose.
expect_fail "a repo-relative ADR link in prose fails, naming the part, the link and the fix" \
  "$TITLE" "See $A now." "" pr-7-description.md "$RELATIVE" "full GitHub URL"
expect_fail "a repo-relative ADR link with an anchor fails" "$TITLE" "See [ADR](docs/adr/0004-a-record.md#context)." "" "$RELATIVE"
expect_fail "a ./docs/adr/ link fails" "$TITLE" "See [ADR](./docs/adr/0004-a-record.md)." "" "$RELATIVE"
expect_fail "a /docs/adr/ link fails" "$TITLE" "See [ADR](/docs/adr/0004-a-record.md)." "" "$RELATIVE"
expect_fail "a repo-relative ADR link in angle brackets fails" "$TITLE" "See [ADR](<docs/adr/0004-a-record.md>)." "" "$RELATIVE"
expect_fail "a repo-relative ADR reference definition fails" \
  "$TITLE" "$(printf 'See [ADR][adr].\n\n[adr]: docs/adr/0004-a-record.md\n')" "" "$RELATIVE"
expect_fail "a ./docs/adr/ reference definition in angle brackets fails" \
  "$TITLE" "$(printf 'See [ADR][adr].\n\n[adr]: <./docs/adr/0004-a-record.md> "Title"\n')" "" "$RELATIVE"
expect_fail "a repo-relative ADR reference definition with no space after the colon fails" \
  "$TITLE" "$(printf 'See [ADR][adr].\n\n[adr]:docs/adr/0004-a-record.md\n')" "" "$RELATIVE"
expect_fail "a ./docs/adr/ reference definition with no space after the colon fails" \
  "$TITLE" "$(printf 'See [ADR][adr].\n\n[adr]:./docs/adr/0004-a-record.md\n')" "" "$RELATIVE"
expect_fail "a /docs/adr/ reference definition with no space after the colon fails" \
  "$TITLE" "$(printf 'See [ADR][adr].\n\n[adr]:/docs/adr/0004-a-record.md\n')" "" "$RELATIVE"
expect_fail "a docs/adr/ reference definition in angle brackets with no space after the colon fails" \
  "$TITLE" "$(printf 'See [ADR][adr].\n\n[adr]:<docs/adr/0004-a-record.md>\n')" "" "$RELATIVE"
expect_fail "a repo-relative ADR path in angle brackets fails" "$TITLE" "See <docs/adr/0004-a-record.md>." "" "$RELATIVE"
expect_fail "a bare repo-relative ADR path fails, calling it a path" "$TITLE" "Changed docs/adr/0004-a-record.md." "" "$RELATIVE_PATH"
expect_fail "a bare repo-relative ADR path before an HTML tag is reported without the tag" \
  "$TITLE" "<p>Changed docs/adr/0004-a-record.md.</p>" "" "$RELATIVE_PATH"
expect_fail "a repo-relative ADR link in a list item fails" "$TITLE" "$(printf -- '- See %s.\n' "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in a title fails, naming the title" "docs: Follow $A" "$CLEAN" "" pr-7-title.md "$RELATIVE"
expect_fail "a repo-relative ADR path in a commit subject fails, naming the commits" \
  "$TITLE" "$CLEAN" "docs: Edit docs/adr/0004-a-record.md" pr-7-commits.md "$RELATIVE_PATH"
run "$TITLE" "See $A." ""
if grep -qF -e pr-7-title.md -e pr-7-commits.md <<< "$OUTPUT"; then
  fail "only the part that holds the repo-relative ADR link is named" "the output names a clean part"
else
  pass "only the part that holds the repo-relative ADR link is named"
fi

# Every shape of code review has found, which the post keeps as written: each fails because the link is repo-relative.
expect_fail "a repo-relative ADR link in a code span fails" "$TITLE" "See ${TICK}${A}${TICK} now." "" "$RELATIVE"
expect_fail "a repo-relative ADR link in a code span that wraps over lines fails" \
  "$TITLE" "$(printf 'Run %sx\n%s%s now.' "$TICK" "$A" "$TICK")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in a fence fails" "$TITLE" "$(printf 'Before.\n\n%stext\n%s\n%s\n' "$FENCE" "$A" "$FENCE")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in a fence left open fails" "$TITLE" "$(printf 'Before.\n\n%s\n%s\n' "$FENCE" "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in a fence in a list item fails" \
  "$TITLE" "$(printf -- '- Item\n\n  %s\n  %s\n  %s\n' "$FENCE" "$A" "$FENCE")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in a fence left open in a list item fails" \
  "$TITLE" "$(printf -- '- %s\n  %s\n' "$FENCE" "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in a fence in a quote fails" \
  "$TITLE" "$(printf '> %s\n> %s\n> %s\n' "$FENCE" "$A" "$FENCE")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in a fence left open in a quote fails" "$TITLE" "$(printf '> %s\n> %s\n' "$FENCE" "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in indented code fails" "$TITLE" "$(printf 'Before.\n\n    %s\n' "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in indented code right after a heading fails" \
  "$TITLE" "$(printf '# Heading\n    %s\n' "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in indented code in a quote fails" "$TITLE" "$(printf '> Quote\n>\n>     %s\n' "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in indented code in a nested quote fails" \
  "$TITLE" "$(printf '> > Quote\n> >\n> >     %s\n' "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in indented code after >> fails" "$TITLE" "$(printf '>>     %s\n' "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in indented code after >- fails" "$TITLE" "$(printf '>-     %s\n' "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in indented code in a - list item fails" "$TITLE" "$(printf -- '-     %s\n' "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in indented code in a 1. list item fails" "$TITLE" "$(printf '1.     %s\n' "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in indented code after a tab past the list marker fails" \
  "$TITLE" "$(printf -- '-\t\t%s\n' "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in indented code in a nested list item fails" \
  "$TITLE" "$(printf -- '- Item\n  -     %s\n' "$A")" "" "$RELATIVE"
expect_fail "a repo-relative ADR link in indented code in a list item in a quote fails" \
  "$TITLE" "$(printf '> -     %s\n> 1.     %s\n' "$A" "$A")" "" "$RELATIVE"

# Other relative links into an adr/ folder: AdrLinkTests reads them from docs/blogs/, so each must resolve from there.
expect_fail "an adr/ link that doesn't resolve from docs/blogs/ fails" \
  "$TITLE" "See ${TICK}[ADR](adr/0004-a-record.md)${TICK}." "" "(adr/0004-a-record.md)" "doesn't resolve from docs/blogs/"
expect_fail "a ../docs/adr/ link, which doesn't resolve from docs/blogs/, fails" \
  "$TITLE" "See [ADR](../docs/adr/0004-a-record.md)." "" "(../docs/adr/0004-a-record.md)" "doesn't resolve from docs/blogs/"

# What passes.
expect_pass "a full GitHub URL to an ADR passes, in prose, in code and bare" \
  "$TITLE" "$(printf 'See [ADR](%s), %s[ADR](%s)%s and %s.\n\n%s\n[ADR](%s)\n%s\n' "$URL" "$TICK" "$URL" "$TICK" "$URL" "$FENCE" "$URL" "$FENCE")" \
  "docs: Follow [ADR 0004]($URL)"
expect_pass "an ADR named in words passes" "docs: Follow ADR 0004" "Follows ADR 0004 (A record), and the ADR index." "docs(adr): Edit ADR 0004"
expect_pass "a ../adr/ link, which resolves from docs/blogs/ in the post, passes in prose and in code" \
  "$TITLE" "$(printf 'See [ADR](../adr/0004-a-record.md) and %s[ADR](../adr/0004-a-record.md)%s.\n' "$TICK" "$TICK")" ""
expect_pass "a numbered link outside an adr/ folder passes, as AdrLinkTests reads only adr/ links" \
  "$TITLE" "See ${TICK}[step](notes/0001-a-step.md)${TICK} and [step](notes/0001-a-step.md)." ""

# The PR's text is untrusted, and the log runs workflow commands, so a reported path prints only path characters: an
# escape sequence or a workflow command in it is masked.
ESC=$'\e'
run "$TITLE" "$(printf 'See docs/adr/%s[2K%s[1Gfake::error::spoof now.' "$ESC" "$ESC")" ""
reported="$(grep -F "repo-relative ADR" <<< "$OUTPUT")"
if [[ $STATUS -eq 1 && -n "$reported" && "$reported" != *"$ESC"* && "$reported" != *::* ]]; then
  pass "a repo-relative ADR path with an escape sequence and a workflow command in it is reported masked"
else
  fail "a repo-relative ADR path with an escape sequence and a workflow command in it is reported masked" \
    "exit $STATUS, want 1 and a report line with no ESC or ::"
fi

# A grep that fails (status 2) fails the check, rather than reading as no matches. The shim fails every grep -oP.
mkdir -p "$TMP/shim"
# shellcheck disable=SC2016 # the shim's own $arg and $@, written as they are
printf '#!/usr/bin/env bash\nfor arg; do [[ "$arg" == -oP ]] && exit 2; done\nexec %q "$@"\n' "$(command -v grep)" > "$TMP/shim/grep"
chmod +x "$TMP/shim/grep"
OUTPUT="$(cd "$TMP" && PATH="$TMP/shim:$PATH" PR_NUMBER=7 PR_TITLE="$TITLE" PR_BODY="$CLEAN" PR_COMMITS="" bash "$SCRIPT" "$SITE" 2>&1)"
STATUS=$?
if [[ $STATUS -eq 1 && "$OUTPUT" == *"grep failed"* ]]; then
  pass "a grep that fails fails the check"
else
  fail "a grep that fails fails the check" "exit $STATUS, want 1 and the output naming the failed grep"
fi

# A sort that fails fails the check too, rather than reading as no matches (#98). The shim fails every sort -u, and
# the body names an ADR path, so a check that drops sort's status would pass it with nothing read.
mkdir -p "$TMP/sort-shim"
# shellcheck disable=SC2016 # the shim's own $arg and $@, written as they are
printf '#!/usr/bin/env bash\nfor arg; do [[ "$arg" == -u ]] && exit 2; done\nexec %q "$@"\n' "$(type -P sort)" > "$TMP/sort-shim/sort"
chmod +x "$TMP/sort-shim/sort"
OUTPUT="$(cd "$TMP" && PATH="$TMP/sort-shim:$PATH" PR_NUMBER=7 PR_TITLE="$TITLE" PR_BODY="$CLEAN" PR_COMMITS="" bash "$SCRIPT" "$SITE" 2>&1)"
STATUS=$?
if [[ $STATUS -eq 1 && "$OUTPUT" == *"sort failed"* ]]; then
  pass "a sort that fails fails the check"
else
  fail "a sort that fails fails the check" "exit $STATUS, want 1 and the output naming the failed sort"
fi

# config-pins that can't run is a tool failure, not a term hit, and no rewording fixes it (#94). A git first on PATH
# whose grep exits 128, as a git without PCRE does on grep -P, makes config-pins exit 2.
mkdir -p "$TMP/git-shim"
# shellcheck disable=SC2016 # the shim's own $3 and $@, written as they are
printf '#!%s\n[[ "${3:-}" == grep ]] && exit 128\nexec %q "$@"\n' "$(type -P bash)" "$(type -P git)" > "$TMP/git-shim/git"
chmod +x "$TMP/git-shim/git"
OUTPUT="$(cd "$TMP" && PATH="$TMP/git-shim:$PATH" PR_NUMBER=7 PR_TITLE="$TITLE" PR_BODY="$CLEAN" PR_COMMITS="" bash "$SCRIPT" "$SITE" 2>&1)"
STATUS=$?
if [[ $STATUS -eq 1 && "$OUTPUT" == *"couldn't run (exit 2)"* && "$OUTPUT" == *"git grep"*"failed (exit 128)"* &&
  "$OUTPUT" != *"names a term"* && "$OUTPUT" != *"Reword"* ]]; then
  pass "a git grep that fails in config-pins is a tool failure, not a term hit"
else
  fail "a git grep that fails in config-pins is a tool failure, not a term hit" \
    "exit $STATUS, want 1, config-pins' exit 2 and its git grep error, and no names a term or Reword"
fi
# Exit 1 is a term hit only with a FAIL line: a bash that exits 1 running config-pins, printing nothing, is a tool
# failure. The check itself runs on the real bash, so only its config-pins call reaches the shim.
mkdir -p "$TMP/bash-shim"
# shellcheck disable=SC2016 # the shim's own $1 and $@, written as they are
printf '#!%s\n[[ "${1:-}" == *config-pins.test.sh ]] && exit 1\nexec %q "$@"\n' "$(type -P bash)" "$(type -P bash)" \
  > "$TMP/bash-shim/bash"
chmod +x "$TMP/bash-shim/bash"
OUTPUT="$(cd "$TMP" && PATH="$TMP/bash-shim:$PATH" PR_NUMBER=7 PR_TITLE="$TITLE" PR_BODY="$CLEAN" PR_COMMITS="" \
  "$(type -P bash)" "$SCRIPT" "$SITE" 2>&1)"
STATUS=$?
if [[ $STATUS -eq 1 && "$OUTPUT" == *"couldn't run (exit 1)"* && "$OUTPUT" != *"names a term"* && "$OUTPUT" != *"Reword"* ]]; then
  pass "a config-pins exit 1 with no FAIL line is a tool failure, not a term hit"
else
  fail "a config-pins exit 1 with no FAIL line is a tool failure, not a term hit" \
    "exit $STATUS, want 1, config-pins' exit 1, and no names a term or Reword"
fi

# Review rounds (#190): an optional "## Review rounds" section, "None yet." or a table of a row per review or finding,
# its shape checked when it's there. The columns and values are the ones the team's PRs use (#196's table).
RR="## Review rounds"
HEAD_ROW="| Round | Reviewer | Finding | Fix commit | Re-review |"
DELIM="| --- | --- | --- | --- | --- |"
ROW1="| 1 | Claude | The loop dropped the last line | 1a2b3c4 | Approved at 1a2b3c4 |"
ROW2="| 2 | River (security) | The log echoed the token | ${TICK}89abcde${TICK} (Simon) | pending |"
OK="Approved at 1a2b3c4"
# PR #196's table as it stood (2026-12-02), copied from its description.
T196="$(
  cat << 'EOF'
| Round | Reviewer | Finding | Fix commit | Re-review |
| --- | --- | --- | --- | --- |
| 1 | Mal | REJECT at eb1de39: W6 (`backfill` after a failed `summarize`) and W1 (per-PR isolation in the `claude` step) untested | 57dff49 (Simon) | Approved at 57dff49 |
| 1 | River (security) | REJECT at eb1de39: the body said `--setting-sources ""`; the code runs `--setting-sources user` | body edit (Simon) | Approved at 57dff49 |
| 2 | Kaylee | Approved at 57dff49 (decision 565ad29b) | none | n/a |
| Final | Mal | Approved at 57dff49 (decision 1943d50d) | none | n/a |
| Final | River (security) | Approved at 57dff49 (decision 9d5202b8) | none | n/a |
| Claude Review | Claude | artifact uploads lack `overwrite: true`; re-runs lose summaries | a7bc908 | pending |
| Claude Review (2) | Claude | expired summaries artifact fails a later re-run of docs | 3edf7e4 | pending |
| Claude Review (3) | Claude | fixed summarize timeout loses all summaries (#199) | 6f8cd6f | pending |
EOF
)"
# PR #198's table (merged), copied from its description: its own header and values, which aren't the record's.
T198="$(
  cat << 'EOF'
| Round | Reviewer | Finding | Fix | Status |
| ----- | -------- | ------- | --- | ------ |
| 1 | Mal | rejected fd1c2bd: hashed fixtures unreadable on mismatch | 181a8c6 (Simon) | approved on re-review at 181a8c6 |
| 1 | Rai | trust-boundary review of the base-built job wiring | none | 🟢 green at fd1c2bd |
| - | Claude Review | the size test ignores diff overhead | 02088d8 | pending |
EOF
)"
# rounds <line>...: a description with Why, then a Review rounds section of those lines, then Verification.
rounds() {
  printf '## Why\n\nIt was broken.\n\n%s\n\n' "$RR"
  printf '%s\n' "$@"
  printf '\n## Verification\n\nThe tests pass.\n'
}
# table <row>...: the section's table, with its header and delimiter rows.
table() { rounds "$HEAD_ROW" "$DELIM" "$@"; }
SHAPE="Review rounds"

expect_pass "a Review rounds section saying None yet. passes" "$TITLE" "$(rounds "None yet.")" ""
expect_pass "a Review rounds table with rows passes" "$TITLE" "$(table "$ROW1" "$ROW2")" ""
expect_pass "a Review rounds section at the end of the description passes" \
  "$TITLE" "$(printf '## Why\n\nIt was broken.\n\n%s\n\n%s\n%s\n%s\n' "$RR" "$HEAD_ROW" "$DELIM" "$ROW1")" ""
expect_pass "a Review rounds table in CRLF lines, as GitHub's editor saves them, passes" \
  "$TITLE" "$(table "$ROW1" "$ROW2" | sed 's/$/\r/')" ""
expect_fail "a malformed Review rounds table in CRLF lines still fails" \
  "$TITLE" "$(table "| 1 | Claude | A thing | 1a2b3c4 | ok |" | sed 's/$/\r/')" "" "$SHAPE" "row 1" "Re-review"
expect_pass "a Review rounds row with a full SHA, a none fix, a rejected re-review and an escaped pipe passes" "$TITLE" \
  "$(table "| 1 | Mal | A \\| in a cell | none | Rejected at 1a2b3c4 |" "| 3 | Mal | Wrong exit | 0123456789abcdef0123456789abcdef01234567 | $OK |")" ""
expect_pass "a Review rounds table with aligned delimiter cells and no padding passes" \
  "$TITLE" "$(rounds "|Round|Reviewer|Finding|Fix commit|Re-review|" "|:-|:-:|-|--:|---|" "|1|Claude|A thing|1a2b3c4|pending|")" ""
expect_pass "PR #196's table, as the team writes the record, passes" "$TITLE" "$(rounds "$T196")" ""
expect_pass "PR #196's table in CRLF lines passes" "$TITLE" "$(rounds "$T196" | sed 's/$/\r/')" ""
expect_pass "an empty table, its header and delimiter rows only, passes" "$TITLE" "$(table)" ""
expect_pass "an empty table with prose after a blank line passes" \
  "$TITLE" "$(printf '%s\n\n%s\n%s\n\nFixes #12\n' "$RR" "$HEAD_ROW" "$DELIM")" ""
expect_pass "a clean review's row, with no finding to fix, passes" \
  "$TITLE" "$(table "| 2 | Kaylee | Approved at 57dff49 (decision 565ad29b) | none | n/a |")" ""
expect_pass "Final rows pass, a finding's and a clean review's" "$TITLE" \
  "$(table "| Final | Mal | body: stale round 2 row | body edit (Mal) | pending |" "| Final | River (security) | Approved at 1a2b3c4 | none | n/a |")" ""
expect_pass "a body-edit fix passes, with or without a name" "$TITLE" \
  "$(table "| 1 | Simon | body: stale rows | body edit | $OK |" "| 1 | River | body: wrong flag | body edit (Simon) | $OK |")" ""
expect_pass "PR #198's rows, written in the record's form, pass" "$TITLE" "$(table \
  "| 1 | Mal | REJECT at fd1c2bd: hashed fixtures unreadable on mismatch | 181a8c6 (Simon) | Approved at 181a8c6 |" \
  "| 1 | Rai | trust-boundary review of the base-built job wiring | none | n/a |" \
  "| Final | Mal | Approved at 181a8c6 (decision 1c45facf) | none | n/a |" \
  "| Claude Review | Claude | the size test ignores diff overhead | 02088d8 | pending |" \
  "| Claude Review (2) | Claude | lone-surrogate escape crashes warn and notes | e69ea54 | pending |")" ""
# A Final row's approval, in the form PR Auto-Merge's Final-row parser reads (#267, pr-automerge.yml's finalApproval):
# Approved at <SHA> in the Re-review, or a Finding that is exactly Approved at <SHA>, with ( decision <id>) after it or
# not, a none Fix commit and an n/a Re-review. A Final row whose Finding starts with approved in any other form, which
# the parser would refuse, fails here, as #262's did not. River's approval counts only on a Final row whose Reviewer
# starts with River (RIVER_REVIEWER), so a Final row that names River anywhere else fails too.
FINAL_FORMS="Approved at <SHA> in the Re-review"
RIVER_FIRST="starts with River"
for row in "| Final | Mal | Approved at 1a2b3c4 | none | n/a |" \
  "| Final | Mal | Approved at 1a2b3c4 (decision 1943d50d) | none | n/a |" \
  "| Final | Mal | Approved at ${TICK}1a2b3c4${TICK} (decision a-B-9) | none | n/a |" \
  "| Final | Mal | Approved at 0123456789abcdef0123456789abcdef01234567 | none | n/a |" \
  "| Final | Mal | Approved at 1a2b3c4 (Mal decision 4a2e1f8e; Rai advisory) | body edit (Simon) | Approved at 1a2b3c4 |" \
  "| Final | Mal | approved with two nits, both fixed | 89abcde | Approved at ${TICK}89abcde${TICK} |" \
  "| Final | River (security) | Approved at 1a2b3c4 (decision 9d5202b8) | none | n/a |" \
  "| Final | **River** | Approved at 1a2b3c4 | none | n/a |" \
  "| Final | river | REJECT at 1a2b3c4: the token leaks | 89abcde | Approved at 89abcde |" \
  "| Final | Mal | REJECT at 1a2b3c4: the loop drops a line | 89abcde | pending |" \
  "| Final | pending | pending | none | pending |" \
  "| Final | Mal (Riverside lens) | Approved at 1a2b3c4 | none | n/a |" \
  "| 2 | Mal (code), River (security) | Approved at 1a2b3c4 (Mal decision 4a2e1f8e; ...) | none | n/a |"; do
  expect_pass "a Final-row approval PR Auto-Merge reads passes: $row" "$TITLE" "$(table "$row")" ""
done
# #262's Final row, as its description had it: an approval PR Auto-Merge refused (the Finding has text after the SHA)
# and River's approval in a row whose Reviewer starts with Mal.
R262="| Final | Mal (code), River (security), Rai (🟡 Yellow, advisory) | Approved at 35f7e6d (Mal decision 4a2e1f8e; ...) | none | n/a |"
expect_fail "#262's Final row fails, naming the approval forms" "$TITLE" "$(table "$R262")" "" \
  "$SHAPE" "row 1" "$FINAL_FORMS" "Approved at <SHA> (decision <id>)"
# With its Finding in the parser's form, the row approves, so it fails on River's place in it instead.
expect_fail "#262's Final row with its Finding fixed fails, naming River's row" "$TITLE" \
  "$(table "${R262/(Mal decision 4a2e1f8e; ...)/(decision 4a2e1f8e)}")" "" "$SHAPE" "row 1" "Reviewer" "$RIVER_FIRST"
for row in "| Final | Mal | Approved at 35f7e6d (Mal decision 4a2e1f8e; ...) | none | n/a |" \
  "| Final | Mal | Approved at 1a2b3c4 (decision 1943d50d) and Rai's advisory | none | n/a |" \
  "| Final | Mal | Approved at 1a2b3c4, decision 1943d50d | none | n/a |" \
  "| Final | Mal | Approved at 1a2b3c4 (decision 1943d50d) | none | pending |" \
  "| Final | Mal | Approved at 1a2b3c4 | 1a2b3c4 | n/a |" \
  "| Final | Mal | Approved at 1a2b3c4 | body edit | n/a |" \
  "| Final | Mal | Approved at 1a2b3c4 (decision ) | none | n/a |" \
  "| Final | Mal | Approved at 1a2b3c4 (decision 1943_d50d) | none | n/a |" \
  "| Final | Mal | Approved at ${TICK}1a2b3c4 | none | n/a |" \
  "| Final | Mal | Approved at 1a2b3c | none | n/a |" \
  "| Final | Mal | Approved at 1A2B3C4 | none | n/a |" \
  "| Final | Mal | Approved at | none | n/a |" \
  "| Final | Mal | approved at 1a2b3c4 | none | n/a |" \
  "| Final | Mal | APPROVED at 1a2b3c4 | none | n/a |" \
  "| Final | Mal | Approved 1a2b3c4 | none | n/a |" \
  "| Final | Mal | Approved: 1a2b3c4 | none | n/a |" \
  "| Final | Mal | **Approved at 1a2b3c4** | none | n/a |" \
  "| Final | Mal | Approved | none | n/a |"; do
  expect_fail "a Final-row approval PR Auto-Merge won't read fails, naming the forms: $row" "$TITLE" "$(table "$row")" "" \
    "$SHAPE" "row 1" "Finding" "$FINAL_FORMS" "Approved at <SHA> (decision <id>)" "none" "n/a"
done
for reviewer in "Mal (code), River (security)" "Mal and River" "Mal; river" "Rai, **River**" "Mal (River)"; do
  expect_fail "a Final row naming River after another reviewer fails: $reviewer" "$TITLE" \
    "$(table "| Final | $reviewer | Approved at 1a2b3c4 | none | n/a |")" "" "$SHAPE" "row 1" "Reviewer" "$RIVER_FIRST"
done
# The River rule is the parser's, which counts River only on a row that approves: a Final row that names River after
# another reviewer but approves nothing yet (pending, a rejection) passes, as any pending row does (#272 round 1).
for row in "| Final | Mal, River | pending | none | pending |" \
  "| Final | Mal (code), River (security) | REJECT at 1a2b3c4: the token leaks | 89abcde | pending |" \
  "| Final | Mal (code), River (security) | REJECT at 1a2b3c4: the token leaks | 89abcde | Rejected at 89abcde |"; do
  expect_pass "a Final row that names River after another reviewer but doesn't approve passes: $row" "$TITLE" \
    "$(table "$row")" ""
done
# The River start test needs a word end after River, as RIVER_REVIEWER's \b does, and the names test needs a word start
# before it; _ ends a word for the names test, since RIVER_REVIEWER has no \b between River and _.
for reviewer in "River2 (River)" "Riverside, River" "__River__" "Mal_River" "River_bot"; do
  expect_fail "a Final row whose Reviewer RIVER_REVIEWER doesn't count as River's but names River fails: $reviewer" \
    "$TITLE" "$(table "| Final | $reviewer | Approved at 1a2b3c4 | none | n/a |")" "" "$SHAPE" "row 1" "Reviewer" "$RIVER_FIRST"
done
for reviewer in "Mal (DelRiver)" "MalRiver"; do
  expect_pass "a Final row whose Reviewer has River inside a word passes: $reviewer" "$TITLE" \
    "$(table "| Final | $reviewer | Approved at 1a2b3c4 | none | n/a |")" ""
done
# The approval trigger is the word approved: a Finding that starts with approve or approvedness reads as no approval,
# so a row that isn't finished yet passes with it.
for finding in "Approve once the fix lands" "Approvedness waits on the fix"; do
  expect_pass "a Final row whose Finding starts with another word than approved passes: $finding" "$TITLE" \
    "$(table "| Final | Mal | $finding | 89abcde | pending |")" ""
done
# A finished Final row (Re-review n/a) is an approval PR Auto-Merge reads, or a pending one: any other verdict there,
# which reads as an approval but isn't the parser's, fails, so the PR can't wait with its approvals in (#272 round 1).
for finding in "APPROVE at 1a2b3c4" "APPROVE at 1a2b3c4 (decision 1943d50d)" "Approve at 1a2b3c4" "Approves" \
  "Approval at 1a2b3c4" "LGTM" "✅ Approved at 1a2b3c4" "${TICK}Approved at 1a2b3c4${TICK}" "> Approved at 1a2b3c4" \
  "Approvedat 1a2b3c4" "REJECT at 1a2b3c4: the loop drops a line"; do
  expect_fail "a finished Final row that isn't an approval PR Auto-Merge reads fails: $finding" "$TITLE" \
    "$(table "| Final | Mal | $finding | none | n/a |")" "" "$SHAPE" "row 1" "Finding" "$FINAL_FORMS" "pending"
done
expect_pass "a pending Final row with an n/a Re-review passes, as #249's does" "$TITLE" \
  "$(table "| Final | River (security) | pending | none | n/a |")" ""
# Whitespace: PR Auto-Merge's parser trims each cell with JavaScript's trim() and lets RIVER_REVIEWER's \s lead River,
# which take \t, \n, \v, \f, \r, space, U+00A0, U+1680, U+2000 to U+200A, U+2028, U+2029, U+202F, U+205F, U+3000 and
# U+FEFF. The check trims and reads the same set, as bytes, under gawk and gawk --posix, in the C and C.UTF-8 locales.
declare -A WS=([CR]=$'\r' [NBSP]=$'\xc2\xa0' [EN_QUAD]=$'\xe2\x80\x80' [U2001]=$'\xe2\x80\x81' [U2002]=$'\xe2\x80\x82'
  [EM_SPACE]=$'\xe2\x80\x83' [U2004]=$'\xe2\x80\x84' [U2005]=$'\xe2\x80\x85' [U2006]=$'\xe2\x80\x86' [U2007]=$'\xe2\x80\x87'
  [U2008]=$'\xe2\x80\x88' [U2009]=$'\xe2\x80\x89' [HAIR]=$'\xe2\x80\x8a' [IDEO]=$'\xe3\x80\x80' [LSEP]=$'\xe2\x80\xa8'
  [PSEP]=$'\xe2\x80\xa9' [BOM]=$'\xef\xbb\xbf' [OGHAM]=$'\xe1\x9a\x80' [NNBSP]=$'\xe2\x80\xaf' [MMSP]=$'\xe2\x81\x9f'
  [VT]=$'\v' [FF]=$'\f' [TAB]=$'\t')
WS_MODES=(default)
if command -v gawk > /dev/null; then
  mkdir -p "$TMP/ws-gawk" "$TMP/ws-posix"
  printf '#!/usr/bin/env bash\nexec %q "$@"\n' "$(command -v gawk)" > "$TMP/ws-gawk/awk"
  printf '#!/usr/bin/env bash\nexec %q --posix "$@"\n' "$(command -v gawk)" > "$TMP/ws-posix/awk"
  chmod +x "$TMP/ws-gawk/awk" "$TMP/ws-posix/awk"
  WS_MODES+=(gawk:C gawk:C.UTF-8 posix:C posix:C.UTF-8)
else
  echo "note: no gawk, so the whitespace cases run under the default awk only"
fi
# ws_run <mode> <description>: the script on that description under the mode's awk and locale (default: as run does).
ws_run() {
  if [[ "$1" == default ]]; then
    run "$TITLE" "$2" ""
    return
  fi
  OUTPUT="$(cd "$TMP" && LC_ALL="${1#*:}" PATH="$TMP/ws-${1%%:*}:$PATH" PR_NUMBER=7 PR_TITLE="$TITLE" PR_BODY="$2" PR_COMMITS="" bash "$SCRIPT" "$SITE" 2>&1)"
  STATUS=$?
}
# ws_expect <0|1> <name> <description> [<text the output must name>...]: the case under every mode.
ws_expect() {
  local want="$1" name="$2" body="$3" mode text bad=""
  shift 3
  for mode in "${WS_MODES[@]}"; do
    ws_run "$mode" "$body"
    if [[ $STATUS -ne $want ]]; then
      bad+=" $mode (exit $STATUS)"
      continue
    fi
    for text in "$@"; do
      grep -qF -- "$text" <<< "$OUTPUT" || bad+=" $mode (no $text)"
    done
  done
  if [[ -z "$bad" ]]; then pass "$name"; else fail "$name" "want exit $want, wrong under:$bad"; fi
}
for ws in CR NBSP EN_QUAD HAIR EM_SPACE IDEO LSEP BOM VT FF TAB; do
  ws_expect 1 "#262's Final row with $ws before its Finding fails, as the parser trims it off" \
    "$(table "| Final | Mal (code), River (security), Rai (🟡 Yellow, advisory) | ${WS[$ws]}Approved at 35f7e6d (Mal decision 4a2e1f8e; ...) | none | n/a |")" \
    "$SHAPE" "row 1" "Finding" "$FINAL_FORMS"
done
for ws in CR NBSP EN_QUAD U2001 U2002 EM_SPACE U2004 U2005 U2006 U2007 U2008 U2009 HAIR IDEO LSEP PSEP BOM OGHAM \
  NNBSP MMSP VT FF TAB; do
  ws_expect 0 "a Final row with $ws before River and after each other cell passes, as the parser trims it" \
    "$(table "| Final${WS[$ws]} | ${WS[$ws]}River | Approved at 1a2b3c4${WS[$ws]} | none${WS[$ws]} | n/a${WS[$ws]} |")"
  ws_expect 0 "a Final row with $ws inside **River** passes, as RIVER_REVIEWER's \\s reads it" \
    "$(table "| Final | **${WS[$ws]}River** | Approved at 1a2b3c4 | none | n/a |")"
done
ws_expect 0 "a Final row with NBSP before River, U+2003 in **River** and NBSP after its approval passes" \
  "$(table "| Final | ${WS[NBSP]}River | Approved at 1a2b3c4 | none | n/a |" \
    "| Final | **${WS[EM_SPACE]}River** | Approved at 1a2b3c4${WS[NBSP]} | none | n/a |")"
ZWSP=$'\xe2\x80\x8b'
ws_expect 1 "a Final row with a zero-width space before River fails, as the parser doesn't count it as River's" \
  "$(table "| Final | ${ZWSP}River | Approved at 1a2b3c4 | none | n/a |")" "$RIVER_FIRST"
# JavaScript's trim() and \s don't take U+0085, U+180E or U+001C to U+001F, so neither does the check (#272 round 3):
# an approval with one after its SHA is no approval the parser reads.
for ws in $'\xc2\x85' $'\xe1\xa0\x8e' $'\x1c' $'\x1f'; do
  ws_expect 1 "a Final row with $(printf '%q' "$ws") after its approval's SHA fails, as the parser doesn't trim it" \
    "$(table "| Final | Mal | Approved at 1a2b3c4$ws | none | n/a |")" "$SHAPE" "row 1" "Finding" "$FINAL_FORMS"
  ws_expect 1 "a Final row with $(printf '%q' "$ws") before River fails, as RIVER_REVIEWER's \\s doesn't take it" \
    "$(table "| Final | ${ws}River | Approved at 1a2b3c4 | none | n/a |")" "$RIVER_FIRST"
done
# The parser trims each line before it reads its pipes, so NBSP before the first | and after the last is no cell.
ws_expect 0 "a Final row with NBSP before its first | and after its last passes, as the parser trims the line" \
  "$(table "${WS[NBSP]}| Final | Mal | Approved at 1a2b3c4 | none | n/a |${WS[NBSP]}")"
# The parser's cells() reads a line indented 4 or more columns (a tab to the next stop of 4) as no row (indentOf), so
# the check refuses it rather than read an approval the parser never sees (#272 round 3).
for indent in "    " $'\t' $'  \t' $' \t' "     "; do
  expect_fail "a Final row indented $(printf '%q' "$indent") fails, as the parser's cells() reads no row in it" "$TITLE" \
    "$(table "$indent| Final | Mal | Approved at 1a2b3c4 | none | n/a |")" "" "$SHAPE" "row 1" "is not a table row"
done
expect_pass "a Final row indented 3 spaces passes, as the parser reads it" "$TITLE" \
  "$(table "   | Final | Mal | Approved at 1a2b3c4 | none | n/a |")" ""
expect_fail "a header row indented 4 spaces fails" "$TITLE" \
  "$(rounds "    $HEAD_ROW" "$DELIM" "| Final | Mal | Approved at 1a2b3c4 | none | n/a |")" "" "$SHAPE" "header row"
# The delimiter row is read through cells() too, so its indent counts (#272 round 4, Zoe's F11: mutant C2, which strips
# its indent before cells(), passed both cases): under a header and a Final row that are not indented, a delimiter row
# indented 4 columns is no delimiter row to the parser, which then reads no table.
for indent in "    " $'\t'; do
  expect_fail "a delimiter row indented $(printf '%q' "$indent") alone fails, as the parser's cells() reads no row in it" \
    "$TITLE" "$(rounds "$HEAD_ROW" "$indent$DELIM" "| Final | Mal | Approved at 1a2b3c4 | none | n/a |")" "" \
    "$SHAPE" "no delimiter row"
done
expect_fail "a table indented 4 spaces whole fails, as the parser reads it as code" "$TITLE" \
  "$(rounds "    $HEAD_ROW" "    $DELIM" "    | Final | Mal | Approved at 1a2b3c4 | none | n/a |")" "" "$SHAPE" "header row"
# A heading with NBSP after it is no section to the parser (/^## Review rounds[ \t]*$/), so the check names it rather
# than skip it: its trim takes NBSP, so the heading reads as review rounds (#272 round 3).
expect_fail "## Review rounds with NBSP after it fails, naming the heading" "$TITLE" \
  "$(RR="## Review rounds${WS[NBSP]}" rounds "None yet.")" "" "$SHAPE" "is not ## Review rounds"
# The rule is the parser's, so the patterns above are pinned to it: a change to either regex there fails here, until
# this check and its cases follow it. So are its line and cell trim() calls and its indentOf refusal, which the
# check's WS trim and indent() follow.
AUTOMERGE="$ROOT/.github/workflows/pr-automerge.yml"
for pattern in '/^Approved at (`?)([0-9a-f]{7,40})\1$/.exec(row[4])' \
  'row[3] === "none" && row[4] === "n/a" &&' \
  '/^Approved at (`?)([0-9a-f]{7,40})\1( \(decision [0-9A-Za-z-]+\))?$/.exec(row[2])' \
  'const RIVER_REVIEWER = /^[*_\s]*River\b/i;' \
  'if (indentOf(line) >= 4) return null;' \
  'const row = line.replace(/\\\|/g, "\u0001").trim();' \
  'return row.slice(1, -1).split("|").map((cell) => cell.trim());' \
  'columns += 4 - (columns % 4);'; do
  if grep -qF -- "$pattern" "$AUTOMERGE"; then
    pass "PR Auto-Merge's Final-row parser still reads $pattern"
  else
    OUTPUT=""
    fail "PR Auto-Merge's Final-row parser still reads $pattern" "pr-automerge.yml no longer has it; make the check apply its new rule"
  fi
done
for round in 1 12 Final "Claude Review" "Claude Review (2)" "Claude Review (10)"; do
  expect_pass "a Round of \"$round\" passes" "$TITLE" "$(table "| $round | Claude | A thing | 1a2b3c4 | pending |")" ""
done
for fix in 1a2b3c4 "${TICK}1a2b3c4${TICK}" "1a2b3c4 (Simon)" "${TICK}1a2b3c4${TICK} (Simon)" "body edit" "body edit (Kaylee)" none; do
  expect_pass "a Fix commit of \"$fix\" passes" "$TITLE" "$(table "| 1 | Claude | A thing | $fix | pending |")" ""
done
for verdict in pending n/a "Approved at 1a2b3c4" "Approved at ${TICK}1a2b3c4${TICK}" \
  "Approved at 0123456789abcdef0123456789abcdef01234567" "Rejected at 1a2b3c4" "Rejected at 1a2b3c4: still drops the line" \
  "Rejected at 1a2b3c4 (decision 1943d50d)"; do
  expect_pass "a Re-review of \"$verdict\" passes" "$TITLE" "$(table "| 1 | Claude | A thing | 1a2b3c4 | $verdict |")" ""
done
expect_pass "a Review rounds heading in a fence is an example, not the section" \
  "$TITLE" "$(printf 'Example:\n\n%s\n%s\nanything\n%s\n\n~~~\n%s\nanything\n~~~\n' "$FENCE" "$RR" "$FENCE" "$RR")" ""
# A fence closes as CommonMark closes it (#202's final review): up to 3 spaces, then the opener's character at least as
# many times as the opener has it, then only whitespace. Any other fence-looking line inside it is code, and a fence
# never closed runs to the end. GARBAGE under a real heading fails; under a heading that is code, it passes.
GARBAGE="garbage here"
F4='````'
expect_fail "a \`\`\` line inside a \`\`\`\` fence doesn't close it, so the heading after the fence is real" \
  "$TITLE" "$(printf '%s\n%s\n%s\n\n%s\n\n%s\n' "$F4" "$FENCE" "$F4" "$RR" "$GARBAGE")" "" "$SHAPE" "line 1"
expect_fail "an odd number of \`\`\` lines inside a \`\`\`\` fence leaves the heading after it real" \
  "$TITLE" "$(printf '%s\n%s\ncode\n%s\n%s\n%s\n\n%s\n\n%s\n' "$F4" "$FENCE" "$FENCE" "$FENCE" "$F4" "$RR" "$GARBAGE")" "" \
  "$SHAPE" "line 1"
expect_pass "a ~~~ line doesn't close a \`\`\` fence, so the heading after it is code" \
  "$TITLE" "$(printf '%s\n~~~\n\n%s\n\n%s\n' "$FENCE" "$RR" "$GARBAGE")" ""
expect_pass "a \`\`\` line doesn't close a ~~~ fence, so the heading after it is code" \
  "$TITLE" "$(printf '~~~\n%s\n\n%s\n\n%s\n' "$FENCE" "$RR" "$GARBAGE")" ""
expect_pass "a \`\`\`bash line inside an open \`\`\` fence doesn't close it, as it has an info string" \
  "$TITLE" "$(printf '%s\n%sbash\n\n%s\n\n%s\n%s\n' "$FENCE" "$FENCE" "$RR" "$GARBAGE" "$FENCE")" ""
expect_fail "a \`\`\` fence a \`\`\`bash line is inside of closes on the next \`\`\` line" \
  "$TITLE" "$(printf '%s\n%sbash\n%s\n\n%s\n\n%s\n' "$FENCE" "$FENCE" "$FENCE" "$RR" "$GARBAGE")" "" "$SHAPE" "line 1"
expect_fail "a closer indented 1 to 3 spaces, or with trailing whitespace, closes the fence" \
  "$TITLE" "$(printf '%s\ncode\n   %s \t\n\n%s\n\n%s\n' "$FENCE" "$FENCE" "$RR" "$GARBAGE")" "" "$SHAPE" "line 1"
expect_fail "a closer longer than the opener closes the fence" \
  "$TITLE" "$(printf '%s\ncode\n%s\n\n%s\n\n%s\n' "$FENCE" "$F4" "$RR" "$GARBAGE")" "" "$SHAPE" "line 1"
expect_fail "a ~~~~ fence closes on a ~~~~~ line" \
  "$TITLE" "$(printf '~~~~ text\n~~~\ncode\n~~~~~\n\n%s\n\n%s\n' "$RR" "$GARBAGE")" "" "$SHAPE" "line 1"
expect_pass "a closer indented 4 spaces is code, so the fence stays open" \
  "$TITLE" "$(printf '%s\ncode\n    %s\n\n%s\n\n%s\n' "$FENCE" "$FENCE" "$RR" "$GARBAGE")" ""
expect_pass "a fence line with text after it doesn't close the fence" \
  "$TITLE" "$(printf '%s\ncode\n%s x\n\n%s\n\n%s\n' "$FENCE" "$FENCE" "$RR" "$GARBAGE")" ""
expect_pass "a fence never closed runs to the end, so a heading after it is code" \
  "$TITLE" "$(printf 'Before.\n\n%s\ncode\n\n%s\n\n%s\n' "$FENCE" "$RR" "$GARBAGE")" ""
expect_fail "a backtick line whose info string holds a backtick opens no fence, so the heading after it is real" \
  "$TITLE" "$(printf '%sa%sb\n\n%s\n\n%s\n' "$FENCE" "$TICK" "$RR" "$GARBAGE")" "" "$SHAPE" "line 1"
expect_pass "a ~~~ opener's info string may hold a backtick" \
  "$TITLE" "$(printf '~~~ a%sb\n\n%s\n\n%s\n' "$TICK" "$RR" "$GARBAGE")" ""
expect_pass "the words review rounds outside a heading pass" "$TITLE" "Two review rounds found nothing." ""
expect_pass "prose after a blank line under None yet., as Fixes and a footer are, passes" \
  "$TITLE" "$(printf '## Why\n\nIt was broken.\n\n%s\n\nNone yet.\n\nFixes #12\n\nA footer.\n' "$RR")" ""
expect_pass "prose after a blank line under the table passes" \
  "$TITLE" "$(printf '%s\n\n%s\n%s\n%s\n\nFixes #12\n' "$RR" "$HEAD_ROW" "$DELIM" "$ROW1")" ""

# An empty section is the record before any finding, as None yet. is (#190): a bare heading, then blank lines and the next
# heading or the end of the description, or the footer a PR's description ends with, as open PR #203's does.
FOOTER="$(printf '\xf0\x9f\xa4\x96') Generated with [Claude Code](https://claude.com/claude-code)"
expect_pass "an empty Review rounds section, then the next heading, passes" "$TITLE" "$(rounds)" ""
expect_pass "an empty Review rounds section with several blank lines passes" \
  "$TITLE" "$(printf '## Why\n\nIt was broken.\n\n%s\n\n\n\n## Verification\n\nThe tests pass.\n' "$RR")" ""
expect_pass "an empty Review rounds section at the end of the description passes" \
  "$TITLE" "$(printf '## Why\n\nIt was broken.\n\n%s\n' "$RR")" ""
expect_pass "an empty Review rounds section, then the footer, as PR #203's description has it, passes" \
  "$TITLE" "$(printf '## Why\n\nIt was broken.\n\n## Size\n\n7 pieces.\n\n%s\n\n%s\n' "$RR" "$FOOTER")" ""
expect_pass "an empty Review rounds section, then the footer, in CRLF lines passes" \
  "$TITLE" "$(printf '## Why\n\nIt was broken.\n\n%s\n\n%s\n' "$RR" "$FOOTER" | sed 's/$/\r/')" ""
expect_fail "a Review rounds section whose only line is a footer-like prose line fails" \
  "$TITLE" "$(printf '## Why\n\nIt was broken.\n\n%s\n\nGenerated with Claude.\n' "$RR")" "" "$SHAPE" "line 1"
expect_fail "a footer followed by a table row in the Review rounds section fails" \
  "$TITLE" "$(printf '## Why\n\nIt was broken.\n\n%s\n\n%s\n%s\n' "$RR" "$FOOTER" "$ROW1")" "" "$SHAPE"
expect_fail "a Review rounds section with a prose line fails" "$TITLE" "$(rounds "Claude found nothing.")" "" "$SHAPE" "line 1"
expect_fail "None yet. with a table fails" "$TITLE" "$(rounds "None yet." "$HEAD_ROW" "$DELIM" "$ROW1")" "" "$SHAPE"
expect_fail "a table after a prose line fails" "$TITLE" "$(rounds "Rounds:" "$HEAD_ROW" "$DELIM" "$ROW1")" "" "$SHAPE"
expect_fail "a header row missing the Re-review column fails" \
  "$TITLE" "$(rounds "| Round | Reviewer | Finding | Fix commit |" "| --- | --- | --- | --- |" "| 1 | Claude | A thing | 1a2b3c4 |")" "" \
  "$SHAPE" "header row"
expect_fail "a header row with its columns out of order fails" \
  "$TITLE" "$(rounds "| Reviewer | Round | Finding | Fix commit | Re-review |" "$DELIM" "$ROW1")" "" "$SHAPE" "header row"
expect_fail "the header row #190's first draft used, Fix and Verdict, fails" \
  "$TITLE" "$(rounds "| Round | Reviewer | Finding | Fix | Verdict |" "$DELIM" "$ROW1")" "" "$SHAPE" "header row"
# Each column's name is checked: a header with any one of them off fails.
for header in "| Rounds | Reviewer | Finding | Fix commit | Re-review |" "| Round | Reviewers | Finding | Fix commit | Re-review |" \
  "| Round | Reviewer | Findings | Fix commit | Re-review |" "| Round | Reviewer | Finding | Fix | Re-review |" \
  "| Round | Reviewer | Finding | Fix commit | Verdict |" "| Round | Reviewer | Finding | Fix commit | Re-review | Notes |"; do
  expect_fail "the header row \"$header\" fails" "$TITLE" "$(rounds "$header" "$DELIM" "$ROW1")" "" "$SHAPE" "header row"
done
expect_fail "PR #198's table, with its Fix and Status header, fails on the header row" \
  "$TITLE" "$(rounds "$T198")" "" "$SHAPE" "header row" "| Fix commit | Re-review |"
expect_fail "a table with no delimiter row fails" "$TITLE" "$(rounds "$HEAD_ROW" "$ROW1")" "" "$SHAPE" "delimiter row"
expect_fail "a row with four cells fails, naming the row" \
  "$TITLE" "$(table "$ROW1" "| 2 | Claude | A thing | 1a2b3c4 |")" "" "$SHAPE" "row 2" "5 cells"
expect_fail "a row with six cells fails" "$TITLE" "$(table "| 1 | Claude | A | thing | 1a2b3c4 | $OK |")" "" "$SHAPE" "5 cells"
expect_fail "a row with no closing pipe fails" \
  "$TITLE" "$(table "| 1 | Claude | A thing | 1a2b3c4 | $OK")" "" "$SHAPE" "row 1" "starts and ends with |"
for round in 0 01 one "" "1.5" final FINAL "Final (2)" "Claude Review (0)" "Claude Review (01)" "Claude Review 2" \
  "Claude Review ()" "Claude review" Claude - "Claude Review (2) re-review"; do
  expect_fail "a Round of \"$round\" fails" "$TITLE" "$(table "| $round | Claude | A thing | 1a2b3c4 | $OK |")" "" \
    "$SHAPE" "row 1" "Round"
done
expect_fail "an empty Reviewer fails" "$TITLE" "$(table "| 1 |  | A thing | 1a2b3c4 | $OK |")" "" "$SHAPE" "Reviewer"
expect_fail "an empty Finding fails" "$TITLE" "$(table "| 1 | Claude |   | 1a2b3c4 | $OK |")" "" "$SHAPE" "Finding"
for fix in "" 1a2b3c 1A2B3C4 1a2b3cz "${TICK}1a2b3c4" "0123456789abcdef0123456789abcdef012345678" "abc def" "None" \
  "Body edit" "body-edit" "body edit ()" "body edit (Simon" "1a2b3c4(Simon)" "1a2b3c4 (Simon) (Mal)" "none (Simon)" \
  "(Simon)" "1a2b3c4 Simon" edit "edit (Simon)" "body" "fix"; do
  expect_fail "a Fix commit of \"$fix\" fails" "$TITLE" "$(table "| 1 | Claude | A thing | $fix | $OK |")" "" \
    "$SHAPE" "row 1" "Fix commit"
done
# A Re-review outside the set fails: the old verdict words (approved, rejected) too, which would pass if the set were
# widened to them, and Approved at or Rejected at with no SHA or a bad one.
for verdict in "" ok approved rejected Approved Rejected Pending N/A "n/a." na clean "approved." "approved at 1a2b3c4" \
  "Approved at" "Approved at 1a2b3c" "Approved at 1A2B3C4" "Approved at 1a2b3c4 (decision 1943d50d)" "Approved 1a2b3c4" \
  "Rejected at" "Rejected at 1a2b3c4z" "Rejected at 1a2b3c" "Rejected at none" "Mal approved (1a2b3c4)" "done" "done at 1a2b3c4" resolved; do
  expect_fail "a Re-review of \"$verdict\" fails" "$TITLE" "$(table "| 1 | Claude | A thing | 1a2b3c4 | $verdict |")" "" \
    "$SHAPE" "row 1" "Re-review"
done
expect_fail "a second Review rounds section fails" \
  "$TITLE" "$(printf '%s\n\n%s\n\nNone yet.\n' "$(table "$ROW1")" "$RR")" "" "$SHAPE" "more than one"
# #207: checking the first section runs match() (a Final row's approval, a SHA), which sets RSTART and RLENGTH. The
# next heading, straight after the table with no other heading between, must still be read as the second section,
# whichever row ends the first, and the body fails whatever the second section holds.
for last in "$ROW1" "| Final | Mal | Approved at 1a2b3c4 (decision 1943d50d) | none | n/a |" \
  "| Final | River (security) | A thing | 1a2b3c4 | Approved at 1a2b3c4 |"; do
  expect_fail "a second Review rounds section straight after a table ending \"${last:0:20}\" fails" \
    "$TITLE" "$(printf '## Why\n\nIt was broken.\n\n%s\n\n%s\n%s\n%s\n%s\n\n| Round | Reviewer |\n' "$RR" "$HEAD_ROW" "$DELIM" "$last" "$RR")" "" \
    "$SHAPE" "more than one"
done
# The same for a misnamed heading straight after the table: it is still read, and named.
expect_fail "a ### Review rounds heading straight after a table fails, naming the one to use" \
  "$TITLE" "$(printf '## Why\n\nIt was broken.\n\n%s\n\n%s\n%s\n%s\n### Review rounds\n\nNone yet.\n' "$RR" "$HEAD_ROW" "$DELIM" "$ROW1")" "" \
  "$SHAPE" "is not ## Review rounds"
for heading in "### Review rounds" "## review rounds" "# Review Rounds" "## Review rounds ##" "  ## Review rounds"; do
  expect_fail "a \"$heading\" heading fails, naming the one to use" "$TITLE" "$(printf '%s\n\nNone yet.\n' "$heading")" "" \
    "$SHAPE" "## Review rounds"
done
# A near-miss heading (#279, decision Q102 1): any heading whose text starts with review round, in any case, with any
# characters but ASCII letters before the words, any but ASCII letters and digits between them and anything after
# them, is named, unless it is exactly ## Review rounds. PR Auto-Merge's parser finds only /^## Review rounds[ \t]*$/, so each of these turned the
# check and the parser off together, and the PR never merged with nothing saying why. The failure prints the heading
# with only [A-Za-z0-9 #:.,()*_-] kept, every other character a ?, and its line in the description.
declare -A NEAR=([colon]="## Review rounds:" [two_spaces]="## Review  rounds" [tab]=$'## Review\trounds'
  [NEL]=$'## Review rounds\xc2\x85' [MVS]=$'## Review rounds\xe1\xa0\x8e' [FS]=$'## Review rounds\x1c'
  [ZWSP]=$'## Review rounds\xe2\x80\x8b' [ZWSP_between]=$'## Review\xe2\x80\x8brounds' [ZWSP_before]=$'## \xe2\x80\x8bReview rounds'
  [NBSP_between]=$'## Review\xc2\xa0rounds' [no_space]="## Reviewrounds" [singular]="## Review round 2"
  [bold]="## **Review rounds**" [code]="## \`Review rounds\`" [notes]="## Review rounds notes" [h3_colon]="### REVIEW ROUNDS:"
  [underscores]="## _Review rounds_"
  # The owner's widening of Q102 1 (2026-12-04): before the first word anything but an ASCII letter, between the words
  # anything but an ASCII letter or digit, an HTML entity in both places, and HTML tags nowhere counted.
  [hyphen]="## Review-rounds" [colon_between]="## Review: rounds" [brackets]="## [Review rounds]"
  [numbered]="## 1. Review rounds" [quoted]='## "Review rounds"' [entity]="## Review&nbsp;rounds"
  [entity_decimal]="## Review&#160;rounds" [entity_hex]="## Review&#xA0;rounds" [escape]='## Review\ rounds'
  [entity_before]="## &nbsp;Review rounds" [entity_decimal_before]="## &#8203;Review rounds" [entity_hex_before]="## &#xA0;Review rounds" [tags]="## <b>Review rounds</b>"
  [tag_between]="## Review<br/>rounds" [non_ascii_letter_before]=$'## \xc3\x89 Review rounds'
  [non_ascii_letter_between]=$'## Review\xc3\xa9rounds')
for near in "${!NEAR[@]}"; do
  for mode in "${WS_MODES[@]}"; do
    ws_run "$mode" "$(RR="${NEAR[$near]}" rounds "None yet.")"
    if [[ $STATUS -eq 1 && "$OUTPUT" == *"is not ## Review rounds"* && "$OUTPUT" == *"description line 5"* ]]; then
      pass "a near-miss heading ($near) fails under $mode, naming it and its line"
    else
      fail "a near-miss heading ($near) fails under $mode, naming it and its line" \
        "exit $STATUS, want 1 and the output naming the heading's line 5 and ## Review rounds"
    fi
  done
done
# The heading itself is named, with each character outside the kept set a ?: one per byte in C, per character in UTF-8.
expect_fail "a near-miss heading with a colon is named as written" "$TITLE" "$(RR="## Review rounds:" rounds "None yet.")" "" \
  "$SHAPE" "(## Review rounds:)" "description line 5"
expect_fail "a near-miss heading in underscores is named as written" "$TITLE" "$(RR="## _Review rounds_" rounds "None yet.")" "" \
  "$SHAPE" "(## _Review rounds_)" "description line 5"
expect_fail "a near-miss heading with two spaces is named as written" "$TITLE" "$(RR="## Review  rounds" rounds "None yet.")" "" \
  "$SHAPE" "(## Review  rounds)"
expect_fail "a near-miss heading ending in U+0085 is named with a ? for it" "$TITLE" \
  "$(RR=$'## Review rounds\xc2\x85' rounds "None yet.")" "" "$SHAPE" "(## Review rounds?"
run "$TITLE" "$(RR=$'## Review rounds\x1c::error::x"`$(id)' rounds "None yet.")" ""
if [[ $STATUS -eq 1 && "$OUTPUT" == *"(## Review rounds?::error::x???(id))"* && "$OUTPUT" != *"\$(id)"* ]]; then
  pass "a near-miss heading is printed with only the kept characters, so its text can't run a workflow command"
else
  fail "a near-miss heading is printed with only the kept characters, so its text can't run a workflow command" \
    "exit $STATUS, want 1 and the heading with each other character a ?"
fi
LONG="## Review rounds $(printf 'x%.0s' {1..200})"
run "$TITLE" "$(RR="$LONG" rounds "None yet.")" ""
if [[ $STATUS -eq 1 && "$OUTPUT" == *"(## Review rounds xxx"*"...)"* && "$OUTPUT" != *"$(printf 'x%.0s' {1..100})"* ]]; then
  pass "a long near-miss heading is cut to its first 80 characters"
else
  fail "a long near-miss heading is cut to its first 80 characters" "exit $STATUS, want 1 and the heading cut with ..."
fi
# The cut is at 80 characters: a heading of 79 or 80 is printed whole, one of 81 as its first 80 and "...".
for length in 79 80 81; do
  HEADING="## Review rounds $(printf 'x%.0s' $(seq $((length - 17))))"
  WANT="($HEADING)"
  ((length > 80)) && WANT="(${HEADING:0:80}...)"
  expect_fail "a near-miss heading of $length characters is printed to its 80th" "$TITLE" "$(RR="$HEADING" rounds "None yet.")" "" \
    "$SHAPE" "$WANT on description line 5"
done
# 80 characters that aren't ASCII are 80 where awk reads characters, and more than 80 where it reads bytes, each a ?.
HEADING="## Review rounds $(printf '\xc3\xa9%.0s' {1..63})"
MARKS="$(printf '?%.0s' {1..63})"
for mode in "${WS_MODES[@]}"; do
  case "$mode" in
    *:C.UTF-8) WANT="(## Review rounds $MARKS) on" ;;
    *:C) WANT="(## Review rounds $MARKS...) on" ;;
    *) continue ;;
  esac
  ws_run "$mode" "$(RR="$HEADING" rounds "None yet.")"
  if [[ $STATUS -eq 1 && "$OUTPUT" == *"$WANT"* ]]; then
    pass "a near-miss heading of 80 non-ASCII characters is cut by what $mode counts"
  else
    fail "a near-miss heading of 80 non-ASCII characters is cut by what $mode counts" "exit $STATUS, want 1 and $WANT"
  fi
done
# The heading's text can't start a workflow command, though the kept set holds a colon: every failure line starts with
# Review rounds, and the heading comes after it. No line of the output that starts with :: holds the heading's text.
for body in $'## Review rounds::error::planted' $'::Review rounds::error::planted\n---' $'  :: Review rounds\n::error::planted\n==='; do
  run "$TITLE" "$body" ""
  if [[ $STATUS -eq 1 && "$OUTPUT" == *"Review rounds: the heading ("*"planted"* ]] \
    && ! grep -qE '^[[:space:]]*::.*planted' <<< "$OUTPUT" && ! grep -qEv '^(Review rounds|::error::The description)' <<< "$OUTPUT"; then
    pass "a heading that holds :: starts no line of the output: $(printf '%q' "$body")"
  else
    fail "a heading that holds :: starts no line of the output: $(printf '%q' "$body")" \
      "exit $STATUS, want 1 and every line starting with Review rounds or the check's own ::error::"
  fi
done
# A heading that only looks like ATX to the author is named too: no space after the #s, 7 #s, in a quote or a list, or
# indented as code. So is an HTML heading, <h1> to <h6> at the start of a line. The parser reads none of them as the
# section.
for heading in "#Review rounds" "####### Review rounds" "> ## Review rounds" ">## Review rounds" "- ## Review rounds" \
  "1. ## Review rounds" "> - ## Review rounds:" "    ## Review rounds" "1) ## Review rounds" "+ ## Review rounds" \
  "* ## Review rounds" "12. ## Review rounds" $'\t## Review rounds' "<h2>Review rounds</h2>" "<h1>Review rounds" \
  "<H6 class=\"x\">Review&nbsp;rounds:</H6>" $'<h3\tid=x>Review rounds</h3>' "> <h2>Review rounds</h2>" \
  "- <h2><b>Review</b> rounds</h2>" "   <h4>[Review rounds]</h4>"; do
  expect_fail "a heading-like \"$heading\" line fails, naming it" "$TITLE" \
    "$(printf '## Why\n\nIt was broken.\n\n%s\n\nNone yet.\n' "$heading")" "" "$SHAPE" "is not ## Review rounds" \
    "description line 5"
done
# A setext heading (a paragraph, then a line of = or -) is a heading that the parser doesn't read either.
for underline in "---" "===" "   -" "=== "; do
  expect_fail "a setext Review rounds heading over \"$underline\" fails, naming it" "$TITLE" \
    "$(printf '## Why\n\nIt was broken.\n\nReview rounds\n%s\n\nNone yet.\n' "$underline")" "" "$SHAPE" \
    "(Review rounds)" "description line 5"
done
expect_fail "a setext heading in a quote fails" "$TITLE" "$(printf '> Review rounds\n> ---\n\nNone yet.\n')" "" \
  "$SHAPE" "is not ## Review rounds"
expect_fail "a setext heading is named by its paragraph's first line" "$TITLE" \
  "$(printf 'Before.\n\nReview rounds\nso far\n---\n')" "" "$SHAPE" "description line 3"
expect_pass "a setext heading whose paragraph starts with other words passes" "$TITLE" \
  "$(printf 'Notes on\nreview rounds\n---\n\nNone yet.\n')" ""
expect_pass "a paragraph that starts with review rounds, then a blank line and ---, passes" "$TITLE" \
  "$(printf 'Review rounds found nothing.\n\n---\n')" ""
expect_pass "a list item that starts with review rounds, then ---, passes" "$TITLE" \
  "$(printf -- '- Review rounds found nothing.\n---\n')" ""
expect_pass "a --- after a fence that ends with review rounds passes" "$TITLE" \
  "$(printf '%s\nReview rounds\n%s\n---\n' "$FENCE" "$FENCE")" ""
# A fence or an ATX heading ends the paragraph above it, so a --- after them underlines nothing.
expect_pass "a fence after a review rounds paragraph ends it, so a --- after the fence passes" "$TITLE" \
  "$(printf 'Review rounds found nothing.\n%s\ncode\n%s\n---\n' "$FENCE" "$FENCE")" ""
expect_pass "a heading after a review rounds paragraph ends it, so a --- after the heading passes" "$TITLE" \
  "$(printf 'Review rounds found nothing.\n## Notes\n---\n')" ""
# What CommonMark reads as a setext heading, case by case. A paragraph starts only on a line that starts no other block:
# not on an underline, a thematic break, an ATX heading, a fence, an HTML block, a link reference definition, an empty
# list item or indented code. Its text is its lines joined, its underline is in the same quote and list item and
# indented under 4 columns from there, and a block that interrupts it ends it. Each entry is <line>:<description>.
SETEXT_NAMED=(
  # Straight under a line that starts no paragraph.
  $'3:Intro\n---\nReview rounds\n---' $'3:Intro\n===\nReview rounds\n===' $'4:Text.\n\n---\nReview rounds\n---'
  $'4:Text.\n\n***\nReview rounds\n===' $'2:___\nReview rounds\n---' $'2:- - -\nReview rounds\n---'
  $'2: * * *\nReview rounds\n---' $'2:## Notes\nReview rounds\n---' $'2:    code\nReview rounds\n---'
  $'2:-\nReview rounds\n---' $'2:<!-- x -->\nReview rounds\n---' $'3:<!-- a\nb -->\nReview rounds\n---'
  $'2:<!-->\nReview rounds\n---' $'2:<pre>x</pre>\nReview rounds\n---' $'3:<PRE>\nx</Pre>\nReview rounds\n---'
  $'2:<?php x ?>\nReview rounds\n---' $'3:<?php\nx ?>\nReview rounds\n---' $'2:<!DOCTYPE html>\nReview rounds\n---'
  $'3:<!DOCTYPE\nhtml>\nReview rounds\n---' $'2:<![CDATA[x]]>\nReview rounds\n---'
  $'3:<![CDATA[\nx]]>\nReview rounds\n---' $'3:<div>\n\nReview rounds\n---' $'3:<span class="a">\n \t\nReview rounds\n---'
  $'3:> <div>\n> x\nReview rounds\n---' $'3:- <!--\n  x\nReview rounds\n---' $'2:- -\nReview rounds\n  ---'
  $'4:[a]:\n/u\n"t"\nReview rounds\n---' $'3:[a]: /u\n[b]: /v\nReview rounds\n---' $'2:-\n Review rounds\n---'
  $'3:<prefix>\n\nReview rounds\n---' $'2:<script>x</script>\nReview rounds\n---' $'2:<style>x</style>\nReview rounds\n---'
  $'2:<textarea>x</textarea>\nReview rounds\n---' $'3:> Intro\n\nReview rounds\n---' $'1:   - Review rounds\n     ---'
  $'2:<a b="c"d>\n- Review rounds\n  ---' $'2:<span>x\n- Review rounds\n  ---'
  $'2:[a]: https://x.test\nReview rounds\n---' $'2:   [a b]: <x y> "t"\nReview rounds\n---'
  $'2:[a]: /u \'t\'\nReview rounds\n---' $'2:[a]: /u (t)\nReview rounds\n---'
  $'3:Intro\r\n---\r\nReview rounds\r\n---\r'
  # Its text is its lines joined, each without its indent.
  $'1:Review\nrounds\n---' $'1:Review\n  rounds\n===' $'1:Review rounds\n    ---\n---' $'1:Review rounds\n\t---\n==='
  # Indented up to 3 columns, and its underline too.
  $'1:   Review rounds\n---' $'1:Review rounds\n   ---'
  # In a quote or a list item, with its underline in the same one.
  $'1:> Review rounds\n> ---' $'1:>Review rounds\n   >---' $'1:> > Review rounds\n>> ===' $'1:- Review rounds\n  ---'
  $'1:- Review rounds\n     ---' $'1:1. Review rounds\n   ===' $'1:12) Review rounds\n    ---'
  $'1:-   Review rounds\n    ---' $'1:-\tReview rounds\n    ---' $'1:> - Review rounds\n>   ---'
  $'1:- > Review rounds\n  > ---' $'2:- Notes\n  - Review rounds\n    ---' $'1:- Review rounds\nso far\n  ---'
  $'3:- Notes\n\n  Review rounds\n  ---' $'3:10. Notes\n\n    Review rounds\n    ---' $'2:Intro\n- Review rounds\n  ---' $'2:Intro\n> Review rounds\n> ---'
  $'2:Intro\n1. Review rounds\n   ---'
  # A line that can't interrupt a paragraph is one more of its lines.
  $'1:Review rounds\n2. item\n---' $'1:Review rounds\n*\n---' $'1:Review rounds\n1.\n---' $'1:Review rounds\n    > x\n---'
  $'1:Review rounds\n####### x\n---' $'1:Review rounds\n```a`\n---' $'1:Review rounds\n<span>\n---'
  $'1:Review rounds\n#x\n---' $'1:Review rounds\n<divx>\n---' $'1:Review rounds\n*** x\n---' $'1:Review rounds\n--- '
  $'1:Review rounds\n[a]: /u\n---' $'3:Intro\n<span>\n- Review rounds\n  ---' $'2:<b>x</b> y\n- Review rounds\n  ---'
)
for case in "${SETEXT_NAMED[@]}"; do
  expect_fail "a setext heading is named at line ${case%%:*}: $(printf '%q' "${case#*:}")" "$TITLE" "${case#*:}" "" \
    "$SHAPE" "(Review rounds" "description line ${case%%:*} starts"
done
SETEXT_PASSES=(
  # No paragraph starts on these, or it starts with other words.
  $'    Review rounds\n---' $'\tReview rounds\n---' $'-     Review rounds\n  ---' $'[a]: see the notes\nReview rounds\n---'
  $'[a] https://x.test\nReview rounds\n---' $'x [a]: /u\nReview rounds\n---' $'[a]: /u "t" x\nReview rounds\n---'
  $'<b>bold</b> intro\nReview rounds\n---' $'[a]: /u\n(Review rounds)\n---' $'Notes\n[a]: /u\nReview rounds\n---'
  $'> <div>\n> x\n> Review rounds\n> ---' $'- <!--\n  x\n  Review rounds\n  ---' $'<span class="a">\n>\nReview rounds\n---'
  $'- Review rounds found nothing.\n2. item\n  ---' $'- Review rounds found nothing.\n*\n  ---'
  $'> Review rounds\n<span>\n> ---' $'> Review rounds found nothing.\n\n---' $'    - Review rounds\n      ---'
  $'- - -\n      Review rounds\n      ---' $'-    Review rounds\n  ---' $'-     Review rounds\n      ---'
  $'-   \n  Review rounds\n---' $'> Review rounds\n    > ---' $'> - Review rounds\n>  ---'
  $'Review rounds found nothing.\n--- x' $'Review rounds\n-=-'
  # A blank line doesn't end HTML blocks 1 to 5.
  $'<!--\n\nReview rounds\n---\n-->' $'<pre>\n\nReview rounds\n---\n</pre>' $'<script>\n\nReview rounds\n---\n</script>'
  $'<style>\n\nReview rounds\n---\n</style>' $'<textarea>\n\nReview rounds\n---\n</textarea>'
  $'<pre class=x>\n\nReview rounds\n---\n</pre>' $'<pre\n\nReview rounds\n---\n</pre>' $'<?\nReview rounds\n---\n?>'
  $'<![CDATA[\n\nReview rounds\n---\n]]>' $'<!X\n\nReview rounds\n---\n>' $'- <!--\n\n  Review rounds\n  ---\n  -->'
  $'<?php\na > b\nReview rounds\n---\n?>' $'<![CDATA[\na > b\nReview rounds\n---\n]]>'
  $'"[a]: /u\nReview rounds\n---' $'[a]: <u>"t"\nReview rounds\n---'
  $'Review rounds found nothing.\n<hr/>\n---' $'Review rounds found nothing.\n</div>\n---'
  $'Review rounds found nothing.\n<div class=x>\n---' $'Review rounds found nothing.\n<DIV\n---'
  # An HTML block runs to its closer, or to a blank line.
  $'<!--\nReview rounds\n---\n-->' $'<pre>\nReview rounds\n---\n</pre>' $'<script>\nReview rounds\n---\n</script>'
  $'<style>\nReview rounds\n---\n</style>' $'<textarea>\nReview rounds\n---\n</textarea>' $'<?php\nReview rounds\n---\n?>'
  $'<!DOCTYPE\nReview rounds\n---\n>' $'<![CDATA[\nReview rounds\n---\n]]>' $'<div>\nReview rounds\n---'
  $'</div>\nReview rounds\n---' $'<details open>\nReview rounds\n---' $'<hr/>\nReview rounds\n---'
  $'<span class="a">\nReview rounds\n---' $'</span>\nReview rounds\n---' $'<br />\nReview rounds\n---'
  $'<a href=x b=\'y\' c>\nReview rounds\n---' $'<span>\n- Review rounds\n  ---' $'  <DIV\nReview rounds\n---'
  # An underline indented 4 columns or more, outside the paragraph's quote or list item, or after a blank line.
  $'Review rounds\n    ---' $'Review rounds\n\t---' $'Review rounds\n   \t---' $'> Review rounds\n---' $'Review rounds\n> ---'
  $'> Review rounds\n> > ---' $'>> Review rounds\n> ---' $'* Review rounds found nothing.\n---'
  $'+ Review rounds found nothing.\n---' $'1. Review rounds\n---' $'1) Review rounds\n---' $'- Review rounds\n ---'
  $'- Review rounds\n      ---' $'1. Review rounds\n  ---' $'-   Review rounds\n   ---' $'> - Review rounds\n> ---'
  $'- > Review rounds\n> ---' $'> Review rounds found nothing.\n>\n> ---' $'- Review rounds found nothing.\n\n  ---'
  $'Review rounds found nothing.\n \t\n---'
  # A block that interrupts the paragraph ends it.
  $'Review rounds found nothing.\n```\ncode\n```\n---' $'Review rounds found nothing.\n~~~\n~~~\n==='
  $'Review rounds found nothing.\n- item\n---' $'Review rounds found nothing.\n+ item\n---'
  $'Review rounds found nothing.\n* item\n---' $'Review rounds found nothing.\n1. item\n---'
  $'Review rounds found nothing.\n1) item\n---' $'Review rounds found nothing.\n> quote\n---'
  $'Review rounds found nothing.\n***\n---' $'Review rounds found nothing.\n_ _ _\n---'
  $'> Review rounds found nothing.\n> ```\n> ---' $'> Review rounds found nothing.\n> ~~~\n> ---'
  $'> Review rounds found nothing.\n> ## Notes\n> ---' $'> Review rounds found nothing.\n> ######\n> ---'
  $'Review rounds found nothing.\n<div>\n---' $'Review rounds found nothing.\n<!-- x\n---\n-->'
  $'Review rounds found nothing.\n<pre>\n---\n</pre>' $'Review rounds found nothing.\n<?x\n---\n?>'
  $'Review rounds found nothing.\n<!X\n---\n>' $'Review rounds found nothing.\n<![CDATA[\n---\n]]>'
)
for case in "${SETEXT_PASSES[@]}"; do
  expect_pass "no setext Review rounds heading: $(printf '%q' "$case")" "$TITLE" "$case" ""
done
# Two marks are no thematic break, so they start the paragraph, and the heading, whose first word is still review.
expect_fail "a setext heading under two dashes is named at their line" "$TITLE" $'--\nReview rounds\n---' "" \
  "$SHAPE" "(-- Review rounds)" "description line 1 starts"
# HTML block 6: each of CommonMark's block tags interrupts a paragraph, so a --- after it underlines nothing.
for tag in address article aside base basefont blockquote body caption center col colgroup dd details dialog dir div dl \
  dt fieldset figcaption figure footer form frame frameset h1 h2 h3 h4 h5 h6 head header hr html iframe legend li link \
  main menu menuitem nav noframes ol optgroup option p param search section summary table tbody td tfoot th thead \
  title tr track ul; do
  expect_pass "a <$tag> line ends the paragraph above it" "$TITLE" "$(printf 'Review rounds found nothing.\n<%s>\n---\n' "$tag")" ""
done
# A line is named once, though it is both a heading-like line and a setext heading's text.
run "$TITLE" $'#Review rounds\n---' ""
if [[ $STATUS -eq 1 && "$(grep -c 'is not ## Review rounds' <<< "$OUTPUT")" == 1 ]]; then
  pass "a line two rules read as a heading is named once"
else
  fail "a line two rules read as a heading is named once" "exit $STATUS, want 1 and one line naming the heading"
fi
# Words that don't start a heading with review round pass: in prose, after another word, or in a fence.
# A letter straight before the first word, or a letter or a digit straight between the two, is no near miss, and an &
# with no ; after its name is no entity. An HTML heading is one only at the start of its line, and only h1 to h6.
for heading in "## Reviews" "## Round 2 review" "## The review rounds" "## Reviewer rounds" "## Review" \
  "## Notes on review rounds" "## Reviewer roundup" "## Review 2 rounds" "## Review2rounds" "## Reviewxrounds" \
  "## Review &amp rounds" "## Review &#160 rounds" "## &lt Review rounds" "## &#60 x Review rounds" "## x&nbsp;Review rounds" \
  "## Review &x-y; rounds" "<h7>Review rounds</h7>" "<h0>Review rounds</h0>" "<hr>Review rounds" "<h2x>Review rounds</h2x>" \
  "<h>Review rounds</h>" "See <h2>Review rounds</h2> above." "\`<h2>Review rounds</h2>\` is named." \
  "<h2>Notes on review rounds</h2>" "<p>Review rounds</p>" "<h2"$'\n'"class=x>Review rounds" \
  "<h2>"$'\n\n'"Review rounds found nothing." "<h2>Notes"$'\n'"Review rounds found nothing." \
  "<br>"$'\n'"Review rounds found nothing." "<h2></h2>"$'\n'"Notes"$'\n'"Review rounds found nothing."; do
  expect_pass "a \"$(printf '%q' "$heading")\" heading passes" "$TITLE" "$(printf '%s\n\nText.\n' "$heading")" ""
done
# An HTML heading whose tag ends its line has its text on the next one.
expect_fail "an HTML heading with its text on the next line fails, naming that line" "$TITLE" \
  $'Intro.\n\n<h2>\nReview rounds\n</h2>' "" "$SHAPE" "(Review rounds)" "description line 4 starts"
expect_fail "an HTML heading with attributes and its text on the next line fails" "$TITLE" \
  $'<H3 id="x"> \t\n  **Review rounds**' "" "$SHAPE" "description line 2 starts"
expect_pass "a near-miss heading in a fence is an example, not a heading" "$TITLE" \
  "$(printf '%s\n## Review rounds:\nReview rounds\n---\n## Review-rounds\n<h2>Review rounds</h2>\n<h2>\nReview rounds\n%s\n' "$FENCE" "$FENCE")" ""
expect_pass "## Review rounds with trailing spaces and tabs is the section, as the parser reads it" "$TITLE" \
  "$(RR=$'## Review rounds \t ' rounds "None yet.")" ""
# The section's heading is the parser's: a change to its regex fails here until the check follows it.
if grep -qF -- 'inSection = /^## Review rounds[ \t]*$/.test(line);' "$ROOT/.github/workflows/pr-automerge.yml"; then
  pass "PR Auto-Merge's parser still finds the section at /^## Review rounds[ \\t]*\$/ only"
else
  OUTPUT=""
  fail "PR Auto-Merge's parser still finds the section at /^## Review rounds[ \\t]*\$/ only" \
    "pr-automerge.yml no longer has it; make the check's heading rule follow it"
fi
expect_fail "a table after a blank line under None yet. fails" \
  "$TITLE" "$(printf '%s\n\nNone yet.\n\n%s\n%s\n%s\n' "$RR" "$HEAD_ROW" "$DELIM" "$ROW1")" "" "$SHAPE" "line 2" "outside"
expect_fail "a row after a blank line under the table fails" \
  "$TITLE" "$(printf '%s\n\n%s\n%s\n%s\n\nFixes #12\n%s\n' "$RR" "$HEAD_ROW" "$DELIM" "$ROW1" "$ROW2")" "" "$SHAPE" "line 5" "outside"
expect_fail "a row after a fenced block past the record is numbered counting the fence's lines" \
  "$TITLE" "$(printf '%s\n\nNone yet.\n\n%s\ncode\n%s\n\n%s\n' "$RR" "$FENCE" "$FENCE" "$ROW1")" "" "$SHAPE" "line 5" "outside"
expect_fail "None yet. with a fenced block after it fails" \
  "$TITLE" "$(rounds "None yet." "$FENCE" "$ROW1" "$FENCE")" "" "$SHAPE" "line 2"
expect_fail "a section left open in a fence fails" \
  "$TITLE" "$(rounds "$FENCE" "$HEAD_ROW" "$DELIM" "$ROW1" "$FENCE")" "" "$SHAPE"
# A line the reader doesn't see, in the record's block or between the heading and it (#279, Zoe's decision f58d120f):
# the check fails it and PR Auto-Merge's parser holds, and after the blank line under the record both let it be. The
# two suites read the same bodies, the #@ lines below, so neither side can move alone:
# .github/scripts/tests/pr-automerge.test.mjs reads them from this file. A line is "#@ <hold|approve> :: <name> ::
# <body>", the body with \n for a line end, {T} for an approving table, each of its 3 rows ending its line, and
# 1a2b3c4 for the commit it approves (the PR's head, in the parser's suite). hold:
# the check fails and the parser doesn't approve. approve: the check passes and the parser approves.
#@ hold :: a one-line comment straight after the table :: ## Review rounds\n\n{T}<!-- claude-session -->\n
#@ hold :: a comment straight after the table, then prose :: ## Review rounds\n\n{T}<!-- note -->\n\nCloses #1\n
#@ hold :: a two-line comment straight after the table :: ## Review rounds\n\n{T}<!-- a\nnote -->\n
#@ hold :: a comment between the heading and the table :: ## Review rounds\n\n<!-- note -->\n{T}
#@ hold :: a comment straight under the heading :: ## Review rounds\n<!-- note -->\n{T}
#@ hold :: a comment and a blank line before the table :: ## Review rounds\n\n<!-- note -->\n\n{T}
#@ hold :: a two-line comment before the table :: ## Review rounds\n\n<!-- a\nnote -->\n\n{T}
#@ hold :: a comment inside the table :: ## Review rounds\n\n| Round | Reviewer | Finding | Fix commit | Re-review |\n<!-- note -->\n| --- | --- | --- | --- | --- |\n| Final | River | none | none | Approved at 1a2b3c4 |\n
#@ hold :: a fence straight after the table :: ## Review rounds\n\n{T}```\ncode\n```\n
#@ hold :: a fence before the table :: ## Review rounds\n\n```\ncode\n```\n\n{T}
#@ hold :: a raw <pre> straight after the table :: ## Review rounds\n\n{T}<pre>x</pre>\n
#@ hold :: a raw <pre> before the table :: ## Review rounds\n\n<pre>x</pre>\n\n{T}
#@ hold :: indented code straight under the heading :: ## Review rounds\n    <!-- x -->\n\n{T}
#@ hold :: indented code before the table :: ## Review rounds\n\n    code\n\n{T}
#@ approve :: a fenced row after the record :: ## Review rounds\n\n{T}\n```\n| Final | Mal | F3 | 3c4d5e6 | pending |\n```\n
#@ approve :: a fence after a blank line under the record :: ## Review rounds\n\n{T}\n```\ncode\n```\n
#@ approve :: a one-line comment after a blank line under the record :: ## Review rounds\n\n{T}\n<!-- claude-session -->\n
#@ approve :: a two-line comment after a blank line under the record :: ## Review rounds\n\n{T}\n<!-- a\nnote -->\n
#@ approve :: a raw <pre> after a blank line under the record :: ## Review rounds\n\n{T}\n<pre>x</pre>\n
#@ approve :: indented code after a blank line under the record :: ## Review rounds\n\n{T}\n    code\n
SHARED_TABLE="$HEAD_ROW\\n$DELIM\\n| Final | River | none | none | Approved at 1a2b3c4 |\\n"
SHARED_HOLD=0
SHARED_APPROVE=0
while IFS= read -r line; do
  rest="${line#\#@ }"
  kind="${rest%% :: *}"
  rest="${rest#* :: }"
  body="${rest#* :: }"
  body="$(printf '%b' "${body//'{T}'/$SHARED_TABLE}")"
  if [[ "$kind" == hold ]]; then
    SHARED_HOLD=$((SHARED_HOLD + 1))
    expect_fail "the check fails what the parser holds: ${rest%% :: *}" "$TITLE" "$body" "" "$SHAPE"
  else
    SHARED_APPROVE=$((SHARED_APPROVE + 1))
    expect_pass "the check passes what the parser approves: ${rest%% :: *}" "$TITLE" "$body" ""
  fi
done < <(grep '^#@ ' "${BASH_SOURCE[0]}")
if [[ $SHARED_HOLD -ge 14 && $SHARED_APPROVE -ge 6 ]]; then
  pass "the shared record cases were read: $SHARED_HOLD held, $SHARED_APPROVE approved"
else
  OUTPUT=""
  fail "the shared record cases were read" "$SHARED_HOLD hold and $SHARED_APPROVE approve lines, want 14 and 6 or more"
fi
# Every PR's record is checked, a PR that gets no post too: the record isn't the post's.
run_as_body() {
  OUTPUT="$(cd "$TMP" && PR_AUTHOR="$1" PR_NUMBER=7 PR_TITLE="$2" PR_BODY="$3" PR_COMMITS="" bash "$SCRIPT" "$SITE" 2>&1)"
  STATUS=$?
}
run_as_body "someone" "docs: Add release blog for PR #7 [skip-release]" "$(table "| 1 | Claude | A thing | 1a2b3c4 | ok |")"
if [[ $STATUS -eq 1 && "$OUTPUT" == *"$SHAPE"* ]]; then
  pass "a [skip-release] PR's malformed Review rounds still fails"
else
  fail "a [skip-release] PR's malformed Review rounds still fails" "exit $STATUS, want 1 and the output naming $SHAPE"
fi
run_as_body "dependabot[bot]" "build(deps): Bump a thing" "$(table "$ROW1")"
if [[ $STATUS -eq 0 && "$OUTPUT" == *"::notice::"* ]]; then
  pass "a Dependabot PR's well-formed Review rounds passes with its notice"
else
  fail "a Dependabot PR's well-formed Review rounds passes with its notice" "exit $STATUS, want 0 and a notice"
fi
# A failure names the row and the cell, never the PR's text, which is untrusted where the log runs workflow commands.
run "$TITLE" "$(table "| 1 | ::error::spoof${ESC}[2K | A thing | zzzzzzz | ::warning::x |")" ""
if [[ $STATUS -eq 1 && "$OUTPUT" == *"$SHAPE"* && "$OUTPUT" != *spoof* && "$OUTPUT" != *"$ESC"* && "$OUTPUT" != *"::warning::"* &&
  "$OUTPUT" != *zzzzzzz* ]]; then
  pass "a malformed Review rounds row is reported without its text"
else
  fail "a malformed Review rounds row is reported without its text" "exit $STATUS, want 1 and no cell text in the output"
fi
# Each failure is reported, not only the first.
run "$TITLE" "$(table "| 0 | Claude | A thing | 1a2b3c4 | $OK |" "| 2 | Claude | A thing | 1a2b3c4 | ok |")" ""
if [[ $STATUS -eq 1 && "$OUTPUT" == *"row 1"*Round* && "$OUTPUT" == *"row 2"*Re-review* ]]; then
  pass "every malformed Review rounds row is reported"
else
  fail "every malformed Review rounds row is reported" "exit $STATUS, want 1 naming row 1's Round and row 2's Re-review"
fi
# An awk that fails fails the check as a tool failure, rather than reading as a well-formed or a malformed section:
# exit 2 (a run-time error) and exit 1 (gawk's for a program it can't parse) alike.
mkdir -p "$TMP/awk-shim"
for code in 1 2; do
  printf '#!/usr/bin/env bash\nexit %s\n' "$code" > "$TMP/awk-shim/awk"
  chmod +x "$TMP/awk-shim/awk"
  OUTPUT="$(cd "$TMP" && PATH="$TMP/awk-shim:$PATH" PR_NUMBER=7 PR_TITLE="$TITLE" PR_BODY="$(table "$ROW1")" PR_COMMITS="" \
    bash "$SCRIPT" "$SITE" 2>&1)"
  STATUS=$?
  if [[ $STATUS -eq 1 && "$OUTPUT" == *"awk failed"* && "$OUTPUT" != *"fails the checks above"* ]]; then
    pass "an awk that exits $code fails the Review rounds check as a tool failure"
  else
    fail "an awk that exits $code fails the Review rounds check as a tool failure" \
      "exit $STATUS, want 1, the output naming the failed awk, and no shape error"
  fi
done
# The check's awk program is POSIX awk: gawk --posix runs it, so an awk other than gawk, as a runner may have, does too.
if command -v gawk > /dev/null; then
  mkdir -p "$TMP/posix-shim"
  printf '#!/usr/bin/env bash\nexec %q --posix "$@"\n' "$(command -v gawk)" > "$TMP/posix-shim/awk"
  chmod +x "$TMP/posix-shim/awk"
  # posix <description>: the script on that description under gawk --posix, its output in OUTPUT and exit in STATUS.
  posix() {
    OUTPUT="$(cd "$TMP" && PATH="$TMP/posix-shim:$PATH" PR_NUMBER=7 PR_TITLE="$TITLE" PR_BODY="$1" PR_COMMITS="" bash "$SCRIPT" "$SITE" 2>&1)"
    STATUS=$?
  }
  posix "$(table "$ROW1" "$ROW2")"
  OK=$STATUS
  posix "$(table "| 0 | Claude | A | 1a2b3c4 | ok |")"
  if [[ $OK -eq 0 && $STATUS -eq 1 && "$OUTPUT" == *"row 1: the Round"* && "$OUTPUT" != *"awk failed"* ]]; then
    pass "gawk --posix runs the Review rounds check: a good table passes and a bad one fails on its cells"
  else
    fail "gawk --posix runs the Review rounds check: a good table passes and a bad one fails on its cells" \
      "exit $OK and $STATUS, want 0 and 1 with row 1's Round named"
  fi
else
  echo "note: no gawk, so the POSIX awk case is skipped"
fi

# ReleaseQueue.Owed writes no post for a Dependabot PR or a PR whose title holds [skip-release], so the check passes
# their text with a notice, matched as Owed matches them: the exact login, and the marker case-sensitively.
FORBIDDEN="Bumps a changelog that names docs/adr/0004-a-record.md and scripts/$GATE_SH."
# run_as <author> <title>: the script on FORBIDDEN, as that author with that title.
run_as() {
  OUTPUT="$(cd "$TMP" && PR_AUTHOR="$1" PR_NUMBER=7 PR_TITLE="$2" PR_BODY="$FORBIDDEN" PR_COMMITS="" bash "$SCRIPT" "$SITE" 2>&1)"
  STATUS=$?
}
run_as "dependabot[bot]" "build(deps): Bump a thing"
if [[ $STATUS -eq 0 && "$OUTPUT" == *"::notice::"* ]]; then
  pass "a Dependabot PR's text passes with a notice, as it gets no post"
else
  fail "a Dependabot PR's text passes with a notice, as it gets no post" "exit $STATUS, want 0 and a notice"
fi
run_as "someone" "docs: Add release blog for PR #7 [skip-release]"
if [[ $STATUS -eq 0 && "$OUTPUT" == *"::notice::"* ]]; then
  pass "a [skip-release] PR's text passes with a notice, as it gets no post"
else
  fail "a [skip-release] PR's text passes with a notice, as it gets no post" "exit $STATUS, want 0 and a notice"
fi
run_as "someone" "docs: Add release blog for PR #7 [Skip-Release]"
if [[ $STATUS -eq 1 ]]; then pass "a [Skip-Release] title still fails, as Owed matches the marker case-sensitively"; else
  fail "a [Skip-Release] title still fails, as Owed matches the marker case-sensitively" "exit $STATUS, want 1"
fi
run_as "renovate[bot]" "build(deps): Bump a thing"
if [[ $STATUS -eq 1 ]]; then pass "another bot's PR still fails"; else fail "another bot's PR still fails" "exit $STATUS, want 1"; fi
# Only the exact login is exempt: no prefix, suffix, pattern or blank around it.
for login in "dependabot" "dependabot-preview[bot]" "dependabot[bot]x" " dependabot[bot]" "dependabot[bot] " "Dependabot[bot]"; do
  run_as "$login" "build(deps): Bump a thing"
  if [[ $STATUS -eq 1 ]]; then pass "a PR by \"$login\" still fails"; else fail "a PR by \"$login\" still fails" "exit $STATUS, want 1"; fi
done
run_as "" "build(deps): Bump a thing"
if [[ $STATUS -eq 1 ]]; then pass "a PR with no PR_AUTHOR still fails"; else fail "a PR with no PR_AUTHOR still fails" "exit $STATUS, want 1"; fi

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
  job && /run: bash "\$RUNNER_TEMP\/base\/\.github\/ci\/check-pr-description\.sh" "\$GITHUB_WORKSPACE"$/ { runs = 1 }
  END { exit !(named && runs) }' "$WORKFLOW" 2> /dev/null; then
  pass "the PR Description workflow's \"PR description\" job runs the base's copy of .github/ci/check-pr-description.sh"
else
  fail "the PR Description workflow's \"PR description\" job runs the base's copy of .github/ci/check-pr-description.sh" "no such job in $WORKFLOW"
fi
if awk '/^  description:/ { job = 1; next } /^  [a-z]/ { job = 0 } job && /^    if:/ { found = 1 } END { exit !found }' "$WORKFLOW" 2> /dev/null; then
  fail "the job exempts no PR" "it has an if:"
else
  pass "the job exempts no PR"
fi
# The author reaches the script through env:, from the event's pull_request.user.login.
if awk '/^  description:/ { job = 1; next } /^  [a-z]/ { job = 0 }
  job && /^ +PR_AUTHOR: \$\{\{ github\.event\.pull_request\.user\.login \}\}$/ { author = 1 } END { exit !author }' "$WORKFLOW" 2> /dev/null; then
  pass "the job passes PR_AUTHOR from pull_request.user.login through env:"
else
  fail "the job passes PR_AUTHOR from pull_request.user.login through env:" "no such env: entry in $WORKFLOW"
fi
# spliced <workflow>: whether a run: in the description job expands an expression, on its own line or in a block
# scalar's body (run: | or run: >, with any indicators), so PR text could be spliced into a shell command.
# A block's body is every line after run: indented past the run: key, and the blank lines among them.
spliced() {
  awk '/^  description:/ { job = 1; next } /^  [a-z]/ { job = 0; block = 0 }
    block && /[^ ]/ { match($0, /^ */); if (RLENGTH <= key) block = 0; else if (/\$\{\{/) found = 1 }
    job && !block && /^ +(- +)?run:/ {
      if (/\$\{\{/) found = 1
      if (/run: *[|>][-+0-9]*( +#.*)?$/) { key = index($0, "run:") - 1; block = 1 }
    } END { exit !found }' "$1" 2> /dev/null
}
if spliced "$WORKFLOW"; then
  OUTPUT="$(grep -nF "\${{" "$WORKFLOW")"
  fail "no run: in the job expands an expression" "a run: line or block in $WORKFLOW holds \${{"
else
  pass "no run: in the job expands an expression"
fi
# The check finds an expression planted in each shape of run:, in a copy of the workflow.
mkdir -p "$TMP/workflows"
PLANT="\"\${{ github.event.pull_request.title }}\""
awk -v plant="$PLANT" '{ print } /^ +delimiter="SUBJECTS_/ { print "          echo " plant }' "$WORKFLOW" > "$TMP/workflows/block.yml"
awk -v plant="$PLANT" '{ print } /^ +delimiter="SUBJECTS_/ { print ""; print "          echo " plant }' "$WORKFLOW" > "$TMP/workflows/after-blank.yml"
awk -v plant="$PLANT" '/^ +run: bash "\$RUNNER_TEMP\/base\/\.github\/ci\/check-pr-description\.sh" "\$GITHUB_WORKSPACE"$/ {
    print "        run: >-"; print "          bash \"$RUNNER_TEMP/base/.github/ci/check-pr-description.sh\""
    print "          " plant; next } { print }' "$WORKFLOW" > "$TMP/workflows/folded.yml"
awk -v plant="$PLANT" '/^ +run: \|$/ { print "        run: |+ # a comment"; next } { print }
  /^ +delimiter="SUBJECTS_/ { print "          echo " plant }' "$WORKFLOW" > "$TMP/workflows/indicators.yml"
awk -v plant="$PLANT" '/^ +run: bash "\$RUNNER_TEMP\/base\/\.github\/ci\/check-pr-description\.sh" "\$GITHUB_WORKSPACE"$/ {
    print $0 " " plant; next } { print }' "$WORKFLOW" > "$TMP/workflows/one-line.yml"
for shape in block after-blank folded indicators one-line; do
  if ! grep -qF "$PLANT" "$TMP/workflows/$shape.yml"; then
    fail "the check finds an expression planted in run: ($shape)" "the fixture has no planted expression"
  elif spliced "$TMP/workflows/$shape.yml"; then
    pass "the check finds an expression planted in run: ($shape)"
  else
    fail "the check finds an expression planted in run: ($shape)" "it passed $TMP/workflows/$shape.yml"
  fi
done
if grep -qF -e "$TICKETS" -e "$DOTFILES" "$SCRIPT" 2> /dev/null; then
  OUTPUT="$(grep -nF -e "$TICKETS" -e "$DOTFILES" "$SCRIPT")"
  fail "check-pr-description.sh holds no copy of config-pins' terms" "it names one"
else
  pass "check-pr-description.sh holds no copy of config-pins' terms"
fi

echo "check PR description: $PASSED passed, $FAILED failed"
((FAILED == 0))
