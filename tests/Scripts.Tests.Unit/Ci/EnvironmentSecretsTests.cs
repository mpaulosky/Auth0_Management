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
		// Every event but pull_request_target (#83): judge-pr-event, which holds no secret, takes that one.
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

	// #83: a pull_request_target run handles any PR's event, a fork's included, and reads what its author controls (the title, body,
	// labels and branch name). So a placed job in a workflow that runs on it keeps the event out, and none of the workflow's other jobs
	// names an environment or reads a secret but GITHUB_TOKEN (PullRequestTargetJobs_NameNoEnvironment_AndReadNoSecret). That keeps a
	// secret out of the run on a PR's own event; it doesn't stop a job on another event reading the PR's data with one.
	[Theory]
	[MemberData(nameof(Placed))]
	public void Placement_InAWorkflowOnPullRequestTarget_KeepsTheEventOut(string workflow, string job, string environment)
	{
		_ = environment;
		var root = Root(workflow);
		var body = Assert.Single(Jobs(root), each => each.Id == job).Body;

		Assert.True(!Triggers(root).Contains("pull_request_target") || ExcludesPullRequestTarget(Text(body, "if")),
				$"{workflow} {job} runs on pull_request_target with its secrets; its if: is '{Text(body, "if")}'");
	}

	[Fact]
	public void PullRequestTargetJobs_NameNoEnvironment_AndReadNoSecret() =>
			Assert.Empty(Workflows.SelectMany(workflow => PullRequestTargetFailures(workflow, Root(workflow))));

	// Each job a pull_request_target run of the workflow can start that names an environment or reads a secret but GITHUB_TOKEN.
	static IEnumerable<string> PullRequestTargetFailures(string workflow, YamlMappingNode root)
	{
		if (!Triggers(root).Contains("pull_request_target"))
			yield break;
		foreach (var (id, job) in Jobs(root).Where(job => !ExcludesPullRequestTarget(Text(job.Body, "if"))))
		{
			if (EnvironmentOf(job) is { } environment)
				yield return $"{workflow} {id}: runs on pull_request_target in environment '{environment}'";
			var secrets = Secrets(job);
			if (secrets.Count > 0)
				yield return $"{workflow} {id}: runs on pull_request_target and reads {string.Join(", ", secrets)}";
		}
	}

	const string PullRequestTargetGuard = "github.event_name != 'pull_request_target' && (";

	// Whether a job's if: keeps pull_request_target out whatever else it says: it reads `github.event_name != 'pull_request_target' && (…)`,
	// in ${{ }} or not, with the parenthesis after && closing at its end, so the guard is an operand of the condition's top-level &&.
	// Quoted strings, single or double, are blanked before the parentheses are counted, so one in a string counts for nothing
	// (River on #159). A '' inside a single-quoted string reads as two strings side by side, which blanks the same text. A string
	// left open, or a }} or ${{ outside a string (two expressions in one if:), reads as no guard.
	static bool ExcludesPullRequestTarget(string condition)
	{
		var text = Whitespace().Replace(condition, " ").Trim();
		if (text.StartsWith("${{", StringComparison.Ordinal) && text.EndsWith("}}", StringComparison.Ordinal))
			text = text[3..^2].Trim();
		if (!text.StartsWith(PullRequestTargetGuard, StringComparison.Ordinal))
			return false;
		var operand = QuotedString().Replace(text[(PullRequestTargetGuard.Length - 1)..], "_");
		if (operand.IndexOfAny(['\'', '"']) >= 0 || operand.Contains("${{", StringComparison.Ordinal) ||
				operand.Contains("}}", StringComparison.Ordinal))
			return false;
		var depth = 0;
		for (var i = 0; i < operand.Length; i++)
		{
			depth += operand[i] switch { '(' => 1, ')' => -1, _ => 0 };
			if (depth == 0)
				return i == operand.Length - 1;
		}
		return false;
	}

	[GeneratedRegex(@"\s+")]
	private static partial Regex Whitespace();

	[GeneratedRegex(@"'[^']*'|""[^""]*""")]
	private static partial Regex QuotedString();

	[Theory]
	[InlineData("${{ github.event_name != 'pull_request_target' && (github.event_name != 'workflow_dispatch' || github.ref == 'refs/heads/main') }}", true)]
	[InlineData("github.event_name != 'pull_request_target' &&\n  (github.ref == 'refs/heads/main')\n", true)]
	[InlineData("github.event_name != 'pull_request_target' && (a) || (b)", false)]
	[InlineData("github.event_name != 'pull_request_target' || (a)", false)]
	[InlineData("always() || github.event_name != 'pull_request_target' && (a)", false)]
	[InlineData("github.event_name == 'pull_request_target' && (a)", false)]
	[InlineData("github.event_name != 'pull_request_target' && (a", false)]
	[InlineData("", false)]
	// River on #159: a parenthesis inside a quoted string is text, not grouping, so it neither closes the guard's
	// operand early nor keeps it open.
	[InlineData("github.event_name != 'pull_request_target' && (x != '(') || (y != ')')", false)]
	[InlineData("github.event_name != 'pull_request_target' && (x != \"(\") || (y != \")\")", false)]
	[InlineData("github.event_name != 'pull_request_target' && (x != 'it''s (') || (y != ')')", false)]
	[InlineData("github.event_name != 'pull_request_target' && (github.head_ref != ')(')", true)]
	[InlineData("github.event_name != 'pull_request_target' && (x != 'it''s )')", true)]
	[InlineData("github.event_name != 'pull_request_target' && (x != \")(\")", true)]
	[InlineData("${{ github.event_name != 'pull_request_target' && (x != '}} ${{') }}", true)]
	// A string left open hides where the operand ends.
	[InlineData("github.event_name != 'pull_request_target' && (x != 'a)", false)]
	[InlineData("github.event_name != 'pull_request_target' && (x != \"a)", false)]
	// Two ${{ }} in one if: isn't one expression, however its parentheses pair up; nor is a ${{ }} with text after it.
	[InlineData("${{ github.event_name != 'pull_request_target' && (a }} || ${{ b) }}", false)]
	[InlineData("${{ github.event_name != 'pull_request_target' }} && (a)", false)]
	[InlineData("github.event_name != 'pull_request_target' && (a }} || ${{ b)", false)]
	public void ExcludesPullRequestTarget_ReadsOnlyATopLevelGuard(string condition, bool excludes) =>
			Assert.Equal(excludes, ExcludesPullRequestTarget(condition));

	[Theory]
	[InlineData("pull_request_target", "", "    environment: release\n", true)]
	[InlineData("pull_request_target", "", "", true)]
	[InlineData("pull_request_target", "    if: github.event_name != 'pull_request_target' && (true)\n", "    environment: release\n", false)]
	[InlineData("pull_request_target", "    if: github.event_name != 'pull_request_target' && (x != '(') || (y != ')')\n", "    environment: release\n", true)]
	[InlineData("push", "", "    environment: release\n", false)]
	public void PullRequestTargetFailures_PlantedJob_FindsAnEnvironmentOrASecret(string trigger, string condition, string environment, bool found)
	{
		var root = Parse($"on: {trigger}\njobs:\n  go:\n    runs-on: ubuntu-latest\n{condition}{environment}    steps:\n" +
				"      - run: echo\n        env:\n          X: ${{ secrets.RELEASE_PR_PAT }}\n          Y: ${{ secrets.GITHUB_TOKEN }}\n");

		Assert.Equal(found, PullRequestTargetFailures("planted.yml", root).Any());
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

	// build runs the third-party action, so anything it exports is the action's text. It exports only updated, which publish compares
	// with 'true' in its job if and reads nowhere else, so none of the action's text reaches the title or body of the PR the PAT opens.
	// CODE_METRICS.md, the PR's diff, is the action's output too: publish's checks of the artifact's shape and size are what limit it.
	[Fact]
	public void CodeMetrics_Build_ExportsOnlyUpdated()
	{
		var build = Assert.Single(Jobs("code-metrics.yml"), job => job.Id == "build").Body;
		var outputs = (YamlMappingNode)Child(build, "outputs")!;

		Assert.Equal<IEnumerable<string>>(["updated"], outputs.Children.Keys.Select(key => ((YamlScalarNode)key).Value!));
		Assert.Equal("${{ steps.dotnet-code-metrics.outputs.updated-metrics }}", Text(outputs, "updated"));
	}

	[Fact]
	public void CodeMetrics_Publish_ComparesUpdated_InItsJobIfOnly()
	{
		var publish = Assert.Single(Jobs("code-metrics.yml"), job => job.Id == "publish").Body;
		var rest = new YamlMappingNode(publish.Children.Where(pair => ((YamlScalarNode)pair.Key).Value is not ("if" or "needs")));

		// GitHub reads expressions case-insensitively, so NEEDS.Build.Outputs.Updated is the same read.
		Assert.Equal<IEnumerable<string>>(["needs.build.outputs.updated"],
				NeedsReads(Text(publish, "if")).Select(read => read.ToLowerInvariant()).Distinct());
		Assert.Contains("needs.build.outputs.updated == 'true'", Text(publish, "if"), StringComparison.OrdinalIgnoreCase);
		Assert.Empty(Scalars(rest).SelectMany(text => Expression().Matches(text)).SelectMany(match => NeedsReads(match.Groups["body"].Value)));
	}

	// A fixed body: the run's link, and nothing from build (needs.) or from a step (steps.).
	[Fact]
	public void CodeMetrics_PullRequestBody_IsFixedText()
	{
		var publish = Assert.Single(Jobs("code-metrics.yml"), job => job.Id == "publish").Body;
		var create = Assert.Single(Steps(publish), step => Uses(step).StartsWith("peter-evans/create-pull-request@", StringComparison.Ordinal));
		var body = Text(Child(create, "with"), "body");

		Assert.DoesNotContain("needs.", body, StringComparison.OrdinalIgnoreCase);
		Assert.DoesNotContain("steps.", body, StringComparison.OrdinalIgnoreCase);
		Assert.Equal<IEnumerable<string>>(["github.repository", "github.run_id", "github.server_url"],
				Expression().Matches(body).Select(match => match.Groups["body"].Value.Trim()).Distinct().Order(StringComparer.Ordinal));
	}

	// The PR's other inputs are fixed too: no body-path (which create-pull-request reads in place of body) or other added input, no
	// expression in the title, commit message or branch, and the PAT as the token.
	[Fact]
	public void CodeMetrics_CreatePullRequest_TakesOnlyFixedInputs()
	{
		var publish = Assert.Single(Jobs("code-metrics.yml"), job => job.Id == "publish").Body;
		var create = Assert.Single(Steps(publish), step => Uses(step).StartsWith("peter-evans/create-pull-request@", StringComparison.Ordinal));
		var with = (YamlMappingNode)Child(create, "with")!;

		Assert.Equal<IEnumerable<string>>(["body", "branch", "commit-message", "title", "token"],
				with.Children.Keys.Select(key => ((YamlScalarNode)key).Value!).Order(StringComparer.Ordinal));
		Assert.All(["title", "commit-message", "branch"], key => Assert.DoesNotContain("${{", Text(with, key), StringComparison.Ordinal));
		Assert.Equal<IEnumerable<string>>(["github.repository", "github.run_id", "github.server_url"],
				Expression().Matches(Text(with, "body")).Select(match => match.Groups["body"].Value.Trim()).Distinct().Order(StringComparer.Ordinal));
		Assert.Equal("${{ secrets.RELEASE_PR_PAT }}", Text(with, "token"));
	}

	// Every read of the needs context in an expression, as written and in any case: needs.build.outputs.updated, or a bare needs for
	// needs['build'] or toJSON(needs).
	static IEnumerable<string> NeedsReads(string expression) => NeedsRead().Matches(expression).Select(match => match.Value);

	[GeneratedRegex(@"\bneeds\b(\.[A-Za-z_][A-Za-z0-9_-]*)*", RegexOptions.IgnoreCase)]
	private static partial Regex NeedsRead();

	// The release environment admits only refs/heads/main, and GitHub checks a pull_request-family run as refs/pull/N/merge, a merged PR's
	// closed run included: a probe merging throwaway PR #91 into a branch-limited environment's branch was refused. So release.yml runs on
	// a push to main and on a dispatch from main, and finds the merged PR from the pushed commit (release_queue.cs --sha).
	[Fact]
	public void Release_RunsOnAPushToMain_AndADispatch_Only()
	{
		var on = Child(Root("release.yml"), "on");
		var push = Child(on, "push");

		Assert.Equal<IEnumerable<string>>(["push", "workflow_dispatch"], Triggers(Root("release.yml")).Order(StringComparer.Ordinal));
		// No paths filter, nor any other: every merge into main starts a run, so none can be skipped past a release.
		Assert.Equal<IEnumerable<string>>(["branches"], ((YamlMappingNode)push!).Children.Keys.Select(key => ((YamlScalarNode)key).Value!));
		Assert.Equal<IEnumerable<string>>(["main"], ((YamlSequenceNode)Child(push, "branches")!).Children.Select(item => ((YamlScalarNode)item).Value!));
	}

	// plan and the concurrency group decide by the ref alone: a push only fires for main, and a dispatch from another branch gets a group of
	// its own and skips plan. Neither reads the PR or the pushed commit's message, which an author controls.
	[Fact]
	public void Release_PlanAndConcurrency_TestOnlyTheRef()
	{
		var root = Root("release.yml");
		var plan = Assert.Single(Jobs(root), job => job.Id == "plan").Body;
		var concurrency = Child(root, "concurrency");
		var read = new[] { Text(plan, "if"), Text(concurrency, "group") };

		Assert.Equal("github.ref == 'refs/heads/main'", Text(plan, "if").Trim());
		Assert.Equal("${{ github.ref == 'refs/heads/main' && 'release-main' || format('release-ignored-{0}', github.run_id) }}", Text(concurrency, "group").Trim());
		Assert.Equal("false", Text(concurrency, "cancel-in-progress"));
		// Not the PR (github.event.pull_request), not the pushed commit's message (github.event.head_commit), nor anything else of the event.
		Assert.All(read, text => Assert.DoesNotContain("github.event.head_commit", text, StringComparison.Ordinal));
		Assert.All(read, text => Assert.DoesNotContain("github.event.", text, StringComparison.Ordinal));
	}

	// The probe's finding, for every workflow: one with a job in release can't run on an event GitHub checks as refs/pull/N/merge.
	// pull_request_target is checked as the default branch (GitHub's changelog of 2025-11-07), so it's allowed.
	[Fact]
	public void ReleaseJobs_RunOnNoPullRequestEvent() =>
			Assert.All(Workflows, workflow => Assert.Empty(MergeRefTriggersWithRelease(Root(workflow))));

	[Theory]
	[InlineData("pull_request:\n    types: [closed]", "pull_request")]
	[InlineData("pull_request_review:\n    types: [submitted]", "pull_request_review")]
	[InlineData("pull_request_review_comment:", "pull_request_review_comment")]
	[InlineData("pull_request_target:\n    types: [opened]", null)]
	[InlineData("push:\n    branches: [main]", null)]
	public void MergeRefTriggersWithRelease_PlantedTrigger_FindsOnlyTheMergeRefEvents(string trigger, string? found)
	{
		var root = Parse($"on:\n  {trigger}\njobs:\n  go:\n    runs-on: ubuntu-latest\n    environment: release\n    steps:\n      - run: echo\n");

		Assert.Equal(found is null ? [] : [found], MergeRefTriggersWithRelease(root));
	}

	// Each event GitHub checks against an environment as refs/pull/N/merge, when the workflow has a job in release; none otherwise.
	static List<string> MergeRefTriggersWithRelease(YamlMappingNode root) =>
			Jobs(root).Any(job => EnvironmentOf(job.Body) == "release")
					? [.. Triggers(root).Where(trigger => trigger is "pull_request" or "pull_request_review" or "pull_request_review_comment")]
					: [];

	// A workflow's events, whether on: is one event, a list or a map.
	static IEnumerable<string> Triggers(YamlMappingNode root) => Child(root, "on") switch
	{
		YamlScalarNode scalar => [scalar.Value ?? ""],
		YamlSequenceNode list => list.Children.Select(item => ((YamlScalarNode)item).Value ?? ""),
		YamlMappingNode map => map.Children.Keys.Select(key => ((YamlScalarNode)key).Value ?? ""),
		_ => [],
	};

	static string Text(YamlNode? node, string key) => Child(node, key) is YamlScalarNode scalar ? scalar.Value ?? "" : "";

	static string Uses(YamlMappingNode step) => Text(step, "uses");

	static List<YamlMappingNode> Steps(YamlMappingNode job) => Child(job, "steps") is YamlSequenceNode list ? [.. list.Children.Cast<YamlMappingNode>()] : [];
}
