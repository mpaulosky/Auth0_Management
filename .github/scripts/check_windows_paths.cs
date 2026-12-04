#!/usr/bin/env dotnet
#:include Gh.cs
#:include ../../tests/Architecture.Tests/Rules/WindowsPathRule.cs
#:include CheckWindowsPaths.cs
#:property PublishAot=false
// Fail on a tracked path that Git for Windows, or a checkout on a case-insensitive filesystem, can't hold. CheckWindowsPaths.cs holds
// the logic, Gh.cs the argument parser and Script.Run, and tests/Architecture.Tests/Rules/WindowsPathRule.cs the rules. That file is the
// only copy of the rules: Architecture.Tests' WindowsPathTests runs them too, in the test matrix (#229).
//
// Run by the Hook tests job in .github/workflows/ci.yml on every PR, docs-only and .squad/-only included. It runs the base's copy, so a PR can't
// change the rule that judges it (#256): it takes this file, the files it includes, the .github/scripts MSBuild files and
// global.json from the base commit into $RUNNER_TEMP/base, builds it there and runs the dll over the PR's tree:
//
//     dotnet "$RUNNER_TEMP/base-out/check_windows_paths/check_windows_paths.dll" --root "$GITHUB_WORKSPACE"
//
// To run the branch's own copy, build it (dotnet build .github/scripts/check_windows_paths.cs), then:
//
//     dotnet run --no-build --file .github/scripts/check_windows_paths.cs -- --root .
//
// The test matrix skips on a PR that changes only docs or .squad/ (Q58 b, #219), and those PRs add the most new names (blog posts, the
// team's JSON and history files). A name Windows can't check out would then be caught only on main, after the merge.
//
// It reads git ls-files -z under --root (the index, not the folder) and runs WindowsPathRule.FindViolations on every path. Each finding
// is one ::error:: line, with %, CR and LF in the runner's escapes, so a line break in a name can't start a workflow command.
//
// Exit 0 when every path passes; 1 on any finding, or when git fails (the error names the command, its exit status and what git said);
// 2 on a usage error (argparse's: --root is required). The standard library only; git, found in PATH's absolute folders only, does the
// rest.
using Baseline;

return Script.Run((stdout, stderr) => CheckWindowsPaths.Run(args, stdout, stderr));
