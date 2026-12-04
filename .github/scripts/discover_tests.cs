#!/usr/bin/env dotnet
#:include Gh.cs
#:include DiscoverTests.cs
#:property PublishAot=false
// List the test projects under tests/ as the CI test matrix. DiscoverTests.cs holds the logic; Gh.cs the argument parser and Script.Run.
//
// Called by the "Discover Test Projects" job in .github/workflows/ci.yml, which runs main's copy, never the PR's (#322): it takes this
// file and its includes from the base with git show into RUNNER_TEMP, builds them there, and runs the dll over the PR's tree:
//
//     dotnet "$RUNNER_TEMP/base-out/discover_tests/discover_tests.dll" --root "$GITHUB_WORKSPACE" --output "$GITHUB_OUTPUT"
//
// So a change to this file, or to what it includes, takes effect in CI once it merges.
//
// It appends the matrix ({"include": [...]}, one entry per test project, in json.dumps's form) and
// has_tests=true|false to the output file. The pre-push hook's 50-test step runs it with --list instead, which prints each test project's
// path, one per line, so the hook tests the same projects CI does. --list prints nothing else on stdout: its messages go to stderr.
//
// A project is a test project when IsTestProject resolves to true, read the way MSBuild imports it: the .csproj's own value wins, then the
// nearest Directory.Build.props above it. MSBuild imports only that nearest file, so a parent one counts only when the nearest imports it
// (the usual GetPathOfFileAbove('Directory.Build.props', ...) line). A helper library that sets neither is skipped.
//
// A Condition on IsTestProject, or on its PropertyGroup, is evaluated against the project's name when it has one of these shapes,
// optionally negated with !: $(MSBuildProjectName.Contains('x')), .StartsWith('x'), .EndsWith('x'), or '$(MSBuildProjectName)' == 'x'
// (or !=). This repo's root Directory.Build.props sets IsTestProject only where $(MSBuildProjectName.Contains('.Tests')), so a helper
// library under tests/ whose name lacks .Tests stays out. Any other Condition is logged as a notice (on stderr with --list) and counts as
// holding, so a project isn't dropped from the tests.
//
// Each entry's uses_test_env is the project's opt-in to the TEST_ENV secret: ci.yml's test job loads the secret only for an entry where
// it's true, so one that needs no secret (tests/Workflows.Tests, whose steps run workflow code) never gets it. It's true only when the
// project's own .csproj holds one plain <UsesTestEnv>true</UsesTestEnv> (true in any ASCII case, as MSBuild compares it) as a child of a
// PropertyGroup that is a child of the Project, with no Condition on either. Discovery doesn't model MSBuild for this (#132): it checks the
// files below, and each of these makes it false, with a warning naming the file and the reason (on stderr with --list). In the .csproj:
// UsesTestEnv with a Condition or in a PropertyGroup with one; in a Choose, a Target or an item; set more than once; a value other than
// plain true or false (empty, a property reference, whitespace around it, or an element, comment or CDATA section in it); and any Import.
// In the project's .csproj.user, a Directory.Build.props, Directory.Build.targets or Directory.Packages.props in its folder or any above it
// up to the repo root, or a file one of those imports by a plain path: UsesTestEnv, and an Import of anything else (the usual Import of the
// next Directory.Build.props or .targets up, with no Sdk, is skipped only in a Directory.Build.props or .targets in the project's folder or
// one above it, as that file is read anyway); an Import by a plain path that resolves outside the repo root or into an obj or bin folder,
// in any case, which isn't read; and an imported file that isn't XML, unless it's the .csproj.user or one of those build files. In the
// .csproj and every one of those files: any Sdk element, and a Project Sdk attribute naming anything but Microsoft.NET.Sdk or its .Web,
// .Razor, .Worker, .BlazorWebAssembly or .WindowsDesktop (in that case, with no version). Any Directory.Build.rsp in the project's folder
// or one above it up to the repo root, whatever it holds (MSBuild reads its switches, which can set UsesTestEnv without naming it).
// Discovery reads nothing else for this: not the project's obj/ (the props and targets the SDK imports from MSBuildProjectExtensionsPath;
// obj/ is git-ignored, and a file forced into it is left to review), the packages a project references, an SDK's own files, or the command
// line and environment CI builds with. A plain <UsesTestEnv>false</UsesTestEnv> is false with no warning, and so is a project that sets
// nothing.
//
// The projects are every name ending in .csproj under tests/, in pathlib's sorted order (by path part, so tests/a/x.csproj comes before
// tests/a-b/x.csproj); a symlinked folder is not searched. A repo with no projects under tests/ gets has_tests=false, so the test matrix
// is skipped while it's bootstrapped. Projects that are all skipped fail the job instead: "Test Suite" passes a skipped matrix, so a
// discovery miss would otherwise pass every PR with no tests run.
//
// Exit 0 once the matrix is appended or the paths printed; 1 when projects exist but none is a test project, or a project or build file it
// reads (the .csproj.user or one of those build files, even one an Import reaches first; another file a build file imports only turns
// UsesTestEnv off) isn't XML or the output can't be appended (the exception on stderr, naming the file that isn't XML); 2 on a usage
// error (argparse's: exactly one of --output and --list, an option may be given by a unique prefix of its name). The standard library only.
using Baseline;

return Script.Run((stdout, stderr) => DiscoverTests.Run(args, stdout, stderr));
