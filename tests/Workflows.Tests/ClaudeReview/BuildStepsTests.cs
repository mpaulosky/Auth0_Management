using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// The review job's build of the base's claude_review_steps.cs (#7): "Take the base's SDK pin" and "Build the base's review steps", which
// take the script and global.json from the event's base commit, never the PR's head the job checked out, and the steps that run the dll.
// Each runs as the workflow runs it, with bash -e -o pipefail -c, in a real git repo whose HEAD is a PR commit on top of a base commit.
// dotnet is the checked-in Fakes/BuildingDotnet: its build copies the .cs to the dll, and running the dll prints it.
public partial class BuildStepsTests
{
	const string Script = ".github/scripts/claude_review_steps.cs";

	static Dictionary<string, string?> Files(string copy, bool globalJson = true) => new()
	{
		[Script] = $"{copy} copy\n",
		["global.json"] = globalJson ? $"{{\"sdk\": \"{copy}\"}}\n" : null,
	};

	/// <summary>A git repo whose HEAD, checked out, is a PR commit on a base commit, as the review job's checkout of the PR's head.</summary>
	sealed class PrRepo : IDisposable
	{
		readonly TempFolder scratch = new();
		readonly Dictionary<string, string> env;

		public PrRepo(Dictionary<string, string?>? @base, Dictionary<string, string?>? pr)
		{
			Path = scratch.Folder("repo");
			RunnerTemp = scratch.Folder("runner-temp");
			env = GitEnvironment.Isolated(scratch.Folder("home"));
			Git("init", "-q", "-b", "main");
			Base = Commit(@base, "base");
			Git("checkout", "-q", "-b", "pr");
			Commit(pr, "pr");
		}

		public string Path { get; }

		public string RunnerTemp { get; }

		public string Base { get; }

		string Git(params string[] args)
		{
			var done = Processes.Run("git", args, env, workingDirectory: Path);
			Assert.True(done.ExitCode == 0, $"git {string.Join(' ', args)}: {done.Stderr}");
			return done.Stdout.Trim();
		}

		/// <summary>Commits files (repo-relative path: text, null leaving it out); with none, a README, so there is a commit all the same.</summary>
		string Commit(Dictionary<string, string?>? files, string message)
		{
			foreach (var (name, content) in files ?? new() { ["README"] = message })
			{
				if (content is null)
					continue;
				var path = System.IO.Path.Combine(Path, name);
				Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
				File.WriteAllText(path, content);
			}
			Git("add", "-A");
			Git("commit", "-q", "--allow-empty", "-m", message);
			return Git("rev-parse", "HEAD");
		}

		public ProcessResult Run(string step, bool failBuild = false)
		{
			var stepEnv = new Dictionary<string, string>
			{
				["PATH"] = Fakes.OnPath("BuildingDotnet"),
				["RUNNER_TEMP"] = RunnerTemp,
				["GITHUB_OUTPUT"] = System.IO.Path.Combine(RunnerTemp, "output"),
				["BASE_SHA"] = Base,
			};
			if (failBuild)
				stepEnv["FAIL_BUILD"] = "1";
			return Steps.RunStep(WorkflowFiles.Step("claude-review.yml", "review", step), stepEnv, workingDirectory: Path);
		}

		public string Dll => System.IO.Path.Combine(RunnerTemp, "claude-review-steps", "out", "claude_review_steps.dll");

		public string Output => File.Exists(System.IO.Path.Combine(RunnerTemp, "output")) ? File.ReadAllText(System.IO.Path.Combine(RunnerTemp, "output")) : "";

		public void Dispose() => scratch.Dispose();
	}

	[Fact]
	public void BuildStep_BuildsTheBasesScriptNotThePrs()
	{
		using var repo = new PrRepo(Files("base"), Files("pr"));

		var done = repo.Run("Build the base's review steps");

		Assert.True(done.ExitCode == 0, done.Stderr + done.Stdout);
		Assert.Equal("ran from the base copy\n", File.ReadAllText(repo.Dll));
		Assert.Equal("{\"sdk\": \"base\"}\n", File.ReadAllText(Path.Combine(repo.RunnerTemp, "claude-review-steps", "global.json")));
	}

	[Fact]
	public void BuildStep_ABaseWithNoScriptYet_WarnsAndLeavesNoDll()
	{
		using var repo = new PrRepo(null, Files("pr"));

		var done = repo.Run("Build the base's review steps");

		Assert.Equal(0, done.ExitCode);
		Assert.StartsWith("::warning::The base has no .github/scripts/claude_review_steps.cs yet", done.Stdout, StringComparison.Ordinal);
		Assert.False(File.Exists(repo.Dll));
	}

	[Fact]
	public void BuildStep_ABaseScriptWithNoGlobalJson_FailsTheJob()
	{
		using var repo = new PrRepo(Files("base", globalJson: false), Files("pr"));

		var done = repo.Run("Build the base's review steps");

		Assert.Equal(1, done.ExitCode);
		Assert.StartsWith("::error::The base has .github/scripts/claude_review_steps.cs but no global.json", done.Stdout, StringComparison.Ordinal);
		Assert.False(File.Exists(repo.Dll));
	}

	[Fact]
	public void BuildStep_ABaseScriptThatDoesntBuild_PrintsTheLogAndFailsTheJob()
	{
		using var repo = new PrRepo(Files("base"), Files("pr"));

		var done = repo.Run("Build the base's review steps", failBuild: true);

		Assert.Equal(1, done.ExitCode);
		Assert.EndsWith("::error::The base's .github/scripts/claude_review_steps.cs didn't build, so Claude Review can't run.\n", done.Stdout,
			StringComparison.Ordinal);
	}

	[Theory]
	[InlineData(true, true, true)]
	[InlineData(true, false, false)]
	[InlineData(false, true, false)]
	public void SdkStep_TheBasesPin_IsTakenOnlyWhenTheBaseHasTheScriptAndAGlobalJson(bool script, bool globalJson, bool taken)
	{
		var output = taken ? "needed=true\n" : "";
		var files = Files("base", globalJson);
		if (!script)
			files[Script] = null;
		using var repo = new PrRepo(files, Files("pr"));

		var done = repo.Run("sdk");

		Assert.True(done.ExitCode == 0, done.Stderr);
		Assert.Equal(output, repo.Output);
		var pin = Path.Combine(repo.RunnerTemp, "base-sdk", "global.json");
		Assert.Equal(output.Length > 0, File.Exists(pin));
		if (output.Length > 0)
			Assert.Equal("{\"sdk\": \"base\"}\n", File.ReadAllText(pin));
	}

	// ── The wiring: where the build sits in the job, what it holds, and the steps that run it ──

	static List<YamlDotNet.RepresentationModel.YamlMappingNode> Job => ReviewStepsTests.JobSteps("review");

	static int IndexOf(string name) => Job.FindIndex(step => ReviewStepsTests.Get(step, "name") == name);

	[Fact]
	public void BuildStep_ComesAfterTheCheckoutAndSetupDotnet_AndBeforeAnyStepThatReadsThePr()
	{
		var build = IndexOf("Build the base's review steps");

		Assert.True(build > IndexOf("Setup .NET") && IndexOf("Setup .NET") > IndexOf("Take the base's SDK pin")
			&& IndexOf("Take the base's SDK pin") > IndexOf("Checkout the PR head"));
		Assert.True(build < IndexOf("Write the PR's diff"));
	}

	[Theory]
	[InlineData("Take the base's SDK pin")]
	[InlineData("Build the base's review steps")]
	public void BuildSteps_GetTheBaseCommitAndNoToken(string name)
	{
		var step = WorkflowFiles.Step("claude-review.yml", "review", name);

		Assert.Equal(["BASE_SHA"], step.Env.Keys);
		Assert.Equal("${{ github.event.pull_request.base.sha }}", step.Env["BASE_SHA"]);
		Assert.DoesNotContain("${{", step.Run, StringComparison.Ordinal);
		Assert.DoesNotContain("secrets.", step.Run, StringComparison.Ordinal);
	}

	[Fact]
	public void SetupDotnet_InstallsTheBasesPin_AsThePostJobDoes()
	{
		var setup = Job[IndexOf("Setup .NET")];

		Assert.Equal("steps.sdk.outputs.needed == 'true'", ReviewStepsTests.Get(setup, "if"));
		Assert.Equal(PostJobSetupDotnet(), ReviewStepsTests.Get(setup, "uses"));
	}

	static string? PostJobSetupDotnet() =>
		ReviewStepsTests.JobSteps("post").Select(step => ReviewStepsTests.Get(step, "uses")).Single(uses => uses?.StartsWith("actions/setup-dotnet@", StringComparison.Ordinal) == true);

	[Theory]
	[InlineData("notes", "notes", 1, "::warning::The base has no claude_review_steps.cs yet, so Claude reviews without the author's accepted findings.\n")]
	[InlineData("Warn when Claude didn't review", "warn", 0,
		"::warning::The base has no claude_review_steps.cs yet, so this step can't say whether or why a Review step didn't answer.\n")]
	public void StepsThatRunIt_RunTheBuildsDll_AndWarnWithoutOne(string name, string command, int code, string warning)
	{
		var step = WorkflowFiles.Step("claude-review.yml", name);
		Assert.Contains("steps=\"${RUNNER_TEMP}/claude-review-steps/out/claude_review_steps.dll\"", step.Run, StringComparison.Ordinal);
		Assert.Matches(ExecLine(command), step.Run);
		using var runner = new TempFolder();

		// With no build, the bootstrap: no Python step ever ran that way, so the run isn't one of the step's recordings.
		var done = Steps.RunStep(step with { Id = null, Name = null }, new Dictionary<string, string> { ["RUNNER_TEMP"] = runner.Path });

		Assert.Equal(code, done.ExitCode);
		Assert.Equal(warning, done.Stdout);
	}

	static Regex ExecLine(string command) => new($"(?m)^exec dotnet \"\\$steps\" {command}$");
}
