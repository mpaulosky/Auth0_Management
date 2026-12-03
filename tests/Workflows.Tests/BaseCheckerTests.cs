using System.Text;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

using YamlDotNet.RepresentationModel;

namespace Workflows.Tests;

// The required checks that judge a PR's content with a script from the repo run the base's copy of that script, never the PR's
// (#256, owner decision Q91 1, G6), so a PR can't rewrite the checker that judges it. Each job takes the checker's files from
// github.event.pull_request.base.sha with git show into RUNNER_TEMP/base, outside the checkout, in a step of its own ("Take the base's
// checker"), and the required step runs that copy over the PR's data. markdownlint also runs on a push to main and on a dispatch, where
// there is no PR: from main the commit checked out (github.sha) is the base; any other ref, and any other event, fails. A PR that changes a checker is
// judged by main's copy until it merges; Hook tests still runs the PR's own copy against its own tests.
//
// No GitHub: the two steps are read out of the YAML and run with Steps.RunStep in a throwaway repo whose base commit holds this tree's
// checker and whose head commit is the PR. The head stands in for the merge commit a pull_request checkout (fetch-depth 0) leaves, and
// for the pushed commit on a push. Each step's env is evaluated from its ${{ }} expression against the event the test models, so a step
// that reads the wrong field of the event fails.
public sealed partial class BaseCheckerTests
{
	const string TakeStep = "Take the base's checker";
	const string BaseShaExpression = "${{ github.event.pull_request.base.sha }}";
	const string Passes = "#!/usr/bin/env bash\nexit 0\n";
	const string Refuses = "#!/usr/bin/env bash\necho \"refused by the PR's checker\"\nexit 1\n";
	const string ConfigPins = ".github/ci/tests/config-pins.test.sh";
	const string NotASha = "The base commit isn't a commit SHA";
	// Split so AdrLinkTests, which wants every ADR path in the repository to name a record, doesn't read this one: only the PR adds it.
	const string Adr = "docs/adr/" + "0042-a-record-the-pr-adds.md";

	/// <summary>
	/// A required check: its workflow, job and step, the exact command the step runs, the variable its take step reads the base SHA
	/// from, the checker's files, and a good and a bad PR for it: the event's fields the steps read, and the files the PR adds.
	/// </summary>
	sealed record Check(string Workflow, string Job, string Step, string Run, string BaseVariable, string[] Files, Input Good,
		Input Bad, Dictionary<string, string?>? BaseFiles = null, bool OnPush = false);

	sealed record Input(Dictionary<string, string> Event, Dictionary<string, string?>? Files = null);

	static readonly Dictionary<string, string> DescriptionEvent = new()
	{
		["github.event.pull_request.number"] = "7",
		["github.event.pull_request.user.login"] = "someone",
		["github.event.pull_request.title"] = "fix: Good title",
	};

	static readonly Dictionary<string, Check> Checks = new()
	{
		// The good body cites an ADR only the PR adds, so it passes only when the checker's root is the PR's tree.
		["PR description"] = new("pr-description.yml", "description", "Check the PR description",
			"bash \"$RUNNER_TEMP/base/.github/ci/check-pr-description.sh\" \"$GITHUB_WORKSPACE\"", "BASE_SHA",
			[".github/ci/check-pr-description.sh", ConfigPins],
			Good: new(new(DescriptionEvent)
			{
				["github.event.pull_request.body"] =
					$"## Why\n\nSee [the record](https://github.com/mpaulosky/Auth0_Management/blob/main/{Adr}).\n\n## Review rounds\n\nNone yet.\n",
			}, new() { [Adr] = "# 42. A record the PR adds\n" }),
			Bad: new(new(DescriptionEvent) { ["github.event.pull_request.body"] = "## Why\n\nA reason.\n\n## Review rounds\n\nnot a record\n" })),
		["PR title"] = new("pr-title.yml", "title", "Check the PR title",
			"bash \"$RUNNER_TEMP/base/scripts/check-pr-title.sh\" \"$TITLE\"", "BASE_SHA",
			["scripts/check-pr-title.sh"],
			Good: new(new() { ["github.event.pull_request.title"] = "fix: Good title" }),
			Bad: new(new() { ["github.event.pull_request.title"] = "not a title" })),
		["Branch name"] = new("ci.yml", "branch-name", "Check the branch name",
			"bash \"$RUNNER_TEMP/base/scripts/check-branch-name.sh\" --pr --author \"$PR_AUTHOR\" \"$HEAD_REF\"", "BASE_SHA",
			["scripts/check-branch-name.sh"],
			Good: new(new() { ["github.head_ref"] = "fix/256-good", ["github.event.pull_request.user.login"] = "someone" }),
			Bad: new(new() { ["github.head_ref"] = "not-a-branch", ["github.event.pull_request.user.login"] = "someone" })),
		["markdownlint"] = new("lint-markdown.yml", "markdownlint", "Check the release blog posts",
			"bash \"$RUNNER_TEMP/base/.github/ci/check-blog-posts.sh\" \"$GITHUB_WORKSPACE\"", "PR_BASE_SHA",
			[".github/ci/check-blog-posts.sh", ConfigPins],
			Good: new([], new() { ["docs/blogs/2026-12-03-pr-7-x.md"] = "A post.\n" }),
			Bad: new([], new() { ["docs/blogs/2026-12-03-pr-7-x.md"] = "A [link](no-such-file.md).\n" }),
			BaseFiles: new() { ["docs/blogs/2026-12-01-pr-1-x.md"] = "A post.\n" }, OnPush: true),
	};

	public static TheoryData<string> CheckNames => [.. Checks.Keys];

	public static TheoryData<string> PushedCheckNames => [.. Checks.Where(check => check.Value.OnPush).Select(check => check.Key)];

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

	// The required step runs the base's copy, with the PR's tree as the root where the checker takes one, and the arguments it took
	// before #256. The take step reads the base SHA from the event's pull_request alone, never a fallback the PR's checkout satisfies.
	[Theory]
	[MemberData(nameof(CheckNames))]
	public void RequiredStep_RunsTheBasesCopy_NotThePrs(string name)
	{
		var check = Checks[name];
		var run = WorkflowFiles.Step(check.Workflow, check.Job, check.Step).Run;

		Assert.Equal(check.Run, run.Trim());
		Assert.Equal(1, Occurrences(run, check.Files[0]));
		Assert.Equal(new Dictionary<string, string> { [check.BaseVariable] = BaseShaExpression },
			WorkflowFiles.Step(check.Workflow, check.Job, TakeStep).Env);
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
	// code is the check's. The run tests below fail the same mutants by their behaviour; this names the forms a reader would write.
	[Theory]
	[MemberData(nameof(CheckNames))]
	public void NoStep_IgnoresTheChecksExitCode(string name)
	{
		var check = Checks[name];
		var job = Job(check);

		Assert.Null(Text(job, "continue-on-error"));
		Assert.All(StepsOf(job), step => Assert.Null(Text(step, "continue-on-error")));
		foreach (var step in (string[])[TakeStep, check.Step])
			Assert.DoesNotMatch(IgnoredExitCode(), WorkflowFiles.Step(check.Workflow, check.Job, step).Run);
	}

	[GeneratedRegex(@"\|\|\s*(true|:|exit\s+0)(?![\w-])|;\s*(true|:)\s*$|set\s+\+(e|o\s+errexit)", RegexOptions.Multiline)]
	private static partial Regex IgnoredExitCode();

	[Theory]
	[InlineData("ok || true")]
	[InlineData("ok || :")]
	[InlineData("ok ||:")]
	[InlineData("ok || : # a comment")]
	[InlineData("ok || exit 0")]
	[InlineData("ok; true")]
	[InlineData("ok; :")]
	[InlineData("set +e")]
	[InlineData("set +o errexit")]
	[InlineData("ok; true\nnext line")]
	[InlineData("ok; :\nnext")]
	[InlineData("set -e\nok || true\nmore")]
	[InlineData("ok; true  ")]
	[InlineData("ok; :  \nnext")]
	[InlineData("ok; true\r\nnext")]
	public void TheIgnoredExitCodeScan_FindsEachForm(string run) => Assert.Matches(IgnoredExitCode(), run);

	[Theory]
	[InlineData("ok || truefalse")]
	[InlineData("ok || exit 1")]
	[InlineData("a::b")]
	[InlineData("ok; true-ish thing")]
	[InlineData("a;\ntrue_thing")]
	public void TheIgnoredExitCodeScan_LeavesTheRestAlone(string run) => Assert.DoesNotMatch(IgnoredExitCode(), run);

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void TheBasesChecker_FailsABadPr(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Bad.Files);

		var (code, output) = pr.Run(check.Bad.Event);

		Assert.True(code != 0, output);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void TheBasesChecker_PassesAGoodPr(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files);

		var (code, output) = pr.Run(check.Good.Event);

		Assert.True(code == 0, output);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void APrThatRewritesTheCheckerToPass_StillFailsWhenItsBad(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Bad.Files, check.Files, Passes));

		var (code, output) = pr.Run(check.Bad.Event);

		Assert.True(code != 0, output);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void APrThatRewritesTheCheckerToRefuse_IsJudgedByTheBase(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Good.Files, check.Files, Refuses));

		var (code, output) = pr.Run(check.Good.Event);

		Assert.True(code == 0, output);
		Assert.DoesNotContain("refused by the PR's checker", output, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void APrThatDeletesTheChecker_StillFailsWhenItsBad(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Bad.Files, check.Files, null));

		var (code, output) = pr.Run(check.Bad.Event);

		Assert.True(code != 0, output);
	}

	// Malformed input: a base SHA that isn't one. An empty one would make git show read the index (the PR's files), and a ref name or an
	// abbreviation would read whatever it names, so each fails on its shape before git reads anything, even for a PR whose own checker
	// passes everything. The 7- and 39-character prefixes name a real commit git would resolve; the 41-character, padded and
	// newline-ended forms fail on their shape alone.
	[Theory]
	[MemberData(nameof(CheckNames))]
	public void AMalformedBaseSha_Fails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Good.Files, check.Files, Passes));

		string[] malformed =
		[
			"", "HEAD", "main", "0123abc", pr.BaseSha.ToUpperInvariant(), pr.BaseSha + "\n" + pr.HeadSha,
			pr.BaseSha[..7], pr.BaseSha[..39], pr.BaseSha + "0", pr.BaseSha + " ", " " + pr.BaseSha, pr.BaseSha + "\n",
		];
		foreach (var sha in malformed)
		{
			var (code, output) = pr.Run(check.Good.Event, baseSha: sha);

			Assert.True(code != 0, $"base SHA \"{sha}\":\n{output}");
			Assert.Contains($"::error::{NotASha}", output, StringComparison.Ordinal);
		}
	}

	// The gate failing to run: a base commit git can't read, or one without the checker, fails the check.
	[Theory]
	[MemberData(nameof(CheckNames))]
	public void ABaseTheCheckerCantBeReadFrom_Fails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Good.Files, check.Files, Passes));

		var (code, output) = pr.Run(check.Good.Event, baseSha: new string('0', 40));

		Assert.True(code != 0, output);
		Assert.Contains("::error::Can't read", output, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void ABaseWithoutTheChecker_Fails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files, baseHasChecker: false);

		var (code, output) = pr.Run(check.Good.Event);

		Assert.True(code != 0, output);
		Assert.Contains("::error::Can't read", output, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void TheCheckout_IsLeftAsItWasFound(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files);

		var (code, output) = pr.Run(check.Good.Event);

		Assert.True(code == 0, output);
		Assert.Equal("", pr.Git("status", "--porcelain", "--ignored"));
	}

	// On a push to main or a dispatch from main there is no PR: the commit checked out is main's, so its own checker judges it.
	[Theory]
	[MemberData(nameof(PushedCheckNames))]
	public void OnAPushOrADispatch_TheCommitCheckedOutJudges(string name)
	{
		var check = Checks[name];
		foreach (var eventName in (string[])["push", "workflow_dispatch"])
		{
			using (var pushed = new PullRequest(check, check.Good.Files))
			{
				var (code, output) = pushed.Run(check.Good.Event, eventName: eventName);
				Assert.True(code == 0, $"{eventName}:\n{output}");
			}

			using var refused = new PullRequest(check, With(check.Good.Files, check.Files, Refuses));
			var (refusedCode, refusedOutput) = refused.Run(check.Good.Event, eventName: eventName);
			Assert.True(refusedCode != 0, $"{eventName}:\n{refusedOutput}");
			Assert.Contains("refused by the PR's checker", refusedOutput, StringComparison.Ordinal);
		}
	}

	// A dispatch can be started on any branch, a PR's too, and its check run lands on that branch's head: there the commit checked out
	// is the PR's, so the step fails rather than let it judge itself. The push trigger is main's alone; the guard holds it all the same.
	[Theory]
	[MemberData(nameof(PushedCheckNames))]
	public void OnAPushOrADispatchFromAnotherRef_TheTakeStepFails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Bad.Files, check.Files, Passes));

		foreach (var eventName in (string[])["push", "workflow_dispatch"])
		{
			foreach (var gitRef in (string[])["refs/heads/fix/7-a-pr", "refs/heads/main-x", "refs/heads/mainline", "refs/tags/main",
				"refs/pull/7/merge", "main", " refs/heads/main", "refs/heads/main\n", ""])
			{
				var (code, output) = pr.Run(check.Bad.Event, eventName: eventName, gitRef: gitRef);

				Assert.True(code != 0, $"{eventName} on \"{gitRef}\":\n{output}");
				Assert.Contains($"::error::Only main's commit can judge itself, and this {eventName} run is on {gitRef}.", output,
					StringComparison.Ordinal);
			}
		}
	}

	// An event the job wasn't written for has no known base, so it fails rather than guess one: its checkout could be a PR's. A
	// pull_request_target carries the PR, base SHA and all, so only the event's own arm can refuse it.
	[Theory]
	[MemberData(nameof(PushedCheckNames))]
	public void OnAnyOtherEvent_TheTakeStepFails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Bad.Files, check.Files, Passes));

		foreach (var eventName in (string[])["pull_request_target", "merge_group", ""])
		{
			var (code, output) = pr.Run(check.Bad.Event, eventName: eventName);

			Assert.True(code != 0, $"event \"{eventName}\":\n{output}");
			Assert.Contains("::error::This job has no base to read the checker from", output, StringComparison.Ordinal);
		}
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

	[GeneratedRegex(@"\A\$\{\{\s*(?<path>[\w.]+)\s*\}\}\z")]
	private static partial Regex Expression();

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

		/// <summary>
		/// Runs the take step, then the check's step, until one fails, for an <paramref name="eventName"/> event whose fields are
		/// <paramref name="fields"/>: its exit code (0 when none did) and all they printed. A pull_request's (and a pull_request_target's)
		/// base is the base commit (or <paramref name="baseSha"/>); any other event has no pull_request. github.sha is the head commit
		/// either way, and github.ref is <paramref name="gitRef"/>, else the PR's merge ref on a PR event and main's on any other.
		/// </summary>
		public (int Code, string Output) Run(Dictionary<string, string> fields, string? baseSha = null, string eventName = "pull_request",
			string? gitRef = null)
		{
			var pullRequest = eventName is "pull_request" or "pull_request_target";
			var context = new Dictionary<string, string>(StringComparer.Ordinal) { ["github.sha"] = HeadSha };
			foreach (var (path, value) in fields)
			{
				if (pullRequest || !path.StartsWith(PullRequestField, StringComparison.Ordinal))
					context[path] = value;
			}
			if (pullRequest)
				context["github.event.pull_request.base.sha"] = baseSha ?? BaseSha;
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
					["GITHUB_EVENT_NAME"] = eventName,
					["GITHUB_SHA"] = HeadSha,
					["GITHUB_REF"] = gitRef ?? (pullRequest ? "refs/pull/7/merge" : "refs/heads/main"),
				};
				foreach (var (variable, value) in step.Env)
					env[variable] = Evaluate(name, variable, value, context, pullRequest);
				var done = Steps.RunStep(step with { Env = env }, env, workingDirectory: work);
				output.Append(done.Stdout).Append(done.Stderr);
				if (done.ExitCode != 0)
					return (done.ExitCode, output.ToString());
			}
			return (0, output.ToString());
		}

		const string PullRequestField = "github.event.pull_request.";

		// ${{ field }}: the field's value. On an event with no pull_request its fields are empty, as GitHub does. Any other field the
		// test doesn't give fails it, so a step that reads the wrong field fails. Any other expression fails too: the pins allow none.
		string Evaluate(string step, string variable, string value, Dictionary<string, string> context, bool pullRequest)
		{
			if (!value.Contains("${{", StringComparison.Ordinal))
				return value;
			var match = Expression().Match(value);
			Assert.True(match.Success, $"{check.Workflow}'s \"{step}\" sets {variable} to {value}, an expression this test can't read");
			var path = match.Groups["path"].Value;
			if (context.TryGetValue(path, out var given))
				return given;
			if (!pullRequest && path.StartsWith(PullRequestField, StringComparison.Ordinal))
				return "";
			Assert.Fail($"{check.Workflow}'s \"{step}\" sets {variable} to {value}, which this test doesn't give");
			return "";
		}
	}
}
