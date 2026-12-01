using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// claude-review.yml's merge-from-main check: "Skip a stale head, or a clean merge of main into a reviewed commit" (id: check).
//
// The step runs whole, as the workflow runs it: its shell reads the PR, the runs and the reviews through the checked-in fake gh in
// Fakes/RoutedGh, its own jq lists the reviewed and noted commits, and its Python heredoc walks a real git history. It must agree
// with PR Auto-Merge's rule (pr-automerge.yml's reviewCovering), which pr-automerge.test.mjs covers on the same shapes of history.
//
// The pytest suite wrote reviewed.txt and noted.txt itself and ran the heredoc alone. Here a test gives the reviews, and the step's
// jq makes those files: a commit "reviewed" carries Copilot's review, a "noted" one Copilot's quota note.
//
// Ported from .github/scripts/tests/test_claude_review_merge_check.py (#4); docs/migration/pytest-map-claude-review.tsv maps each case.
public partial class MergeCheckTests
{
	const string Repository = "octo/demo";
	const int Pr = 7;
	const string Copilot = "copilot-pull-request-reviewer[bot]";
	const string Actions = "github-actions[bot]";
	const string ClaudeMarker = "<!-- claude-review -->";
	const string QuotaNote = "Copilot was unable to review this pull request because the user who requested the review has reached their quota limit.";
	const string CheckJob = "Check for a merge from main";
	static readonly string Nobody = new('0', 40);
	static readonly string Unfetched = new('f', 40);

	// Enough of pr-automerge.yml for the check to see that it honours the skip: it has reviewCovering and the review loop
	// (reviewLoopState), which counts a Claude review of an earlier commit as cover for a merge from main on top of it.
	const string PrAutoMerge =
		"name: PR Auto-Merge\n"
		+ "# async function reviewCovering(sha, reviewedCommits, base, depth = 0) {\n"
		+ "# async function reviewLoopState(pullNumber, pr) {\n";

	static string Workflow => File.ReadAllText(Repo.Path(".github", "workflows", "claude-review.yml"));

	static string After(string text, string marker) => text[(text.IndexOf(marker, StringComparison.Ordinal) + marker.Length)..];

	static string Before(string text, string marker) => text[..text.IndexOf(marker, StringComparison.Ordinal)];

	static JsonObject Review(string login, string commit, string body = "") => new()
	{
		["user"] = new JsonObject { ["login"] = login },
		["body"] = body,
		["commit_id"] = commit,
	};

	static JsonObject ClaudeReviewOf(string commit, string body = "\nNo findings.") => Review(Actions, commit, ClaudeMarker + body);

	sealed record Checked(int ExitCode, string? SkipOutput, string Stdout, IReadOnlyDictionary<string, string> Outputs, string[] Reviewed,
		List<List<string>> Calls);

	/// <summary>
	/// A real git repo in a temp folder. main: base (with PR Auto-Merge), then main1 changing lib. The PR branch, feature: rev
	/// changing app, checked out.
	/// </summary>
	sealed class History : IDisposable
	{
		readonly TempFolder folder = new();
		readonly Dictionary<string, string> env;

		public History()
		{
			Path = folder.Folder("repo");
			env = GitEnvironment.Isolated(folder.Folder("home"));
			Git("init", "-q", "-b", "main");
			Base = Commit(new()
			{
				["app"] = "app 0\n",
				["lib"] = "lib 0\n",
				["shared"] = "one\ntwo\nthree\nfour\nfive\n",
				[".github/workflows/pr-automerge.yml"] = PrAutoMerge,
			}, "base");
			Git("checkout", "-q", "-b", "feature");
			Rev = Commit(new() { ["app"] = "app 1\n" }, "rev");
			Main1 = OnMain(new() { ["lib"] = "lib 1\n", ["docs"] = "docs\n" }, "main1");
		}

		public string Path { get; }

		public string Base { get; }

		public string Rev { get; }

		public string Main1 { get; }

		public string Git(params string[] args)
		{
			var result = Processes.Run("git", args, env, workingDirectory: Path);
			Assert.True(result.ExitCode == 0, $"git {string.Join(' ', args)}: {result.Stderr}");
			return result.Stdout.Trim();
		}

		/// <summary>Writes files (null deletes one) and commits them on the checked-out branch.</summary>
		public string Commit(Dictionary<string, string?> files, string message = "change")
		{
			foreach (var (name, content) in files)
			{
				var path = System.IO.Path.Combine(Path, name);
				if (content is null)
				{
					File.Delete(path);
					continue;
				}
				Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
				File.WriteAllText(path, content);
			}
			Git("add", "-A");
			Git("commit", "-q", "--allow-empty", "-m", message);
			return Git("rev-parse", "HEAD");
		}

		/// <summary>Commits files on main, then checks feature out again.</summary>
		public string OnMain(Dictionary<string, string?> files, string message)
		{
			Git("checkout", "-q", "main");
			var commit = Commit(files, message);
			Git("checkout", "-q", "feature");
			return commit;
		}

		/// <summary>Merges branch into the checked-out one, then folds edit into the merge commit.</summary>
		public string Merge(string branch, Dictionary<string, string>? edit = null)
		{
			Git("merge", "-q", "--no-ff", "--no-edit", branch);
			if (edit is not null)
			{
				foreach (var (name, content) in edit)
					File.WriteAllText(System.IO.Path.Combine(Path, name), content);
				Git("add", "-A");
				Git("commit", "-q", "--amend", "--no-edit");
			}
			return Git("rev-parse", "HEAD");
		}

		/// <summary>
		/// Runs the step for a pull_request synchronize event at head. reviewed: commits Copilot reviewed; noted: commits with Copilot's
		/// quota note (the head when not given); reviews: any other reviews; current: the PR's head by now (head when not given);
		/// runs: how the check job went in each Claude Review run for current; action: the event's action.
		/// </summary>
		public Checked Check(string head, IEnumerable<string>? reviewed = null, string? current = null, IEnumerable<string>? runs = null,
			IEnumerable<string>? noted = null, IEnumerable<JsonObject>? reviews = null, string action = "synchronize",
			IEnumerable<string>? failing = null)
		{
			Git("update-ref", "refs/remotes/origin/main", "main");
			var all = new JsonArray([
				.. reviews ?? [],
				.. (reviewed ?? []).Select(commit => Review(Copilot, commit, "Copilot reviewed 3 files.")),
				.. (noted ?? [head]).Select(commit => Review(Copilot, commit, QuotaNote)),
			]);
			var states = (runs ?? []).ToArray();
			var routes = new JsonObject
			{
				[$"pulls/{Pr}"] = Payload(new JsonObject { ["head"] = new JsonObject { ["sha"] = current ?? head } }),
				[$"pulls/{Pr}/reviews"] = Payload(all),
				["actions/runs"] = Payload(new JsonObject
				{
					["workflow_runs"] = new JsonArray([
						.. states.Select((_, i) => new JsonObject { ["id"] = i + 1, ["name"] = "Claude Review" }),
						new JsonObject { ["id"] = 99, ["name"] = "CI" },
					]),
				}),
			};
			for (var i = 0; i < states.Length; i++)
			{
				var done = states[i] is not ("in_progress" or "queued");
				routes[$"actions/runs/{i + 1}/jobs"] = Payload(new JsonObject
				{
					["jobs"] = new JsonArray(
						new JsonObject { ["name"] = "Review with Claude", ["status"] = "queued", ["conclusion"] = null },
						new JsonObject
						{
							["name"] = CheckJob,
							["status"] = done ? "completed" : states[i],
							["conclusion"] = done ? states[i] : null,
						}),
				});
			}
			foreach (var route in failing ?? [])
				routes[route] = new JsonObject { ["__error__"] = "HTTP 502: Bad Gateway" };

			using var runner = new TempFolder();
			var routesFile = runner.File("routes.json");
			File.WriteAllText(routesFile, routes.ToJsonString());
			var log = runner.File("gh.log");
			File.WriteAllText(log, "");
			var output = runner.File("output");
			File.WriteAllText(output, "");
			var stepEnv = new Dictionary<string, string>
			{
				["PATH"] = Fakes.OnPath("RoutedGh"),
				["GH_TOKEN"] = "token",
				["REPOSITORY"] = Repository,
				["PR_NUMBER"] = Pr.ToString(CultureInfo.InvariantCulture),
				["HEAD_SHA"] = head,
				["BASE_REF"] = "main",
				["ACTION"] = action,
				["GITHUB_OUTPUT"] = output,
				["RUNNER_TEMP"] = runner.Path,
				["FAKE_GH_ROUTES"] = routesFile,
				["FAKE_GH_LOG"] = log,
			};

			var result = Steps.RunStep(WorkflowFiles.Step("claude-review.yml", "check"), stepEnv, workingDirectory: Path);

			var outputs = StepOutputs.Read(output);
			var listed = runner.File("reviewed.txt");
			var calls = File.ReadAllLines(log).Select(line => JsonSerializer.Deserialize<List<string>>(line)!).ToList();
			return new Checked(result.ExitCode, outputs.GetValueOrDefault("skip"), result.Stdout + result.Stderr, outputs,
				File.Exists(listed) ? File.ReadAllText(listed).Split('\n', StringSplitOptions.RemoveEmptyEntries) : [], calls);
		}

		static JsonObject Payload(JsonNode payload) => new() { ["payload"] = payload };

		public void Dispose() => folder.Dispose();
	}

	static void AssertSkip(string expected, Checked check)
	{
		Assert.True(check.ExitCode == 0, check.Stdout);
		Assert.Equal(expected, check.SkipOutput);
	}

	// ── A head that only merges main into a reviewed commit ──

	[Fact]
	public void Check_ACleanMergeOfMainIntoAReviewedCommit_Skips()
	{
		using var repo = new History();
		var head = repo.Merge("main");

		var check = repo.Check(head, [repo.Rev]);

		AssertSkip("true", check);
		Assert.StartsWith("::notice::", check.Stdout, StringComparison.Ordinal);
		Assert.Contains(repo.Rev, check.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Check_AChainOfCleanMerges_Skips()
	{
		using var repo = new History();
		repo.Merge("main");
		repo.OnMain(new() { ["lib"] = "lib 2\n" }, "main2");
		var head = repo.Merge("main");

		AssertSkip("true", repo.Check(head, [repo.Rev]));
	}

	[Fact]
	public void Check_AMergeThatTakesMainsDeletion_Skips()
	{
		using var repo = new History();
		repo.OnMain(new() { ["lib"] = null }, "drop lib");
		var head = repo.Merge("main");

		AssertSkip("true", repo.Check(head, [repo.Rev]));
	}

	[Fact]
	public void Check_AHeadThatWasReviewed_Skips()
	{
		using var repo = new History();

		AssertSkip("true", repo.Check(repo.Rev, [repo.Rev]));
	}

	[Fact]
	public void Check_AMergeThatAlsoChangesAFile_Reviews()
	{
		using var repo = new History();
		var head = repo.Merge("main", edit: new() { ["app"] = "app 2\n" });

		AssertSkip("false", repo.Check(head, [repo.Rev]));
	}

	[Fact]
	public void Check_AMergeThatAddsAFile_Reviews()
	{
		using var repo = new History();
		var head = repo.Merge("main", edit: new() { ["extra"] = "x\n" });

		AssertSkip("false", repo.Check(head, [repo.Rev]));
	}

	[Fact]
	public void Check_AMergeWhereBothSidesChangedAFile_Reviews()
	{
		// Different lines, so git merges it cleanly; the rule can't tell that from an edit.
		using var repo = new History();
		var rev2 = repo.Commit(new() { ["shared"] = "ONE\ntwo\nthree\nfour\nfive\n" }, "rev2");
		repo.OnMain(new() { ["shared"] = "one\ntwo\nthree\nfour\nFIVE\n" }, "main2");
		var head = repo.Merge("main");

		AssertSkip("false", repo.Check(head, [rev2]));
	}

	[Fact]
	public void Check_AMergeOfABranchNotOnMain_Reviews()
	{
		using var repo = new History();
		repo.Git("checkout", "-q", "-b", "side", repo.Base);
		repo.Commit(new() { ["lib"] = "side\n" }, "side");
		repo.Git("checkout", "-q", "feature");
		var head = repo.Merge("side");

		AssertSkip("false", repo.Check(head, [repo.Rev]));
	}

	[Fact]
	public void Check_AMergeIntoACommitNobodyReviewed_Reviews()
	{
		using var repo = new History();
		var head = repo.Merge("main");

		AssertSkip("false", repo.Check(head, [Nobody]));
	}

	[Fact]
	public void Check_AMergeOfThePrIntoMainsSide_Reviews()
	{
		using var repo = new History();
		repo.Git("checkout", "-q", "-b", "backwards", repo.Main1);
		var head = repo.Merge("feature");

		AssertSkip("false", repo.Check(head, [repo.Rev]));
	}

	[Fact]
	public void Check_ANewCommit_Reviews()
	{
		using var repo = new History();
		var head = repo.Commit(new() { ["app"] = "app 3\n" }, "fix");

		AssertSkip("false", repo.Check(head, [repo.Rev]));
	}

	[Fact]
	public void Check_PastTheChainLimit_Reviews()
	{
		using var repo = new History();
		var heads = new List<string>();
		for (var n = 0; n < 6; n++)
		{
			repo.OnMain(new() { ["lib"] = $"lib {n + 2}\n" }, $"main{n + 2}");
			heads.Add(repo.Merge("main"));
		}

		AssertSkip("true", repo.Check(heads[4], [repo.Rev]));
		AssertSkip("false", repo.Check(heads[5], [repo.Rev]));
	}

	[Fact]
	public void Check_WhenGitErrors_FailsWithoutASkip()
	{
		using var repo = new History();

		var check = repo.Check(Unfetched, [repo.Rev]);

		Assert.NotEqual(0, check.ExitCode);
		Assert.Null(check.SkipOutput);
	}

	// ── Only a PR Auto-Merge on main with reviewCovering and the review loop honours the skip ──

	[Fact]
	public void Check_ACleanMergeWhereMainHasNoPrAutoMerge_Reviews()
	{
		// A repo can carry this workflow without PR Auto-Merge, which alone honours the skip.
		using var repo = new History();
		repo.OnMain(new() { [".github/workflows/pr-automerge.yml"] = null }, "no PR Auto-Merge");
		var head = repo.Merge("main");

		AssertSkip("false", repo.Check(head, [repo.Rev]));
		AssertSkip("false", repo.Check(repo.Rev, [repo.Rev]));
	}

	[Fact]
	public void Check_ACleanMergeWhereMainsPrAutoMergePredatesTheRule_Reviews()
	{
		// A main whose PR Auto-Merge predates the rule still wants a review of the exact head.
		using var repo = new History();
		repo.OnMain(new() { [".github/workflows/pr-automerge.yml"] = "name: PR Auto-Merge\n" }, "old PR Auto-Merge");
		var head = repo.Merge("main");

		AssertSkip("false", repo.Check(head, [repo.Rev]));
	}

	[Fact]
	public void Check_ACleanMergeWhereMainsPrAutoMergeHasTheOldGate_Reviews()
	{
		// reviewCovering without the review loop: the old gate counts a Claude review of an earlier commit only with Copilot's note
		// on it, so the merge needs a review of its own.
		using var repo = new History();
		repo.OnMain(new()
		{
			[".github/workflows/pr-automerge.yml"] = "name: PR Auto-Merge\n# async function reviewCovering(sha, reviewedCommits, base, depth = 0) {\n",
		}, "old gate");
		var head = repo.Merge("main");

		AssertSkip("false", repo.Check(head, [repo.Rev]));
	}

	[Fact]
	public void Check_ACleanMergeWhereMainsPrAutoMergeHasTheReviewLoop_Skips()
	{
		using var repo = new History();
		var head = repo.Merge("main");

		AssertSkip("true", repo.Check(head, [repo.Rev]));
	}

	// ── The commits the step lists as reviewed: a clean merge of main into any of them is skipped ──

	[Fact]
	public void ReviewedList_AClaudeReviewOfAnyCommit_IsListedNotOnlyTheHeadOrANotedOne()
	{
		using var repo = new History();

		var check = repo.Check(repo.Rev, noted: [], reviews: [
			ClaudeReviewOf("older"),
			ClaudeReviewOf("current", "\n<!-- claude-review:off-diff -->\n**Claude Review**"),
			Review(Copilot, "noted", QuotaNote),
			ClaudeReviewOf("noted"),
		]);

		Assert.Equal(["current", "noted", "older"], check.Reviewed.Order(StringComparer.Ordinal));
	}

	[Fact]
	public void ReviewedList_ACopilotReview_IsListedButNotItsQuotaNoteOrAnyoneElsesReview()
	{
		using var repo = new History();

		var check = repo.Check(repo.Rev, noted: [], reviews: [
			Review(Copilot, "copilot-reviewed", "Copilot reviewed 3 files."),
			Review(Copilot, "note-only", QuotaNote),
			Review(Actions, "unmarked", "Some other workflow's review."),
			Review("octo", "person", ClaudeMarker + "\nQuoting the marker."),
		]);

		Assert.Equal(["copilot-reviewed"], check.Reviewed);
	}

	[Fact]
	public void Check_ACleanMergeIntoACommitClaudeReviewedThatIsNeitherTheHeadNorNoted_Skips()
	{
		// Claude reviewed the real commit, then main was merged in.
		using var repo = new History();
		var head = repo.Merge("main");

		AssertSkip("true", repo.Check(head, noted: [], reviews: [ClaudeReviewOf(repo.Rev)]));
	}

	[Fact]
	public void Check_AChainOfCleanMergesIntoACommitClaudeReviewed_Skips()
	{
		using var repo = new History();
		repo.Merge("main");
		repo.OnMain(new() { ["lib"] = "lib 2\n" }, "main2");
		var head = repo.Merge("main");

		AssertSkip("true", repo.Check(head, noted: [], reviews: [ClaudeReviewOf(repo.Rev, "\nA finding.")]));
	}

	[Fact]
	public void Check_AMergeThatAlsoChangesAFile_ReviewsWhateverClaudeReviewed()
	{
		using var repo = new History();
		var head = repo.Merge("main", edit: new() { ["app"] = "app 2\n" });

		AssertSkip("false", repo.Check(head, noted: [], reviews: [ClaudeReviewOf(repo.Rev)]));
	}

	[Fact]
	public void Check_AMergeOfABranchNotOnMain_ReviewsWhateverClaudeReviewed()
	{
		using var repo = new History();
		repo.Git("checkout", "-q", "-b", "side", repo.Base);
		repo.Commit(new() { ["lib"] = "side\n" }, "side");
		repo.Git("checkout", "-q", "feature");
		var head = repo.Merge("side");

		AssertSkip("false", repo.Check(head, noted: [], reviews: [ClaudeReviewOf(repo.Rev)]));
	}

	[Fact]
	public void Check_AMergeIntoACommitNobodyReviewed_StillReviews()
	{
		using var repo = new History();
		var head = repo.Merge("main");

		AssertSkip("false", repo.Check(head, noted: [],
			reviews: [ClaudeReviewOf(Nobody), Review(Actions, repo.Rev, "Some other workflow's review.")]));
	}

	[Fact]
	public void Check_ANewCommitOnTopOfAReviewedOne_StillReviews()
	{
		using var repo = new History();
		var head = repo.Commit(new() { ["app"] = "app 3\n" }, "fix");

		AssertSkip("false", repo.Check(head, noted: [], reviews: [ClaudeReviewOf(repo.Rev)]));
	}

	[Fact]
	public void Check_ALabelAddedToACleanMergeHead_StillAsksForItsReviewBeforeReadingAReview()
	{
		// Only a push can be a merge from main; the owner adding the label asks for a review of the current head, and the step's shell
		// says so before it reads a single review.
		using var repo = new History();
		var head = repo.Merge("main");

		var check = repo.Check(head, [repo.Rev], action: "labeled");

		AssertSkip("false", check);
		Assert.Equal([["api", $"repos/{Repository}/pulls/{Pr}", "--jq", ".head.sha"]], check.Calls);
	}

	[Fact]
	public void WorkflowHeader_SaysTheLabelComesOffWhenTheReviewLoopIsExhausted_AndListsEveryClaudeReview()
	{
		// Not "at the review cap and at MAX_CLAUDE_ROUNDS", and no Claude review "isn't listed".
		var text = Workflow;
		var header = Before(text, "\n\"on\":");

		Assert.Matches(new Regex("exhaust", RegexOptions.IgnoreCase), header);
		Assert.DoesNotContain("at the review cap", header, StringComparison.Ordinal);
		Assert.DoesNotContain("Claude's review of an earlier commit with no note isn't listed", text, StringComparison.Ordinal);
	}

	// ── A stale head: the PR moved on to a newer head before this run's check ──

	[Fact]
	public void Check_AStaleHeadWhenTheNewerPushAddsACommit_Skips()
	{
		using var repo = new History();
		var newer = repo.Commit(new() { ["app"] = "app 3\n" }, "fix");

		var check = repo.Check(repo.Rev, [], current: newer);

		AssertSkip("true", check);
		Assert.Contains("that push's run reviews it instead", check.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Check_AStaleHeadThatACleanMergeFromMainCovers_Reviews()
	{
		// An app's or Copilot's push of the merge starts no review, so this run reviews rev.
		using var repo = new History();
		var newer = repo.Merge("main");

		var check = repo.Check(repo.Rev, [], current: newer);

		AssertSkip("false", check);
		Assert.Contains($"Claude reviews {repo.Rev}", check.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Check_AStaleHeadUnderAChainOfCleanMerges_Reviews()
	{
		using var repo = new History();
		repo.Merge("main");
		repo.OnMain(new() { ["lib"] = "lib 2\n" }, "main2");
		var newer = repo.Merge("main");

		AssertSkip("false", repo.Check(repo.Rev, [], current: newer));
	}

	[Fact]
	public void Check_AStaleHeadThatWasReviewedUnderACleanMerge_Skips()
	{
		using var repo = new History();
		var newer = repo.Merge("main");

		AssertSkip("true", repo.Check(repo.Rev, [repo.Rev], current: newer));
	}

	[Fact]
	public void Check_AStaleHeadUnderAMergeThatChangesAFile_Skips()
	{
		using var repo = new History();
		var newer = repo.Merge("main", edit: new() { ["app"] = "app 2\n" });

		AssertSkip("true", repo.Check(repo.Rev, [], current: newer));
	}

	[Fact]
	public void Check_AStaleHeadWhenTheNewerHeadIsntFetched_Skips()
	{
		using var repo = new History();

		var check = repo.Check(repo.Rev, [], current: Unfetched);

		AssertSkip("true", check);
		Assert.Contains("that push's run reviews it instead", check.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Check_AStaleHeadWhereMainHasNoPrAutoMerge_Skips()
	{
		// Without reviewCovering on main a review of rev wouldn't cover the merge.
		using var repo = new History();
		repo.OnMain(new() { [".github/workflows/pr-automerge.yml"] = null }, "no PR Auto-Merge");
		var newer = repo.Merge("main");

		AssertSkip("true", repo.Check(repo.Rev, [], current: newer));
	}

	[Fact]
	public void Check_AStaleHeadsReview_IsMarkedForItsOwnConcurrencyGroup()
	{
		using var repo = new History();
		var newer = repo.Merge("main");

		var stale = repo.Check(repo.Rev, [], current: newer, runs: ["skipped"]);
		AssertSkip("false", stale);
		Assert.Equal("true", stale.Outputs["stale"]);

		Assert.Equal("false", repo.Check(newer, [repo.Rev]).Outputs["stale"]);
	}

	[Fact]
	public void Check_AStaleHeadWhenARunForTheNewerHeadReviews_Skips()
	{
		// A person pushed the merge: that run's check job ran, so it reviews, and two reviews would race.
		using var repo = new History();
		var newer = repo.Merge("main");

		foreach (var state in (string[])["in_progress", "queued", "success"])
		{
			var check = repo.Check(repo.Rev, [], current: newer, runs: ["skipped", state]);
			Assert.True(check.ExitCode == 0 && check.SkipOutput == "true", $"{state}: {check.Stdout}");
			Assert.Contains($"a run for {newer} handles its review", check.Stdout, StringComparison.Ordinal);
		}
	}

	[Fact]
	public void Workflow_StaleReviews_CantCancelTheNewerHeads()
	{
		// The review and post jobs' concurrency groups for a stale head are keyed by it.
		var workflow = Workflow;
		foreach (var (job, needs) in ((string, string)[])[("claude-review", "merge-from-main"), ("claude-review-post", "review")])
		{
			var pattern = "group: " + Regex.Escape(job) + @"-\$\{\{ github\.event\.pull_request\.number \}\}\$\{\{ needs\."
				+ Regex.Escape(needs) + @"\.outputs\.stale == 'true' && format\('-\{0\}', github\.event\.pull_request\.head\.sha\)";
			Assert.True(Regex.IsMatch(workflow, pattern), job);
		}
		Assert.Contains("stale: ${{ steps.check.outputs.stale == 'true' }}", workflow, StringComparison.Ordinal);
		Assert.Contains("stale: ${{ needs.merge-from-main.outputs.stale }}", workflow, StringComparison.Ordinal);
	}

	[Fact]
	public void Check_ABotPushedCleanMergeWhenTheStaleHeadHasNoCopilotNote_ReviewsTheMergeItself()
	{
		// PR Auto-Merge counts a Claude review of an earlier commit only with Copilot's note on it, so a review of rev can't cover the
		// newer clean merge. This run reviews the merge itself.
		using var repo = new History();
		var newer = repo.Merge("main");

		var check = repo.Check(repo.Rev, [], current: newer, runs: ["skipped"], noted: []);

		AssertSkip("false", check);
		Assert.Contains("has no Copilot note", check.Stdout, StringComparison.Ordinal);
		Assert.Contains($"Claude reviews {newer} itself", check.Stdout, StringComparison.Ordinal);
		Assert.Equal(newer, check.Outputs["sha"]);
		Assert.Equal(repo.Git("rev-parse", "main"), check.Outputs["base"]);
		Assert.Equal("true", check.Outputs["stale"]);
	}

	[Fact]
	public void Check_TheMerge_IsReviewedAgainstTheCurrentMainTipNotTheStaleHeadsBase()
	{
		// The merge contains a newer main than the base the stale head's event carried, so the diff must start at main's tip.
		using var repo = new History();
		var newer = repo.Merge("main");
		repo.OnMain(new() { ["lib"] = "lib 2\n" }, "main2");

		var check = repo.Check(repo.Rev, [], current: newer, runs: ["skipped"], noted: []);

		AssertSkip("false", check);
		Assert.Equal(repo.Git("rev-parse", "main"), check.Outputs["base"]);
		Assert.NotEqual(repo.Main1, check.Outputs["base"]);
	}

	[Fact]
	public void Check_ABotPushedCleanMergeUnderAChainOfCleanMergesWhenTheStaleHeadHasNoNote_ReviewsTheMerge()
	{
		using var repo = new History();
		repo.Merge("main");
		repo.OnMain(new() { ["lib"] = "lib 2\n" }, "main2");
		var newer = repo.Merge("main");

		var check = repo.Check(repo.Rev, [], current: newer, runs: ["skipped"], noted: []);

		AssertSkip("false", check);
		Assert.Equal(newer, check.Outputs["sha"]);
	}

	[Fact]
	public void Check_TheStaleHeadThatCarriesCopilotsNote_IsStillReviewed()
	{
		using var repo = new History();
		var newer = repo.Merge("main");

		var check = repo.Check(repo.Rev, [], current: newer, runs: ["skipped"], noted: [repo.Rev]);

		AssertSkip("false", check);
		Assert.Contains($"Claude reviews {repo.Rev}", check.Stdout, StringComparison.Ordinal);
		Assert.Equal(repo.Rev, check.Outputs["sha"]);
		Assert.Equal("", check.Outputs["base"]);
	}

	[Fact]
	public void Check_TheEventHeadWhenItIsThePullRequestsHead_IsReviewed()
	{
		using var repo = new History();

		var check = repo.Check(repo.Rev, []);

		AssertSkip("false", check);
		Assert.Equal(repo.Rev, check.Outputs["sha"]);
		Assert.Equal("", check.Outputs["base"]);
		Assert.Equal("false", check.Outputs["stale"]);
	}

	[Theory]
	[InlineData("merge that edits a file")]
	[InlineData("added commit")]
	[InlineData("run that reviews")]
	[InlineData("reviewed under")]
	[InlineData("no PR Auto-Merge on main")]
	public void Check_AStaleHeadItSkips_DoesNotNameTheNewerHeadToReview(string shape)
	{
		using var repo = new History();
		string[] runs = ["skipped"];
		string[] reviewed = [];
		string newer;
		switch (shape)
		{
			case "merge that edits a file":
				newer = repo.Merge("main", edit: new() { ["app"] = "app 2\n" });
				break;
			case "added commit":
				newer = repo.Commit(new() { ["app"] = "app 3\n" }, "fix");
				break;
			case "run that reviews":
				newer = repo.Merge("main");
				runs = ["skipped", "success"];
				break;
			case "reviewed under":
				newer = repo.Merge("main");
				reviewed = [repo.Rev];
				break;
			default:
				repo.OnMain(new() { [".github/workflows/pr-automerge.yml"] = null }, "no PR Auto-Merge");
				newer = repo.Merge("main");
				break;
		}

		var check = repo.Check(repo.Rev, reviewed, current: newer, runs: runs, noted: []);

		AssertSkip("true", check);
		Assert.NotEqual(newer, check.Outputs.GetValueOrDefault("sha"));
	}

	[Fact]
	public void MergeFromMainJob_HandsTheCommitAndBaseToTheReviewAndPostJobs()
	{
		// The review checks out and diffs the commit the check names, and the post lands on it, each with the event's values as the
		// fallback.
		var workflow = Workflow;
		var checkJob = Before(After(workflow, "  merge-from-main:"), "\n  review:");
		var reviewJob = Before(After(workflow, "\n  review:"), "\n  post:");
		var postJob = After(workflow, "\n  post:");

		Assert.Contains("sha: ${{ steps.check.outputs.sha }}", checkJob, StringComparison.Ordinal);
		Assert.Contains("base: ${{ steps.check.outputs.base }}", checkJob, StringComparison.Ordinal);
		Assert.Contains("ref: ${{ needs.merge-from-main.outputs.sha || github.event.pull_request.head.sha }}", reviewJob, StringComparison.Ordinal);
		Assert.Contains("HEAD_SHA: ${{ needs.merge-from-main.outputs.sha || github.event.pull_request.head.sha }}", reviewJob, StringComparison.Ordinal);
		Assert.Contains("BASE_SHA: ${{ needs.merge-from-main.outputs.base || github.event.pull_request.base.sha }}", reviewJob, StringComparison.Ordinal);
		Assert.Contains("sha: ${{ needs.merge-from-main.outputs.sha }}", reviewJob, StringComparison.Ordinal);
		Assert.Contains("HEAD_SHA: ${{ needs.review.outputs.sha || github.event.pull_request.head.sha }}", postJob, StringComparison.Ordinal);
	}

	[Fact]
	public void Workflow_ConcurrencyGroups_StayKeyedByTheEventsHead()
	{
		var groups = ConcurrencyGroup().Matches(Workflow).Select(match => match.Value).ToList();

		Assert.NotEmpty(groups);
		Assert.All(groups, group => Assert.Contains("github.event.pull_request.head.sha", group, StringComparison.Ordinal));
		Assert.DoesNotContain(groups, group => group.Contains("outputs.sha", StringComparison.Ordinal));
	}

	[Fact]
	public void Check_AStaleHeadThatCarriesCopilotsNote_Reviews()
	{
		using var repo = new History();
		var newer = repo.Merge("main");

		var check = repo.Check(repo.Rev, [], current: newer, runs: ["skipped"], noted: [repo.Rev]);

		AssertSkip("false", check);
		Assert.Contains($"Claude reviews {repo.Rev}", check.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Check_AStaleHeadThatAReviewUnderItsOwnCleanMergeCovers_Skips()
	{
		// rev reviewed; head1 merges main into rev; head2 (an app's push) merges main into head1.
		using var repo = new History();
		var head1 = repo.Merge("main");
		repo.OnMain(new() { ["lib"] = "lib 2\n" }, "main2");
		var head2 = repo.Merge("main");

		var check = repo.Check(head1, [repo.Rev], current: head2, runs: ["skipped"]);

		AssertSkip("true", check);
		Assert.Contains($"the review of {repo.Rev} covers it", check.Stdout, StringComparison.Ordinal);
		Assert.Equal("false", check.Outputs["stale"]);
		// Unreviewed, head1 is reviewed instead.
		AssertSkip("false", repo.Check(head1, [], current: head2, runs: ["skipped"]));
	}

	[Fact]
	public void Check_AStaleHead_IsMarkedBeforeAnyOtherApiCall()
	{
		// stale=true is written as soon as the head is seen to be stale, so a later failure keeps the stale group.
		var step = After(Workflow, "id: check");
		var staleAt = step.IndexOf("echo \"stale=true\" >> \"$GITHUB_OUTPUT\"", StringComparison.Ordinal);
		Assert.True(staleAt >= 0);
		Assert.True(staleAt < step.IndexOf("actions/runs?head_sha=", StringComparison.Ordinal));
		Assert.True(step.IndexOf("actions/runs?head_sha=", StringComparison.Ordinal) < step.IndexOf("/reviews", StringComparison.Ordinal));

		// And as the step runs: the reviews can't be read, so it fails, and stale=true is already out.
		using var repo = new History();
		var newer = repo.Merge("main");

		var check = repo.Check(repo.Rev, [], current: newer, failing: [$"pulls/{Pr}/reviews"]);

		Assert.NotEqual(0, check.ExitCode);
		Assert.Equal("true", check.Outputs["stale"]);
		Assert.Null(check.SkipOutput);
	}

	[Fact]
	public void MergeFromMainJob_CanReadActionsRuns()
	{
		var job = Before(After(Workflow, "  merge-from-main:"), "\n  review:");

		Assert.Contains("      actions: read\n", job, StringComparison.Ordinal);
	}

	[GeneratedRegex("group: claude-review[^\n]*")]
	private static partial Regex ConcurrencyGroup();
}
