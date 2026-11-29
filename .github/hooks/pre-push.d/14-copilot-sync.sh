#!/usr/bin/env bash
# The Copilot Review Sync workflow's check: .github/copilot-instructions.md matches the code-review skill. A repo
# without the skill passes, as the script says.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

script=scripts/sync-copilot-review.sh
[[ -f "$script" ]] || step_fail "$script isn't there, so the Copilot review instructions can't be checked."
bash "$script" --check \
  || step_fail "copilot-instructions.md is out of step with the code-review skill: run bash $script, then commit it."
