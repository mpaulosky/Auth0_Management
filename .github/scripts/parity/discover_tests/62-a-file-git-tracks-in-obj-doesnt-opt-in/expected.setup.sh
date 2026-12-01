#!/usr/bin/env bash
# obj/ is git-ignored, so the folder is checked in as objdir/.
set -euo pipefail
mv tests/App.Tests/objdir tests/App.Tests/obj
