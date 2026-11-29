#!/usr/bin/env bash
# ruff's bug-finding rules (F and B) over .github/scripts, with the flags CI's python-tests job passes.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

need_tool ruff "Install ruff 0.17, the release .github/scripts/requirements-tests.txt pins (uv tool install ruff@0.17.6)."
ruff check --isolated --no-cache --select F,B --target-version py312 -- .github/scripts \
  || step_fail "ruff found problems (shown above)."
