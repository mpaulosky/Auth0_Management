#!/usr/bin/env bash
# Makes what a file in tree/ can't hold: two 150-character folder names, whose path is too long for a Windows checkout. The inner
# folder is checked in as long/.
set -euo pipefail
outer=$(printf 'L%.0s' {1..150})
inner=$(printf 'M%.0s' {1..150})
mkdir -- "$outer"
mv -- long "$outer/$inner"
