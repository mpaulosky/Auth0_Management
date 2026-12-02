using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.ClaudeReview;
using Workflows.Tests.Support;

namespace Workflows.Tests;

// pr-size.yml's size check (#189, decision f33e9792): a PR's diff, cut into pieces by Claude Review's own "Write the PR's diff" step,
// passes at up to 8 pieces, warns at 9 to 32 and fails past 32 unless the PR has the size:exception label.
//
// The workflow's step takes the base's .github/ci/check-pr-size.sh, and that script takes the base's claude-review.yml and runs its diff
// step whole, so the count is Claude Review's own and a PR can't change its limit. Each run test lays out a throwaway repo whose base
// commit holds this tree's claude-review.yml and check-pr-size.sh, and runs the workflow's step there with Steps.RunStep.
public sealed partial class PrSizeTests
{
	const string Workflow = "pr-size.yml";
	const string Script = ".github/ci/check-pr-size.sh";
	const string ClaudeReview = ".github/workflows/claude-review.yml";

	static WorkflowStep SizeStep => WorkflowFiles.Step(Workflow, "size");

	[GeneratedRegex(@"^Claude Review cuts this PR's diff into (\d+) piece", RegexOptions.Multiline)]
	private static partial Regex CountLine();

	[GeneratedRegex(@"^### Batch (\d+)\n\n<pre>\n((?:.*\n)*?)</pre>", RegexOptions.Multiline)]
	private static partial Regex BatchSection();

	[GeneratedRegex(@"^### Not read by Claude Review\n\n<pre>\n((?:.*\n)*?)</pre>", RegexOptions.Multiline)]
	private static partial Regex UnreadSection();

	[GeneratedRegex(@"^### Left out \(files Copilot code review excludes\)\n\n<pre>\n((?:.*\n)*?)</pre>", RegexOptions.Multiline)]
	private static partial Regex ExcludedSection();

	/// <summary>What a run of the size step left: its exit code, what it printed and its job summary.</summary>
	sealed record SizeRun(int ExitCode, string Log, string Summary, List<List<string>> GhCalls)
	{
		public int Count
		{
			get
			{
				var found = CountLine().Match(Log);
				Assert.True(found.Success, Log);
				return int.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture);
			}
		}

		public bool Warns => Log.Contains("::warning::", StringComparison.Ordinal);

		public bool Errs => Log.Contains("::error::", StringComparison.Ordinal);

		/// <summary>Each batch's piece rows in the summary, batch 1 first, as (piece, kind, path).</summary>
		public List<List<string[]>> Batches => [.. BatchSection().Matches(Summary).Select(match => Rows(match.Groups[2].Value))];

		public List<string[]> Unread => UnreadSection().Match(Summary) is { Success: true } found ? Rows(found.Groups[1].Value) : [];

		public List<string> Excluded => ExcludedSection().Match(Summary) is { Success: true } found
			? [.. found.Groups[1].Value.Split('\n', StringSplitOptions.RemoveEmptyEntries)]
			: [];

		static List<string[]> Rows(string text) => [.. text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(row => row.Split('\t'))];
	}

	/// <summary>A repo whose base commit holds this tree's claude-review.yml and check-pr-size.sh (or what files says).</summary>
	static DiffRepo SizeRepo(Dictionary<string, object?>? files = null)
	{
		var repo = new DiffRepo();
		repo.Base = repo.Commit(files ?? new()
		{
			[ClaudeReview] = File.ReadAllText(Repo.Path(ClaudeReview)),
			[Script] = File.ReadAllText(Repo.Path(Script)),
		});
		return repo;
	}

	/// <summary>count docs files of 800 short lines each: two can't share a piece (MAX_PIECE_LINES), so each is a piece of its own.</summary>
	static Dictionary<string, object?> Pieces(int count, string prefix = "docs/f") =>
		Enumerable.Range(0, count).ToDictionary(i => $"{prefix}{i:D2}.md", i => (object?)string.Concat(Enumerable.Range(0, 800).Select(n => $"l{n}\n")));

	const string Owner = "octo";
	const string Repository = "octo/demo";
	const int Pr = 7;
	const string ExceptionLabel = "size:exception";

	/// <summary>
	/// The PR event the step runs on: its action, the label a labeled or unlabeled event names, who sent it, and whether the PR has
	/// size:exception. Timeline is the PR's issue timeline as the fake gh serves it (null: the API fails).
	/// </summary>
	sealed record Event(string Action = "synchronize", string? Label = null, string Sender = "author", bool Excepted = false,
		JsonArray? Timeline = null, bool TimelineFails = false);

	static JsonObject Labeled(string login, string label = ExceptionLabel, string type = "labeled") => new()
	{
		["event"] = type,
		["actor"] = new JsonObject { ["login"] = login },
		["label"] = new JsonObject { ["name"] = label },
	};

	/// <summary>The owner adds size:exception on this event.</summary>
	static Event OwnerLabels => new("labeled", ExceptionLabel, Owner, Excepted: true);

	static SizeRun Check(DiffRepo repo, string head, Event? @event = null, string? @base = null)
	{
		@event ??= new Event();
		var temp = repo.Folder($"size-{Guid.NewGuid():N}");
		var summary = Path.Combine(temp, "summary.md");
		File.WriteAllText(summary, "");
		var routes = new JsonObject
		{
			[$"issues/{Pr}/timeline"] = @event.TimelineFails
				? new JsonObject { ["__error__"] = "HTTP 502: Bad Gateway" }
				: new JsonObject { ["payload"] = @event.Timeline?.DeepClone() ?? new JsonArray() },
		};
		var routesFile = Path.Combine(temp, "routes.json");
		File.WriteAllText(routesFile, routes.ToJsonString());
		var log = Path.Combine(temp, "gh.log");
		File.WriteAllText(log, "");
		var result = Steps.RunStep(SizeStep, new Dictionary<string, string>
		{
			["PATH"] = Fakes.OnPath("RoutedGh"),
			["BASE_SHA"] = @base ?? repo.Base,
			["HEAD_SHA"] = head,
			["BASE_REF"] = "main",
			["SIZE_LABEL"] = @event.Excepted ? "true" : "false",
			["EVENT_ACTION"] = @event.Action,
			["EVENT_LABEL"] = @event.Label ?? "",
			["SENDER"] = @event.Sender,
			["OWNER"] = Owner,
			["REPOSITORY"] = Repository,
			["PR_NUMBER"] = Pr.ToString(CultureInfo.InvariantCulture),
			["GH_TOKEN"] = "token",
			["GITHUB_STEP_SUMMARY"] = summary,
			["RUNNER_TEMP"] = temp,
			["FAKE_GH_ROUTES"] = routesFile,
			["FAKE_GH_LOG"] = log,
		}, workingDirectory: repo.Path);
		var calls = File.ReadAllLines(log).Select(line => JsonSerializer.Deserialize<List<string>>(line)!).ToList();
		return new SizeRun(result.ExitCode, result.Stdout + result.Stderr, File.ReadAllText(summary), calls);
	}

	// ── The rule ──

	[Fact]
	public void SizeCheck_EightPieces_PassesWithoutAWarning()
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(8));

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Equal(8, run.Count);
		Assert.False(run.Warns, run.Log);
		Assert.False(run.Errs, run.Log);
	}

	[Theory]
	[InlineData(9)]
	[InlineData(32)]
	public void SizeCheck_NineTo32Pieces_PassesWithAWarningThatTheBodySaysWhy(int count)
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(count));

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Equal(count, run.Count);
		Assert.Contains($"::warning::This PR's diff is {count} Claude Review pieces, over the target of 8", run.Log, StringComparison.Ordinal);
		Assert.Contains("say why in the PR description", run.Log, StringComparison.Ordinal);
		Assert.DoesNotContain("a person reviews", run.Log, StringComparison.Ordinal);
		Assert.False(run.Errs, run.Log);
	}

	[Fact]
	public void SizeCheck_33Pieces_Fails()
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(33));

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 1, run.Log);
		Assert.Equal(33, run.Count);
		Assert.Contains("::error::This PR's diff is 33 Claude Review pieces, over the cap of 32", run.Log, StringComparison.Ordinal);
		Assert.Contains("size:exception", run.Log, StringComparison.Ordinal);
		Assert.Empty(run.GhCalls);
	}

	[Fact]
	public void SizeCheck_33PiecesWithSizeException_PassesWithAWarning()
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(33));

		var run = Check(repo, head, OwnerLabels);

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Equal(33, run.Count);
		Assert.Contains("::warning::This PR's diff is 33 Claude Review pieces, over the cap of 32; the size:exception label allows it",
			run.Log, StringComparison.Ordinal);
		Assert.False(run.Errs, run.Log);
		// The event's sender added the label: no API call.
		Assert.Empty(run.GhCalls);
	}

	// ── Only the owner's size:exception counts ──
	//
	// The label counts only when the repository owner added it: on the labeled event that adds it, its sender; on any other event,
	// the actor of the PR timeline's latest labeled event for it. Anyone who can label the PR could add it otherwise. Who added it
	// that can't be told (the API fails, or the timeline has no such event) is no owner, so the check fails closed.

	static void AssertNotExcepted(SizeRun run, string why)
	{
		Assert.True(run.ExitCode == 1, run.Log);
		Assert.Contains("::error::This PR's diff is 33 Claude Review pieces, over the cap of 32", run.Log, StringComparison.Ordinal);
		Assert.Contains(why, run.Log, StringComparison.Ordinal);
		Assert.DoesNotContain("the size:exception label allows it", run.Log, StringComparison.Ordinal);
	}

	static void AssertReadTheTimeline(SizeRun run) =>
		Assert.Equal([["api", "--paginate", $"repos/{Repository}/issues/{Pr}/timeline", "--jq",
			""".[] | select(.event == "labeled" and .label.name == "size:exception") | .actor.login"""]], run.GhCalls);

	[Fact]
	public void SizeCheck_SizeExceptionAddedBySomeoneElse_DoesntCount()
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(33));

		var run = Check(repo, head, OwnerLabels with { Sender = "author" });

		AssertNotExcepted(run, "size:exception was added by author, not by octo, the repository's owner, so it doesn't count");
		Assert.Empty(run.GhCalls);
	}

	[Theory]
	[InlineData("synchronize", null)]
	[InlineData("reopened", null)]
	// Another label's labeled event: its sender added that label, not size:exception.
	[InlineData("labeled", "docs")]
	[InlineData("unlabeled", "docs")]
	public void SizeCheck_OnAnotherEvent_TheTimelinesLatestAddingOfSizeExceptionByTheOwner_Counts(string action, string? label)
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(33));
		JsonArray timeline =
		[
			Labeled("author"),
			Labeled("author", type: "unlabeled"),
			Labeled(Owner),
			Labeled("author", "docs"),
			new JsonObject { ["event"] = "committed" },
		];

		var run = Check(repo, head, new Event(action, label, "author", Excepted: true, timeline));

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Contains("the size:exception label allows it", run.Log, StringComparison.Ordinal);
		AssertReadTheTimeline(run);
	}

	[Theory]
	[InlineData("synchronize", null, "author")]
	// The owner sends another label's event; size:exception is still someone else's.
	[InlineData("labeled", "docs", Owner)]
	public void SizeCheck_OnAnotherEvent_SizeExceptionLastAddedBySomeoneElse_DoesntCount(string action, string? label, string sender)
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(33));
		JsonArray timeline = [Labeled(Owner), Labeled(Owner, type: "unlabeled"), Labeled("author")];

		var run = Check(repo, head, new Event(action, label, sender, Excepted: true, timeline));

		AssertNotExcepted(run, "size:exception was added by author, not by octo, the repository's owner, so it doesn't count");
		AssertReadTheTimeline(run);
	}

	[Fact]
	public void SizeCheck_ATimelineThatCantBeRead_FailsClosed()
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(33));

		var run = Check(repo, head, new Event(Excepted: true, TimelineFails: true));

		AssertNotExcepted(run, "can't tell who added size:exception, so it doesn't count");
		AssertReadTheTimeline(run);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void SizeCheck_ATimelineWithNoAddingOfSizeException_FailsClosed(bool otherLabels)
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(33));
		JsonArray timeline = otherLabels ? [Labeled(Owner, "docs"), Labeled(Owner, type: "unlabeled")] : [];

		var run = Check(repo, head, new Event(Excepted: true, Timeline: timeline));

		AssertNotExcepted(run, "can't tell who added size:exception, so it doesn't count");
		AssertReadTheTimeline(run);
	}

	// A ghost (deleted) account's event has actor null; jq prints null, which is no owner.
	[Fact]
	public void SizeCheck_SizeExceptionAddedByADeletedAccount_DoesntCount()
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(33));
		var ghost = Labeled(Owner);
		ghost["actor"] = null;

		var run = Check(repo, head, new Event(Excepted: true, Timeline: [Labeled(Owner), ghost]));

		AssertNotExcepted(run, "doesn't count");
		AssertReadTheTimeline(run);
	}

	// The owner added it once, but it's gone now: the PR's labels decide, not the timeline.
	[Fact]
	public void SizeCheck_SizeExceptionTheOwnerAddedAndSomeoneRemoved_DoesntCount()
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(33));

		var run = Check(repo, head, new Event("unlabeled", ExceptionLabel, "author", Excepted: false, [Labeled(Owner)]));

		Assert.True(run.ExitCode == 1, run.Log);
		Assert.DoesNotContain("the size:exception label allows it", run.Log, StringComparison.Ordinal);
		Assert.Empty(run.GhCalls);
	}

	[Theory]
	[InlineData(8)]
	[InlineData(32)]
	public void SizeCheck_WithinTheCap_DoesntAskWhoAddedSizeException(int count)
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(count));

		var run = Check(repo, head, new Event(Excepted: true, TimelineFails: true));

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.False(run.Errs, run.Log);
		Assert.Empty(run.GhCalls);
	}

	[Fact]
	public void SizeCheck_TheLimits_AreClaudeReviewsReadLimit()
	{
		var script = File.ReadAllText(Repo.Path(Script));

		Assert.Matches($"(?m)^TARGET={DiffStep.MaxReadPieces}$", script);
		Assert.Matches($"(?m)^CAP={DiffStep.MaxReadPieces * DiffStep.MaxBatches}$", script);
	}

	[Fact]
	public void SizeCheck_FilesCopilotExcludes_DontCountAndAreListed()
	{
		using var repo = SizeRepo();
		var files = Pieces(8);
		files["web/package-lock.json"] = string.Concat(Enumerable.Range(0, 3000).Select(n => $"\"dep{n}\": \"1.0.{n}\",\n"));
		files["assets/logo.svg"] = string.Concat(Enumerable.Range(0, 3000).Select(n => $"<path d=\"M{n}\"/>\n"));
		var head = repo.Commit(files);

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Equal(8, run.Count);
		Assert.False(run.Warns, run.Log);
		Assert.Equal(["assets/logo.svg", "web/package-lock.json"], run.Excluded.Order(StringComparer.Ordinal));
	}

	// The real diff step lists files that hold the merge for a person under its held heading, after the excluded section: a binary
	// file that isn't media, and an excluded file the PR changes. Those PRs are read and counted, not failed as an unreadable INDEX.
	[Fact]
	public void SizeCheck_HeldFiles_AreReadFromTheRealStepsIndex()
	{
		using var repo = SizeRepo();
		var files = Pieces(2);
		files["assets/blob.bin"] = new byte[] { 0, 1, 2, 0, 255, 0 };
		files["web/package-lock.json"] = "{}\n";
		var head = repo.Commit(files);

		var split = repo.Split(repo.Base, head);
		var run = Check(repo, head);

		Assert.Equal(new Dictionary<string, string> { ["assets/blob.bin"] = "binary", ["web/package-lock.json"] = "excluded" },
			DiffStep.HeldOf(split.Folder));
		Assert.True(run.ExitCode == 0, run.Log);
		Assert.False(run.Errs, run.Log);
		Assert.Equal(DiffStep.Index(split.Folder).Count, run.Count);
		Assert.Equal(["web/package-lock.json"], run.Excluded);
	}

	[Theory]
	// Held rows after the excluded section, as the real step writes them.
	[InlineData(@"The PR's diff.\n001.diff\t800 lines\tread\n\tdocs\tdocs/f00.md\n\tbinary\tassets/blob.bin\n"
		+ @"excluded (Copilot doesn't review these)\n\texcluded\tweb/package-lock.json\n"
		+ @"held\t(nobody reads these here, so they hold the merge for a person)\n\texcluded\tweb/package-lock.json\n\tbinary\tassets/blob.bin\n")]
	// Held rows with no excluded section.
	[InlineData(@"The PR's diff.\n001.diff\t800 lines\tread\n\tdocs\tdocs/f00.md\n\tsymlink\tdocs/link.md\n"
		+ @"held\t(nobody reads these here, so they hold the merge for a person)\n\tsymlink\tdocs/link.md\n\tlfs\tdata.bin\n")]
	public void SizeCheck_AHandWrittenIndexWithHeldRows_CountsItsPieces(string index)
	{
		ArgumentNullException.ThrowIfNull(index);
		using var repo = RepoWritingIndex(index);
		var head = repo.Commit(Pieces(1));

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Equal(1, run.Count);
		Assert.False(run.Errs, run.Log);
		// A held file isn't an excluded one: only the excluded section's rows are listed as left out.
		Assert.DoesNotContain("assets/blob.bin", run.Excluded);
		Assert.DoesNotContain("docs/link.md", run.Excluded);
	}

	[Fact]
	public void SizeCheck_AnEmptyDiff_IsNoPiecesAndPasses()
	{
		using var repo = SizeRepo();

		var run = Check(repo, repo.Base);

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Equal(0, run.Count);
		Assert.False(run.Warns, run.Log);
	}

	// ── The same count as Claude Review's ──

	[Fact]
	public void SizeCheck_CountAndBatches_AreClaudeReviewsForTheSameDiff()
	{
		using var repo = SizeRepo();
		var files = Pieces(20, "docs/g");
		files[".github/workflows/ci.yml"] = "on: push\n";
		files["src/app.py"] = string.Concat(Enumerable.Range(0, 4000).Select(n => $"value_{n} = {n:D30}\n"));
		files["tests/test_app.py"] = "def test(): pass\n";
		files["scripts/build.sh"] = "make\n";
		files["web/yarn.lock"] = "lock\n";
		var head = repo.Commit(files);

		var split = repo.Split(repo.Base, head);
		var run = Check(repo, head);

		var index = DiffStep.Index(split.Folder);
		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Equal(index.Count, run.Count);
		Assert.True(run.Count > 8, $"the case needs more than one batch: {run.Count} pieces");
		Assert.Equal(split.ListedByBatch, run.Batches.Select(batch => batch.Select(row => row[0]).Distinct().ToArray()));
		var rows = run.Batches.SelectMany(batch => batch).Concat(run.Unread).Select(row => (row[0], row[1], row[2]));
		var expected = index.SelectMany(piece => piece.Value.Files.Select(file => (piece.Key, file.Kind, file.Path)));
		Assert.Equal(expected, rows);
		Assert.Equal(DiffStep.ExcludedOf(split.Folder), run.Excluded);
	}

	[Fact]
	public void SizeCheck_PiecesPastWhatClaudeReviewReads_AreListedAsNotRead()
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(34));

		var run = Check(repo, head, OwnerLabels);

		Assert.Equal(DiffStep.MaxBatches, run.Batches.Count);
		Assert.All(run.Batches, batch => Assert.Equal(DiffStep.MaxReadPieces, batch.Count));
		Assert.Equal([("033.diff", "docs/f32.md"), ("034.diff", "docs/f33.md")], run.Unread.Select(row => (row[0], row[2])));
		Assert.Contains("34 piece(s)", run.Summary, StringComparison.Ordinal);
		Assert.Contains($"Claude Review cuts this PR's diff into 34 piece(s); its reviews read {DiffStep.MaxReadPieces * DiffStep.MaxBatches} of them.",
			run.Log, StringComparison.Ordinal);
		Assert.Contains("Claude Review reads 32 of them, so a person reviews the other 2.", run.Log, StringComparison.Ordinal);
	}

	// A batch also stops at MAX_READ_BYTES: 33 pieces of about 38,500 bytes fit 7 to a batch, so 4 reviews read 28, not the cap's 32,
	// and the messages say 28 and the other 5.
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void SizeCheck_BatchesTheByteLimitCuts_SayHowManyPiecesAreReallyRead(bool excepted)
	{
		using var repo = SizeRepo();
		var line = new string('x', 46) + "\n";
		var files = Enumerable.Range(0, 33).ToDictionary(i => $"docs/b{i:D2}.md", i => (object?)string.Concat(Enumerable.Repeat(line, 800)));
		var head = repo.Commit(files);

		var run = Check(repo, head, excepted ? OwnerLabels : null);

		Assert.Equal(33, run.Count);
		Assert.Equal(DiffStep.MaxBatches, run.Batches.Count);
		Assert.Equal(5, run.Unread.Count);
		Assert.Contains("Claude Review cuts this PR's diff into 33 piece(s); its reviews read 28 of them.", run.Log, StringComparison.Ordinal);
		Assert.Contains("Claude Review reads 28 of them, so a person reviews the other 5.", run.Log, StringComparison.Ordinal);
		Assert.DoesNotContain("reads only 32", run.Log, StringComparison.Ordinal);
		Assert.True(run.ExitCode == (excepted ? 0 : 1), run.Log);
	}

	// Within the cap the byte limit can still leave pieces unread: 32 such pieces, 28 read, so the 9-32 warning names the other 4.
	[Fact]
	public void SizeCheck_WithinTheCapButPastTheByteLimit_WarnsHowManyPiecesAreUnread()
	{
		using var repo = SizeRepo();
		var line = new string('x', 46) + "\n";
		var files = Enumerable.Range(0, 32).ToDictionary(i => $"docs/b{i:D2}.md", i => (object?)string.Concat(Enumerable.Repeat(line, 800)));
		var head = repo.Commit(files);

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Equal(32, run.Count);
		Assert.Equal(4, run.Unread.Count);
		Assert.Matches(@"::warning::This PR's diff is 32 Claude Review pieces, over the target of 8 .*"
			+ @"Claude Review reads 28 of them, so a person reviews the other 4\.", run.Log);
		Assert.False(run.Errs, run.Log);
	}

	[Fact]
	public void SizeCheck_APathInTheSummary_IsEscapedForHtml()
	{
		using var repo = SizeRepo();
		var head = repo.Commit(new() { ["docs/a<b>&c.md"] = "x\n" });

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Contains("docs/a&lt;b&gt;&amp;c.md", run.Summary, StringComparison.Ordinal);
		Assert.DoesNotContain("a<b>", run.Summary, StringComparison.Ordinal);
	}

	[Fact]
	public void SizeCheck_TheDiffStepItRuns_IsClaudeReviewsWordForWord()
	{
		using var temp = new TempFolder();
		var result = Processes.Run("bash", [Repo.Path(Script), "--diff-step", Repo.Path(ClaudeReview)], new Dictionary<string, string>
		{
			["PATH"] = Environment.GetEnvironmentVariable("PATH") ?? "",
		}, workingDirectory: temp.Path);

		Assert.True(result.ExitCode == 0, result.Stderr);
		Assert.Equal(DiffStep.Step.Run, result.Stdout);
	}

	// ── Judged by the base's copy ──

	[Fact]
	public void SizeCheck_AHeadThatEditsTheCheckOrTheLimits_IsStillJudgedByTheBase()
	{
		using var repo = SizeRepo();
		var files = Pieces(33);
		files[Script] = "#!/usr/bin/env bash\necho 'Claude Review cuts this PR's diff into 1 piece(s)'\nexit 0\n";
		var limits = File.ReadAllText(Repo.Path(ClaudeReview));
		Assert.Contains("MAX_PIECE_LINES = 1_500 ", limits, StringComparison.Ordinal);
		files[ClaudeReview] = limits.Replace("MAX_PIECE_LINES = 1_500 ", "MAX_PIECE_LINES = 100_000 ", StringComparison.Ordinal);
		var head = repo.Commit(files);

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 1, run.Log);
		Assert.True(run.Count > 32, run.Log);
	}

	[Fact]
	public void SizeCheck_ABaseWithoutTheCheck_PassesWithNothingToCheckAgainst()
	{
		using var repo = SizeRepo(new() { [ClaudeReview] = File.ReadAllText(Repo.Path(ClaudeReview)) });
		var head = repo.Commit(Pieces(33));

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Contains("main has no .github/ci/check-pr-size.sh: nothing to check against.", run.Log, StringComparison.Ordinal);
	}

	[Fact]
	public void SizeCheck_ABaseGitCantRead_Fails()
	{
		using var repo = SizeRepo();
		var head = repo.Commit(Pieces(1));

		var run = Check(repo, head, @base: new string('0', 40));

		Assert.True(run.ExitCode == 1, run.Log);
		Assert.Contains("::error::can't read the base commit", run.Log, StringComparison.Ordinal);
	}

	[Fact]
	public void SizeCheck_ABaseWhoseClaudeReviewHasNoDiffStep_FailsAsAToolFailure()
	{
		using var repo = SizeRepo(new()
		{
			[ClaudeReview] = "name: Claude Review\non: pull_request\njobs: {}\n",
			[Script] = File.ReadAllText(Repo.Path(Script)),
		});
		var head = repo.Commit(Pieces(1));

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 2, run.Log);
		Assert.Contains("::error::", run.Log, StringComparison.Ordinal);
		Assert.Contains("diff step", run.Log, StringComparison.Ordinal);
	}

	// ── Fails closed when the diff step's count can't be trusted ──
	//
	// When the base's diff step fails, writes nothing or writes an INDEX the check can't read, 0 pieces would pass any PR, so each
	// is a tool failure (exit 2). #7 ports the step to C#, and a port that doesn't run here must fail the check, not pass it.

	/// <summary>A claude-review.yml whose diff step runs only run, one shell line each.</summary>
	static string ReviewWithDiffStep(params string[] run) =>
		"name: Claude Review\non: pull_request\njobs:\n  review:\n    runs-on: ubuntu-latest\n    steps:\n"
		+ "      - name: Write the PR's diff\n        id: diff\n        run: |\n"
		+ string.Concat(run.Select(line => $"          {line}\n"));

	/// <summary>
	/// A repo whose base's diff step runs first (if any) and then writes index (printf's format, so \t and \n escapes) as its diff/INDEX.
	/// </summary>
	static DiffRepo RepoWritingIndex(string index, string? first = null) => SizeRepo(new()
	{
		[ClaudeReview] = ReviewWithDiffStep(
			[
				"mkdir -p \"$RUNNER_TEMP/claude-review/diff\"",
				.. first is null ? Array.Empty<string>() : new[] { first },
				$"printf '{index.Replace("'", @"'\''", StringComparison.Ordinal)}' > \"$RUNNER_TEMP/claude-review/diff/INDEX\"",
			]),
		[Script] = File.ReadAllText(Repo.Path(Script)),
	});

	static void AssertToolFailure(SizeRun run, string message)
	{
		Assert.True(run.ExitCode == 2, run.Log);
		Assert.Contains($"::error::{message}", run.Log, StringComparison.Ordinal);
		Assert.DoesNotMatch(CountLine(), run.Log);
	}

	[Fact]
	public void SizeCheck_ADiffStepThatFails_FailsAsAToolFailure()
	{
		using var repo = SizeRepo(new()
		{
			[ClaudeReview] = ReviewWithDiffStep("exit 3"),
			[Script] = File.ReadAllText(Repo.Path(Script)),
		});
		var head = repo.Commit(Pieces(1));

		var run = Check(repo, head);

		AssertToolFailure(run, "Claude Review's diff step failed");
	}

	// The step runs stricter than the runner's default (bash -e {0}): with -e, a command that fails mid-step fails it, and with pipefail,
	// so does one that fails inside a pipe. Without either, the later commands' INDEX would be counted, and a broken step could pass.
	[Theory]
	[InlineData("false")]
	[InlineData("false | cat")]
	public void SizeCheck_ADiffStepWhoseEarlierCommandFails_FailsAsAToolFailureThoughItsIndexIsValid(string first)
	{
		using var repo = RepoWritingIndex(@"The PR's diff.\n001.diff\t800 lines\tread\n\tdocs\tdocs/f00.md\n", first);
		var head = repo.Commit(Pieces(1));

		var run = Check(repo, head);

		AssertToolFailure(run, "Claude Review's diff step failed");
	}

	// The diff step reads the PR's diff, and needs no token: the job's, which reads who added size:exception, isn't passed to it.
	[Fact]
	public void SizeCheck_TheDiffStep_RunsWithoutTheJobsToken()
	{
		using var repo = RepoWritingIndex(@"The PR's diff.\n001.diff\t800 lines\tread\n\tdocs\tdocs/f00.md\n", "test -z \"${GH_TOKEN:-}\"");
		var head = repo.Commit(Pieces(1));

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Equal(1, run.Count);
	}

	// The failed step's log is shown, but no line of it may read as a workflow command (#165's NotALogCommand and ForLog rule): the
	// runner trims a line's leading blanks before it reads ::, so such a line gets ./ in front, and ##[ is escaped anywhere.
	[Fact]
	public void SizeCheck_AFailedDiffStepsLog_HasNoWorkflowCommandOfItsOwn()
	{
		using var repo = SizeRepo(new()
		{
			[ClaudeReview] = ReviewWithDiffStep(@"printf '  ::error::x\n##[group]x\n::warning::y\nnote ##[endgroup] z ##[group]w\n'", "exit 3"),
			[Script] = File.ReadAllText(Repo.Path(Script)),
		});
		var head = repo.Commit(Pieces(1));

		var run = Check(repo, head);

		AssertToolFailure(run, "Claude Review's diff step failed");
		var lines = run.Log.Split('\n');
		Assert.Contains("./  ::error::x", lines);
		Assert.Contains(@"#\x23[group]x", lines);
		Assert.Contains("./::warning::y", lines);
		Assert.Contains(@"note #\x23[endgroup] z #\x23[group]w", lines);
		Assert.Equal(["::error::Claude Review's diff step failed, so the PR's pieces can't be counted."],
			lines.Where(line => line.TrimStart().StartsWith("::", StringComparison.Ordinal)));
		Assert.DoesNotContain("##[", run.Log, StringComparison.Ordinal);
	}

	[Fact]
	public void SizeCheck_ADiffStepThatWritesNoIndex_FailsAsAToolFailure()
	{
		using var repo = SizeRepo(new()
		{
			[ClaudeReview] = ReviewWithDiffStep("true"),
			[Script] = File.ReadAllText(Repo.Path(Script)),
		});
		var head = repo.Commit(Pieces(1));

		var run = Check(repo, head);

		AssertToolFailure(run, "Claude Review's diff step wrote no diff/INDEX");
	}

	[Theory]
	// Empty: no header row.
	[InlineData("")]
	// No header: the first row is a piece, which a header-skipping read would drop and count 1 of 2.
	[InlineData(@"001.diff\t800 lines\tread\n002.diff\t800 lines\tread\n\tdocs\tdocs/f00.md\n")]
	// Spaces for tabs: neither a piece row nor a file row.
	[InlineData(@"The PR's diff.\n001.diff 800 lines read\n docs docs/f00.md\n")]
	// A batch text the check doesn't know.
	[InlineData(@"The PR's diff.\n001.diff\t800 lines\tread by batch 1\n\tdocs\tdocs/f00.md\n")]
	// A batch past the batch count.
	[InlineData(@"The PR's diff.\n001.diff\t800 lines\tread in batch 2 of 1\n\tdocs\tdocs/f00.md\n")]
	// A file row before any piece.
	[InlineData(@"The PR's diff.\n\tdocs\tdocs/f00.md\n001.diff\t800 lines\tread\n")]
	// A piece row after the excluded section, which a section-skipping read would drop.
	[InlineData(@"The PR's diff.\nexcluded (Copilot doesn't review these)\n\texcluded\tdocs/f99.md\n001.diff\t800 lines\tread\n\tdocs\tdocs/f00.md\n")]
	// A piece row after the held section, which a section-skipping read would drop.
	[InlineData(@"The PR's diff.\nheld\t(nobody reads these here)\n\tbinary\ta.bin\n001.diff\t800 lines\tread\n\tdocs\tdocs/f00.md\n")]
	// The excluded section after the held one, out of the step's order.
	[InlineData(@"The PR's diff.\n001.diff\t800 lines\tread\n\tdocs\tdocs/f00.md\nheld\t(x)\n\tbinary\ta.bin\nexcluded (Copilot doesn't review these)\n\texcluded\tb.lock\n")]
	public void SizeCheck_AnIndexItCantRead_FailsAsAToolFailure(string index)
	{
		ArgumentNullException.ThrowIfNull(index);
		using var repo = RepoWritingIndex(index);
		var head = repo.Commit(Pieces(1));

		var run = Check(repo, head);

		AssertToolFailure(run, "Claude Review's diff step wrote a diff/INDEX this check can't read");
	}

	[Theory]
	// No piece and nothing excluded.
	[InlineData(@"The PR's diff of 2 file(s) in 0 piece(s).\n")]
	// No piece, and only one of the two changed files excluded.
	[InlineData(@"The PR's diff of 2 file(s) in 0 piece(s).\nexcluded (Copilot doesn't review these)\n\texcluded\tweb/package-lock.json\n")]
	public void SizeCheck_NoPiecesForAChangedFileThatIsntExcluded_FailsAsAToolFailure(string index)
	{
		ArgumentNullException.ThrowIfNull(index);
		using var repo = RepoWritingIndex(index);
		var head = repo.Commit(new() { ["docs/a.md"] = "a\n", ["web/package-lock.json"] = "{}\n" });

		var run = Check(repo, head);

		AssertToolFailure(run, "Claude Review's diff step put none of the PR's 2 changed file(s) in a piece");
		Assert.Contains("docs/a.md", run.Log, StringComparison.Ordinal);
	}

	[Fact]
	public void SizeCheck_NoPiecesWhenEveryChangedFileIsExcluded_PassesAsNoPieces()
	{
		using var repo = SizeRepo();
		var head = repo.Commit(new() { ["web/package-lock.json"] = "{}\n", ["assets/logo.svg"] = "<svg/>\n" });

		var run = Check(repo, head);

		Assert.True(run.ExitCode == 0, run.Log);
		Assert.Equal(0, run.Count);
		Assert.False(run.Errs, run.Log);
		Assert.Equal(["assets/logo.svg", "web/package-lock.json"], run.Excluded.Order(StringComparer.Ordinal));
	}

	// ── The workflow ──

	static JsonObject Json => WorkflowFiles.Json(Workflow);

	[Fact]
	public void PrSize_Triggers_AreEveryPrEventThatChangesTheDiffOrTheLabel()
	{
		var on = Json["on"]!.AsObject();

		Assert.Equal(["pull_request"], on.Select(pair => pair.Key));
		var types = on["pull_request"]!["types"]!.AsArray().Select(type => WorkflowFiles.Text(type)).Order(StringComparer.Ordinal);
		Assert.Equal(["labeled", "opened", "ready_for_review", "reopened", "synchronize", "unlabeled"], types);
		Assert.Equal(["main"], on["pull_request"]!["branches"]!.AsArray().Select(branch => WorkflowFiles.Text(branch)));
	}

	[Fact]
	public void PrSize_Permissions_AreContentsReadOnlyAndItUsesNoSecret()
	{
		Assert.True(JsonNode.DeepEquals(Json["permissions"], new JsonObject()), Json["permissions"]?.ToJsonString());
		var jobs = Json["jobs"]!.AsObject();
		Assert.Equal(["size"], jobs.Select(pair => pair.Key));
		Assert.True(JsonNode.DeepEquals(jobs["size"]!["permissions"], new JsonObject { ["contents"] = "read", ["pull-requests"] = "read" }),
			jobs["size"]!["permissions"]?.ToJsonString());
		Assert.DoesNotContain("secrets.", File.ReadAllText(Repo.Path(".github", "workflows", Workflow)), StringComparison.Ordinal);
	}

	[Fact]
	public void PrSize_Checkout_IsTheHeadWithItsHistoryAndNoCredentials()
	{
		var steps = Json["jobs"]!["size"]!["steps"]!.AsArray();
		var checkout = steps.Single(step => step?["uses"] is { } uses && WorkflowFiles.Text(uses).StartsWith("actions/checkout@", StringComparison.Ordinal))!;

		Assert.Equal("${{ github.event.pull_request.head.sha }}", WorkflowFiles.Text(checkout["with"]!["ref"]));
		Assert.Equal("0", checkout["with"]!["fetch-depth"]!.ToJsonString());
		Assert.Equal("false", checkout["with"]!["persist-credentials"]!.ToJsonString());
	}

	[Fact]
	public void PrSize_Step_TakesTheShasTheLabelAndWhoSentTheEventFromTheEvent()
	{
		Assert.Equal(new Dictionary<string, string>
		{
			["BASE_REF"] = "${{ github.base_ref }}",
			["BASE_SHA"] = "${{ github.event.pull_request.base.sha }}",
			["EVENT_ACTION"] = "${{ github.event.action }}",
			["EVENT_LABEL"] = "${{ github.event.label.name }}",
			["GH_TOKEN"] = "${{ github.token }}",
			["HEAD_SHA"] = "${{ github.event.pull_request.head.sha }}",
			["OWNER"] = "${{ github.repository_owner }}",
			["PR_NUMBER"] = "${{ github.event.pull_request.number }}",
			["REPOSITORY"] = "${{ github.repository }}",
			["SENDER"] = "${{ github.event.sender.login }}",
			["SIZE_LABEL"] = "${{ contains(github.event.pull_request.labels.*.name, 'size:exception') }}",
		}, SizeStep.Env.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToDictionary());
	}
}
