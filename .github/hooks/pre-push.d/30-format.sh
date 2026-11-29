#!/usr/bin/env bash
# dotnet format on the repo's one solution, changing nothing: it fails when a file isn't formatted.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

need_dotnet
slnx="$(the_slnx)" || exit 1
dotnet format "$slnx" --verify-no-changes \
  || step_fail "dotnet format found changes to make. Run: dotnet format $slnx"
