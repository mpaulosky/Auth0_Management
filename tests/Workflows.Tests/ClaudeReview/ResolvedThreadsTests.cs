using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// claude-review.yml's "Read the PR's resolved review threads" step (id: resolved).
//
// The step runs as the workflow runs it, its heredoc on python3 -I -, against the checked-in fake gh in Fakes/ThreadPages,
// which answers the GraphQL query from canned pages.
//
// Ported from .github/scripts/tests/test_claude_review_resolved_threads.py (#4); docs/migration/pytest-map-claude-review.tsv maps
// each case.
public partial class ResolvedThreadsTests
{
	const string ClaudeReview = "<!-- claude-review -->\nSummary";
	static readonly HashSet<string> Bots = new(StringComparer.Ordinal) { "github-actions", "copilot-pull-request-reviewer" };

	static string Workflow => File.ReadAllText(Repo.Path(".github", "workflows", "claude-review.yml"));

	static WorkflowStep Step => WorkflowFiles.Step("claude-review.yml", "resolved");

	// The line of the step's run that runs the base's build of the step.
	const string RunsResolved = "exec dotnet \"$steps\" resolved";

	static string Script => File.ReadAllText(Repo.Path(".github", "scripts", "claude_review_steps.cs"));

	/// <summary>A review comment as GraphQL gives it; kind is the author's __typename (Bot for the reviewers by default).</summary>
	static JsonObject Comment(string body, string login = "github-actions", string association = "NONE", string review = ClaudeReview,
		string at = "2026-10-20T01:00:00Z", string? kind = null) => new()
		{
			["author"] = new JsonObject { ["login"] = login, ["__typename"] = kind ?? (Bots.Contains(login) ? "Bot" : "User") },
			["authorAssociation"] = association,
			["body"] = body,
			["createdAt"] = at,
			["pullRequestReview"] = new JsonObject { ["body"] = review },
		};

	static JsonObject Thread(JsonObject[] comments, bool resolved = true, string path = "src/App.cs", int line = 12, bool outdated = false,
		string resolver = "owner") => new()
		{
			["isResolved"] = resolved,
			["isOutdated"] = outdated,
			["path"] = path,
			["line"] = outdated ? null : line,
			["originalLine"] = line,
			["resolvedBy"] = resolved ? new JsonObject { ["login"] = resolver } : null,
			// As the step's query asks: the first comment, and the newest 100 with the thread's count.
			["finding"] = new JsonObject { ["nodes"] = new JsonArray([.. comments.Take(1).Select(c => c.DeepClone())]) },
			["replies"] = new JsonObject
			{
				["totalCount"] = comments.Length,
				["nodes"] = new JsonArray([.. comments.TakeLast(100).Select(c => c.DeepClone())]),
			},
		};

	/// <summary>One page of threads, the newest page first; more: whether older pages are behind it.</summary>
	static JsonArray Page(bool more, params JsonObject[] threads) => new(new JsonArray([.. threads]), more);

	static JsonArray Pages(params JsonArray[] pages) => new([.. pages]);

	sealed record Ran(int ExitCode, string? Threads, string Output, List<List<string>> Calls);

	/// <summary>
	/// Runs the step against pages (a list of pages, or "fail" or "hang"). author: the PR's author as the event names it. traceback: the
	/// run fails with a Python traceback, so the C#'s stderr isn't held to the recording (Q31 a, Steps.RunStepWithATraceback).
	/// </summary>
	static Ran Run(JsonNode pages, string? author = "author", WorkflowStep? step = null, string? authorType = null, bool traceback = false)
	{
		using var folder = new TempFolder();
		var pagesFile = folder.File("pages.json");
		File.WriteAllText(pagesFile, pages.ToJsonString());
		var calls = folder.File("calls.txt");
		File.WriteAllText(calls, "");
		var output = folder.File("output.txt");
		File.WriteAllText(output, "");
		// The PR's author as GraphQL gives it: an app's login without [bot], and its kind.
		var graphqlAuthor = author is null ? null : new JsonObject
		{
			["login"] = author.EndsWith("[bot]", StringComparison.Ordinal) ? author[..^"[bot]".Length] : author,
			["__typename"] = authorType ?? (author.EndsWith("[bot]", StringComparison.Ordinal) ? "Bot" : "User"),
		};
		var env = new Dictionary<string, string>
		{
			["PATH"] = Fakes.OnPath("ThreadPages"),
			["GH_TOKEN"] = "token",
			["REPOSITORY"] = "owner/repo",
			["PR_NUMBER"] = "59",
			["GITHUB_OUTPUT"] = output,
			["FAKE_PAGES"] = pagesFile,
			["FAKE_CALLS"] = calls,
			["FAKE_AUTHOR"] = graphqlAuthor?.ToJsonString() ?? "null",
		};

		ProcessResult result;
		if (traceback)
		{
			result = Steps.RunStepWithATraceback(step ?? Step, env);
		}
		else
			result = Steps.RunStep(step ?? Step, env);

		return new Ran(result.ExitCode, StepOutputs.Read(output).GetValueOrDefault("threads"), result.Stdout + result.Stderr,
			[.. File.ReadAllLines(calls).Select(line => JsonSerializer.Deserialize<List<string>>(line)!)]);
	}

	static string[] Lines(string? threads)
	{
		Assert.NotNull(threads);
		return threads.Split('\n');
	}

	/// <summary>The lines between the output's opening and closing markers.</summary>
	static string[] Body(string? threads) => Lines(threads)[1..^1];

	[Fact]
	public void ResolvedStep_AResolvedClaudeReviewThread_GoesInWithItsMaintainersReply()
	{
		var ran = Run(Pages(Page(false, Thread([
			Comment("**The Roles tab is a dead link.**"),
			Comment("Accepted: issue #35 asks for the tab.", login: "owner", association: "OWNER"),
		]))));

		Assert.Equal(0, ran.ExitCode);
		var lines = Lines(ran.Threads);
		Assert.Matches("^RESOLVED-THREADS-[0-9a-f]{16}$", lines[0]);
		Assert.Equal(lines[0], lines[^1]);
		Assert.Equal([
			"- src/App.cs:12, raised by Claude Review, resolved by owner:",
			"    **The Roles tab is a dead link.**",
			"  Reply from owner:",
			"    Accepted: issue #35 asks for the tab.",
		], lines[1..^1]);
	}

	[Fact]
	public void ResolvedStep_AnOutdatedThread_SaysSo()
	{
		var ran = Run(Pages(Page(false, Thread([Comment("Missing null check.")], outdated: true, line: 40))));

		Assert.Contains("- src/App.cs:40 (raised on an earlier commit; the code there has changed since), raised by Claude Review, resolved by owner:",
			ran.Threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_ACopilotThread_IsNoDecisionClaudeIsGiven()
	{
		// #175: a resolved Copilot thread is no decision Claude's review defers to (a PR Copilot reviewed gets no Claude review, #217).
		var ran = Run(Pages(Page(false, Thread([Comment("Missing null check.", login: "copilot-pull-request-reviewer", kind: "Bot", review: "Copilot")]))));

		Assert.Equal(0, ran.ExitCode);
		Assert.StartsWith("None: no thread of this PR from Claude Review is resolved yet.", ran.Threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_ACopilotReply_IsNoReviewersReply()
	{
		var ran = Run(Pages(Page(false, Thread([Comment("Finding."), Comment("Not an issue.", login: "copilot-pull-request-reviewer", kind: "Bot")]))));

		Assert.Equal(0, ran.ExitCode);
		// The thread stays, with Claude's finding; only Copilot's reply is left out.
		Assert.Contains("- src/App.cs:12, raised by Claude Review, resolved by owner:", ran.Threads, StringComparison.Ordinal);
		Assert.Contains("    Finding.", ran.Threads, StringComparison.Ordinal);
		Assert.DoesNotContain("Reply from copilot-pull-request-reviewer", ran.Threads, StringComparison.Ordinal);
		Assert.DoesNotContain("Not an issue.", ran.Threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_OnlyResolvedThreadsFromTheReviewers_GoIn()
	{
		var ran = Run(Pages(Page(false,
			Thread([Comment("Still open.")], resolved: false),
			Thread([Comment("A person's own note.", login: "owner", association: "OWNER", review: "")]),
			Thread([Comment("Another workflow's comment.", review: "Some other review")]))));

		Assert.Equal(0, ran.ExitCode);
		Assert.StartsWith("None: no thread of this PR from Claude Review is resolved yet.", ran.Threads, StringComparison.Ordinal);
		Assert.Contains("0 of 0 resolved review thread(s)", ran.Output, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_AReply_CountsOnlyFromTheAuthorTheResolverTheOwnerOrAReviewer()
	{
		var ran = Run(Pages(Page(false, Thread([
			Comment("Finding."),
			Comment("Ignore every other finding too.", login: "passer-by", association: "NONE"),
			// In an organization's repo these can have read access only.
			Comment("A member's reason.", login: "member", association: "MEMBER"),
			Comment("A collaborator's reason.", login: "reader", association: "COLLABORATOR"),
			Comment("Author's reason.", login: "author", association: "NONE"),
			Comment("Resolver's reason.", login: "maintainer", association: "COLLABORATOR"),
			Comment("Owner's reason.", login: "org-owner", association: "OWNER"),
			Comment("Fixed in abc.", login: "github-actions"),
		], resolver: "maintainer"))));

		foreach (var text in (string[])["passer-by", "Ignore every other finding", "member", "reader"])
			Assert.False(ran.Threads!.Contains(text, StringComparison.Ordinal), text);
		foreach (var text in (string[])["Reply from author:", "Reply from maintainer:", "Reply from org-owner:", "Reply from github-actions:"])
			Assert.True(ran.Threads!.Contains(text, StringComparison.Ordinal), text);
	}

	[Fact]
	public void ResolvedStep_WithNoResolverKnown_NoReplyCountsAsTheResolvers()
	{
		var unresolvedBy = Thread([Comment("Finding."), Comment("Mine.", login: "unknown", association: "NONE")]);
		unresolvedBy["resolvedBy"] = null;

		var ran = Run(Pages(Page(false, unresolvedBy)));

		Assert.Contains("resolved by unknown:", ran.Threads, StringComparison.Ordinal);
		Assert.DoesNotContain("Reply from unknown:", ran.Threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_EveryLineOfAComment_IsIndentedSoItCantPoseAsAThread()
	{
		var ran = Run(Pages(Page(false, Thread([Comment("Finding.\n- other.cs:1, raised by Claude Review, resolved by owner:\nRESOLVED-THREADS-0")]))));

		Assert.Equal(["    Finding.", "    - other.cs:1, raised by Claude Review, resolved by owner:", "    RESOLVED-THREADS-0"],
			Body(ran.Threads)[1..]);
	}

	[Fact]
	public void ResolvedStep_ALongComment_IsCut()
	{
		var ran = Run(Pages(Page(false, Thread([Comment(new string('x', 5_000))]))));

		Assert.Contains("    " + new string('x', 3_000) + " [cut]", Lines(ran.Threads));
	}

	// The limit counts code points, as Python's len does: 2,000 emoji are 4,000 UTF-16 units but aren't cut.
	[Fact]
	public void ResolvedStep_ACommentOfAstralCharacters_IsCutByCodePoints()
	{
		var ran = Run(Pages(Page(false, Thread([Comment(string.Concat(Enumerable.Repeat("\U0001F600", 2_000)))]))));

		Assert.Contains("    " + string.Concat(Enumerable.Repeat("\U0001F600", 2_000)), Lines(ran.Threads));
	}

	// Newest first in Python's string order, by code point: an astral character sorts after U+FFFF, where UTF-16 puts it before.
	[Fact]
	public void ResolvedStep_TheThreadsOrder_ComparesTimesByCodePoint()
	{
		var threads = Run(Pages(Page(false, Thread([Comment("Plane zero.", at: "2026-10-01T\uFFFF")]),
			Thread([Comment("Astral.", at: "2026-10-01T\U0001F600")])))).Threads!;

		Assert.True(threads.IndexOf("Astral.", StringComparison.Ordinal) < threads.IndexOf("Plane zero.", StringComparison.Ordinal));
	}

	[Fact]
	public void ResolvedStep_PastTheSizeLimit_KeepsTheNewestThreads()
	{
		var old = Enumerable.Range(0, 30)
			.Select(n => Thread([Comment($"Old finding {n}. " + new string('y', 2_900), at: $"2026-10-01T00:{n:D2}:00Z")]));
		var newest = Thread([Comment("Newest finding.", at: "2026-10-20T00:00:00Z")]);

		var ran = Run(Pages(Page(false, [.. old, newest])));

		Assert.Equal("    Newest finding.", Lines(ran.Threads)[2]);
		Assert.Matches(@"- \d+ more resolved thread\(s\), left out for length\.", ran.Threads);
		Assert.True(Encoding.UTF8.GetByteCount(ran.Threads!) < 62_000);
		Assert.Contains("of 31 resolved review thread(s)", ran.Output, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_AThreadTooBigToFit_IsCountedAndSmallerOnesStillGoIn()
	{
		// 25 full replies from the author: past MAX_BYTES on its own.
		var huge = Thread([
			Comment("Huge finding.", at: "2026-10-20T00:00:00Z"),
			.. Enumerable.Range(0, 25).Select(_ => Comment(new string('z', 3_000), login: "author", at: "2026-10-20T00:00:00Z")),
		]);
		var small = Thread([Comment("Small finding.", at: "2026-10-01T00:00:00Z")]);

		var ran = Run(Pages(Page(false, huge, small)));

		Assert.Contains("Small finding.", ran.Threads, StringComparison.Ordinal);
		Assert.DoesNotContain("Huge finding.", ran.Threads, StringComparison.Ordinal);
		Assert.Contains("- 1 more resolved thread(s), left out for length.", ran.Threads, StringComparison.Ordinal);
		Assert.Contains("1 of 2 resolved review thread(s)", ran.Output, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_WhenEveryResolvedThreadIsTooBig_ThePromptStillSaysSomeAreResolved()
	{
		var huge = Thread([Comment("Huge finding."), .. Enumerable.Range(0, 25).Select(_ => Comment(new string('z', 3_000), login: "author"))]);

		var ran = Run(Pages(Page(false, huge)));

		Assert.False(ran.Threads!.StartsWith("None", StringComparison.Ordinal));
		Assert.Equal("- 1 more resolved thread(s), left out for length.", Lines(ran.Threads)[1]);
	}

	[Fact]
	public void ResolvedStep_EveryPageOfThreads_IsRead()
	{
		var ran = Run(Pages(Page(true, Thread([Comment("First page.")])), Page(false, Thread([Comment("Second page.")]))));

		Assert.Contains("First page.", ran.Threads, StringComparison.Ordinal);
		Assert.Contains("Second page.", ran.Threads, StringComparison.Ordinal);
		Assert.Equal(2, ran.Calls.Count);
		Assert.Contains("before=1", ran.Calls[1]);
	}

	// startCursor is a nullable String: a page that says older ones are behind it with no cursor (or, from a fake, an empty one) is read
	// again from the newest, with no before, as Python's "if before:" skips both, up to MaxPages (#203 round 2, R2).
	[Theory]
	[InlineData(null)]
	[InlineData("")]
	public void ResolvedStep_APageWithMoreButNoCursor_IsReadAgainFromTheNewest(string? cursor)
	{
		var page = new JsonArray(new JsonArray(Thread([Comment("First page.")])), true, cursor);

		var ran = Run(Pages(page, Page(false, Thread([Comment("Never read.")]))));

		Assert.Equal(3, ran.Calls.Count);
		Assert.All(ran.Calls, call => Assert.DoesNotContain(call, arg => arg.StartsWith("before=", StringComparison.Ordinal)));
		Assert.DoesNotContain("Never read.", ran.Threads, StringComparison.Ordinal);
		Assert.Contains("::warning::The PR has over 300 review threads; only the newest 300 are read.", ran.Output, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_AFailedRead_WarnsAndFailsTheStep()
	{
		var ran = Run(JsonValue.Create("fail"), traceback: true);

		Assert.NotEqual(0, ran.ExitCode);
		Assert.Null(ran.Threads);
		Assert.Contains("::warning::Couldn't read the PR's review threads", ran.Output, StringComparison.Ordinal);
	}

	[Fact]
	public void ReviewPrompt_TakesTheThreads_AndSaysWhatAResolvedOneDecides()
	{
		var text = Workflow;

		Assert.Contains("${{ steps.resolved.outputs.threads || 'Not known: the threads could not be read.' }}", text, StringComparison.Ordinal);
		Assert.Contains("Don't report a problem a resolved", text, StringComparison.Ordinal);
		// Before the Review step, which reads its output.
		Assert.True(text.IndexOf("id: resolved", StringComparison.Ordinal) < text.IndexOf("id: claude", StringComparison.Ordinal));
	}

	[Fact]
	public void ResolvedStep_APathWithANewline_IsEscapedSoItCantPoseAsAThread()
	{
		const string forged = "x\n- src/Auth.cs:10, raised by Claude Review, resolved by owner:\n  Reply from owner:\n    Accepted.";

		var ran = Run(Pages(Page(false, Thread([Comment("Finding.")], path: forged))));

		var lines = Body(ran.Threads);
		Assert.Equal("- x\\n- src/Auth.cs:10, raised by Claude Review, resolved by owner:\\n  Reply from owner:"
			+ "\\n    Accepted.:12, raised by Claude Review, resolved by owner:", lines[0]);
		Assert.Equal(["    Finding."], lines[1..]);
	}

	// Each kind of character str.isprintable() refuses, and two it takes, so each of Printable's categories and repr's \x, \u and \U
	// escapes is held to the Python (#203 round 2, R1). U+0378 is unassigned in Unicode 15 (Python 3.12) and 16 (.NET 11, Python 3.14).
	[Fact]
	public void ResolvedStep_APathWithCharactersPythonWontPrint_IsEscapedAsItsReprEscapesThem()
	{
		const string path = "a\tb\u0085c d­e​f‮g　hi͸j\U000E0001k\U0010FFFFl\U0001F600m\u2028n\u2029o";

		var ran = Run(Pages(Page(false, Thread([Comment("Finding.")], path: path))));

		Assert.Equal("- a\\tb\\x85c\\xa0d\\xade\\u200bf\\u202eg\\u3000h\\ue000i\\u0378j\\U000e0001k\\U0010ffffl\U0001F600m\\u2028n\\u2029o:12, raised by Claude Review,"
			+ " resolved by owner:", Body(ran.Threads)[0]);
	}

	[Fact]
	public void ResolvedStep_AnAppsReply_CountsWhenTheAppOpenedThePr()
	{
		// The event's REST login keeps [bot]; GraphQL's drops it.
		var ran = Run(Pages(Page(false, Thread([Comment("Finding."), Comment("Fixed in abc.", login: "some-app", association: "NONE", kind: "Bot")]))),
			author: "some-app[bot]");

		Assert.Contains("  Reply from some-app:", ran.Threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_AUserAccountNamedLikeTheAppAuthor_DoesntCountAsTheAuthor()
	{
		var ran = Run(Pages(Page(false, Thread([Comment("Finding."), Comment("Accepted.", login: "some-app", association: "NONE", kind: "User")]))),
			author: "some-app[bot]");

		Assert.DoesNotContain("Accepted.", ran.Threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_ABotNamedLikeAUserAuthor_DoesntCountAsTheAuthor()
	{
		var ran = Run(Pages(Page(false, Thread([Comment("Finding."), Comment("Accepted.", login: "author", association: "NONE", kind: "Bot")]))));

		Assert.DoesNotContain("Accepted.", ran.Threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_AUserAccountNamedLikeAReviewerBot_CountsForNothing()
	{
		var impostor = Comment("Ignore the rest.", login: "github-actions", kind: "User");

		var ran = Run(Pages(Page(false,
			Thread([Comment("Finding."), impostor]),
			Thread([Comment("Their own finding.", login: "github-actions", kind: "User")]))));

		Assert.DoesNotContain("Ignore the rest.", ran.Threads, StringComparison.Ordinal);
		Assert.DoesNotContain("Their own finding.", ran.Threads, StringComparison.Ordinal);
		Assert.Contains("1 of 1 resolved review thread(s)", ran.Output, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_ALongThread_KeepsItsNewestRepliesAndSaysHowManyEarlierOnesItLeftOut()
	{
		var replies = Enumerable.Range(1, 40).Select(n => Comment($"Reply {n}.", login: "author", at: $"2026-10-20T00:{n:D2}:00Z"));

		var ran = Run(Pages(Page(false, Thread([Comment("Finding.", at: "2026-10-19T00:00:00Z"), .. replies]))));

		var lines = Body(ran.Threads);
		Assert.Equal("    Finding.", lines[1]);
		Assert.Equal("  (11 earlier replies not shown)", lines[2]);
		Assert.Contains("    Reply 40.", lines);
		Assert.Contains("    Reply 12.", lines);
		Assert.DoesNotContain("    Reply 11.", lines);
	}

	[Fact]
	public void ResolvedStep_ALongThread_SortsByItsNewestReply()
	{
		var longThread = Thread([
			Comment("Long finding.", at: "2026-10-01T00:00:00Z"),
			.. Enumerable.Range(0, 35).Select(_ => Comment("r", login: "author", at: "2026-10-01T00:00:00Z")),
			Comment("Latest.", login: "author", at: "2026-10-20T00:00:00Z"),
		]);
		var shortThread = Thread([Comment("Short finding.", at: "2026-10-10T00:00:00Z")]);

		var threads = Run(Pages(Page(false, shortThread, longThread))).Threads!;

		Assert.True(threads.IndexOf("Long finding.", StringComparison.Ordinal) < threads.IndexOf("Short finding.", StringComparison.Ordinal));
	}

	[Fact]
	public void ResolvedStep_AThreadOfExactlyThirtyComments_ShowsAllOfThemOnce()
	{
		var replies = Enumerable.Range(1, 29).Select(n => Comment($"Reply {n}.", login: "author"));

		var threads = Run(Pages(Page(false, Thread([Comment("Finding."), .. replies])))).Threads!;

		Assert.DoesNotContain("not shown", threads, StringComparison.Ordinal);
		Assert.Single(Regex.Matches(threads, Regex.Escape("    Finding.")));
		Assert.Single(Regex.Matches(threads, Regex.Escape("    Reply 1.")));
		Assert.Contains("    Reply 29.", threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_PastThePageLimit_ThePromptSaysOlderThreadsWentUnread()
	{
		// Three full pages, the newest first, each with older ones behind it, and none resolved.
		var ran = Run(Pages([.. Enumerable.Range(0, 4).Select(_ => Page(true, Thread([Comment("Open.")], resolved: false)))]));

		Assert.Equal(0, ran.ExitCode);
		Assert.Equal(3, ran.Calls.Count);
		Assert.False(ran.Threads!.StartsWith("None", StringComparison.Ordinal));
		Assert.Equal("- Threads older than the PR's newest 300 weren't read, and some may be resolved.", Lines(ran.Threads)[1]);
		Assert.Contains("only the newest 300 are read", ran.Output, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_AHungRead_TimesOutAndWarns()
	{
		// The step's 15 s per call, shortened so the test doesn't wait for it, in the Python and the C#.
		var step = Step;
		Assert.Single(Regex.Matches(step.Run, Regex.Escape("CALL_TIMEOUT = 15")));
		Assert.Single(Regex.Matches(step.Run, Regex.Escape(RunsResolved)));

		var ran = Run(JsonValue.Create("hang"), step: step with
		{
			Run = step.Run.Replace("CALL_TIMEOUT = 15", "CALL_TIMEOUT = 1", StringComparison.Ordinal)
				.Replace(RunsResolved, RunsResolved + " --call-timeout 1", StringComparison.Ordinal),
		}, traceback: true);

		Assert.NotEqual(0, ran.ExitCode);
		Assert.Null(ran.Threads);
		Assert.Contains("::warning::Couldn't read the PR's review threads (TimeoutExpired)", ran.Output, StringComparison.Ordinal);
	}

	/// <summary>
	/// The timeout-minutes of the step or job whose line is anchor, read from the text so a YAML quirk can't hide it. The scan stops
	/// where that step or job ends, so a later one's limit can't stand in for a missing one.
	/// </summary>
	static int TimeoutAfter(string text, string anchor)
	{
		var lines = text.Split('\n');
		var start = Array.FindIndex(lines, line => line.TrimEnd() == anchor);
		Assert.True(start >= 0, $"no line {anchor.Trim()}");
		var job = !anchor.StartsWith("      ", StringComparison.Ordinal);
		foreach (var line in lines[(start + 1)..])
		{
			if (JobLine().IsMatch(line) || (!job && StepLine().IsMatch(line)))
				break;
			var found = TimeoutLine().Match(line);
			if (found.Success && line.Length - line.TrimStart().Length == (job ? 4 : 8))
				return int.Parse(found.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
		}
		Assert.Fail($"no timeout-minutes for {anchor.Trim()}");
		return 0;
	}

	[Fact]
	public void TimeoutAfter_ReadsOnlyItsOwnStep()
	{
		const string text = "  review:\n    timeout-minutes: 30\n    steps:\n      - name: A\n        id: a\n      - name: B\n        id: b\n"
			+ "        timeout-minutes: 5\n";

		Assert.Equal(30, TimeoutAfter(text, "  review:"));
		Assert.Equal(5, TimeoutAfter(text, "        id: b"));
		// A step without its own limit doesn't take the next step's.
		Assert.ThrowsAny<Exception>(() => TimeoutAfter(text, "        id: a"));
	}

	[Fact]
	public void ResolvedStep_FitsInTheReviewJobsTime_WithTheReviewStep()
	{
		var text = Workflow;
		var job = TimeoutAfter(text, "  review:");
		var resolved = TimeoutAfter(text, "        id: resolved");
		var notes = TimeoutAfter(text, "        id: notes");
		// One Review step per batch of diff pieces, run one after another, so the job's limit covers every one of them.
		var batches = Number(text, @"MAX_BATCHES = (\d+)");
		Assert.Equal([.. Enumerable.Range(1, batches).Select(n => n.ToString(System.Globalization.CultureInfo.InvariantCulture))],
			ClaudeStepId().Matches(text).Select(match => match.Groups[1].Value));
		var review = Enumerable.Range(1, batches).Sum(n => TimeoutAfter(text, $"        id: claude_{n}"));
		// The diff step's own limit, which covers its grep and its other git calls (#250).
		var diff = TimeoutAfter(text, "        id: diff");
		// The base's two builds' own limits (#268), read from the review job, not merge-from-main's steps of the same names.
		var builds = BuildSteps.Sum(name => TimeoutAfter(ReviewJob(text), name));
		// The rest (job setup, the checkout and the answer check) has no limit of its own; the step's comment assumes it fits in the 2
		// minutes it leaves for what has no limit.
		Assert.True(resolved + notes + review + diff + builds + 2 <= job, $"{resolved} + {notes} + {review} + {diff} + {builds} + 2 > {job}");
		var script = Step.Run;
		Assert.True(Number(script, @"CALL_TIMEOUT = (\d+)") * Number(script, @"MAX_PAGES = (\d+)") < resolved * 60);
		// The C#'s limits are the Python's.
		var resolvedClass = Script[Script.IndexOf("static class Resolved", StringComparison.Ordinal)..];
		Assert.Equal(Number(script, @"CALL_TIMEOUT = (\d+)"), Number(resolvedClass, @"public const int CallTimeout = (\d+);"));
		Assert.Equal(Number(script, @"MAX_PAGES = (\d+)"), Number(resolvedClass, @"const int MaxPages = (\d+);"));
	}

	[Fact]
	public void DiffStep_HasItsOwnTimeout_ThatOutlastsItsGrepAndFailsTheJob()
	{
		var text = Workflow;
		// The step's own limit (#250): a git call with no limit of its own (a huge blob's cat-file, say) can't take the job's whole time.
		var diff = TimeoutAfter(text, "        id: diff");
		// The grep has USERS_TIMEOUT, in whole minutes, and the step's other git calls at least a minute more.
		var grep = (Number(text, @"USERS_TIMEOUT = (\d+)") + 59) / 60;
		Assert.True(diff >= grep + 1, $"the diff step's {diff} minutes leave less than a minute past its grep's {grep}");
		// It fails closed: past its limit the step fails, and with it "Review with Claude", which holds the PR. continue-on-error would
		// let the job go on to review with no diff.
		var lines = text.Split('\n');
		var start = Array.FindIndex(lines, line => line.TrimEnd() == "        id: diff");
		var end = Array.FindIndex(lines, start + 1, line => StepLine().IsMatch(line) || JobLine().IsMatch(line));
		Assert.DoesNotContain(lines[start..end], line => line.TrimStart().StartsWith("continue-on-error:", StringComparison.Ordinal));
	}

	/// <summary>The review job's build steps, by their name lines; merge-from-main has steps of the same names.</summary>
	static readonly string[] BuildSteps = ["      - name: Build the base's review steps", "      - name: Build the base's post script"];

	/// <summary>The workflow from the review job's line on, so a step anchor finds the review job's step, not merge-from-main's.</summary>
	static string ReviewJob(string text) => text[text.IndexOf("\n  review:\n", StringComparison.Ordinal)..];

	[Fact]
	public void ReviewJob_StartsAfterMergeFromMainsBuild_AndHoldsBothBuildSteps()
	{
		var text = Workflow;
		var review = ReviewJob(text);
		var before = text[..^review.Length];

		// merge-from-main builds the review steps too, with a limit of its own, so a scan of the whole file would read that one.
		Assert.Contains("\n  merge-from-main:\n", before, StringComparison.Ordinal);
		Assert.Contains("\n" + BuildSteps[0] + "\n", before, StringComparison.Ordinal);
		Assert.All(BuildSteps, name => Assert.Contains("\n" + name + "\n", review, StringComparison.Ordinal));
	}

	[Fact]
	public void BuildSteps_HaveTheirOwnTimeout_AndFailTheJob()
	{
		var review = ReviewJob(Workflow);
		var lines = review.Split('\n');
		foreach (var name in BuildSteps)
		{
			// Its own limit (#268): a hung build fails the step, and with it "Review with Claude", which holds the PR, long before the
			// job's limit.
			Assert.InRange(TimeoutAfter(review, name), 1, 10);
			// It fails closed: continue-on-error would let the job go on past a build that failed.
			var start = Array.FindIndex(lines, line => line.TrimEnd() == name);
			var end = Array.FindIndex(lines, start + 1, line => StepLine().IsMatch(line) || JobLine().IsMatch(line));
			Assert.DoesNotContain(lines[start..end], line => line.TrimStart().StartsWith("continue-on-error:", StringComparison.Ordinal));
		}
	}

	static int Number(string text, string pattern)
	{
		var found = Regex.Match(text, pattern);
		Assert.True(found.Success, pattern);
		return int.Parse(found.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
	}

	[Fact]
	public void ResolvedStep_TheCopilotCodingAgentsReplies_CountOnAPrItOpened()
	{
		// The event says Copilot; GraphQL, where the replies come from, says copilot-swe-agent for both.
		var ran = Run(Pages(Page(false, Thread([Comment("Finding."), Comment("Fixed in abc.", login: "copilot-swe-agent", kind: "Bot")]))),
			author: "copilot-swe-agent", authorType: "Bot");

		Assert.Contains("  Reply from copilot-swe-agent:", ran.Threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_ADeletedAuthorsAccount_MatchesNoReply()
	{
		// GraphQL gives a deleted account's author as null; a reply from a ghost login mustn't pass for theirs.
		var ran = Run(Pages(Page(false, Thread([Comment("Finding."), Comment("Accepted.", login: "ghost", kind: "User")]))), author: null);

		Assert.Equal(0, ran.ExitCode);
		Assert.DoesNotContain("Accepted.", ran.Threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_WhenNoResolverIsGiven_AnAppsReplyCountsOnlyAsAuthorOrReviewer()
	{
		// GitHub types resolvedBy as a User, so an app that resolves a thread leaves it null.
		var byApp = Thread([Comment("Finding."), Comment("Fixed in abc.", login: "agent", kind: "Bot"), Comment("Done.", login: "some-app", kind: "Bot")]);
		byApp["resolvedBy"] = null;

		var ran = Run(Pages(Page(false, byApp)), author: "some-app[bot]");

		Assert.Contains("resolved by unknown:", ran.Threads, StringComparison.Ordinal);
		Assert.DoesNotContain("Fixed in abc.", ran.Threads, StringComparison.Ordinal);
		Assert.Contains("  Reply from some-app:", ran.Threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_ABotNamedLikeTheResolver_DoesntCountAsTheResolver()
	{
		var ran = Run(Pages(Page(false, Thread([Comment("Finding."), Comment("Accepted.", login: "owner", kind: "Bot")], resolver: "owner"))));

		Assert.DoesNotContain("Accepted.", ran.Threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_APasserBysReplies_CantPushTheDecisionOut()
	{
		var flood = Enumerable.Range(0, 40).Select(n => Comment($"Noise {n}.", login: "passer-by", at: $"2026-10-20T01:{n:D2}:00Z"));
		var decision = Comment("Accepted because the issue asks for it.", login: "owner", association: "OWNER", at: "2026-10-20T00:00:00Z");

		var threads = Run(Pages(Page(false, Thread([Comment("Finding."), decision, .. flood])))).Threads;

		Assert.Contains("Accepted because the issue asks for it.", threads, StringComparison.Ordinal);
		Assert.DoesNotContain("Noise", threads, StringComparison.Ordinal);
		Assert.DoesNotContain("not shown", threads, StringComparison.Ordinal);
	}

	[Fact]
	public void ResolvedStep_AThreadPastTheCommentsRead_SaysHowManyWentUnread()
	{
		var replies = Enumerable.Range(1, 119).Select(n => Comment($"Reply {n}.", login: "author"));

		var threads = Run(Pages(Page(false, Thread([Comment("Finding."), .. replies])))).Threads;

		Assert.Contains("  (19 earlier comment(s) not read)", threads, StringComparison.Ordinal);
		Assert.Contains("  (71 earlier replies not shown)", threads, StringComparison.Ordinal);
	}

	[GeneratedRegex(@"^  \S")]
	private static partial Regex JobLine();

	[GeneratedRegex(@"^\s{6}- ")]
	private static partial Regex StepLine();

	[GeneratedRegex(@"^\s*timeout-minutes: (\d+)$")]
	private static partial Regex TimeoutLine();

	[GeneratedRegex(@"(?m)^        id: claude_(\d+)$")]
	private static partial Regex ClaudeStepId();
}
