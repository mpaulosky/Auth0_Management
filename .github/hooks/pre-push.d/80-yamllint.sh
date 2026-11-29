#!/usr/bin/env bash
# yamllint over the repo with .yamllint.yml, as the Lint YAML workflow runs it.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

need_tool yamllint "Install yamllint (pipx install yamllint, or your package manager's yamllint)."
yamllint -c .yamllint.yml . || step_fail "yamllint found problems (shown above)."
