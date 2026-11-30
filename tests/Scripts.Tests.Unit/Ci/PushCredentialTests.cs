using System.Text.RegularExpressions;

using YamlDotNet.RepresentationModel;

namespace Baseline.Tests;

// release.yml's release job pushes a tag, and its docs job and backfill-blog-posts.yml's backfill job push a branch, with RELEASE_PR_PAT (issue
// #49). The checkout keeps no credential, so no other step (setup-dotnet, the repo's own scripts, the markdownlint action) can read one from
// .git/config. Only the push step names the PAT, and it hands the token to each git call to origin through GIT_CONFIG_* variables, never
// writing it to .git/config.
public partial class PushCredentialTests
{
	const string Pat = "RELEASE_PR_PAT";

	public static TheoryData<string, string, string> Jobs => new()
	{
		{ "release.yml", "release", "Reserve release tag" },
		{ "release.yml", "docs", "Open or update the blog PR" },
		{ "backfill-blog-posts.yml", "backfill", "Open or update the backfill PR" },
	};

	static YamlMappingNode Root(string workflow)
	{
		var yaml = new YamlStream();
		yaml.Load(new StringReader(Repo.Workflow(workflow)));
		return (YamlMappingNode)yaml.Documents[0].RootNode;
	}

	static YamlNode? Child(YamlNode node, string key) =>
			node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

	static string Text(YamlNode node, string key) => Child(node, key) is YamlScalarNode scalar ? scalar.Value ?? "" : "";

	// Every scalar under node, keys and values, so a reference anywhere in a step (env, with, run, if) is seen.
	static IEnumerable<string> Scalars(YamlNode? node) => node switch
	{
		YamlScalarNode scalar => [scalar.Value ?? ""],
		YamlMappingNode map => map.Children.SelectMany(pair => Scalars(pair.Key).Concat(Scalars(pair.Value))),
		YamlSequenceNode list => list.Children.SelectMany(Scalars),
		_ => [],
	};

	static YamlMappingNode Job(string workflow, string job) => (YamlMappingNode)Child(Child(Root(workflow), "jobs")!, job)!;

	static List<YamlMappingNode> Steps(string workflow, string job) => [.. ((YamlSequenceNode)Child(Job(workflow, job), "steps")!).Children.Cast<YamlMappingNode>()];

	[Theory]
	[MemberData(nameof(Jobs))]
	public void Checkout_PersistsNoCredential_AndTakesNoPat(string workflow, string job, string push)
	{
		_ = push;
		var checkout = Assert.Single(Steps(workflow, job), step => Text(step, "uses").StartsWith("actions/checkout@", StringComparison.Ordinal));

		Assert.Equal("false", Text(Child(checkout, "with")!, "persist-credentials"));
		Assert.DoesNotContain(Scalars(checkout), value => value.Contains(Pat, StringComparison.Ordinal));
	}

	[Theory]
	[MemberData(nameof(Jobs))]
	public void OnlyThePushStep_NamesThePat(string workflow, string job, string push)
	{
		var steps = Steps(workflow, job);
		var named = steps.Where(step => Scalars(step).Any(value => value.Contains($"secrets.{Pat}", StringComparison.Ordinal))).Select(step => Text(step, "name"));

		Assert.Equal([push], named);
		Assert.DoesNotContain(Scalars(Child(Job(workflow, job), "env")), value => value.Contains(Pat, StringComparison.Ordinal));
		Assert.DoesNotContain(Scalars(Child(Root(workflow), "env")), value => value.Contains(Pat, StringComparison.Ordinal));
	}

	[Theory]
	[MemberData(nameof(Jobs))]
	public void StepsBeforeThePush_SeeNoPat(string workflow, string job, string push)
	{
		var steps = Steps(workflow, job);
		var before = steps.TakeWhile(step => Text(step, "name") != push).ToList();

		Assert.True(before.Count < steps.Count, $"{workflow} has no step called {push}");
		Assert.All(before, step => Assert.DoesNotContain(Scalars(step), value => value.Contains(Pat, StringComparison.Ordinal)));
	}

	// A git call that talks to origin, or git_origin's body, which runs any of them.
	[GeneratedRegex(@"(^|[\s($])git ((push|fetch|ls-remote|pull)\b|""\$@"")")]
	private static partial Regex GitToOrigin();

	static bool GivesTheHeader(string line) =>
			line.Contains("GIT_CONFIG_COUNT=1", StringComparison.Ordinal) && line.Contains("GIT_CONFIG_KEY_0=http.https://github.com/.extraheader", StringComparison.Ordinal)
			&& line.EndsWith('\\');

	[Theory]
	[MemberData(nameof(Jobs))]
	public void PushStep_GivesTheTokenToEachGitCallToOrigin_NeverToGitConfig(string workflow, string job, string push)
	{
		var run = Text(Assert.Single(Steps(workflow, job), step => Text(step, "name") == push), "run");
		var lines = run.Split('\n').Select(line => line.Trim()).Where(line => !line.StartsWith('#')).ToList();

		// The header is base64 of the token, which the runner doesn't mask on its own.
		Assert.Contains(lines, line => line.StartsWith("echo \"::add-mask::$", StringComparison.Ordinal));
		// Each git call that reaches origin runs on the line after the GIT_CONFIG_* prefix: directly, or as git_origin, whose body is that call.
		var calls = lines.Select((line, i) => (line, i)).Where(call => GitToOrigin().IsMatch(call.line)).ToList();
		Assert.NotEmpty(calls);
		Assert.All(calls, call => Assert.True(call.i > 0 && GivesTheHeader(lines[call.i - 1]), $"{call.line} runs without the header"));
		Assert.Contains(lines, line => line.Contains("git push", StringComparison.Ordinal) || line.Contains("git_origin push", StringComparison.Ordinal));
		if (lines.Any(line => line.Contains("git_origin ", StringComparison.Ordinal)))
			Assert.Contains("git_origin() {", lines);
		Assert.DoesNotContain(lines, line => line.Contains("extraheader", StringComparison.Ordinal) && line.Contains("git config", StringComparison.Ordinal));
		Assert.DoesNotContain(lines, line => line.Contains("credential", StringComparison.OrdinalIgnoreCase));
		Assert.DoesNotContain(lines, line => line.Contains("remote set-url", StringComparison.Ordinal) || line.Contains("@github.com", StringComparison.Ordinal));
	}

	[Theory]
	[MemberData(nameof(Jobs))]
	public void Workflow_IgnoresArtipackedOnlyForAReadOnlyCredential(string workflow, string job, string push)
	{
		_ = (job, push);
		// release.yml's plan job keeps its checkout's read-only GITHUB_TOKEN for release_queue.cs's fetch; no checkout keeps a write credential.
		var ignores = Repo.Workflow(workflow).Split('\n').Where(line => line.Contains("ignore[artipacked]", StringComparison.Ordinal)).ToList();

		Assert.All(ignores, line => Assert.Contains("read-only", line));
		Assert.True(ignores.Count <= 1, string.Join("\n", ignores));
	}
}
