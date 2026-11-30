using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using YamlDotNet.RepresentationModel;

namespace Baseline.Tests;

// Issue #111: code-metrics' action measures every *.csproj and *.vbproj under its dir, and the parity fixtures under .github/scripts/parity
// hold deliberately invalid ones, which crashed its first run. The tests run build's steps before the action, as bash runs them, on a
// copy of the repository's tracked project files, then list what the action would find. That has to be the solution's projects, no more:
// a fixture measured again, wherever it's added, fails here.
public partial class CodeMetricsTests
{
	const string ActionPrefix = "dotnet/samples/github-actions/DotNet.GitHubAction@";

	[Fact]
	public void Build_MeasuresOnlyTheSolutionsProjects() =>
			Assert.Equal(SolutionProjects(), Measured(Build(Repo.Workflow("code-metrics.yml")), TrackedProjects()));

	// A project file the solution doesn't list, outside the parity folder, is measured too, so the test above fails on it.
	[Theory]
	[InlineData("tests/Fixtures/Bad/Bad.csproj")]
	[InlineData("docs/samples/Sample.vbproj")]
	[InlineData(".github/scripts/other/App.CSPROJ")]
	public void Measured_AProjectOutsideTheSolution_IsFound(string planted)
	{
		var measured = Measured(Build(Repo.Workflow("code-metrics.yml")), [.. TrackedProjects(), planted]);

		Assert.Contains(planted, measured);
		Assert.NotEqual(SolutionProjects(), measured);
	}

	// Without build's steps before the action, the parity fixtures are measured, as they were on run 46501137667.
	[Fact]
	public void Measured_WithoutTheStepsBeforeTheAction_FindsTheParityFixtures()
	{
		var build = Build(Repo.Workflow("code-metrics.yml"));
		var action = build.FindIndex(step => Text(step, "uses").StartsWith(ActionPrefix, StringComparison.Ordinal));
		var measured = Measured([.. build.Skip(action)], TrackedProjects());

		Assert.Contains(measured, path => path.StartsWith(".github/scripts/parity/", StringComparison.Ordinal));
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

	// The project files the action finds after build's steps before it run: in a folder holding the given project files, each step's run:
	// runs with bash -e, as a step with no shell: runs on Linux, then the action's dir is globbed for **/*.csproj and **/*.vbproj.
	static SortedSet<string> Measured(List<YamlMappingNode> build, IEnumerable<string> projects)
	{
		var action = build.FindIndex(step => Text(step, "uses").StartsWith(ActionPrefix, StringComparison.Ordinal));
		Assert.True(action >= 0, "build has no dotnet/samples metrics step");
		var folder = Directory.CreateTempSubdirectory("code-metrics.").FullName;
		try
		{
			foreach (var project in projects)
			{
				var full = Path.Join(folder, project);
				Directory.CreateDirectory(Path.GetDirectoryName(full)!);
				File.WriteAllText(full, "");
			}
			foreach (var run in build.Take(action).Select(step => Text(step, "run")).Where(run => run != ""))
				Bash(folder, run);

			var dir = Path.GetFullPath(Path.Join(folder, Literal(Text(Child(build[action], "with"), "dir"))));
			return new(Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)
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

	static List<YamlMappingNode> Build(string workflow)
	{
		var yaml = new YamlStream();
		yaml.Load(new StringReader(workflow));
		var build = Child(Child(yaml.Documents[0].RootNode, "jobs"), "build");
		return Child(build, "steps") is YamlSequenceNode steps ? [.. steps.Children.Cast<YamlMappingNode>()] : [];
	}

	static YamlNode? Child(YamlNode? node, string key) =>
			node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

	static string Text(YamlNode? node, string key) => Child(node, key) is YamlScalarNode scalar ? scalar.Value ?? "" : "";
}
