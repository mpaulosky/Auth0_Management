using System.Text.Json.Nodes;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// CI runs every .github/ci/tests/*.test.sh suite, the same list the pre-push hook runs (#28).
//
// Before #28, ci.yml ran only check-coverage.test.sh. prepare.test.sh, expose-dnx.test.sh and the rest ran only in the hook's
// 10-repo-tests step, so a PR pushed without the hook, or merged by hand, could break the scripts they test unnoticed.
//
// The contract:
// - ci.yml's Hook tests job runs `bash .github/hooks/pre-push.d/10-repo-tests.sh`, the hook's own step. CI and the hook read one
//   glob, so they can't drift, and a new suite runs in CI with no edit to ci.yml.
// - No other step names a .github/ci/tests/ suite, so none runs twice.
// - The job runs on every PR: no `if`, no `needs`, and the pull_request trigger has no path filter. That covers every PR that touches
//   .github/ci/**, prepare.sh or the suites.
// - The guard: run from a root holding a stub of each suite in the repo, plus a new one, the job's step runs every stub.
//
// Ported from .github/scripts/tests/test_ci_runs_every_ci_shell_suite.py (#117); docs/migration/pytest-map-workflows.tsv maps each case.
public class CiRunsEveryCiShellSuiteTests
{
	const string StepRun = "bash .github/hooks/pre-push.d/10-repo-tests.sh";

	// The PATH the step runs with: the system's folders only, as the pytest suite gave it.
	const string SystemPath = "/usr/bin:/bin";

	static JsonObject Ci() => WorkflowFiles.Json("ci.yml");

	static JsonObject HookTests()
	{
		var jobs = Ci()["jobs"]!.AsObject();
		Assert.True(jobs.ContainsKey("hook-tests"), $"ci.yml has no hook-tests job: {string.Join(", ", jobs.Select(pair => pair.Key))}");
		return jobs["hook-tests"]!.AsObject();
	}

	static JsonNode SuitesStep()
	{
		var found = HookTests()["steps"]!.AsArray().OfType<JsonNode>().Where(step => WorkflowFiles.Text(step["run"]).Trim() == StepRun).ToList();
		Assert.True(found.Count == 1, $"the hook-tests job should have exactly one step whose run is '{StepRun}': {found.Count}");
		return found[0];
	}

	// The suites step as RunStep takes it.
	static WorkflowStep Runnable(JsonNode step) =>
		new("ci.yml", WorkflowFiles.Text(step["id"]), WorkflowFiles.Text(step["name"]), WorkflowFiles.Text(step["run"]), new Dictionary<string, string>());

	// A root holding a copy of the hook's pre-push.d, as the step finds it, and an empty .github/ci/tests to put suites in.
	static string Root(TempFolder scratch, out string tests)
	{
		var root = scratch.Folder("repo");
		Folders.Copy(Repo.Path(".github", "hooks", "pre-push.d"), Path.Combine(root, ".github", "hooks", "pre-push.d"));
		tests = Directory.CreateDirectory(Path.Combine(root, ".github", "ci", "tests")).FullName;
		return root;
	}

	[Fact]
	public void HookTestsJob_SuitesStep_RunsTheHooksRepoTestsStep()
	{
		var step = SuitesStep();

		Assert.False(WorkflowFiles.Truthy(step["continue-on-error"]), "a failing suite must fail the job");
		Assert.False(WorkflowFiles.Truthy(step["if"]), "the step runs on every run of the job");
	}

	[Fact]
	public void CiSteps_NoOtherStep_RunsACiSuiteByName()
	{
		foreach (var (name, job) in Ci()["jobs"]!.AsObject())
		{
			foreach (var step in (job?["steps"] as JsonArray ?? []).OfType<JsonNode>())
			{
				var run = WorkflowFiles.Text(step["run"]);
				Assert.False(run.Contains(".github/ci/tests/", StringComparison.Ordinal),
					$"{name}: '{WorkflowFiles.Text(step["name"])}' runs a suite by name, so it would run twice: {run}");
			}
		}
	}

	[Fact]
	public void HookTestsJob_RunsOnEveryPr()
	{
		var job = HookTests();
		Assert.False(job.ContainsKey("if"), $"the hook-tests job is conditional: {job["if"]?.ToJsonString()}");
		Assert.False(job.ContainsKey("needs"), $"the hook-tests job waits on {job["needs"]?.ToJsonString()}, which can skip it");

		// A YAML 1.1 reader takes the bare key on for true, so that counts too.
		var workflow = Ci();
		var triggers = Assert.IsType<JsonObject>(workflow.ContainsKey("on") ? workflow["on"] : workflow["true"]);
		Assert.True(triggers.ContainsKey("pull_request"), $"ci.yml doesn't run on pull_request: {triggers.ToJsonString()}");
		// A bare pull_request: holds no settings, so it has no path filter either.
		var pullRequest = triggers["pull_request"] as JsonObject ?? [];
		Assert.False(pullRequest.ContainsKey("paths") || pullRequest.ContainsKey("paths-ignore"),
			$"ci.yml's pull_request trigger has a path filter: {pullRequest.ToJsonString()}");
	}

	[Fact]
	public void SuitesStep_EverySuiteInTheRepoAndANewOne_AllRun()
	{
		var names = Directory.EnumerateFiles(Repo.Path(".github", "ci", "tests"), "*.test.sh").Select(path => Path.GetFileName(path)!)
			.Order(StringComparer.Ordinal).ToList();
		Assert.True(names.Count > 0, "no suites in .github/ci/tests");
		names.Add("zz-added-later.test.sh");

		using var scratch = new TempFolder();
		var root = Root(scratch, out var tests);
		foreach (var name in names)
			File.WriteAllText(Path.Combine(tests, name), $"echo \"ran {name}\" >> \"$RAN\"\n");
		File.WriteAllText(Path.Combine(tests, "helper.sh"), "echo \"ran helper.sh\" >> \"$RAN\"\n");
		var ran = scratch.File("ran.txt");

		var done = Steps.RunStep(Runnable(SuitesStep()), new Dictionary<string, string> { ["PATH"] = SystemPath, ["RAN"] = ran }, workingDirectory: root);

		Assert.True(done.ExitCode == 0, done.Stdout + done.Stderr);
		var lines = File.ReadAllText(ran).Split('\n')[..^1];
		Assert.Equal(names.Select(name => $"ran {name}").Order(StringComparer.Ordinal), lines.Order(StringComparer.Ordinal));
	}

	[Fact]
	public void SuitesStep_AFailingSuite_FailsTheStep()
	{
		using var scratch = new TempFolder();
		var root = Root(scratch, out var tests);
		File.WriteAllText(Path.Combine(tests, "a.test.sh"), "exit 1\n");
		File.WriteAllText(Path.Combine(tests, "b.test.sh"), "exit 0\n");

		var done = Steps.RunStep(Runnable(SuitesStep()), new Dictionary<string, string> { ["PATH"] = SystemPath }, workingDirectory: root);

		Assert.True(done.ExitCode != 0, done.Stdout + done.Stderr);
		Assert.Contains("a.test.sh", done.Stderr, StringComparison.Ordinal);
	}
}
