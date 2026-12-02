using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// #52's PR B: the release blog's AI summary comes from Claude Code with CLAUDE_CODE_OAUTH_TOKEN, not from the Messages API with
// ANTHROPIC_API_KEY. In release.yml and backfill-blog-posts.yml alike, three jobs share the work:
//
// - prompts, in no environment and with read-only scopes, checks out main, builds backfill_blog_posts.cs and writes one prompt per PR
//   whose post the run will write. It uploads them as an artifact and names those PRs in its prs output.
// - summarize, in the release environment, which holds the token, runs no checkout, no build and no action but the artifact ones. Its
//   one step that names the token runs the pinned CLI with every tool, MCP server and settings file off, from fresh folders under
//   RUNNER_TEMP. A step with no secret checks Claude's events, fails the job on any sign of a tool, and keeps each good summary as
//   <n>.md, which the job's last step uploads.
// - docs (release.yml) and backfill (backfill-blog-posts.yml) download the summaries only when summarize kept some, and hand the
//   folder and prompts' list to the script, which reads them as untrusted data.
//
// The check step runs here against planted event streams, as the workflow runs it.
public partial class ReleaseSummaryJobTests
{
	const string Token = "${{ secrets.CLAUDE_CODE_OAUTH_TOKEN }}";

	// Each workflow and the job in it that writes the posts.
	public static TheoryData<string, string> Workflows => new()
	{
		{ "release.yml", "docs" },
		{ "backfill-blog-posts.yml", "backfill" },
	};

	public static TheoryData<string> WorkflowNames => ["release.yml", "backfill-blog-posts.yml"];

	static JsonObject Jobs(string workflow) => WorkflowFiles.Json(workflow)["jobs"]!.AsObject();

	static JsonObject Job(string workflow, string job) => Jobs(workflow)[job] as JsonObject ?? throw new InvalidDataException($"{workflow} has no {job} job");

	static List<JsonObject> StepsOf(string workflow, string job) => [.. (Job(workflow, job)["steps"] as JsonArray ?? []).OfType<JsonObject>()];

	static string Text(JsonNode? node) => WorkflowFiles.Text(node);

	static JsonObject StepNamed(string workflow, string job, string name) =>
		Assert.Single(StepsOf(workflow, job), step => Text(step["name"]) == name || Text(step["id"]) == name);

	// Every scalar under node, keys and values.
	static IEnumerable<string> Scalars(JsonNode? node) => node switch
	{
		JsonObject map => map.SelectMany(pair => Scalars(pair.Value).Prepend(pair.Key)),
		JsonArray list => list.SelectMany(Scalars),
		null => [],
		_ => [Text(node)],
	};

	static string Uses(JsonObject step) => Text(step["uses"]);

	// ── The prompts job ──

	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void Prompts_RunsInNoEnvironment_WithReadOnlyScopes(string workflow)
	{
		var job = Job(workflow, "prompts");

		Assert.Null(job["environment"]);
		Assert.True(JsonNode.DeepEquals(job["permissions"], new JsonObject { ["contents"] = "read", ["pull-requests"] = "read" }), job["permissions"]?.ToJsonString());
		Assert.DoesNotContain(Scalars(job), value => Regex.IsMatch(value, @"secrets\.(?!GITHUB_TOKEN\b)", RegexOptions.IgnoreCase));
	}

	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void Prompts_ChecksOutWithoutACredential_AndWritesPromptsUnderRunnerTemp(string workflow)
	{
		var steps = StepsOf(workflow, "prompts");
		var checkout = Assert.Single(steps, step => Uses(step).StartsWith("actions/checkout@", StringComparison.Ordinal));
		var write = StepNamed(workflow, "prompts", "prompts");
		var upload = steps[^1];

		Assert.Equal("false", Text(checkout["with"]?["persist-credentials"]));
		Assert.Contains("--prompts-dir \"$RUNNER_TEMP/prompts\"", Text(write["run"]), StringComparison.Ordinal);
		Assert.StartsWith("actions/upload-artifact@", Uses(upload), StringComparison.Ordinal);
		Assert.Equal("release-prompts", Text(upload["with"]?["name"]));
		Assert.Equal("${{ runner.temp }}/prompts", Text(upload["with"]?["path"]));
		Assert.Equal("${{ steps.prompts.outputs.prs }}", Text(Job(workflow, "prompts")["outputs"]?["prs"]));
	}

	// ── The summarize job ──

	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void Summarize_RunsInTheReleaseEnvironment_OnAGitHubHostedRunner_WithNoScopes(string workflow)
	{
		var job = Job(workflow, "summarize");

		Assert.Equal("release", Text(job["environment"]));
		Assert.Equal("ubuntu-latest", Text(job["runs-on"]));
		Assert.True(JsonNode.DeepEquals(job["permissions"], new JsonObject()), job["permissions"]?.ToJsonString());
		Assert.Equal("prompts", Text(job["needs"]));
		Assert.Contains("needs.prompts.outputs.prs != ''", Text(job["if"]), StringComparison.Ordinal);
		Assert.Null(job["env"]);
	}

	// No checkout, no build and no action but the artifact ones: nothing that runs before the token's step can write GITHUB_ENV or
	// GITHUB_PATH and catch it.
	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void Summarize_RunsNoCheckoutNoBuild_AndNoActionButTheArtifactOnes(string workflow)
	{
		var steps = StepsOf(workflow, "summarize");

		Assert.All(steps.Where(step => step["uses"] is not null), step =>
			Assert.Matches(@"\Aactions/(upload|download)-artifact@[0-9a-f]{40}\z", Uses(step)));
		Assert.All(steps, step => Assert.DoesNotMatch(@"\b(dotnet|npm (install|ci|exec)|npx|pip|setup-)\b", Text(step["run"])));
	}

	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void OAuthToken_IsNamedOnce_InTheClaudeStepsEnv(string workflow)
	{
		var text = File.ReadAllText(Repo.Path(".github", "workflows", workflow));
		var claude = StepNamed(workflow, "summarize", "claude");

		Assert.Single(Regex.Matches(text, "CLAUDE_CODE_OAUTH_TOKEN", RegexOptions.IgnoreCase), match => text[..match.Index].EndsWith("secrets.", StringComparison.OrdinalIgnoreCase));
		Assert.Equal(Token, Text(claude["env"]?["CLAUDE_CODE_OAUTH_TOKEN"]));
	}

	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void ClaudeStep_GetsNoOtherEnv_AndNoGitHubToken(string workflow)
	{
		var claude = StepNamed(workflow, "summarize", "claude");

		Assert.Equal(["CLAUDE_CODE_OAUTH_TOKEN"], claude["env"]!.AsObject().Select(pair => pair.Key));
		Assert.DoesNotMatch(@"GH_TOKEN|GITHUB_TOKEN", Text(claude["run"]));
	}

	// The CLAUDE.md lookup walks up from the working directory, and the user settings come from HOME: both start empty, outside the
	// checkout's folder, before claude runs.
	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void ClaudeStep_RunsFromFreshFoldersUnderRunnerTemp(string workflow)
	{
		var run = Text(StepNamed(workflow, "summarize", "claude")["run"]);
		var call = run.IndexOf("\"$claude\" -p", StringComparison.Ordinal);

		Assert.True(call > 0, run);
		foreach (var line in (string[])["unset CLAUDE_CONFIG_DIR", "work=\"$(mktemp -d \"$RUNNER_TEMP/claude-cwd.XXXXXX\")\"",
			"home=\"$(mktemp -d \"$RUNNER_TEMP/claude-home.XXXXXX\")\"", "cd \"$work\"", "export HOME=\"$home\""])
		{
			var at = run.IndexOf(line, StringComparison.Ordinal);
			Assert.True(at >= 0 && at < call, $"'{line}' doesn't come before claude runs: {run}");
		}
	}

	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void ClaudeCommand_TurnsOffEveryToolServerAndSetting_AndStreamsItsEvents(string workflow)
	{
		var run = Text(StepNamed(workflow, "summarize", "claude")["run"]);
		var command = Regex.Match(run, @"""\$claude"" -p(?:[^\n]*\\\n)*[^\n]*").Value;

		foreach (var flag in (string[])["--tools \"\"", "--strict-mcp-config", "--setting-sources user", "--disable-slash-commands", "--no-session-persistence",
			"--include-hook-events", "--output-format stream-json", "--verbose", "< \"$prompt\"", "2> \"$events/$n.stderr\""])
		{
			Assert.Contains(flag, command, StringComparison.Ordinal);
		}
		foreach (var flag in (string[])["--bare", "--allowedTools", "--allowed-tools", "--mcp-config", "--settings", "--dangerously", "--add-dir"])
			Assert.DoesNotContain(flag, run, StringComparison.Ordinal);
	}

	// The CLI is the platform package at a pinned version, checked against its registry integrity, never run through npm's install scripts,
	// and it has to list each flag the claude step relies on.
	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void InstallStep_PinsTheCliAndItsIntegrity_AndChecksItsFlags(string workflow)
	{
		var install = StepNamed(workflow, "summarize", "Install Claude Code");
		var run = Text(install["run"]);

		Assert.Matches(@"\A[0-9]+\.[0-9]+\.[0-9]+\z", Text(install["env"]?["CLAUDE_CODE_VERSION"]));
		Assert.Matches(@"\Asha512-[A-Za-z0-9+/]{86}==\z", Text(install["env"]?["CLAUDE_CODE_INTEGRITY"]));
		Assert.Contains("npm pack", run, StringComparison.Ordinal);
		Assert.Contains("\"$CLAUDE_CODE_INTEGRITY\"", run, StringComparison.Ordinal);
		foreach (var flag in (string[])["--tools", "--strict-mcp-config", "--setting-sources", "--disable-slash-commands", "--no-session-persistence", "--include-hook-events"])
			Assert.Contains(flag, run, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void Summarize_ChecksTheEventsBeforeItUploads_AndUploadsLast(string workflow)
	{
		var steps = StepsOf(workflow, "summarize");
		var names = steps.Select(step => Text(step["id"]) is { Length: > 0 } id ? id : Text(step["name"])).ToList();
		var upload = steps[^1];

		Assert.Equal(["prompts", "Install Claude Code", "claude", "check", "Upload the summaries"], names);
		Assert.StartsWith("actions/upload-artifact@", Uses(upload), StringComparison.Ordinal);
		Assert.Equal("release-summaries", Text(upload["with"]?["name"]));
		Assert.Equal("${{ runner.temp }}/summaries", Text(upload["with"]?["path"]));
		Assert.Equal(1, upload["with"]?["retention-days"]?.GetValue<long>());
		Assert.Equal("steps.prompts.outcome == 'success' && steps.check.outputs.summaries != '0'", Text(upload["if"]));
		Assert.Equal("${{ steps.check.outputs.summaries }}", Text(Job(workflow, "summarize")["outputs"]?["summaries"]));
		Assert.Null(StepNamed(workflow, "summarize", "Download the prompts")["with"]?["run-id"]);
	}

	// The prompts artifact keeps a day, and a run's job outputs outlive it. A later "Re-run failed jobs" that takes summarize in can't
	// download it: summarize then skips every step after the download and keeps no summary, so the job goes green with nothing for the
	// posts job to download, and the posts go out without their summaries. Nothing a re-run does can bring the artifact back, so a red
	// summarize would only be noise; the download's own error annotation still names the cause.
	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void Summarize_SkipsCleanly_WhenThePromptsArtifactIsGone(string workflow)
	{
		var steps = StepsOf(workflow, "summarize");
		var download = steps[0];

		Assert.Equal("Download the prompts", Text(download["name"]));
		Assert.Equal("prompts", Text(download["id"]));
		Assert.True(download["continue-on-error"] is JsonValue value && Text(value) == "true",
			$"{workflow}'s \"Download the prompts\" doesn't set continue-on-error: true");
		Assert.All(steps.Skip(1), step => Assert.StartsWith("steps.prompts.outcome == 'success'", Text(step["if"]), StringComparison.Ordinal));
	}

	// One copy of the job in both workflows, so a fix to one can't miss the other.
	[Fact]
	public void Summarize_IsTheSameJob_InBothWorkflows() =>
		Assert.True(JsonNode.DeepEquals(Job("release.yml", "summarize"), Job("backfill-blog-posts.yml", "summarize")),
			"release.yml's and backfill-blog-posts.yml's summarize jobs differ");

	// "Re-run failed jobs" re-runs prompts and summarize as dependents of a failed job, in the same run, and upload-artifact fails with
	// a 409 on a name that run already holds unless it overwrites. A failed prompts upload skips summarize, so the posts lose every
	// summary on the usual way to recover a release. The downloads take the run's artifact by name, so they get the latest upload.
	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void EveryArtifactUpload_Overwrites_SoARerunKeepsItsSummaries(string workflow)
	{
		var uploads = Jobs(workflow).Select(job => job.Key).SelectMany(job => StepsOf(workflow, job).Select(step => (job, step)))
			.Where(pair => Uses(pair.step).StartsWith("actions/upload-artifact@", StringComparison.Ordinal)).ToList();

		Assert.Equal(["prompts: Upload the prompts", "summarize: Upload the summaries"], uploads.Select(pair => $"{pair.job}: {Text(pair.step["name"])}"));
		Assert.All(uploads, pair => Assert.True(pair.step["with"]?["overwrite"] is JsonValue value && Text(value) == "true",
			$"{workflow}'s {pair.job} job's \"{Text(pair.step["name"])}\" doesn't set overwrite: true"));
	}

	// ── The job that writes the posts ──

	[Theory]
	[MemberData(nameof(Workflows))]
	public void PostsJob_DownloadsThisRunsSummaries_OnlyWhenSummarizeKeptSome(string workflow, string job)
	{
		var body = Job(workflow, job);
		var download = StepNamed(workflow, job, "Download the summaries");
		var with = download["with"]!.AsObject();

		Assert.Contains("summarize", (body["needs"] as JsonArray ?? []).Select(Text));
		Assert.Contains("prompts", (body["needs"] as JsonArray ?? []).Select(Text));
		Assert.StartsWith("actions/download-artifact@", Uses(download), StringComparison.Ordinal);
		Assert.Equal(["name", "path"], with.Select(pair => pair.Key).Order(StringComparer.Ordinal));
		Assert.Equal("release-summaries", Text(with["name"]));
		Assert.Equal("${{ runner.temp }}/summaries", Text(with["path"]));
		Assert.Equal("needs.summarize.result == 'success' && needs.summarize.outputs.summaries != '0' && needs.summarize.outputs.summaries != ''",
			Text(download["if"]));
		// The summaries artifact keeps a day, but summarize's outputs outlive it: a "Re-run failed jobs" of this job a day later finds no
		// artifact. That costs the summaries, never the posts, and the script reads a missing folder as no summaries.
		Assert.True(download["continue-on-error"] is JsonValue value && Text(value) == "true",
			$"{workflow}'s {job} job's \"Download the summaries\" doesn't set continue-on-error: true");
	}

	[Theory]
	[MemberData(nameof(Workflows))]
	public void PostsJob_HandsTheScriptTheSummariesAndPromptsList(string workflow, string job)
	{
		var write = StepNamed(workflow, job, "docs");

		Assert.Contains("--summaries-dir \"$RUNNER_TEMP/summaries\" --summary-prs \"$SUMMARY_PRS\"", Text(write["run"]), StringComparison.Ordinal);
		Assert.Equal("${{ needs.prompts.outputs.prs }}", Text(write["env"]?["SUMMARY_PRS"]));
	}

	[Theory]
	[MemberData(nameof(Workflows))]
	public void PostsJob_HoldsNeitherClaudeSecret(string workflow, string job) =>
		Assert.DoesNotContain(Scalars(Job(workflow, job)), value => Regex.IsMatch(value, "CLAUDE_CODE_OAUTH_TOKEN|ANTHROPIC_API_KEY", RegexOptions.IgnoreCase));

	// ── Graceful degradation ──
	//
	// A job's if: with no status function gets success() added, so it's skipped when any job it needs failed or was skipped. The jobs
	// that write the posts, and release.yml's prompts job, have to run anyway: a failed summarize (or release) job costs the summaries,
	// never the posts.
	//
	// A cancel means stop, so each of those jobs uses !cancelled(), never always(): always() also holds after a cancel, and would
	// spend CLAUDE_CODE_OAUTH_TOKEN and hold the release-main group after a maintainer stopped the run. No job has to run after a
	// cancel for correctness: the next release run, or a dispatch of either workflow, writes the post for any Release main has none for.

	// The if: without its ${{ }} wrapper, if it has one.
	static string Condition(string workflow, string job) =>
		Regex.Replace(Text(Job(workflow, job)["if"]).Trim(), @"\A\$\{\{\s*(.*?)\s*\}\}\z", "$1", RegexOptions.Singleline);

	[Fact]
	public void BackfillJob_RunsAfterAFailedOrSkippedSummarize_UnlessTheRunIsCancelled() =>
		Assert.Equal("!cancelled() && github.ref == 'refs/heads/main'", Condition("backfill-blog-posts.yml", "backfill"));

	[Theory]
	[InlineData("docs")]
	[InlineData("prompts")]
	public void ReleaseJobs_RunAfterAFailedOrSkippedNeed_WhenThePlanSucceeded_UnlessTheRunIsCancelled(string job) =>
		Assert.Equal("!cancelled() && needs.plan.result == 'success'", Condition("release.yml", job));

	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void Summarize_RunsAfterAFailedOrSkippedRelease_UnlessTheRunIsCancelled(string workflow) =>
		Assert.Equal("!cancelled() && needs.prompts.result == 'success' && needs.prompts.outputs.prs != ''", Condition(workflow, "summarize"));

	// Every job in both workflows, so a job added later can't bring always() back: its if: holds after a cancel too.
	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void NoJob_RunsAfterACancel(string workflow) =>
		Assert.All(
			Jobs(workflow),
			job => Assert.DoesNotContain("always()", job.Value?["if"] is { } condition ? Text(condition) : "", StringComparison.Ordinal));

	// ── No ANTHROPIC_API_KEY anywhere ──

	[Fact]
	public void NoWorkflowOrScript_ReadsAnthropicApiKey()
	{
		var files = Directory.EnumerateFiles(Repo.Path(".github", "workflows"))
			.Concat(Directory.EnumerateFiles(Repo.Path(".github", "scripts"), "*.cs"))
			.Concat(Directory.EnumerateFiles(Repo.Path(".github", "ci"), "*.sh"));

		Assert.Empty(files.Where(file => File.ReadAllText(file).Contains("ANTHROPIC_API_KEY", StringComparison.OrdinalIgnoreCase)).Select(Path.GetFileName));
	}

	// ── The claude step, run ──

	// A stand-in for the CLI at the path the install step leaves it: it fails for a prompt that says so, and otherwise streams one event.
	const string FakeClaude = """
		#!/bin/bash
		prompt="$(cat)"
		case "$prompt" in
		  *fail*) echo "the call failed" >&2; exit 3 ;;
		esac
		printf '%s\n' '{"type":"system","subtype":"init","tools":[],"mcp_servers":[]}'
		""";

	// One failed call costs only that PR's summary: the step goes on to the next PR, leaves a status for each, and exits 0.
	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void ClaudeStep_AFailedCall_LeavesAStatusForEachPr_AndExitsZero(string workflow)
	{
		using var temp = new TempFolder();
		var prompts = temp.Folder("prompts");
		File.WriteAllText(Path.Combine(prompts, "7.txt"), "summarize\n");
		File.WriteAllText(Path.Combine(prompts, "42.txt"), "fail\n");
		File.WriteAllText(Path.Combine(prompts, "99.txt"), "summarize\n");
		var claude = Path.Combine(temp.Folder(Path.Combine("claude-cli", "package")), "claude");
		File.WriteAllText(claude, FakeClaude.ReplaceLineEndings("\n") + "\n");
		File.SetUnixFileMode(claude, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

		var step = WorkflowFiles.Step(workflow, "claude");
		var result = Steps.RunStep(step, new Dictionary<string, string>(step.Env)
		{
			["RUNNER_TEMP"] = temp.Path,
			["ANTHROPIC_MODEL"] = "m",
		});
		var events = Path.Combine(temp.Path, "events");
		var log = result.Stdout + result.Stderr;

		Assert.True(result.ExitCode == 0, log);
		Assert.Equal("0\n", File.ReadAllText(Path.Combine(events, "7.status")));
		Assert.Equal("3\n", File.ReadAllText(Path.Combine(events, "42.status")));
		Assert.Equal("0\n", File.ReadAllText(Path.Combine(events, "99.status")));
		Assert.Contains("\"init\"", File.ReadAllText(Path.Combine(events, "99.jsonl")), StringComparison.Ordinal);
		Assert.Contains("PR #42: claude exited 3.", log, StringComparison.Ordinal);
	}

	// A stand-in that streams a good answer, but for a prompt that says hang it streams its init event and half a result line, then
	// hangs: past the call's timeout, or, for one that also says ignore, past the TERM too, until the kill.
	static readonly string HangingClaude = $$"""
		#!/bin/bash
		prompt="$(cat)"
		case "$prompt" in
		  *ignore*) trap '' TERM ;;
		esac
		case "$prompt" in
		  *hang*) printf '%s\n%s' '{{Init}}' '{{CutLine}}'; sleep 30; exit 0 ;;
		esac
		printf '%s\n' '{{Init}}' '{{Reply}}' '{{Result()}}'
		""";

	// #200: a call that times out, or is killed, mid-line. The claude step and then the check step, as the job runs them, with 1 s
	// calls: the hung PR gets no summary, and the PRs before and after it keep theirs.
	[Theory]
	[InlineData("release.yml", "hang", 124)]
	[InlineData("release.yml", "hang, ignore", 137)]
	[InlineData("backfill-blog-posts.yml", "hang", 124)]
	[InlineData("backfill-blog-posts.yml", "hang, ignore", 137)]
	public void ClaudeStep_ACallKilledMidLine_CostsOnlyThatPrsSummary(string workflow, string prompt, int status)
	{
		using var temp = new TempFolder();
		var prompts = temp.Folder("prompts");
		File.WriteAllText(Path.Combine(prompts, "3.txt"), "summarize\n");
		File.WriteAllText(Path.Combine(prompts, "42.txt"), prompt + "\n");
		File.WriteAllText(Path.Combine(prompts, "99.txt"), "summarize\n");
		var claude = Path.Combine(temp.Folder(Path.Combine("claude-cli", "package")), "claude");
		File.WriteAllText(claude, HangingClaude.ReplaceLineEndings("\n") + "\n");
		File.SetUnixFileMode(claude, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

		var step = WorkflowFiles.Step(workflow, "claude");
		var run = step.Run;
		foreach (var (name, seconds) in (ReadOnlySpan<(string, int)>)[("call", 1), ("kill", 1)])
		{
			Setting(run, name);
			run = Regex.Replace(run, $@"^(\s*{name}=)\d+", $"${{1}}{seconds}", RegexOptions.Multiline);
		}
		var env = new Dictionary<string, string>(step.Env) { ["RUNNER_TEMP"] = temp.Path, ["ANTHROPIC_MODEL"] = "m" };
		var result = Steps.RunStep(step with { Run = run }, env);
		var events = Path.Combine(temp.Path, "events");

		Assert.True(result.ExitCode == 0, result.Stdout + result.Stderr);
		Assert.Equal($"{status}\n", File.ReadAllText(Path.Combine(events, "42.status")));
		Assert.EndsWith(CutLine, File.ReadAllText(Path.Combine(events, "42.jsonl")), StringComparison.Ordinal);

		var output = temp.File("output");
		File.WriteAllText(output, "");
		var check = WorkflowFiles.Step(workflow, "check");
		var checkRun = Steps.RunStep(check, new Dictionary<string, string>(check.Env) { ["RUNNER_TEMP"] = temp.Path, ["GITHUB_OUTPUT"] = output });
		var checkLog = checkRun.Stdout + checkRun.Stderr;

		Assert.True(checkRun.ExitCode == 0, checkLog);
		Assert.Equal(["3.md", "99.md"], Directory.EnumerateFiles(Path.Combine(temp.Path, "summaries")).Select(Path.GetFileName).Order(StringComparer.Ordinal));
		Assert.Contains("summaries=2", File.ReadAllText(output), StringComparison.Ordinal);
		Assert.Contains($"::warning::PR #42 gets no summary: a line jq can't read (claude exited {status}).", checkLog, StringComparison.Ordinal);
	}

	// ── The claude step's time budget (#199) ──
	//
	// The step calls Claude once per PR, one after another, and a regenerate backfill has dozens of PRs. If the job reached its
	// timeout-minutes, GitHub would cancel it mid-loop: check and the upload would never run, and every summary would be lost, the
	// finished ones too. So the step has a budget of its own: it starts a call only when the call's worst case (its timeout and
	// kill-after) still ends inside the budget, and the budget leaves the job a fixed reserve for the download, the install, check and
	// the upload. A PR it doesn't reach gets an empty stream and a status, as a failed call does, and only goes without its summary.

	// The job's timeout-minutes and the step's three numbers, as the step's run sets them.
	const int ReserveSeconds = 300;
	const int CallsInTheBudget = 6;

	static int Setting(string run, string name)
	{
		var match = Regex.Match(run, $@"^\s*{name}=(\d+)\s*(?:#.*)?$", RegexOptions.Multiline);
		Assert.True(match.Success, $"the claude step sets no {name}=<seconds>: {run}");
		return int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
	}

	// The budget is the job's timeout less the reserve, and holds exactly CallsInTheBudget calls at their worst: raising the job's
	// timeout, the budget or the per-call timeout alone breaks one of the two.
	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void ClaudeStep_Budget_CallTimeout_AndJobTimeout_AreTiedTogether(string workflow)
	{
		var run = Text(StepNamed(workflow, "summarize", "claude")["run"]);
		var job = Job(workflow, "summarize")["timeout-minutes"]?.GetValue<long>() ?? throw new InvalidDataException("summarize has no timeout-minutes");
		var budget = Setting(run, "budget");
		var call = Setting(run, "call");
		var kill = Setting(run, "kill");

		Assert.Equal(job * 60 - ReserveSeconds, budget);
		Assert.Equal(budget, CallsInTheBudget * (call + kill));
		Assert.Contains("timeout --kill-after=\"$kill\" \"$call\" \"$claude\" -p", run, StringComparison.Ordinal);
		Assert.Contains("if (( SECONDS + call + kill > budget )); then", run, StringComparison.Ordinal);
	}

	// A stand-in that streams a good answer, after three seconds for a prompt that says slow.
	static readonly string SlowClaude = $$"""
		#!/bin/bash
		prompt="$(cat)"
		case "$prompt" in
		  *slow*) sleep 3 ;;
		esac
		printf '%s\n' '{{Init}}' '{{Reply}}' '{{Result()}}'
		""";

	// The step with a 7 s budget and 5 s calls (4 + 1 kill-after): it starts a call only before second 3. PR 3 is quick and PR 42
	// takes three seconds, so PRs 7 and 99 come after the budget is spent. The step exits 0, leaves a status for every PR, and the
	// check step keeps the two finished summaries and only warns about the two skipped.
	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void ClaudeStep_StopsAtItsBudget_ExitsZero_AndKeepsTheFinishedSummaries(string workflow)
	{
		using var temp = new TempFolder();
		var prompts = temp.Folder("prompts");
		File.WriteAllText(Path.Combine(prompts, "3.txt"), "summarize\n");
		File.WriteAllText(Path.Combine(prompts, "42.txt"), "slow\n");
		File.WriteAllText(Path.Combine(prompts, "7.txt"), "summarize\n");
		File.WriteAllText(Path.Combine(prompts, "99.txt"), "summarize\n");
		var claude = Path.Combine(temp.Folder(Path.Combine("claude-cli", "package")), "claude");
		File.WriteAllText(claude, SlowClaude.ReplaceLineEndings("\n") + "\n");
		File.SetUnixFileMode(claude, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

		var step = WorkflowFiles.Step(workflow, "claude");
		var run = step.Run;
		foreach (var (name, seconds) in (ReadOnlySpan<(string, int)>)[("budget", 7), ("call", 4), ("kill", 1)])
		{
			Setting(run, name);
			run = Regex.Replace(run, $@"^(\s*{name}=)\d+", $"${{1}}{seconds}", RegexOptions.Multiline);
		}
		var env = new Dictionary<string, string>(step.Env) { ["RUNNER_TEMP"] = temp.Path, ["ANTHROPIC_MODEL"] = "m" };
		var result = Steps.RunStep(step with { Run = run }, env);
		var events = Path.Combine(temp.Path, "events");
		var log = result.Stdout + result.Stderr;

		Assert.True(result.ExitCode == 0, log);
		Assert.Equal("0\n", File.ReadAllText(Path.Combine(events, "3.status")));
		Assert.Equal("0\n", File.ReadAllText(Path.Combine(events, "42.status")));
		foreach (var skipped in (int[])[7, 99])
		{
			Assert.Equal("124\n", File.ReadAllText(Path.Combine(events, $"{skipped}.status")));
			Assert.Equal("", File.ReadAllText(Path.Combine(events, $"{skipped}.jsonl")));
			Assert.Contains($"PR #{skipped}: skipped, the step's 7 s budget is spent.", log, StringComparison.Ordinal);
		}

		var output = temp.File("output");
		File.WriteAllText(output, "");
		var check = WorkflowFiles.Step(workflow, "check");
		var checkRun = Steps.RunStep(check, new Dictionary<string, string>(check.Env) { ["RUNNER_TEMP"] = temp.Path, ["GITHUB_OUTPUT"] = output });
		var checkLog = checkRun.Stdout + checkRun.Stderr;

		Assert.True(checkRun.ExitCode == 0, checkLog);
		Assert.Equal(["3.md", "42.md"], Directory.EnumerateFiles(Path.Combine(temp.Path, "summaries")).Select(Path.GetFileName).Order(StringComparer.Ordinal));
		Assert.Contains("summaries=2", File.ReadAllText(output), StringComparison.Ordinal);
		Assert.Contains("::warning::PR #7 gets no summary", checkLog, StringComparison.Ordinal);
		Assert.Contains("::warning::PR #99 gets no summary", checkLog, StringComparison.Ordinal);
	}

	// ── The check step, run ──

	const string Init = """{"type":"system","subtype":"init","tools":[],"mcp_servers":[],"model":"m"}""";
	const string Reply = """{"type":"assistant","message":{"content":[{"type":"text","text":"Adds a thing."}]}}""";

	static string Result(string text = "Adds a thing.\nIt matters.", int turns = 1, bool error = false, string denials = "[]") =>
		$$"""{"type":"result","subtype":"{{(error ? "error_during_execution" : "success")}}","is_error":{{(error ? "true" : "false")}},"num_turns":{{turns}},"permission_denials":{{denials}},"result":{{JsonValue.Create(text).ToJsonString()}}}""";

	static string Stream(params string[] events) => string.Concat(events.Select(line => line + "\n"));

	sealed record CheckRun(int ExitCode, string Log, Dictionary<string, string> Summaries, string Output);

	// Runs the check step over the planted streams, each PR's events and claude's exit status, as the claude step leaves them.
	static CheckRun Check(string workflow, params (int Pr, string Events, int Status)[] prs)
	{
		using var temp = new TempFolder();
		var events = temp.Folder("events");
		foreach (var (pr, stream, status) in prs)
		{
			File.WriteAllText(Path.Combine(events, $"{pr}.jsonl"), stream);
			File.WriteAllText(Path.Combine(events, $"{pr}.status"), $"{status}\n");
		}
		var output = temp.File("output");
		File.WriteAllText(output, "");

		var step = WorkflowFiles.Step(workflow, "check");
		var result = Steps.RunStep(step, new Dictionary<string, string>(step.Env)
		{
			["RUNNER_TEMP"] = temp.Path,
			["GITHUB_OUTPUT"] = output,
		});
		var folder = Path.Combine(temp.Path, "summaries");
		var summaries = Directory.Exists(folder)
			? Directory.EnumerateFiles(folder).ToDictionary(file => Path.GetFileName(file), File.ReadAllText)
			: [];
		return new CheckRun(result.ExitCode, result.Stdout + result.Stderr, summaries, File.ReadAllText(output));
	}

	[Theory]
	[MemberData(nameof(WorkflowNames))]
	public void Check_AGoodStream_KeepsTheResultTextAsIs_AndLogsOnlyItsSize(string workflow)
	{
		var run = Check(workflow, (42, Stream(Init, Reply, Result("Adds a thing.\n::warning::not a command")), 0));

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Equal("Adds a thing.\n::warning::not a command", Assert.Single(run.Summaries, pair => pair.Key == "42.md").Value);
		Assert.Contains("summaries=1", run.Output, StringComparison.Ordinal);
		Assert.DoesNotContain("Adds a thing", run.Log, StringComparison.Ordinal);
		Assert.Contains("PR #42", run.Log, StringComparison.Ordinal);
	}

	const string ToolUse = """{"type":"assistant","message":{"content":[{"type":"tool_use","name":"Bash","input":{}}]}}""";

	// A line claude's stream was cut in: a call killed while it wrote its result.
	const string CutLine = """{"type":"result","subtype":"succ""";

	public static TheoryData<string, string> Failing => new()
	{
		{ "a tool_use block", Stream(Init, ToolUse, Result()) },
		{ "a tool loaded", Stream("""{"type":"system","subtype":"init","tools":["Bash"],"mcp_servers":[]}""", Reply, Result()) },
		{ "an MCP server loaded", Stream("""{"type":"system","subtype":"init","tools":[],"mcp_servers":[{"name":"x"}]}""", Reply, Result()) },
		{ "no init event, before a good result", Stream(Reply, Result()) },
		{ "two init events", Stream(Init, Init, Reply, Result()) },
		{ "a hook event", Stream(Init, """{"type":"system","subtype":"hook_started","hook_name":"x"}""", Reply, Result()) },
		{ "two turns", Stream(Init, Reply, Result(turns: 2)) },
		{ "two turns, in an error result", Stream(Init, Reply, Result(turns: 2, error: true)) },
		{ "a permission denial", Stream(Init, Reply, Result(denials: """[{"tool_name":"Bash"}]""")) },
		{ "a permission denial, in a zero-turn error result", Stream(Init, Result(turns: 0, error: true, denials: """[{"tool_name":"Bash"}]""")) },
		{ "an event that isn't an object", Stream(Init, "[1]", Result()) },
		// A line jq can't read costs only its PR's summary, but never hides a sign of a tool on the lines it can.
		{ "a tool_use block beside a malformed line", Stream(Init, "{not json", ToolUse, Result()) },
		{ "a tool_use block before a cut line", Stream(Init, ToolUse) + CutLine },
	};

	[Theory]
	[MemberData(nameof(Failing))]
	public void Check_ASignOfATool_FailsTheJob_AndKeepsNoSummary(string why, string stream)
	{
		foreach (var workflow in (string[])["release.yml", "backfill-blog-posts.yml"])
		{
			var run = Check(workflow, (7, Stream(Init, Reply, Result()), 0), (42, stream, 0));

			Assert.True(run.ExitCode != 0, $"{workflow}, {why}: {run.Log}");
			Assert.Empty(run.Summaries);
			Assert.Contains("summaries=0", run.Output, StringComparison.Ordinal);
			Assert.Contains("::error::PR #42: ", run.Log, StringComparison.Ordinal);
		}
	}

	// Every way one call can end without a summary (#200): only that PR goes without one. The PRs before and after it keep theirs, and
	// the job passes with a warning that names the PR.
	// Each row: the case, PR 42's stream and claude's exit status, and the warning's text after "gets no summary: ".
	public static TheoryData<string, string, int, string> Skipped => new()
	{
		{ "no events", "", 1, "no events (claude exited 1)." },
		{ "only blank lines", "\n \n\t\n", 0, "no events (claude exited 0)." },
		{ "no result event", Stream(Init, Reply), 124, "no result (claude exited 124)." },
		{ "an error result", Stream(Init, Reply, Result(error: true)), 1, "an error result (claude exited 1)." },
		// #200: an error with zero turns, as claude streams it when the call fails before Claude answers.
		{ "a zero-turn error result", Stream(Init, Result(turns: 0, error: true)), 1, "an error result (claude exited 1)." },
		{ "a zero-turn error result, exit 0", Stream(Init, Result(turns: 0, error: true)), 0, "an error result (claude exited 0)." },
		{ "an error result alone, with no init event", Stream(Result(turns: 0, error: true)), 1, "an error result (claude exited 1)." },
		{ "a zero-turn success", Stream(Init, Reply, Result(turns: 0)), 0, "a result that isn't one turn (claude exited 0)." },
		{ "a result with no turn count", Stream(Init, Reply, Result().Replace("\"num_turns\":1,", "", StringComparison.Ordinal)), 0,
			"a result that isn't one turn (claude exited 0)." },
		{ "an empty result", Stream(Init, Reply, Result(" \n ")), 0, "an empty result (claude exited 0)." },
		{ "a non-zero exit", Stream(Init, Reply, Result()), 1, "claude exited 1." },
		{ "a timeout, the stream cut mid-line", Stream(Init, Reply) + CutLine, 124, "a line jq can't read (claude exited 124)." },
		{ "a kill, the stream cut mid-line", Stream(Init, Reply) + CutLine, 137, "a line jq can't read (claude exited 137)." },
		{ "a kill, the init line cut", """{"type":"sys""", 137, "a line jq can't read (claude exited 137)." },
		{ "a malformed line", Stream(Init, "{not json", Result()), 0, "a line jq can't read (claude exited 0)." },
	};

	[Theory]
	[MemberData(nameof(Skipped))]
	public void Check_AFailedCall_DropsOnlyThatPrsSummary(string why, string stream, int status, string reason)
	{
		foreach (var workflow in (string[])["release.yml", "backfill-blog-posts.yml"])
		{
			var run = Check(workflow, (7, Stream(Init, Reply, Result("Seven.")), 0), (42, stream, status), (99, Stream(Init, Reply, Result("Ninety-nine.")), 0));

			Assert.True(run.ExitCode == 0, $"{workflow}, {why}: {run.Log}");
			Assert.Equal(["7.md", "99.md"], run.Summaries.Keys.Order(StringComparer.Ordinal));
			Assert.Equal("Seven.", run.Summaries["7.md"]);
			Assert.Equal("Ninety-nine.", run.Summaries["99.md"]);
			Assert.Contains("summaries=2", run.Output, StringComparison.Ordinal);
			Assert.Contains($"::warning::PR #42 gets no summary: {reason}\n", run.Log, StringComparison.Ordinal);
			Assert.DoesNotContain("::error::", run.Log, StringComparison.Ordinal);
		}
	}

	[Fact]
	public void Check_NoGoodSummary_SaysSoInItsOutput()
	{
		var run = Check("release.yml", (42, "", 1));

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Empty(run.Summaries);
		Assert.Contains("summaries=0", run.Output, StringComparison.Ordinal);
	}
}
