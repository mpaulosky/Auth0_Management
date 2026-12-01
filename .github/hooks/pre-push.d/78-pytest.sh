#!/usr/bin/env bash
# Interim: issue #6 removes this step, with pytest and the rest of the Python test tooling, once the xUnit migration
# (#2) lands.
#
# The Python tests in .github/scripts/tests, as CI's python-tests job runs them, in a git-ignored venv, .venv-tests/,
# which is built with the job's pip install from .github/scripts/requirements-tests.txt (hashed wheels only). The venv
# holds a stamp, written once the install has worked: the requirements file's sha256 and the identity of the python3
# on PATH (sys.implementation.cache_tag and sys.hexversion). It is reused only while the stamp matches and its python
# starts; otherwise, an older-format stamp included, it is deleted and rebuilt.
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
# hexversion changes with every python3 release, patch and pre-release included, so an upgrade that leaves bin/python
# resolving to a new interpreter over the old site-packages rebuilds; cache_tag (cpython-312, pypy310) tells
# implementations apart at the same version. sys.version isn't used: it holds the build date and compiler, which a
# distro rebuild of the same release changes.
PY_ID_CODE='import sys; print(sys.implementation.cache_tag, "%x" % sys.hexversion)'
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

# The last suites were ported to xUnit (#5): with no test file left, pytest would collect nothing and exit 5, so the step
# skips instead, until #6 removes it. The glob looks in the top folder only, where every test file has been; pytest would
# also collect from subfolders, but none holds a test file.
shopt -s nullglob
suites=(.github/scripts/tests/test_*.py .github/scripts/tests/*_test.py)
shopt -u nullglob
[[ ${#suites[@]} -gt 0 ]] || step_skip "There are no Python test files in .github/scripts/tests (all are ported to xUnit), so pytest doesn't run."
need_tool python3 "Install Python 3.12 or later (python3): https://www.python.org/downloads/"
[[ -f "$REQUIREMENTS" ]] || step_fail "There is no $REQUIREMENTS to build the test venv from."
if command -v sha256sum > /dev/null 2>&1; then
  req_sha="$(sha256sum "$REQUIREMENTS" | cut -d' ' -f1)"
else
  need_tool shasum "Install coreutils (sha256sum) or Perl's shasum."
  req_sha="$(shasum -a 256 "$REQUIREMENTS" | cut -d' ' -f1)"
fi
py_id="$(python3 -c "$PY_ID_CODE")" && [[ -n "$py_id" ]] \
  || step_fail "python3 couldn't report its version (shown above), so $VENV can't be checked against it."
want="requirements-sha256 $req_sha"$'\n'"python $py_id"

if [[ ! -x "$VENV/bin/python" ]]; then
  why="it has no bin/python"
elif [[ ! -f "$STAMP" ]]; then
  why="it has no stamp"
elif [[ "$(cat "$STAMP")" != "$want" ]]; then
  why="$REQUIREMENTS or python3 ($py_id) changed since it was built, or its stamp is an older format"
elif ! "$VENV/bin/python" -c pass > /dev/null 2>&1; then
  why="its python doesn't start"
else
  why=""
fi

if [[ -z "$why" ]]; then
  echo "Reusing $VENV: $REQUIREMENTS and python3 ($py_id) haven't changed since it was built."
else
  python3 -c 'import ensurepip, venv' > /dev/null 2>&1 \
    || step_fail "python3 has no venv or ensurepip module. Install it (Debian and Ubuntu: sudo apt install python3-venv)."
  echo "Building $VENV from $REQUIREMENTS: $why."
  rm -rf "$VENV"
  python3 -m venv "$VENV" || {
    rm -rf "$VENV"
    step_fail "python3 -m venv $VENV failed (shown above). On Debian and Ubuntu, install python3-venv."
  }
  # The python-tests job's install, run by the venv's python: never a pip from outside it.
  PIP_DISABLE_PIP_VERSION_CHECK=1 "$VENV/bin/python" -m pip install --require-hashes --no-deps --only-binary=:all: \
    -r "$REQUIREMENTS" || step_fail "pip couldn't install $REQUIREMENTS (shown above), so $VENV is rebuilt next run."
  # Last, so only a venv whose install worked looks built.
  printf '%s\n' "$want" > "$STAMP"
fi

# No cache or bytecode, so the run writes nothing into the tree.
PYTHONDONTWRITEBYTECODE=1 "$VENV/bin/python" -m pytest .github/scripts/tests -q -p no:cacheprovider \
  || step_fail "pytest failed (shown above)."
