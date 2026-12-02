#:property PublishAot=false
// Claude Review's steps that read what the pull request or Claude wrote, in C#: each was a Python heredoc in claude-review.yml (#7), and
// does what it did, byte for byte (tests/Workflows.Tests/Support/StepRecordings.cs holds each to the Python's recorded runs). Where the
// Python failed with a traceback, the C# fails with the same exit code, stdout and files, and its stderr names the same error.
//
// No #! line, like post_claude_review.cs: a test project compiles this file, and dotnet format misreads a #! line there.
//
// Called by claude-review.yml's review job, which holds the Claude OAuth token, and its merge-from-main job, which holds a token that
// reads the repository's pull requests and runs, so each runs the base's copy of this file, never the PR's: the job's "Build the base's
// review steps" step takes it from the base with git show, into a folder of its own under RUNNER_TEMP with
// the base's global.json, builds it there with that folder as the cwd, so no SDK command reads the PR's tree, and each step runs the dll,
// which reads no global.json and runs no MSBuild:
//
//     ( cd "$RUNNER_TEMP/claude-review-steps" && dotnet build claude_review_steps.cs -o out )
//     dotnet "$RUNNER_TEMP/claude-review-steps/out/claude_review_steps.dll" <step>
//
// So it is one file that includes nothing and uses the base class library only, in a namespace of its own so a test project can compile
// it beside the other scripts. A test project that defines BASELINE_TESTS leaves out the top-level statement below.
//
// The steps:
//
//   check                            "Skip a stale head, or a clean merge of main into a reviewed commit": the merge-from-main job's
//                                    skip and stale outputs, after the step's shell has listed the reviewed commits and the runs.
//   resolved [--call-timeout SECONDS]
//                                    "Read the PR's resolved review threads": Claude Review's resolved threads and their decisions.
//   notes [--call-timeout SECONDS]   "Read the author's accepted findings": the PR description's Review notes section, for the prompt.
//   warn                             "Warn when Claude didn't review": a warning for each batch whose Review step didn't answer.
//   has STEP                         Exits 0 when this build has STEP, 1 when it doesn't. Until #7's last part, each step keeps its Python
//                                    and runs it when the base's build hasn't the step yet, so the PR that ports a step still reviews.
//
// A usage error exits 2. An uncaught exception is a message on stderr and exit 1, as a Python traceback was.
//
// Text is read as Python read it: a string's lines are str.splitlines()'s, a strip is str.strip()'s (str.isspace()), lower() is
// str.lower()'s, and a regex's \d and \b are Python's (any Unicode decimal digit; a word character is any Unicode letter or number, or
// _), counted in code points. JSON is read as Python's json module reads it, an unpaired surrogate escape as that surrogate, but for
// NaN and Infinity, which it takes and this refuses (JSONDecodeError): neither GitHub's API nor Claude Code writes them.
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

#if !BASELINE_TESTS
return Baseline.ReviewSteps.Script.Run((stdout, stderr) =>
		Baseline.ReviewSteps.Steps.Run(args, Environment.GetEnvironmentVariable, stdout, stderr));
#endif

namespace Baseline.ReviewSteps
{
	static class Steps
	{
		const string Usage = "usage: claude_review_steps.dll {check | resolved [--call-timeout SECONDS] | notes [--call-timeout SECONDS] | warn | has STEP}";

		/// <summary>The steps this build has, for has.</summary>
		public static readonly string[] Names = ["check", "resolved", "notes", "warn"];

		public static int Run(string[] args, Func<string, string?> env, TextWriter stdout, TextWriter stderr)
		{
			switch (args)
			{
				case ["check"]:
					return Check.Run(env, stdout);
				case ["resolved"]:
					return Resolved.Run(env, stdout, Resolved.CallTimeout);
				case ["resolved", "--call-timeout", var seconds] when int.TryParse(seconds, NumberStyles.None, CultureInfo.InvariantCulture, out var timeout) && timeout > 0:
					return Resolved.Run(env, stdout, timeout);
				case ["notes"]:
					return Notes.Run(env, stdout, Notes.CallTimeout);
				case ["notes", "--call-timeout", var seconds] when int.TryParse(seconds, NumberStyles.None, CultureInfo.InvariantCulture, out var timeout) && timeout > 0:
					return Notes.Run(env, stdout, timeout);
				case ["warn"]:
					return Warn.Run(env, stdout);
				case ["has", var step]:
					return Names.Contains(step, StringComparer.Ordinal) ? 0 : 1;
				default:
					stderr.Write(Usage + "\n");
					return 2;
			}
		}
	}

	// "Skip a stale head, or a clean merge of main into a reviewed commit" (id: check), after the step's shell has written reviewed.txt
	// (the commits Claude Review reviewed) and current-runs.txt (how the check job went in each run for the PR's newer head) to RUNNER_TEMP.
	// PR Auto-Merge's rule (reviewCovering and isCleanMerge in pr-automerge.yml), which this must match: skip when the head was reviewed,
	// or is a merge whose second parent is on main, whose every file is what a clean merge gives, and whose first parent is covered the
	// same way, up to MergeChainLimit merges down. A git call that fails fails the step (CalledProcessError), but for a stale head, which
	// is then left to the newer head's run.
	static class Check
	{
		const int MergeChainLimit = 5; // PR Auto-Merge's

		public static int Run(Func<string, string?> env, TextWriter stdout)
		{
			var reviewed = Py.Split(Py.ReadText(Path.Combine(Py.Environ(env, "RUNNER_TEMP"), "reviewed.txt"))).ToHashSet(StringComparer.Ordinal);
			var main = "refs/remotes/origin/" + Py.Environ(env, "BASE_REF");
			var head = Py.Environ(env, "HEAD_SHA");
			var current = env("CURRENT_HEAD") is { Length: > 0 } given ? given : head;
			// Only PR Auto-Merge counts a review for a merge from main, and only since it has reviewCovering and the review loop
			// (reviewLoopState, which counts Claude's review of an earlier commit): without both on the base (a main that predates them),
			// the merge needs a review of its own.
			var (shown, baseWorkflow) = Git.Capture(["show", main + ":.github/workflows/pr-automerge.yml"]);
			var honoured = shown == 0 && baseWorkflow.Contains("async function reviewCovering(", StringComparison.Ordinal)
				&& baseWorkflow.Contains("async function reviewLoopState(", StringComparison.Ordinal);
			bool skip;
			if (current != head)
			{
				// The PR has moved on. Unless the new head only merges main into this one, its push's run reviews it. If git can't tell
				// (the new head isn't fetched), leave it to that run as well.
				bool covers;
				string? reviewedUnder;
				try
				{
					covers = honoured && Covering(current, main, commit => commit == head) == head;
					// The newer head may already be covered, by a review of this head or of a commit under its clean merges, counted from
					// the newer head as PR Auto-Merge counts it (within MergeChainLimit).
					reviewedUnder = covers ? Covering(current, main, reviewed.Contains) : null;
				}
				catch (PyError error) when (error.Name == "CalledProcessError")
				{
					covers = false;
					reviewedUnder = null;
				}
				// A run for the newer head whose check job wasn't skipped by its condition.
				var handled = Py.Split(Py.ReadText(Path.Combine(Py.Environ(env, "RUNNER_TEMP"), "current-runs.txt"))).Any(state => state != "skipped");
				if (!covers)
				{
					stdout.Write($"::notice::The PR's head is now {current}, not {head}, so that push's run reviews it instead.\n");
					skip = true;
				}
				else if (handled)
				{
					stdout.Write($"::notice::The PR's head is now {current}, which only merges main into {head}, and a run "
						+ $"for {current} handles its review.\n");
					skip = true;
				}
				else if (reviewedUnder is not null)
				{
					stdout.Write($"::notice::The PR's head is now {current}, which only merges main into {head}; "
						+ $"the review of {reviewedUnder} covers it.\n");
					skip = true;
				}
				else
				{
					stdout.Write($"::notice::The PR's head is now {current}, which only merges main into {head}, so Claude "
						+ $"reviews {head}: that covers {current}, whose own run may be skipped (an app's or a coding agent's push).\n");
					skip = false;
				}
			}
			else
			{
				var commit = honoured ? Covering(head, main, reviewed.Contains) : null;
				skip = commit is not null;
				if (skip)
				{
					stdout.Write(commit == head
						? $"::notice::{head} was reviewed, so Claude doesn't review it again.\n"
						: $"::notice::{head} only merges main into {commit}, which was reviewed, so Claude doesn't review it again.\n");
				}
			}
			Py.Append(Py.Environ(env, "GITHUB_OUTPUT"),
				$"skip={(skip ? "true" : "false")}\nstale={(current != head && !skip ? "true" : "false")}\n");
			return 0;
		}

		/// <summary>
		/// The first commit done accepts, from commit down its chain of clean merges from main (first parent the PR's side, second on
		/// main), or null.
		/// </summary>
		static string? Covering(string commit, string main, Func<string, bool> done)
		{
			for (var step = 0; step <= MergeChainLimit; step++)
			{
				if (done(commit))
					return commit;
				var parents = Py.Split(Git.Run(["rev-list", "--parents", "-n", "1", commit])).Skip(1).ToList();
				if (parents.Count != 2)
					return null;
				var (ours, theirs) = (parents[0], parents[1]);
				if (Git.Status(["merge-base", "--is-ancestor", theirs, main]) != 0)
					return null;
				if (!CleanMerge(commit, ours, theirs))
					return null;
				commit = ours;
			}
			return null;
		}

		/// <summary>
		/// Whether merge holds, for every path, what a clean merge of ours and theirs gives: where only one side changed it since their
		/// one merge base, that side's version. Several merge bases, or a path both sides changed, isn't a clean merge.
		/// </summary>
		static bool CleanMerge(string merge, string ours, string theirs)
		{
			var bases = Py.Split(Git.Run(["merge-base", "--all", ours, theirs]));
			if (bases.Count != 1)
				return false;
			var trees = new[] { bases[0], ours, theirs, merge }.Select(Files).ToArray();
			foreach (var path in trees.SelectMany(tree => tree.Keys).Distinct(StringComparer.Ordinal))
			{
				var (b, o, t, m) = (trees[0].GetValueOrDefault(path), trees[1].GetValueOrDefault(path), trees[2].GetValueOrDefault(path),
					trees[3].GetValueOrDefault(path));
				string? expected;
				if (o == t || t == b)
					expected = o;
				else if (o == b)
					expected = t;
				else
					return false;
				if (m != expected)
					return false;
			}
			return true;
		}

		/// <summary>Path to "mode sha" of every file (and submodule) in commit.</summary>
		static Dictionary<string, string> Files(string commit)
		{
			var entries = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (var item in Git.Run(["ls-tree", "-r", "-z", "--full-tree", commit]).Split('\0'))
			{
				if (item.Length == 0)
					continue;
				var tab = item.IndexOf('\t', StringComparison.Ordinal);
				var meta = Py.Split(item[..tab]);
				entries[item[(tab + 1)..]] = $"{meta[0]} {meta[2]}";
			}
			return entries;
		}
	}

	// "Read the PR's resolved review threads" (id: resolved). Claude Review's resolved threads, newest first within MaxBytes, each with its
	// finding and its newest MaxReplies counted replies (the PR's author's, the resolver's, the owner's or a reviewer bot's), for the prompt,
	// between nonce lines, every line of a comment indented. A failed read warns and fails the step; the review goes on without them.
	//
	// The values are read as Python read them where GitHub's GraphQL schema types them: a nullable field's null, a string, a bool, an
	// integer count or line. A value of a type the schema never gives (a list for a path, a float for a count) fails the step as a
	// TypeError or an AttributeError, where Python may have read some of them otherwise.
	static class Resolved
	{
		const int MaxPages = 3; // of 100 threads
		public const int CallTimeout = 15; // seconds per page, so the pages fit in the step's minute
		const int MaxBytes = 60_000; // about 15,000 tokens
		const int MaxBody = 3_000; // per comment, in code points
		const int MaxReplies = 29; // counted replies per thread, newest first

		// Claude Review's bot; GraphQL logins drop [bot]. PR Auto-Merge's "Tracked in #N" reply, from the same bot on a thread an exhausted
		// loop sent to its follow-up issue, counts too, on purpose: the thread is tracked in that issue, so a later loop's review treats it
		// as decided rather than raising it again.
		const string Reviewer = "github-actions";

		const string Marker = "<!-- claude-review -->";

		// Each thread's first comment, and its newest 100 (room for passers-by without losing a decision), with its count.
		const string Query = "\nquery($owner: String!, $name: String!, $number: Int!, $before: String) {\n"
			+ "  repository(owner: $owner, name: $name) {\n"
			+ "    pullRequest(number: $number) {\n"
			+ "      author { login __typename }\n"
			+ "      reviewThreads(last: 100, before: $before) {\n"
			+ "        pageInfo { hasPreviousPage startCursor }\n"
			+ "        nodes {\n"
			+ "          isResolved isOutdated path line originalLine\n"
			+ "          resolvedBy { login }\n"
			+ "          finding: comments(first: 1) { nodes { ...comment } }\n"
			+ "          replies: comments(last: 100) { totalCount nodes { ...comment } }\n"
			+ "        }\n"
			+ "      }\n"
			+ "    }\n"
			+ "  }\n"
			+ "}\n"
			+ "fragment comment on PullRequestReviewComment {\n"
			+ "  author { login __typename } authorAssociation body createdAt pullRequestReview { body }\n"
			+ "}";

		// The errors the Python caught, warned about and raised again: any other fails the step with no warning.
		static readonly string[] Warned = ["CalledProcessError", "TimeoutExpired", "ValueError", "UnicodeDecodeError", "JSONDecodeError", "KeyError", "TypeError"];

		public static int Run(Func<string, string?> env, TextWriter stdout, int callTimeout)
		{
			// The PR's author as GraphQL names it, read with the threads, so it compares with the replies' logins: the event's REST login
			// differs for an app (some-app[bot]) and for the Copilot coding agent (Copilot, where GraphQL says copilot-swe-agent). A login
			// alone doesn't tell an app from a user account of the same name, so each match checks the account's kind (__typename) too.
			var author = new PyDict();
			var picked = new List<(JsonElement At, string Text)>();
			bool unread;
			try
			{
				List<JsonElement> nodes;
				(nodes, unread) = Threads(env, stdout, TimeSpan.FromSeconds(callTimeout), author);
				foreach (var thread in nodes)
				{
					var (comments, notRead) = CommentsOf(thread);
					var reviewer = comments.Count > 0 ? ReviewerOf(comments[0]) : null;
					if (PyJson.Truthy(PyJson.Item(thread, "isResolved")) && reviewer is not null)
						picked.Add((PyJson.Item(comments[^1], "createdAt"), Render(thread, reviewer, comments, notRead, author)));
				}
			}
			catch (Exception error) when (Py.ErrorName(error) is { } name && Warned.Contains(name))
			{
				stdout.Write($"::warning::Couldn't read the PR's review threads ({name}), so Claude may raise "
					+ "a finding a maintainer already resolved.\n");
				throw;
			}
			// Newest first, by createdAt as Python sorts strings (by code point), equal ones in the order read.
			if (picked.Count > 1 && picked.Any(item => item.At.ValueKind != JsonValueKind.String))
				throw new PyError("TypeError", "a createdAt that isn't a string can't be sorted with the others");
			picked = [.. picked.OrderByDescending(item => item.At.ValueKind == JsonValueKind.String ? PyJson.Text(item.At) : "", Py.CodePointOrder)];
			var kept = new List<string>();
			var size = 0;
			foreach (var (_, text) in picked)
			{
				var bytes = Py.Utf8.GetByteCount(text);
				if (size + bytes > MaxBytes)
					continue;
				kept.Add(text);
				size += bytes + 1;
			}
			stdout.Write($"{kept.Count.ToString(CultureInfo.InvariantCulture)} of {picked.Count.ToString(CultureInfo.InvariantCulture)} "
				+ $"resolved review thread(s) go to the prompt ({size.ToString(CultureInfo.InvariantCulture)} bytes).\n");
			string output;
			if (picked.Count > 0 || unread)
			{
				var nonce = $"RESOLVED-THREADS-{Py.RandomHex(8)}";
				if (kept.Count < picked.Count)
					kept.Add($"- {(picked.Count - kept.Count).ToString(CultureInfo.InvariantCulture)} more resolved thread(s), left out for length.");
				if (unread)
					kept.Add($"- Threads older than the PR's newest {(MaxPages * 100).ToString(CultureInfo.InvariantCulture)} weren't read, and some may be resolved.");
				output = $"{nonce}\n{string.Join("\n", kept)}\n{nonce}";
			}
			else
				output = "None: no thread of this PR from Claude Review is resolved yet.";
			var path = Py.Environ(env, "GITHUB_OUTPUT");
			var delimiter = $"EOF_{Py.RandomHex(8)}";
			Py.Append(path, $"threads<<{delimiter}\n{output}\n{delimiter}\n");
			return 0;
		}

		/// <summary>
		/// The PR's newest MaxPages pages of threads (the connection runs oldest first, so this pages back from its end), and whether older
		/// ones were left unread. Each page's author goes into author, as Python's AUTHOR.update did.
		/// </summary>
		static (List<JsonElement> Nodes, bool Unread) Threads(Func<string, string?> env, TextWriter stdout, TimeSpan timeout, PyDict author)
		{
			var repository = Py.Environ(env, "REPOSITORY");
			var slash = repository.IndexOf('/', StringComparison.Ordinal);
			if (slash < 0)
				throw new PyError("ValueError", "not enough values to unpack (expected 2, got 1)");
			var (owner, name) = (repository[..slash], repository[(slash + 1)..]);
			var nodes = new List<JsonElement>();
			JsonElement? before = null;
			for (var page = 0; page < MaxPages; page++)
			{
				List<string> args = ["api", "graphql", "-f", $"query={Query}", "-f", $"owner={owner}", "-f", $"name={name}",
					"-F", $"number={Py.Environ(env, "PR_NUMBER")}"];
				if (PyJson.Truthy(before))
					args.AddRange(["-f", $"before={PyJson.Str(before!.Value)}"]);
				var read = PyJson.Parse(Gh.Run(args, timeout));
				var pull = PyJson.Item(PyJson.Item(PyJson.Item(read, "data"), "repository"), "pullRequest");
				author.Update(PyJson.Get(PyJson.Dict(pull), "author")); // a deleted account (ghost) is null, and matches nobody
				var found = PyJson.Item(pull, "reviewThreads");
				nodes.AddRange(PyJson.List(PyJson.Item(found, "nodes")));
				var info = PyJson.Item(found, "pageInfo");
				if (!PyJson.Truthy(PyJson.Item(info, "hasPreviousPage")))
					return (nodes, false);
				before = PyJson.Item(info, "startCursor");
			}
			stdout.Write($"::warning::The PR has over {(MaxPages * 100).ToString(CultureInfo.InvariantCulture)} review threads; "
				+ $"only the newest {(MaxPages * 100).ToString(CultureInfo.InvariantCulture)} are read.\n");
			return (nodes, true);
		}

		/// <summary>comment's author's login, or ghost.</summary>
		static JsonElement Login(JsonElement comment) =>
			PyJson.Get(PyJson.OrEmpty(PyJson.Get(PyJson.Dict(comment), "author")), "login") is { } login && PyJson.Truthy(login) ? login : PyJson.Of("ghost");

		/// <summary>The author's GraphQL type: Bot for an app, User for a person's account; null when it has none.</summary>
		static JsonElement? Kind(JsonElement comment) => PyJson.Get(PyJson.OrEmpty(PyJson.Get(PyJson.Dict(comment), "author")), "__typename");

		/// <summary>
		/// The thread's finding and its newest replies read, in order, and how many earlier replies went unread. A short thread's last
		/// replies include the finding itself.
		/// </summary>
		static (List<JsonElement> Comments, BigInteger NotRead) CommentsOf(JsonElement thread)
		{
			var finding = PyJson.Item(PyJson.Item(thread, "finding"), "nodes");
			var replies = PyJson.Item(PyJson.Item(thread, "replies"), "nodes");
			var total = PyJson.Item(PyJson.Item(thread, "replies"), "totalCount");
			var first = PyJson.List(finding);
			var read = PyJson.List(replies);
			if (first.Count > 0 && PyJson.Count(total) <= read.Count)
				read = read.Skip(1).ToList();
			return ([.. first, .. read], BigInteger.Max(0, PyJson.Count(total) - first.Count - read.Count));
		}

		/// <summary>Claude Review when it wrote comment, else null: only Claude Review's own threads are its decisions (#175).</summary>
		static string? ReviewerOf(JsonElement comment)
		{
			if (!PyJson.IsText(Kind(comment), "Bot"))
				return null;
			var review = PyJson.Get(PyJson.OrEmpty(PyJson.Get(PyJson.Dict(comment), "pullRequestReview")), "body");
			if (PyJson.IsText(Login(comment), "github-actions") && PyJson.StartsWith(PyJson.Truthy(review) ? review : null, Marker))
				return "Claude Review";
			return null;
		}

		/// <summary>text stripped, cut at MaxBody code points, every line indented four spaces.</summary>
		static string Indented(JsonElement text)
		{
			var body = Py.Strip(PyJson.Truthy(text) ? PyJson.TextOrAttributeError(text, "strip") : "");
			if (Py.Length(body) > MaxBody)
				body = Py.Prefix(body, MaxBody) + " [cut]";
			return string.Join("\n", Py.SplitLines(body).Select(line => "    " + line));
		}

		/// <summary>Whether reply is the PR's author's, the resolver's, the repo owner's or a reviewer bot's.</summary>
		static bool Counts(JsonElement reply, JsonElement? resolver, PyDict author)
		{
			var who = Login(reply);
			return (author.Truthy && PyJson.Equal(who, author.Get("login")) && PyJson.Equal(Kind(reply), author.Get("__typename")))
				// The schema types resolvedBy as a User, so only a person's account can be the resolver.
				|| (resolver is { } by && PyJson.Equal(who, PyJson.Get(by, "login")) && PyJson.IsText(Kind(reply), "User"))
				|| (PyJson.In(who, Reviewer) && PyJson.IsText(Kind(reply), "Bot"))
				|| PyJson.IsText(PyJson.Get(PyJson.Dict(reply), "authorAssociation"), "OWNER");
		}

		static string Render(JsonElement thread, string reviewer, List<JsonElement> comments, BigInteger notRead, PyDict author)
		{
			var path = PyJson.Item(thread, "path");
			// The path on one line, as the diff step writes paths: a path can hold a newline.
			var where = (PyJson.Truthy(path) ? Py.Printable(PyJson.TextOrTypeError(path)) : "") + ":"
				+ PyJson.Str(PyJson.Item(thread, "line") is var line && PyJson.Truthy(line) ? line : PyJson.Item(thread, "originalLine"));
			if (PyJson.Truthy(PyJson.Item(thread, "isOutdated")))
				where += " (raised on an earlier commit; the code there has changed since)";
			var resolver = PyJson.Get(thread, "resolvedBy") is { } by && PyJson.Truthy(by) ? by : (JsonElement?)null;
			var name = PyJson.Get(PyJson.OrEmpty(resolver), "login") is { } login && PyJson.Truthy(login) ? PyJson.Str(login) : "unknown";
			var parts = new List<string> { $"- {where}, raised by {reviewer}, resolved by {name}:", Indented(PyJson.Item(comments[0], "body")) };
			// Counted before they're cut, so fewer than 100 passer-by replies can't push a decision out.
			var counted = comments.Skip(1).Where(reply => Counts(reply, resolver is { } r ? PyJson.Dict(r) : null, author)).ToList();
			if (!notRead.IsZero)
				parts.Add($"  ({notRead.ToString(CultureInfo.InvariantCulture)} earlier comment(s) not read)");
			if (counted.Count > MaxReplies)
			{
				var left = counted.Count - MaxReplies;
				parts.Add($"  ({left.ToString(CultureInfo.InvariantCulture)} earlier repl{(left == 1 ? "y" : "ies")} not shown)");
				counted = counted.GetRange(left, MaxReplies);
			}
			foreach (var reply in counted)
				parts.AddRange([$"  Reply from {PyJson.Str(Login(reply))}:", Indented(PyJson.Item(reply, "body"))]);
			return string.Join("\n", parts);
		}
	}

	// "Read the author's accepted findings" (id: notes). The PR's description, read live from the API (not the event, which a later edit
	// would leave stale), and its Review notes section, between START and END, for the prompt: the findings the author accepted, as
	// decisions. Only a same-repository PR by the repository's owner is honoured. The section goes between nonce lines, each of its lines
	// indented, so no line of it can close the block, and the step's output has a random delimiter of its own.
	static class Notes
	{
		const string Start = "<!-- review-notes -->";
		const string End = "<!-- /review-notes -->";
		public const int MaxBytes = 8_000; // about 2,000 tokens
		public const int CallTimeout = 15; // seconds, so the read fits in the step's minute

		// A fence opens on a line of three or more backticks or tildes. Before them may come indentation, quote marks and list markers: a
		// fence in a quote or a list item counts, and so does one indented four or more spaces, because hiding markers wrongly only drops
		// the notes. A backtick fence's info string has no backtick: ```x``` is inline code, not a fence. It closes on a line of only the
		// same character, at least as many; a fence closes only with at most three spaces of indentation, except one opened inside a quote
		// or list item, or indented four or more spaces, which closes with any. A marker is a line of its own with at most three spaces of
		// indentation. This is for the owner's convenience in showing the markers in an example, not a security boundary: whoever can
		// write the description as the owner can write a real section. Each is matched against Py.View(line), so \d and a length are
		// Python's.
		static readonly Regex Opening = new(@"\A([ \t>]*(?:(?:[-+*]|\d{1,9}[.)])[ \t]+)*)(`{3,}|~{3,})(.*)\z", RegexOptions.CultureInvariant);
		static readonly Regex ClosingTop = new(@"\A {0,3}(`{3,}|~{3,})[ \t]*\z", RegexOptions.CultureInvariant);
		static readonly Regex ClosingNested = new(@"\A[ \t>]*(`{3,}|~{3,})[ \t]*\z", RegexOptions.CultureInvariant);
		static readonly Regex StartLine = new(@"\A {0,3}" + Regex.Escape(Start) + @"[ \t]*\z", RegexOptions.CultureInvariant);
		static readonly Regex EndLine = new(@"\A {0,3}" + Regex.Escape(End) + @"[ \t]*\z", RegexOptions.CultureInvariant);

		public static int Run(Func<string, string?> env, TextWriter stdout, int callTimeout)
		{
			var repository = Py.Environ(env, "REPOSITORY");
			JsonElement body;
			bool honoured;
			try
			{
				var read = Gh.Run(["api", $"repos/{repository}/pulls/{Py.Environ(env, "PR_NUMBER")}"], TimeSpan.FromSeconds(callTimeout));
				var pull = PyJson.Dict(PyJson.Parse(read));
				body = PyJson.Get(pull, "body") is { } given && PyJson.Truthy(given) ? given : PyJson.EmptyString;
				var head = PyJson.Get(pull, "head") is { } h && PyJson.Truthy(h) ? PyJson.Dict(h) : (JsonElement?)null;
				var repo = head is { } found && PyJson.Get(found, "repo") is { } r && PyJson.Truthy(r) ? PyJson.Dict(r) : (JsonElement?)null;
				var headRepository = repo is { } named ? PyJson.Get(named, "full_name") : null;
				honoured = PyJson.Get(pull, "author_association") is { ValueKind: JsonValueKind.String } association && PyJson.Text(association) == "OWNER"
					&& headRepository is { ValueKind: JsonValueKind.String } full && PyJson.Text(full) == repository;
			}
			catch (PyError error)
			{
				stdout.Write($"::warning::Couldn't read the PR's description ({error.Name}), so Claude reviews without the author's accepted findings.\n");
				return 1;
			}

			// A body that is neither a string nor empty fails here, as Python's body.splitlines() raised AttributeError.
			if (body.ValueKind != JsonValueKind.String)
				throw new InvalidOperationException($"the PR's body is a JSON {body.ValueKind}, not a string");
			var text = PyJson.Text(body);
			var lines = Py.SplitLines(text);
			var (starts, ends) = Markers(lines);
			var bounded = starts.Count == 1 && ends.Count == 1 && starts[0] < ends[0];
			var section = bounded ? Py.Strip(string.Join("\n", lines[(starts[0] + 1)..ends[0]])) : "";
			string notes;
			if (!honoured)
			{
				notes = "None: the PR's description isn't taken as decisions (not from this repository's owner, or the PR comes from a fork).";
				stdout.Write("The PR's Review notes aren't honoured: not a same-repo PR from the repository's owner.\n");
			}
			else if ((starts.Count > 0 || ends.Count > 0) && !bounded)
			{
				notes = "None: the Review notes markers in the PR's description are doubled, missing one half or out of order, so no accepted findings could be read.";
				stdout.Write("The PR's Review notes markers are doubled, unpaired or out of order: the section is ignored.\n");
			}
			else if (section.Length == 0)
			{
				notes = "None: the PR's description records no accepted findings.";
				stdout.Write("The PR's description has no Review notes section.\n");
			}
			else
			{
				// A section with an unpaired surrogate can't be UTF-8: this throws, and the step fails, as Python's section.encode() did.
				var bytes = Py.Utf8.GetBytes(section);
				if (bytes.Length > MaxBytes)
					section = Py.Utf8.GetString(bytes, 0, Py.CharBoundary(bytes, MaxBytes)) + "\n(cut for length)";
				var nonce = $"REVIEW-NOTES-{Py.RandomHex(8)}";
				var indented = string.Join("\n", Py.SplitLines(section).Select(line => $"  {line}"));
				notes = $"{nonce}\n{indented}\n{nonce}";
				stdout.Write($"The PR's Review notes go to the prompt ({Py.Utf8.GetByteCount(section).ToString(CultureInfo.InvariantCulture)} bytes).\n");
			}
			var delimiter = $"EOF_{Py.RandomHex(8)}";
			Py.Append(Py.Environ(env, "GITHUB_OUTPUT"), $"notes<<{delimiter}\n{notes}\n{delimiter}\n");
			return 0;
		}

		/// <summary>Lines that are exactly a marker, outside fenced code blocks: (starts, ends) as line indexes.</summary>
		static (List<int> Starts, List<int> Ends) Markers(List<string> lines)
		{
			List<int> starts = [], ends = [];
			string? fence = null;
			var closing = ClosingTop;
			for (var index = 0; index < lines.Count; index++)
			{
				var line = lines[index];
				var view = Py.View(line);
				if (fence is null)
				{
					var opening = Opening.Match(view);
					if (opening.Success && !(opening.Groups[2].Value[0] == '`' && opening.Groups[3].Value.Contains('`', StringComparison.Ordinal)))
					{
						fence = opening.Groups[2].Value;
						var nested = opening.Groups[1].Value.Length > 3 || Py.Strip(opening.Groups[1].Value).Length != 0;
						closing = nested ? ClosingNested : ClosingTop;
					}
					else if (StartLine.IsMatch(line))
						starts.Add(index);
					else if (EndLine.IsMatch(line))
						ends.Add(index);
				}
				else
				{
					var found = closing.Match(view);
					if (found.Success && found.Groups[1].Value[0] == fence[0] && found.Groups[1].Value.Length >= fence.Length)
						fence = null;
				}
			}
			return (starts, ends);
		}
	}

	// "Warn when Claude didn't review". An error result that cost nothing, used no model and names a sign-in failure never reached the
	// model, which a rerun won't fix. A usage or API limit costs nothing too, so the result's text must say sign-in, with status codes as
	// whole words, and mustn't name a limit. A review that hit --max-budget-usd or --max-turns did reach the model, and a rerun would most
	// likely spend as much and stop there again, so it gets its own advice. When some batches answered and others didn't, each batch that
	// didn't gets a warning of its own; when none answered, one warning names the likeliest cause: a sign-in failure (every batch shares
	// the token), then a cap, then anything else.
	static class Warn
	{
		public const int MaxBatches = 4; // the Review steps; a test keeps it the diff step's

		// The two searches of the result's text, on Py.View of it, with \b as Python's: a word character is a letter, a number or _.
		const string Word = @"[\p{L}\p{N}_]";
		static readonly Regex Limited = new($@"limit|overload|(?<!{Word})(?:429|5\d\d)(?!{Word})", RegexOptions.CultureInvariant);
		static readonly Regex SignIn = new($@"(?<!{Word})(?:401|403)(?!{Word})|authenticat|oauth|invalid (?:api|x-api)[ -]key|/login", RegexOptions.CultureInvariant);

		/// <summary>capped, unreached or null, from the review's execution file.</summary>
		static string? Ended(string path, Func<string, string?> env)
		{
			JsonElement messages;
			try
			{
				messages = PyJson.Parse(Py.Utf8.GetString(File.ReadAllBytes(path)));
			}
			catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException
				or PyError or DecoderFallbackException)
			{
				return null;
			}
			if (messages.ValueKind != JsonValueKind.Array)
				return null;
			foreach (var message in messages.EnumerateArray().Reverse())
			{
				if (message.ValueKind != JsonValueKind.Object || PyJson.Get(message, "type") is not { ValueKind: JsonValueKind.String } type
					|| PyJson.Text(type) != "result")
					continue;
				var subtype = PyJson.Get(message, "subtype");
				var turns = PyJson.Get(message, "num_turns");
				if (subtype is { ValueKind: JsonValueKind.String } named && PyJson.Text(named) is "error_max_budget_usd" or "error_max_turns"
					|| turns is { } count && PyJson.Int(count) is { } number && number > Py.Int(env("MAX_TURNS") ?? "30"))
					return "capped";
				var text = Py.View(Py.Lower(PyJson.Get(message, "result") is { } result ? PyJson.Str(result) : ""));
				var limited = Limited.IsMatch(text);
				var signIn = SignIn.IsMatch(text);
				if (PyJson.Truthy(PyJson.Get(message, "is_error")) && !PyJson.Truthy(PyJson.Get(message, "total_cost_usd"))
					&& !PyJson.Truthy(PyJson.Get(message, "modelUsage")) && signIn && !limited)
					return "unreached";
				return null;
			}
			return null;
		}

		public static int Run(Func<string, string?> env, TextWriter stdout)
		{
			var given = env("BATCHES") ?? "";
			var count = Py.IsDigit(given) ? (int)BigInteger.Min(BigInteger.Max(Py.Int(given), 1), MaxBatches) : 1;
			var missing = Enumerable.Range(1, count).Where(number => env($"ANSWERED_{number}") != "true")
				.Select(number => (Number: number, Outcome: env($"OUTCOME_{number}") ?? "", Why: Ended(env($"EXECUTION_FILE_{number}") ?? "", env)))
				.ToList();
			if (missing.Count > 0 && missing.Count < count)
			{
				foreach (var (number, outcome, why) in missing)
				{
					var advice = why switch
					{
						"capped" => "It hit its spending or turn cap, and a rerun would most likely stop there again.",
						"unreached" => "It never reached the model: check CLAUDE_CODE_OAUTH_TOKEN.",
						_ => "Rerun this workflow once a usage limit has reset to review them.",
					};
					stdout.Write($"::warning::Claude Review's batch {number.ToString(CultureInfo.InvariantCulture)} of {count.ToString(CultureInfo.InvariantCulture)} "
						+ $"ended without a review (Review step: {outcome}), so its pieces hold the merge for a person to review them. {advice}\n");
				}
			}
			else if (missing.Count > 0)
			{
				var causes = missing.Select(entry => entry.Why).ToHashSet();
				var outcome = missing[0].Outcome;
				if (causes.Contains("unreached"))
					stdout.Write($"::warning::Claude never reached the model (Review step: {outcome}), so nothing is posted. "
						+ "Check CLAUDE_CODE_OAUTH_TOKEN: set it again from claude setup-token, with no trailing newline, "
						+ "then rerun this workflow.\n");
				else if (causes.Contains("capped"))
					stdout.Write($"::warning::Claude Review hit its spending or turn cap before answering (Review step: {outcome}), "
						+ "so nothing is posted. A rerun would most likely stop at the same cap: remove review:claude, "
						+ "review the PR yourself and merge by hand.\n");
				else
					stdout.Write($"::warning::Claude Review ended without a review (Review step: {outcome}), so nothing is posted "
						+ "and the PR waits for a review of its head. Rerun this workflow once a usage limit has reset, "
						+ "or remove review:claude and merge by hand.\n");
			}
			return 0;
		}
	}

	// An error a Python step raised, by its type's name (CalledProcessError, TimeoutExpired, UnicodeDecodeError, JSONDecodeError,
	// AttributeError, KeyError, TypeError, ValueError), which its warning names, and the step's stderr when nothing caught it.
	sealed class PyError(string name, string message) : Exception(message)
	{
		public string Name { get; } = name;
	}

	// gh, as subprocess.run(["gh", ...], capture_output=True, text=True, encoding="utf-8", timeout=..., check=True) ran it.
	static class Gh
	{
		/// <summary>
		/// gh's stdout. One deadline, timeout, covers gh's exit and both its outputs closing, as Python's communicate(timeout=) did: past it,
		/// gh and every process still under it are killed: TimeoutExpired. That holds when gh has exited but a process it left behind keeps
		/// its output open (#201), which is left to its own end, with nothing waiting on it. Then either output that isn't UTF-8:
		/// UnicodeDecodeError; then a failed gh: CalledProcessError. A gh that isn't on PATH throws FileNotFoundException, uncaught.
		/// </summary>
		public static string Run(IReadOnlyList<string> args, TimeSpan timeout)
		{
			var start = new ProcessStartInfo(Script.Which("gh", Environment.GetEnvironmentVariable("PATH")))
			{
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
			};
			foreach (var arg in args)
				start.ArgumentList.Add(arg);
			using var run = Process.Start(start)!;
			MemoryStream output = new(), err = new();
			var done = Task.WhenAll(run.WaitForExitAsync(), run.StandardOutput.BaseStream.CopyToAsync(output),
				run.StandardError.BaseStream.CopyToAsync(err));
			if (!done.Wait(timeout))
			{
				// The reads may still be running, so their buffers are left to them rather than disposed under them.
				if (!run.HasExited)
				{
					run.Kill(entireProcessTree: true);
					run.WaitForExit(TimeSpan.FromSeconds(5));
				}
				throw new PyError("TimeoutExpired", $"gh {string.Join(' ', args)} timed out after {timeout.TotalSeconds} seconds");
			}
			var stdout = Py.Decode(output.ToArray());
			_ = Py.Decode(err.ToArray());
			if (run.ExitCode != 0)
				throw new PyError("CalledProcessError", $"gh {string.Join(' ', args)} exited {run.ExitCode}");
			return stdout;
		}
	}

	// git, as the check step's subprocess.run(["git", ...]) ran it: from PATH (Script.Which), in the current folder, stdin inherited.
	static class Git
	{
		/// <summary>
		/// subprocess.run(["git", *args], capture_output=True, text=True): git's exit code and stdout, with both its outputs decoded as
		/// strict UTF-8 (UnicodeDecodeError), and \r\n and \r in stdout read as \n.
		/// </summary>
		public static (int Code, string Stdout) Capture(IReadOnlyList<string> args)
		{
			var start = Start(args);
			start.RedirectStandardOutput = true;
			start.RedirectStandardError = true;
			using var run = Process.Start(start)!;
			using MemoryStream output = new(), err = new();
			Task.WaitAll(run.StandardOutput.BaseStream.CopyToAsync(output), run.StandardError.BaseStream.CopyToAsync(err));
			run.WaitForExit();
			var stdout = Py.Universal(Py.Decode(output.ToArray()));
			_ = Py.Decode(err.ToArray());
			return (run.ExitCode, stdout);
		}

		/// <summary>As <see cref="Capture"/>, with check=True: a git that fails is CalledProcessError.</summary>
		public static string Run(IReadOnlyList<string> args)
		{
			var (code, stdout) = Capture(args);
			return code == 0 ? stdout
				: throw new PyError("CalledProcessError", $"Command git {string.Join(' ', args)} returned non-zero exit status {code.ToString(CultureInfo.InvariantCulture)}.");
		}

		/// <summary>subprocess.run(["git", *args]).returncode: git's output goes to this process's own.</summary>
		public static int Status(IReadOnlyList<string> args)
		{
			using var run = Process.Start(Start(args))!;
			run.WaitForExit();
			return run.ExitCode;
		}

		static ProcessStartInfo Start(IReadOnlyList<string> args)
		{
			var start = new ProcessStartInfo(Script.Which("git", Environment.GetEnvironmentVariable("PATH"))) { UseShellExecute = false };
			foreach (var arg in args)
				start.ArgumentList.Add(arg);
			return start;
		}
	}

	// A dict that Python's dict.update filled from values json gave it, as the resolved step's AUTHOR: only its string keys are read back.
	sealed class PyDict
	{
		readonly Dictionary<string, JsonElement> byText = new(StringComparer.Ordinal);

		/// <summary>Whether it has any key, of any kind: Python's truth of a dict.</summary>
		public bool Truthy { get; private set; }

		/// <summary>dict.get(key) for a string key.</summary>
		public JsonElement? Get(string key) => byText.TryGetValue(key, out var value) ? value : null;

		/// <summary>dict.update(value or {}): an object's keys, or a list of key and value pairs; anything else fails as Python's did.</summary>
		public void Update(JsonElement? value)
		{
			if (!PyJson.Truthy(value))
				return;
			var given = value!.Value;
			switch (given.ValueKind)
			{
				case JsonValueKind.Object:
					foreach (var property in given.EnumerateObject())
					{
						byText[PyJson.Name(property)] = property.Value;
						Truthy = true;
					}
					return;
				case JsonValueKind.Array:
					var index = 0;
					foreach (var element in given.EnumerateArray())
					{
						var (key, item) = Pair(element, index++);
						if (key.ValueKind is JsonValueKind.Array or JsonValueKind.Object)
							throw new PyError("TypeError", $"unhashable type: a JSON {key.ValueKind}");
						if (key.ValueKind == JsonValueKind.String)
							byText[PyJson.Text(key)] = item;
						Truthy = true;
					}
					return;
				case JsonValueKind.String:
					throw new PyError("ValueError", "dictionary update sequence element #0 has length 1; 2 is required");
				default:
					throw new PyError("TypeError", $"a JSON {given.ValueKind} isn't iterable");
			}
		}

		// An element of a list given to update, as the key and value it holds: a string, list or object of two (an object's keys).
		static (JsonElement Key, JsonElement Value) Pair(JsonElement element, int index)
		{
			var number = index.ToString(CultureInfo.InvariantCulture);
			List<JsonElement> items = element.ValueKind switch
			{
				JsonValueKind.String => Characters(PyJson.Text(element)),
				JsonValueKind.Array => [.. element.EnumerateArray()],
				JsonValueKind.Object => [.. element.EnumerateObject().Select(PyJson.Name).Distinct(StringComparer.Ordinal).Select(PyJson.Of)],
				_ => throw new PyError("TypeError", $"cannot convert dictionary update sequence element #{number} to a sequence"),
			};
			return items.Count == 2 ? (items[0], items[1])
				: throw new PyError("ValueError", $"dictionary update sequence element #{number} has length {items.Count.ToString(CultureInfo.InvariantCulture)}; 2 is required");
		}

		// A string's code points, each as a string of its own.
		static List<JsonElement> Characters(string text)
		{
			var characters = new List<JsonElement>();
			for (var i = 0; i < text.Length; i += char.IsSurrogatePair(text, i) ? 2 : 1)
				characters.Add(PyJson.Of(text.Substring(i, char.IsSurrogatePair(text, i) ? 2 : 1)));
			return characters;
		}
	}

	// What Python's json module gives a step: an object's keys in order, the last of a repeated key winning, an integer of any length, and
	// str() and truthiness as Python has them.
	static class PyJson
	{
		// .NET reads 64 levels by default, far fewer than Python's json; 1,000 is Python's default recursion limit.
		static readonly JsonDocumentOptions Options = new() { MaxDepth = 1000 };

		public static readonly JsonElement EmptyString = JsonDocument.Parse("\"\"").RootElement.Clone();

		public static JsonElement Parse(string text)
		{
			// json.loads refuses a leading BOM ("Unexpected UTF-8 BOM"); .NET's reader may skip one.
			if (text.StartsWith('\uFEFF'))
				throw new PyError("JSONDecodeError", "Unexpected UTF-8 BOM");
			try
			{
				using var document = JsonDocument.Parse(text, Options);
				return document.RootElement.Clone();
			}
			catch (JsonException error)
			{
				throw new PyError("JSONDecodeError", $"invalid JSON: line {(error.LineNumber ?? -1) + 1} byte {(error.BytePositionInLine ?? -1) + 1}");
			}
		}

		static readonly JsonElement EmptyObject = JsonDocument.Parse("{}").RootElement.Clone();

		/// <summary>A JSON string that holds text, each character as it is, a lone surrogate included.</summary>
		public static JsonElement Of(string text)
		{
			var json = new StringBuilder("\"");
			foreach (var c in text)
				json.Append(c is >= ' ' and < '\x7f' and not ('"' or '\\') ? c.ToString() : $"\\u{((int)c).ToString("x4", CultureInfo.InvariantCulture)}");
			using var document = JsonDocument.Parse(json.Append('"').ToString());
			return document.RootElement.Clone();
		}

		/// <summary>
		/// value[key] for a string key: an object's last value of it, or KeyError when it has none; any other value can't be subscripted
		/// with a string, a TypeError.
		/// </summary>
		public static JsonElement Item(JsonElement value, string key) => value.ValueKind != JsonValueKind.Object
			? throw new PyError("TypeError", $"a JSON {value.ValueKind} can't be subscripted with a string")
			: Get(value, key) ?? throw new PyError("KeyError", Py.Repr(key));

		/// <summary>A list's items, where Python added, sliced or counted one; any other value fails there, as a TypeError.</summary>
		public static List<JsonElement> List(JsonElement value) => value.ValueKind == JsonValueKind.Array
			? [.. value.EnumerateArray()]
			: throw new PyError("TypeError", $"a JSON {value.ValueKind} where a list is read");

		/// <summary>A count Python did arithmetic with: an integer, or a bool as 1 or 0; any other value fails there, as a TypeError.</summary>
		public static BigInteger Count(JsonElement value) => value.ValueKind switch
		{
			JsonValueKind.True => BigInteger.One,
			JsonValueKind.False => BigInteger.Zero,
			_ => Int(value) ?? throw new PyError("TypeError", $"a JSON {value.ValueKind} where a count is read"),
		};

		/// <summary>(value or {}): an object, or an empty one for a value Python takes as false; any other has no .get, an AttributeError.</summary>
		public static JsonElement OrEmpty(JsonElement? value) => Truthy(value) ? Dict(value!.Value) : EmptyObject;

		/// <summary>value == text: only a string can equal one.</summary>
		public static bool IsText(JsonElement? value, string text) => value is { ValueKind: JsonValueKind.String } found && Text(found) == text;

		/// <summary>value in {text}: a list or an object can't be hashed, a TypeError; any other is in it only as an equal string.</summary>
		public static bool In(JsonElement value, string text) => value.ValueKind is JsonValueKind.Array or JsonValueKind.Object
			? throw new PyError("TypeError", $"unhashable type: a JSON {value.ValueKind}")
			: IsText(value, text);

		/// <summary>value.startswith(prefix), with null for "": any value but a string has no startswith, an AttributeError.</summary>
		public static bool StartsWith(JsonElement? value, string prefix) => value switch
		{
			null => prefix.Length == 0,
			{ ValueKind: JsonValueKind.String } text => Text(text).StartsWith(prefix, StringComparison.Ordinal),
			{ } other => throw new PyError("AttributeError", $"a JSON {other.ValueKind} has no attribute 'startswith'"),
		};

		/// <summary>A string's text, where Python called a str method on it: any other value has none, an AttributeError.</summary>
		public static string TextOrAttributeError(JsonElement value, string method) => value.ValueKind == JsonValueKind.String
			? Text(value)
			: throw new PyError("AttributeError", $"a JSON {value.ValueKind} has no attribute '{method}'");

		/// <summary>A string's text, where Python went through it character by character: any other value fails there, as a TypeError.</summary>
		public static string TextOrTypeError(JsonElement value) => value.ValueKind == JsonValueKind.String
			? Text(value)
			: throw new PyError("TypeError", $"a JSON {value.ValueKind} where text is read");

		/// <summary>
		/// a == b, as Python compares the values json gave it, null (a missing value) being None: a bool is the integer 1 or 0, an integer
		/// and a float are equal when their values are, strings by their characters, lists item by item and objects key by key.
		/// </summary>
		public static bool Equal(JsonElement? a, JsonElement? b)
		{
			static bool None(JsonElement? value) => value is null or { ValueKind: JsonValueKind.Null };
			if (None(a) || None(b))
				return None(a) && None(b);
			JsonElement x = a!.Value, y = b!.Value;
			if (Numeric(x) && Numeric(y))
			{
				var (p, q) = (Exact(x), Exact(y));
				if (p is BigInteger i && q is BigInteger j)
					return i == j;
				var (f, g) = (p as double?, q as double?);
				if (f is { } u && g is { } v)
					return u.Equals(v);
				var (whole, real) = f is { } d ? ((BigInteger)q!, d) : ((BigInteger)p!, g!.Value);
				return double.IsFinite(real) && Math.Floor(real) == real && new BigInteger(real) == whole;
			}
			if (x.ValueKind != y.ValueKind)
				return false;
			switch (x.ValueKind)
			{
				case JsonValueKind.String:
					return Text(x) == Text(y);
				case JsonValueKind.Array:
					return x.GetArrayLength() == y.GetArrayLength() && x.EnumerateArray().Zip(y.EnumerateArray()).All(pair => Equal(pair.First, pair.Second));
				case JsonValueKind.Object:
					var (left, right) = (Fields(x), Fields(y));
					return left.Count == right.Count && left.All(field => right.TryGetValue(field.Key, out var other) && Equal(field.Value, other));
				default:
					return true; // true or false, the same kind
			}
		}

		static bool Numeric(JsonElement value) => value.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False;

		// A number's value as Python holds it: a bool or an integer as a BigInteger, any other number as a double.
		static object Exact(JsonElement value) => value.ValueKind switch
		{
			JsonValueKind.True => BigInteger.One,
			JsonValueKind.False => BigInteger.Zero,
			_ => Int(value) is { } whole ? whole : Float(value),
		};

		// An object's keys, each with its last value, as Python's dict has them.
		static Dictionary<string, JsonElement> Fields(JsonElement value)
		{
			var fields = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
			foreach (var property in value.EnumerateObject())
				fields[Name(property)] = property.Value;
			return fields;
		}

		/// <summary>value, which must be an object: any other has no .get, an AttributeError.</summary>
		public static JsonElement Dict(JsonElement value) =>
			value.ValueKind == JsonValueKind.Object ? value : throw new PyError("AttributeError", $"a JSON {value.ValueKind} has no attribute 'get'");

		/// <summary>dict.get(name): the last value of the key, or null when it has none.</summary>
		public static JsonElement? Get(JsonElement dict, string name)
		{
			JsonElement? found = null;
			foreach (var property in dict.EnumerateObject())
			{
				if (Name(property) == name)
					found = property.Value;
			}
			return found;
		}

		/// <summary>Whether Python takes value as true: not null, false, a zero, an empty string, list or object. A missing value is None.</summary>
		public static bool Truthy(JsonElement? value) => value switch
		{
			null => false,
			{ ValueKind: JsonValueKind.Null or JsonValueKind.False } => false,
			{ ValueKind: JsonValueKind.True } => true,
			{ ValueKind: JsonValueKind.String } text => Text(text).Length > 0,
			{ ValueKind: JsonValueKind.Array } list => list.GetArrayLength() > 0,
			{ ValueKind: JsonValueKind.Object } dict => dict.EnumerateObject().Any(),
			{ ValueKind: JsonValueKind.Number } number => Int(number) is { } whole ? !whole.IsZero : Float(number) != 0,
			_ => false,
		};

		/// <summary>The integer a JSON number with no fraction or exponent is to Python (an int, not a float), or null for any other value.</summary>
		public static BigInteger? Int(JsonElement value)
		{
			if (value.ValueKind != JsonValueKind.Number)
				return null;
			var raw = value.GetRawText();
			return raw.AsSpan().IndexOfAny('.', 'e', 'E') >= 0 ? null : BigInteger.Parse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
		}

		static double Float(JsonElement value) => double.Parse(value.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture);

		/// <summary>
		/// The str json gives for a JSON string. An unpaired surrogate escape such as \ud800, which Node's JSON.stringify writes for a
		/// message cut in the middle of an emoji, is that surrogate, as Python's json has it, where GetString throws.
		/// </summary>
		public static string Text(JsonElement value)
		{
			try
			{
				return value.GetString()!;
			}
			catch (InvalidOperationException)
			{
				return Unescape(value.GetRawText());
			}
		}

		/// <summary>A property's name, as <see cref="Text"/> reads a string: Name and NameEquals throw on an unpaired surrogate escape.</summary>
		internal static string Name(JsonProperty property)
		{
			try
			{
				return property.Name;
			}
			catch (InvalidOperationException)
			{
				return Unescape(property.ToString()); // the property's text as given, from its name's opening quote
			}
		}

		// The JSON string that token starts with, which the parser has checked, decoded: each \u escape is the UTF-16 code unit it names,
		// so a pair of them is one character and an unpaired one stays a surrogate, as in Python's json.
		static string Unescape(string token)
		{
			var text = new StringBuilder();
			for (var i = 1; token[i] != '"'; i++)
			{
				if (token[i] != '\\')
				{
					text.Append(token[i]);
					continue;
				}
				switch (token[++i])
				{
					case 'b':
						text.Append('\b');
						break;
					case 'f':
						text.Append('\f');
						break;
					case 'n':
						text.Append('\n');
						break;
					case 'r':
						text.Append('\r');
						break;
					case 't':
						text.Append('\t');
						break;
					case 'u':
						text.Append((char)ushort.Parse(token.AsSpan(i + 1, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
						i += 4;
						break;
					default: // ", \ or /
						text.Append(token[i]);
						break;
				}
			}
			return text.ToString();
		}

		/// <summary>str(value), as Python writes the value json gave it.</summary>
		public static string Str(JsonElement value) => value.ValueKind == JsonValueKind.String ? Text(value) : Repr(value);

		/// <summary>repr(value), as Python writes the value json gave it.</summary>
		public static string Repr(JsonElement value)
		{
			switch (value.ValueKind)
			{
				case JsonValueKind.String:
					return Py.Repr(Text(value));
				case JsonValueKind.Number:
					return Int(value) is { } whole ? whole.ToString(CultureInfo.InvariantCulture) : Py.Repr(Float(value));
				case JsonValueKind.True:
					return "True";
				case JsonValueKind.False:
					return "False";
				case JsonValueKind.Array:
					return "[" + string.Join(", ", value.EnumerateArray().Select(Repr)) + "]";
				case JsonValueKind.Object:
					// A dict keeps a key where it first appears, with the last value given for it.
					var keys = new List<string>();
					var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
					foreach (var property in value.EnumerateObject())
					{
						var key = Name(property);
						if (!values.ContainsKey(key))
							keys.Add(key);
						values[key] = property.Value;
					}
					return "{" + string.Join(", ", keys.Select(key => $"{Py.Repr(key)}: {Repr(values[key])}")) + "}";
				default:
					return "None";
			}
		}
	}

	// Python's own behaviour, where .NET's differs.
	static class Py
	{
		/// <summary>UTF-8 that throws on bytes, or text, it can't take, as Python's strict codec does.</summary>
		public static readonly UTF8Encoding Utf8 = new(false, true);

		/// <summary>os.environ[name]: a missing one fails the step, as Python's KeyError did.</summary>
		public static string Environ(Func<string, string?> env, string name) =>
			env(name) ?? throw new KeyNotFoundException($"{name} isn't set");

		/// <summary>bytes as strict UTF-8, as Python decoded a process's output or a file: bytes that aren't UTF-8 are UnicodeDecodeError.</summary>
		public static string Decode(byte[] bytes)
		{
			try
			{
				return Utf8.GetString(bytes);
			}
			catch (DecoderFallbackException error)
			{
				throw new PyError("UnicodeDecodeError", error.Message);
			}
		}

		/// <summary>text with \r\n and \r as \n, as Python's text mode reads it (universal newlines).</summary>
		public static string Universal(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

		/// <summary>open(path, encoding="utf-8").read(): strict UTF-8, \r\n and \r read as \n.</summary>
		public static string ReadText(string path) => Universal(Decode(File.ReadAllBytes(path)));

		/// <summary>The name of the Python error an exception stands for, or null for one that has none here.</summary>
		public static string? ErrorName(Exception error) => error switch
		{
			PyError python => python.Name,
			KeyNotFoundException => "KeyError",
			_ => null,
		};

		/// <summary>str.split(): text split at each run of whitespace (str.isspace()), none of the parts empty.</summary>
		public static List<string> Split(string text)
		{
			var parts = new List<string>();
			var start = -1;
			for (var i = 0; i <= text.Length; i++)
			{
				var space = i == text.Length || IsSpace(text[i]);
				if (space && start >= 0)
				{
					parts.Add(text[start..i]);
					start = -1;
				}
				else if (!space && start < 0)
					start = i;
			}
			return parts;
		}

		/// <summary>len(text): its code points, a surrogate pair being one and a lone surrogate one.</summary>
		public static int Length(string text)
		{
			var count = 0;
			for (var i = 0; i < text.Length; i += char.IsSurrogatePair(text, i) ? 2 : 1)
				count++;
			return count;
		}

		/// <summary>text[:count]: its first count code points.</summary>
		public static string Prefix(string text, int count)
		{
			var end = 0;
			for (var taken = 0; end < text.Length && taken < count; taken++)
				end += char.IsSurrogatePair(text, end) ? 2 : 1;
			return text[..end];
		}

		/// <summary>
		/// "".join(c if c.isprintable() else repr(c)[1:-1] for c in text): each code point that isn't printable as its escape, so text
		/// holds no line break.
		/// </summary>
		public static string Printable(string text)
		{
			var shown = new StringBuilder(text.Length);
			for (var i = 0; i < text.Length; i += char.IsSurrogatePair(text, i) ? 2 : 1)
			{
				var c = text.Substring(i, char.IsSurrogatePair(text, i) ? 2 : 1);
				shown.Append(IsPrintable(text, i) ? c : Repr(c)[1..^1]);
			}
			return shown.ToString();
		}

		/// <summary>Strings in Python's order: by code point, where an ordinal comparison puts U+E000 to U+FFFF before a surrogate pair.</summary>
		public static readonly IComparer<string> CodePointOrder = Comparer<string>.Create((a, b) =>
		{
			int i = 0, j = 0;
			while (i < a.Length && j < b.Length)
			{
				var x = char.IsSurrogatePair(a, i) ? char.ConvertToUtf32(a, i) : a[i];
				var y = char.IsSurrogatePair(b, j) ? char.ConvertToUtf32(b, j) : b[j];
				if (x != y)
					return x.CompareTo(y);
				i += x > 0xFFFF ? 2 : 1;
				j += y > 0xFFFF ? 2 : 1;
			}
			return (i < a.Length ? 1 : 0) - (j < b.Length ? 1 : 0);
		});

		/// <summary>Appends text to the file, as UTF-8.</summary>
		public static void Append(string path, string text)
		{
			using var file = new FileStream(path, FileMode.Append, FileAccess.Write);
			file.Write(Utf8.GetBytes(text));
		}

		/// <summary>count random bytes as lowercase hex, as os.urandom(count).hex().</summary>
		public static string RandomHex(int count) => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(count));

		/// <summary>The end of the longest run of whole UTF-8 characters in bytes[..limit], as bytes[:limit].decode(errors="ignore") keeps.</summary>
		public static int CharBoundary(byte[] bytes, int limit)
		{
			var end = Math.Min(limit, bytes.Length);
			// A continuation byte at the cut means the character it belongs to started before it: drop that character's bytes.
			while (end > 0 && end < bytes.Length && (bytes[end] & 0xC0) == 0x80)
				end--;
			return end;
		}

		/// <summary>str.splitlines(): every line break Python knows ends a line, \r\n as one, and a final break starts no empty line.</summary>
		public static List<string> SplitLines(string text)
		{
			var lines = new List<string>();
			var start = 0;
			for (var i = 0; i < text.Length; i++)
			{
				var c = text[i];
				if (c is not ('\n' or '\r' or '\v' or '\f' or '\x1c' or '\x1d' or '\x1e' or '\x85' or '\u2028' or '\u2029'))
					continue;
				lines.Add(text[start..i]);
				if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
					i++;
				start = i + 1;
			}
			if (start < text.Length)
				lines.Add(text[start..]);
			return lines;
		}

		/// <summary>str.isspace() for one character: .NET's whitespace and the four separators U+001C to U+001F.</summary>
		public static bool IsSpace(char c) => char.IsWhiteSpace(c) || c is >= '\x1c' and <= '\x1f';

		/// <summary>str.strip(): text without the whitespace str.isspace() finds at either end.</summary>
		public static string Strip(string text)
		{
			int start = 0, end = text.Length;
			while (start < end && IsSpace(text[start]))
				start++;
			while (end > start && IsSpace(text[end - 1]))
				end--;
			return text[start..end];
		}

		/// <summary>str.lower(): U+0130 becomes i and a combining dot above, as Python's full case mapping has it.</summary>
		public static string Lower(string text) => text.Replace("\u0130", "i\u0307", StringComparison.Ordinal).ToLowerInvariant();

		/// <summary>
		/// text with each character outside the Basic Multilingual Plane as one stand-in that a .NET regex classes as Python's re classes
		/// the character: a decimal digit as U+0660, any other letter or number as U+00AA, anything else as U+E000. A .NET regex sees
		/// such a character as two surrogates, which match neither \d nor a letter, and count as two. None of the stand-ins is in a
		/// pattern here, so none can complete a match the character couldn't.
		/// </summary>
		public static string View(string text)
		{
			if (!text.Any(char.IsSurrogate))
				return text;
			var view = new StringBuilder(text.Length);
			for (var i = 0; i < text.Length; i++)
			{
				if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
				{
					view.Append(CharUnicodeInfo.GetUnicodeCategory(text, i) switch
					{
						UnicodeCategory.DecimalDigitNumber => '\u0660',
						UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter or UnicodeCategory.ModifierLetter
							or UnicodeCategory.OtherLetter or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber => '\u00AA',
						_ => '\uE000',
					});
					i++;
				}
				else
					view.Append(char.IsSurrogate(text[i]) ? '\uE000' : text[i]);
			}
			return view.ToString();
		}

		/// <summary>str.isdigit(): not empty, and every character a digit (a decimal digit, or one such as superscript two that has a digit value).</summary>
		public static bool IsDigit(string text)
		{
			if (text.Length == 0)
				return false;
			for (var i = 0; i < text.Length; i += char.IsSurrogatePair(text, i) ? 2 : 1)
			{
				if (CharUnicodeInfo.GetDigitValue(text, i) < 0)
					return false;
			}
			return true;
		}

		/// <summary>
		/// int(text): whitespace around it, a sign, then decimal digits of any script with single underscores between them. Anything else
		/// fails the step, as Python's ValueError did.
		/// </summary>
		public static BigInteger Int(string text)
		{
			var body = Strip(text);
			var negative = body.StartsWith('-');
			if (negative || body.StartsWith('+'))
				body = body[1..];
			var value = BigInteger.Zero;
			var digits = 0;
			var afterUnderscore = false;
			for (var i = 0; i < body.Length; i += char.IsSurrogatePair(body, i) ? 2 : 1)
			{
				if (body[i] == '_' && digits > 0 && !afterUnderscore)
				{
					afterUnderscore = true;
					continue;
				}
				var digit = CharUnicodeInfo.GetDecimalDigitValue(body, i);
				if (digit < 0)
					throw new FormatException($"invalid literal for int() with base 10: {Repr(text)}");
				value = value * 10 + digit;
				digits++;
				afterUnderscore = false;
			}
			if (digits == 0 || afterUnderscore)
				throw new FormatException($"invalid literal for int() with base 10: {Repr(text)}");
			return negative ? -value : value;
		}

		/// <summary>repr(text): in single quotes, or double when it holds a single quote and no double, with Python's escapes.</summary>
		public static string Repr(string text)
		{
			var quote = text.Contains('\'', StringComparison.Ordinal) && !text.Contains('"', StringComparison.Ordinal) ? '"' : '\'';
			var repr = new StringBuilder().Append(quote);
			for (var i = 0; i < text.Length; i++)
			{
				var c = text[i];
				if (c == quote || c == '\\')
				{
					repr.Append('\\').Append(c);
					continue;
				}
				switch (c)
				{
					case '\t':
						repr.Append("\\t");
						continue;
					case '\n':
						repr.Append("\\n");
						continue;
					case '\r':
						repr.Append("\\r");
						continue;
				}
				var pair = char.IsSurrogatePair(text, i);
				var codePoint = pair ? char.ConvertToUtf32(text, i) : c;
				if (c < ' ' || c == '\x7f')
					repr.Append(CultureInfo.InvariantCulture, $"\\x{(int)c:x2}");
				else if (c < '\x7f')
					repr.Append(c);
				else if (IsPrintable(text, i))
					repr.Append(pair ? text.Substring(i, 2) : c.ToString());
				else if (codePoint <= 0xff)
					repr.Append(CultureInfo.InvariantCulture, $"\\x{codePoint:x2}");
				else if (codePoint <= 0xffff)
					repr.Append(CultureInfo.InvariantCulture, $"\\u{codePoint:x4}");
				else
					repr.Append(CultureInfo.InvariantCulture, $"\\U{codePoint:x8}");
				if (pair)
					i++;
			}
			return repr.Append(quote).ToString();
		}

		// str.isprintable() for the character at index: not a control, format, surrogate, private-use, unassigned or separator character,
		// but for the space.
		static bool IsPrintable(string text, int index) =>
			text[index] == ' ' || CharUnicodeInfo.GetUnicodeCategory(text, index) is not (UnicodeCategory.Control or UnicodeCategory.Format
				or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned or UnicodeCategory.SpaceSeparator
				or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator);

		/// <summary>repr(value) of a float: the shortest digits that read back as it, fixed from 1e-4 up to 1e16 and an exponent outside.</summary>
		public static string Repr(double value)
		{
			if (double.IsNaN(value))
				return "nan";
			if (double.IsInfinity(value))
				return value > 0 ? "inf" : "-inf";
			var shortest = value.ToString("E16", CultureInfo.InvariantCulture);
			for (var precision = 0; precision <= 16; precision++)
			{
				var candidate = value.ToString("E" + precision.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
				if (double.Parse(candidate, CultureInfo.InvariantCulture).Equals(value))
				{
					shortest = candidate;
					break;
				}
			}
			// d.dddE+xxx: its digits without the point, and the exponent of the first.
			var negative = shortest.StartsWith('-');
			var mantissa = shortest[(negative ? 1 : 0)..shortest.IndexOf('E', StringComparison.Ordinal)].Replace(".", "", StringComparison.Ordinal).TrimEnd('0');
			var exponent = int.Parse(shortest[(shortest.IndexOf('E', StringComparison.Ordinal) + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
			if (mantissa.Length == 0)
				mantissa = "0";
			string text;
			if (exponent < -4 || exponent >= 16)
			{
				var digits = mantissa.Length == 1 ? mantissa : $"{mantissa[0]}.{mantissa[1..]}";
				text = $"{digits}e{(exponent < 0 ? "-" : "+")}{Math.Abs(exponent).ToString("D2", CultureInfo.InvariantCulture)}";
			}
			else if (exponent < 0)
				text = "0." + new string('0', -exponent - 1) + mantissa;
			else if (mantissa.Length <= exponent + 1)
				text = mantissa + new string('0', exponent + 1 - mantissa.Length) + ".0";
			else
				text = $"{mantissa[..(exponent + 1)]}.{mantissa[(exponent + 1)..]}";
			return (negative ? "-" : "") + text;
		}
	}

	static class Script
	{
		// The step's exit code; an uncaught exception is a message on stderr and exit 1, as a Python traceback was.
		public static int Run(Func<TextWriter, TextWriter, int> main)
		{
			var stdout = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { NewLine = "\n" };
			var stderr = new StreamWriter(Console.OpenStandardError(), new UTF8Encoding(false)) { NewLine = "\n", AutoFlush = true };
			try
			{
				return main(stdout, stderr);
			}
			catch (Exception error) when (error is not OutOfMemoryException)
			{
				stderr.Write($"{Py.ErrorName(error) ?? error.GetType().Name}: {error.Message}\n{error.StackTrace}\n");
				return 1;
			}
			finally
			{
				stdout.Flush();
			}
		}

		// The first executable file called name in a folder of path (PATH's form), as execvp finds it but for the folders that aren't
		// absolute, which are skipped: .NET's own lookup tries the program's folder and the current one before PATH, and a step runs from
		// the pull request's checkout, where a file of that name is the PR's. None found throws FileNotFoundException, as starting a missing
		// program did. Kept equal to post_claude_review.cs's Script.Which.
		public static string Which(string name, string? path)
		{
			foreach (var folder in (path ?? "").Split(':'))
			{
				if (!Path.IsPathRooted(folder))
					continue;
				var candidate = Path.Combine(folder, name);
				if (File.Exists(candidate) && (OperatingSystem.IsWindows() || (File.GetUnixFileMode(candidate) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0))
					return candidate;
			}
			throw new FileNotFoundException($"{name} isn't on PATH (only its absolute folders are searched)", name);
		}
	}
}
