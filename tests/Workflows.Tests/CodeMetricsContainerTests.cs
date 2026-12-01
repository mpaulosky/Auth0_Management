using Workflows.Tests.Support;

namespace Workflows.Tests;

// code-metrics.yml's ".NET code metrics" step (#96, #143 River). The metrics container runs third-party code as the runner's user. When it
// had the workspace read-write, .git included, it could plant a core.fsmonitor in .git/config, and actions/checkout's post step runs
// git submodule foreach --recursive on the host, which runs that hook with the step's environment: ACTIONS_RUNTIME_TOKEN and the docker
// group. So the container gets a copy of the checkout without .git, read-only, an empty folder to write CODE_METRICS.md into, and the
// output file, and nothing else it can write.
//
// Each case runs the step's own script with Steps.RunStep and the PlantingDocker fake, which writes to every mount not marked readonly as
// a hostile container would, a fsmonitor hook into each folder's .git/config. Then it runs what checkout's post step runs, git
// submodule foreach --recursive, in the workspace with a runtime token in its environment, and checks the hook never ran.
// EnvironmentSecretsTests.CodeMetrics_Metrics_* pins the docker run options themselves.
public class CodeMetricsContainerTests
{
	static readonly TimeSpan Deadline = TimeSpan.FromSeconds(20);
	const string Token = "fake-runtime-token";

	// The lines of the docker run that each mutant changes. A reworded step fails the mutant cases, not a silent no-op.
	const string ReportMount = "--mount type=bind,src=\"$report\",dst=/github/report \\";
	const string SourceMount = "--mount type=bind,src=\"$source\",dst=/github/report/workspace,readonly \\";

	[Fact]
	public void Metrics_GivesTheContainerNoWritableMountButTheReportFolderAndOutputFile()
	{
		using var run = Run(WorkflowFiles.Step("code-metrics.yml", "dotnet-code-metrics"));

		Assert.True(run.Result.ExitCode == 0, run.Result.Stdout + run.Result.Stderr);
		Assert.False(File.Exists(run.Planted), $"the planted fsmonitor ran on the host: {(File.Exists(run.Planted) ? File.ReadAllText(run.Planted) : "")}");
		var writable = File.ReadAllLines(run.Mounts);
		Assert.Equal(2, writable.Length);
		Assert.Equal(Path.Combine(run.Temp, "code-metrics-report"), writable[0]);
		Assert.StartsWith(Path.Combine(run.Temp, "code-metrics-output."), writable[1], StringComparison.Ordinal);
		Assert.True(File.Exists(writable[1]), "the output mount isn't a file");
		Assert.DoesNotContain("fsmonitor", File.ReadAllText(Path.Combine(run.Workspace, ".git", "config")), StringComparison.Ordinal);

		var source = Path.Combine(run.Temp, "code-metrics-source");
		Assert.True(File.Exists(Path.Combine(source, "src", "App", "App.csproj")), "the copy lacks the checkout's project");
		Assert.True(File.Exists(Path.Combine(source, ".github", "workflows", "ci.yml")), "the copy lacks .github");
		Assert.False(Path.Exists(Path.Combine(source, ".git")), "the copy holds .git");
	}

	// Edits that hand the container something the host uses later. Each is made on the step's real run, and the case fails without it:
	// River's escape comes back with the workspace mounted read-write, and the copy is written to without readonly.
	[Theory]
	[InlineData("workspace mounted read-write")]
	[InlineData("copy mounted without readonly")]
	public void Metrics_AnEditThatGivesTheContainerMore_IsFound(string mutant)
	{
		var step = WorkflowFiles.Step("code-metrics.yml", "dotnet-code-metrics");
		Assert.Contains(ReportMount, step.Run, StringComparison.Ordinal);
		Assert.Contains(SourceMount, step.Run, StringComparison.Ordinal);
		var mutated = mutant switch
		{
			"workspace mounted read-write" => step.Run.Replace(ReportMount,
				ReportMount + "\n  --mount type=bind,src=\"$GITHUB_WORKSPACE\",dst=/github/workspace \\", StringComparison.Ordinal),
			"copy mounted without readonly" => step.Run.Replace(SourceMount, SourceMount.Replace(",readonly", "", StringComparison.Ordinal),
				StringComparison.Ordinal),
			_ => throw new ArgumentException($"no mutant named {mutant}", nameof(mutant)),
		};

		using var run = Run(step with { Run = mutated });

		Assert.True(run.Result.ExitCode == 0, run.Result.Stdout + run.Result.Stderr);
		var writable = File.ReadAllLines(run.Mounts);
		if (mutant == "workspace mounted read-write")
		{
			Assert.Contains(run.Workspace, writable);
			Assert.Contains($"ACTIONS_RUNTIME_TOKEN={Token}", File.ReadAllText(run.Planted), StringComparison.Ordinal);
		}
		else
			Assert.Contains(Path.Combine(run.Temp, "code-metrics-source"), writable);
	}

	sealed record Outcome(ProcessResult Result, string Workspace, string Temp, string Mounts, string Planted) : IDisposable
	{
		public required TempFolder Folder { get; init; }

		public void Dispose() => Folder.Dispose();
	}

	// Runs step on a checkout with a project and a workflow in it, then git submodule foreach --recursive there, as checkout's post step
	// does, holding a runtime token. The temp folder is the test's, so a case that fails leaves nothing behind once it's disposed.
	static Outcome Run(WorkflowStep step)
	{
		var folder = new TempFolder();
		var workspace = folder.Folder("workspace");
		var temp = folder.Folder("temp");
		var git = GitEnvironment.Isolated(folder.Folder("home"));
		Directory.CreateDirectory(Path.Combine(workspace, "src", "App"));
		File.WriteAllText(Path.Combine(workspace, "src", "App", "App.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />\n");
		Directory.CreateDirectory(Path.Combine(workspace, ".github", "workflows"));
		File.WriteAllText(Path.Combine(workspace, ".github", "workflows", "ci.yml"), "name: ci\n");
		foreach (var args in (string[][])[["init", "-q"], ["add", "-A"], ["commit", "-q", "-m", "init"]])
			Assert.Equal(0, Processes.Run("git", args, git, workingDirectory: workspace).ExitCode);

		var mounts = folder.File("mounts.log");
		var planted = folder.File("planted.log");
		var result = Steps.RunStep(step, new Dictionary<string, string>
		{
			["PATH"] = Fakes.OnPath("PlantingDocker"),
			["GITHUB_WORKSPACE"] = workspace,
			["RUNNER_TEMP"] = temp,
			["GITHUB_OUTPUT"] = folder.File("github-output"),
			["OWNER"] = "owner",
			["REPOSITORY"] = "owner/repo",
			["BRANCH"] = "refs/heads/main",
			["MOUNT_LOG"] = mounts,
			["PLANTED_LOG"] = planted,
		}, workingDirectory: workspace, deadline: Deadline);

		var post = new Dictionary<string, string>(git) { ["ACTIONS_RUNTIME_TOKEN"] = Token };
		Processes.Run("git", ["submodule", "foreach", "--recursive", "true"], post, workingDirectory: workspace, deadline: Deadline);

		if (!File.Exists(mounts))
			File.WriteAllText(mounts, "");
		return new Outcome(result, workspace, temp, mounts, planted) { Folder = folder };
	}
}
