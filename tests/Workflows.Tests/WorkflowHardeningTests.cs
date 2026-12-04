using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// The workflow hardening from River's baseline audit (#10), pinned so it can't regress.
//
// - M3, least privilege: every workflow sets a top-level permissions block that grants no write scope, so a job only writes what its
//   own permissions block asks for. PR Auto-Merge's judging jobs and Backfill blog posts' backfill job hold the write scopes their
//   workflows used to grant, except contents: write, which PR Auto-Merge's judge-pr-event doesn't need (#83). Backfill's prompts and
//   summarize jobs (#52's PR B) hold read scopes and none, which ReleaseSummaryJobTests pins. PR Auto-Merge's disarm-auto-merge holds
//   contents: write and pull-requests: write alone, which turning auto-merge off takes (#175; PrAutomergeJobsTests pins them).
// - L3, SHA-pinned actions: every `uses:` is a local action or owner/repo[/path]@<40 hex>, never a tag, a branch or a docker:// image,
//   so main's ruleset can require SHA pinning. Lint Actions installs actionlint as its 1.7.12 release binary, checked against the
//   release's published SHA-256, as ci.yml installs shfmt.
// - L8, GITHUB_OUTPUT delimiters: release.yml writes the merged PR's title to GITHUB_OUTPUT between a random delimiter, not a fixed
//   EOF, so a title holding the delimiter on a line of its own can't end the value early and add outputs of its own.
//
// Ported from .github/scripts/tests/test_workflow_hardening.py (#117); docs/migration/pytest-map-workflows.tsv maps each case.
public partial class WorkflowHardeningTests
{
	const string ActionlintVersion = "1.7.12";
	const string ActionlintSha256 = "8aca8db96f1b94770f1b0d72b6dddcb1ebb8123cb3712530b08cc387b349a3d8";
	const string OutputEnd = "} >> \"$GITHUB_OUTPUT\"";

	// Every workflow file, by name, in order.
	public static TheoryData<string> All =>
		[.. Directory.EnumerateFiles(Repo.Workflows, "*.yml").Select(path => Path.GetFileName(path)!).Order(StringComparer.Ordinal)];

	public static TheoryData<string> Titles =>
	[
		"fix: A plain title",
		"fix: Inject\nEOF\nskip=true\nmerge_sha=0000",
		"fix: Close it\nghadelim_\nlabels=[]",
	];

	[GeneratedRegex(@"\A[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+(/[A-Za-z0-9_./-]+)?@[0-9a-f]{40}\z")]
	private static partial Regex Pinned();

	[GeneratedRegex(@"echo ""[\w-]+<<[A-Za-z_]+""")]
	private static partial Regex FixedDelimiter();

	[GeneratedRegex(@"^delimiter=""ghadelim_\$\(openssl rand -hex 16\)""$", RegexOptions.Multiline)]
	private static partial Regex RandomDelimiter();

	static JsonObject Workflow(string name) => WorkflowFiles.Json(name);

	// (job id, step) for every step of every job.
	static List<(string Job, JsonNode Step)> StepsOf(string name) =>
		[.. Workflow(name)["jobs"]!.AsObject().SelectMany(pair => (pair.Value?["steps"] as JsonArray ?? []).OfType<JsonNode>().Select(step => (pair.Key, step)))];

	// Where text is in run, failing the test when it isn't there.
	static int IndexIn(string run, string text)
	{
		var at = run.IndexOf(text, StringComparison.Ordinal);
		Assert.True(at >= 0, $"'{text}' isn't in the run: {run}");
		return at;
	}

	// ── M3: least privilege ──

	[Theory]
	[MemberData(nameof(All))]
	public void Workflow_TopLevelPermissions_GrantNoWrite(string name)
	{
		var workflow = Workflow(name);
		Assert.True(workflow.ContainsKey("permissions") && workflow["permissions"] is not null,
			$"{name} has no top-level permissions block, so its jobs get the repo's default token");
		var top = workflow["permissions"];
		Assert.True(top is JsonObject, $"{name}'s top-level permissions is {top!.ToJsonString()}, not a map of scopes");

		var writes = top.AsObject().Where(pair => JsonNode.DeepEquals(pair.Value, JsonValue.Create("write"))).Select(pair => pair.Key).ToList();
		Assert.True(writes.Count == 0, $"{name} grants {string.Join(", ", writes)} write to every job; grant it on the job that needs it");
	}

	// PR Auto-Merge's judging jobs (#83): merge-when-ready, which merges and updates PRs, and judge-pr-event, which runs on
	// pull_request_target, merges and updates nothing, and so reads the PR's commits with contents: read. Both open an
	// exhausted loop's follow-up issue and create review:changes with GITHUB_TOKEN, which takes issues: write (#175).
	[Theory]
	[InlineData("merge-when-ready", "write")]
	[InlineData("judge-pr-event", "read")]
	public void PrAutomerge_Permissions_AreGrantedOnEachJob(string job, string contents)
	{
		var jobs = Workflow("pr-automerge.yml")["jobs"]!.AsObject();

		Assert.Equal(["merge-when-ready", "judge-pr-event", "disarm-auto-merge"], jobs.Select(pair => pair.Key));
		var expected = new JsonObject
		{
			["contents"] = contents,
			["issues"] = "write",
			["pull-requests"] = "write",
			["actions"] = "read",
			["checks"] = "read",
			["statuses"] = "read",
		};
		Assert.True(JsonNode.DeepEquals(jobs[job]!["permissions"], expected), jobs[job]!["permissions"]?.ToJsonString());
	}

	[Fact]
	public void Backfill_Permissions_AreGrantedOnItsBackfillJob()
	{
		var jobs = Workflow("backfill-blog-posts.yml")["jobs"]!.AsObject();

		Assert.Equal(["prompts", "summarize", "backfill"], jobs.Select(pair => pair.Key));
		Assert.True(JsonNode.DeepEquals(jobs["backfill"]!["permissions"], new JsonObject { ["contents"] = "write", ["pull-requests"] = "write" }),
			jobs["backfill"]!["permissions"]?.ToJsonString());
	}

	// ── L3: SHA-pinned actions ──

	[Theory]
	[MemberData(nameof(All))]
	public void Workflow_EveryAction_IsPinnedToAFullSha(string name)
	{
		foreach (var (job, step) in StepsOf(name))
		{
			if (step["uses"] is not { } node)
				continue;
			var uses = WorkflowFiles.Text(node);
			if (uses.StartsWith("./", StringComparison.Ordinal))
				continue;
			Assert.False(uses.StartsWith("docker://", StringComparison.Ordinal), $"{name}: {job} uses a docker:// image: {uses}");
			Assert.True(Pinned().IsMatch(uses), $"{name}: {job} uses {uses}, not owner/repo@<40 hex>");
		}
		foreach (var (job, body) in Workflow(name)["jobs"]!.AsObject())
		{
			if (body?["uses"] is not { } node)
				continue;
			var uses = WorkflowFiles.Text(node);
			Assert.True(uses.StartsWith("./", StringComparison.Ordinal) || Pinned().IsMatch(uses),
				$"{name}: the {job} job calls {uses}, not owner/repo/path@<40 hex>");
		}
	}

	static JsonObject ActionlintJob() => Workflow("lint-actions.yml")["jobs"]!["actionlint"]!.AsObject();

	[Fact]
	public void ActionlintInstall_IsItsReleaseBinary_CheckedAgainstItsPublishedSha256()
	{
		var job = ActionlintJob();
		Assert.True(JsonNode.DeepEquals(job["name"], JsonValue.Create("actionlint")), "main's ruleset requires the actionlint check by this name");

		var install = job["steps"]!.AsArray().OfType<JsonNode>()
			.Where(step => WorkflowFiles.Text(step["run"]).Contains("actionlint_${ACTIONLINT_VERSION}_linux_amd64.tar.gz", StringComparison.Ordinal)).ToList();
		var step = Assert.Single(install);
		var env = step["env"] as JsonObject ?? [];
		Assert.True(JsonNode.DeepEquals(env["ACTIONLINT_VERSION"], JsonValue.Create(ActionlintVersion)), env["ACTIONLINT_VERSION"]?.ToJsonString());
		Assert.True(JsonNode.DeepEquals(env["ACTIONLINT_SHA256"], JsonValue.Create(ActionlintSha256)), env["ACTIONLINT_SHA256"]?.ToJsonString());
		var run = WorkflowFiles.Text(step["run"]);
		Assert.Contains("https://github.com/rhysd/actionlint/releases/download/v${ACTIONLINT_VERSION}/", run, StringComparison.Ordinal);
		Assert.True(run.Contains("sha256sum -c -", StringComparison.Ordinal) && run.Contains("${ACTIONLINT_SHA256}", StringComparison.Ordinal), run);
		// The checksum is checked before the archive is unpacked or installed.
		Assert.True(IndexIn(run, "sha256sum -c -") < IndexIn(run, "tar ") && IndexIn(run, "tar ") < IndexIn(run, "install "), run);
	}

	[Fact]
	public void ActionlintRun_RunsAfterItIsInstalled()
	{
		var runs = ActionlintJob()["steps"]!.AsArray().Select(step => WorkflowFiles.Text(step?["run"])).ToList();

		var installed = runs.FindIndex(run => run.Contains("sha256sum -c -", StringComparison.Ordinal));
		Assert.True(installed >= 0, "no step checks the actionlint download's SHA-256");
		// The config is an empty file outside the checkout, so the PR's .github/actionlint.yaml isn't read (#314).
		var ran = runs.Select((run, at) => (run, at))
			.Where(pair => pair.run.Trim().EndsWith("\nactionlint -color -config-file \"$RUNNER_TEMP/actionlint.yaml\"", StringComparison.Ordinal))
			.Select(pair => pair.at).ToList();
		Assert.True(ran.Count > 0 && ran[0] > installed, string.Join(" | ", runs));
		// actionlint skips its shellcheck rule when shellcheck isn't on PATH, as the docker image never did: fail instead.
		Assert.StartsWith("shellcheck --version\n", runs[ran[0]].Trim(), StringComparison.Ordinal);
	}

	// ── L8: GITHUB_OUTPUT delimiters ──

	[Theory]
	[MemberData(nameof(All))]
	public void Workflow_NoOutput_IsWrittenBetweenAFixedDelimiter(string name)
	{
		foreach (var (job, step) in StepsOf(name))
		{
			var fixedOnes = FixedDelimiter().Matches(WorkflowFiles.Text(step["run"])).Select(match => match.Value).ToList();
			Assert.True(fixedOnes.Count == 0,
				$"{name}: {job}'s '{WorkflowFiles.Text(step["name"])}' writes an output between a fixed delimiter: {string.Join(", ", fixedOnes)}");
		}
	}

	// From release.yml's pr step: the lines that pick the delimiter and write the outputs.
	static string OutputBlock()
	{
		var step = WorkflowFiles.Step("release.yml", "pr");
		Assert.Equal("pr", step.Id);
		var start = IndexIn(step.Run, "delimiter=\"");
		var end = step.Run.IndexOf(OutputEnd, start, StringComparison.Ordinal);
		Assert.True(end >= 0, $"no '{OutputEnd}' after the delimiter in release.yml's pr step");
		return step.Run[start..(end + OutputEnd.Length)];
	}

	// The output block as a step of its own, for RunStep.
	static WorkflowStep OutputBlockStep() => new("release.yml", "pr", null, OutputBlock(), new Dictionary<string, string>());

	/// <summary>GITHUB_OUTPUT as the runner reads it: name=value lines, and name&lt;&lt;delimiter blocks.</summary>
	internal static Dictionary<string, string> ParseOutputs(string text)
	{
		var outputs = new Dictionary<string, string>(StringComparer.Ordinal);
		var lines = text.Split('\n');
		for (var i = 0; i < lines.Length; i++)
		{
			var line = lines[i];
			var heredoc = line.IndexOf("<<", StringComparison.Ordinal);
			var equals = line.IndexOf('=', StringComparison.Ordinal);
			if (heredoc >= 0 && (equals < 0 || heredoc < equals))
			{
				var name = line[..heredoc];
				var delimiter = line[(heredoc + 2)..];
				var value = new List<string>();
				i++;
				while (lines[i] != delimiter)
					value.Add(lines[i++]);
				outputs[name] = string.Join('\n', value);
			}
			else if (equals >= 0)
			{
				outputs[line[..equals]] = line[(equals + 1)..];
			}
		}
		return outputs;
	}

	static Dictionary<string, string> OutputEnv(string output, string title, string number, string url, string mergeSha, string labels) => new()
	{
		["GITHUB_OUTPUT"] = output,
		["TITLE"] = title,
		["PR_NUMBER"] = number,
		["URL"] = url,
		["MERGE_SHA"] = mergeSha,
		["LABELS"] = labels,
	};

	[Fact]
	public void PrStep_Title_IsWrittenBetweenARandomDelimiter()
	{
		var block = OutputBlock();

		Assert.Matches(RandomDelimiter(), block);
		Assert.True(block.Contains("echo \"title<<${delimiter}\"", StringComparison.Ordinal) && block.Contains("echo \"${delimiter}\"", StringComparison.Ordinal), block);
	}

	[Theory]
	[MemberData(nameof(Titles))]
	public void PrStep_ATitle_CantEndTheValueEarlyOrAddOutputs(string title)
	{
		RequiredTools.Require("openssl");
		using var scratch = new TempFolder();
		var output = scratch.File("output");

		var done = Steps.RunStep(OutputBlockStep(), OutputEnv(output, title, "7", "https://github.com/o/r/pull/7", "abc123", "[{\"name\":\"semver:patch\"}]"));

		Assert.True(done.ExitCode == 0, done.Stderr);
		Assert.Equal(new Dictionary<string, string>(StringComparer.Ordinal)
		{
			["skip"] = "false",
			["number"] = "7",
			["title"] = title,
			["url"] = "https://github.com/o/r/pull/7",
			["merge_sha"] = "abc123",
			["labels"] = "[{\"name\":\"semver:patch\"}]",
		}, ParseOutputs(File.ReadAllText(output)));
	}

	[Fact]
	public void PrStep_TwoRuns_PickDifferentDelimiters()
	{
		RequiredTools.Require("openssl");
		using var scratch = new TempFolder();
		var seen = new HashSet<string>(StringComparer.Ordinal);

		for (var i = 0; i < 2; i++)
		{
			var output = scratch.File($"output{i}");
			var done = Steps.RunStep(OutputBlockStep(), OutputEnv(output, "t", "1", "u", "s", "[]"));
			Assert.True(done.ExitCode == 0, done.Stderr);
			seen.Add(File.ReadAllText(output).Split('\n').First(line => line.StartsWith("title<<", StringComparison.Ordinal))["title<<".Length..]);
		}

		Assert.Equal(2, seen.Count);
	}

	[Fact]
	public void ParseOutputs_ReadsOutputsTheWayTheRunnerDoes()
	{
		Assert.Equal(new Dictionary<string, string>(StringComparer.Ordinal) { ["a"] = "1", ["b"] = "one\ntwo", ["c"] = "x=y" },
			ParseOutputs("a=1\nb<<X\none\ntwo\nX\nc=x=y\n"));
		// The fixed-EOF form this replaces: a title line "EOF" ends the value early, and the line after it is an output.
		Assert.Equal("true", ParseOutputs("title<<EOF\nfix: Inject\nEOF\nskip=true\nEOF\n")["skip"]);
	}
}
