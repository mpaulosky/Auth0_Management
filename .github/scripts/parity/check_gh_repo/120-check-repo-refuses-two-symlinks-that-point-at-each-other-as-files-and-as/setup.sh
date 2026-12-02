#!/usr/bin/env bash
# Builds this case's files in PARITY_SCRATCH, which the args name as ../scratch: see ../fixture.sh.
set -euo pipefail
# shellcheck source=.github/scripts/parity/check_gh_repo/fixture.sh
. "$(dirname "${BASH_SOURCE[0]}")/../fixture.sh"
mkdir -p -- 'repo/scripts'
ln -s -- $'b' $'repo/scripts/a'
mkdir -p -- 'repo/scripts'
ln -s -- $'a' $'repo/scripts/b'
mkdir -p -- 'repo/scripts'
ln -s -- $'d' $'repo/scripts/c'
mkdir -p -- 'repo/scripts'
ln -s -- $'c' $'repo/scripts/d'
