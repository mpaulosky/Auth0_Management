#!/usr/bin/env bash
# obj/ is git-ignored, so the folder is checked in as objdir/. The run's folder is no git repo.
set -euo pipefail
mv tests/App.Tests/objdir tests/App.Tests/obj
