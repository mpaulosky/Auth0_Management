using System.Text.RegularExpressions;

using YamlDotNet.RepresentationModel;

namespace Baseline.Tests;

// Issue #52: each secret lives in a GitHub environment whose deployment branches limit which refs can read it, and every workflow job that
// names a secret runs in an environment that holds it. GITHUB_TOKEN is the one exception, since no environment can hold it. An environment is
// always named statically: one named through an expression could be steered to an environment that doesn't exist, and naming a missing
// environment creates it with no branch limit.
public partial class EnvironmentSecretsTests
{
	// The secrets each environment holds, as the owner set them up on origin (#52). The test keeps its own copy, so a job moved to the wrong
	// environment, or a secret read outside its environment, fails here before a run is refused or reads an empty value.
	static readonly Dictionary<string, HashSet<string>> Environments = new()
	{
		// COPILOT_ASSIGN_TOKEN is optional and not set on origin. ANTHROPIC_API_KEY isn't set anywhere: the blog posts still read it until
		// #52's PR B moves the summary to CLAUDE_CODE_OAUTH_TOKEN and removes it.
		["release"] = ["RELEASE_PR_PAT", "CLAUDE_CODE_OAUTH_TOKEN", "COPILOT_ASSIGN_TOKEN", "ANTHROPIC_API_KEY"],
		["review"] = ["CLAUDE_CODE_OAUTH_TOKEN"],
		["ci"] = ["TEST_ENV"],
		// The scheduled security audit's own environment (#9, PR #56).
		["security-audit"] = ["SECURITY_AUDIT_TOKEN"],
	};

	[GeneratedRegex(@"secrets\.(?<name>[A-Za-z_][A-Za-z0-9_]*)")]
	private static partial Regex SecretReference();

	[GeneratedRegex(@"\$\{\{(?<body>.*?)\}\}", RegexOptions.Singleline)]
	private static partial Regex Expression();

	// The secrets context read any way but secrets.NAME: secrets['NAME'], toJSON(secrets) or a bare secrets.
	[GeneratedRegex(@"\bsecrets\b(?!\.[A-Za-z_])")]
	private static partial Regex OtherSecretsRead();

	static IEnumerable<string> Workflows => Directory.GetFiles(Repo.Path(".github", "workflows"), "*.yml").Select(Path.GetFileName).Order()!;

	static YamlMappingNode Root(string workflow)
	{
		var yaml = new YamlStream();
		yaml.Load(new StringReader(Repo.Workflow(workflow)));
		return (YamlMappingNode)yaml.Documents[0].RootNode;
	}

	static YamlNode? Child(YamlNode? node, string key) =>
			node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

	// Every scalar under node, keys and values, so a reference anywhere (env, with, run, if, outputs) is seen.
	static IEnumerable<string> Scalars(YamlNode? node) => node switch
	{
		YamlScalarNode scalar => [scalar.Value ?? ""],
		YamlMappingNode map => map.Children.SelectMany(pair => Scalars(pair.Key).Concat(Scalars(pair.Value))),
		YamlSequenceNode list => list.Children.SelectMany(Scalars),
		_ => [],
	};

	static IEnumerable<(string Id, YamlMappingNode Body)> Jobs(string workflow) =>
			Child(Root(workflow), "jobs") is YamlMappingNode jobs
					? jobs.Children.Select(job => (((YamlScalarNode)job.Key).Value!, (YamlMappingNode)job.Value))
					: [];

	// The secrets a node names, GITHUB_TOKEN aside.
	static SortedSet<string> Secrets(YamlNode? node) =>
			[.. Scalars(node).SelectMany(value => SecretReference().Matches(value)).Select(match => match.Groups["name"].Value).Where(name => name != "GITHUB_TOKEN")];

	// The job's environment as written: `environment: name`, or `environment:` with a `name:` under it. Null when the job names none.
	static string? EnvironmentOf(YamlMappingNode job) => Child(job, "environment") switch
	{
		YamlScalarNode scalar => scalar.Value ?? "",
		YamlMappingNode map => Child(map, "name") is YamlScalarNode name ? name.Value ?? "" : "",
		null => null,
		_ => "",
	};

	[Fact]
	public void EverySecretAJobNames_IsHeldByTheJobsEnvironment()
	{
		var failures = new List<string>();
		foreach (var workflow in Workflows)
		{
			// Outside the jobs (the workflow's env, its on: block), no environment applies at all.
			var root = Root(workflow);
			var outside = Secrets(new YamlMappingNode(root.Children.Where(pair => ((YamlScalarNode)pair.Key).Value != "jobs")));
			failures.AddRange(outside.Select(secret => $"{workflow}: {secret} is read outside any job"));

			foreach (var (id, job) in Jobs(workflow))
			{
				var secrets = Secrets(job);
				if (secrets.Count == 0)
				{
					continue;
				}
				var environment = EnvironmentOf(job);
				if (environment is null || !Environments.TryGetValue(environment, out var held))
				{
					failures.Add($"{workflow} {id}: reads {string.Join(", ", secrets)} in environment '{environment ?? "(none)"}'");
					continue;
				}
				failures.AddRange(secrets.Where(secret => !held.Contains(secret)).Select(secret => $"{workflow} {id}: {environment} doesn't hold {secret}"));
			}
		}

		Assert.Empty(failures);
	}

	[Fact]
	public void EveryEnvironment_IsNamedStatically_AndIsOneOriginHas()
	{
		var failures = new List<string>();
		foreach (var workflow in Workflows)
		{
			foreach (var (id, job) in Jobs(workflow))
			{
				var environment = EnvironmentOf(job);
				if (environment is not null && (environment.Contains("${{", StringComparison.Ordinal) || !Environments.ContainsKey(environment)))
				{
					failures.Add($"{workflow} {id}: environment '{environment}'");
				}
			}
		}

		Assert.Empty(failures);
	}

	// A secret reached only through secrets.NAME is one the tests above can see. secrets['NAME'], toJSON(secrets) or a reusable workflow's
	// `secrets: inherit` would hand a job secrets no line names.
	[Fact]
	public void EverySecret_IsReadAsSecretsDotName()
	{
		var failures = new List<string>();
		foreach (var workflow in Workflows)
		{
			var expressions = Scalars(Root(workflow)).SelectMany(value => Expression().Matches(value)).Select(match => match.Groups["body"].Value);
			failures.AddRange(expressions.Where(body => OtherSecretsRead().IsMatch(body)).Select(body => $"{workflow}: ${{{{{body}}}}}"));
			failures.AddRange(Jobs(workflow).Where(job => Child(job.Body, "secrets") is not null).Select(job => $"{workflow} {job.Id}: passes secrets on"));
		}

		Assert.Empty(failures);
	}

	// The jobs that hold a secret, each in its environment. A job that stops reading its secret, or a new job that starts, shows up here too.
	static readonly (string Workflow, string Job, string Environment)[] Placements =
	[
		("release.yml", "release", "release"),
		("release.yml", "docs", "release"),
		("backfill-blog-posts.yml", "backfill", "release"),
		("pr-automerge.yml", "merge-when-ready", "release"),
		("code-metrics.yml", "publish", "release"),
		("squad-issue-assign.yml", "assign-work", "release"),
		("claude-review.yml", "review", "review"),
		("ci.yml", "test", "ci"),
	];

	public static TheoryData<string, string, string> Placed => [.. Placements];

	[Theory]
	[MemberData(nameof(Placed))]
	public void Job_RunsInItsEnvironment(string workflow, string job, string environment)
	{
		var body = Assert.Single(Jobs(workflow), each => each.Id == job).Body;

		Assert.Equal(environment, EnvironmentOf(body));
		Assert.NotEmpty(Secrets(body));
	}

	// The only jobs that name an environment are those above, so no job sits in one, and shows a deployment, without reading its secrets.
	[Fact]
	public void NoOtherJob_NamesAnEnvironment()
	{
		// PR #56 adds security-audit.yml, whose audit job runs in security-audit.
		var placed = Placements.Select(row => (row.Workflow, row.Job)).Append(("security-audit.yml", "audit")).ToHashSet();
		var others = Workflows.SelectMany(workflow => Jobs(workflow).Where(job => EnvironmentOf(job.Body) is not null).Select(job => (workflow, job.Id)));

		Assert.All(others, job => Assert.Contains(job, placed));
	}

	// code-metrics runs the third-party dotnet/samples action in build, which has no environment and no secret, and opens the metrics PR in
	// publish, which holds RELEASE_PR_PAT. So the action never shares a job with the PAT, and a run dispatched from a branch other than main
	// still reports its metrics: only publish, which runs from main alone, needs the main-only release environment.
	[Fact]
	public void CodeMetrics_Build_HoldsNoSecret_AndKeepsNoCredential()
	{
		var build = Assert.Single(Jobs("code-metrics.yml"), job => job.Id == "build").Body;
		var checkout = Assert.Single(Steps(build), step => Uses(step).StartsWith("actions/checkout@", StringComparison.Ordinal));

		Assert.Null(EnvironmentOf(build));
		Assert.Empty(Secrets(build));
		Assert.Equal("false", Text(Child(checkout, "with"), "persist-credentials"));
		Assert.Contains(Steps(build), step => Uses(step).StartsWith("dotnet/samples/", StringComparison.Ordinal));
	}

	[Fact]
	public void CodeMetrics_Publish_RunsOnlyItsOwnActions_FromMain()
	{
		var publish = Assert.Single(Jobs("code-metrics.yml"), job => job.Id == "publish").Body;
		var steps = Steps(publish);
		var checkout = Assert.Single(steps, step => Uses(step).StartsWith("actions/checkout@", StringComparison.Ordinal));
		string[] allowed = ["actions/checkout@", "actions/download-artifact@", "peter-evans/create-pull-request@"];

		Assert.Equal("build", Text(publish, "needs"));
		Assert.Contains("github.ref == 'refs/heads/main'", Text(publish, "if"), StringComparison.Ordinal);
		Assert.Contains("inputs.publish", Text(publish, "if"), StringComparison.Ordinal);
		Assert.Equal("false", Text(Child(checkout, "with"), "persist-credentials"));
		Assert.All(steps.Where(step => Uses(step) != ""), step => Assert.Contains(allowed, prefix => Uses(step).StartsWith(prefix, StringComparison.Ordinal)));
		Assert.Equal<IEnumerable<string>>(["RELEASE_PR_PAT"], Secrets(publish));
	}

	static string Text(YamlNode? node, string key) => Child(node, key) is YamlScalarNode scalar ? scalar.Value ?? "" : "";

	static string Uses(YamlMappingNode step) => Text(step, "uses");

	static List<YamlMappingNode> Steps(YamlMappingNode job) => Child(job, "steps") is YamlSequenceNode list ? [.. list.Children.Cast<YamlMappingNode>()] : [];
}
