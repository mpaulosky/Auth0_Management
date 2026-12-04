#!/usr/bin/env bash
# Checks a PR's title, description and commit subjects, which the release workflow copies into the PR's blog post, while
# the PR is open: that they name nothing config-pins.test.sh forbids, that each docs/adr/ path they name is a record,
# that they hold no repo-relative ADR link, and that any other relative ADR link resolves from docs/blogs/. A post that
# fails those checks fails its blog PR, or main's AdrLinkTests, after the PR has merged, when its text can't be fixed in
# review (#51).
# The PR Description workflow's "PR description" job runs the base's copy of this on every PR (#256). A PR that gets no post passes with a notice,
# matched by the Dependabot and title-marker rules of ReleaseQueue.Owed: one by dependabot[bot] (PR_AUTHOR, the exact
# login), or one whose title holds [skip-release] (case-sensitive). Every other PR is checked, a PR from this repo's
# docs/release-notes branch too, which Owed also leaves out. The description's Review rounds section, if it has one, is
# checked on every PR, one that gets no post too (#190).
# Usage: PR_NUMBER=<n> PR_AUTHOR=<login> PR_TITLE=<title> PR_BODY=<description> PR_COMMITS=<subjects, one per line> \
#          bash .github/ci/check-pr-description.sh [<root>]
# <root> holds the docs/adr records (default: this repo). Exit 0 when all of it passes; 1 when a part fails, when grep,
# sort or awk fails reading one, when config-pins.test.sh can't run (any exit but 0, or 1 with no FAIL line), or when
# the scratch repo can't be made; 2 when PR_NUMBER isn't a number.
set -uo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "${1:-$HERE/../..}" 2> /dev/null && pwd)" || ROOT="${1:-}"
NUMBER="${PR_NUMBER:-}"
if [[ ! "$NUMBER" =~ ^[0-9]+$ ]]; then
  echo "::error::PR_NUMBER (${NUMBER}) isn't a PR number."
  exit 2
fi

# The Review rounds record (#190, docs/PROCESS.md): an optional "## Review rounds" section of the description, whose
# first block (up to a blank line) is "None yet." alone or the table | Round | Reviewer | Finding | Fix commit |
# Re-review |, its delimiter row and a row per review or finding, none yet too. A section with no block, or only the
# description's footer, is empty, as None yet. is. Prose may follow the block (Fixes #n, a
# footer), but no table row may. The check is the record's shape: the header, 5 cells a row and each cell's form, never
# what the prose in it says, but for a Final row, which must be one PR Auto-Merge reads (#267): a Finding that reads as
# an approval, or any Finding but pending in a row whose Re-review is n/a, is one in its form, and an approving row whose
# Reviewer names River starts with River. Each cell is trimmed of the whitespace PR Auto-Merge's parser trims (WS).
# Every PR's record is checked, one that gets no post too. A failure in the record names the row and the
# cell, never the text, which is untrusted where the log runs workflow commands. Any heading but ## Review rounds whose
# text starts with review round fails, the parser reading only that one (#279, decision Q102 1, which the owner widened
# on 2026-12-04): ATX at any level, in a quote or a list, with no space after its #s or indented, setext, or an HTML
# heading (<h1> to <h6>). Starts with review round is: after any characters that aren't ASCII letters, review, then any
# characters that aren't ASCII letters or digits, then round, an HTML entity counting as such a character and HTML tags
# not at all. That failure does print the heading, with only safe characters kept and cut at 80 of them, after the
# line's own Review rounds prefix, and the heading's line; a setext heading's line is the first of its paragraph. A
# heading in a fence isn't one, and a
# fence is CommonMark's: it opens on up to 3 spaces and 3 or more backticks or tildes (a backtick opener's info string
# holds no backtick), and closes only on up to 3 spaces, the same character at least as many times, then only
# whitespace. Any other fence-looking line inside it is code, and a fence never closed runs to the end of the
# description. The description may be CRLF.
# shellcheck disable=SC2016 # awk's own fields and regexes, not shell expansions
rounds_script='
  # WS: the whitespace JavaScript'"'"'s trim() and \s take, which PR Auto-Merge'"'"'s parser trims each cell with and lets
  # lead River (#272): \t, \n, \v, \f, \r, space, U+00A0, U+1680, U+2000 to U+200A, U+2028, U+2029, U+202F, U+205F,
  # U+3000 and U+FEFF. The others are their UTF-8 bytes, each sequence whole and none in a bracket expression, so it
  # reads the same in a C locale, where they are bytes, and a UTF-8 one, where they are characters.
  BEGIN {
    WS = "[ \t\n\013\014\r]|\302\240|\341\232\200|\342\200\200|\342\200\201|\342\200\202|\342\200\203|\342\200\204"
    WS = WS "|\342\200\205|\342\200\206|\342\200\207|\342\200\210|\342\200\211|\342\200\212|\342\200\250|\342\200\251"
    WS = WS "|\342\200\257|\342\201\237|\343\200\200|\357\273\277"
    WS_LEAD = "^(" WS ")+"
    WS_TAIL = "(" WS ")+$"
    # RIVER_REVIEWER'"'"'s [*_\s]* before River.
    RIVER_LEAD = "^([*_]|" WS ")+"
  }
  function trim(s) { sub(WS_LEAD, "", s); sub(WS_TAIL, "", s); return s }
  function bad(msg) { print "Review rounds" msg; errors++ }
  # nearmiss(s): whether a heading'"'"'s text s starts with review round (#279, decision Q102 1, which the owner widened
  # on 2026-12-04): in any case, with its HTML tags taken out. Before the first word comes any run of characters that
  # aren'"'"'t ASCII letters, between the words any run that aren'"'"'t ASCII letters or digits (so a backslash escape too),
  # in both an HTML entity (&nbsp; &#160; &#xa0;) as well, and anything after. A letter or a digit straight between
  # the words is no near miss (Reviewer roundup, Review 2 rounds). [^a-z] takes a non-ASCII character whole in a UTF-8
  # locale and byte by byte in a C one, with the same answer.
  function nearmiss(s) {
    s = tolower(s)
    gsub(/<[^>]*>/, "", s)
    sub(/^([^a-z]|&#?[a-z0-9]+;)+/, "", s)
    return s ~ /^review([^a-z0-9]|&#?[a-z0-9]+;)*round/
  }
  # named(at, s): fails the heading s on description line at, which starts with review round but isn'"'"'t the section'"'"'s
  # heading. It prints only [A-Za-z0-9 #:.,()*_-] of s, each other character a ? (each byte in a C locale), and its
  # first 80 characters. The text is untrusted where the log runs workflow commands, and the kept set holds a colon:
  # what keeps a :: in it from starting a command is that bad() starts every line with Review rounds, the text after.
  # A line is named once, though two rules read it as a heading (#Review rounds over an underline).
  function named(at, s) {
    if (at == named_at) return
    named_at = at
    gsub(/[^A-Za-z0-9 #:.,()*_-]/, "?", s)
    if (length(s) > 80) s = substr(s, 1, 80) "..."
    bad(": the heading (" s ") on description line " at " starts with review round but is not ## Review rounds; write ## Review rounds, or start the heading with another word")
  }
  # indent(s): the columns of space and tab s starts with, a tab reaching the next stop of 4, as the parser'"'"'s indentOf
  # counts them (#272 round 3).
  function indent(s,    i, c, cols) {
    cols = 0
    for (i = 1; i <= length(s); i++) {
      c = substr(s, i, 1)
      if (c == " ") cols++
      else if (c == "\t") cols += 4 - cols % 4
      else break
    }
    return cols
  }
  # cells(line): the trimmed cells, in C, of a row written with a leading and a closing pipe; their count, or -1. A
  # line indented 4 or more columns is -1, as the parser'"'"'s cells() reads it as no row (indentOf >= 4).
  function cells(line,    n, i, part) {
    if (indent(line) >= 4) return -1
    gsub(/\\\|/, "\001", line)
    line = trim(line)
    if (line !~ /^\|/ || line !~ /\|$/ || length(line) < 2) return -1
    n = split(substr(line, 2, length(line) - 2), part, "|")
    for (i = 1; i <= n; i++) C[i] = trim(part[i])
    return n
  }
  function sha(s) {
    if (s ~ /^`.*`$/) s = substr(s, 2, length(s) - 2)
    return s ~ /^[0-9a-f]+$/ && length(s) >= 7 && length(s) <= 40
  }
  # round(s): a number from 1, Final, or Claude Review with an optional (n).
  function round(s) { return s ~ /^[1-9][0-9]*$/ || s == "Final" || s ~ /^Claude Review( \([1-9][0-9]*\))?$/ }
  # fix(s): none, or a SHA or body edit, either with an optional (name) after a space.
  function fix(s) {
    if (s == "none") return 1
    if (match(s, / \([^()]*[^() \t][^()]*\)$/)) s = substr(s, 1, RSTART - 1)
    return s == "body edit" || sha(s)
  }
  # rereview(s): pending, n/a, Approved at <SHA>, or Rejected at <SHA> with optional text after it (a space or one of
  # :;,. first), which may say why.
  function rereview(s,    rest) {
    if (s == "pending" || s == "n/a") return 1
    if (s ~ /^Approved at /) return sha(substr(s, 13))
    if (s !~ /^Rejected at /) return 0
    rest = substr(s, 13)
    if (!match(rest, /^`?[0-9a-f]+`?/)) return 0
    return sha(substr(rest, 1, RLENGTH)) && substr(rest, RLENGTH + 1) ~ /^[:;,.]?([ \t].*)?$/
  }
  # approval(finding, fixed, verdict): whether a Final row approves as PR Auto-Merge reads it (#267; pr-automerge.yml'"'"'s
  # finalApproval, whose regexes check-pr-description.test.sh pins): its Re-review is Approved at <SHA>, or its Finding is
  # exactly Approved at <SHA>, with " (decision <id>)" after it or not, its Fix commit none and its Re-review n/a. Not
  # fix or rereview, which POSIX awk refuses as parameters, being functions.
  function approval(finding, fixed, verdict,    rest) {
    if (verdict ~ /^Approved at / && sha(substr(verdict, 13))) return 1
    if (fixed != "none" || verdict != "n/a") return 0
    if (!match(finding, /^Approved at `?[0-9a-f]+`?/)) return 0
    rest = substr(finding, RLENGTH + 1)
    return sha(substr(finding, 13, RLENGTH - 12)) && rest ~ /^( \(decision [0-9A-Za-z-]+\))?$/
  }
  # check(): the section held in L[1..count], its non-blank lines.
  function check(    i, n, row, approves, reviewer) {
    # An empty section is the record before any finding, as None yet. is: nothing before the next heading or the end,
    # or only the footer (a line ending in Generated with [Claude Code](https://claude.com/claude-code)) that closes a
    # description. A blank line follows the heading in both, so the footer is the section'"'"'s one block.
    if (count == 0) return
    if (count == 1 && L[1] ~ /^[^A-Za-z0-9|]*Generated with \[Claude Code\]\(https:\/\/claude\.com\/claude-code\)[ \t]*$/) return
    if (L[1] ~ /^[ \t]*None yet\.[ \t]*$/) {
      if (count > 1) bad(" line 2: None yet. stands alone in the section")
      return
    }
    n = cells(L[1])
    if (n != 5 || C[1] != "Round" || C[2] != "Reviewer" || C[3] != "Finding" || C[4] != "Fix commit" || C[5] != "Re-review") {
      if (L[1] !~ /^[ \t]*\|/) bad(" line 1: is neither None yet. nor the table header row")
      else bad(": the header row must be | Round | Reviewer | Finding | Fix commit | Re-review |")
      return
    }
    n = count >= 2 ? cells(L[2]) : 0
    for (i = 1; i <= n; i++) if (C[i] !~ /^:?-+:?$/) n = 0
    if (n != 5) { bad(": the table has no delimiter row under its header row"); return }
    for (i = 3; i <= count; i++) {
      row = " row " (i - 2) ": "
      n = cells(L[i])
      if (n < 0) { bad(row "is not a table row that starts and ends with |"); continue }
      if (n != 5) { bad(row "has " n " cells, not 5 cells"); continue }
      if (!round(C[1])) bad(row "the Round is not a number from 1, Final, or Claude Review with an optional (n)")
      if (C[2] == "") bad(row "the Reviewer is empty")
      if (C[3] == "") bad(row "the Finding is empty")
      if (!fix(C[4])) bad(row "the Fix commit is not a lowercase commit SHA (7 to 40 hex characters) or body edit, either with an optional (name), or none")
      if (!rereview(C[5])) bad(row "the Re-review is not Approved at <SHA>, Rejected at <SHA>, pending or n/a")
      if (C[1] != "Final") continue
      approves = approval(C[3], C[4], C[5])
      # A Final row whose Finding reads as an approval (approved, in any case, after any * or _) must be one PR
      # Auto-Merge reads, or the PR waits with its approvals in, as #262 did. So must a finished one (Re-review n/a)
      # that isn'"'"'t pending, whatever its Finding says (APPROVE at, LGTM): the parser reads only its own form.
      if (!approves && tolower(C[3]) ~ /^[*_]*approved([^a-z]|$)/) {
        bad(row "the Finding reads as an approval PR Auto-Merge won'"'"'t read. A Final row approves with Approved at <SHA> in the Re-review, or with a Finding of exactly Approved at <SHA> or Approved at <SHA> (decision <id>), none as its Fix commit and n/a as its Re-review; put anything else in another row")
      } else if (!approves && C[5] == "n/a" && C[3] != "pending") {
        bad(row "the Finding is no approval PR Auto-Merge reads, but the Re-review n/a finishes the row. A Final row approves with Approved at <SHA> in the Re-review, or with a Finding of exactly Approved at <SHA> or Approved at <SHA> (decision <id>), none as its Fix commit and n/a as its Re-review; one that isn'"'"'t finished yet has pending as its Finding or its Re-review")
      }
      # River'"'"'s approval counts only on a Final row that approves and whose Reviewer starts with River (RIVER_REVIEWER,
      # /^[*_\s]*River\b/i, decision Q80 b), so an approving row that names River anywhere else fails. _ ends the word
      # River for the names test, since \b doesn'"'"'t, so __River__ and River_bot, which the parser doesn'"'"'t count, are named.
      reviewer = tolower(C[2])
      if (!approves || reviewer !~ /(^|[^a-z0-9])river([^a-z0-9]|$)/) continue
      sub(RIVER_LEAD, "", reviewer)
      if (reviewer !~ /^river([^a-z0-9_]|$)/) {
        bad(row "the Reviewer names River but doesn'"'"'t start with River; PR Auto-Merge counts River'"'"'s approval only on a Final row whose Reviewer starts with River, so give River a Final row of its own")
      }
    }
  }
  # take(): a non-blank line of the section, numbered in it. The record is the first block: a line after it is free
  # prose (Fixes #n, a footer), unless it is a table row. Not named line, which cells() has as a parameter: POSIX awk
  # refuses a function and a parameter of the same name.
  function take() {
    lines++
    if (!done) L[++count] = $0
    else if ($0 ~ /^[ \t]*\|/) bad(" line " lines ": a table row outside the record; keep the record in one block under the heading")
  }
  # run(s): the length of the run of backticks or tildes that s, a line with its indent removed, starts with.
  function run(s) {
    if (substr(s, 1, 1) == "`") match(s, /^`+/)
    else match(s, /^~+/)
    return RLENGTH
  }
  # opens(): whether the line, which starts with up to 3 spaces and 3 backticks or tildes, opens a fence; if it does,
  # the fence character and run length in fchar and flen. A backtick opener has no backtick in its info string.
  function opens(    s, n) {
    s = $0
    sub(/^ */, "", s)
    n = run(s)
    if (substr(s, 1, 1) == "`" && index(substr(s, n + 1), "`")) return 0
    fchar = substr(s, 1, 1)
    flen = n
    return 1
  }
  # closes(): whether the line closes the open fence: up to 3 spaces, fchar at least flen times, then only whitespace.
  function closes(    s, n) {
    if ($0 !~ /^ ? ? ?[`~]/) return 0
    s = $0
    sub(/^ */, "", s)
    if (substr(s, 1, 1) != fchar) return 0
    n = run(s)
    return n >= flen && substr(s, n + 1) ~ /^[ \t]*$/
  }
  # A setext heading (#279) is a paragraph over a line of = or -, as CommonMark reads one. The functions from here to
  # setext() track the paragraph: open says one is, para is its lines joined and para_at its first line. ST[1..depth]
  # holds the quotes ("q") and list items (the width of the marker and its spaces) that are open, from one line to the
  # next. Every line is read with each tab a run of spaces, so an indent is a count of spaces. An HTML block ends on
  # its closer or when its quote or list item does (html is the closer, html_depth how many it is in). A fence in a
  # quote or a list item isn'"'"'t tracked: a heading in one is named as one outside it is.
  #
  # detab(s): s with each tab a run of spaces to the next stop of 4.
  function detab(s,    n, i, part, out) {
    n = split(s, part, "\t")
    out = part[1]
    for (i = 2; i <= n; i++) out = out substr("    ", 1, 4 - length(out) % 4) part[i]
    return out
  }
  # fresh(s): the rest of s after the quote and list markers it starts with, which go on the end of ST[1..depth]. A
  # marker is indented under 4 columns from the one before; a list marker takes up to 4 spaces after it, or 1 when 5 or
  # more follow (indented code) or nothing does (an empty item). A thematic break (* * *) is no list item.
  function fresh(s,    ind, rest) {
    while (s !~ /^    / && s !~ THEMATIC) {
      match(s, /^ */)
      ind = RLENGTH
      if (substr(s, ind + 1, 1) == ">") {
        s = substr(s, ind + 2)
        sub(/^ /, "", s)
        ST[++depth] = "q"
      } else if (match(s, /^ *([-*+]|[0-9]+[.)])( |$)/)) {
        ind = RLENGTH
        rest = substr(s, ind + 1)
        if (substr(s, ind, 1) != " ") ind++
        else if (match(rest, /^ +/) && RLENGTH < 4 && RLENGTH < length(rest)) {
          ind += RLENGTH
          rest = substr(rest, RLENGTH + 1)
        }
        ST[++depth] = ind
        s = rest
      } else break
    }
    return s
  }
  # within(s): the rest of s after the open quotes and list items it is in, and how many of them that is in got. A
  # quote needs its >, a list item its width in spaces, or a blank line.
  function within(s,    i) {
    for (i = 1; i <= depth; i++) {
      if (ST[i] == "q") {
        if (s !~ /^ ? ? ?>/) break
        sub(/^ *> ?/, "", s)
      } else if (s ~ /[^ ]/) {
        match(s, /^ */)
        if (RLENGTH < ST[i]) break
        s = substr(s, ST[i] + 1)
      }
    }
    got = i - 1
    return s
  }
  # raw(t, closer): an HTML block that starts on t and ends on a line that matches closer, t itself too.
  function raw(t, closer) {
    if (t !~ closer) html = closer
    return 1
  }
  # starts(r, mid): whether r, a line indented under 4 columns, starts a block that is no paragraph. mid is 0 with no
  # paragraph open, 1 with one open that r is in every quote and list item of, and 2 with one r is in fewer of. An
  # open paragraph is interrupted only by a quote, a thematic break, a fence, an ATX heading, HTML blocks 1 to 6 and a
  # list item: any at 2, and at 1 one that isn'"'"'t empty, an ordered one numbered 1. A tag alone on its line (HTML
  # block 7) starts a block at 0 and 2, as GitHub reads it, and is one more line of the paragraph at 1.
  function starts(r, mid,    t) {
    sub(/^ +/, "", r)
    if (r ~ /^>/ || r ~ THEMATIC || r ~ /^(```[^`]*$|~~~)/) return 1
    if (match(r, /^#+/) && RLENGTH <= 6 && substr(r, RLENGTH + 1) ~ /^( |$)/) return 1
    if (mid == 1 && r ~ /^([-*+]|1[.)]) +[^ ]/ || mid == 2 && r ~ /^([-*+]|[0-9]+[.)])( |$)/) return 1
    t = tolower(r)
    if (t ~ /^<(pre|script|style|textarea)([ >]|$)/) return raw(t, "</(pre|script|style|textarea)>")
    if (t ~ /^<!--/) return raw(t, "-->")
    if (t ~ /^<\?/) return raw(t, "\\?>")
    if (t ~ /^<!\[cdata\[/) return raw(t, "\\]\\]>")
    if (t ~ /^<![a-z]/) return raw(t, ">")
    return (t ~ BLOCK_TAG || mid != 1 && t ~ TAG_LINE) && raw(t, "^ *$")
  }
  # setext(): reads the line for the paragraph it starts, goes on or underlines, and names an underlined one that
  # starts with review round, at its first line. A blank line ends the paragraph. An
  # underline is in every open quote and list item; a line in fewer goes on with the paragraph (a lazy line) unless
  # it starts a block, which ends the paragraph and the quotes and list items the line isn'"'"'t in.
  function setext(    s, r, at) {
    s = detab($0)
    r = within(s)
    if (html != "" && got >= html_depth) {
      if (tolower(r) ~ html) html = ""
      return
    }
    html = ""
    if (r !~ /[^ ]/) {
      open = 0
      return
    }
    if (open) {
      if (got == depth && r ~ /^ ? ? ?(=+|-+) *$/) {
        # The link reference definitions a paragraph starts with are no text of the heading. Each is [label]: then a
        # destination and an optional title in quotes or brackets, each on the same line or the next, the last one
        # ending its line.
        at = para_at
        while (sub(REF_DEF, "", para)) at = NR - gsub(/\n/, "\n", para) - 1
        gsub(/\n/, " ", para)
        if (nearmiss(para)) named(at, para)
        open = 0
        return
      }
      if (r ~ /^    / || !starts(r, got == depth ? 1 : 2)) {
        sub(/^ +/, "", r)
        para = para "\n" r
        return
      }
      open = 0
    }
    depth = got
    r = fresh(r)
    html_depth = depth
    if (r !~ /[^ ]/ || r ~ /^    / || starts(r, 0)) return
    sub(/^ +/, "", r)
    open = 1
    para = r
    para_at = NR
  }
  BEGIN {
    THEMATIC = "^ *(- *- *-[- ]*|\\* *\\* *\\*[* ]*|_ *_ *_[_ ]*)$"
    # CommonMark'"'"'s HTML block 6: one of these tags, opening or closing. Block 7: any one whole tag alone on its line.
    BLOCK_TAG = "^</?(address|article|aside|base|basefont|blockquote|body|caption|center|col|colgroup|dd|details|dialog"
    BLOCK_TAG = BLOCK_TAG "|dir|div|dl|dt|fieldset|figcaption|figure|footer|form|frame|frameset|h[1-6]|head|header|hr"
    BLOCK_TAG = BLOCK_TAG "|html|iframe|legend|li|link|main|menu|menuitem|nav|noframes|ol|optgroup|option|p|param|search"
    BLOCK_TAG = BLOCK_TAG "|section|summary|table|tbody|td|tfoot|th|thead|title|tr|track|ul)([ >]|/>|$)"
    TAG_LINE = "^(<[a-z][a-z0-9-]*( +[a-z_:][a-z0-9_.:-]*( *= *([^ \"\047=<>`]+|\047[^\047]*\047|\"[^\"]*\"))?)* */?>"
    TAG_LINE = TAG_LINE "|</[a-z][a-z0-9-]* *>) *$"
    REF_DEF = "^\\[[^]]+\\]: *\n? *(<[^<>\n]*>|[^ <\n][^ \n]*)(( +\n? *|\n *)(\"[^\"]*\"|\047[^\047]*\047|\\([^)]*\\)))? *(\n|$)"
  }
  { sub(/\r$/, "") }
  !fence && /^ ? ? ?(```|~~~)/ && opens() { fence = 1; open = 0; if (in_section) take(); next }
  fence && closes() { fence = 0; if (in_section) take(); next }
  fence { if (in_section && $0 ~ /[^ \t]/) lines++; next }
  { setext() }
  /^ ? ? ?#+([ \t]|$)/ && match($0, /#+/) && RLENGTH <= 6 {
    # Kept before check(), whose match() calls set RSTART and RLENGTH again (#207).
    after_hashes = RSTART + RLENGTH
    if (in_section) { check(); in_section = 0 }
    if (!nearmiss(substr($0, after_hashes))) next
    if ($0 != "## Review rounds" && $0 !~ /^## Review rounds[ \t]+$/) {
      named(NR, $0)
      next
    }
    if (++sections > 1) { bad(": the description has more than one Review rounds section"); next }
    in_section = 1
    next
  }
  # A line an author may take for an ATX heading that is none (#279): #s with no space after them, more than 6 of them,
  # in a quote or a list item, or indented 4 columns or more. The parser reads none of them as the section. Nor does
  # it read an HTML heading, a line that starts with <h1> to <h6> as those do; its text is the rest of the line, or the
  # next line when the tag ends its own.
  {
    s = $0
    sub(/^[ \t]*((>|[-*+]|[0-9]+[.)])[ \t]*)*/, "", s)
    h = tolower(s) ~ /^<h[1-6][ \t>]/
    if (s ~ /^#/) { sub(/^#+/, "", s); if (nearmiss(s)) named(NR, $0) }
    else if ((h || h_open) && nearmiss(s)) named(NR, $0)
    gsub(/<[^>]*>/, "", s)
    h_open = h && s !~ /[^ \t]/
  }
  in_section && /[^ \t]/ { take(); next }
  in_section && count > 0 { done = 1 }
  # Exit 3 for a malformed section: an awk that cannot run the program exits 1 or 2, which is a tool failure.
  END { if (in_section) check(); exit errors > 0 ? 3 : 0 }
'
rounds_failed=0
rounds="$(printf '%s\n' "${PR_BODY:-}" | awk "$rounds_script")"
case $? in
  0) ;;
  3)
    printf '%s\n' "$rounds"
    rounds_failed=1
    ;;
  *)
    echo "::error::awk failed reading the description, so its Review rounds section can't be checked"
    exit 1
    ;;
esac
rounds_error() {
  echo "::error::The description's Review rounds section fails the checks above. Write it as docs/PROCESS.md shows: None yet., or the table with a row per review or finding."
}

# ReleaseQueue.Dependabot and ReleaseQueue.SkipMarker, which release.yml's [skip-release] check matches too.
if [[ "${PR_AUTHOR:-}" == "dependabot[bot]" || "${PR_TITLE:-}" == *"[skip-release]"* ]]; then
  if ((rounds_failed)); then
    rounds_error
    exit 1
  fi
  if [[ "${PR_AUTHOR:-}" == "dependabot[bot]" ]]; then
    echo "::notice::A Dependabot PR gets no release post (ReleaseQueue.Owed), so its text isn't checked beyond its Review rounds."
  else
    echo "::notice::A [skip-release] PR gets no release post (ReleaseQueue.Owed), so its text isn't checked beyond its Review rounds."
  fi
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

((rounds_failed)) && rounds_error
if ((failed)); then
  echo "::error::The PR's text fails the checks above, and its release blog post would copy it. Reword the title, the description or the commit: link an ADR with its full GitHub URL, or name it in words."
  exit 1
fi
((rounds_failed)) && exit 1
echo "✅ The PR's title, description and commit subjects pass the config pins and name only ADR records that exist."
