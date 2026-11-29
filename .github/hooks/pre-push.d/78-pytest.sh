#!/usr/bin/env bash
# The Python tests in .github/scripts/tests, as CI's python-tests job runs them, in a git-ignored venv, .venv-tests/,
# which is built with the job's pip install from .github/scripts/requirements-tests.txt (hashed wheels only). The venv
# holds the requirements file's sha256, written once the install has worked, and is rebuilt only when that changes.
#
# It runs only when the branch's changes since its merge-base with origin/main (the copy the up-to-date guard
# fetched) touch .github/scripts/, .github/workflows/ or .github/ci/; otherwise it skips. With no origin/main, or no
# merge-base with it, it can't tell, so it runs. prepush.pytest=false (git config) or PREPUSH_PYTEST=0 turns it off.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

REQUIREMENTS=.github/scripts/requirements-tests.txt
VENV=.venv-tests
STAMP="$VENV/.requirements.sha256"
GATED=(.github/scripts .github/workflows .github/ci)

on="$(setting prepush.pytest PREPUSH_PYTEST true)" || exit 1
[[ "$on" == true ]] || step_skip "pytest is off (prepush.pytest=false or PREPUSH_PYTEST=0). Turn it back on with" \
  "git config --local --unset prepush.pytest, or PREPUSH_PYTEST=1."

if base="$(git merge-base HEAD refs/remotes/origin/main 2> /dev/null)"; then
  # Against the working tree, so an uncommitted change counts too.
  [[ -n "$(git diff --name-only "$base" -- "${GATED[@]}")" ]] \
    || step_skip "Nothing under ${GATED[*]} changed since the merge-base with origin/main, so the Python tests don't run."
else
  echo "⚠️  No merge-base with origin/main to compare with, so the Python tests run."
fi

need_tool python3 "Install Python 3.12 or later (python3): https://www.python.org/downloads/"
[[ -f "$REQUIREMENTS" ]] || step_fail "There is no $REQUIREMENTS to build the test venv from."
if command -v sha256sum > /dev/null 2>&1; then
  want="$(sha256sum "$REQUIREMENTS" | cut -d' ' -f1)"
else
  need_tool shasum "Install coreutils (sha256sum) or Perl's shasum."
  want="$(shasum -a 256 "$REQUIREMENTS" | cut -d' ' -f1)"
fi

if [[ -x "$VENV/bin/python" && -f "$STAMP" && "$(cat "$STAMP")" == "$want" ]]; then
  echo "Reusing $VENV: $REQUIREMENTS hasn't changed since it was built."
else
  python3 -c 'import ensurepip, venv' > /dev/null 2>&1 \
    || step_fail "python3 has no venv or ensurepip module. Install it (Debian and Ubuntu: sudo apt install python3-venv)."
  echo "Building $VENV from $REQUIREMENTS."
  rm -rf "$VENV"
  python3 -m venv "$VENV" || {
    rm -rf "$VENV"
    step_fail "python3 -m venv $VENV failed (shown above). On Debian and Ubuntu, install python3-venv."
  }
  # The python-tests job's install, run by the venv's python: never a pip from outside it.
  PIP_DISABLE_PIP_VERSION_CHECK=1 "$VENV/bin/python" -m pip install --require-hashes --no-deps --only-binary=:all: \
    -r "$REQUIREMENTS" || step_fail "pip couldn't install $REQUIREMENTS (shown above), so $VENV is rebuilt next run."
  # Last, so only a venv whose install worked looks built.
  echo "$want" > "$STAMP"
fi

# No cache or bytecode, so the run writes nothing into the tree.
PYTHONDONTWRITEBYTECODE=1 "$VENV/bin/python" -m pytest .github/scripts/tests -q -p no:cacheprovider \
  || step_fail "pytest failed (shown above)."
