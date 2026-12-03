using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// The required-checks docs guard runs on every PR, docs-only included (#239).
//
// RequiredChecksDocsTests runs in the test matrix, which a PR that changes only docs skips (Q58 b). A docs-only PR that edits
// docs/PROCESS.md is the one most likely to change its Required checks list, so ci.yml's Hook tests job, a required check that runs on
// every run with no if and no needs (pinned by CiHookTestsLayoutTests), also runs .github/scripts/check_required_checks_docs.cs, as it
// runs the Windows path check (#229).
//
// The contract:
// - Hook tests builds the guard in a step of its own, after the job's setup-dotnet, and runs it over the checkout, before the first
//   test suite, so a slow suite that hits the job's timeout can't hide it. The steps build and run main's copy, never the PR's (#256,
//   Mal's F1 on #313); BaseCheckerTests pins their commands and runs them.
// - The rule exists once, in tests/Workflows.Tests/Rules/RequiredChecksRule.cs: check_required_checks_docs.cs takes that file with
//   #:include, RequiredChecksDocsTests calls it, and no other code file declares the required checks' list.
public partial class RequiredChecksDocsJobTests
{
	const string RuleFile = "tests/Workflows.Tests/Rules/RequiredChecksRule.cs";
	const string Build = "Build the required-checks docs guard";
	const string Check = "Check docs/PROCESS.md names the checks main-rules requires";

	static List<JsonNode> HookTestsSteps() =>
		[.. WorkflowFiles.Json("ci.yml")["jobs"]!["hook-tests"]!["steps"]!.AsArray().OfType<JsonNode>()];

	static int IndexOf(List<JsonNode> steps, Func<JsonNode, bool> match, string what)
	{
		var index = steps.FindIndex(step => match(step));
		Assert.True(index >= 0, $"Hook tests has no step that {what}");
		return index;
	}

	static string Run(JsonNode step) => WorkflowFiles.Text(step["run"]).Trim();

	static string Name(JsonNode step) => WorkflowFiles.Text(step["name"]);

	[Fact]
	public void HookTests_BuildsAndRunsTheGuard_AfterTheSdkAndBeforeTheFirstSuite()
	{
		var steps = HookTestsSteps();

		var setup = IndexOf(steps, step => WorkflowFiles.Text(step["uses"]).StartsWith("actions/setup-dotnet@", StringComparison.Ordinal), "sets up .NET");
		var build = IndexOf(steps, step => Name(step) == Build, $"is named \"{Build}\"");
		var check = IndexOf(steps, step => Name(step) == Check, $"is named \"{Check}\"");
		var firstSuite = IndexOf(steps, step => Run(step).StartsWith("bash ", StringComparison.Ordinal), "runs a test suite");

		Assert.True(setup < build && build < check, $"setup {setup}, build {build}, check {check}: the SDK, then the build, then the check");
		Assert.True(check < firstSuite, $"the check is step {check}, after the first suite at {firstSuite}, so the job's timeout can hide it");
	}

	// The guard's steps take nothing from the job's or the step's environment, so a PR can't feed it a list of its own.
	[Fact]
	public void HookTests_GuardSteps_HaveNoEnv()
	{
		var steps = HookTestsSteps().Where(step => Name(step) is Build or Check).ToList();

		Assert.Equal(2, steps.Count);
		Assert.All(steps, step => Assert.Null(step["env"]));
		Assert.Null(WorkflowFiles.Json("ci.yml")["jobs"]!["hook-tests"]!["env"]);
	}

	[Fact]
	public void GuardScript_TakesTheRule_FromTheWorkflowsTestsFile()
	{
		var script = File.ReadAllLines(Repo.Path(".github", "scripts", "check_required_checks_docs.cs"));

		Assert.Contains($"#:include ../../{RuleFile}", script);
		Assert.True(File.Exists(Repo.Path(RuleFile)), $"{RuleFile} is gone");
	}

	[GeneratedRegex(@"\bclass\s+RequiredChecksRule\b")]
	private static partial Regex RuleClass();

	// A list of the required checks: two of main-rules' names, quoted, side by side in one list.
	[GeneratedRegex(@"""PR watcher script tests""\s*,\s*""Test Suite""")]
	private static partial Regex ChecksList();

	// Every code file under .github/, scripts/ and tests/ (build output left out), as a path from the root with / between names.
	static IEnumerable<(string Path, string Text)> CodeFiles() =>
		((string[])[".github", "scripts", "tests"])
			.SelectMany(folder => Directory.EnumerateFiles(Repo.Path(folder), "*", SearchOption.AllDirectories))
			.Select(path => Path.GetRelativePath(Repo.Root, path).Replace(Path.DirectorySeparatorChar, '/'))
			.Where(path => !path.Split('/').Any(name => name is "bin" or "obj" or "node_modules"))
			.Where(path => Path.GetExtension(path) is ".cs" or ".sh" or ".pl" or ".py" or ".mjs" or ".js" or ".yml" or ".yaml")
			.Select(path => (path, File.ReadAllText(Repo.Path(path))));

	// The class is declared in one file, and that file alone holds the list, so the guard on every PR and the test matrix check
	// against the same names.
	[Fact]
	public void RequiredChecksRule_ExistsOnce()
	{
		var files = CodeFiles().ToList();

		Assert.Equal([RuleFile], files.Where(file => RuleClass().IsMatch(file.Text)).Select(file => file.Path));
		Assert.Equal([RuleFile], files.Where(file => ChecksList().IsMatch(file.Text)).Select(file => file.Path));
	}
}
