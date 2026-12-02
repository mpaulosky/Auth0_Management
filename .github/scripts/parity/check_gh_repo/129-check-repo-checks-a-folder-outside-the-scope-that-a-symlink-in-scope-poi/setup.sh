#!/usr/bin/env bash
# Builds this case's files in PARITY_SCRATCH, which the args name as ../scratch: see ../fixture.sh.
set -euo pipefail
# shellcheck source=.github/scripts/parity/check_gh_repo/fixture.sh
. "$(dirname "${BASH_SOURCE[0]}")/../fixture.sh"
mkdir -p -- 'repo/.claude/skills'
ln -s -- $'../../docs/x' $'repo/.claude/skills/pre-push-review'
