using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// The review job's build of the base's claude_review_steps.cs (#7): "Take the base's SDK pin" and "Build the base's review steps", which
// take the script and global.json from the event's base commit, never the PR's head the job checked out, and the steps that run the dll
// when it has them and their Python otherwise.
// Each runs as the workflow runs it, with bash -e -o pipefail -c, in a real git repo whose HEAD is a PR commit on top of a base commit.
// dotnet is the checked-in Fakes/BuildingDotnet: its build copies the .cs to the dll, and running the dll prints it.
public class BuildStepsTests
{
	const string Script = ".github/scripts/claude_review_steps.cs";
	const string PostScript = ".github/scripts/post_claude_review.cs";

	static Dictionary<string, string?> Files(string copy, bool globalJson = true, bool post = false) => new()
	{
		[Script] = $"{copy} copy\n",
		[PostScript] = post ? $"{copy} post copy\n" : null,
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

		public string PostDll => System.IO.Path.Combine(RunnerTemp, "claude-review-post", "out", "post_claude_review.dll");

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
	public void BuildStep_ABaseWithNoScriptYet_SaysSoAndLeavesNoDll()
	{
		using var repo = new PrRepo(null, Files("pr"));

		var done = repo.Run("Build the base's review steps");

		Assert.Equal(0, done.ExitCode);
		Assert.Equal("The base has no .github/scripts/claude_review_steps.cs yet, so the steps that would run it run their Python.\n", done.Stdout);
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

	// The answer check runs the base's post_claude_review.cs (#7 part D), built as the post job builds it but from the event's base.
	[Fact]
	public void PostBuildStep_BuildsTheBasesPostScriptNotThePrs()
	{
		using var repo = new PrRepo(Files("base", post: true), Files("pr", post: true));

		var done = repo.Run("Build the base's post script");

		Assert.True(done.ExitCode == 0, done.Stderr + done.Stdout);
		Assert.Equal("ran from the base post copy\n", File.ReadAllText(repo.PostDll));
		Assert.Equal("{\"sdk\": \"base\"}\n", File.ReadAllText(Path.Combine(repo.RunnerTemp, "claude-review-post", "global.json")));
		Assert.False(File.Exists(repo.Dll));
	}

	[Fact]
	public void PostBuildStep_ABaseWithNoPostScript_SaysSoAndLeavesNoDll()
	{
		using var repo = new PrRepo(Files("base"), Files("pr", post: true));

		var done = repo.Run("Build the base's post script");

		Assert.Equal(0, done.ExitCode);
		Assert.Equal("The base has no .github/scripts/post_claude_review.cs, so the answer check runs its Python.\n", done.Stdout);
		Assert.False(File.Exists(repo.PostDll));
	}

	[Fact]
	public void PostBuildStep_ABasePostScriptThatDoesntBuild_PrintsTheLogAndFailsTheJob()
	{
		using var repo = new PrRepo(Files("base", post: true), Files("pr", post: true));

		var done = repo.Run("Build the base's post script", failBuild: true);

		Assert.Equal(1, done.ExitCode);
		Assert.EndsWith("::error::The base's .github/scripts/post_claude_review.cs didn't build, so Claude Review can't run.\n", done.Stdout,
			StringComparison.Ordinal);
	}

	// Only once the base's SDK is installed, which needs the base's global.json: a base older than claude_review_steps.cs runs the
	// answer check's Python, as it runs every other step's.
	[Fact]
	public void PostBuildStep_RunsOnlyOnceTheBasesSdkIsInstalled() =>
		Assert.Equal("steps.sdk.outputs.needed == 'true'", ReviewStepsTests.Get(Job[IndexOf("Build the base's post script")], "if"));

	[Fact]
	public void PostBuildStep_ComesRightAfterTheReviewStepsBuild() =>
		Assert.Equal(IndexOf("Build the base's review steps") + 1, IndexOf("Build the base's post script"));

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
	[InlineData("Build the base's post script")]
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

	// The merge-from-main job runs the check from the base's build too (#7 part B), so it builds it with the review job's three steps.
	static readonly string[] BuildSteps = ["Take the base's SDK pin", "Setup .NET", "Build the base's review steps"];

	[Fact]
	public void MergeFromMain_BuildsTheBasesScriptWithTheReviewJobsSteps_EachCarryingOnPastAnError()
	{
		var mergeFromMain = ReviewStepsTests.JobSteps("merge-from-main");
		foreach (var name in BuildSteps)
		{
			var mine = mergeFromMain.Single(step => ReviewStepsTests.Get(step, "name") == name);
			var review = Job[IndexOf(name)];
			// The same step, but for the review job's secret condition, which this job has no step for, and this job's way with errors.
			foreach (var key in (string[])["id", "run", "uses"])
				Assert.Equal(ReviewStepsTests.Get(review, key), ReviewStepsTests.Get(mine, key));
			foreach (var key in (string[])["env", "with"])
				Assert.Equal(ReviewStepsTests.Map(review, key) is { } map ? ReviewStepsTests.AsJson(map)?.ToJsonString() : null,
					ReviewStepsTests.Map(mine, key) is { } own ? ReviewStepsTests.AsJson(own)?.ToJsonString() : null);
			// A PR Copilot reviewed builds nothing (#217); Setup .NET runs only when the SDK step, which that skips, asks for it.
			Assert.Equal(name == "Setup .NET" ? "steps.sdk.outputs.needed == 'true'" : "steps.copilot.outputs.reviewed != 'true'",
				ReviewStepsTests.Get(mine, "if"));
			Assert.Equal("true", ReviewStepsTests.Get(mine, "continue-on-error"));
			Assert.NotNull(ReviewStepsTests.Get(mine, "timeout-minutes"));
		}
	}

	[Fact]
	public void MergeFromMain_BuildsAfterTheCheckout_AndBeforeTheCheckReadsThePr()
	{
		var names = ReviewStepsTests.JobSteps("merge-from-main").Select(step => ReviewStepsTests.Get(step, "id") ?? ReviewStepsTests.Get(step, "name")).ToList();

		// #217: the copilot step comes first, so a PR Copilot reviewed skips the check.
		Assert.Equal(["copilot", "Checkout the PR head", "sdk", .. BuildSteps[1..], "check"], names);
	}

	[Fact]
	public void MergeFromMain_EveryStepsLimit_FitsInTheJobs()
	{
		var job = ReviewStepsTests.Job("merge-from-main");
		var steps = ReviewStepsTests.JobSteps("merge-from-main");

		Assert.All(steps, step => Assert.Equal("true", ReviewStepsTests.Get(step, "continue-on-error")));
		var total = steps.Sum(step => int.Parse(ReviewStepsTests.Get(step, "timeout-minutes")!, System.Globalization.CultureInfo.InvariantCulture));
		Assert.True(total < int.Parse(ReviewStepsTests.Get(job, "timeout-minutes")!, System.Globalization.CultureInfo.InvariantCulture), $"{total}");
	}

	static string? PostJobSetupDotnet() =>
		ReviewStepsTests.JobSteps("post").Select(step => ReviewStepsTests.Get(step, "uses")).Single(uses => uses?.StartsWith("actions/setup-dotnet@", StringComparison.Ordinal) == true);

	// Each ported step runs the base's build when it has the step, and its Python otherwise: a base with no build (this part's PR), or
	// one built before the step was ported (a later part's PR), until #7's last part removes the Python.
	[Theory]
	[InlineData("merge-from-main", "check", "check")]
	[InlineData("review", "resolved", "resolved")]
	[InlineData("review", "notes", "notes")]
	[InlineData("review", "Warn when Claude didn't review", "warn")]
	[InlineData("review", "diff", "diff")]
	public void StepsThatRunIt_RunTheBuildWhenItHasTheStep_AndThePythonOtherwise(string job, string name, string command)
	{
		var run = WorkflowFiles.Step("claude-review.yml", job, name).Run;

		Assert.Contains($$"""
			steps="${RUNNER_TEMP}/claude-review-steps/out/claude_review_steps.dll"
			if [ -f "$steps" ] && dotnet "$steps" has {{command}}; then
			  exec dotnet "$steps" {{command}}
			fi
			python3 -I - <<'PY'

			""", run, StringComparison.Ordinal);
		Assert.EndsWith("\nPY\n", run, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("check", 0)]
	[InlineData("resolved", 0)]
	[InlineData("notes", 0)]
	[InlineData("warn", 0)]
	[InlineData("diff", 0)]
	[InlineData("answer", 1)]
	[InlineData("Notes", 1)]
	public void Has_SaysWhetherTheBuildHasAStep(string step, int code)
	{
		var has = Processes.Run("dotnet", [Path.Combine(ReviewStepsBuild.Folder, "out", "claude_review_steps.dll"), "has", step],
			new Dictionary<string, string> { ["PATH"] = Environment.GetEnvironmentVariable("PATH") ?? "" });

		Assert.Equal((code, "", ""), (has.ExitCode, has.Stdout, has.Stderr));
	}

	[Theory]
	[InlineData("answer", 0)]
	[InlineData("Answer", 1)]
	[InlineData("check", 1)]
	[InlineData("warn", 1)]
	public void Has_SaysWhetherThePostBuildHasAStep(string step, int code)
	{
		var has = Processes.Run("dotnet", [PostScriptBuild.Build.Dll, "has", step],
			new Dictionary<string, string> { ["PATH"] = Environment.GetEnvironmentVariable("PATH") ?? "" });

		Assert.Equal((code, "", ""), (has.ExitCode, has.Stdout, has.Stderr));
	}

	// The answer check runs the post build's (#7 part D). A base's post_claude_review.cs from before it has no has, and its argument
	// parser refuses one with a usage error on stderr, which the step leaves out of its log.
	[Fact]
	public void TheAnswerCheck_RunsThePostBuildWhenItHasIt_AndThePythonOtherwise()
	{
		var run = AnswerCheck.Step.Run;

		Assert.StartsWith("""
			post="${RUNNER_TEMP}/claude-review-post/out/post_claude_review.dll"
			if [ -f "$post" ] && dotnet "$post" has answer > /dev/null 2>&1; then
			  exec dotnet "$post" answer
			fi
			python3 -I - <<'PY'

			""", run, StringComparison.Ordinal);
		Assert.EndsWith("\nPY\n", run, StringComparison.Ordinal);
	}

	[Fact]
	public void TheAnswerCheck_WithABuildThatLacksIt_RunsItsPython()
	{
		// A base's post_claude_review.cs from before the port: its dll is there, and has answer is a usage error. A fake dotnet stands in.
		using var tmp = new TempFolder();
		var bin = tmp.Folder("bin");
		var calls = tmp.File("calls");
		File.WriteAllText(Path.Combine(bin, "dotnet"),
			$"#!/usr/bin/env bash\nprintf '%s\\n' \"$*\" >> '{calls}'\necho 'post_claude_review.cs: error: unrecognized arguments: has answer' >&2\nexit 2\n");
		File.SetUnixFileMode(Path.Combine(bin, "dotnet"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		var dll = Path.Combine(tmp.Folder("runner"), "claude-review-post", "out", "post_claude_review.dll");
		Directory.CreateDirectory(Path.GetDirectoryName(dll)!);
		File.WriteAllText(dll, "");
		var output = tmp.File("output");
		File.WriteAllText(output, "");
		var execution = tmp.File("execution.json");
		File.WriteAllText(execution, "[{\"type\": \"result\", \"structured_output\": {\"summary\": \"s\", \"findings\": []}}]");

		// Run as a step with no name, so it isn't one of the step's recorded runs, which RunStep makes in pairs.
		var done = Steps.RunStep(AnswerCheck.Step with { Id = null, Name = null }, new Dictionary<string, string>
		{
			["PATH"] = $"{bin}:{Environment.GetEnvironmentVariable("PATH")}",
			["RUNNER_TEMP"] = Path.Combine(tmp.Path, "runner"),
			["GITHUB_OUTPUT"] = output,
			["EXECUTION_FILE_1"] = execution,
			["ANSWERED_1"] = "true",
		});

		Assert.Equal((0, "", ""), (done.ExitCode, done.Stdout, done.Stderr));
		Assert.Equal($"{dll} has answer\n", File.ReadAllText(calls));
		Assert.Contains("findings<<EOF_", File.ReadAllText(output), StringComparison.Ordinal);
	}

	[Fact]
	public void TheWarnStep_WithABuildThatLacksIt_RunsItsPython()
	{
		// A base built before warn was ported: its dll is there, and has warn says no. A fake dotnet stands in for it.
		using var tmp = new TempFolder();
		var bin = tmp.Folder("bin");
		var calls = tmp.File("calls");
		File.WriteAllText(Path.Combine(bin, "dotnet"), $"#!/usr/bin/env bash\nprintf '%s\\n' \"$*\" >> '{calls}'\nexit 1\n");
		File.SetUnixFileMode(Path.Combine(bin, "dotnet"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		var dll = Path.Combine(tmp.Folder("runner"), "claude-review-steps", "out", "claude_review_steps.dll");
		Directory.CreateDirectory(Path.GetDirectoryName(dll)!);
		File.WriteAllText(dll, "");
		var step = WorkflowFiles.Step("claude-review.yml", "review", "Warn when Claude didn't review");

		// Run as a step with no name, so it isn't one of the step's recorded runs, which RunStep makes in pairs.
		var done = Steps.RunStep(step with { Id = null, Name = null }, new Dictionary<string, string>
		{
			["PATH"] = $"{bin}:{Environment.GetEnvironmentVariable("PATH")}",
			["RUNNER_TEMP"] = Path.Combine(tmp.Path, "runner"),
			["BATCHES"] = "1",
			["OUTCOME_1"] = "failure",
		});

		Assert.Equal(0, done.ExitCode);
		Assert.Equal($"{dll} has warn\n", File.ReadAllText(calls));
		Assert.StartsWith("::warning::Claude Review ended without a review (Review step: failure)", done.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void TheDiffStep_WithABuildThatLacksIt_RunsItsPython()
	{
		// A base built before diff was ported: its dll is there, and has diff says no. A fake dotnet stands in for it.
		using var repo = new DiffRepo();
		var head = repo.Commit(new() { ["src/app.py"] = "a = 1\n" });
		var bin = repo.Folder("bin");
		var calls = Path.Combine(repo.Folder("calls"), "calls");
		File.WriteAllText(Path.Combine(bin, "dotnet"), $"#!/usr/bin/env bash\nprintf '%s\\n' \"$*\" >> '{calls}'\nexit 1\n");
		File.SetUnixFileMode(Path.Combine(bin, "dotnet"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		var runner = repo.Folder("runner");
		var dll = Path.Combine(runner, "claude-review-steps", "out", "claude_review_steps.dll");
		Directory.CreateDirectory(Path.GetDirectoryName(dll)!);
		File.WriteAllText(dll, "");
		var output = Path.Combine(runner, "output");
		File.WriteAllText(output, "");

		// Run as a step with no name, so it isn't one of the step's recorded runs, which RunStep makes in pairs.
		var done = Steps.RunStep(DiffStep.Step with { Id = null, Name = null }, new Dictionary<string, string>
		{
			["PATH"] = $"{bin}:{Environment.GetEnvironmentVariable("PATH")}",
			["RUNNER_TEMP"] = runner,
			["GITHUB_OUTPUT"] = output,
			["BASE_SHA"] = repo.Base,
			["HEAD_SHA"] = head,
		}, workingDirectory: repo.Path);

		Assert.Equal(0, done.ExitCode);
		Assert.Equal($"{dll} has diff\n", File.ReadAllText(calls));
		Assert.Contains("Wrote 1 context piece(s) of whole files", done.Stdout, StringComparison.Ordinal);
		Assert.Contains("batches=1\n", File.ReadAllText(output), StringComparison.Ordinal);
	}
}
