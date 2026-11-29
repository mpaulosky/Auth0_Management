#!/usr/bin/env bash
# Runs shfmt -d over the files 72-shellcheck checks, in the style .editorconfig gives them. Files under .squad/ are left
# out: .editorconfig unsets their style, because Squad writes them (D11).
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

mapfile -t files < <(git ls-files | grep -E '\.sh$|^scripts/[^/.]+$|^\.github/hooks/((pre|post)-[a-z-]+|(prepare-)?commit-msg)$' \
  | grep -v '^\.squad/')
((${#files[@]} > 0)) || step_skip "There are no shell files to check."
need_tool shfmt "Install shfmt v3.14.1, the version CI pins (https://github.com/mvdan/sh/releases)."
shfmt -d "${files[@]}" || step_fail "shfmt would reformat the files above: run shfmt -w on them."
