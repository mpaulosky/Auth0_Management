using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// Dependabot Auto-Merge arms auto-merge only on patch and minor updates; a major update waits for a person.
//
// dependabot/fetch-metadata reads the PR's update-type, the highest semver change across every dependency in it, so one major update
// in a grouped PR holds the whole PR. Arming is allowed by name (patch, minor), so an empty or unknown update-type holds the PR too.
// Aspire's major updates are no longer ignored in .github/dependabot.yml: Aspire 17 is in (ADR 0015), so a future Aspire major reaches
// a PR and waits for a person like any other.
//
// Ported from .github/scripts/tests/test_dependabot_auto_merge_workflow.py (#117); docs/migration/pytest-map-workflows.tsv maps each case.
public partial class DependabotAutoMergeWorkflowTests
{
	const string Workflow = "dependabot-auto-merge.yml";

	static readonly HashSet<string> ArmedUpdateTypes = new(StringComparer.Ordinal) { "version-update:semver-patch", "version-update:semver-minor" };

	[GeneratedRegex(@"\s*(- )?uses: dependabot/fetch-metadata@[0-9a-f]{40} # v\d+\.\d+\.\d+")]
	private static partial Regex PinnedWithVersion();

	static JsonObject Job()
	{
		var jobs = WorkflowFiles.Json(Workflow)["jobs"]!.AsObject();
		Assert.True(jobs.Select(pair => pair.Key).SequenceEqual(["enable-auto-merge"]), $"expected one job, enable-auto-merge: {string.Join(", ", jobs.Select(pair => pair.Key))}");
		return jobs["enable-auto-merge"]!.AsObject();
	}

	static JsonArray Steps() => Job()["steps"]!.AsArray();

	static List<JsonNode> StepsUsing(JsonArray steps, string prefix) =>
		[.. steps.OfType<JsonNode>().Where(step => WorkflowFiles.Text(step["uses"]).StartsWith(prefix, StringComparison.Ordinal))];

	static JsonNode MetadataStep(JsonArray steps)
	{
		var found = StepsUsing(steps, "dependabot/fetch-metadata@");
		Assert.True(found.Count == 1, $"expected one dependabot/fetch-metadata step: {found.Count}");
		Assert.True(WorkflowFiles.Truthy(found[0]["id"]), "the fetch-metadata step needs an id, so a later step can read its update-type");
		return found[0];
	}

	static JsonNode ArmingStep(JsonArray steps)
	{
		var found = StepsUsing(steps, "actions/github-script@");
		Assert.True(found.Count == 1, $"expected one github-script step, the one that arms auto-merge: {found.Count}");
		return found[0];
	}

	static string Collapsed(string text) => string.Join(' ', text.Split((char[])[' ', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries));

	[Fact]
	public void Permissions_AreSetOnTheJobOnly()
	{
		var workflow = WorkflowFiles.Json(Workflow);

		Assert.True(JsonNode.DeepEquals(workflow["permissions"], new JsonObject()), "the workflow grants nothing; the job asks for what it needs");
		Assert.True(JsonNode.DeepEquals(Job()["permissions"], new JsonObject { ["contents"] = "write", ["pull-requests"] = "write" }),
			Job()["permissions"]?.ToJsonString());
	}

	[Fact]
	public void Job_If_RunsOnlyOnDependabotsReadyPrsToMain()
	{
		Assert.True(Job()["if"] is JsonValue, "the job has no if");
		var condition = Collapsed(WorkflowFiles.Text(Job()["if"]));

		foreach (var part in (string[])["github.event_name == 'pull_request_target'", "github.event.pull_request.user.login == 'dependabot[bot]'",
			"github.event.pull_request.base.ref == 'main'", "github.event.pull_request.draft == false"])
			Assert.True(condition.Contains(part, StringComparison.Ordinal), $"'{part}' is missing from the job's if: {condition}");
	}

	[Fact]
	public void FetchMetadata_Uses_IsPinnedToAFullShaWithItsExactVersion()
	{
		var lines = File.ReadAllText(Repo.Path(".github", "workflows", Workflow)).Split('\n').Select(line => line.TrimEnd('\r'))
			.Where(line => line.Contains("dependabot/fetch-metadata@", StringComparison.Ordinal)).ToList();

		var line = Assert.Single(lines);
		Assert.True(PinnedWithVersion().Match(line) is { Success: true } match && match.Length == line.Length, line);
	}

	[Fact]
	public void MetadataStep_RunsBeforeTheArmingStep()
	{
		var steps = Steps();

		Assert.True(steps.IndexOf(MetadataStep(steps)) < steps.IndexOf(ArmingStep(steps)));
	}

	[Fact]
	public void ArmingStep_If_ArmsOnlyForPatchAndMinorUpdates()
	{
		var steps = Steps();
		var condition = ArmingStep(steps)["if"];
		Assert.True(condition is JsonValue value && value.GetValueKind() == System.Text.Json.JsonValueKind.String,
			"the arming step must be conditional on the update type");
		var output = $@"steps\.{Regex.Escape(WorkflowFiles.Text(MetadataStep(steps)["id"]))}\.outputs\.update-type";
		var comparison = $"{output} == '([a-z:-]+)'";
		var expression = Collapsed(WorkflowFiles.Text(condition));

		Assert.True(Regex.IsMatch(expression, $@"\A{comparison}( \|\| {comparison})*\z"), $"expected only update-type comparisons: {expression}");
		Assert.Equal(ArmedUpdateTypes, Regex.Matches(expression, comparison).Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal));
	}

	[Fact]
	public void ArmingStep_AMajorUpdate_IsNeverArmed()
	{
		Assert.DoesNotContain("version-update:semver-major", ArmedUpdateTypes);
		Assert.DoesNotContain("semver-major", WorkflowFiles.Text(ArmingStep(Steps())["if"]), StringComparison.Ordinal);
	}

	[Fact]
	public void DependabotConfig_AspireMajorUpdates_AreNotIgnored()
	{
		// ADR 0015 (docs/adr/0015-aspire-17-moves-before-the-net-11-retarget.md) moved Aspire to 17 ahead of the net11 retarget, so the
		// ignore that held its majors back is gone. An ignore with no update-types holds every version, majors included.
		var config = WorkflowFiles.ToJson(WorkflowFiles.Parse(File.ReadAllText(Repo.Path(".github", "dependabot.yml"))))!;
		var nuget = config["updates"]!.AsArray().Where(block => WorkflowFiles.Text(block?["package-ecosystem"]) == "nuget").ToList();
		var block = Assert.Single(nuget);

		var holding = (block!["ignore"] as JsonArray ?? []).OfType<JsonNode>()
			.Where(entry => WorkflowFiles.Text(entry["dependency-name"]).StartsWith("aspire", StringComparison.OrdinalIgnoreCase)
				&& (!entry.AsObject().ContainsKey("update-types")
					|| entry["update-types"]!.AsArray().Any(type => WorkflowFiles.Text(type) == "version-update:semver-major")))
			.ToList();

		Assert.True(holding.Count == 0, $"Aspire major updates are still ignored: {string.Join(", ", holding.Select(entry => entry.ToJsonString()))}");
	}
}
