#!/usr/bin/env bash
# *.rsp is git-ignored, so the response file is checked in as Directory.Build.rsp.in.
set -euo pipefail
mv tests/App.Tests/Directory.Build.rsp.in tests/App.Tests/Directory.Build.rsp
