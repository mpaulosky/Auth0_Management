#!/usr/bin/env bash
# zizmor's offline audits of the workflows at CI's --min-severity medium. Optional, off by default (CI's Lint Actions
# workflow runs it): turn it on with git config prepush.zizmor true, or PREPUSH_ZIZMOR=1.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

on="$(setting prepush.zizmor PREPUSH_ZIZMOR false)" || exit 1
[[ "$on" == true ]] || step_skip "zizmor is off: turn it on with git config prepush.zizmor true, or PREPUSH_ZIZMOR=1."
need_tool zizmor "Install zizmor (https://docs.zizmor.sh/installation/), or turn the step off."
zizmor --offline --min-severity medium . || step_fail "zizmor found problems (shown above)."
