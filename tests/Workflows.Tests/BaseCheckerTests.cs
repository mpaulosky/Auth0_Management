using System.Text;

using Workflows.Tests.Support;

using YamlDotNet.RepresentationModel;

namespace Workflows.Tests;

// The required checks that judge a PR's content with a script from the repo run the base's copy of that script, never the PR's
// (#256, owner decision Q91 1, G6), so a PR can't rewrite the checker that judges it. Each job takes the checker's files from
// github.event.pull_request.base.sha with git show into RUNNER_TEMP/base, outside the checkout, in a step of its own ("Take the base's
// checker"), and the required step runs that copy over the PR's data. A PR that changes a checker is judged by main's copy until it
// merges; Hook tests still runs the PR's own copy against its own tests.
//
// No GitHub: the two steps are read out of the YAML and run with Steps.RunStep in a throwaway repo whose base commit holds this tree's
// checker and whose head commit is the PR, as the job's checkout (fetch-depth 0) leaves it.
public sealed class BaseCheckerTests
{
	const string TakeStep = "Take the base's checker";
	const string BaseShaExpression = "${{ github.event.pull_request.base.sha }}";
	const string BaseShaOrPushExpression = "${{ github.event.pull_request.base.sha || github.sha }}";
	const string Passes = "#!/usr/bin/env bash\nexit 0\n";
	const string Refuses = "#!/usr/bin/env bash\necho \"refused by the PR's checker\"\nexit 1\n";
	const string ConfigPins = ".github/ci/tests/config-pins.test.sh";

	/// <summary>
	/// A required check: its workflow, job and step, the checker's files, and a good and a bad PR for it: the step's inputs (its env, by
	/// name) and the files the PR adds.
	/// </summary>
	sealed record Check(string Workflow, string Job, string Step, string[] Files, Input Good, Input Bad,
		Dictionary<string, string?>? BaseFiles = null);

	sealed record Input(Dictionary<string, string> Env, Dictionary<string, string?>? Files = null);

	static readonly Dictionary<string, string> DescriptionEnv = new()
	{
		["PR_NUMBER"] = "7",
		["PR_AUTHOR"] = "someone",
		["PR_TITLE"] = "fix: Good title",
		["PR_COMMITS"] = "fix: Good title",
	};

	static readonly Dictionary<string, Check> Checks = new()
	{
		["PR description"] = new("pr-description.yml", "description", "Check the PR description",
			[".github/ci/check-pr-description.sh", ConfigPins],
			Good: new(new(DescriptionEnv) { ["PR_BODY"] = "## Why\n\nA reason.\n\n## Review rounds\n\nNone yet.\n" }),
			Bad: new(new(DescriptionEnv) { ["PR_BODY"] = "## Why\n\nA reason.\n\n## Review rounds\n\nnot a record\n" })),
		["PR title"] = new("pr-title.yml", "title", "Check the PR title",
			["scripts/check-pr-title.sh"],
			Good: new(new() { ["TITLE"] = "fix: Good title" }),
			Bad: new(new() { ["TITLE"] = "not a title" })),
		["Branch name"] = new("ci.yml", "branch-name", "Check the branch name",
			["scripts/check-branch-name.sh"],
			Good: new(new() { ["HEAD_REF"] = "fix/256-good", ["PR_AUTHOR"] = "someone" }),
			Bad: new(new() { ["HEAD_REF"] = "not-a-branch", ["PR_AUTHOR"] = "someone" })),
		["markdownlint"] = new("lint-markdown.yml", "markdownlint", "Check the release blog posts",
			[".github/ci/check-blog-posts.sh", ConfigPins],
			Good: new([], new() { ["docs/blogs/2026-12-03-pr-7-x.md"] = "A post.\n" }),
			Bad: new([], new() { ["docs/blogs/2026-12-03-pr-7-x.md"] = "A [link](no-such-file.md).\n" }),
			BaseFiles: new() { ["docs/blogs/2026-12-01-pr-1-x.md"] = "A post.\n" }),
	};

	public static TheoryData<string> CheckNames => [.. Checks.Keys];

	static YamlMappingNode Job(Check check)
	{
		var jobs = (YamlMappingNode)((YamlMappingNode)WorkflowFiles.Load(check.Workflow)!).Children[new YamlScalarNode("jobs")];
		return (YamlMappingNode)jobs.Children[new YamlScalarNode(check.Job)];
	}

	static List<YamlMappingNode> StepsOf(YamlMappingNode job) =>
		[.. ((YamlSequenceNode)job.Children[new YamlScalarNode("steps")]).Children.Cast<YamlMappingNode>()];

	static string? Text(YamlMappingNode node, string key) =>
		node.Children.TryGetValue(new YamlScalarNode(key), out var value) && value is YamlScalarNode scalar ? scalar.Value : null;

	static YamlMappingNode? Map(YamlMappingNode node, string key) =>
		node.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value as YamlMappingNode : null;

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void RequiredStep_RunsTheBasesCopy_NotThePrs(string name)
	{
		var check = Checks[name];
		var run = WorkflowFiles.Step(check.Workflow, check.Job, check.Step).Run;

		// The step's first file is the checker it runs: from RUNNER_TEMP/base, and never by a path into the checkout.
		Assert.Contains($"\"$RUNNER_TEMP/base/{check.Files[0]}\"", run, StringComparison.Ordinal);
		Assert.Equal(1, Occurrences(run, check.Files[0]));
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void TakeStep_ComesFirst_AndTheCheckoutReadsTheBase(string name)
	{
		var check = Checks[name];
		var steps = StepsOf(Job(check));
		var take = steps.FindIndex(step => Text(step, "name") == TakeStep);
		var run = steps.FindIndex(step => Text(step, "name") == check.Step);
		var checkout = steps.FindIndex(step => (Text(step, "uses") ?? "").StartsWith("actions/checkout@", StringComparison.Ordinal));

		Assert.True(checkout >= 0 && checkout < take && take < run, $"{check.Workflow}'s {check.Job} job checks out, then takes the base's checker, then runs it");
		var with = Map(steps[checkout], "with")!;
		Assert.Equal("0", Text(with, "fetch-depth"));
		Assert.Equal("false", Text(with, "persist-credentials"));
		Assert.Null(Text(steps[take], "if"));
		Assert.Null(Text(steps[run], "if"));
	}

	// Q91 S3 / #256 A5 (mutant K3: || true on the step): no step of the job, nor the job, goes on past a failure, so the checker's exit
	// code is the check's. The run tests below fail the same mutant by its behaviour.
	[Theory]
	[MemberData(nameof(CheckNames))]
	public void NoStep_IgnoresTheChecksExitCode(string name)
	{
		var check = Checks[name];
		var job = Job(check);

		Assert.Null(Text(job, "continue-on-error"));
		Assert.All(StepsOf(job), step => Assert.Null(Text(step, "continue-on-error")));
		var run = WorkflowFiles.Step(check.Workflow, check.Job, check.Step).Run;
		Assert.DoesNotMatch(@"\|\|\s*(true|:)\b|set \+e", run);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void TheBasesChecker_FailsABadPr(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Bad.Files);

		var (code, output) = pr.Run(check.Bad.Env);

		Assert.True(code != 0, output);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void TheBasesChecker_PassesAGoodPr(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files);

		var (code, output) = pr.Run(check.Good.Env);

		Assert.True(code == 0, output);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void APrThatRewritesTheCheckerToPass_StillFailsWhenItsBad(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Bad.Files, check.Files, Passes));

		var (code, output) = pr.Run(check.Bad.Env);

		Assert.True(code != 0, output);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void APrThatRewritesTheCheckerToRefuse_IsJudgedByTheBase(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Good.Files, check.Files, Refuses));

		var (code, output) = pr.Run(check.Good.Env);

		Assert.True(code == 0, output);
		Assert.DoesNotContain("refused by the PR's checker", output, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void APrThatDeletesTheChecker_StillFailsWhenItsBad(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Bad.Files, check.Files, null));

		var (code, output) = pr.Run(check.Bad.Env);

		Assert.True(code != 0, output);
	}

	// Malformed input: a base SHA that isn't one. An empty one would make git show read the index (the PR's files), and a ref name would
	// read whatever it names, so each fails before any checker runs, even for a PR whose own checker passes everything.
	[Theory]
	[MemberData(nameof(CheckNames))]
	public void AMalformedBaseSha_Fails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Good.Files, check.Files, Passes));

		foreach (var malformed in (string[])["", "HEAD", "main", "0123abc", pr.BaseSha.ToUpperInvariant(), pr.BaseSha + "\n" + pr.HeadSha])
		{
			var (code, output) = pr.Run(check.Good.Env, baseSha: malformed);

			Assert.True(code != 0, $"base SHA \"{malformed}\":\n{output}");
			Assert.Contains("::error::", output, StringComparison.Ordinal);
		}
	}

	// The gate failing to run: a base commit git can't read, or one without the checker, fails the check.
	[Theory]
	[MemberData(nameof(CheckNames))]
	public void ABaseTheCheckerCantBeReadFrom_Fails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Good.Files, check.Files, Passes));

		var (code, output) = pr.Run(check.Good.Env, baseSha: new string('0', 40));

		Assert.True(code != 0, output);
		Assert.Contains("::error::", output, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void ABaseWithoutTheChecker_Fails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files, baseHasChecker: false);

		var (code, output) = pr.Run(check.Good.Env);

		Assert.True(code != 0, output);
		Assert.Contains("::error::", output, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void TheCheckout_IsLeftAsItWasFound(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files);

		var (code, output) = pr.Run(check.Good.Env);

		Assert.True(code == 0, output);
		Assert.Equal("", pr.Git("status", "--porcelain", "--ignored"));
	}

	static int Occurrences(string text, string value)
	{
		var count = 0;
		for (var at = text.IndexOf(value, StringComparison.Ordinal); at >= 0; at = text.IndexOf(value, at + 1, StringComparison.Ordinal))
			count++;
		return count;
	}

	static Dictionary<string, string?> With(Dictionary<string, string?>? files, string[] names, string? content)
	{
		var all = new Dictionary<string, string?>(files ?? []);
		foreach (var file in names)
			all[file] = content;
		return all;
	}

	/// <summary>A repo whose base commit holds this tree's copy of the check's files, and whose head commit, checked out, is the PR.</summary>
	sealed class PullRequest : IDisposable
	{
		readonly TempFolder scratch = new();
		readonly Dictionary<string, string> git;
		readonly Check check;
		readonly string work;
		int runs;

		public PullRequest(Check check, Dictionary<string, string?>? headFiles, bool baseHasChecker = true)
		{
			this.check = check;
			git = GitEnvironment.Isolated(scratch.Folder("home"));
			work = scratch.Folder("work");
			Git("init", "-q", "-b", "main");
			var baseFiles = new Dictionary<string, string?>(check.BaseFiles ?? []);
			if (baseHasChecker)
			{
				foreach (var file in check.Files)
					baseFiles[file] = File.ReadAllText(Repo.Path(file));
			}
			Write(baseFiles);
			Commit("base");
			BaseSha = Git("rev-parse", "HEAD").Trim();
			Git("checkout", "-q", "-b", "fix/256-pr");
			Write(headFiles ?? []);
			Commit("head");
			HeadSha = Git("rev-parse", "HEAD").Trim();
		}

		public string BaseSha { get; }

		public string HeadSha { get; }

		public void Dispose() => scratch.Dispose();

		public string Git(params string[] args)
		{
			var done = Processes.Run("git", args, git, workingDirectory: work);
			Assert.True(done.ExitCode == 0, $"git {string.Join(' ', args)} failed: {done.Stderr}");
			return done.Stdout;
		}

		void Write(Dictionary<string, string?> files)
		{
			foreach (var (name, content) in files)
			{
				var path = Path.Join(work, name);
				if (content is null)
				{
					File.Delete(path);
					continue;
				}
				Directory.CreateDirectory(Path.GetDirectoryName(path)!);
				File.WriteAllText(path, content);
			}
		}

		void Commit(string message)
		{
			Git("add", "-A");
			Git("commit", "-q", "--allow-empty", "-m", message);
		}

		/// <summary>Runs the take step, then the check's step, until one fails: its exit code (0 when none did) and all they printed.</summary>
		public (int Code, string Output) Run(Dictionary<string, string> inputs, string? baseSha = null)
		{
			var runner = scratch.Folder($"runner{++runs}");
			var output = new StringBuilder();
			foreach (var name in (string[])[TakeStep, check.Step])
			{
				var step = WorkflowFiles.Step(check.Workflow, check.Job, name);
				Assert.DoesNotContain("${{", step.Run, StringComparison.Ordinal);
				var env = new Dictionary<string, string>(StringComparer.Ordinal)
				{
					["GITHUB_WORKSPACE"] = work,
					["RUNNER_TEMP"] = runner,
					["GITHUB_EVENT_NAME"] = "pull_request",
				};
				foreach (var (variable, value) in step.Env)
				{
					if (value is BaseShaExpression or BaseShaOrPushExpression)
						env[variable] = baseSha ?? BaseSha;
					else if (inputs.TryGetValue(variable, out var given))
						env[variable] = given;
					else
						Assert.Fail($"{check.Workflow}'s \"{name}\" sets {variable} to {value}, which this test doesn't give");
				}
				var done = Steps.RunStep(step with { Env = env }, env, workingDirectory: work);
				output.Append(done.Stdout).Append(done.Stderr);
				if (done.ExitCode != 0)
					return (done.ExitCode, output.ToString());
			}
			return (0, output.ToString());
		}
	}
}
