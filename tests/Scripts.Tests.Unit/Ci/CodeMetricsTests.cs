using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using YamlDotNet.RepresentationModel;

namespace Baseline.Tests;

// Issue #111: code-metrics' action measures every *.csproj and *.vbproj under its dir, and the parity fixtures under .github/scripts/parity
// hold deliberately invalid ones, which crashed its first run. The tests walk build's steps up to the action on an empty folder, as the
// runner would: each actions/checkout writes the repository's tracked project files, and every run: step runs with bash -e in a cleared
// environment. Then they list what the action would find. That has to be the solution's projects, no more: a fixture measured again,
// wherever it's added, fails here. A step the walk can't be sure of (if:, continue-on-error: or an expression in env:) still runs, and
// must leave the files as they were; anything else the walk can't model fails it (#119's reviews, Mal).
// Since #96 the action is no uses: step. build checks it out from dotnet/samples, builds its image, removes the checkout, and runs the
// image with docker run on a read-only copy of the whole workspace less .git (#143), in the step whose id is dotnet-code-metrics. The walk
// goes up to that step, and measures every project file in the folder, so a project the action's checkout leaves behind is measured too.
public partial class CodeMetricsTests
{
	const string MetricsStepId = "dotnet-code-metrics";
	const string CheckoutPrefix = "actions/checkout@";
	const string ActionCheckoutRemoval = "Remove the metrics action's checkout";

	// The project file the walk writes under the path of a checkout of another repository, standing for that repository's projects.
	const string ThirdPartyProject = "github-actions/DotNet.GitHubAction/DotNet.GitHubAction/DotNet.GitHubAction.csproj";
	const string RemovalStep = "Remove the parity fixtures";
	const string RemovalLine = "rm -rf -- .github/scripts/parity";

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

	// With the checkouts but none of the run: steps before the action, the parity fixtures are measured, as they were on run 46501137667.
	[Fact]
	public void Measured_WithOnlyTheCheckoutBeforeTheAction_FindsTheParityFixtures()
	{
		var root = Workflow();
		var steps = BuildSteps(root);
		var runs = steps.Children.Cast<YamlMappingNode>().TakeWhile(step => Text(step, "id") != MetricsStepId).Where(step => Text(step, "run") != "").ToList();
		Assert.Contains(runs, step => Text(step, "name") == RemovalStep);
		foreach (var step in runs)
			steps.Children.Remove(step);

		Assert.Contains(Measured(root, TrackedProjects()), FromParity);
	}

	// A removal through $GITHUB_WORKSPACE removes the walk folder's fixtures, as it removes the checkout's on the runner, and never the
	// test host's: the walk sets GITHUB_WORKSPACE to its own folder.
	[Fact]
	public void Measured_ARemovalThroughGitHubWorkspace_RemovesTheFixtures() =>
			Assert.Equal(SolutionProjects(), Measured(Mutated("removal through GITHUB_WORKSPACE"), TrackedProjects()));

	// Without the step that removes it, the metrics action's checkout stays in the workspace, and the action measures its projects.
	[Fact]
	public void Measured_TheMetricsActionsCheckoutLeftInPlace_IsFound() =>
			Assert.Contains("code-metrics-action/" + ThirdPartyProject, Measured(Mutated("action checkout left in place"), TrackedProjects()));

	// Workflow edits that bring #111 back, each made on the real code-metrics.yml. They leave the fixtures in place, and the walk sees it.
	[Theory]
	[InlineData("removal above checkout")]
	[InlineData("second checkout after removal")]
	[InlineData("removal gated on a step env")]
	[InlineData("removal skipped under CI")]
	public void Measured_AnEditThatKeepsTheFixtures_FindsThem(string mutant) => Assert.Contains(Measured(Mutated(mutant), TrackedProjects()), FromParity);

	// Edits the walk can't model: it fails, naming what it can't read.
	[Theory]
	[InlineData("removal with working-directory", "working-directory")]
	[InlineData("removal with shell: pwsh", "shell")]
	[InlineData("defaults on build", "defaults")]
	[InlineData("defaults on the workflow", "defaults")]
	[InlineData("env on build", "env:")]
	[InlineData("env on the workflow", "env:")]
	[InlineData("cache step before the action", "actions/cache@")]
	[InlineData("checkout with a path", "path")]
	[InlineData("action checkout without a path", "'Check out the metrics action' checks out dotnet/samples with no path")]
	[InlineData("action checkout with a path outside the workspace", "'Check out the metrics action' checks out dotnet/samples outside")]
	[InlineData("docker run before the metrics step", "'Start a container' failed")]
	[InlineData("removal with if: false", "if:")]
	[InlineData("removal with continue-on-error", "continue-on-error:")]
	[InlineData("removal with an expression in env", "env:")]
	[InlineData("re-add with if: always()", "if:")]
	[InlineData("git checkout re-add with continue-on-error", "'Put the fixtures back' failed")]
	[InlineData("a step reading an unset variable", "'Read RUNNER_TEMP' failed")]
	[InlineData("sudo before the action", "'Root step' runs sudo")]
	[InlineData("a step setting GITHUB_ENV", "'Set KEEP' writes GITHUB_ENV")]
	[InlineData("checkout with if: false", "'Checkout' has if:")]
	[InlineData("checkout with continue-on-error", "'Checkout' has continue-on-error:")]
	[InlineData("removal gated on an expression in run", "'Remove the parity fixtures' has an expression in run:")]
	public void Measured_AnEditItCantModel_Fails(string mutant, string named)
	{
		var root = Mutated(mutant);

		var failure = Assert.ThrowsAny<Exception>(() => Measured(root, TrackedProjects()));
		Assert.Contains(named, failure.Message, StringComparison.Ordinal);
	}

	// A step's environment holds only the variables the walk sets and its own env:, so what it reads (CI, GITHUB_WORKSPACE, HOME, the
	// runner's files) is the same on a dev machine and in CI, and none of it points into the test host's checkout. This matches the
	// runner for those variables; it isn't a boundary, and a step could still read the test host's environment from /proc.
	[Fact]
	public void Bash_GivesAStepOnlyTheWalksEnvironment()
	{
		var folder = Directory.CreateTempSubdirectory("code-metrics.").FullName;
		try
		{
			var output = Bash(folder, "env -0", new() { ["STEP_VALUE"] = "from the step" }, "env");
			var seen = output.Split('\0', StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Split('=', 2))
					.ToDictionary(pair => pair[0], pair => pair.Length > 1 ? pair[1] : "");
			string[] allowed = ["PATH", "HOME", "GITHUB_WORKSPACE", "CI", "GITHUB_ACTIONS", "GIT_CEILING_DIRECTORIES", .. RunnerFiles, "STEP_VALUE",
				"PWD", "SHLVL", "OLDPWD", "_"];

			Assert.Empty(seen.Keys.Except(allowed));
			Assert.Equal(folder, seen["GITHUB_WORKSPACE"]);
			Assert.Equal("true", seen["CI"]);
			Assert.Equal("true", seen["GITHUB_ACTIONS"]);
			Assert.Equal(Path.GetDirectoryName(folder), seen["GIT_CEILING_DIRECTORIES"]);
			Assert.Equal("from the step", seen["STEP_VALUE"]);
			foreach (var key in RunnerFiles.Append("HOME"))
			{
				Assert.False(seen[key].StartsWith(folder, StringComparison.Ordinal), $"{key} is inside the walk folder");
				Assert.False(Path.Exists(seen[key]), $"Bash left its {key} behind");
			}
		}
		finally
		{
			Directory.Delete(folder, true);
		}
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
		var checkout = Assert.Single(list, step => Text(step, "uses").StartsWith(CheckoutPrefix, StringComparison.Ordinal) && Child(Child(step, "with"), "repository") is null);
		var actionCheckout = Assert.Single(list, step => Text(Child(step, "with"), "repository") == "dotnet/samples");
		var action = Assert.Single(list, step => Text(step, "id") == MetricsStepId);
		var at = steps.Children.IndexOf(removal);
		Assert.True(steps.Children.IndexOf(checkout) < at && at < steps.Children.IndexOf(action), "the removal step isn't between checkout and the action");
		var line = Text(removal, "run");
		Assert.Contains(RemovalLine, line, StringComparison.Ordinal);
		void Rewrite(string replacement) => removal.Children[new YamlScalarNode("run")] = Scalar(line.Replace(RemovalLine, replacement, StringComparison.Ordinal));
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
			case "env on build":
				build.Add("env", Map(("KEEP", Scalar("1"))));
				break;
			case "env on the workflow":
				root.Add("env", Map(("KEEP", Scalar("1"))));
				break;
			case "cache step before the action":
				steps.Children.Insert(at + 1, Map(("uses", Scalar("actions/cache@v5")), ("with", Map(("path", Scalar("x")), ("key", Scalar("y"))))));
				break;
			case "checkout with a path":
				Assert.IsType<YamlMappingNode>(Child(checkout, "with")).Add("path", "repo");
				break;
			case "action checkout left in place":
				Assert.True(steps.Children.Remove(Assert.Single(list, step => Text(step, "name") == ActionCheckoutRemoval)));
				break;
			case "action checkout without a path":
				Assert.True(Assert.IsType<YamlMappingNode>(Child(actionCheckout, "with")).Children.Remove(new YamlScalarNode("path")));
				break;
			case "action checkout with a path outside the workspace":
				Assert.IsType<YamlMappingNode>(Child(actionCheckout, "with")).Children[new YamlScalarNode("path")] = Scalar("../code-metrics-action");
				break;
			case "docker run before the metrics step":
				steps.Children.Insert(at + 1, Map(("name", Scalar("Start a container")), ("run", Scalar("docker run --rm -v \"$GITHUB_WORKSPACE:/w\" busybox true"))));
				break;
			case "removal with an expression in env":
				removal.Add("env", Map(("X", Scalar("${{ github.ref }}"))));
				break;
			case "re-add with if: always()":
				steps.Children.Insert(at + 1, Map(("name", Scalar("Put the fixtures back")), ("if", Scalar("always()")),
						("run", Scalar("mkdir -p .github/scripts/parity/x && touch .github/scripts/parity/x/X.csproj"))));
				break;
			case "git checkout re-add with continue-on-error":
				steps.Children.Insert(at + 1, Map(("name", Scalar("Put the fixtures back")), ("continue-on-error", Scalar("true")),
						("run", Scalar("git checkout -- .github/scripts/parity"))));
				break;
			case "removal gated on a step env":
				removal.Add("env", Map(("KEEP", Scalar("1"))));
				Rewrite("if [ -z \"${KEEP:-}\" ]; then rm -rf -- .github/scripts/parity; fi");
				break;
			case "removal skipped under CI":
				Rewrite("if [ \"${CI:-}\" != true ]; then rm -rf -- .github/scripts/parity; fi");
				break;
			// The walk runs bash -u, so an unset variable fails the step before it can turn a path into "/" (River). Only echo it: a
			// mutant never removes, moves or redirects through an unset variable.
			case "a step reading an unset variable":
				steps.Children.Insert(at + 1, Map(("name", Scalar("Read RUNNER_TEMP")), ("run", Scalar("echo \"$RUNNER_TEMP\""))));
				break;
			case "sudo before the action":
				steps.Children.Insert(at + 1, Map(("name", Scalar("Root step")), ("run", Scalar("sudo --version"))));
				break;
			case "a step setting GITHUB_ENV":
				steps.Children.Insert(at, Map(("name", Scalar("Set KEEP")), ("run", Scalar("echo KEEP=1 >> \"$GITHUB_ENV\""))));
				break;
			// On the runner a skipped or failed checkout leaves the action no projects to measure, while the walk would write them (#119, Copilot).
			case "checkout with if: false":
				checkout.Add("if", "false");
				break;
			case "checkout with continue-on-error":
				checkout.Add("continue-on-error", "true");
				break;
			// The walk would pass ${{ github.event_name }} to bash as its raw text and remove the fixtures; a manual run on the runner
			// wouldn't (#119, Copilot).
			case "removal gated on an expression in run":
				Rewrite("if [ '${{ github.event_name }}' != 'workflow_dispatch' ]; then rm -rf -- .github/scripts/parity; fi");
				break;
			case "removal through GITHUB_WORKSPACE":
				Rewrite("rm -rf -- \"$GITHUB_WORKSPACE/.github/scripts/parity\"");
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
	// step does it fails:
	// - env: or defaults: on the workflow or on build fails it, since the walk gives a step only its own env:.
	// - actions/checkout writes the project files, and again at each later checkout, putting back any a step removed. It may take only
	//   persist-credentials: path, sparse-checkout and the rest change what it writes. A checkout with if: or continue-on-error: fails
	//   the walk, since on the runner it may write nothing.
	// - a checkout of another repository (with: repository:) writes ThirdPartyProject under its path:, which it must have, inside the
	//   folder and without an expression. It may take only repository, ref, path, sparse-checkout and persist-credentials.
	// - any other uses: step fails the walk, since it can't say what that step does.
	// - a step with shell: or working-directory: fails it: the walk runs bash at the root.
	// - every run: step runs, and must exit 0, even under continue-on-error: the walk can't know what a failed step did on the runner.
	//   It runs with bash -e -u -o pipefail in the environment Bash gives it, below, plus the step's env: values as written, an
	//   expression as its raw text. A run: script with an expression in it fails the walk before it runs. A step that runs sudo, or writes GITHUB_ENV or GITHUB_PATH, fails the walk.
	// - a step the walk can't be sure of, one with if:, continue-on-error: or an expression in env:, must leave every file and folder
	//   as it found them. ("Print manual run reason" has an if: and an expression in env:, and only echoes.)
	// - docker is a stub (DockerStub): docker build does nothing, and any other docker command fails the step.
	// Then the whole folder, the workspace the container gets, is globbed for **/*.csproj and **/*.vbproj.
	// Accepted residual: a step that branches on a runner variable the walk doesn't set (RUNNER_OS, GITHUB_REF, ...) can still act
	// differently on the runner. The walk guards against an accidental regression; a reviewer reads a deliberate one in the diff.
	static SortedSet<string> Measured(YamlMappingNode root, IEnumerable<string> projects)
	{
		var build = Job(root);
		foreach (var key in new[] { "env", "defaults" }.Where(key => Child(root, key) is not null || Child(build, key) is not null))
			Assert.Fail($"code-metrics.yml sets {key}: on the workflow or on build, which the walk doesn't model");
		var steps = BuildSteps(root).Children.Cast<YamlMappingNode>().ToList();
		var action = steps.FindIndex(step => Text(step, "id") == MetricsStepId);
		Assert.True(action >= 0, $"build has no {MetricsStepId} step");
		var folder = Directory.CreateTempSubdirectory("code-metrics.").FullName;
		try
		{
			foreach (var step in steps.Take(action))
			{
				var uses = Text(step, "uses");
				var name = Text(step, "name") is { Length: > 0 } named ? named : uses;
				if (uses.StartsWith(CheckoutPrefix, StringComparison.Ordinal))
				{
					foreach (var key in new[] { "if", "continue-on-error" }.Where(key => Child(step, key) is not null))
						Assert.Fail($"step '{name}' has {key}: on checkout, and the walk always writes the project files");
					var inputs = Child(step, "with") is YamlMappingNode with ? with.Children.Keys.Select(key => ((YamlScalarNode)key).Value!).ToList() : [];
					if (Text(Child(step, "with"), "repository") is { Length: > 0 } repository)
					{
						if (inputs.Except(["repository", "ref", "path", "sparse-checkout", "persist-credentials"]).ToList() is { Count: > 0 } passed)
							Assert.Fail($"step '{name}' passes checkout {string.Join(", ", passed)}, which the walk doesn't model");
						if (Text(Child(step, "with"), "path") is not { Length: > 0 } path)
							Assert.Fail($"step '{name}' checks out {repository} with no path, over the repository's own files");
						else
						{
							var into = Path.GetFullPath(Path.Join(folder, path));
							if (!into.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal) || path.Contains("${{", StringComparison.Ordinal))
								Assert.Fail($"step '{name}' checks out {repository} outside the workspace, at {path}");
							var planted = Path.Join(into, ThirdPartyProject);
							Directory.CreateDirectory(Path.GetDirectoryName(planted)!);
							File.WriteAllText(planted, "");
						}
						continue;
					}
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
				if (Text(step, "run") is not { Length: > 0 } run)
					continue;
				if (run.Contains("${{", StringComparison.Ordinal))
					Assert.Fail($"step '{name}' has an expression in run:, which the runner evaluates and the walk can't");

				var env = Child(step, "env") is YamlMappingNode map
						? map.Children.ToDictionary(pair => ((YamlScalarNode)pair.Key).Value!, pair => pair.Value is YamlScalarNode value ? value.Value ?? "" : "")
						: [];
				var unsure = new[] { "if", "continue-on-error" }.Where(key => Child(step, key) is not null).Select(key => $"{key}:").ToList();
				if (env.Values.Any(value => value.Contains("${{", StringComparison.Ordinal)))
					unsure.Add("env: with an expression");
				var before = Entries(folder);
				Bash(folder, run, env, name);
				if (unsure.Count > 0 && !before.SetEquals(Entries(folder)))
					Assert.Fail($"step '{name}' changed the files, and has {string.Join(", ", unsure)}, so the walk can't tell what it does on the runner");
			}

			return new(Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
					.Where(file => file.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".vbproj", StringComparison.OrdinalIgnoreCase))
					.Select(file => Path.GetRelativePath(folder, file).Replace('\\', '/')), StringComparer.Ordinal);
		}
		finally
		{
			Directory.Delete(folder, true);
		}
	}

	// Every file and folder under the walk folder.
	static HashSet<string> Entries(string folder) => [.. Directory.EnumerateFileSystemEntries(folder, "*", SearchOption.AllDirectories)];

	// The runner's command files, each an empty file of the step's own, outside the walk folder. RUNNER_TEMP is left unset on purpose: a
	// step that reads it fails under -u, and so shows a gap in the walk rather than using a made-up folder.
	static readonly string[] RunnerFiles = ["GITHUB_ENV", "GITHUB_OUTPUT", "GITHUB_PATH", "GITHUB_STEP_SUMMARY", "GITHUB_STATE"];

	// Runs a step's script with bash -e -u -o pipefail in the walk folder, and returns what it prints. -u fails a step on an unset
	// variable, so "$UNSET/"* can't become "/"* (River). The environment is cleared, then holds only PATH (the host's, so bash and git
	// resolve), a HOME of its own and the runner's command files (RunnerFiles), both outside the walk folder and deleted afterwards,
	// GITHUB_WORKSPACE (the walk folder), CI and GITHUB_ACTIONS as the runner sets them, GIT_CEILING_DIRECTORIES (the walk folder's
	// parent, so git finds no enclosing repository), and the step's own env:. That matches the runner for the variables the walk sets; it
	// isn't a boundary, since a step could still read the test host's environment from /proc.
	// The step fails the walk, naming it, if it runs sudo, exits non-zero, or writes GITHUB_ENV or GITHUB_PATH, which would change later
	// steps on the runner in a way the walk doesn't model.
	static string Bash(string folder, string script, Dictionary<string, string> env, string name)
	{
		if (Sudo().IsMatch(script))
			Assert.Fail($"step '{name}' runs sudo, which the walk won't run");
		var runner = Directory.CreateTempSubdirectory("code-metrics-runner.").FullName;
		try
		{
			var start = new ProcessStartInfo("bash", ["--noprofile", "--norc", "-e", "-u", "-o", "pipefail", "-c", script])
			{
				WorkingDirectory = folder,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
			};
			var path = Environment.GetEnvironmentVariable("PATH") ?? "";
			var stubs = Directory.CreateDirectory(Path.Join(runner, "bin")).FullName;
			File.WriteAllText(Path.Join(stubs, "docker"), DockerStub);
			if (!OperatingSystem.IsWindows())
				File.SetUnixFileMode(Path.Join(stubs, "docker"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
			start.Environment.Clear();
			start.Environment["PATH"] = $"{stubs}{Path.PathSeparator}{path}";
			start.Environment["HOME"] = Directory.CreateDirectory(Path.Join(runner, "home")).FullName;
			foreach (var file in RunnerFiles)
			{
				start.Environment[file] = Path.Join(runner, file);
				File.WriteAllText(Path.Join(runner, file), "");
			}
			start.Environment["GITHUB_WORKSPACE"] = folder;
			start.Environment["CI"] = "true";
			start.Environment["GITHUB_ACTIONS"] = "true";
			start.Environment["GIT_CEILING_DIRECTORIES"] = Path.GetDirectoryName(folder);
			foreach (var (key, value) in env)
				start.Environment[key] = value;
			using var bash = Process.Start(start)!;
			var error = bash.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
			var output = bash.StandardOutput.ReadToEnd();
			bash.WaitForExit();
			Assert.True(bash.ExitCode == 0, $"step '{name}' failed in the walk (exit {bash.ExitCode}): {error.Result}");
			foreach (var file in new[] { "GITHUB_ENV", "GITHUB_PATH" }.Where(file => File.Exists(Path.Join(runner, file)) && new FileInfo(Path.Join(runner, file)).Length > 0))
				Assert.Fail($"step '{name}' writes {file}, which changes later steps in a way the walk doesn't model");
			return output;
		}
		finally
		{
			Directory.Delete(runner, true);
		}
	}

	// docker, as the walk runs it: docker build exits 0 and does nothing, as it changes no file in the workspace; any other docker command
	// fails the step, since a container could change the workspace in a way the walk can't see.
	const string DockerStub = """
		#!/bin/sh
		if [ "${1:-}" = build ]; then exit 0; fi
		echo "the walk runs docker build only, not docker $*" >&2
		exit 1

		""";

	[GeneratedRegex(@"(?<![\w-])sudo(?![\w-])")]
	private static partial Regex Sudo();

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
