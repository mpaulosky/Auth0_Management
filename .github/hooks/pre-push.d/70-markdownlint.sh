#!/usr/bin/env bash
# markdownlint-cli2 from the repo's pnpm workspace, with .markdownlint-cli2.jsonc, over the glob CI passes.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

need_tool pnpm "Install pnpm (corepack enable pnpm; package.json pins the version), then run pnpm install."
need_out

log="$PREPUSH_OUT/markdownlint.log"
status=0
pnpm exec markdownlint-cli2 '**/*.md' 2>&1 | tee "$log" || status=$?
((status != 0)) || exit 0
if ((status == 254)) || grep -q 'Command "markdownlint-cli2" not found' "$log"; then
  step_fail "markdownlint-cli2 isn't installed: run pnpm install at the repo root."
fi
step_fail "markdownlint-cli2 found problems (shown above)."
