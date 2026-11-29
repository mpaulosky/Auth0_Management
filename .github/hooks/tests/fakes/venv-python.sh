#!/usr/bin/env bash
# A fake venv python for pre-push.d.test.sh's 78-pytest cases: python3.sh links <venv>/bin/python to it. It logs each
# call (venv-python, working folder, argv, tab-separated) to $STUB_LOG and fails when "venv-python <args>" matches a glob
# in STUB_FAIL.
#   -c pass             passes: the step's check that the venv's python starts
#   -m pip install ...  passes; with STUB_PIP_PARTIAL set it writes part of a package into the venv, then fails
#   -m pytest ...       passes, printing a pytest-like summary
set -uo pipefail
{
  printf "venv-python\t%s" "$PWD"
  for arg in "$@"; do printf "\t%s" "$arg"; done
  printf "\n"
} >> "$STUB_LOG"
while IFS= read -r pattern; do
  # shellcheck disable=SC2053 # a glob, as STUB_FAIL gives it
  if [[ -n "$pattern" && "venv-python $*" == $pattern ]]; then
    echo "fake venv python: failing, as STUB_FAIL asked ($pattern)" >&2
    exit 1
  fi
done <<< "${STUB_FAIL:-}"

case "${1:-} ${2:-}" in
  "-c pass") ;;
  "-m pip")
    if [[ -n "${STUB_PIP_PARTIAL:-}" ]]; then
      venv="$(dirname "$(dirname "$0")")"
      mkdir -p "$venv/lib/site-packages/pytest"
      echo "ERROR: THESE PACKAGES DO NOT MATCH THE HASHES FROM THE REQUIREMENTS FILE." >&2
      exit 1
    fi
    echo "Successfully installed the pinned packages"
    ;;
  "-m pytest") echo "3 passed in 0.01s" ;;
  *)
    echo "fake venv python: unexpected call: $*" >&2
    exit 2
    ;;
esac
