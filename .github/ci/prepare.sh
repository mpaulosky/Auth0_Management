#!/usr/bin/env bash
# Repo-specific CI setup, called by ci.yml after it restores and before it builds,
# and by the pre-push hook's 20-prepare step before it builds.
#
#   prepare.sh build              in the "Build Solution" job
#   prepare.sh test <test-name>   in each "Tests: <test-name>" matrix job
#
# ci.yml stays generic; this repo's own build and test setup goes here.
#
# This repo's UI build runs the Tailwind CSS CLI from src/UI/node_modules
# (src/UI/UI.csproj). Under CI=true the build skips its own pnpm install, so
# both jobs install the pnpm workspace here: `pnpm install --frozen-lockfile`
# at the repository root, always, even when node_modules looks complete,
# because pnpm-workspace.yaml sets verifyDepsBeforeRun: error and the build's
# `pnpm exec tailwindcss` fails on node_modules that are stale against the
# lockfile. Then it checks that the install brought the Tailwind CLI, so a
# workspace that lost src/UI fails here, by name, not in the middle of the
# build (finding F1). Every test job builds the UI too, so `test` does the same.
#
# Both jobs then run expose-dnx.sh: the build job and every test job whose
# project references the AppHost build it, and Aspire 17's AppHost build sets
# up the Aspire CLI bundle with dnx, which isn't always on PATH. It changes
# nothing where dnx or the aspire CLI already is, so a new test project that
# builds the AppHost needs no change here.
#
# Without pnpm on PATH it runs `corepack enable pnpm` (the version comes from
# packageManager in package.json) into "$RUNNER_TEMP/corepack-bin", and adds
# that folder to "$GITHUB_PATH" for the later steps when it is set.
#
# The test name comes from a file name in the PR, so treat it as data: quote
# it and never eval it. Exit 2 on a usage error, 1 when the setup fails.
# Tested by .github/ci/tests/prepare.test.sh.
set -euo pipefail

usage() {
  echo "usage: prepare.sh build | prepare.sh test <test-name>" >&2
  exit 2
}

job="${1:-}"
test_name="${2:-}"
case "$job" in
  build) ;;
  test) [[ -n "$test_name" ]] || usage ;;
  *) usage ;;
esac

cd "$(dirname "${BASH_SOURCE[0]}")/../.."

if ! command -v pnpm > /dev/null 2>&1; then
  if ! command -v corepack > /dev/null 2>&1; then
    echo "prepare.sh: neither pnpm nor corepack is on PATH: install Node.js with corepack (then corepack enable pnpm), or pnpm itself." >&2
    exit 1
  fi
  shim_dir="${RUNNER_TEMP:-${TMPDIR:-/tmp}}/corepack-bin"
  mkdir -p "$shim_dir"
  export COREPACK_ENABLE_DOWNLOAD_PROMPT=0
  corepack enable --install-directory "$shim_dir" pnpm
  export PATH="$shim_dir:$PATH"
  if [[ -n "${GITHUB_PATH:-}" ]]; then echo "$shim_dir" >> "$GITHUB_PATH"; fi
fi

if ! pnpm install --frozen-lockfile; then
  echo "prepare.sh: pnpm install --frozen-lockfile failed (shown above). If pnpm-lock.yaml is out of date, run pnpm install and commit the lockfile." >&2
  exit 1
fi

tailwind_cli=src/UI/node_modules/@tailwindcss/cli/package.json
if [[ ! -f "$tailwind_cli" ]]; then
  echo "prepare.sh: pnpm install left no $tailwind_cli, so the UI build can't run Tailwind: pnpm-workspace.yaml must list src/UI under packages." >&2
  exit 1
fi

bash .github/ci/expose-dnx.sh
