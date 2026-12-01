using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// ci.yml's shell test suites run in three jobs, each well inside its timeout (#45).
//
// Hook tests ran every shell suite one after another, about 4 minutes against a 5-minute timeout, and a slow runner cancelled it at
// 5m14s with no test failing (#42, run 46321796567). The two slowest suites, cleanup.test.sh (1m38s to 2m23s) and watch-pr.test.sh
// (about 45s), now run in their own jobs, in parallel with the rest, so each job has about twice its slowest observed time as
// headroom, and a slowdown shows in the suite's own job.
//
// The contract:
// - Three jobs, by id and stable name: hook-tests "Hook tests", cleanup-tests "Cleanup script tests" and watch-pr-tests "PR watcher
//   script tests". A ruleset requires a check by its name, so the names are pinned, and no other ci.yml job has one.
// - Each runs on ubuntu-latest with timeout-minutes 5, on every run of the workflow (no if, no needs), with nothing marked
//   continue-on-error, so a cancelled or failed suite fails its job and can't be read as a pass.
// - Each checks out with a full-SHA-pinned actions/checkout and persist-credentials: false, asks for no permissions of its own (the
//   workflow's contents: read applies) and uses no secret.
// - Every scripts/tests/*.test.sh and .github/hooks/tests/*.test.sh runs in exactly one step of exactly one of them, and the two
//   slow suites run only in their own jobs.
//
// Ported from .github/scripts/tests/test_ci_hook_tests_layout.py (#117); docs/migration/pytest-map-workflows.tsv maps each case.
public partial class CiHookTestsLayoutTests
{
	static readonly (string Id, string Name)[] ShellTestJobs =
	[
		("hook-tests", "Hook tests"),
		("cleanup-tests", "Cleanup script tests"),
		("watch-pr-tests", "PR watcher script tests"),
	];

	public static TheoryData<string, string> Jobs
	{
		get
		{
			var data = new TheoryData<string, string>();
			foreach (var (id, name) in ShellTestJobs)
				data.Add(id, name);
			return data;
		}
	}

	public static TheoryData<string> JobIds => [.. ShellTestJobs.Select(job => job.Id)];

	public static TheoryData<string, string> OwnJob => new()
	{
		{ "scripts/tests/cleanup.test.sh", "cleanup-tests" },
		{ "scripts/tests/watch-pr.test.sh", "watch-pr-tests" },
	};

	const int TimeoutMinutes = 5;

	[GeneratedRegex(@"\Aactions/checkout@[0-9a-f]{40}\z")]
	private static partial Regex PinnedCheckout();

	static JsonObject Ci() => WorkflowFiles.Json("ci.yml");

	static JsonObject AllJobs() => Ci()["jobs"]!.AsObject();

	static JsonObject Job(string jobId)
	{
		var all = AllJobs();
		Assert.True(all.ContainsKey(jobId), $"ci.yml has no {jobId} job: {string.Join(", ", all.Select(pair => pair.Key))}");
		return all[jobId]!.AsObject();
	}

	// timeout-minutes is the number 5, as a YAML reader types it: "5" or !!str 5 is a string, which the runner rejects.
	static bool HasTheTimeout(JsonObject job) => JsonNode.DeepEquals(job["timeout-minutes"], JsonValue.Create(TimeoutMinutes));

	// persist-credentials is the boolean false: "false" or !!str false is a string, which the action reads as true.
	static bool KeepsNoCredentials(JsonNode checkout) => JsonNode.DeepEquals(checkout["with"]?["persist-credentials"], JsonValue.Create(false));

	static IEnumerable<JsonNode> StepsOf(JsonNode job) => (job["steps"] as JsonArray ?? []).OfType<JsonNode>();

	static List<string> Suites() =>
		[.. ((string[])["scripts/tests", ".github/hooks/tests"])
			.SelectMany(folder => Directory.EnumerateFiles(Repo.Path(folder), "*.test.sh").Select(path => $"{folder}/{Path.GetFileName(path)}"))
			.Order(StringComparer.Ordinal)];

	// (job id, step name) of each step whose run is `bash <suite>`.
	static List<(string Job, string Step)> RunsOf(string suite) =>
		[.. AllJobs().SelectMany(pair => StepsOf(pair.Value!)
			.Where(step => WorkflowFiles.Text(step["run"]).Trim() == $"bash {suite}")
			.Select(step => (pair.Key, WorkflowFiles.Text(step["name"]))))];

	[Theory]
	[MemberData(nameof(Jobs))]
	public void ShellTestJob_Name_IsItsStableOneAndNoOtherJobsName(string jobId, string name)
	{
		Assert.Equal(name, WorkflowFiles.Text(Job(jobId)["name"]));

		var others = AllJobs().Where(pair => pair.Key != jobId && WorkflowFiles.Text(pair.Value?["name"]) == name).Select(pair => pair.Key).ToList();
		Assert.True(others.Count == 0, $"'{name}' also names {string.Join(", ", others)}");
	}

	[Theory]
	[MemberData(nameof(JobIds))]
	public void ShellTestJob_RunsOnEveryRun_WithTheTimeout(string jobId)
	{
		var body = Job(jobId);

		Assert.True(JsonNode.DeepEquals(body["runs-on"], JsonValue.Create("ubuntu-latest")), body["runs-on"]?.ToJsonString());
		Assert.True(HasTheTimeout(body), body["timeout-minutes"]?.ToJsonString());
		Assert.False(body.ContainsKey("if"), $"{jobId} is conditional: {body["if"]?.ToJsonString()}");
		Assert.False(body.ContainsKey("needs"), $"{jobId} waits on {body["needs"]?.ToJsonString()}, which can skip it");
		Assert.False(WorkflowFiles.Truthy(body["continue-on-error"]), $"{jobId} can fail and still pass");
		foreach (var step in body["steps"]!.AsArray().OfType<JsonNode>())
		{
			Assert.False(WorkflowFiles.Truthy(step["continue-on-error"]), $"{jobId}: '{WorkflowFiles.Text(step["name"])}' can fail and still pass");
			Assert.False(step.AsObject().ContainsKey("if"), $"{jobId}: '{WorkflowFiles.Text(step["name"])}' is conditional: {step["if"]?.ToJsonString()}");
		}
	}

	// The timeout and checkout checks read a value as a YAML reader types it, so a string that looks like the value doesn't pass.
	[Theory]
	[InlineData("timeout-minutes: 5", true)]
	[InlineData("timeout-minutes: !!str 5", false)]
	[InlineData("timeout-minutes: \"5\"", false)]
	[InlineData("timeout-minutes: 10", false)]
	public void ShellTestJob_TimeoutCheck_TakesOnlyTheNumber(string yaml, bool passes) =>
		Assert.Equal(passes, HasTheTimeout(WorkflowFiles.ToJson(WorkflowFiles.Parse(yaml))!.AsObject()));

	[Theory]
	[InlineData("with: {persist-credentials: false}", true)]
	[InlineData("with: {persist-credentials: !!str false}", false)]
	[InlineData("with: {persist-credentials: 'false'}", false)]
	[InlineData("with: {}", false)]
	public void ShellTestJob_CredentialsCheck_TakesOnlyTheBoolean(string yaml, bool passes) =>
		Assert.Equal(passes, KeepsNoCredentials(WorkflowFiles.ToJson(WorkflowFiles.Parse(yaml))!.AsObject()));

	[Theory]
	[MemberData(nameof(JobIds))]
	public void ShellTestJob_Checkout_IsPinnedWithoutCredentialsAndTheJobAsksForNothing(string jobId)
	{
		var body = Job(jobId);

		Assert.False(body.ContainsKey("permissions"), $"{jobId} asks for permissions: {body["permissions"]?.ToJsonString()}");
		Assert.True(JsonNode.DeepEquals(Ci()["permissions"], new JsonObject { ["contents"] = "read" }), Ci()["permissions"]?.ToJsonString());
		var steps = body["steps"]!.AsArray();
		var checkouts = steps.OfType<JsonNode>().Where(step => WorkflowFiles.Text(step["uses"]).StartsWith("actions/checkout@", StringComparison.Ordinal)).ToList();
		var checkout = Assert.Single(checkouts);
		Assert.Matches(PinnedCheckout(), WorkflowFiles.Text(checkout["uses"]));
		Assert.True(KeepsNoCredentials(checkout), checkout["with"]?.ToJsonString());
		Assert.True(ReferenceEquals(steps[0], checkout), $"{jobId}: checkout isn't the first step");
		Assert.DoesNotContain("secrets.", body.ToJsonString(), StringComparison.Ordinal);
	}

	[Fact]
	public void ShellSuites_EachOne_RunsInExactlyOneOfTheJobs()
	{
		var suites = Suites();
		Assert.True(suites.Count > 0, "no suites found");

		foreach (var suite in suites)
		{
			var found = RunsOf(suite);
			Assert.True(found.Count == 1, $"{suite} should run in exactly one step: {string.Join(", ", found)}");
			Assert.True(ShellTestJobs.Any(job => job.Id == found[0].Job), $"{suite} runs in {found[0].Job}, not one of the three jobs");
		}
	}

	[Theory]
	[MemberData(nameof(OwnJob))]
	public void SlowSuite_RunsOnlyInItsOwnJob(string suite, string jobId)
	{
		Assert.Equal([jobId], RunsOf(suite).Select(found => found.Job));

		var runs = StepsOf(Job(jobId)).Where(step => step.AsObject().ContainsKey("run")).Select(step => WorkflowFiles.Text(step["run"])).ToList();
		Assert.True(runs.SequenceEqual([$"bash {suite}"]), $"{jobId} should run only {suite}: {string.Join(" | ", runs)}");
	}
}
