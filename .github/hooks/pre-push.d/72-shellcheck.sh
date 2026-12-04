#!/usr/bin/env bash
# Runs shellcheck over the tracked shell files, picked as Lint Actions' shellcheck job picks them: *.sh, the extensionless
# files directly under scripts/, and the git hooks. The working tree's .shellcheckrc, if any, applies here; CI's job passes
# --norc, so none applies there (#314).
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

mapfile -t files < <(git ls-files | grep -E '\.sh$|^scripts/[^/.]+$|^\.github/hooks/((pre|post)-[a-z-]+|(prepare-)?commit-msg)$')
((${#files[@]} > 0)) || step_skip "There are no shell files to check."
need_tool shellcheck "Install shellcheck v0.11.0, the version CI runs (https://github.com/koalaman/shellcheck#installing)."
shellcheck "${files[@]}" || step_fail "shellcheck found problems (shown above)."
