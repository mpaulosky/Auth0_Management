using System.Text.RegularExpressions;

using YamlDotNet.RepresentationModel;

namespace Baseline.Tests;

// The structure of .github/workflows/security-audit.yml (issue #9): a weekly and on-demand run that only reads the repository's security settings,
// on least-privilege tokens, with every action pinned and no secret value able to reach the log.
public partial class SecurityAuditWorkflowTests
{
	const string WorkflowFile = "security-audit.yml";
	const string AuditToken = "${{ secrets.SECURITY_AUDIT_TOKEN }}";

	[GeneratedRegex(@"\A[A-Za-z0-9_.-]+/[A-Za-z0-9_./-]+@[0-9a-f]{40}\z")]
	private static partial Regex PinnedUses();

	[GeneratedRegex(@"\A(?<minute>\d{1,2}) (?<hour>\d{1,2}) \* \* (?<day>[0-6])\z")]
	private static partial Regex WeeklyCron();

	static YamlMappingNode Root()
	{
		var yaml = new YamlStream();
		yaml.Load(new StringReader(Repo.Workflow(WorkflowFile)));
		return (YamlMappingNode)yaml.Documents[0].RootNode;
	}

	static YamlNode? Child(YamlNode node, string key) =>
			node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

	static string Text(YamlNode node, string key) => Child(node, key) is YamlScalarNode scalar ? scalar.Value ?? "" : "";

	static Dictionary<string, string> Map(YamlNode? node) =>
			node is YamlMappingNode map ? map.Children.ToDictionary(pair => ((YamlScalarNode)pair.Key).Value!, pair => (pair.Value as YamlScalarNode)?.Value ?? "") : [];

	static YamlMappingNode Job()
	{
		var jobs = (YamlMappingNode)Child(Root(), "jobs")!;
		var (name, job) = Assert.Single(jobs.Children);
		Assert.Equal("audit", ((YamlScalarNode)name).Value);
		return (YamlMappingNode)job;
	}

	static List<YamlMappingNode> Steps() => [.. ((YamlSequenceNode)Child(Job(), "steps")!).Children.Cast<YamlMappingNode>()];

	static YamlMappingNode Step(string name) => Assert.Single(Steps(), step => Text(step, "name") == name);

	[Fact]
	public void Triggers_AreAWeeklyScheduleAndWorkflowDispatchOnly()
	{
		// YAML 1.1 reads a bare on as true, so the workflow quotes it.
		var on = Assert.IsType<YamlMappingNode>(Child(Root(), "on"));

		Assert.Equal(["schedule", "workflow_dispatch"], on.Children.Keys.Select(key => ((YamlScalarNode)key).Value!).Order(StringComparer.Ordinal));
		var schedule = Assert.Single(((YamlSequenceNode)Child(on, "schedule")!).Children);
		Assert.Matches(WeeklyCron(), Text(schedule, "cron"));
	}

	[Fact]
	public void Permissions_NoneAtTheTop_ReadContentsAndWriteIssuesOnTheJob()
	{
		var top = Assert.IsType<YamlMappingNode>(Child(Root(), "permissions"));

		Assert.Empty(top.Children);
		Assert.Equal(new Dictionary<string, string> { ["contents"] = "read", ["issues"] = "write" }, Map(Child(Job(), "permissions")));
	}

	[Fact]
	public void Job_RunsInTheSecurityAuditEnvironment_WithATimeoutAndOneRunAtATime()
	{
		// The audit token is an environment secret, so only a run the environment's branch policy allows (main) gets it.
		Assert.Equal("security-audit", Text(Job(), "environment"));
		Assert.True(int.TryParse(Text(Job(), "timeout-minutes"), out var minutes) && minutes is > 0 and <= 30, "the job needs a timeout of 30 minutes or less");
		Assert.Equal("security-audit", Text(Child(Root(), "concurrency")!, "group"));
	}

	[Fact]
	public void EveryAction_IsPinnedToAFullShaWithItsVersion()
	{
		var uses = Steps().Where(step => Child(step, "uses") is not null).Select(step => Text(step, "uses")).ToList();

		Assert.NotEmpty(uses);
		Assert.All(uses, use => Assert.Matches(PinnedUses(), use));
		var lines = Repo.Workflow(WorkflowFile).Split('\n').Where(line => line.TrimStart().StartsWith("uses:", StringComparison.Ordinal) || line.TrimStart().StartsWith("- uses:", StringComparison.Ordinal));
		Assert.All(lines, line => Assert.Matches(@"@[0-9a-f]{40} # v\d+(\.\d+)*$", line.TrimEnd()));
	}

	[Fact]
	public void Checkout_KeepsNoCredentials()
	{
		var checkouts = Steps().Where(step => Text(step, "uses").StartsWith("actions/checkout@", StringComparison.Ordinal)).ToList();

		var checkout = Assert.Single(checkouts);
		Assert.Equal("false", Text(Child(checkout, "with")!, "persist-credentials"));
	}

	[Fact]
	public void RunSteps_InterpolateNoExpressionAndNeverReadAToken()
	{
		var runs = Steps().Select(step => Text(step, "run")).Where(run => run.Length > 0).ToList();

		Assert.NotEmpty(runs);
		// Values reach a script through env:, never ${{ }} in its text, and no step echoes, traces or dumps the token it is given.
		Assert.All(runs, run => Assert.DoesNotContain("${{", run));
		Assert.All(runs, run => Assert.DoesNotContain("GH_TOKEN", run));
		Assert.All(runs, run => Assert.DoesNotMatch(@"\bset -[a-z]*x|\bprintenv\b|^\s*env\s*$|\bxtrace\b", run));
	}

	[Fact]
	public void AuditToken_IsOnlyInTheAuditStepsEnv()
	{
		var text = Repo.Workflow(WorkflowFile);
		var withToken = Steps().Where(step => Map(Child(step, "env")).ContainsValue(AuditToken)).ToList();

		var audit = Assert.Single(withToken);
		Assert.Equal("Audit", Text(audit, "name"));
		Assert.Equal(AuditToken, Map(Child(audit, "env"))["GH_TOKEN"]);
		Assert.Single(Regex.Matches(text, Regex.Escape("secrets.SECURITY_AUDIT_TOKEN")));
		Assert.Null(Child(Job(), "env"));
	}

	[Fact]
	public void TrackStep_UsesTheJobToken_AndTheAuditStepDoesNot()
	{
		var track = Step("Open, update or close the tracking issue");

		Assert.Equal("${{ github.token }}", Map(Child(track, "env"))["GH_TOKEN"]);
		Assert.Contains("--track", Text(track, "run"));
		Assert.Contains("--audit", Text(Step("Audit"), "run"));
		Assert.DoesNotContain("github.token", string.Join("\n", Map(Child(Step("Audit"), "env")).Values));
	}

	[Fact]
	public void Workflow_HasNoPullRequestTargetOrWriteAllOrSecretsInherit()
	{
		var text = Repo.Workflow(WorkflowFile);

		Assert.DoesNotContain("pull_request_target", text);
		Assert.DoesNotContain("write-all", text);
		Assert.DoesNotContain("secrets: inherit", text);
	}
}
