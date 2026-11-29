#!/usr/bin/env bash
# Helpers the pre-push steps source. Not a step itself: the runner runs NN-*.sh only.
# shellcheck shell=bash

# step_fail <message>: say why on stderr and fail the step.
step_fail() {
  echo "❌ $*" >&2
  exit 1
}

# step_skip <reason>: say why and skip the step (exit 78).
step_skip() {
  echo "⏭  $*"
  exit 78
}

# need_tool <command> <install hint>: a missing tool fails with the hint (exit 1, never 127). Nothing is installed.
need_tool() {
  command -v "$1" > /dev/null 2>&1 || step_fail "$1 isn't on PATH. $2"
}

need_dotnet() {
  need_tool dotnet "Install the .NET SDK that global.json names (dotnet): https://dot.net/download"
  export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 DOTNET_NOLOGO=1
}

need_out() {
  [[ -n "${PREPUSH_OUT:-}" && -d "$PREPUSH_OUT" ]] \
    || step_fail "PREPUSH_OUT isn't a folder: run the steps through .github/hooks/pre-push."
}

# skip_if_fast <what is skipped>: PREPUSH_FAST (set only on a run by hand) skips the slow steps.
skip_if_fast() {
  [[ -z "${PREPUSH_FAST:-}" ]] || step_skip "PREPUSH_FAST=${PREPUSH_FAST}: $1"
}

# setting <git config key> <variable> <default true|false>: prints true or false. The variable, when set, wins over
# git config, which wins over the default. Use it as: value="$(setting ...)" || exit 1.
setting() {
  local key="$1" var="$2" value
  value="${!var:-}"
  [[ -n "$value" ]] || value="$(git config --get "$key" 2> /dev/null)" || value="$3"
  case "$(tr '[:upper:]' '[:lower:]' <<< "$value")" in
    1 | true | yes | on) echo true ;;
    0 | false | no | off) echo false ;;
    *) step_fail "$var / git config $key is '$value': use true or false (1 or 0)." ;;
  esac
}

# e2e_setting: whether the *E2E* test projects run (prepush.e2e or PREPUSH_E2E, on by default).
e2e_setting() {
  setting prepush.e2e PREPUSH_E2E true
}

# the_slnx: prints the one *.slnx at the repo root; fails unless there is exactly one.
the_slnx() {
  local found=() file
  while IFS= read -r file; do
    found+=("${file#./}")
  done < <(find . -maxdepth 1 -type f -name '*.slnx' | LC_ALL=C sort)
  if ((${#found[@]} != 1)); then
    step_fail "Expected exactly one *.slnx at the repo root, found ${#found[@]}${found[*]:+: ${found[*]}}."
  fi
  echo "${found[0]}"
}
