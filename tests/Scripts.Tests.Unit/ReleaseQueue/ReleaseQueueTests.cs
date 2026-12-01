using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Baseline.Tests;

// Tests of this repo's .github/scripts/ReleaseQueue.cs, one method each (named Method_Scenario_Expected): the script's behaviour first,
// then tests that only the C# port needs.
// main() is ReleaseQueue.Run, whose gh, contains and mainOrder take stand-ins; the writers it takes hold what it prints.
public sealed class ReleaseQueueTests
{
	static JsonObject Pull(long number, string? mergedAt, string? title = null, string? sha = null, string? updatedAt = null, string? author = "mpaulosky") => new()
	{
		["number"] = number,
		["title"] = title ?? $"feat: PR {number}",
		["merged_at"] = mergedAt,
		["updated_at"] = updatedAt ?? mergedAt ?? "2026-09-29T00:00:00Z",
		["merge_commit_sha"] = sha ?? $"sha{number}",
		["author"] = author,
	};

	static JsonObject Release(string tag, long? pr) => new() { ["tag_name"] = tag, ["body"] = $"Source PR: #{(pr is null ? "None" : pr)}\n" };

	static bool NeverContained(string sha) => false;

	static HashSet<BigInteger> Set(params long[] numbers) => [.. numbers.Select(n => (BigInteger)n)];

	static List<BigInteger> List(params long[] numbers) => [.. numbers.Select(n => (BigInteger)n)];

	// Positions on main in merge-time order, as a fresh fetch of main would give them.
	static Dictionary<string, int> OrderOf(IEnumerable<JsonObject> pulls) =>
			pulls.Where(pr => (string?)pr["merged_at"] is not null).OrderBy(pr => (string)pr["merged_at"]!, StringComparer.Ordinal)
					.Select((pr, position) => ((string)pr["merge_commit_sha"]!, position)).ToDictionary();

	static List<BigInteger> Queue(IEnumerable<JsonObject> pulls, HashSet<BigInteger> released, Func<string, bool> inCutoff, bool hasCutoff, long? trigger = null,
			JsonObject? triggerPull = null, Dictionary<string, int>? mainOrder = null, string repository = "octo/demo") =>
			ReleaseQueue.Queue(pulls, released, inCutoff, hasCutoff, repository, trigger, triggerPull, mainOrder);

	// The PR's head as the API gives it: its branch, and the repository that branch is in (null when a fork was deleted).
	static JsonObject WithHead(JsonObject pr, string branch, string? repository)
	{
		pr["head"] = new JsonObject { ["ref"] = branch, ["repo"] = repository is null ? null : new JsonObject { ["full_name"] = repository } };
		return pr;
	}

	// queue()

	[Fact]
	public void Queue_UnreleasedPrs_QueuesThemOldestMergeFirst()
	{
		JsonObject[] pulls = [Pull(12, "2026-09-29T10:02:00Z"), Pull(10, "2026-09-29T10:00:00Z"), Pull(11, "2026-09-29T10:01:00Z")];

		Assert.Equal(List(10, 11, 12), Queue(pulls, [], NeverContained, true, mainOrder: OrderOf(pulls)));
	}

	[Fact]
	public void Queue_ReleasedAndSkipReleasePrs_LeavesThemOut()
	{
		JsonObject[] pulls =
		[
			Pull(10, "2026-09-29T10:00:00Z"),
			Pull(11, "2026-09-29T10:01:00Z", title: "docs: Add release blog for PR #10 [skip-release]"),
			Pull(12, "2026-09-29T10:02:00Z"),
		];

		Assert.Equal(List(12), Queue(pulls, Set(10), NeverContained, true, mainOrder: OrderOf(pulls)));
	}

	// The blog-post PR release.yml opens has [skip-release] in its title, but a title can be edited. Its branch in this repository keeps it
	// out as well; a fork's branch of the same name doesn't, since anyone can push one.
	public static TheoryData<string, string, string?, bool> BlogPostBranch => new()
	{
		{ "this repository's blog-post branch", "docs/release-notes", "octo/demo", false },
		{ "this repository's, named in other case", "docs/release-notes", "Octo/Demo", false },
		{ "a fork's blog-post branch", "docs/release-notes", "someone/demo", true },
		{ "a deleted fork's blog-post branch", "docs/release-notes", null, true },
		{ "another branch in this repository", "docs/release-notes-2", "octo/demo", true },
		{ "a branch whose name differs in case", "docs/Release-Notes", "octo/demo", true },
	};

	[Theory]
	[MemberData(nameof(BlogPostBranch))]
	public void Queue_UnmarkedPrByHeadBranch_LeavesOutOnlyThisRepositorysBlogPostBranch(string _, string branch, string? repository, bool queued)
	{
		JsonObject[] pulls = [WithHead(Pull(10, "2026-09-29T10:00:00Z", title: "docs: Add release blog for PR #9"), branch, repository), Pull(11, "2026-09-29T10:01:00Z")];

		Assert.Equal(queued ? List(10, 11) : List(11), Queue(pulls, [], NeverContained, true, mainOrder: OrderOf(pulls)));
	}

	[Fact]
	public void Queue_ForksBlogPostBranchWithTheMarker_StillLeavesItOut()
	{
		// The branch rule is an extra exclusion: the title marker keeps working on its own.
		JsonObject[] pulls = [WithHead(Pull(10, "2026-09-29T10:00:00Z", title: "docs: x [skip-release]"), "docs/release-notes", "someone/demo"), Pull(11, "2026-09-29T10:01:00Z")];

		Assert.Equal(List(11), Queue(pulls, [], NeverContained, true, mainOrder: OrderOf(pulls)));
	}

	[Fact]
	public void Queue_DependabotMerge_FoldsItIntoTheNextRelease()
	{
		// A dependency bump gets no Release of its own: the next PR's Release tags a later commit, so it contains the bump, and its generated
		// notes list the bump's PR.
		var bump = Pull(30, "2026-09-29T09:00:00Z", title: "chore(deps): bump the all-nuget group with 3 updates", author: "dependabot[bot]");
		var trigger = Pull(31, "2026-09-29T10:00:00Z");
		JsonObject[] pulls = [trigger, bump];

		var queued = Queue(pulls, [], NeverContained, true, trigger: 31, triggerPull: trigger, mainOrder: OrderOf(pulls));

		Assert.Equal(List(31), queued);
	}

	[Fact]
	public void Queue_DependabotPrFetchedOnItsOwn_FoldsItIn()
	{
		// A manual run names a PR fetched with its "user", not a listed "author".
		var bump = Pull(30, "2026-09-29T09:00:00Z");
		bump.Remove("author");
		bump["user"] = new JsonObject { ["login"] = "dependabot[bot]" };

		var queued = Queue([], [], NeverContained, true, trigger: 30, triggerPull: bump, mainOrder: OrderOf([bump]));

		Assert.Empty(queued);
	}

	[Fact]
	public void Queue_PrsInsideTheCutoffRelease_LeavesThemOut()
	{
		// PRs merged before the newest Release are history, even without a Release of their own (for example, merged before release automation
		// existed).
		JsonObject[] pulls = [Pull(1, "2026-01-01T00:00:00Z"), Pull(20, "2026-09-29T10:00:00Z")];

		var queued = Queue(pulls, [], sha => sha == "sha1", true, mainOrder: OrderOf(pulls));

		Assert.Equal(List(20), queued);
	}

	[Fact]
	public void Queue_NoRelease_QueuesOnlyTheTriggeringPr()
	{
		JsonObject[] pulls = [Pull(1, "2026-01-01T00:00:00Z"), Pull(2, "2026-01-02T00:00:00Z")];

		var queued = Queue(pulls, [], NeverContained, false, trigger: 2, mainOrder: OrderOf(pulls));

		Assert.Equal(List(2), queued);
	}

	[Fact]
	public void Queue_ListingMissedTheTriggeringPr_StillQueuesIt()
	{
		JsonObject[] pulls = [Pull(10, "2026-09-29T10:00:00Z")];
		var trigger = Pull(11, "2026-09-29T10:01:00Z");

		var queued = Queue(pulls, [], NeverContained, true, trigger: 11, triggerPull: trigger, mainOrder: OrderOf([.. pulls, trigger]));

		Assert.Equal(List(10, 11), queued);
	}

	[Fact]
	public void Queue_ReleasedTriggeringPr_DoesNotQueueItAgain()
	{
		JsonObject[] pulls = [Pull(10, "2026-09-29T10:00:00Z")];

		Assert.Empty(Queue(pulls, Set(10), NeverContained, true, trigger: 10, mainOrder: OrderOf(pulls)));
	}

	[Fact]
	public void Queue_OlderOwedPrAndManuallyTriggeredNewerOne_PutsTheOlderFirst()
	{
		// A manual run for a newer PR must not let it take a version ahead of an older PR still owed one.
		JsonObject[] pulls = [Pull(10, "2026-09-29T10:00:00Z"), Pull(11, "2026-09-29T10:01:00Z")];

		Assert.Equal(List(10, 11), Queue(pulls, [], NeverContained, true, trigger: 11, mainOrder: OrderOf(pulls)));
	}

	[Fact]
	public void Queue_UnmergedPrs_LeavesThemOut()
	{
		JsonObject[] pulls = [Pull(10, null), Pull(11, "2026-09-29T10:01:00Z")];

		Assert.Equal(List(11), Queue(pulls, [], NeverContained, true, mainOrder: OrderOf(pulls)));
	}

	[Fact]
	public void Queue_PrsMergedInTheSameSecond_FollowsTheirOrderOnMain()
	{
		// merged_at has one-second resolution; main's history decides a tie.
		JsonObject[] pulls = [Pull(21, "2026-09-29T10:00:00Z", sha: "b"), Pull(20, "2026-09-29T10:00:00Z", sha: "a")];
		Dictionary<string, int> order = new() { ["b"] = 0, ["a"] = 1 }; // b merged first

		var queued = Queue(pulls, [], NeverContained, true, mainOrder: order);

		Assert.Equal(List(21, 20), queued);
	}

	[Fact]
	public void Queue_ListedMergeMissingFromMain_StopsTheRun()
	{
		JsonObject[] pulls = [Pull(30, "2026-09-29T10:00:00Z", sha: "known"), Pull(31, "2026-09-29T10:00:00Z", sha: "missing")];

		var error = Assert.Throws<UnknownMergeOrder>(() => Queue(pulls, [], NeverContained, true, mainOrder: new() { ["known"] = 0 }));
		Assert.Contains("#31", error.Message);
	}

	// cutoff_release()

	[Fact]
	public void CutoffRelease_PublishedReleases_ReturnsTheNewestByVersion()
	{
		JsonObject[] releases = [Release("v0.0.9", 9), Release("v0.0.10", 10), Release("v0.0.1-1170", null)];

		Assert.Equal(("v0.0.10", (BigInteger?)10), ReleaseQueue.CutoffRelease(releases));
	}

	[Fact]
	public void CutoffRelease_NoRelease_ReturnsNull()
	{
		Assert.Equal(((string?)null, (BigInteger?)null), ReleaseQueue.CutoffRelease([Release("v0.0.1-1170", null)]));
	}

	// GitHub.merged_pulls()

	// MergedPulls() over canned pages instead of the API.
	sealed class PagedGitHub(List<List<JsonObject>> pages) : QueueGitHub("octo/demo")
	{
		public readonly List<int> Fetched = [];

		protected override List<JsonNode?> ClosedPullsPage(int page)
		{
			Fetched.Add(page);
			return page <= pages.Count ? [.. pages[page - 1].Select(pr => pr.DeepClone())] : [];
		}
	}

	static List<long> Numbers(IEnumerable<JsonNode?> pulls) => [.. pulls.Select(pr => (long)pr!["number"]!)];

	[Fact]
	public void MergedPulls_OlderPages_StopsAtTheBoundary()
	{
		List<List<JsonObject>> pages =
		[
			[Pull(30, "2026-09-29T12:00:00Z"), Pull(29, null, updatedAt: "2026-09-29T11:00:00Z")],
			[Pull(28, "2026-09-29T10:00:00Z"), Pull(5, "2026-01-01T00:00:00Z")],
			[Pull(4, "2025-12-01T00:00:00Z")],
		];
		var gh = new PagedGitHub(pages);

		var numbers = Numbers(gh.MergedPulls("2026-09-29T09:00:00Z"));

		Assert.Equal([30, 28], numbers);
		Assert.Equal([1, 2], gh.Fetched);
	}

	[Fact]
	public void MergedPulls_Pulls_KeepsEachPrsAuthor()
	{
		// The API names the author under "user"; the queue reads it as "author".
		var listed = Pull(30, "2026-09-29T12:00:00Z");
		listed["user"] = new JsonObject { ["login"] = "dependabot[bot]" };
		var gh = new PagedGitHub([[listed]]);

		var pr = Assert.Single(gh.MergedPulls("2026-09-29T09:00:00Z"));

		Assert.Equal("dependabot[bot]", (string?)pr!["author"]);
	}

	[Fact]
	public void MergedPulls_Pulls_KeepsEachPrsHeadBranchAndRepository()
	{
		// The queue reads the head's branch and repository to leave out the blog-post branch's PRs.
		var listed = WithHead(Pull(30, "2026-09-29T12:00:00Z"), "docs/release-notes", "octo/demo");
		((JsonObject)listed["head"]!)["sha"] = "abc";
		var gh = new PagedGitHub([[listed]]);

		var pr = Assert.Single(gh.MergedPulls("2026-09-29T09:00:00Z"));

		Assert.Equal("""{"ref":"docs/release-notes","repo":{"full_name":"octo/demo"}}""", pr!["head"]!.ToJsonString());
	}

	[Fact]
	public void MergedPulls_EveryPrNewerThanTheBoundary_KeepsPaging()
	{
		List<List<JsonObject>> pages = [.. new long[] { 40, 39, 38 }.Select(n => new List<JsonObject> { Pull(n, "2026-09-29T12:00:00Z") })];
		var gh = new PagedGitHub(pages);

		var numbers = Numbers(gh.MergedPulls("2026-09-29T09:00:00Z"));

		Assert.Equal([40, 39, 38], numbers);
		Assert.Equal([1, 2, 3, 4], gh.Fetched);
	}

	// main()

	sealed class FakeGitHub(List<JsonObject> pulls, List<JsonObject> releases) : IQueueGitHub
	{
		public string? Since;
		public Dictionary<long, JsonObject> Extra = [];

		public List<JsonNode?> MergedPulls(string? since)
		{
			Since = since;
			return [.. pulls.Select(pr => pr.DeepClone())];
		}

		public JsonNode? Pull(long number)
		{
			if (Extra.TryGetValue(number, out var extra))
				return extra.DeepClone();
			var pull = (JsonObject)pulls.First(pr => (long)pr["number"]! == number).DeepClone();
			pull["base"] = new JsonObject { ["ref"] = "main" };
			return pull;
		}

		public string PullTitle(BigInteger number) => throw new NotSupportedException();

		public List<JsonNode?> Commits(long number) => throw new NotSupportedException();

		public List<JsonNode?> Files(long number) => throw new NotSupportedException();

		public bool ReleasesFail;

		public List<JsonNode?> Releases() => ReleasesFail
				? throw new CalledProcessError(["gh", "api", "repos/octo/demo/releases?per_page=100"], 1, "gh: Server Error (HTTP 502)\n")
				: [.. releases.Select(release => release.DeepClone())];

		// What each commits/{sha}/pulls read gives, in turn, the last one again once they run out; a null fails as gh does on an HTTP 404.
		public List<List<JsonObject>?> ByCommit = [];
		public List<string> CommitsRead = [];

		public List<JsonNode?> CommitPulls(string sha)
		{
			CommitsRead.Add(sha);
			var answer = ByCommit.Count == 0 ? [] : ByCommit[Math.Min(CommitsRead.Count, ByCommit.Count) - 1];
			if (answer is null)
				throw new CalledProcessError(["gh", "api", $"repos/octo/demo/commits/{sha}/pulls?per_page=100"], 1, "gh: Not Found (HTTP 404)\n");
			return [.. answer.Select(pr => pr.DeepClone())];
		}
	}

	// main(argv, gh=gh, contains=contains, main_order=main_order): its exit code, stdout and stderr. The waits between --sha's reads are
	// kept, not slept.
	static (int Code, string Out, string Err) CallMain(string[] argv, FakeGitHub gh, Func<string, string, bool> contains, Dictionary<string, int> mainOrder,
			List<TimeSpan>? waits = null)
	{
		StringWriter stdout = new(), stderr = new();
		waits ??= [];
		var code = ReleaseQueue.Run(argv, stdout, stderr, _ => gh, contains, mainOrder, waits.Add);
		return (code, stdout.ToString(), stderr.ToString());
	}

	// --sha: release.yml runs on a push to main, so the PR that started it is found from the pushed commit.

	const string Pushed = "0123456789abcdef0123456789abcdef01234567";

	// A merged PR, as commits/{sha}/pulls lists it: its base is main and its merge commit is the pushed one, unless given otherwise.
	static JsonObject Linked(long number, string? mergedAt = "2026-09-29T10:00:00Z", string sha = Pushed, string baseRef = "main")
	{
		var pull = Pull(number, mergedAt, sha: sha);
		pull["base"] = new JsonObject { ["ref"] = baseRef };
		return pull;
	}

	[Fact]
	public void Run_ShaOfAMergedPr_QueuesThatPrAsTheTrigger()
	{
		// No Release yet, so only the trigger can be queued: the queue shows the sha found it.
		FakeGitHub gh = new([Pull(5, "2026-09-29T10:00:00Z", sha: Pushed)], []) { ByCommit = [[Linked(5)]] };
		List<TimeSpan> waits = [];

		var (code, output, err) = CallMain(["--repo", "octo/demo", "--sha", Pushed], gh, (tag, sha) => false, new() { [Pushed] = 0 }, waits);

		Assert.Equal(0, code);
		Assert.Equal([5], Json(output));
		Assert.Equal([Pushed], gh.CommitsRead);
		Assert.Empty(waits);
		Assert.Contains($"Merge commit {Pushed} is PR #5.\n", err, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_ShaLinkedOnlyAfterAWhile_ReadsAgainUntilItIs()
	{
		FakeGitHub gh = new([Pull(5, "2026-09-29T10:00:00Z", sha: Pushed)], []) { ByCommit = [[], [], [Linked(5)]] };
		List<TimeSpan> waits = [];

		var (_, output, _) = CallMain(["--repo", "octo/demo", "--sha", Pushed], gh, (tag, sha) => false, new() { [Pushed] = 0 }, waits);

		Assert.Equal([5], Json(output));
		Assert.Equal(3, gh.CommitsRead.Count);
		Assert.Equal([TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10)], waits);
	}

	// No PR merged into main with this merge commit: a direct push, a PR into another base, an open PR holding the commit, or a merged PR
	// whose merge commit is another one. Each is no trigger, after every read: a notice, and the plain sweep of what's owed.
	public static TheoryData<string, JsonObject[]> NotTheMergedPr => new()
	{
		{ "nothing", [] },
		{ "another base", [Linked(5, baseRef: "develop")] },
		{ "an open PR", [Linked(5, mergedAt: null)] },
		{ "another merge commit", [Linked(5, sha: "fedcba9876543210fedcba9876543210fedcba98")] },
	};

	[Theory]
	[MemberData(nameof(NotTheMergedPr))]
	public void Run_ShaOfNoMergedPrIntoMain_SweepsWithNoTriggerAfterFiveReads(string _, JsonObject[] listed)
	{
		FakeGitHub gh = new([Pull(9, "2026-09-29T09:00:00Z"), Pull(10, "2026-09-29T10:00:00Z")], [Release("v0.0.9", 9)]) { ByCommit = [[.. listed]] };
		List<TimeSpan> waits = [];

		var (code, output, err) = CallMain(["--repo", "octo/demo", "--sha", Pushed], gh, (tag, sha) => sha == "sha9", new() { ["sha9"] = 0, ["sha10"] = 1 }, waits);

		Assert.Equal(0, code);
		Assert.Equal([10], Json(output));
		Assert.Equal(5, gh.CommitsRead.Count);
		Assert.Equal(4, waits.Count);
		Assert.Contains($"::notice::No PR merged into main has merge commit {Pushed}", err, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_ShaOfNoMergedPrAndNoRelease_QueuesNothing()
	{
		FakeGitHub gh = new([Pull(5, "2026-09-29T10:00:00Z")], []);

		var (code, output, _) = CallMain(["--repo", "octo/demo", "--sha", Pushed], gh, (tag, sha) => false, new() { ["sha5"] = 0 });

		Assert.Equal(0, code);
		Assert.Equal([], Json(output));
	}

	[Fact]
	public void Run_ShaOfTwoMergedPrs_SweepsWithNoTriggerWithoutReadingAgain()
	{
		FakeGitHub gh = new([Pull(9, "2026-09-29T09:00:00Z"), Pull(10, "2026-09-29T10:00:00Z")], [Release("v0.0.9", 9)]) { ByCommit = [[Linked(10), Linked(11)]] };
		List<TimeSpan> waits = [];

		var (code, output, err) = CallMain(["--repo", "octo/demo", "--sha", Pushed], gh, (tag, sha) => sha == "sha9", new() { ["sha9"] = 0, ["sha10"] = 1 }, waits);

		Assert.Equal(0, code);
		Assert.Equal([10], Json(output));
		Assert.Single(gh.CommitsRead);
		Assert.Empty(waits);
		Assert.Contains($"::notice::PRs #10 and #11 have merge commit {Pushed}", err, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_ShaLookupFailing_WarnsWithWhatGhSaidAndSweeps()
	{
		FakeGitHub gh = new([Pull(9, "2026-09-29T09:00:00Z"), Pull(10, "2026-09-29T10:00:00Z")], [Release("v0.0.9", 9)]) { ByCommit = [null] };
		List<TimeSpan> waits = [];

		var (code, output, err) = CallMain(["--repo", "octo/demo", "--sha", Pushed], gh, (tag, sha) => sha == "sha9", new() { ["sha9"] = 0, ["sha10"] = 1 }, waits);

		Assert.Equal(0, code);
		Assert.Equal([10], Json(output));
		Assert.Equal(5, gh.CommitsRead.Count);
		Assert.Equal(4, waits.Count);
		var warning = Assert.Single(err.Split('\n'), line => line.StartsWith("::warning::", StringComparison.Ordinal));
		Assert.Contains("non-zero exit status 1", warning, StringComparison.Ordinal);
		Assert.Contains("HTTP 404", warning, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_ShaReadFailingOnceThenLinked_QueuesThePrWithNoWarning()
	{
		FakeGitHub gh = new([Pull(5, "2026-09-29T10:00:00Z", sha: Pushed)], []) { ByCommit = [null, [Linked(5)]] };

		var (_, output, err) = CallMain(["--repo", "octo/demo", "--sha", Pushed], gh, (tag, sha) => false, new() { [Pushed] = 0 });

		Assert.Equal([5], Json(output));
		Assert.DoesNotContain("::warning::", err, StringComparison.Ordinal);
	}

	// Only --sha's own read falls back to a sweep: a failure listing the Releases still fails the run, which exits 1, as it does today.
	[Fact]
	public void Run_ShaFoundButReleasesUnreadable_Throws()
	{
		FakeGitHub gh = new([Pull(5, "2026-09-29T10:00:00Z", sha: Pushed)], []) { ByCommit = [[Linked(5)]], ReleasesFail = true };

		Assert.Throws<CalledProcessError>(() => CallMain(["--repo", "octo/demo", "--sha", Pushed], gh, (tag, sha) => false, new() { [Pushed] = 0 }));
	}

	[Theory]
	[InlineData("0123456789ABCDEF0123456789ABCDEF01234567")]
	[InlineData("0123456789abcdef0123456789abcdef0123456")]
	[InlineData("0123456789abcdef0123456789abcdef012345678")]
	[InlineData("HEAD")]
	[InlineData("0123456789abcdef0123456789abcdef01234567\n")]
	[InlineData("")]
	public void Run_MalformedSha_ExitsTwoBeforeAnyGhCall(string sha)
	{
		StringWriter stdout = new(), stderr = new();

		var code = ReleaseQueue.Run(["--repo", "o/app", "--sha", sha], stdout, stderr, _ => throw new InvalidOperationException("no gh call on a usage error"));

		Assert.Equal(2, code);
		Assert.Equal("", stdout.ToString());
		Assert.EndsWith($"release_queue.cs: error: argument --sha: not a 40-character lowercase hex commit sha: {Py.Repr(sha)}\n", stderr.ToString(), StringComparison.Ordinal);
	}

	[Fact]
	public void Run_PrAndSha_ExitsTwo()
	{
		StringWriter stdout = new(), stderr = new();

		var code = ReleaseQueue.Run(["--repo", "o/app", "--pr", "5", "--sha", Pushed], stdout, stderr, _ => throw new InvalidOperationException("no gh call on a usage error"));

		Assert.Equal(2, code);
		Assert.EndsWith("release_queue.cs: error: argument --sha: not allowed with argument --pr\n", stderr.ToString(), StringComparison.Ordinal);
	}

	static List<long> Json(string output) => JsonSerializer.Deserialize<List<long>>(output)!;

	[Fact]
	public void Run_CutoffRelease_PrintsTheQueueAsJsonAndListsMergesSinceIt()
	{
		FakeGitHub gh = new([Pull(9, "2026-09-29T09:00:00Z"), Pull(10, "2026-09-29T10:00:00Z"), Pull(11, "2026-09-29T10:01:00Z")], [Release("v0.0.9", 9)]);

		var (_, output, _) = CallMain(["--repo", "octo/demo", "--pr", "11"], gh, (tag, sha) => sha == "sha9", new() { ["sha9"] = 0, ["sha10"] = 1, ["sha11"] = 2 });

		Assert.Equal([10, 11], Json(output));
		Assert.Equal("2026-09-29T09:00:00Z", gh.Since);
	}

	[Fact]
	public void Run_ManuallyNamedPrMergedIntoAnotherBranch_SkipsIt()
	{
		// A manual run can name any PR. One merged elsewhere is never owed a release from main, so it's left out instead of failing the run on
		// a merge commit main doesn't have.
		var other = Pull(12, "2026-09-29T10:05:00Z");
		other["base"] = new JsonObject { ["ref"] = "develop" };
		FakeGitHub gh = new([Pull(9, "2026-09-29T09:00:00Z"), Pull(10, "2026-09-29T10:00:00Z")], [Release("v0.0.9", 9)]) { Extra = new() { [12] = other } };

		var (_, output, _) = CallMain(["--repo", "octo/demo", "--pr", "12"], gh, (tag, sha) => sha == "sha9", new() { ["sha9"] = 0, ["sha10"] = 1 });

		Assert.Equal([10], Json(output));
	}

	[Theory]
	[InlineData("octo/demo", new long[] { 10 })]
	[InlineData("someone/demo", new long[] { 10, 12 })]
	public void Run_ManuallyNamedUnmarkedBlogPostBranchPr_SkipsItOnlyFromThisRepository(string headRepository, long[] queued)
	{
		// The rule compares the head's repository with --repo, on a PR fetched on its own too.
		var post = WithHead(Pull(12, "2026-09-29T10:05:00Z", title: "docs: Add release blog for PR #10"), "docs/release-notes", headRepository);
		post["base"] = new JsonObject { ["ref"] = "main" };
		FakeGitHub gh = new([Pull(9, "2026-09-29T09:00:00Z"), Pull(10, "2026-09-29T10:00:00Z")], [Release("v0.0.9", 9)]) { Extra = new() { [12] = post } };

		var (_, output, _) = CallMain(["--repo", "octo/demo", "--pr", "12"], gh, (tag, sha) => sha == "sha9", new() { ["sha9"] = 0, ["sha10"] = 1, ["sha12"] = 2 });

		Assert.Equal(queued, Json(output));
	}

	[Fact]
	public void Run_TagWhoseReleaseWasNeverPublished_IgnoresIt()
	{
		// PR 10 got its tag, but the run failed before the Release: it's still owed one, so the cutoff stays at the last published Release (PR 9).
		FakeGitHub gh = new([Pull(9, "2026-09-29T09:00:00Z"), Pull(10, "2026-09-29T10:00:00Z")], [Release("v0.0.9", 9)]);
		List<string> checkedTags = [];

		bool Contains(string tag, string sha)
		{
			checkedTags.Add(tag);
			return sha == "sha9";
		}

		var (_, output, _) = CallMain(["--repo", "octo/demo"], gh, Contains, new() { ["sha9"] = 0, ["sha10"] = 1 });

		Assert.Equal([10], Json(output));
		Assert.Equal(["v0.0.9"], checkedTags.Distinct());
	}

	// The port's own.

	[Fact]
	public void Run_QueueAndCutoff_WritesThemToStderrAndOnlyJsonToStdout()
	{
		FakeGitHub gh = new([Pull(9, "2026-09-29T09:00:00Z"), Pull(10, "2026-09-29T10:00:00Z"), Pull(11, "2026-09-29T10:01:00Z")], [Release("v0.0.9", 9)]);

		var (code, output, err) = CallMain(["--repo", "octo/demo"], gh, (tag, sha) => sha == "sha9", new() { ["sha9"] = 0, ["sha10"] = 1, ["sha11"] = 2 });

		Assert.Equal(0, code);
		// json.dumps() spacing.
		Assert.Equal("[10, 11]\n", output);
		Assert.Equal("Newest published Release: v0.0.9 (PR #9). Queue: [10, 11].\n", err);
	}

	[Fact]
	public void Run_EmptyQueueWithNoRelease_SaysSo()
	{
		FakeGitHub gh = new([], []);

		var (code, output, err) = CallMain(["--repo", "octo/demo"], gh, (tag, sha) => throw new InvalidOperationException("no cutoff to look in"), []);

		Assert.Equal(0, code);
		Assert.Equal("[]\n", output);
		Assert.Equal("Newest published Release: none. Queue: empty.\n", err);
		Assert.Null(gh.Since);
	}

	[Fact]
	public void CutoffRelease_VersionPast64Bits_ReadsItAsPythonDoes()
	{
		// source_pr_of() reads any run of digits, and int() has no limit.
		var huge = BigInteger.Parse("123456789012345678901234567890", System.Globalization.CultureInfo.InvariantCulture);
		JsonObject release = new() { ["tag_name"] = "v1.0.0", ["body"] = $"Source PR: #{huge}\n" };

		Assert.Equal(("v1.0.0", (BigInteger?)huge), ReleaseQueue.CutoffRelease([release]));
	}

	[Theory]
	[InlineData("v1.2.3", true)]
	[InlineData("v1.2", false)]
	[InlineData("1.2.3", false)]
	[InlineData("v1.2.3-rc1", false)]
	[InlineData("v1.2.3\n", false)]
	[InlineData("v\U0001D7CF.\u0661.0", true)]
	[InlineData("v1..2", false)]
	[InlineData("V1.2.3", false)]
	public void CutoffRelease_Tag_IsACutoffOnlyWhenVMajorMinorPatch(string tag, bool cutoff)
	{
		// re.fullmatch(r"v\d+\.\d+\.\d+"): Python's \d reads astral and Arabic-Indic digits too.
		JsonObject release = new() { ["tag_name"] = tag, ["body"] = "Source PR: #4\n" };

		Assert.Equal(cutoff, ReleaseQueue.CutoffRelease([release]).Tag is not null);
	}

	[Fact]
	public void CutoffRelease_TwoReleasesOfOneVersion_ReturnsTheFirstListed()
	{
		// max() keeps the first of equal keys.
		Assert.Equal(("v1.0.0", (BigInteger?)1), ReleaseQueue.CutoffRelease([Release("v1.0.0", 1), Release("v1.0.0", 2)]));
	}

	[Fact]
	public void Queue_MissingMergeCommit_CountsAsMissingFromMain()
	{
		var pull = Pull(40, "2026-09-29T10:00:00Z");
		pull["merge_commit_sha"] = null;

		var error = Assert.Throws<UnknownMergeOrder>(() => Queue([pull], [], NeverContained, true, mainOrder: []));
		Assert.Equal("merge commits of #40 aren't on the fetched main; retry the run", error.Message);
	}

	[Fact]
	public void Queue_SamePrListedTwice_ReadsTheLaterListing()
	{
		// A dict keyed by number keeps the later value. Here the later one has [skip-release], so the PR is out.
		JsonObject[] pulls = [Pull(10, "2026-09-29T10:00:00Z"), Pull(10, "2026-09-29T10:00:00Z", title: "x [skip-release]"), Pull(11, "2026-09-29T10:01:00Z")];

		Assert.Equal(List(11), Queue(pulls, [], NeverContained, true, mainOrder: new() { ["sha10"] = 0, ["sha11"] = 1 }));
	}

	[Theory]
	[InlineData("--pr", "five", "argument --pr: invalid int value: 'five'")]
	[InlineData("--bogus", null, "unrecognized arguments: --bogus")]
	public void Run_UsageError_ExitsTwoWithArgparsesMessage(string option, string? value, string message)
	{
		StringWriter stdout = new(), stderr = new();
		string[] argv = value is null ? ["--repo", "o/app", option] : ["--repo", "o/app", option, value];

		var code = ReleaseQueue.Run(argv, stdout, stderr, _ => throw new InvalidOperationException("no gh call on a usage error"));

		Assert.Equal(2, code);
		Assert.Equal("", stdout.ToString());
		Assert.Equal($"usage: release_queue.cs {ReleaseQueue.Usage}\nrelease_queue.cs: error: {message}\n", stderr.ToString());
	}
}
