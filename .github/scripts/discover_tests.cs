#!/usr/bin/env dotnet
#:include Gh.cs
#:include DiscoverTests.cs
#:property PublishAot=false
// List the test projects under tests/ as the CI test matrix. DiscoverTests.cs holds the logic; Gh.cs the argument parser and Script.Run.
//
// Called by the "Discover Test Projects" job in .github/workflows/ci.yml, after a step that builds it
// (dotnet build .github/scripts/discover_tests.cs):
//
//     dotnet run --no-build --file .github/scripts/discover_tests.cs -- --output "$GITHUB_OUTPUT"
//
// It appends the matrix ({"include": [...]}, one entry per test project, in json.dumps's form) and
// has_tests=true|false to the output file. The pre-push hook's 50-test step runs it with --list instead, which prints each test project's
// path, one per line, so the hook tests the same projects CI does. --list prints nothing else on stdout: its messages go to stderr.
//
// A project is a test project when IsTestProject resolves to true, read the way MSBuild imports it: the .csproj's own value wins, then the
// nearest Directory.Build.props above it. MSBuild imports only that nearest file, so a parent one counts only when the nearest imports it
// (the usual GetPathOfFileAbove('Directory.Build.props', ...) line). A helper library that sets neither is skipped.
//
// Each entry's uses_test_env is true when UsesTestEnv resolves to true for the project, read the same way, and false when nothing sets
// it. ci.yml's test job loads the TEST_ENV secret only for an entry where it's true, so a project opts in to the secret with
// <UsesTestEnv>true</UsesTestEnv>, and one that needs no secret (tests/Workflows.Tests, whose steps run workflow code) never gets it.
//
// A Condition on IsTestProject or UsesTestEnv, or on its PropertyGroup, is evaluated against the project's name when it has one of these
// shapes, optionally negated with !: $(MSBuildProjectName.Contains('x')), .StartsWith('x'), .EndsWith('x'), or '$(MSBuildProjectName)' ==
// 'x' (or !=). This repo's root Directory.Build.props sets IsTestProject only where $(MSBuildProjectName.Contains('.Tests')), so a helper
// library under tests/ whose name lacks .Tests stays out. Any other Condition is logged (on stderr with --list), and the two properties
// fall back differently. On IsTestProject it's a notice and counts as holding, so a project isn't dropped from the tests. On UsesTestEnv
// it's a warning and makes the project's UsesTestEnv false, wherever the declaration sits in the project or the props it inherits, so the
// secret isn't handed to every project under a Condition this can't read, such as an 'Or' or $(Configuration), and an opt-out under one
// isn't skipped, leaving an earlier or inherited true in effect (#132). So does a UsesTestEnv declaration that may apply whose value isn't
// exactly true or false in some case: MSBuild reads <UsesTestEnv></UsesTestEnv> and $(NoSecret) as empty, an opt-out, and keeps the
// whitespace in ' true ', which is neither. A declaration under a Condition that exactly doesn't hold can't apply and counts for nothing.
// That fallback is the only guard on the opt-in in a repo without a test pinning which projects set it.
// On UsesTestEnv, one of those shapes whose x holds any '$', '@' or '%' can't be read either: a property reference ('$(ExcludedProject)'),
// an item or metadata reference ('@(Excluded)', '%(Excluded.Identity)') or a %XX escape ('Excl%75ded', which MSBuild reads as 'Excluded').
// x would be compared as literal text, so a != would hold for the excluded project too. Nor can one whose x or project name holds a
// character outside printable ASCII, a StartsWith or EndsWith any culture answers otherwise than an ordinal comparison does (MSBuild
// compares them by culture: Danish reads 'Aa' as one letter), or an == or != whose x reads as a number or a boolean (MSBuild compares
// '1.0' == '1' and 'On' == 'yes' as such). On IsTestProject x stays literal and every comparison ordinal.
//
// The projects are every name ending in .csproj under tests/, in pathlib's sorted order (by path part, so tests/a/x.csproj comes before
// tests/a-b/x.csproj); a symlinked folder is not searched. A repo with no projects under tests/ gets has_tests=false, so the test matrix
// is skipped while it's bootstrapped. Projects that are all skipped fail the job instead: "Test Suite" passes a skipped matrix, so a
// discovery miss would otherwise pass every PR with no tests run.
//
// Exit 0 once the matrix is appended or the paths printed; 1 when projects exist but none is a test project, or a project file isn't XML
// or the output can't be appended (the exception on stderr); 2 on a usage error (argparse's: exactly one of
// --output and --list, an option may be given by a unique prefix of its name). The standard library only.
using Baseline;

return Script.Run((stdout, stderr) => DiscoverTests.Run(args, stdout, stderr));
