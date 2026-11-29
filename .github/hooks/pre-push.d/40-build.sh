#!/usr/bin/env bash
# The Release build of the repo's one solution, warnings as errors. 50-test runs the tests from this build.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

need_dotnet
slnx="$(the_slnx)" || exit 1
dotnet build "$slnx" --configuration Release -warnaserror || step_fail "dotnet build $slnx failed (shown above)."
