using System.Text.RegularExpressions;

using YamlDotNet.RepresentationModel;

namespace Baseline.Tests;

// This repo's ci.yml, release.yml, backfill-blog-posts.yml and security-audit.yml run each C# script the same way: built in an earlier step of its job, after the job's
// setup-dotnet, then run with dotnet run --no-build, so the run's log (and a captured stdout, as release.yml's BODY) holds only what the
// script prints. A build step never has TEST_ENV, the secret load_test_env.cs reads, in its environment, and no step runs a ported script's .py.
// A checker that judges the PR (#256) runs the base's copy instead: built in RUNNER_TEMP/base from the base's files, then run as a dll
// from there, so the same holds for it with its own build line.
public partial class CiScriptStepsTests
{
	[GeneratedRegex(@"dotnet run --no-build --file \.github/scripts/(?<script>[A-Za-z_]+)\.cs --|dotnet ""\$RUNNER_TEMP/base-out/(?<script>[A-Za-z_]+)/\k<script>\.dll""")]
	private static partial Regex RunsScript();

	// The step that builds a script, for each of the two ways a step runs it.
	static string Build(Match run) => run.Value.StartsWith("dotnet run", StringComparison.Ordinal)
			? $"dotnet build .github/scripts/{run.Groups["script"].Value}.cs"
			: $"""
			cd "$RUNNER_TEMP/base"
			NUGET_PACKAGES="$RUNNER_TEMP/base-nuget" MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0 \
			  dotnet build .github/scripts/{run.Groups["script"].Value}.cs -o "$RUNNER_TEMP/base-out/{run.Groups["script"].Value}" -p:UseSharedCompilation=false
			""";

	// Each job of the workflow: its name, its env's names, and its steps in order (each step's run, its env's names, and whether it is setup-dotnet).
	static List<(string Job, HashSet<string> Env, List<(string Run, HashSet<string> Env, bool SetupDotnet)> Steps)> Jobs(string workflow = "ci.yml")
	{
		var yaml = new YamlStream();
		yaml.Load(new StringReader(Repo.Workflow(workflow)));
		static HashSet<string> Names(YamlMappingNode node, string key) =>
				node.Children.TryGetValue(new YamlScalarNode(key), out var env) && env is YamlMappingNode map ? [.. map.Children.Keys.Select(k => ((YamlScalarNode)k).Value!)] : [];
		static string Text(YamlMappingNode node, string key) =>
				node.Children.TryGetValue(new YamlScalarNode(key), out var value) && value is YamlScalarNode scalar ? scalar.Value ?? "" : "";
		var jobs = (YamlMappingNode)((YamlMappingNode)yaml.Documents[0].RootNode).Children[new YamlScalarNode("jobs")];
		return [.. jobs.Children.Select(job =>
		{
			var body = (YamlMappingNode)job.Value;
			var steps = body.Children.TryGetValue(new YamlScalarNode("steps"), out var list) ? ((YamlSequenceNode)list).Children.Cast<YamlMappingNode>() : [];
			return (((YamlScalarNode)job.Key).Value!, Names(body, "env"),
					steps.Select(step => (Text(step, "run"), Names(step, "env"), Text(step, "uses").StartsWith("actions/setup-dotnet@", StringComparison.Ordinal))).ToList());
		})];
	}

	// ci.yml runs detect_changes, discover_tests, load_test_env, check_central_pins, check_windows_paths (#229) and check_required_checks_docs (#239); release.yml release_queue, draft_release and
	// backfill_blog_posts twice (the prompts job's --prompts-dir, then the docs job's posts); backfill-blog-posts.yml backfill_blog_posts
	// twice, the same way; security-audit.yml security_audit, twice (--audit, then --track).
	[Theory]
	[InlineData("ci.yml", 6)]
	[InlineData("release.yml", 4)]
	[InlineData("backfill-blog-posts.yml", 2)]
	[InlineData("security-audit.yml", 2)]
	public void Workflow_EachScriptItRuns_IsBuiltFirstInAStepWithoutTestEnv(string workflow, int expected)
	{
		var runs = 0;
		foreach (var (job, jobEnv, steps) in Jobs(workflow))
		{
			for (var i = 0; i < steps.Count; i++)
			{
				foreach (Match run in RunsScript().Matches(steps[i].Run))
				{
					runs++;
					var build = Build(run);
					var built = steps.FindIndex(step => step.Run.Trim() == build);
					Assert.True(built >= 0 && built < i, $"{job}: no step before the run of {run.Value} is exactly '{build}'");
					Assert.True(steps.FindIndex(step => step.SetupDotnet) is var setup && setup >= 0 && setup < built, $"{job}: no setup-dotnet before '{build}'");
					Assert.DoesNotContain("TEST_ENV", steps[built].Env);
					Assert.DoesNotContain("TEST_ENV", jobEnv);
				}
			}
		}
		Assert.Equal(expected, runs);
	}

	[Theory]
	[InlineData("ci.yml", "detect_changes")]
	[InlineData("ci.yml", "discover_tests")]
	[InlineData("ci.yml", "load_test_env")]
	[InlineData("ci.yml", "check_central_pins")]
	[InlineData("release.yml", "draft_release")]
	[InlineData("release.yml", "release_queue")]
	[InlineData("release.yml", "backfill_blog_posts")]
	[InlineData("backfill-blog-posts.yml", "backfill_blog_posts")]
	[InlineData("security-audit.yml", "security_audit")]
	public void Workflow_PortedScript_RunsTheCsNotThePy(string workflow, string script)
	{
		var steps = Jobs(workflow).SelectMany(job => job.Steps).ToList();
		Assert.All(steps, step => Assert.DoesNotContain($".github/scripts/{script}.py", step.Run));
		Assert.Contains(steps, step => RunsScript().Matches(step.Run).Any(run => run.Groups["script"].Value == script));
	}

	[Fact]
	public void CiWorkflow_TestEnvSecret_IsOnlyOnTheLoadStep()
	{
		var withSecret = Jobs().SelectMany(job => job.Steps.Where(step => step.Env.Contains("TEST_ENV")).Select(step => (job.Job, step.Run))).ToList();

		var (job, run) = Assert.Single(withSecret);
		Assert.Equal("test", job);
		Assert.Equal("dotnet run --no-build --file .github/scripts/load_test_env.cs -- --output \"$GITHUB_ENV\"", run.Trim());
	}

	// Issue #118: the test job loads TEST_ENV, and builds its loader, only for a matrix entry whose uses_test_env is true, the flag
	// discover_tests.cs emits for a project that opts in with <UsesTestEnv>true</UsesTestEnv>. tests/Workflows.Tests doesn't, so its job
	// skips both steps. Each step's if names the flag exactly, as a bare value, so a renamed flag or a widened if fails here.
	[Theory]
	[InlineData("Build the test secrets loader")]
	[InlineData("Load test secrets")]
	public void CiWorkflow_TestEnvSteps_RunOnlyWhenTheMatrixEntryUsesTestEnv(string name)
	{
		var yaml = new YamlStream();
		yaml.Load(new StringReader(Repo.Workflow("ci.yml")));
		var test = (YamlMappingNode)((YamlMappingNode)((YamlMappingNode)yaml.Documents[0].RootNode).Children[new YamlScalarNode("jobs")]).Children[new YamlScalarNode("test")];
		var step = Assert.Single(((YamlSequenceNode)test.Children[new YamlScalarNode("steps")]).Children.Cast<YamlMappingNode>(),
				each => each.Children.TryGetValue(new YamlScalarNode("name"), out var value) && ((YamlScalarNode)value).Value == name);

		Assert.True(step.Children.TryGetValue(new YamlScalarNode("if"), out var condition), $"'{name}' has no if");
		Assert.Equal("${{ matrix.uses_test_env }}", ((YamlScalarNode)condition).Value);
		Assert.Contains("\"uses_test_env\": ", DiscoverTests.Matrix([new MatrixEntry("tests/A.Tests/A.Tests.csproj", "A.Tests", "a-tests", false, false, false, "minimal")]),
				StringComparison.Ordinal);
	}
}
