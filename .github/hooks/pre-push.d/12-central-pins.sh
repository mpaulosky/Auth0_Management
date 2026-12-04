#!/usr/bin/env bash
# The central package pins check CI's build job runs: every pin in Directory.Packages.props is referenced by a project,
# or kept with a reason. Built first, then run with --no-build. This is the branch's own copy; CI's build job runs the
# base's (#256).
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

need_dotnet
script=.github/scripts/check_central_pins.cs
dotnet build "$script" || step_fail "dotnet build $script failed (shown above)."
dotnet run --no-build --file "$script" -- --root . || step_fail "check_central_pins.cs found a problem (shown above)."
