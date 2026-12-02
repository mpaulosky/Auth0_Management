using Workflows.Tests.Support;

using YamlDotNet.RepresentationModel;

namespace Workflows.Tests;

// PR Auto-Merge reads a PR again when a workflow that can leave a check on it completes (its workflow_run list).
//
// GitHub sends no check_suite events for suites Actions creates, so a workflow that runs on a PR's pushes or labels and is missing
// from the list leaves a PR whose last check it was to wait for the scheduled sweep, often an hour or more. Every workflow in
// CheckedWorkflows that runs on pull_request for anything but closed must be named there. Add a new workflow that leaves a check on
// a PR to both.
//
// Ported from .github/scripts/tests/test_pr_automerge_triggers.py (#3); docs/migration/pytest-map-workflows.tsv maps each case.
public class PrAutomergeTriggersTests
{
	// The workflow files checked. The Squad workflows run on issues and labels, not on a PR's checks, so they aren't here.
	static readonly string[] CheckedWorkflows =
	[
		"backfill-blog-posts.yml", "ci.yml", "claude-review.yml", "code-metrics.yml", "codeql-analysis.yml", "copilot-review-sync.yml",
		"dependabot-auto-merge.yml", "lint-actions.yml", "lint-markdown.yml", "lint-yaml.yml", "pr-automerge.yml",
		"pr-review-submitted.yml", "pr-size.yml", "pr-title.yml", "release.yml",
	];

	// The named workflow files that exist, as { file name: root node }.
	static Dictionary<string, YamlNode?> Load(IEnumerable<string> names) =>
		names.Order(StringComparer.Ordinal).Where(name => File.Exists(Repo.Path(".github", "workflows", name)))
			.ToDictionary(name => name, WorkflowFiles.Load);

	static YamlNode? Child(YamlNode? node, string key) =>
		node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

	// A workflow's triggers as { event: its settings }. A YAML 1.1 reader takes an unquoted `on` key for true, so that key counts too.
	static Dictionary<string, YamlNode?> Triggers(YamlNode? workflow)
	{
		if (workflow is not YamlMappingNode)
			return [];
		var on = Child(workflow, "on") ?? Child(workflow, "true") ?? Child(workflow, "True");
		return on switch
		{
			YamlScalarNode scalar => new() { [scalar.Value ?? ""] = null },
			YamlSequenceNode list => list.Children.OfType<YamlScalarNode>().ToDictionary(item => item.Value ?? "", _ => (YamlNode?)null),
			YamlMappingNode map => map.Children.ToDictionary(pair => ((YamlScalarNode)pair.Key).Value ?? "", pair => (YamlNode?)pair.Value),
			_ => [],
		};
	}

	static bool LeavesACheckOnAnOpenPr(YamlNode? workflow)
	{
		var on = Triggers(workflow);
		if (!on.TryGetValue("pull_request", out var settings))
			return false;
		return Child(settings, "types") switch
		{
			YamlSequenceNode types => types.Children.Any(kind => kind is not YamlScalarNode { Value: "closed" }),
			YamlScalarNode { Value: var kind } => kind != "closed",
			_ => true,
		};
	}

	// GitHub names a workflow without `name:` by its path.
	static string DisplayName(string fileName, YamlNode? workflow) =>
		Child(workflow, "name") is YamlScalarNode { Value: { Length: > 0 } named } ? named : $".github/workflows/{fileName}";

	static HashSet<string> Listed(Dictionary<string, YamlNode?> workflows)
	{
		Assert.True(workflows.ContainsKey("pr-automerge.yml"), $"no pr-automerge.yml in {Repo.Workflows}");
		var run = Triggers(workflows["pr-automerge.yml"]).GetValueOrDefault("workflow_run");
		var list = Child(run, "workflows") as YamlSequenceNode;
		Assert.True(list is not null, "pr-automerge.yml has no workflow_run list of workflows");
		return [.. list.Children.OfType<YamlScalarNode>().Select(name => name.Value ?? "")];
	}

	[Fact]
	public void CheckedWorkflows_ThoseThatCheckAnOpenPr_WakePrAutomerge()
	{
		var workflows = Load(CheckedWorkflows);
		var listed = Listed(workflows);

		var missing = workflows.Where(pair => LeavesACheckOnAnOpenPr(pair.Value) && !listed.Contains(DisplayName(pair.Key, pair.Value)))
			.Select(pair => DisplayName(pair.Key, pair.Value)).Order(StringComparer.Ordinal).ToList();

		Assert.True(missing.Count == 0, $"these run on pull_request but PR Auto-Merge's workflow_run doesn't list them: {string.Join(", ", missing)}");
	}

	// The pull_request types GitHub starts a workflow on when its pull_request: lists none.
	static readonly string[] DefaultPullRequestTypes = ["opened", "synchronize", "reopened"];

	static List<string> Names(YamlNode? node) => node switch
	{
		YamlSequenceNode list => [.. list.Children.OfType<YamlScalarNode>().Select(item => item.Value ?? "")],
		YamlScalarNode scalar => [scalar.Value ?? ""],
		_ => [],
	};

	// Whether the workflow runs on a pull_request event of this type for a PR into main.
	static bool RunsOnPullRequestIntoMain(YamlNode? workflow, string type)
	{
		if (!Triggers(workflow).TryGetValue("pull_request", out var settings))
			return false;
		var types = Child(settings, "types") is { } listed ? Names(listed) : [.. DefaultPullRequestTypes];
		var branches = Child(settings, "branches") is { } named ? Names(named) : ["**"];
		return types.Contains(type) && branches.Any(branch => branch is "main" or "**");
	}

	// #83: the pull_request_target job holds no PAT, so it leaves each call the PAT makes to merge-when-ready's next run. For a PR event
	// to lead to the same merge, update or review request as before, each type it runs on must start a workflow on the workflow_run list
	// on the same PR, whose completion runs merge-when-ready for the PR's head. auto_merge_enabled alone starts none (#175): its run's
	// job, turning a person's auto-merge off on a head no Claude review covers, takes no PAT, and a PAT call it leaves waits for a sweep.
	static readonly string[] UnfollowedTypes = ["auto_merge_enabled"];

	[Fact]
	public void PullRequestTargetTypes_EachStartAWorkflowOnTheWorkflowRunList()
	{
		var workflows = Load(CheckedWorkflows);
		var listed = Listed(workflows);
		var target = Triggers(workflows["pr-automerge.yml"]).GetValueOrDefault("pull_request_target");
		var types = Names(Child(target, "types"));

		Assert.NotEmpty(types);
		var unfollowed = types.Where(type => !workflows.Any(pair => listed.Contains(DisplayName(pair.Key, pair.Value)) && RunsOnPullRequestIntoMain(pair.Value, type)));
		Assert.Equal(UnfollowedTypes, unfollowed);
	}

	[Theory]
	[InlineData("on: {pull_request: null}", "opened", true)]
	[InlineData("on: {pull_request: null}", "edited", false)]
	[InlineData("on: {pull_request: {types: [edited], branches: [main]}}", "edited", true)]
	[InlineData("on: {pull_request: {types: [edited], branches: ['**']}}", "edited", true)]
	[InlineData("on: {pull_request: {types: [edited], branches: [release]}}", "edited", false)]
	[InlineData("on: {pull_request_target: {types: [edited]}}", "edited", false)]
	public void RunsOnPullRequestIntoMain_ReadsTypesAndBranches(string yaml, string type, bool runs) =>
		Assert.Equal(runs, RunsOnPullRequestIntoMain(WorkflowFiles.Parse(yaml), type));

	[Fact]
	public void CheckedWorkflows_EachOne_Exists() =>
		Assert.Empty(CheckedWorkflows.Where(name => !File.Exists(Repo.Path(".github", "workflows", name))).Order(StringComparer.Ordinal));

	[Fact]
	public void WorkflowRunList_NamesOnlyWorkflowsTheRepoHas()
	{
		// A name with no workflow behind it never fires: it is a leftover of a workflow that was removed.
		var workflows = Load(Directory.EnumerateFiles(Repo.Workflows, "*.yml").Select(System.IO.Path.GetFileName).OfType<string>());
		var names = workflows.Select(pair => DisplayName(pair.Key, pair.Value)).ToHashSet();

		Assert.Empty(Listed(workflows).Except(names).Order(StringComparer.Ordinal));
	}

	[Fact]
	public void LeavesACheckOnAnOpenPr_AWorkflowOnlyOnClosedPrs_IsNotRequired()
	{
		Assert.False(LeavesACheckOnAnOpenPr(WorkflowFiles.Parse("on: {pull_request: {types: [closed]}}")));
		Assert.True(LeavesACheckOnAnOpenPr(WorkflowFiles.Parse("on: {pull_request: null}")));
		Assert.True(LeavesACheckOnAnOpenPr(WorkflowFiles.Parse("true: [pull_request]")));
		Assert.True(LeavesACheckOnAnOpenPr(WorkflowFiles.Parse("on: {pull_request: {types: [closed, labeled]}}")));
	}

	[Fact]
	public void AnEmptyOrUnnamedWorkflow_IsReadNotACrash()
	{
		Assert.False(LeavesACheckOnAnOpenPr(WorkflowFiles.Parse("")));
		Assert.False(LeavesACheckOnAnOpenPr(WorkflowFiles.Parse("just text")));
		Assert.Equal(".github/workflows/docs.yml", DisplayName("docs.yml", WorkflowFiles.Parse("on: pull_request")));
		Assert.Equal(".github/workflows/docs.yml", DisplayName("docs.yml", WorkflowFiles.Parse("")));
	}
}
