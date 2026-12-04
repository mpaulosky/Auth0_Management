#!/usr/bin/env bash
# markdownlint-cli2 from the repo's pnpm workspace, with .markdownlint-cli2.jsonc, over the glob CI passes.
#
# Exit 0 when markdownlint-cli2 passes, 1 otherwise, with the reason on stderr. The step installs nothing. It tells
# a pnpm failure from a lint finding, since after a pnpm failure nothing was linted (#394). The first of these that
# holds gives the reason:
#   - the first pnpm error is ERR_PNPM_VERIFY_DEPS_BEFORE_RUN (no node_modules, or one older than the workspace's
#     settings; pnpm-workspace.yaml sets verifyDepsBeforeRun: error): run pnpm install --frozen-lockfile at the repo
#     root. It wins over the next one, since pnpm ran nothing and that install brings markdownlint-cli2 too;
#   - markdownlint-cli2 not in node_modules (exit 254, or pnpm's "not found"): run pnpm install at the repo root;
#   - any other first ERR_PNPM_ code: named, with no fix claimed;
#   - anything else, a failure that printed nothing too: markdownlint-cli2's own findings.
# A pnpm error is a line that starts with the code, after spaces or "Error:" at most, and where white space or the
# line's end follows the code, so a finding that quotes a code, or is in a file named like one, is still a finding.
# Colour (SGR) sequences are dropped before the match: FORCE_COLOR makes pnpm colour the code even through the pipe.
# The match is on bytes (LC_ALL=C), so a byte that is no character in the caller's locale hides nothing.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

need_tool pnpm "Install pnpm (corepack enable pnpm; package.json pins the version), then run pnpm install."
need_out

log="$PREPUSH_OUT/markdownlint.log"
status=0
pnpm exec markdownlint-cli2 '**/*.md' 2>&1 | tee "$log" || status=$?
((status != 0)) || exit 0
# The first pnpm error code in the output, or nothing. A log sed can't read gives nothing, and the step still fails below.
esc="$(printf '\033')" # a literal ESC: BSD sed knows no \x1b
code_line='^[[:space:]]*(Error:[[:space:]]*)?(ERR_PNPM_[A-Z0-9_]+)([[:space:]].*)?$'
pnpm_error="$(LC_ALL=C sed -nE -e "s/${esc}\[[0-9;]*m//g" -e "/${code_line}/{s//\2/p;q;}" "$log")"
if [[ "$pnpm_error" == ERR_PNPM_VERIFY_DEPS_BEFORE_RUN ]]; then
  step_fail "pnpm refused to run markdownlint-cli2 ($pnpm_error, shown above): node_modules is missing or out of date, so no Markdown was linted. To fix it, run pnpm install --frozen-lockfile at the repo root, then push again."
fi
if ((status == 254)) || grep -q 'Command "markdownlint-cli2" not found' "$log"; then
  step_fail "markdownlint-cli2 isn't installed: run pnpm install at the repo root."
fi
if [[ -n "$pnpm_error" ]]; then
  step_fail "pnpm failed with $pnpm_error (shown above), so markdownlint-cli2 didn't finish: this is pnpm's error, not a Markdown problem."
fi
step_fail "markdownlint-cli2 found problems (shown above)."
