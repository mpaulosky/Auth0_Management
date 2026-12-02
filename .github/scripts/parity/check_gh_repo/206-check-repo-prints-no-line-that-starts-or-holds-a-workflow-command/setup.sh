#!/usr/bin/env bash
# Builds this case's files in PARITY_SCRATCH, which the args name as ../scratch: see ../fixture.sh.
set -euo pipefail
# shellcheck source=.github/scripts/parity/check_gh_repo/fixture.sh
. "$(dirname "${BASH_SOURCE[0]}")/../fixture.sh"
# Names a checkout can't hold everywhere: targets outside the scope whose names start a workflow command, reached by symlinks in it,
# and a script whose name holds the older command form.
mv -- repo/spoofed.md 'repo/::error::spoofed.md'
mv -- repo/warned.sh $'repo/ \t::warning::w.sh'
mv -- repo/scripts/named.sh 'repo/scripts/##[warning]n.sh'
ln -s -- '../::error::spoofed.md' repo/scripts/x.md
ln -s -- $'../ \t::warning::w.sh' repo/scripts/y.sh
