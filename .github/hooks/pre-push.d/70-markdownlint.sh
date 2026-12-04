#!/usr/bin/env bash
# markdownlint-cli2 from the repo's pnpm workspace, with .markdownlint-cli2.jsonc, over the glob CI passes.
#
# Exit 0 when markdownlint-cli2 passes, 1 otherwise, with the reason on stderr. The step installs nothing. It tells
# a pnpm failure from a lint finding, since after a pnpm failure nothing was linted (#394). The first of these that
# holds gives the reason:
#   - the first pnpm error is ERR_PNPM_VERIFY_DEPS_BEFORE_RUN (no node_modules, or one older than the workspace's
#     settings; pnpm-workspace.yaml sets verifyDepsBeforeRun: error): run pnpm install --frozen-lockfile at the repo
#     root. It wins over the next one, since pnpm ran nothing and that install brings markdownlint-cli2 too;
#   - markdownlint-cli2 not in node_modules (exit 254, or pnpm's "not found" line): run pnpm install at the repo root;
#   - any other first ERR_PNPM_ code: named, with no fix claimed;
#   - anything else, a failure that printed nothing too: markdownlint-cli2's own findings.
#
# pnpm's errors are looked for in pnpm's own part of the output only (pnpm_text): the lines before markdownlint-cli2's
# banner ("markdownlint-cli2 v..." at a line's start), which it prints before any finding unless its config sets
# noBanner (this repository's doesn't). What follows the banner is markdownlint-cli2's, whatever a line looks like: a
# finding names a file, and a file's name can hold any byte.
# In that part a pnpm error is a line that starts with the code, after spaces or "Error:" at most, and where white
# space or the line's end follows the code; pnpm's "not found" is a line that is that message, after spaces, a code
# or pnpm's cross at most. So with no banner at all, a finding that quotes either, or is in a file named like a code
# with no space after it, is still a finding.
#
# That part is read as plain text, not as printed: FORCE_COLOR makes pnpm colour the code even through the pipe.
# Every escape sequence goes, whatever its kind: the strings (OSC, as a hyperlink or a title, DCS, SOS, PM, APC) with
# what they hold, CSI (colour in any form, erase, cursor) and the shorter ones. Then the control bytes go, but the
# white space ones (0x09 to 0x0d): only a line feed ends a line, and a carriage return is white space like the tab.
# All of it is on bytes (LC_ALL=C), so a byte that is no character in the caller's locale hides nothing.
#
# Not handled. Each of these fails the push with the wrong reason, and the tests pin what the step says for each:
#   - read as a finding: a pnpm error behind a string sequence that never ends on its line (only its opening goes),
#     behind an 8-bit control (0x80 to 0x9f, raw or as UTF-8), after visible text on its line, or on a progress line
#     that a carriage return overwrites;
#   - read as a pnpm error: with no banner in the output, a finding whose line starts like one as plain text (a file
#     at the repo's root named like a code and then a space). The banner is missing when the config sets noBanner, or
#     when a release prints none or another one; the whole output is then read as pnpm's part.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

need_tool pnpm "Install pnpm (corepack enable pnpm; package.json pins the version), then run pnpm install."
need_out

log="$PREPUSH_OUT/markdownlint.log"
status=0
pnpm exec markdownlint-cli2 '**/*.md' 2>&1 | tee "$log" || status=$?
((status != 0)) || exit 0

# pnpm_text: pnpm's part of the log as plain text (the header says what that is). It is read once, into a variable,
# so no reader that stops early can fail a writer. A log sed can't read gives nothing, and the step still fails below.
# The sequences, in ECMA-48's terms: a string is ESC and one of ] P X ^ _, up to BEL or ESC \; CSI is ESC [, parameter
# bytes (0 to ?), intermediate bytes (space to /) and one final byte (@ to ~); the shorter ones are ESC, intermediate
# bytes and one final byte (0 to ~), which takes the opening of a string or a CSI that never ends too. An ESC left
# after that goes with the control bytes.
esc="$(printf '\033')" bel="$(printf '\007')" # literal bytes: BSD sed knows no \x1b
pnpm_text="$(
  LC_ALL=C sed -E \
    -e "s#${esc}[]PX^_][^${bel}${esc}]*(${bel}|${esc}\\\\)##g" \
    -e "s#${esc}\[[0-?]*[ -/]*[@-~]##g" \
    -e "s#${esc}[ -/]*[0-~]##g" "$log" \
    | LC_ALL=C tr -d '\000-\010\016-\037\177' \
    | LC_ALL=C sed -e '/^markdownlint-cli2 v/,$d'
)"
# The first pnpm error code there, or nothing.
code_line='^[[:space:]]*(Error:[[:space:]]*)?(ERR_PNPM_[A-Z0-9_]+)([[:space:]].*)?$'
pnpm_error="$(LC_ALL=C sed -nE -e "/${code_line}/{s//\2/p;q;}" <<< "$pnpm_text")"
not_found_line='^[[:space:]]*(ERR_PNPM_[A-Z0-9_]+[[:space:]]+|×[[:space:]]+)?Command "markdownlint-cli2" not found[[:space:]]*$'
if [[ "$pnpm_error" == ERR_PNPM_VERIFY_DEPS_BEFORE_RUN ]]; then
  step_fail "pnpm refused to run markdownlint-cli2 ($pnpm_error, shown above): node_modules is missing or out of date, so no Markdown was linted. To fix it, run pnpm install --frozen-lockfile at the repo root, then push again."
fi
if ((status == 254)) || LC_ALL=C grep -qE "$not_found_line" <<< "$pnpm_text"; then
  step_fail "markdownlint-cli2 isn't installed: run pnpm install at the repo root."
fi
if [[ -n "$pnpm_error" ]]; then
  step_fail "pnpm failed with $pnpm_error (shown above), so markdownlint-cli2 didn't finish: this is pnpm's error, not a Markdown problem."
fi
step_fail "markdownlint-cli2 found problems (shown above)."
