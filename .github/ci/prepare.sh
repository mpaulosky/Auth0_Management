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
# The test jobs of tests/Scripts.Tests.Unit, tests/Scripts.Tests.Integration
# and tests/Workflows.Tests run .github/scripts/check_gh_repo.cs, which reads
# each script's syntax tree from shfmt, so `test` installs shfmt for them: the
# pinned v3.14.1 release binary, checked against the SHA-256 GitHub publishes
# for it (ci.yml's gh-repo job installs the same one), into
# "$RUNNER_TEMP/shfmt-bin", added to "$GITHUB_PATH" for the later steps. The
# other test jobs don't run shfmt, so they download nothing.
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

if [[ "$job" == test ]]; then
  case "$test_name" in
    Scripts.Tests.Unit | Scripts.Tests.Integration | Workflows.Tests) ;;
    *) exit 0 ;;
  esac
  shfmt_version="3.14.1"
  shfmt_sha256="76e77641faa025814b77f153b29796b8e6fa2fca03e0c76a691608b86c7ea7bf"
  shfmt_dir="${RUNNER_TEMP:-${TMPDIR:-/tmp}}/shfmt-bin"
  mkdir -p "$shfmt_dir"
  if ! curl -fsSL --retry 3 --retry-all-errors -o "$shfmt_dir/shfmt.download" \
    "https://github.com/mvdan/sh/releases/download/v${shfmt_version}/shfmt_v${shfmt_version}_linux_amd64"; then
    echo "prepare.sh: downloading shfmt v${shfmt_version} failed (shown above)." >&2
    exit 1
  fi
  if ! (cd "$shfmt_dir" && echo "${shfmt_sha256}  shfmt.download" | sha256sum -c -); then
    rm -f "$shfmt_dir/shfmt.download"
    echo "prepare.sh: the shfmt v${shfmt_version} download doesn't match its pinned SHA-256, so it isn't installed." >&2
    exit 1
  fi
  mv "$shfmt_dir/shfmt.download" "$shfmt_dir/shfmt"
  chmod 0755 "$shfmt_dir/shfmt"
  if [[ -n "${GITHUB_PATH:-}" ]]; then echo "$shfmt_dir" >> "$GITHUB_PATH"; fi
  "$shfmt_dir/shfmt" --version
fi
