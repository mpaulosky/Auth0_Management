using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// #83: PR Auto-Merge keeps RELEASE_PR_PAT out of the job that handles pull_request_target.
//
// A pull_request_target run handles any PR's event, a fork's included, and reads what its author controls: the title, body, labels
// and branch name. judge-pr-event takes those runs. It names no environment, holds no secret but GITHUB_TOKEN, and leaves every call
// the PAT makes (the merge, update-branch, `@dependabot rebase`, adding review:claude and the ask for Copilot's review) to
// merge-when-ready's next run. merge-when-ready runs in release on every other event: a push to main, a workflow_run, the schedule and
// a dispatch from main. Both run one script, the step's `script:` anchored in merge-when-ready and aliased in judge-pr-event, so the
// two judge a PR the same way; the script tells the event apart (pr-automerge.test.mjs covers how). The split keeps the PAT out of
// pull_request_target runs only: merge-when-ready still reads the PR's author-controlled data through the API while it holds the PAT,
// which is accepted because it checks nothing out, its expressions read only the event's name and ref, and each merge is pinned to
// the head SHA it judged (pr-automerge.yml's jobs: comment).
public partial class PrAutomergeJobsTests
{
	const string Workflow = "pr-automerge.yml";
	const string Judge = "judge-pr-event";
	const string Merge = "merge-when-ready";

	static JsonObject Jobs => WorkflowFiles.Json(Workflow)["jobs"]!.AsObject();

	static JsonObject Job(string id) => Jobs[id] as JsonObject ?? throw new InvalidDataException($"{Workflow} has no {id} job");

	static string Text(JsonNode? node) => node?.GetValueKind() == System.Text.Json.JsonValueKind.String ? node.GetValue<string>() : "";

	// The job's if:, its whitespace folded to single spaces and its ${{ }} taken off.
	static string Condition(string id)
	{
		var text = Whitespace().Replace(Text(Job(id)["if"]), " ").Trim();
		return text.StartsWith("${{", StringComparison.Ordinal) && text.EndsWith("}}", StringComparison.Ordinal) ? text[3..^2].Trim() : text;
	}

	static JsonObject OneStep(string id)
	{
		var steps = Job(id)["steps"] as JsonArray ?? [];
		Assert.True(steps.Count == 1, $"{id} has {steps.Count} steps, not one");
		return steps[0]!.AsObject();
	}

	[GeneratedRegex(@"\s+")]
	private static partial Regex Whitespace();

	// Every secrets.NAME a node names, in any case, as GitHub reads the context.
	[GeneratedRegex(@"\bsecrets\.(?<name>[A-Za-z_][A-Za-z0-9_]*)", RegexOptions.IgnoreCase)]
	private static partial Regex Secret();

	// The secrets context read any other way: secrets['NAME'], toJSON(secrets) or a bare secrets.
	[GeneratedRegex(@"\bsecrets\b(?!\.[A-Za-z_])", RegexOptions.IgnoreCase)]
	private static partial Regex OtherSecretsRead();

	static List<string> SecretsIn(JsonNode node) =>
		[.. Secret().Matches(node.ToJsonString()).Select(match => match.Groups["name"].Value.ToUpperInvariant()).Distinct().Order(StringComparer.Ordinal)];

	[Fact]
	public void TheJobs_AreTheOneThatJudgesAPrEvent_AndThePatsOne() =>
		Assert.Equal([Merge, Judge], Jobs.Select(pair => pair.Key));

	[Fact]
	public void JudgePrEvent_RunsOnPullRequestTargetOnly_ForEveryTypeButALabelOtherThanReviewClaude() =>
		Assert.Equal(
			"github.event_name == 'pull_request_target' && (github.event.action != 'labeled' || github.event.label.name == 'review:claude')",
			Condition(Judge));

	[Fact]
	public void MergeWhenReady_RunsOnEveryOtherEvent_AndADispatchOnlyFromMain() =>
		Assert.Equal(
			"github.event_name != 'pull_request_target' && (github.event_name != 'workflow_dispatch' || github.ref == 'refs/heads/main')",
			Condition(Merge));

	// The job a fork's PR can start: no environment, no secret but GITHUB_TOKEN, read any way.
	[Fact]
	public void JudgePrEvent_NamesNoEnvironment_AndReadsNoSecretButGitHubToken()
	{
		var job = Job(Judge);

		Assert.False(job.ContainsKey("environment"), $"{Judge} names an environment: {job["environment"]?.ToJsonString()}");
		Assert.Equal(["GITHUB_TOKEN"], SecretsIn(job));
		Assert.DoesNotMatch(OtherSecretsRead(), job.ToJsonString());
	}

	[Fact]
	public void MergeWhenReady_HoldsThePat_InRelease()
	{
		var job = Job(Merge);

		Assert.Equal("release", Text(job["environment"]));
		Assert.Equal(["GITHUB_TOKEN", "RELEASE_PR_PAT"], SecretsIn(job));
	}

	// One script judges a PR on every event. judge-pr-event's step sets no env:, so the script has no PAT_TOKEN there, and its
	// github-token is GITHUB_TOKEN, as merge-when-ready's is.
	[Fact]
	public void BothJobs_RunOneScript_WithGitHubTokenAsTheirClient()
	{
		var judge = OneStep(Judge);
		var merge = OneStep(Merge);
		var script = Text(merge["with"]?["script"]);

		Assert.Equal(Text(merge["uses"]), Text(judge["uses"]));
		Assert.StartsWith("actions/github-script@", Text(judge["uses"]), StringComparison.Ordinal);
		Assert.Contains("mergeIfReady", script, StringComparison.Ordinal);
		Assert.Equal(script, Text(judge["with"]?["script"]));
		Assert.Equal("${{ secrets.GITHUB_TOKEN }}", Text(judge["with"]?["github-token"]));
		Assert.Equal("${{ secrets.GITHUB_TOKEN }}", Text(merge["with"]?["github-token"]));
		Assert.Equal(["github-token", "script"], judge["with"]!.AsObject().Select(pair => pair.Key).Order(StringComparer.Ordinal));
		Assert.False(judge.ContainsKey("env"), $"{Judge}'s step sets env: {judge["env"]?.ToJsonString()}");
		Assert.Equal("${{ secrets.RELEASE_PR_PAT || secrets.GITHUB_TOKEN }}", Text(merge["env"]?["PAT_TOKEN"]));
	}

	// The same text twice could drift apart in a later edit; an alias can't.
	[Fact]
	public void JudgePrEvent_RunsTheScriptThroughAnAlias()
	{
		var lines = File.ReadAllLines(Repo.Path(".github", "workflows", Workflow));

		var anchors = lines.Select(line => AnchoredScript().Match(line)).Where(match => match.Success).ToList();
		var anchor = Assert.Single(anchors).Groups["name"].Value;
		Assert.Single(lines, line => line.Trim() == $"script: *{anchor}");
	}

	[GeneratedRegex(@"^\s*script: &(?<name>[\w-]+) \|\s*$")]
	private static partial Regex AnchoredScript();
}
