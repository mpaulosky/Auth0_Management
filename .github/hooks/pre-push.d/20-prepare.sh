#!/usr/bin/env bash
# The repo's CI setup before the build, as ci.yml's build job runs it: bash .github/ci/prepare.sh build.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

[[ -f .github/ci/prepare.sh ]] || step_skip "There is no .github/ci/prepare.sh."
bash .github/ci/prepare.sh build || step_fail ".github/ci/prepare.sh build failed (shown above)."
