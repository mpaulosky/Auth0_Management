#!/usr/bin/env bash
# A fake python3 for pre-push.d.test.sh's 78-pytest cases, linked onto the sandbox PATH as python3. It logs each call
# (tool, working folder, argv, tab-separated) to $STUB_LOG and fails when "python3 <args>" matches a glob in STUB_FAIL.
#   -c <code>       the step's probe for the venv and ensurepip modules: fails with STUB_NO_VENV set
#   -m venv <dir>   makes <dir>/bin/python, a link to venv-python.sh; with STUB_NO_VENV set it fails the way Debian's
#                   python3 does without python3-venv, leaving a half-made <dir> behind
set -uo pipefail
HERE="$(dirname "$(realpath "$0")")"
{
  printf "python3\t%s" "$PWD"
  for arg in "$@"; do printf "\t%s" "$arg"; done
  printf "\n"
} >> "$STUB_LOG"
while IFS= read -r pattern; do
  # shellcheck disable=SC2053 # a glob, as STUB_FAIL gives it
  if [[ -n "$pattern" && "python3 $*" == $pattern ]]; then
    echo "fake python3: failing, as STUB_FAIL asked ($pattern)" >&2
    exit 1
  fi
done <<< "${STUB_FAIL:-}"

case "${1:-} ${2:-}" in
  "-c "*)
    if [[ -n "${STUB_NO_VENV:-}" ]]; then
      echo "ModuleNotFoundError: No module named 'ensurepip'" >&2
      exit 1
    fi
    ;;
  "-m venv")
    dir="${3:?fake python3: -m venv needs a folder}"
    mkdir -p "$dir/bin"
    if [[ -n "${STUB_NO_VENV:-}" ]]; then
      echo "The virtual environment was not created successfully because ensurepip is not available." >&2
      exit 1
    fi
    ln -s "$HERE/venv-python.sh" "$dir/bin/python"
    ;;
  *)
    echo "fake python3: unexpected call: $*" >&2
    exit 2
    ;;
esac
