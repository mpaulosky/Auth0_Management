using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using YamlDotNet.RepresentationModel;

namespace Baseline.Tests;

// Issue #111: code-metrics' action measures every *.csproj and *.vbproj under its dir, and the parity fixtures under .github/scripts/parity
// hold deliberately invalid ones, which crashed its first run. The tests walk build's steps up to the action on an empty folder, as the
// runner would: each actions/checkout writes the repository's tracked project files, and each run: step runs with bash -e. Then they list
// what the action would find. That has to be the solution's projects, no more: a fixture measured again, wherever it's added, fails here.
// Where the walk can't tell what a step does, it fails, or reads the step in the way that keeps the fixtures (#119's review, Mal).
public partial class CodeMetricsTests
{
	const string ActionPrefix = "dotnet/samples/github-actions/DotNet.GitHubAction@";
	const string CheckoutPrefix = "actions/checkout@";
	const string RemovalStep = "Remove the parity fixtures";

	[Fact]
	public void Build_MeasuresOnlyTheSolutionsProjects() => Assert.Equal(SolutionProjects(), Measured(Workflow(), TrackedProjects()));

	// A project file the solution doesn't list, outside the parity folder, is measured too, so the test above fails on it.
	[Theory]
	[InlineData("tests/Fixtures/Bad/Bad.csproj")]
	[InlineData("docs/samples/Sample.vbproj")]
	[InlineData(".github/scripts/other/App.CSPROJ")]
	public void Measured_AProjectOutsideTheSolution_IsFound(string planted)
	{
		var measured = Measured(Workflow(), [.. TrackedProjects(), planted]);

		Assert.Contains(planted, measured);
		Assert.NotEqual(SolutionProjects(), measured);
	}

	// With the checkout but none of the run: steps before the action, the parity fixtures are measured, as they were on run 46501137667.
	[Fact]
	public void Measured_WithOnlyTheCheckoutBeforeTheAction_FindsTheParityFixtures()
	{
		var root = Workflow();
		var steps = BuildSteps(root);
		var runs = steps.Children.Cast<YamlMappingNode>().Where(step => Text(step, "run") != "").ToList();
		Assert.Contains(runs, step => Text(step, "name") == RemovalStep);
		foreach (var step in runs)
			steps.Children.Remove(step);

		Assert.Contains(Measured(root, TrackedProjects()), FromParity);
	}

	// Workflow edits that bring #111 back, each made on the real code-metrics.yml. They leave the fixtures in place, and the walk sees it.
	[Theory]
	[InlineData("removal above checkout")]
	[InlineData("removal with if: false")]
	[InlineData("removal with continue-on-error")]
	[InlineData("second checkout after removal")]
	public void Measured_AnEditThatKeepsTheFixtures_FindsThem(string mutant) => Assert.Contains(Measured(Mutated(mutant), TrackedProjects()), FromParity);

	// Edits the walk can't model: it fails, naming what it can't read.
	[Theory]
	[InlineData("removal with working-directory", "working-directory")]
	[InlineData("removal with shell: pwsh", "shell")]
	[InlineData("defaults on build", "defaults")]
	[InlineData("defaults on the workflow", "defaults")]
	[InlineData("cache step before the action", "actions/cache@")]
	[InlineData("checkout with a path", "path")]
	[InlineData("dir from an expression", "dir")]
	public void Measured_AnEditItCantModel_Fails(string mutant, string named)
	{
		var root = Mutated(mutant);

		var failure = Assert.ThrowsAny<Exception>(() => Measured(root, TrackedProjects()));
		Assert.Contains(named, failure.Message, StringComparison.Ordinal);
	}

	static bool FromParity(string path) => path.StartsWith(".github/scripts/parity/", StringComparison.Ordinal);

	// The real workflow with one edit, made on its parsed nodes. Each edit first finds what it changes, so a reworded workflow fails here
	// rather than leaving the edit undone.
	static YamlMappingNode Mutated(string mutant)
	{
		var root = Workflow();
		var build = Job(root);
		var steps = BuildSteps(root);
		var list = steps.Children.Cast<YamlMappingNode>().ToList();
		var removal = Assert.Single(list, step => Text(step, "name") == RemovalStep);
		var checkout = Assert.Single(list, step => Text(step, "uses").StartsWith(CheckoutPrefix, StringComparison.Ordinal));
		var action = Assert.Single(list, step => Text(step, "uses").StartsWith(ActionPrefix, StringComparison.Ordinal));
		var at = steps.Children.IndexOf(removal);
		Assert.True(steps.Children.IndexOf(checkout) < at && at < steps.Children.IndexOf(action), "the removal step isn't between checkout and the action");
		switch (mutant)
		{
			case "removal above checkout":
				steps.Children.RemoveAt(at);
				steps.Children.Insert(steps.Children.IndexOf(checkout), removal);
				break;
			case "removal with if: false":
				removal.Add("if", "false");
				break;
			case "removal with continue-on-error":
				removal.Add("continue-on-error", "true");
				break;
			case "second checkout after removal":
				steps.Children.Insert(at + 1, Map(("uses", Scalar(Text(checkout, "uses"))), ("with", Map(("persist-credentials", Scalar("false"))))));
				break;
			case "removal with working-directory":
				removal.Add("working-directory", "src");
				break;
			case "removal with shell: pwsh":
				removal.Add("shell", "pwsh");
				break;
			case "defaults on build":
				build.Add("defaults", Map(("run", Map(("working-directory", Scalar("src"))))));
				break;
			case "defaults on the workflow":
				root.Add("defaults", Map(("run", Map(("working-directory", Scalar("src"))))));
				break;
			case "cache step before the action":
				steps.Children.Insert(at + 1, Map(("uses", Scalar("actions/cache@v5")), ("with", Map(("path", Scalar("x")), ("key", Scalar("y"))))));
				break;
			case "checkout with a path":
				Assert.IsType<YamlMappingNode>(Child(checkout, "with")).Add("path", "repo");
				break;
			case "dir from an expression":
				var with = Assert.IsType<YamlMappingNode>(Child(action, "with"));
				Assert.Equal("${{ './' }}", Text(with, "dir"));
				with.Children[new YamlScalarNode("dir")] = Scalar("${{ github.workspace }}");
				break;
			default:
				Assert.Fail($"no mutant named {mutant}");
				break;
		}
		return root;
	}

	static YamlScalarNode Scalar(string value) => new(value);

	static YamlMappingNode Map(params (string Key, YamlNode Value)[] pairs)
	{
		var map = new YamlMappingNode();
		foreach (var (key, value) in pairs)
			map.Add(key, value);
		return map;
	}

	// The projects Auth0_Management.slnx lists, as forward-slash paths from the repository root.
	static SortedSet<string> SolutionProjects() =>
			new(XDocument.Load(Repo.Path("Auth0_Management.slnx")).Descendants("Project").Select(project => (string)project.Attribute("Path")!.Value.Replace('\\', '/')),
				StringComparer.Ordinal);

	// Every tracked project file, in any case, as the action's glob matches them.
	static List<string> TrackedProjects()
	{
		var start = new ProcessStartInfo("git") { WorkingDirectory = Repo.Root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
		foreach (var arg in new[] { "ls-files", "-z", "--", ":(icase)*.csproj", ":(icase)*.vbproj" })
			start.ArgumentList.Add(arg);
		using var git = Process.Start(start)!;
		var error = git.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
		var output = git.StandardOutput.ReadToEnd();
		git.WaitForExit();
		Assert.True(git.ExitCode == 0, $"git ls-files: {error.Result}");
		var files = output.Split('\0', StringSplitOptions.RemoveEmptyEntries).ToList();
		Assert.NotEmpty(files);
		return files;
	}

	// The project files the action finds after build's steps before it. The walk starts on an empty folder, and where it can't tell what a
	// step does it fails, or takes the reading that keeps the fixtures:
	// - actions/checkout writes the project files, and again at each later checkout, putting back any a step removed. It may take only
	//   persist-credentials: path, sparse-checkout and the rest change what it writes.
	// - any other uses: step fails the walk, since it can't say what that step does.
	// - defaults: on the workflow or on build, or a step with shell: or working-directory:, fails it: the walk runs bash -e at the root.
	// - a run: step with if: or continue-on-error: is skipped, since the walk can't evaluate the expression or know the step succeeded.
	//   ("Print manual run reason" has an if:, so an if: can't fail the walk.)
	// Then the action's dir, written as is or as a quoted string in an expression, is globbed for **/*.csproj and **/*.vbproj.
	static SortedSet<string> Measured(YamlMappingNode root, IEnumerable<string> projects)
	{
		var build = Job(root);
		if (Child(root, "defaults") is not null || Child(build, "defaults") is not null)
			Assert.Fail("code-metrics.yml sets defaults on the workflow or on build, which the walk doesn't model");
		var steps = BuildSteps(root).Children.Cast<YamlMappingNode>().ToList();
		var action = steps.FindIndex(step => Text(step, "uses").StartsWith(ActionPrefix, StringComparison.Ordinal));
		Assert.True(action >= 0, "build has no dotnet/samples metrics step");
		var folder = Directory.CreateTempSubdirectory("code-metrics.").FullName;
		try
		{
			foreach (var step in steps.Take(action))
			{
				var uses = Text(step, "uses");
				var name = Text(step, "name") is { Length: > 0 } named ? named : uses;
				if (uses.StartsWith(CheckoutPrefix, StringComparison.Ordinal))
				{
					var inputs = Child(step, "with") is YamlMappingNode with ? with.Children.Keys.Select(key => ((YamlScalarNode)key).Value!) : [];
					if (inputs.Except(["persist-credentials"]).ToList() is { Count: > 0 } other)
						Assert.Fail($"step '{name}' passes checkout {string.Join(", ", other)}, which the walk doesn't model");
					foreach (var project in projects)
					{
						var full = Path.Join(folder, project);
						Directory.CreateDirectory(Path.GetDirectoryName(full)!);
						File.WriteAllText(full, "");
					}
					continue;
				}
				if (uses != "")
					Assert.Fail($"step '{name}' runs {uses} before the metrics action, and the walk can't say what it does");
				foreach (var key in new[] { "shell", "working-directory" }.Where(key => Child(step, key) is not null))
					Assert.Fail($"step '{name}' sets {key}, and the walk runs bash -e at the root");
				if (Child(step, "if") is not null || Child(step, "continue-on-error") is not null)
					continue;
				if (Text(step, "run") is { Length: > 0 } run)
					Bash(folder, run);
			}

			var dir = Literal(Text(Child(steps[action], "with"), "dir"));
			if (dir.Contains("${{", StringComparison.Ordinal))
				Assert.Fail($"the action's dir is {dir}, an expression the walk can't evaluate");
			return new(Directory.EnumerateFiles(Path.GetFullPath(Path.Join(folder, dir)), "*", SearchOption.AllDirectories)
					.Where(file => file.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".vbproj", StringComparison.OrdinalIgnoreCase))
					.Select(file => Path.GetRelativePath(folder, file).Replace('\\', '/')), StringComparer.Ordinal);
		}
		finally
		{
			Directory.Delete(folder, true);
		}
	}

	static void Bash(string folder, string script)
	{
		var start = new ProcessStartInfo("bash", ["--noprofile", "--norc", "-e", "-c", script])
		{
			WorkingDirectory = folder,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
		};
		using var bash = Process.Start(start)!;
		var error = bash.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
		bash.StandardOutput.ReadToEnd();
		bash.WaitForExit();
		Assert.True(bash.ExitCode == 0, $"a step before the metrics action failed: {error.Result}");
	}

	// dir as the action gets it: written as is, or as a quoted string in an expression, ${{ './' }}.
	static string Literal(string value) => QuotedExpression().Match(value) is { Success: true } match ? match.Groups["text"].Value : value;

	[GeneratedRegex(@"^\$\{\{\s*'(?<text>[^']*)'\s*\}\}$")]
	private static partial Regex QuotedExpression();

	static YamlMappingNode Workflow()
	{
		var yaml = new YamlStream();
		yaml.Load(new StringReader(Repo.Workflow("code-metrics.yml")));
		return (YamlMappingNode)yaml.Documents[0].RootNode;
	}

	static YamlMappingNode Job(YamlMappingNode root) => Assert.IsType<YamlMappingNode>(Child(Child(root, "jobs"), "build"));

	static YamlSequenceNode BuildSteps(YamlMappingNode root) => Assert.IsType<YamlSequenceNode>(Child(Job(root), "steps"));

	static YamlNode? Child(YamlNode? node, string key) =>
			node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

	static string Text(YamlNode? node, string key) => Child(node, key) is YamlScalarNode scalar ? scalar.Value ?? "" : "";
}
