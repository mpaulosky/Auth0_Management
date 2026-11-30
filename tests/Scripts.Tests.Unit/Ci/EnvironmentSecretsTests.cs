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
		// COPILOT_ASSIGN_TOKEN is optional and not set on origin.
		["release"] = new(["RELEASE_PR_PAT", "CLAUDE_CODE_OAUTH_TOKEN", "COPILOT_ASSIGN_TOKEN"], StringComparer.OrdinalIgnoreCase),
		["review"] = new(["CLAUDE_CODE_OAUTH_TOKEN"], StringComparer.OrdinalIgnoreCase),
		["ci"] = new(["TEST_ENV"], StringComparer.OrdinalIgnoreCase),
		// The scheduled security audit's own environment (#9).
		["security-audit"] = new(["SECURITY_AUDIT_TOKEN"], StringComparer.OrdinalIgnoreCase),
	};

	// The reads no environment holds a secret for, each a stated exception (#52). ANTHROPIC_API_KEY isn't set anywhere: the blog posts still
	// read it until #52's PR B moves the summary to CLAUDE_CODE_OAUTH_TOKEN, deletes these reads and this list's rows.
	static readonly (string Workflow, string Job, string Secret)[] Exceptions =
	[
		("release.yml", "docs", "ANTHROPIC_API_KEY"),
		("backfill-blog-posts.yml", "backfill", "ANTHROPIC_API_KEY"),
	];

	public static TheoryData<string, string, string> Excepted => [.. Exceptions];

	static bool IsException(string workflow, string job, string secret) =>
			Exceptions.Contains((workflow, job, secret.ToUpperInvariant()));

	// An exception is for a secret the job still reads and its environment doesn't hold, so once PR B deletes the read, its row has to go too.
	[Theory]
	[MemberData(nameof(Excepted))]
	public void Exception_IsReadByItsJob_AndHeldByNoEnvironment(string workflow, string job, string secret)
	{
		var body = Assert.Single(Jobs(workflow), each => each.Id == job).Body;

		Assert.Contains(secret, Secrets(body));
		Assert.DoesNotContain(Environments, environment => environment.Value.Contains(secret));
	}

	// docs/SECRETS.md's table is the owner's copy of the map, and the exceptions are stated there too.
	[Fact]
	public void SecretsDoc_TableAndExceptions_MatchTheTests() => Assert.Empty(DocFailures(File.ReadAllText(Repo.Path("docs", "SECRETS.md"))));

	// The doc with its exception paragraph changed: each change must fail, though the readers list above it still names the same jobs.
	[Theory]
	[InlineData(" and backfill-blog-posts.yml's `backfill` job still read", " job still reads")]
	[InlineData("release.yml's `docs` job and ", "")]
	[InlineData("still read `ANTHROPIC_API_KEY`.", "still read the key.")]
	public void DocFailures_ExceptionParagraphMissingAnException_Fails(string stated, string replacement)
	{
		var doc = File.ReadAllText(Repo.Path("docs", "SECRETS.md"));
		var changed = doc.Replace(stated, replacement, StringComparison.Ordinal);

		Assert.NotEqual(doc, changed);
		Assert.NotEmpty(DocFailures(changed));
	}

	// How the doc differs from the tests: a table row that doesn't match the map, or an exception the doc's exception paragraph doesn't state.
	static List<string> DocFailures(string doc)
	{
		var rows = doc.Split('\n').Where(line => line.StartsWith("| `", StringComparison.Ordinal)).Select(line => line.Split('|'))
				.ToDictionary(cells => Code().Match(cells[1]).Groups["text"].Value, cells => Code().Matches(cells[3]).Select(match => match.Groups["text"].Value).Order().ToList());
		var failures = new List<string>();
		if (!Environments.Keys.Order().SequenceEqual(rows.Keys.Order()))
			failures.Add($"environments: {string.Join(", ", rows.Keys.Order())}");
		failures.AddRange(Environments.Where(environment => !rows.TryGetValue(environment.Key, out var named) || !environment.Value.Order().SequenceEqual(named))
				.Select(environment => $"{environment.Key}'s secrets"));
		var stated = ExceptionParagraph(doc);
		failures.AddRange(Exceptions.Where(exception => !stated.Contains($"{exception.Workflow}'s `{exception.Job}` job", StringComparison.Ordinal)
				|| !stated.Contains($"`{exception.Secret}`", StringComparison.Ordinal)).Select(exception => $"{exception.Workflow} {exception.Job}: {exception.Secret}"));
		return failures;
	}

	// The doc's paragraph that starts "**The one exception:**", up to the blank line or heading after it. Empty when there's none.
	static string ExceptionParagraph(string doc)
	{
		const string Marker = "**The one exception:**";
		var start = doc.IndexOf(Marker, StringComparison.Ordinal);
		if (start < 0)
			return "";
		var lines = doc[start..].Split('\n');
		return string.Join("\n", lines.TakeWhile((line, index) => index == 0 || (line.Trim().Length > 0 && !line.StartsWith('#'))));
	}

	[GeneratedRegex("`(?<text>[^`]+)`")]
	private static partial Regex Code();

	// Case-insensitive, as GitHub reads the secrets context and a secret's name.
	[GeneratedRegex(@"secrets\.(?<name>[A-Za-z_][A-Za-z0-9_]*)", RegexOptions.IgnoreCase)]
	private static partial Regex SecretReference();

	[GeneratedRegex(@"\$\{\{(?<body>.*?)\}\}", RegexOptions.Singleline)]
	private static partial Regex Expression();

	// The secrets context read any way but secrets.NAME: secrets['NAME'], toJSON(secrets) or a bare secrets.
	[GeneratedRegex(@"\bsecrets\b(?!\.[A-Za-z_])", RegexOptions.IgnoreCase)]
	private static partial Regex OtherSecretsRead();

	static IEnumerable<string> Workflows => WorkflowsIn(Repo.Path(".github", "workflows"));

	// The workflow files in the folder, by name.
	static IEnumerable<string> WorkflowsIn(string folder) =>
			Directory.GetFiles(folder, "*.yml").Concat(Directory.GetFiles(folder, "*.yaml")).Select(Path.GetFileName).Order(StringComparer.Ordinal)!;

	static YamlMappingNode Root(string workflow) => Parse(Repo.Workflow(workflow));

	static YamlMappingNode Parse(string text)
	{
		var yaml = new YamlStream();
		yaml.Load(new StringReader(text));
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

	static IEnumerable<(string Id, YamlMappingNode Body)> Jobs(string workflow) => Jobs(Root(workflow));

	static IEnumerable<(string Id, YamlMappingNode Body)> Jobs(YamlMappingNode root) =>
			Child(root, "jobs") is YamlMappingNode jobs
					? jobs.Children.Select(job => (((YamlScalarNode)job.Key).Value!, (YamlMappingNode)job.Value))
					: [];

	// The secrets a node names, GITHUB_TOKEN aside, each once whatever its case.
	static SortedSet<string> Secrets(YamlNode? node) =>
			new(Scalars(node).SelectMany(value => SecretReference().Matches(value)).Select(match => match.Groups["name"].Value)
				.Where(name => !name.Equals("GITHUB_TOKEN", StringComparison.OrdinalIgnoreCase)), StringComparer.OrdinalIgnoreCase);

	// The job's environment as written: `environment: name`, or `environment:` with a `name:` under it. Null when the job names none.
	static string? EnvironmentOf(YamlMappingNode job) => Child(job, "environment") switch
	{
		YamlScalarNode scalar => scalar.Value ?? "",
		YamlMappingNode map => Child(map, "name") is YamlScalarNode name ? name.Value ?? "" : "",
		null => null,
		_ => "",
	};

	[Fact]
	public void EverySecretAJobNames_IsHeldByTheJobsEnvironment() => Assert.Empty(Workflows.SelectMany(workflow => HeldFailures(workflow, Root(workflow))));

	// Each secret the workflow reads that its job's environment doesn't hold, or that it reads outside any job.
	static IEnumerable<string> HeldFailures(string workflow, YamlMappingNode root)
	{
		// Outside the jobs (the workflow's env, its on: block), no environment applies at all.
		var outside = Secrets(new YamlMappingNode(root.Children.Where(pair => ((YamlScalarNode)pair.Key).Value != "jobs")));
		foreach (var secret in outside)
			yield return $"{workflow}: {secret} is read outside any job";

		foreach (var (id, job) in Jobs(root))
		{
			var secrets = Secrets(job);
			if (secrets.Count == 0)
				continue;
			var environment = EnvironmentOf(job);
			if (environment is null || !Environments.TryGetValue(environment, out var held))
			{
				yield return $"{workflow} {id}: reads {string.Join(", ", secrets)} in environment '{environment ?? "(none)"}'";
				continue;
			}
			foreach (var secret in secrets.Where(secret => !held.Contains(secret) && !IsException(workflow, id, secret)))
				yield return $"{workflow} {id}: {environment} doesn't hold {secret}";
		}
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
	public void EverySecret_IsReadAsSecretsDotName() => Assert.Empty(Workflows.SelectMany(workflow => ReadFailures(workflow, Root(workflow))));

	// Each read of the secrets context the tests above can't see.
	static IEnumerable<string> ReadFailures(string workflow, YamlMappingNode root)
	{
		var expressions = Scalars(root).SelectMany(value => Expression().Matches(value)).Select(match => match.Groups["body"].Value);
		return expressions.Where(body => OtherSecretsRead().IsMatch(body)).Select(body => $"{workflow}: ${{{{{body}}}}}")
				.Concat(Jobs(root).Where(job => Child(job.Body, "secrets") is not null).Select(job => $"{workflow} {job.Id}: passes secrets on"));
	}

	// Expression contexts and property names are case-insensitive, so GitHub reads SECRETS.RELEASE_PR_PAT and secrets.release_pr_pat as
	// secrets.RELEASE_PR_PAT (Mal's and River's reviews of #81). A planted workflow shows the checks above see each form.
	static string Planted(string environment, string expression) => $$$"""
			on: push
			jobs:
			  j:
			    runs-on: ubuntu-latest{{{(environment == "" ? "" : $"\n    environment: {environment}")}}}
			    steps:
			      - run: echo "$X"
			        env:
			          X: ${{ {{{expression}}} }}
			""";

	[Theory]
	[InlineData("", "SECRETS.RELEASE_PR_PAT")]
	[InlineData("", "Secrets.TEST_ENV")]
	[InlineData("review", "secrets.Release_Pr_Pat")]
	[InlineData("ci", "SECRETS.CLAUDE_CODE_OAUTH_TOKEN")]
	public void HeldFailures_SecretNamedInAnyCase_IsSeen(string environment, string expression) =>
			Assert.NotEmpty(HeldFailures("planted.yml", Parse(Planted(environment, expression))));

	[Theory]
	[InlineData("", "secrets.github_token")]
	[InlineData("", "SECRETS.GITHUB_TOKEN")]
	[InlineData("release", "secrets.release_pr_pat")]
	[InlineData("ci", "Secrets.Test_Env")]
	public void HeldFailures_SecretItsEnvironmentHoldsInAnyCase_PassesAsGitHubReadsIt(string environment, string expression) =>
			Assert.Empty(HeldFailures("planted.yml", Parse(Planted(environment, expression))));

	[Theory]
	[InlineData("SECRETS['TEST_ENV']")]
	[InlineData("toJSON(Secrets)")]
	[InlineData("SECRETS")]
	public void ReadFailures_SecretsContextReadOtherwiseInAnyCase_IsSeen(string expression) =>
			Assert.NotEmpty(ReadFailures("planted.yml", Parse(Planted("ci", expression))));

	// GitHub runs a workflow file ending in .yaml as it does one ending in .yml.
	[Fact]
	public void WorkflowsIn_AFolderWithBothEndings_ListsBoth()
	{
		var folder = Directory.CreateTempSubdirectory("environment-secrets.").FullName;
		try
		{
			File.WriteAllText(Path.Join(folder, "a.yml"), "");
			File.WriteAllText(Path.Join(folder, "b.yaml"), "");
			File.WriteAllText(Path.Join(folder, "c.txt"), "");

			Assert.Equal(["a.yml", "b.yaml"], WorkflowsIn(folder));
		}
		finally
		{
			Directory.Delete(folder, true);
		}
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
		("security-audit.yml", "audit", "security-audit"),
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
		var placed = Placements.Select(row => (row.Workflow, row.Job)).ToHashSet();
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

		// "Re-run all jobs" re-runs build in the same run, and upload-artifact fails on a name that run already holds unless it overwrites.
		var upload = Assert.Single(Steps(build), step => Text(step, "name") == "Upload CODE_METRICS.md");
		Assert.Equal("true", Text(Child(upload, "with"), "overwrite"));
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
