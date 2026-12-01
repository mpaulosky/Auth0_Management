// release_queue.cs's logic: the merged PRs the release workflow still has to release, oldest merge first. release_queue.cs is its entry
// file, and its header the contract; the Releases are read with ReleasePost.cs's gh calls and its SourcePrOf and VersionKey.
using System.Globalization;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Baseline;

// release_post's gh calls, plus the PRs merged since a point in time.
interface IQueueGitHub : IReleaseGitHub
{
	List<JsonNode?> MergedPulls(string? since);

	// The PRs GitHub links to a commit (commits/{sha}/pulls): any that hold it, open or merged, into any base.
	List<JsonNode?> CommitPulls(string sha);
}

// The calls, made through the gh CLI, one method each. ClosedPullsPage is virtual, so a test pages over
// canned data.
class QueueGitHub(string repository) : IQueueGitHub
{
	readonly ReleaseGitHub gh = new(repository);

	public string Repository => gh.Repository;

	public JsonNode? Pull(long number) => gh.Pull(number);

	public string PullTitle(BigInteger number) => gh.PullTitle(number);

	public List<JsonNode?> Commits(long number) => gh.Commits(number);

	public List<JsonNode?> Files(long number) => gh.Files(number);

	public List<JsonNode?> Releases() => gh.Releases();

	public List<JsonNode?> CommitPulls(string sha) =>
			[.. JsonNode.Parse(ReleasePost.Universal(ReleasePost.Utf8.GetString(Script.CheckOutput(["gh", "api", $"repos/{Repository}/commits/{sha}/pulls?per_page=100"]))))!.AsArray()];

	protected virtual List<JsonNode?> ClosedPullsPage(int page)
	{
		var path = $"repos/{Repository}/pulls?state=closed&base=main&sort=updated&direction=desc&per_page={ReleaseQueue.PageSize}&page={page}";
		var output = ReleasePost.Universal(ReleasePost.Utf8.GetString(Script.CheckOutput(["gh", "api", path])));
		return [.. JsonNode.Parse(output)!.AsArray()];
	}

	// Every PR merged into main at or after since (an ISO 8601 time), newest update first.
	//
	// PRs come sorted by last update, newest first, and a PR's update time is never earlier than its merge time. So once one PR was last
	// updated before since, every PR after it was too, and none of them merged after since.
	public List<JsonNode?> MergedPulls(string? since)
	{
		List<JsonNode?> pulls = [];
		for (var page = 1; ; page++)
		{
			var batch = ClosedPullsPage(page);
			if (batch.Count == 0)
				return pulls;
			foreach (var pr in batch)
			{
				if (ReleasePost.Text(ReleasePost.Get(pr, "merged_at")) is { Length: > 0 } mergedAt && Py.CompareCodePoints(mergedAt, Since(since)) >= 0)
				{
					JsonObject pulled = [];
					foreach (var key in new[] { "number", "title", "merged_at", "merge_commit_sha" })
						pulled[key] = ReleasePost.Get(pr, key)?.DeepClone();
					pulled["author"] = ReleasePost.Get(ReleasePost.Get(pr, "user"), "login")?.DeepClone();
					// The head's branch and repository, which ReleaseQueue.Owed reads; a deleted fork's repository is null.
					var head = ReleasePost.Get(pr, "head");
					var headRepository = ReleasePost.Get(head, "repo");
					pulled["head"] = new JsonObject
					{
						["ref"] = ReleasePost.Get(head, "ref")?.DeepClone(),
						["repo"] = headRepository is null ? null : new JsonObject { ["full_name"] = ReleasePost.Get(headRepository, "full_name")?.DeepClone() },
					};
					pulls.Add(pulled);
				}
			}
			if (batch.Any(pr => Py.CompareCodePoints(ReleasePost.Text(ReleasePost.Get(pr, "updated_at")) ?? "", Since(since)) < 0))
				return pulls;
		}
	}

	// A cutoff PR with no merge time can't be compared with, as Python's str >= None can't.
	static string Since(string? since) => since ?? throw new InvalidOperationException("the cutoff PR has no merge time to list the merges since");
}

// A listed PR's merge commit isn't on the fetched main, so its place in the order is unknown.
sealed class UnknownMergeOrder(string message) : Exception(message);

static class ReleaseQueue
{
	public const int PageSize = 100;

	public const string SkipMarker = "[skip-release]";
	public const string Dependabot = "dependabot[bot]";

	// The branch release.yml's blog-post job pushes each post to, in this repository, and opens its PR from.
	public const string BlogPostBranch = "docs/release-notes";

	public const string Usage = "[-h] --repo REPO [--pr PR | --sha SHA]";

	// How often --sha reads the commit's PRs, and how long it waits between reads: GitHub can link a merge commit to its PR a few seconds
	// after the push.
	public const int ShaReads = 5;
	public static readonly TimeSpan ShaWait = TimeSpan.FromSeconds(10);

	// re.fullmatch(r"v\d+\.\d+\.\d+", tag): a v, then three runs of decimal digits (astral ones too, as Python's \d reads them) with a .
	// between each, and nothing else.
	public static bool IsReleaseTag(string tag)
	{
		if (!tag.StartsWith('v'))
			return false;
		var at = 1;
		for (var part = 0; part < 3; part++)
		{
			if (part > 0 && (at >= tag.Length || tag[at++] != '.'))
				return false;
			var length = ReleasePost.DigitsAt(tag, at);
			if (length == 0)
				return false;
			at += length;
		}
		return at == tag.Length;
	}

	// A PR's number, as the JSON holds it.
	public static BigInteger Number(JsonNode? pr) => BigInteger.Parse(ReleasePost.Get(pr, "number")!.ToJsonString(), CultureInfo.InvariantCulture);

	// (tag, source PR number) of the newest published Release by version, or (null, null).
	public static (string? Tag, BigInteger? Pr) CutoffRelease(IEnumerable<JsonNode?> releases)
	{
		(string? Tag, BigInteger? Pr) newest = (null, null);
		foreach (var release in releases)
		{
			var tag = ReleasePost.Text(ReleasePost.Get(release, "tag_name")) ?? "";
			if (!IsReleaseTag(tag) || ReleasePost.SourcePrOf(release) is not { } pr)
				continue;
			// max() keeps the first of equal keys.
			if (newest.Tag is null || ReleasePost.VersionKey(tag).CompareTo(ReleasePost.VersionKey(newest.Tag)) > 0)
				newest = (tag, pr);
		}
		return newest;
	}

	// {merge commit sha: position} along main's first-parent history, oldest first.
	//
	// Fetches main first, so every PR already listed as merged has its commit here.
	public static Dictionary<string, int> MainHistoryOrder()
	{
		Script.CheckOutput(["git", "fetch", "--quiet", "origin", "main"]);
		var output = ReleasePost.Utf8.GetString(Script.CheckOutput(["git", "rev-list", "--first-parent", "--reverse", "FETCH_HEAD"]));
		Dictionary<string, int> order = [];
		foreach (var (sha, position) in output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select((sha, position) => (sha, position)))
			order[sha] = position;
		return order;
	}

	// Whether the commit is the tag's commit or one of its ancestors.
	public static bool TagContains(string tag, string sha) => Script.Capture(["git", "merge-base", "--is-ancestor", sha, tag]).Code == 0;

	// The PR author's login: listed PRs carry "author", a PR fetched on its own carries "user".
	public static string? AuthorOf(JsonNode? pr) =>
			ReleasePost.Text(ReleasePost.Get(pr, "author")) is { Length: > 0 } author ? author : ReleasePost.Text(ReleasePost.Get(ReleasePost.Get(pr, "user"), "login"));

	// Whether the PR came from the blog-post branch in this repository (owner/name, which GitHub matches in any case). A fork's branch of the
	// same name doesn't count: anyone can push one.
	public static bool FromBlogPostBranch(JsonNode? pr, string repository)
	{
		var head = ReleasePost.Get(pr, "head");
		return ReleasePost.Text(ReleasePost.Get(head, "ref")) == BlogPostBranch
				&& string.Equals(ReleasePost.Text(ReleasePost.Get(ReleasePost.Get(head, "repo"), "full_name")), repository, StringComparison.OrdinalIgnoreCase);
	}

	public static bool Owed(JsonNode? pr, ISet<BigInteger> released, Func<string, bool> inCutoff, string repository) =>
			ReleasePost.Text(ReleasePost.Get(pr, "merged_at")) is { Length: > 0 }
			&& !(ReleasePost.Text(ReleasePost.Get(pr, "title")) ?? "").Contains(SkipMarker, StringComparison.Ordinal)
			&& !FromBlogPostBranch(pr, repository)
			&& AuthorOf(pr) != Dependabot
			&& !released.Contains(Number(pr))
			&& !inCutoff(ReleasePost.Text(ReleasePost.Get(pr, "merge_commit_sha")) ?? "");

	// The PR numbers owed a release, oldest merge first.
	//
	// Order comes from each merge commit's position on main (mainOrder), never from merged_at: that has one-second resolution, so two merges
	// in the same second would tie. main is fetched after the PRs are listed, so every one of them should be there; if one isn't, throw
	// rather than guess its place.
	public static List<BigInteger> Queue(IEnumerable<JsonNode?> pulls, ISet<BigInteger> released, Func<string, bool> inCutoff, bool hasCutoff, string repository, BigInteger? trigger = null,
			JsonNode? triggerPull = null, IReadOnlyDictionary<string, int>? mainOrder = null)
	{
		mainOrder ??= new Dictionary<string, int>();
		// A dict keyed by number: a later PR of the same number takes the first one's place.
		List<BigInteger> numbers = [];
		Dictionary<BigInteger, JsonNode?> byNumber = [];
		void Put(BigInteger number, JsonNode? pr)
		{
			if (!byNumber.ContainsKey(number))
				numbers.Add(number);
			byNumber[number] = pr;
		}
		foreach (var pr in pulls)
			Put(Number(pr), pr);
		if (trigger is { } triggered && !byNumber.ContainsKey(triggered) && triggerPull is not null)
			Put(triggered, triggerPull);
		// A first release: don't sweep up history, just release what triggered the run.
		if (!hasCutoff)
			numbers = trigger is { } only && byNumber.ContainsKey(only) ? [only] : [];
		var pending = numbers.Select(number => byNumber[number]).Where(pr => Owed(pr, released, inCutoff, repository)).ToList();
		var missing = pending.Where(pr => ReleasePost.Text(ReleasePost.Get(pr, "merge_commit_sha")) is not { } sha || !mainOrder.ContainsKey(sha)).ToList();
		if (missing.Count > 0)
		{
			var named = string.Join(", ", missing.Select(pr => $"#{Number(pr)}"));
			throw new UnknownMergeOrder($"merge commits of {named} aren't on the fetched main; retry the run");
		}
		return [.. pending.OrderBy(pr => mainOrder[ReleasePost.Text(ReleasePost.Get(pr, "merge_commit_sha"))!]).Select(Number)];
	}

	// Python's repr() of a list of ints, which json.dumps() writes the same: [3, 2, 4].
	public static string ListText(IEnumerable<BigInteger> numbers) => $"[{string.Join(", ", numbers.Select(n => n.ToString(CultureInfo.InvariantCulture)))}]";

	// The PR merged into main whose merge commit is sha, read up to ShaReads times, ShaWait apart, since GitHub can link the two a little
	// after the push. Null when there's none (a direct push), more than one, or the read keeps failing: each is said on stderr as a workflow
	// command, and the run goes on as a plain sweep of what's owed. The sweep still releases a PR whose own pending run another replaced.
	public static BigInteger? TriggerOf(IQueueGitHub github, string sha, TextWriter stderr, Action<TimeSpan> wait)
	{
		Exception? failed = null;
		for (var read = 1; read <= ShaReads; read++)
		{
			if (read > 1)
				wait(ShaWait);
			List<JsonNode?> linked;
			try
			{
				linked = github.CommitPulls(sha);
				failed = null;
			}
			catch (Exception error) when (error is CalledProcessError or System.Text.Json.JsonException)
			{
				failed = error;
				continue;
			}
			var merged = linked.Where(pr => ReleasePost.Text(ReleasePost.Get(pr, "merged_at")) is { Length: > 0 }
					&& ReleasePost.Text(ReleasePost.Get(ReleasePost.Get(pr, "base"), "ref")) == "main"
					&& ReleasePost.Text(ReleasePost.Get(pr, "merge_commit_sha")) == sha).Select(Number).Order().ToList();
			if (merged.Count == 1)
			{
				stderr.Write($"Merge commit {sha} is PR #{merged[0]}.\n");
				return merged[0];
			}
			if (merged.Count > 1)
			{
				var named = string.Join(", ", merged.SkipLast(1).Select(n => $"#{n}")) + $" and #{merged[^1]}";
				stderr.Write($"::notice::PRs {named} have merge commit {sha}, so none is taken as this run's trigger; releasing what's owed.\n");
				return null;
			}
		}
		if (failed is not null)
			stderr.Write($"::warning::Couldn't read the PRs of merge commit {sha}: {OneLine(failed.Message)} Releasing what's owed, with no trigger.\n");
		else
			stderr.Write($"::notice::No PR merged into main has merge commit {sha} (a direct push, or one GitHub hasn't linked yet); releasing what's owed.\n");
		return null;
	}

	// A workflow command is one line.
	static string OneLine(string text) => string.Join(" ", Py.SplitLines(text).Select(Py.Strip).Where(line => line.Length > 0));

	// A full commit sha, as GITHUB_SHA gives it: 40 lowercase hex digits and nothing else.
	public static bool IsSha(string text) => text.Length == 40 && text.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

	// release_queue.cs's entry point: the queue as JSON on stdout, and what it read on stderr. gh, contains and mainOrder stand in for the gh
	// CLI, git merge-base and main's fetched history in a test, and wait for the pause between --sha's reads.
	public static int Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr, Func<string, IQueueGitHub>? gh = null, Func<string, string, bool>? contains = null,
			IReadOnlyDictionary<string, int>? mainOrder = null, Action<TimeSpan>? wait = null)
	{
		var parser = new Arguments("release_queue.cs", Usage, "Print, as a JSON list, the merged PRs the release workflow still has to release.")
				.Required("--repo", "owner/name")
				.IntOption("--pr", "the PR that triggered this run")
				.Option("--sha", "the commit pushed to main that triggered this run; its PR is found from it");
		if (parser.Parse(args, stdout, stderr) is int exit)
			return exit;
		if (parser.Has("--sha") && parser.Has("--pr"))
			return parser.Error("argument --sha: not allowed with argument --pr", stderr);
		if (parser.Has("--sha") && !IsSha(parser.Value("--sha", "")))
			return parser.Error($"argument --sha: not a 40-character lowercase hex commit sha: {Py.Repr(parser.Value("--sha", ""))}", stderr);
		contains ??= TagContains;
		BigInteger? trigger = parser.Has("--pr") ? parser.IntValue("--pr", 0) : null;

		var github = (gh ?? (repository => new QueueGitHub(repository)))(parser.Value("--repo", ""));
		if (parser.Has("--sha"))
			trigger = TriggerOf(github, parser.Value("--sha", ""), stderr, wait ?? Thread.Sleep);
		var releases = github.Releases();
		HashSet<BigInteger> released = [.. releases.Select(ReleasePost.SourcePrOf).OfType<BigInteger>()];
		var (cutoffTag, cutoffPr) = CutoffRelease(releases);

		var pulls = cutoffTag is not null ? github.MergedPulls(ReleasePost.Text(ReleasePost.Get(github.Pull((long)cutoffPr!.Value), "merged_at"))) : [];
		JsonNode? triggerPull = null;
		if (trigger is { } number && pulls.All(pr => Number(pr) != number))
		{
			var fetched = github.Pull((long)number);
			// A manual run can name any PR; only one merged into main can be owed a release.
			if (ReleasePost.Text(ReleasePost.Get(ReleasePost.Get(fetched, "base"), "ref")) == "main")
				triggerPull = fetched;
		}

		var result = Queue(pulls, released, sha => cutoffTag is not null && sha.Length > 0 && contains(cutoffTag, sha), cutoffTag is not null, parser.Value("--repo", ""), trigger, triggerPull,
				// Fetched only now, after the PRs are listed, so each listed merge is on it.
				mainOrder ?? MainHistoryOrder());
		// stdout carries only the JSON the workflow reads; the explanation goes to stderr.
		var cutoff = cutoffTag is not null ? $"{cutoffTag} (PR #{cutoffPr})" : "none";
		stderr.Write($"Newest published Release: {cutoff}. Queue: {(result.Count > 0 ? ListText(result) : "empty")}.\n");
		stdout.Write(ListText(result) + "\n");
		return 0;
	}
}
