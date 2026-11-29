#!/usr/bin/env bash
# Repo-specific checks for the local gate, called by scripts/gate.sh after its
# lints and before it builds, so they run in pre-push and by hand.
#
#   gate-checks.sh <merge-base>
#
# <merge-base> is where this branch left origin/main, or empty when there is
# no origin/main. Every check here runs whatever changed, so it is unused.
# Exits non-zero on the first failing check.
#
# scripts/gate.sh is Owned by the repo-ci-baseline Template and is overwritten
# on every Apply; this file is Seed, so it belongs to the repo. Its checks, in
# order:
#
#   1. The repo's own script tests, .github/ci/tests/*.test.sh (prepare.sh,
#      this file, the branch policy, and the Adapt decisions a re-Apply would
#      undo). Owned tests run in CI's hook-tests and python-tests jobs instead.
#   2. .github/ci/prepare.sh build, the same setup CI's build job runs: a
#      frozen pnpm install and the Tailwind CLI check. It must come before the
#      gate's build, since pnpm-workspace.yaml's verifyDepsBeforeRun: error
#      fails the build's pnpm exec on stale node_modules.
#   3. dotnet format <the one root *.slnx> --verify-no-changes (decision D3),
#      with the same one-solution rule as ci.yml's build job.
#
# Tested by .github/ci/tests/gate-checks.test.sh.
set -euo pipefail

: "${1-}"

shopt -s nullglob
for suite in .github/ci/tests/*.test.sh; do
  echo "Running ${suite}"
  if ! bash "$suite"; then
    echo "❌ ${suite} failed (shown above)." >&2
    exit 1
  fi
done
shopt -u nullglob

echo "Running .github/ci/prepare.sh build"
bash .github/ci/prepare.sh build

mapfile -t solutions < <(find . -maxdepth 1 -name '*.slnx' -printf '%f\n')
if [[ ${#solutions[@]} -ne 1 ]]; then
  echo "❌ The repository root must hold exactly one *.slnx, as ci.yml requires; found ${#solutions[@]}: ${solutions[*]}" >&2
  exit 1
fi
solution="${solutions[0]}"

echo "Running dotnet format ${solution} --verify-no-changes"
if ! dotnet format "$solution" --verify-no-changes; then
  echo "❌ dotnet format found changes to make (shown above): run 'dotnet format ${solution}', review the result and commit it." >&2
  exit 1
fi
