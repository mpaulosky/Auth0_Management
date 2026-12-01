using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// The post job's "Post the review on the head commit" step, which builds and runs the post_claude_review.cs the merge commit's first
// parent (the base) holds, never the PR's own copy. It runs as the workflow runs it, with bash -e -o pipefail -c, in a real git repo
// whose HEAD merges a PR commit into a base commit. dotnet is the checked-in Fakes/BuildingDotnet: its build copies the .cs to the dll,
// and running the dll prints it.
//
// Ported from .github/scripts/tests/test_claude_review_workflow.py (#4); docs/migration/pytest-map-claude-review.tsv maps each case.
public class PostStepTests
{
	const string Head = "abc123";

	static Dictionary<string, string> Script(string copy) => new()
	{
		[".github/scripts/post_claude_review.cs"] = $"{copy} copy\n",
		["global.json"] = "{}\n",
	};

	/// <summary>A git repo in a temp folder, its commits made with an isolated config.</summary>
	sealed class MergeRepo : IDisposable
	{
		readonly TempFolder scratch = new();
		readonly Dictionary<string, string> env;

		public MergeRepo()
		{
			Path = scratch.Folder("repo");
			env = GitEnvironment.Isolated(scratch.Folder("home"));
			Git("init", "-q", "-b", "main");
		}

		public string Path { get; }

		public string Temp(string name) => scratch.Folder(name);

		public void Git(params string[] args)
		{
			var done = Processes.Run("git", args, env, workingDirectory: Path);
			Assert.True(done.ExitCode == 0, $"git {string.Join(' ', args)}: {done.Stderr}");
		}

		/// <summary>Commits files (repo-relative path: text); with none, a README change, so there is a commit all the same.</summary>
		public void Commit(Dictionary<string, string>? files, string message)
		{
			foreach (var (name, content) in files ?? new() { ["README"] = message })
			{
				var path = System.IO.Path.Combine(Path, name);
				Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
				File.WriteAllText(path, content);
			}
			Git("add", "-A");
			Git("commit", "-q", "-m", message);
		}

		/// <summary>A repo whose HEAD merges a PR commit (holding pr) into a base commit (holding base).</summary>
		public static MergeRepo Merging(Dictionary<string, string>? @base, Dictionary<string, string>? pr)
		{
			var repo = new MergeRepo();
			repo.Commit(@base, "base");
			repo.Git("checkout", "-q", "-b", "pr");
			repo.Commit(pr, "pr");
			repo.Git("checkout", "-q", "main");
			repo.Git("merge", "-q", "--no-ff", "-m", "merge", "pr");
			return repo;
		}

		public void Dispose() => scratch.Dispose();
	}

	static ProcessResult RunPostStep(MergeRepo repo, string findings = "{}", string? batches = null, bool failBuild = false)
	{
		var env = new Dictionary<string, string>
		{
			["PATH"] = Fakes.OnPath("BuildingDotnet"),
			["RUNNER_TEMP"] = repo.Temp("runner-temp"),
			["FINDINGS"] = findings,
			["REDACTED"] = "0",
			["REPOSITORY"] = "octo/demo",
			["PR_NUMBER"] = "7",
			["HEAD_SHA"] = Head,
			["REVIEW_EFFORT"] = "high (claude-sonnet-5-5)",
		};
		if (batches is not null)
			env["BATCHES"] = batches;
		if (failBuild)
			env["FAIL_BUILD"] = "1";
		return Steps.RunStep(WorkflowFiles.Step("claude-review.yml", "Post the review on the head commit"), env, workingDirectory: repo.Path);
	}

	[Fact]
	public void PostStep_RunsTheBasesScriptNotThePrs()
	{
		using var repo = MergeRepo.Merging(Script("base"), Script("pr"));

		var done = RunPostStep(repo);

		Assert.True(done.ExitCode == 0, done.Stderr);
		Assert.Equal($"ran from the base copy with --repo octo/demo --pr 7 --head {Head} --effort high (claude-sonnet-5-5), 1 batch", done.Stdout.Trim());
	}

	[Theory]
	[InlineData("1", "1 batch")]
	[InlineData("2", "2 batches")]
	[InlineData("4", "4 batches")]
	[InlineData("", "1 batch")]
	[InlineData("0", "1 batch")]
	[InlineData("x", "1 batch")]
	[InlineData("-2", "1 batch")]
	[InlineData("10", "10 batches")]
	[InlineData("04", "1 batch")]
	public void PostStep_TheEffortFooter_NamesTheBatchCount(string batches, string effort)
	{
		using var repo = MergeRepo.Merging(Script("base"), Script("pr"));

		var done = RunPostStep(repo, batches: batches);

		Assert.True(done.ExitCode == 0, done.Stderr);
		Assert.EndsWith($"--effort high (claude-sonnet-5-5), {effort}", done.Stdout.Trim(), StringComparison.Ordinal);
	}

	[Fact]
	public void PostStep_TheEffortFooter_NamesTheReviewStepsEffortAndModel()
	{
		var steps = ReviewStepsTests.JobSteps("review");
		var claudeArgs = ReviewStepsTests.Get(ReviewStepsTests.Map(steps.Single(step => ReviewStepsTests.Get(step, "id") == "claude_1"), "with")!, "claude_args")!;
		var model = System.Text.RegularExpressions.Regex.Match(claudeArgs, @"--model (\S+)").Groups[1].Value;
		var effort = System.Text.RegularExpressions.Regex.Match(claudeArgs, @"--effort (\S+)").Groups[1].Value;

		var env = ReviewStepsTests.Map(ReviewStepsTests.JobSteps("post").Single(step => ReviewStepsTests.Get(step, "name") == "Post the review on the head commit"), "env")!;

		Assert.Equal($"{effort} ({model})", ReviewStepsTests.Get(env, "REVIEW_EFFORT"));
		Assert.Equal("${{ needs.review.outputs.batches }}", ReviewStepsTests.Get(env, "BATCHES"));
	}

	[Fact]
	public void ReviewJob_PassesOnItsBatchCount()
	{
		Assert.Equal("${{ steps.diff.outputs.batches }}", ReviewStepsTests.Get(ReviewStepsTests.Map(ReviewStepsTests.Job("review"), "outputs")!, "batches"));
	}

	[Fact]
	public void PostStep_TheRealPostScript_TakesTheEffortThePostStepPasses()
	{
		Assert.Contains("\"--effort\"", File.ReadAllText(Repo.Path(".github", "scripts", "post_claude_review.cs")), StringComparison.Ordinal);
	}

	[Fact]
	public void PostStep_ABaseScriptThatDoesntBuild_FailsAndPostsNothing()
	{
		using var repo = MergeRepo.Merging(Script("base"), Script("pr"));

		var done = RunPostStep(repo, failBuild: true);

		Assert.Equal(1, done.ExitCode);
		Assert.Contains("::error::The base's .github/scripts/post_claude_review.cs didn't build", done.Stdout, StringComparison.Ordinal);
		Assert.DoesNotContain("copy with", done.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void PostStep_ABaseScriptWithoutAGlobalJson_Fails()
	{
		using var repo = MergeRepo.Merging(new() { [".github/scripts/post_claude_review.cs"] = "base copy\n" }, Script("pr"));

		var done = RunPostStep(repo);

		Assert.Equal(1, done.ExitCode);
		Assert.Contains("::error::The base has .github/scripts/post_claude_review.cs but no global.json", done.Stdout, StringComparison.Ordinal);
		Assert.DoesNotContain("copy with", done.Stdout, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("no-script")]
	[InlineData("python-only")]
	public void PostStep_ABaseWithoutTheCsScript_WarnsAndPostsNothing(string shape)
	{
		// A base with only the retired post_claude_review.py is a base without the script: the .py is never run.
		using var repo = MergeRepo.Merging(shape == "no-script" ? null : new() { [".github/scripts/post_claude_review.py"] = "print('python copy ran')\n" },
			Script("pr"));

		var done = RunPostStep(repo);

		Assert.True(done.ExitCode == 0, done.Stderr);
		Assert.Contains("::warning::The base has no .github/scripts/post_claude_review.cs yet, so Claude's review isn't posted.", done.Stdout, StringComparison.Ordinal);
		Assert.DoesNotContain("copy ran", done.Stdout, StringComparison.Ordinal);
		Assert.DoesNotContain("copy with", done.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void PostStep_ABaseWithoutTheScript_FailsOnWithheldFindings()
	{
		using var repo = MergeRepo.Merging(null, Script("pr"));

		var done = RunPostStep(repo, findings: "");

		Assert.Equal(1, done.ExitCode);
		Assert.Contains("::error::Claude's answer was withheld for quoting a secret", done.Stdout, StringComparison.Ordinal);
		Assert.DoesNotContain("copy with", done.Stdout, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("no-script")]
	[InlineData("script")]
	public void PostStep_AMalformedAnswer_FailsTheStep(string shape)
	{
		using var repo = MergeRepo.Merging(shape == "script" ? Script("base") : null, Script("pr"));
		// As json.dumps writes it, the separator after a key ", " and ": ".
		const string malformed = "{\"malformed\": \"Claude's answer was withheld: findings is not a list\"}";

		var done = RunPostStep(repo, findings: malformed);

		Assert.Equal(1, done.ExitCode);
		Assert.Contains("::error::Claude's answer didn't fit the schema", done.Stdout, StringComparison.Ordinal);
		Assert.DoesNotContain("::warning::", done.Stdout, StringComparison.Ordinal);
		Assert.DoesNotContain("copy with", done.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void PostStep_ACheckoutThatIsntAMergeCommit_Fails()
	{
		using var repo = new MergeRepo();
		repo.Commit(Script("base"), "base");
		repo.Commit(Script("pr"), "pr");

		var done = RunPostStep(repo);

		Assert.Equal(1, done.ExitCode);
		Assert.Contains("::error::The checkout isn't the PR's merge commit", done.Stdout, StringComparison.Ordinal);
		Assert.DoesNotContain("copy with", done.Stdout, StringComparison.Ordinal);
	}
}
