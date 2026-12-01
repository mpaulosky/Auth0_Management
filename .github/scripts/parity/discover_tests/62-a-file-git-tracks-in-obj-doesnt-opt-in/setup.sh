#!/usr/bin/env bash
# obj/ is git-ignored, so the folder is checked in as objdir/. git tracks one file in it; the restore's own nuget.g.props is untracked.
set -euo pipefail
mv tests/App.Tests/objdir tests/App.Tests/obj
git init -q
git add -f tests/App.Tests/obj/App.Tests.csproj.nuget.g.targets
