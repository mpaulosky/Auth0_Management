using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// #83: PR Auto-Merge keeps RELEASE_PR_PAT out of the job that handles pull_request_target.
//
// A pull_request_target run handles any PR's event, a fork's included, and reads what its author controls: the title, body, labels
// and branch name. judge-pr-event takes those runs. It names no environment, holds no secret but GITHUB_TOKEN, and leaves every call
// the PAT makes (the merge, update-branch, `@dependabot rebase` and adding review:claude) to
// merge-when-ready's next run. merge-when-ready runs in release on every other event: a push to main, a workflow_run, the schedule and
// a dispatch from main. auto_merge_enabled, synchronize and edited run disarm-auto-merge alone, which only turns a person's auto-merge off (#175). All three
// run one script, the step's `script:` anchored in merge-when-ready and aliased in the other two, so the
// three run the same code; the script tells the event apart (pr-automerge.test.mjs covers how). The split keeps the PAT out of
// pull_request_target runs only: merge-when-ready still reads the PR's author-controlled data through the API while it holds the PAT,
// which is accepted because it checks nothing out, its expressions read only the event's name and ref, and each merge is pinned to
// the head SHA it judged (pr-automerge.yml's jobs: comment).
public partial class PrAutomergeJobsTests
{
	const string Workflow = "pr-automerge.yml";
	const string Judge = "judge-pr-event";
	const string Merge = "merge-when-ready";
	const string Disarm = "disarm-auto-merge";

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
	public void TheJobs_AreTheOneThatJudgesAPrEvent_ThePatsOne_AndTheOneThatDisarms() =>
		Assert.Equal([Merge, Judge, Disarm], Jobs.Select(pair => pair.Key));

	// #223 round 5 (River's advisory at 1614ae8): merge-when-ready holds RELEASE_PR_PAT, so a hung run mustn't hold it for
	// GitHub's default 360 minutes. 83 recent runs of it took 4 to 16 seconds; a sweep waits up to 20 seconds on each PR whose
	// merge state is UNKNOWN, so 15 minutes leaves room for dozens of them. A number, as a YAML reader types it: the runner
	// rejects a string.
	[Fact]
	public void MergeWhenReady_TimesOutAfter15Minutes() =>
		Assert.True(JsonNode.DeepEquals(Job(Merge)["timeout-minutes"], JsonValue.Create(15)), Job(Merge)["timeout-minutes"]?.ToJsonString() ?? "no timeout-minutes");

	[Fact]
	public void JudgePrEvent_RunsOnPullRequestTargetOnly_ForEveryTypeButAutoMergeEnabledSynchronizeEditedAndALabelOtherThanReviewClaude() =>
		Assert.Equal(
			"github.event_name == 'pull_request_target' && github.event.action != 'auto_merge_enabled' && " +
			"github.event.action != 'synchronize' && github.event.action != 'edited' && " +
			"(github.event.action != 'labeled' || github.event.label.name == 'review:claude')",
			Condition(Judge));

	// #175: GitHub refuses disablePullRequestAutoMerge to a GITHUB_TOKEN without contents: write, which judge-pr-event
	// doesn't hold, so auto_merge_enabled runs disarm-auto-merge alone, and only on a same-repo PR. So does synchronize:
	// native auto-merge stays armed across a push and would merge the new head once its required checks pass. So does edited
	// (#223, Copilot's thread z2X3): a body edit can withdraw the final approval of a PR already armed.
	[Fact]
	public void DisarmAutoMerge_RunsOnASameRepoPrsAutoMergeEnabledSynchronizeAndEditedOnly() =>
		Assert.Equal(
			"github.event_name == 'pull_request_target' && " +
			"(github.event.action == 'auto_merge_enabled' || github.event.action == 'synchronize' || " +
			"github.event.action == 'edited') && " +
			"github.event.pull_request.head.repo.full_name == github.repository",
			Condition(Disarm));

	// Exactly the turn-off's two write scopes, the PR query's two reads, and issues: read for the review loop's label events
	// (the exhausted-loop hold over Copilot's review, #223); judge-pr-event keeps contents: read.
	[Fact]
	public void DisarmAutoMerge_HoldsTheTurnOffsScopes_AndJudgePrEventKeepsContentsRead()
	{
		var disarm = new JsonObject
		{
			["contents"] = "write",
			["pull-requests"] = "write",
			["issues"] = "read",
			["checks"] = "read",
			["statuses"] = "read",
		};
		Assert.True(JsonNode.DeepEquals(Job(Disarm)["permissions"], disarm), Job(Disarm)["permissions"]?.ToJsonString());
		Assert.Equal("read", Text(Job(Judge)["permissions"]?["contents"]));
	}

	// A write-scoped pull_request_target job: no environment, no secret but GITHUB_TOKEN, no env:, and one step, main's
	// script through the alias, so it checks nothing out and runs no PR code.
	[Fact]
	public void DisarmAutoMerge_NamesNoEnvironment_HoldsNoPat_AndRunsOnlyTheScript()
	{
		var job = Job(Disarm);
		var step = OneStep(Disarm);

		Assert.False(job.ContainsKey("environment"), $"{Disarm} names an environment: {job["environment"]?.ToJsonString()}");
		Assert.Equal(["GITHUB_TOKEN"], SecretsIn(job));
		Assert.DoesNotMatch(OtherSecretsRead(), job.ToJsonString());
		Assert.False(step.ContainsKey("env"), $"{Disarm}'s step sets env: {step["env"]?.ToJsonString()}");
		Assert.False(step.ContainsKey("run"), $"{Disarm}'s step runs a shell");
		Assert.Equal(Text(OneStep(Merge)["uses"]), Text(step["uses"]));
		Assert.Equal(["github-token", "script"], step["with"]!.AsObject().Select(pair => pair.Key).Order(StringComparer.Ordinal));
		Assert.Equal("${{ secrets.GITHUB_TOKEN }}", Text(step["with"]?["github-token"]));
		Assert.Equal(Text(OneStep(Merge)["with"]?["script"]), Text(step["with"]?["script"]));
	}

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

	// The same text twice could drift apart in a later edit; an alias can't. judge-pr-event and disarm-auto-merge both
	// alias it.
	[Fact]
	public void JudgePrEvent_RunsTheScriptThroughAnAlias()
	{
		var lines = File.ReadAllLines(Repo.Path(".github", "workflows", Workflow));

		var anchors = lines.Select(line => AnchoredScript().Match(line)).Where(match => match.Success).ToList();
		var anchor = Assert.Single(anchors).Groups["name"].Value;
		Assert.Equal(2, lines.Count(line => line.Trim() == $"script: *{anchor}"));
	}

	[GeneratedRegex(@"^\s*script: &(?<name>[\w-]+) \|\s*$")]
	private static partial Regex AnchoredScript();
}
