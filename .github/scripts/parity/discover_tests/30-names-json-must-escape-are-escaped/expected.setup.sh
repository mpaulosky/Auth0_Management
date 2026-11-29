#!/usr/bin/env bash
# Renames expected.tree/'s copy the way setup.sh renames tree/'s.
set -euo pipefail
exec bash "${BASH_SOURCE[0]%/*}/setup.sh"
