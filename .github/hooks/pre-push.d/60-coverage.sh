#!/usr/bin/env bash
# The coverage report from 50-test's Cobertura files, made as CI's coverage job makes it, then checked against the repo's
# threshold by .github/ci/check-coverage.sh, the script CI runs.
#
# With E2E skipped (prepush.e2e=false or PREPUSH_E2E=0) the figure isn't comparable to CI's, so coverage below the
# threshold (check-coverage.sh's exit 2) only warns. Any other failure still fails.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

skip_if_fast "there are no test results to measure."
need_dotnet
need_out
e2e="$(e2e_setting)" || exit 1

if [[ -z "$(find "$PREPUSH_OUT" -name '*.cobertura.xml' -print -quit)" ]]; then
  step_fail "There are no coverage reports in PREPUSH_OUT: 50-test writes them, so run it first."
fi

# ReportGenerator comes from the repo's tool manifest (.config/dotnet-tools.json). Nothing is restored here.
dotnet tool run reportgenerator \
  "-reports:$PREPUSH_OUT/**/*.cobertura.xml" \
  "-targetdir:$PREPUSH_OUT/coverage" \
  "-reporttypes:Html;Cobertura;JsonSummary" \
  "-filefilters:-**/obj/**/*.cs;-**/*.generated.cs" \
  || step_fail "ReportGenerator failed (shown above). If it isn't restored, run: dotnet tool restore"

status=0
bash .github/ci/check-coverage.sh "$PREPUSH_OUT/coverage/Summary.json" || status=$?
case "$status" in
  0) ;;
  2)
    [[ "$e2e" == false ]] || step_fail "Coverage is below the threshold."
    echo "⚠️  E2E was skipped, so this figure isn't comparable to CI's, which counts E2E: only a warning here."
    ;;
  *) step_fail "The coverage check failed (shown above)." ;;
esac
echo "Report: $PREPUSH_OUT/coverage/index.html (removed when the hook ends)."
