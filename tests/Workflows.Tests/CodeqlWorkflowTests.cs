using System.Text.Json.Nodes;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// CodeQL analyzes every pull request, docs-only ones included.
//
// main-rules' code_scanning rule needs CodeQL's results for a PR's head before the PR can merge. A path filter on the pull_request
// trigger leaves a docs-only PR (such as release.yml's blog PR) with no CodeQL run, so no results, and the PR stays BLOCKED with every
// required check green. Both languages use build-mode none, so a run on a docs PR is cheap.
//
// Ported from .github/scripts/tests/test_codeql_workflow.py (#117); docs/migration/pytest-map-workflows.tsv maps each case.
public class CodeqlWorkflowTests
{
	// The pull_request trigger's settings, {} when it has none. A YAML 1.1 reader takes an unquoted `on` key for true, so that counts too.
	static JsonObject PullRequestTrigger()
	{
		var workflow = WorkflowFiles.Json("codeql-analysis.yml");
		var on = workflow["on"] ?? workflow["true"] ?? workflow["True"];
		Assert.True(on is JsonObject triggers && triggers.ContainsKey("pull_request"), "CodeQL must run on pull_request");
		return on["pull_request"] as JsonObject ?? [];
	}

	[Fact]
	public void PullRequestTrigger_PathFilter_IsAbsentSoEveryPrIsAnalyzed()
	{
		var trigger = PullRequestTrigger();

		Assert.False(trigger.ContainsKey("paths") || trigger.ContainsKey("paths-ignore"), $"a path filter skips docs-only PRs: {trigger.ToJsonString()}");
	}

	[Fact]
	public void PullRequestTrigger_Branches_AreAny()
	{
		var trigger = PullRequestTrigger();
		var branches = trigger["branches"];

		Assert.True(branches is null || JsonNode.DeepEquals(branches, new JsonArray("**")), branches?.ToJsonString());
		Assert.False(trigger.ContainsKey("branches-ignore"));
	}

	[Fact]
	public void PullRequestTrigger_Types_CoverEveryKindOfUpdate()
	{
		// The default types (opened, synchronize, reopened) give every new head an analysis.
		var types = PullRequestTrigger()["types"];

		Assert.True(types is null || ((string[])["opened", "synchronize", "reopened"]).All(kind =>
			types.AsArray().Any(type => type?.GetValueKind() == System.Text.Json.JsonValueKind.String && type.GetValue<string>() == kind)),
			types?.ToJsonString());
	}
}
