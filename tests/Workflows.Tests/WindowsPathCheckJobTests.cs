using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// The Windows path check runs on every PR, docs-only and .squad/-only included (#229).
//
// WindowsPathTests (Architecture.Tests) runs in the test matrix, which a PR that changes only docs or .squad/ skips (Q58 b, #219). Those
// PRs add the most new names, so ci.yml's Hook tests job, a required check that runs on every run with no if and no needs (pinned by
// CiHookTestsLayoutTests), also runs .github/scripts/check_windows_paths.cs.
//
// The contract:
// - Hook tests sets up the SDK the base's global.json pins with a full-SHA-pinned actions/setup-dotnet, builds the check in a step of its
//   own and runs it over the checkout, before the first test suite, so a slow suite that hits the job's timeout can't hide it. The
//   steps build and run main's copy, never the PR's (#256, Mal's F1 on #313); BaseCheckerTests pins their commands and runs them.
// - The rules exist once, in tests/Architecture.Tests/Rules/WindowsPathRule.cs: check_windows_paths.cs takes that file with #:include,
//   and no other file under .github/ or tests/ declares a WindowsPathRule.
public partial class WindowsPathCheckJobTests
{
	const string RulesFile = "tests/Architecture.Tests/Rules/WindowsPathRule.cs";
	const string Build = "Build the Windows path check";
	const string Check = "Check every tracked path can be checked out on Windows";

	[GeneratedRegex(@"\Aactions/setup-dotnet@[0-9a-f]{40}\z")]
	private static partial Regex PinnedSetupDotnet();

	static List<JsonNode> HookTestsSteps() =>
		[.. WorkflowFiles.Json("ci.yml")["jobs"]!["hook-tests"]!["steps"]!.AsArray().OfType<JsonNode>()];

	static int IndexOf(List<JsonNode> steps, Func<JsonNode, bool> match, string what)
	{
		var index = steps.FindIndex(step => match(step));
		Assert.True(index >= 0, $"Hook tests has no step that {what}");
		return index;
	}

	static string Run(JsonNode step) => WorkflowFiles.Text(step["run"]).Trim();

	[Fact]
	public void HookTests_SetsUpTheSdkThenBuildsAndRunsTheCheck_BeforeTheFirstSuite()
	{
		var steps = HookTestsSteps();

		var setup = IndexOf(steps, step => WorkflowFiles.Text(step["uses"]).StartsWith("actions/setup-dotnet@", StringComparison.Ordinal), "sets up .NET");
		var build = IndexOf(steps, step => WorkflowFiles.Text(step["name"]) == Build, $"is named \"{Build}\"");
		var check = IndexOf(steps, step => WorkflowFiles.Text(step["name"]) == Check, $"is named \"{Check}\"");
		var firstSuite = IndexOf(steps, step => Run(step).StartsWith("bash ", StringComparison.Ordinal), "runs a test suite");

		Assert.Matches(PinnedSetupDotnet(), WorkflowFiles.Text(steps[setup]["uses"]));
		Assert.Equal("${{ runner.temp }}/base/global.json", WorkflowFiles.Text(steps[setup]["with"]?["global-json-file"]));
		Assert.True(setup < build && build < check, $"setup {setup}, build {build}, check {check}: the SDK, then the build, then the check");
		Assert.True(check < firstSuite, $"the check is step {check}, after the first suite at {firstSuite}, so the job's timeout can hide it");
	}

	[Fact]
	public void CheckScript_TakesTheRules_FromTheArchitectureTestsFile()
	{
		var script = File.ReadAllLines(Repo.Path(".github", "scripts", "check_windows_paths.cs"));

		Assert.Contains($"#:include ../../{RulesFile}", script);
		Assert.True(File.Exists(Repo.Path(RulesFile)), $"{RulesFile} is gone");
	}

	[GeneratedRegex(@"\bclass\s+WindowsPathRule\b")]
	private static partial Regex RuleClass();

	// Every code file under .github/, scripts/ and tests/ (build output left out), as a path from the root with / between names.
	static IEnumerable<(string Path, string Text)> CodeFiles() =>
		((string[])[".github", "scripts", "tests"])
			.SelectMany(folder => Directory.EnumerateFiles(Repo.Path(folder), "*", SearchOption.AllDirectories))
			.Select(path => Path.GetRelativePath(Repo.Root, path).Replace(Path.DirectorySeparatorChar, '/'))
			.Where(path => !path.Split('/').Any(name => name is "bin" or "obj" or "node_modules"))
			.Where(path => Path.GetExtension(path) is ".cs" or ".sh" or ".pl" or ".py" or ".mjs" or ".js" or ".yml" or ".yaml")
			.Select(path => (path, File.ReadAllText(Repo.Path(path))));

	// The console input device's name, built here so this file doesn't hold it.
	const string ConsoleInput = "CONIN" + "$";

	// The class is declared in one file, and no other code file holds a copy of its reserved names: the console input device is in
	// no other list Windows keeps, so a second copy of the rules, under any name or in any language, names it too. The rules' own
	// tests name it as well.
	[Fact]
	public void WindowsPathRule_ExistsOnce()
	{
		var files = CodeFiles().ToList();

		Assert.Equal([RulesFile], files.Where(file => RuleClass().IsMatch(file.Text)).Select(file => file.Path));
		Assert.Equal(
			[RulesFile, "tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs"],
			files.Where(file => file.Text.Contains(ConsoleInput, StringComparison.Ordinal)).Select(file => file.Path).Order(StringComparer.Ordinal));
	}
}
