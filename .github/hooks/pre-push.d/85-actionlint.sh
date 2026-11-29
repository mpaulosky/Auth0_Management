#!/usr/bin/env bash
# actionlint over .github/workflows. Optional, off by default (CI's Lint Actions workflow runs it): turn it on with
# git config prepush.actionlint true, or PREPUSH_ACTIONLINT=1.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

on="$(setting prepush.actionlint PREPUSH_ACTIONLINT false)" || exit 1
[[ "$on" == true ]] || step_skip "actionlint is off: turn it on with git config prepush.actionlint true, or PREPUSH_ACTIONLINT=1."
need_tool actionlint "Install actionlint (https://github.com/rhysd/actionlint/blob/main/docs/install.md), or turn the step off."
actionlint || step_fail "actionlint found problems (shown above)."
