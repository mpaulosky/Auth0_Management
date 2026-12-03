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
// it beside the other scripts. A test project that defines BASELINE_TESTS leaves out the top-level statement below. The diff step's Fs
// also calls libc (statx, readlink, opendir), to read file names as bytes as Python's os module does, so that step runs on Linux only,
// as the runner does. Its escapes of the characters Python won't print, and its \d, \w and digit values, follow .NET's Unicode tables.
// Those equal the runner's python3 only while both are the same Unicode version: today 16.0 (.NET 11; ubuntu-26.04's Python 3.14.4),
// with 0 code points differing. A runner whose python3 is older would differ, Python 3.12's 15.0 on 5812 code points. Nothing tests
// this (Q83 c); part E removes the Python.
//
// The steps:
//
//   check                            "Skip a stale head, or a clean merge of main into a reviewed commit": the merge-from-main job's
//                                    skip and stale outputs, after the step's shell has listed the reviewed commits and the runs.
//   resolved [--call-timeout SECONDS]
//                                    "Read the PR's resolved review threads": Claude Review's resolved threads and their decisions.
//   notes [--call-timeout SECONDS]   "Read the author's accepted findings": the PR description's Review notes section, for the prompt.
//   warn                             "Warn when Claude didn't review": a warning for each batch whose Review step didn't answer.
//   diff [--limits NAME=VALUE,...]   "Write the PR's diff": the diff in pieces and batches, INDEX, and the context pieces of whole
//                                    files around the change. --limits sets the Python's constants by name, for the tests only.
//   has STEP                         Exits 0 when this build has STEP, 1 when it doesn't. Until #7's last part, each step keeps its Python
//                                    and runs it when the base's build hasn't the step yet, so the PR that ports a step still reviews.
//
// A usage error exits 2. An uncaught exception is a message on stderr and exit 1, as a Python traceback was.
//
// Text is read as Python read it: a string's lines are str.splitlines()'s, a strip is str.strip()'s (str.isspace()), lower() is
// str.lower()'s, and a regex's \d and \b are Python's (any Unicode decimal digit; a word character is any Unicode letter or number, or
// _), counted in code points. JSON is read as Python's json module reads it, an unpaired surrogate escape as that surrogate, but for
// NaN and Infinity, which it takes and this refuses (JSONDecodeError): neither GitHub's API nor Claude Code writes them.
using System.Collections.Frozen;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

using Microsoft.Win32.SafeHandles;

#if !BASELINE_TESTS
return Baseline.ReviewSteps.Script.Run((stdout, stderr) =>
		Baseline.ReviewSteps.Steps.Run(args, Environment.GetEnvironmentVariable, stdout, stderr));
#endif

namespace Baseline.ReviewSteps
{
	static class Steps
	{
		const string Usage = "usage: claude_review_steps.dll {check | resolved [--call-timeout SECONDS] | notes [--call-timeout SECONDS] | warn | diff [--limits NAME=VALUE,...] | has STEP}";

		/// <summary>The steps this build has, for has.</summary>
		public static readonly string[] Names = ["check", "resolved", "notes", "warn", "diff"];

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
				case ["diff"]:
					return Diff.Run(env, stdout, DiffLimits.Default);
				case ["diff", "--limits", var spec] when DiffLimits.Parse(spec) is { } limits:
					return Diff.Run(env, stdout, limits);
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
		/// UnicodeDecodeError; then a failed gh: CalledProcessError. A gh that doesn't start throws, uncaught (Script.Start).
		/// </summary>
		public static string Run(IReadOnlyList<string> args, TimeSpan timeout)
		{
			var start = new ProcessStartInfo
			{
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
			};
			foreach (var arg in args)
				start.ArgumentList.Add(arg);
			using var run = Script.Start(start, "gh", Environment.GetEnvironmentVariable("PATH"));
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

	// git, as the check step's subprocess.run(["git", ...]) ran it: from PATH (Script.Start), in the current folder, stdin inherited.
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
			using var run = Started(start);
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
			using var run = Started(Start(args));
			run.WaitForExit();
			return run.ExitCode;
		}

		static ProcessStartInfo Start(IReadOnlyList<string> args)
		{
			var start = new ProcessStartInfo { UseShellExecute = false };
			foreach (var arg in args)
				start.ArgumentList.Add(arg);
			return start;
		}

		static Process Started(ProcessStartInfo start) => Script.Start(start, "git", Environment.GetEnvironmentVariable("PATH"));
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

		// Starts start as the program name from a folder of path (PATH's form), as Python's subprocess starts one (CPython's
		// Modules/_posixsubprocess.c, child_exec): each folder's in turn, going on past every one that fails to start, and when none
		// starts, throwing the first failure that isn't ENOENT or ENOTDIR, or else the last (a Win32Exception of its errno). Folders that
		// aren't absolute are skipped: .NET's own lookup tries the program's folder and the current one before PATH, and a step runs from
		// the pull request's checkout, where a file of that name is the PR's. With no absolute folder: FileNotFoundException.
		public static Process Start(ProcessStartInfo start, string name, string? path)
		{
			Win32Exception? first = null, last = null;
			foreach (var folder in (path ?? "").Split(':'))
			{
				if (!Path.IsPathRooted(folder))
					continue;
				start.FileName = Path.Combine(folder, name);
				try
				{
					return Process.Start(start)!;
				}
				catch (Win32Exception error)
				{
					last = error;
					if (first is null && error.NativeErrorCode is not (Enoent or Enotdir))
						first = error;
				}
			}
			throw first ?? last ?? (Exception)new FileNotFoundException($"{name} isn't on PATH (only its absolute folders are searched)", name);
		}

		const int Enoent = 2, Enotdir = 20;
	}
	// The diff step's limits: its Python's constants, by their names there. A test sets them, as it sets the Python's, through --limits
	// (tests/Workflows.Tests/ClaudeReview/DiffStep.cs's WithLimits); the workflow never passes it, so the step runs at these.
	sealed class DiffLimits
	{
		/// <summary>The limits --limits can set: every constant of the Python's but the two derived from MAX_PIECE_BYTES.</summary>
		public static readonly string[] Names = [
			"MAX_PIECE_BYTES", "MAX_PIECE_LINES", "MAX_READ_PIECES", "MAX_READ_BYTES", "MAX_BATCHES", "MAX_CONTEXT_PIECES", "MAX_CONTEXT_BYTES",
			"MAX_TOTAL_BYTES", "MAX_CHANGED_FILE_BYTES", "MAX_CONTEXT_USERS", "USERS_TIMEOUT",
		];

		/// <summary>The step's limits. A test holds each to the Python's constant of its name (DiffLimitsTests).</summary>
		public static readonly DiffLimits Default = new(new Dictionary<string, int>(StringComparer.Ordinal)
		{
			["MAX_PIECE_BYTES"] = 40_000, // about 10,000 tokens of code; a Read returns up to 25,000
			["MAX_PIECE_LINES"] = 1_500, // a Read returns up to 2,000
			["MAX_READ_PIECES"] = 8, // diff pieces in one batch, the most one review reads
			["MAX_READ_BYTES"] = 300_000, // about 80,000 tokens a batch, leaving room for the source files
			["MAX_BATCHES"] = Warn.MaxBatches, // one review each: the Review steps, one per batch
			["MAX_CONTEXT_PIECES"] = 10,
			["MAX_CONTEXT_BYTES"] = 240_000,
			["MAX_TOTAL_BYTES"] = 480_000, // about 130,000 tokens
			["MAX_CHANGED_FILE_BYTES"] = 120_000, // a bigger changed file shows only in the diff
			["MAX_CONTEXT_USERS"] = 8, // a changed file named by more files than this has too common a name to follow
			["USERS_TIMEOUT"] = 120, // seconds for the one git grep that finds every changed file's users
		});

		readonly Dictionary<string, int> values;

		DiffLimits(Dictionary<string, int> values) => this.values = values;

		public int this[string name] => values[name];

		public int PieceBytes => values["MAX_PIECE_BYTES"];
		public int PieceLines => values["MAX_PIECE_LINES"];
		public int ReadPieces => values["MAX_READ_PIECES"];
		public int ReadBytes => values["MAX_READ_BYTES"];
		public int Batches => values["MAX_BATCHES"];
		public int ContextPieces => values["MAX_CONTEXT_PIECES"];
		public int ContextBytes => values["MAX_CONTEXT_BYTES"];
		public int TotalBytes => values["MAX_TOTAL_BYTES"];
		public int ChangedFileBytes => values["MAX_CHANGED_FILE_BYTES"];
		public int ContextUsers => values["MAX_CONTEXT_USERS"];
		public int UsersTimeout => values["USERS_TIMEOUT"];

		/// <summary>MAX_RELATED_FILE_BYTES: an unchanged file around the change is one piece at most.</summary>
		public int RelatedFileBytes => PieceBytes;

		/// <summary>LONG_LINE: a diff line longer than this is cut into chunks, and a context line is cut short.</summary>
		public int LongLine => PieceBytes / 4;

		/// <summary>
		/// The defaults with each NAME=VALUE of spec (a comma between them) set, or null for a spec that isn't that, or names a limit twice.
		/// </summary>
		public static DiffLimits? Parse(string spec)
		{
			var values = new Dictionary<string, int>(Default.values, StringComparer.Ordinal);
			var set = new HashSet<string>(StringComparer.Ordinal);
			foreach (var item in spec.Split(','))
			{
				var at = item.IndexOf('=', StringComparison.Ordinal);
				if (at < 0 || !Names.Contains(item[..at], StringComparer.Ordinal) || !set.Add(item[..at])
					|| !int.TryParse(item[(at + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var value))
					return null;
				values[item[..at]] = value;
			}
			return new DiffLimits(values);
		}
	}

	// "Write the PR's diff": the PR's diff, which the step's shell has written to RUNNER_TEMP/claude-review/pr.diff, cut into pieces
	// within the Read tool's limits, the pieces into batches (one review each), and the whole files around the change into context
	// pieces, with INDEX listing them and the step's outputs naming them. See the comment above the step in claude-review.yml.
	//
	// The diff is bytes, held here as Latin-1 strings (a char per byte), so its lines are cut and counted as the Python's bytes were.
	// A pinned action's files are read from the runner's _actions by their names' bytes (Fs), as Python's os module reads them.
	static class Diff
	{
		static readonly Encoding Latin1 = Encoding.Latin1;

		// bytes.decode("utf-8", "replace"): .NET's replacement is Python's, a U+FFFD for each maximal invalid subpart.
		static readonly UTF8Encoding Replacing = new(false, false);

		// In the order the prompt asks for them.
		static readonly string[] Kinds = ["workflow", "script", "source", "test", "docs", "deleted"];

		// Starts a long line's later chunk: no line of its own, like git's "\ No newline".
		const string Continued = "\\~ ";

		// A word character as Python's re has it: a letter or a number of any script, or _.
		const string Word = @"\p{L}\p{N}_";

		// Not whitespace as Python's re has it, which counts U+001C to U+001F as whitespace too.
		const string NotSpace = @"[^\s\x1c-\x1f]";

		// In a pinned action's source, the code that decides whether it runs for an event or actor.
		static readonly Regex Gatekeeping = new(@"(validat|permission|authoriz|actor|trigger|token)[^/]*\.(ts|js|mjs|cjs|py|sh)$", RegexOptions.CultureInvariant);
		static readonly Regex NotSource = new(@"(^|/)(\.git|node_modules|dist|lib|tests?|__tests__|examples?)(/|$)|\.(test|spec)\.|\.d\.ts$", RegexOptions.CultureInvariant);

		// No segment is "." or "..", so the action stays inside _actions. Matched on Viewed text, where a character outside the BMP is one.
		const string Segment = $@"(?!\.\.?(?![{Word}.-]))[{Word}.-]+";
		static readonly Regex Uses = new($@"^[ \t]*(?:-[ \t]*)?uses:[\s\x1c-\x1f]*['""]?({Segment})/({Segment})((?:/{Segment})*)@({Segment})",
			RegexOptions.Multiline | RegexOptions.CultureInvariant);
		static readonly Regex BlockIndicator = new(@"\A[|>][-+]?([1-9]?)[-+]?\z", RegexOptions.CultureInvariant);

		static readonly FrozenSet<string> CopilotExcludedNames = FrozenSet.ToFrozenSet([
			".gitignore", "package-lock.json", "yarn.lock", "jest.config.js", "next.config.js", "tailwind.config.js",
			"tsconfig.json", "requirements.txt", "Pipfile.lock", "Gemfile.lock", "composer.lock", "Cargo.lock",
			"go.sum", "paket.lock", "pubspec.lock", "stack.yaml", "elm.json", "Project.toml", "Manifest.toml",
			"renv.lock", "build.sbt", "Package.resolved", "deps.edn", "build.gradle", "mix.lock", "build.gradle.kts",
			"cpanfile", "Podfile.lock", "conanfile.txt", "info.rkt", "rockspec", "opam", "rebar.config", "nimble",
			"shard.yml", "dub.json", "dub.sdl", "GPR", "Mason.toml", "fpm.toml", "pack.pl", "baseline.st",
			"PacletInfo.m", "info.ss", "Jpkg", "box.json", "GNAVI.xml",
		], StringComparer.Ordinal);
		static readonly Regex[] Excluded = [.. ((string[])[
			"**/*.svg", "**/*.log", "**/*.lock", "**/go.sum", "**/*.ipynb.raw.html", "**/dist/**/*",
			"**/node_modules/**/*", "**/*.min.js", "**/*.d.ts", "**/coverage/**/*", "**/*.bundle.js", "**/*.map",
			"**/out/**/*", "**/vendor/**/*", "**/generated/**/*", "**/generated-sources/**/*", "**/bin/**/*",
		]).Select(GlobRegex)];
		static readonly Regex[] Included = [.. ((string[])["**/bin/**/*.rs", "**/hybris/bin/custom/**"]).Select(GlobRegex)];

		// Matched against a line as git-lfs reads one, on its Py.View.
		static readonly Regex LfsOid = new(@"\Aoid sha256:[A-Za-z0-9]{64}", RegexOptions.CultureInvariant);
		static readonly Regex LfsLine = new($@"\A(version {NotSpace}+|ext-\d+-[{Word}]+ sha256:[A-Za-z0-9]{{64}}{NotSpace}*|oid sha256:[A-Za-z0-9]{{64}}{NotSpace}*"
			+ @"|size \d+)\z", RegexOptions.CultureInvariant);
		static readonly Regex LfsVersion = new(@"\Aversion (https://git-lfs\.github\.com/spec/"
			+ @"|https://hawser\.github\.com/spec/v1|http://git-media\.io/v/2)", RegexOptions.CultureInvariant);
		static readonly Regex[] Data = [.. ((string[])[
			"**/*.log", "**/*.map", "**/*.svg", "**/coverage/**/lcov.info",
			"**/coverage/**/*.lcov", "**/coverage/**/coverage-final.json",
			"**/coverage/**/coverage-summary.json", "**/coverage/**/clover.xml",
			"**/coverage/**/cobertura*.xml", "**/coverage/**/coverage.xml",
		]).Select(GlobRegex)];
		static readonly FrozenSet<string> Media = FrozenSet.ToFrozenSet([
			"png", "jpg", "jpeg", "gif", "webp", "bmp", "ico", "tif", "tiff", "avif", "heic", "psd",
			"woff", "woff2", "ttf", "otf", "eot", "mp3", "wav", "ogg", "flac", "m4a", "mp4", "webm", "mov", "pdf",
		], StringComparer.Ordinal);
		static readonly Regex Workflow = new(@"^\.github/(workflows|actions)/|(^|/)action\.ya?ml$", RegexOptions.CultureInvariant);
		static readonly Regex Test = new(@"(^|/)(tests?|__tests__|spec)/|(^|/)test_[^/]*$|[._-](test|spec)\.[^/]+$|tests?\.cs$", RegexOptions.CultureInvariant);
		static readonly Regex Docs = new(@"(^|/)docs?/|\.(md|mdx|markdown|rst|txt|adoc)$|(^|/)(license|notice|changelog)[^/]*$", RegexOptions.CultureInvariant);
		static readonly Regex ScriptPath = new(@"^\.github/|(^|/)\.?(git)?hooks/|(^|/)\.husky/|\.(sh|bash|ps1|psm1)$|(^|/)(makefile|dockerfile)$", RegexOptions.CultureInvariant);
		// The unchanged files worth following from a change: workflows, scripts, tests and code, not config or data.
		static readonly Regex Code = new(@"\.(py|js|mjs|cjs|ts|tsx|jsx|cs|fs|vb|razor|cshtml|go|rs|java|kt|rb|php|swift|c|h|cpp|hpp)$", RegexOptions.CultureInvariant);
		// On bytes (Latin-1 text), so \d is [0-9] and \S is ASCII's.
		static readonly Regex Hunk = new(@"\A@@ -([0-9]+)(?:,[0-9]+)? \+([0-9]+)(?:,[0-9]+)? @@", RegexOptions.CultureInvariant);
		static readonly Regex Mode = new(@"\A(new file mode|index [^ \t\n\r\f\v]+) ([0-9]+)$", RegexOptions.CultureInvariant);
		// On text, so \d is any decimal digit.
		static readonly Regex TextHunk = new(@"\A@@ -(\d+)(?:,\d+)? \+(\d+)", RegexOptions.CultureInvariant);
		static readonly Regex Leading = new(@"\A(?:\.{0,2}/)+", RegexOptions.CultureInvariant);
		static readonly Regex ActionYml = new(@"/action\.ya?ml$", RegexOptions.CultureInvariant);
		static readonly Regex Comment = new(@"[ \t]#", RegexOptions.CultureInvariant);
		static readonly Regex Token = new(@"[^ \t]+", RegexOptions.CultureInvariant);

		/// <summary>A glob as Copilot's list writes it, as a regex over the whole path: ** spans directories, * doesn't.</summary>
		static Regex GlobRegex(string glob) =>
			new(@"\A" + Regex.Replace(glob, @"\*\*/|\*\*|\*|[^*]+", match => match.Value switch
			{
				"**/" => "(?:.*/)?",
				"**" => ".*",
				"*" => "[^/]*",
				var text => Regex.Escape(text),
			}) + @"\z", RegexOptions.CultureInvariant);

		/// <summary>A changed file's body line: its bytes, the old and new line numbers it's at, and its kind (its first byte, "@" or "~").</summary>
		readonly record struct BodyLine(string Line, long Old, long New, char Kind);

		sealed record FileDiff(List<string> Header, List<BodyLine> Body);

		sealed record Part(string Content, string Kind, string Path);

		sealed class Piece
		{
			public StringBuilder Content { get; } = new();
			public int Newlines { get; set; }
			public List<string> Kinds { get; } = [];
			public List<Part> Parts { get; } = [];
			public string Name { get; set; } = "";
			public int Lines { get; set; }
		}

		sealed class Batch
		{
			public List<int> Pieces { get; } = [];
			public long Size { get; set; }
		}

		static string Unquoted(string path) =>
			Py.Length(path) > 1 && path[0] == '"' && path[^1] == '"' ? path[1..^1] : path;

		static string Basename(string path) => path[(path.LastIndexOf('/') + 1)..];

		/// <summary>Whether Copilot code review leaves out the file at path (as git prints it, quoted when unusual).</summary>
		static bool CopilotExcludes(string path)
		{
			var bare = Unquoted(path);
			if (Included.Any(pattern => pattern.IsMatch(bare)))
				return false;
			return CopilotExcludedNames.Contains(Basename(bare)) || Excluded.Any(pattern => pattern.IsMatch(bare));
		}

		static string Utf8Replaced(string bytes) => Replacing.GetString(Latin1.GetBytes(bytes));

		/// <summary>Why the file holds the merge for a person ("excluded", "binary", "submodule", "symlink" or "lfs"), or null.</summary>
		static string? Held(List<string> header, List<BodyLine> body, string path, bool excluded)
		{
			var bare = Unquoted(path);
			var deleted = header.Any(line => line.StartsWith("deleted file mode", StringComparison.Ordinal));
			var modes = header.Select(line => Mode.Match(line.TrimEnd('\n'))).Where(match => match.Success).Select(match => match.Groups[2].Value).ToList();
			if (!deleted && modes.Contains("160000"))
				return "submodule";
			if (!deleted && modes.Contains("120000"))
				return "symlink";
			if (excluded)
			{
				var data = Data.Any(pattern => pattern.IsMatch(bare)) && !bare.StartsWith(".github/", StringComparison.Ordinal);
				return deleted && data ? null : "excluded";
			}
			if (deleted)
				return null;
			var name = Basename(bare);
			var media = name.Contains('.', StringComparison.Ordinal) && Media.Contains(Py.Lower(name[(name.LastIndexOf('.') + 1)..]));
			var shown = body.Where(line => line.Kind is '+' or ' ').Select(line => (Text: Py.Strip(Utf8Replaced(line.Line[1..])), line.New)).ToList();
			var blank = shown.Where(line => line.Text.Length == 0).Select(line => line.New).ToHashSet();
			bool BlankBefore(long number)
			{
				if (number - 1 > blank.Count)
					return false;
				for (long n = 1; n < number; n++)
				{
					if (!blank.Contains(n))
						return false;
				}
				return true;
			}
			if (!media && shown.Any(line => line.Text.Length > 0)
				&& shown.All(line => line.Text.Length == 0 || LfsLine.IsMatch(Py.View(line.Text)))
				&& shown.Any(line => LfsOid.IsMatch(Py.View(line.Text)) || LfsVersion.IsMatch(Py.View(line.Text)) && BlankBefore(line.New)))
				return "lfs";
			var shownBinary = header.Any(line => line.StartsWith("Binary files ", StringComparison.Ordinal) || line.StartsWith("GIT binary patch", StringComparison.Ordinal));
			return shownBinary && !media ? "binary" : null;
		}

		/// <summary>line, cut into pieces of at most LONG_LINE bytes at UTF-8 character starts, each ending in a newline.</summary>
		static IEnumerable<string> Chunks(string line, int longLine)
		{
			var start = 0;
			while (true)
			{
				var end = start + longLine;
				while (start < end && end < line.Length && line[end] >= 0x80 && line[end] < 0xC0)
					end--;
				if (end <= start)
					end = start + longLine;
				var chunk = line[start..Math.Min(end, line.Length)];
				yield return chunk.EndsWith('\n') ? chunk : chunk + "\n";
				start = end;
				if (start >= line.Length)
					yield break;
			}
		}

		/// <summary>Each changed file's (header lines, body lines), in diff order.</summary>
		static List<FileDiff> FilesIn(string text, int longLine)
		{
			var files = new List<FileDiff>();
			long old = 0, @new = 0;
			for (var start = 0; start < text.Length;)
			{
				var newline = text.IndexOf('\n', start);
				var end = newline < 0 ? text.Length : newline + 1;
				var line = text[start..end];
				start = end;
				// Every line of a hunk starts with " ", "+", "-" or "\", so this is always a file's header.
				if (line.StartsWith("diff --git ", StringComparison.Ordinal) || files.Count == 0)
					files.Add(new FileDiff([], []));
				var (header, body) = files[^1];
				if (line.StartsWith("@@", StringComparison.Ordinal))
				{
					var match = Hunk.Match(line);
					if (match.Success)
						(old, @new) = (long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), long.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
					body.Add(new BodyLine(line, old, @new, '@'));
				}
				else if (body.Count == 0)
					header.Add(line);
				else
				{
					var oldSide = line[0] is ' ' or '-' ? 1 : 0;
					var newSide = line[0] is ' ' or '+' ? 1 : 0;
					var index = 0;
					foreach (var chunk in Chunks(line, longLine))
					{
						body.Add(index == 0 ? new BodyLine(chunk, old, @new, line[0])
							: new BodyLine(Continued + chunk, old + oldSide, @new + newSide, '~'));
						index++;
					}
					old += oldSide;
					@new += newSide;
				}
			}
			return files;
		}

		sealed class Building
		{
			public List<string> Lines { get; } = [];
			public long Size { get; set; }
			public long Count { get; set; }
			public bool HasBody { get; set; }
		}

		/// <summary>The file's diff as parts within MAX_PIECE_BYTES and MAX_PIECE_LINES, each starting with its header.</summary>
		static List<string> PartsOf(List<string> header, List<BodyLine> body, DiffLimits limits)
		{
			long head = header.Sum(line => (long)line.Length);
			var parts = new List<Building>();
			Building? part = null;
			Building Fresh()
			{
				var made = new Building { Size = head, Count = header.Count };
				made.Lines.AddRange(header);
				parts.Add(made);
				return made;
			}
			for (var index = 0; index < body.Count; index++)
			{
				var (line, old, @new, kind) = body[index];
				var fresh = part is null || !part.HasBody;
				if (!fresh)
				{
					bool Fits(long size, long count) => part!.Size + size <= limits.PieceBytes && part.Count + count <= limits.PieceLines;
					int end = 0;
					long hunk = 0;
					if (kind == '@')
					{
						end = index + 1;
						while (end < body.Count && body[end].Kind != '@')
							end++;
						for (var i = index; i < end; i++)
							hunk += body[i].Line.Length;
					}
					if (kind == '@' && !Fits(hunk, end - index) && head + hunk <= limits.PieceBytes && header.Count + end - index <= limits.PieceLines)
						part = null; // a whole hunk that fits a part of its own starts one
					else if (!Fits(line.Length, 1))
					{
						part = null;
						if (kind != '@')
						{
							part = Fresh();
							var resumed = $"@@ -{old.ToString(CultureInfo.InvariantCulture)} +{@new.ToString(CultureInfo.InvariantCulture)} @@ (continued)\n";
							part.Lines.Add(resumed);
							part.Size += resumed.Length;
							part.Count += 1;
						}
					}
				}
				part ??= Fresh();
				part.Lines.Add(line);
				part.HasBody = true;
				part.Size += line.Length;
				part.Count += 1;
			}
			return parts.Count > 0 ? [.. parts.Select(built => string.Concat(built.Lines))] : [string.Concat(header)];
		}

		/// <summary>name without side (a/ or b/), kept inside its quotes when it's quoted, or null when it has neither.</summary>
		static string? Unprefixed(string name, string side)
		{
			foreach (var (prefix, keep) in ((string, string)[])[(side, ""), ("\"" + side, "\"")])
			{
				if (name.StartsWith(prefix, StringComparison.Ordinal))
					return keep + name[prefix.Length..];
			}
			return null;
		}

		/// <summary>The file's path as git prints it, quoted when unusual (core.quotePath): for INDEX and the kind.</summary>
		static string PathOf(List<string> header)
		{
			var named = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (var raw in header)
			{
				// Git ends a ---/+++ path that holds a space with a tab.
				var line = raw.TrimEnd('\n');
				if (line.StartsWith("--- ", StringComparison.Ordinal) || line.StartsWith("+++ ", StringComparison.Ordinal))
					line = line.TrimEnd('\t');
				foreach (var (prefix, side) in ((string, string)[])[("+++ ", "b/"), ("rename to ", ""), ("copy to ", ""), ("--- ", "a/")])
				{
					if (line.StartsWith(prefix, StringComparison.Ordinal) && line != prefix + "/dev/null"
						&& Unprefixed(line[prefix.Length..], side) is { Length: > 0 } found)
						named.TryAdd(prefix, found);
				}
			}
			string? name = null;
			foreach (var prefix in (string[])["+++ ", "rename to ", "copy to ", "--- "])
			{
				if (named.TryGetValue(prefix, out name))
					break;
			}
			if (name is null && header.Count > 0)
			{
				// Binary or mode-only: only the diff --git line names it, twice, so the second half is the path.
				var line = header[0].TrimEnd('\n');
				var both = line.Length > "diff --git ".Length ? line["diff --git ".Length..] : "";
				var half = both.Length / 2;
				var (first, second) = (both[..half], both[Math.Min(half + 1, both.Length)..]);
				name = both.Length % 2 == 1 && both[half] == ' ' && Unprefixed(first, "a/") == Unprefixed(second, "b/")
					? Unprefixed(second, "b/") : both;
			}
			// Git quotes control characters; escape any left all the same, so each path stays on one line.
			var shown = Py.Printable(Fs.Decode(Latin1.GetBytes(name ?? ""), b => $"\\x{b:x2}"));
			return shown.Length > 0 ? shown : "(no path)";
		}

		static string KindOf(List<string> header, string path)
		{
			var bare = Py.Lower(path.Trim('"'));
			if (header.Any(line => line.StartsWith("deleted file mode", StringComparison.Ordinal)))
				return "deleted";
			foreach (var (kind, pattern) in ((string, Regex)[])[("workflow", Workflow), ("test", Test), ("docs", Docs), ("script", ScriptPath)])
			{
				if (pattern.IsMatch(bare))
					return kind;
			}
			return "source";
		}

		static int Rank(string path) => Array.IndexOf(Kinds, KindOf([], path));

		static int Newlines(string text) => text.AsSpan().Count('\n');

		static string Name(int index, string suffix) => (index + 1).ToString("D3", CultureInfo.InvariantCulture) + suffix;

		public static int Run(Func<string, string?> env, TextWriter stdout, DiffLimits limits)
		{
			var temp = Fs.Join(Py.Environ(env, "RUNNER_TEMP"), "claude-review");
			var folder = Fs.Join(temp, "diff");
			Directory.CreateDirectory(folder);
			var files = FilesIn(Latin1.GetString(File.ReadAllBytes(Fs.Join(temp, "pr.diff"))), limits.LongLine);
			// Each reviewed file's parts, in read order: by kind, then in diff order. Files Copilot excludes go in no piece. Files no one
			// reads here hold the merge.
			var parts = new List<Part>();
			var excluded = new List<string>();
			var holding = new List<(string Reason, string Path)>();
			foreach (var (header, body) in files.Select((file, number) => (file, number))
				.OrderBy(item => Array.IndexOf(Kinds, KindOf(item.file.Header, PathOf(item.file.Header)))).ThenBy(item => item.number).Select(item => item.file))
			{
				var path = PathOf(header);
				if (Held(header, body, path, CopilotExcludes(path)) is { } reason)
					holding.Add((reason, path));
				if (CopilotExcludes(path))
				{
					excluded.Add(path);
					continue;
				}
				var split = PartsOf(header, body, limits);
				for (var number = 1; number <= split.Count; number++)
					parts.Add(new Part(split[number - 1], KindOf(header, path),
						path + (split.Count > 1 ? $" (part {number.ToString(CultureInfo.InvariantCulture)} of {split.Count.ToString(CultureInfo.InvariantCulture)})" : "")));
			}
			// Whole parts packed into pieces within the limits.
			var pieces = new List<Piece>();
			foreach (var part in parts)
			{
				var piece = pieces.Count > 0 ? pieces[^1] : null;
				var newlines = Newlines(part.Content);
				if (piece is null || piece.Content.Length + part.Content.Length > limits.PieceBytes || piece.Newlines + newlines > limits.PieceLines)
				{
					piece = new Piece();
					pieces.Add(piece);
				}
				piece.Content.Append(part.Content);
				piece.Newlines += newlines;
				piece.Parts.Add(part);
				if (!piece.Kinds.Contains(part.Kind))
					piece.Kinds.Add(part.Kind);
			}
			// Pieces in batches, one review each: consecutive pieces within MAX_READ_PIECES and MAX_READ_BYTES, at most MAX_BATCHES
			// batches. From the first piece past the last batch on, none is read, so the unread pieces are the tail.
			var batches = new List<Batch>();
			var read = new HashSet<int>();
			var full = false;
			for (var index = 0; index < pieces.Count; index++)
			{
				var piece = pieces[index];
				piece.Name = Name(index, ".diff");
				piece.Lines = piece.Newlines;
				File.WriteAllBytes(Fs.Join(folder, piece.Name), Latin1.GetBytes(piece.Content.ToString()));
				var batch = batches.Count > 0 ? batches[^1] : null;
				if (!full && (batch is null || batch.Pieces.Count >= limits.ReadPieces || batch.Size + piece.Content.Length > limits.ReadBytes))
				{
					if (batches.Count >= limits.Batches)
						full = true;
					else
					{
						batch = new Batch();
						batches.Add(batch);
					}
				}
				if (full)
					continue;
				batch!.Pieces.Add(index);
				batch.Size += piece.Content.Length;
				read.Add(index);
			}
			var batchOf = new Dictionary<int, int>();
			for (var number = 1; number <= batches.Count; number++)
				foreach (var index in batches[number - 1].Pieces)
					batchOf[index] = number;
			// Each review reads one batch and every context piece, so the context fits beside the biggest batch.
			var size = batches.Count > 0 ? batches.Max(batch => batch.Size) : 0;

			var index_ = new StringBuilder();
			if (files.Count == 0)
				index_.Append("The diff is empty.\n");
			else
				index_.Append($"The PR's diff of {files.Count.ToString(CultureInfo.InvariantCulture)} file(s) in {pieces.Count.ToString(CultureInfo.InvariantCulture)} piece(s). For each piece: its name, lines, "
					+ "and whether the prompt asks you to read it; then, indented, each file's diff it holds, by kind "
					+ "and path as git prints it (quoted when unusual). Files Copilot code review excludes come next, "
					+ "in no piece; last, "
					+ "under held, the files that hold the merge for a person.\n");
			for (var index = 0; index < pieces.Count; index++)
			{
				var piece = pieces[index];
				var status = !batchOf.TryGetValue(index, out var inBatch) ? "not read"
					: batches.Count > 1 ? $"read in batch {inBatch.ToString(CultureInfo.InvariantCulture)} of {batches.Count.ToString(CultureInfo.InvariantCulture)}" : "read";
				index_.Append(CultureInfo.InvariantCulture, $"{piece.Name}\t{piece.Lines} lines\t{status}\n");
				foreach (var part in piece.Parts)
					index_.Append(CultureInfo.InvariantCulture, $"\t{part.Kind}\t{part.Path}\n");
			}
			if (excluded.Count > 0)
			{
				index_.Append("excluded (Copilot doesn't review these)\n");
				foreach (var path in excluded)
					index_.Append(CultureInfo.InvariantCulture, $"\texcluded\t{path}\n");
			}
			if (holding.Count > 0)
			{
				index_.Append("held\t(nobody reads these here, so they hold the merge for a person)\n");
				foreach (var (reason, path) in holding)
					index_.Append(CultureInfo.InvariantCulture, $"\t{reason}\t{path}\n");
			}
			File.WriteAllBytes(Fs.Join(folder, "INDEX"), Py.Utf8.GetBytes(index_.ToString()));

			// Context: whole files at the head, packed into pieces like the diff's, within what's left of the read budget after the diff.
			var contextFolder = Fs.Join(temp, "context");
			Directory.CreateDirectory(contextFolder);
			var context = new List<string>();
			long contextSize = 0;
			var leftOut = 0;
			var budget = Math.Min(limits.ContextBytes, limits.TotalBytes - size);
			var candidates = files.Count > 0 ? new Context(env, stdout, limits).Files(env("BASE_SHA") ?? "", env("HEAD_SHA") ?? "") : [];
			foreach (var (path, why, load) in candidates)
			{
				string? content;
				try
				{
					content = load();
				}
				catch (Exception error) when (Fs.IsOsError(error))
				{
					content = null;
				}
				if (content is null || content.Contains('\0', StringComparison.Ordinal) || content.StartsWith("version https://git-lfs", StringComparison.Ordinal))
				{
					leftOut++;
					continue;
				}
				var fileParts = Numbered(path, why, content, limits);
				// The file goes in whole or not at all.
				var packed = new List<string>(context);
				foreach (var contentPart in fileParts)
				{
					if (packed.Count == 0 || packed[^1].Length + contentPart.Length > limits.PieceBytes
						|| Newlines(packed[^1]) + Newlines(contentPart) > limits.PieceLines)
						packed.Add("");
					packed[^1] += contentPart;
				}
				var fileSize = fileParts.Sum(part => (long)part.Length);
				if (contextSize + fileSize > budget || packed.Count > limits.ContextPieces)
				{
					leftOut++;
					continue;
				}
				context = packed;
				contextSize += fileSize;
			}
			var contextListed = new List<string>();
			for (var index = 0; index < context.Count; index++)
			{
				var name = Name(index, ".txt");
				File.WriteAllBytes(Fs.Join(contextFolder, name), Latin1.GetBytes(context[index]));
				contextListed.Add($"- {Fs.Join(contextFolder, name)} ({Newlines(context[index]).ToString(CultureInfo.InvariantCulture)} lines)");
			}
			var contextText = contextListed.Count > 0 ? string.Join("\n", contextListed) : "(none)";
			stdout.Write($"Wrote {context.Count.ToString(CultureInfo.InvariantCulture)} context piece(s) of whole files ({contextSize.ToString(CultureInfo.InvariantCulture)} bytes); left out {leftOut.ToString(CultureInfo.InvariantCulture)} file(s).\n");

			static string Described(Piece piece) => $"({piece.Lines.ToString(CultureInfo.InvariantCulture)} lines: {string.Join(", ", piece.Kinds)})";

			var unread = pieces.Where((piece, index) => !read.Contains(index)).Select(piece => $"{piece.Name} {Described(piece)}").ToList();
			// The answer check adds a finding outside the diff for pieces past the last batch, so the review holds the merge.
			var skipped = string.Join(" ", pieces.Where((piece, index) => !read.Contains(index)).Select(piece => piece.Name));
			// Each batch's own outputs, every batch up to MAX_BATCHES, empty past the last, so no Review step reads an output that isn't there.
			var outputs = new List<(string Name, string Value)>();
			for (var number = 1; number <= limits.Batches; number++)
			{
				var batch = number <= batches.Count ? batches[number - 1].Pieces : [];
				string text;
				if (batch.Count > 0)
					text = string.Join("\n", batch.Select(index => $"- {Fs.Join(folder, pieces[index].Name)} {Described(pieces[index])}"));
				else if (number > 1)
					text = "";
				else if (excluded.Count > 0)
					text = "(none: every changed file is one Copilot code review excludes)";
				else
					text = "(none: the diff is empty)";
				if (unread.Count > 0 && number == 1)
					text += $"\nNot asked for (past what {limits.Batches.ToString(CultureInfo.InvariantCulture)} reviews can read): " + string.Join(", ", unread) + ".";
				var note = batch.Count > 0 && batches.Count > 1
					? $"This review reads batch {number.ToString(CultureInfo.InvariantCulture)} of {batches.Count.ToString(CultureInfo.InvariantCulture)}. The diff is too big for one review, so its "
						+ $"pieces are read in {batches.Count.ToString(CultureInfo.InvariantCulture)} batches, each by a review of its own, and the answers are "
						+ "posted together as one review. Review the pieces of your batch; INDEX lists every batch's "
						+ "pieces. Report a problem in a file of another batch only when your pieces or the context "
						+ "pieces show it, and keep your changes and files to your batch's files."
					: "";
				outputs.Add(($"pieces_{number.ToString(CultureInfo.InvariantCulture)}", text));
				outputs.Add(($"listed_{number.ToString(CultureInfo.InvariantCulture)}", string.Join(" ", batch.Select(index => pieces[index].Name))));
				outputs.Add(($"note_{number.ToString(CultureInfo.InvariantCulture)}", note));
			}
			stdout.Write($"Split the diff of {files.Count.ToString(CultureInfo.InvariantCulture)} file(s) into {pieces.Count.ToString(CultureInfo.InvariantCulture)} piece(s), leaving out {excluded.Count.ToString(CultureInfo.InvariantCulture)} file(s) "
				+ $"Copilot code review excludes; {batches.Count.ToString(CultureInfo.InvariantCulture)} "
				+ $"review(s) read {read.Count.ToString(CultureInfo.InvariantCulture)} of them (at most {size.ToString(CultureInfo.InvariantCulture)} bytes in one).\n");
			if (holding.Count > 0)
				stdout.Write($"::warning::{holding.Count.ToString(CultureInfo.InvariantCulture)} changed file(s) are excluded code, binaries, submodule bumps, symlinks or LFS "
					+ "pointers, so nobody reads them here and the review holds the merge for a person (the answer "
					+ "check's log lists them).\n");
			if (skipped.Length > 0)
				stdout.Write($"::warning::The diff is past what {limits.Batches.ToString(CultureInfo.InvariantCulture)} reviews read; pieces {skipped} aren't asked for, so "
					+ "the review holds the merge for a person to review them (the answer check's log lists their files).\n");
			var delimiter = $"EOF_{Py.RandomHex(8)}";
			var written = new StringBuilder();
			foreach (var (name, value) in outputs)
				written.Append(CultureInfo.InvariantCulture, $"{name}<<{delimiter}\n{value}\n{delimiter}\n");
			written.Append(CultureInfo.InvariantCulture, $"batches={batches.Count}\n");
			written.Append(CultureInfo.InvariantCulture, $"skipped={skipped}\n");
			written.Append(CultureInfo.InvariantCulture, $"held={holding.Count}\n");
			written.Append(CultureInfo.InvariantCulture, $"context<<{delimiter}\n{contextText}\n{delimiter}\n");
			Py.Append(Py.Environ(env, "GITHUB_OUTPUT"), written.ToString());
			return 0;
		}

		/// <summary>The file as context parts within the piece limits, each line after its line number in the file (Latin-1 text).</summary>
		static List<string> Numbered(string path, string why, string content, DiffLimits limits)
		{
			static string Encoded(string text) => Latin1.GetString(Py.Utf8.GetBytes(text));
			// Escaped whole, in every part: a why can hold another file's path, and a path can hold a newline.
			var shown = Py.Printable(path);
			var parts = new List<string>();
			var part = new StringBuilder(Encoded($"==> {shown} ({Py.Printable(why)}) <==\n"));
			var count = 1;
			// Lines end at \n only, as git and GitHub count them; a lone \r stays inside its line.
			var lines = content.Split('\n');
			var total = lines[^1].Length == 0 ? lines.Length - 1 : lines.Length;
			for (var number = 1; number <= total; number++)
			{
				var line = lines[number - 1];
				if (line.EndsWith('\r'))
					line = line[..^1];
				if (line.Length > limits.LongLine)
					line = line[..limits.LongLine] + " [line cut here]";
				var row = number.ToString(CultureInfo.InvariantCulture).PadLeft(6) + "\t" + line + "\n";
				if (part.Length + row.Length > limits.PieceBytes || count + 1 > limits.PieceLines)
				{
					parts.Add(part.ToString());
					part = new StringBuilder(Encoded($"==> {shown} (continued) <==\n"));
					count = 1;
				}
				part.Append(row);
				count++;
			}
			parts.Add(part.ToString());
			return parts;
		}

		/// <summary>The python's error name for an exception a step's except names in a warning.</summary>
		internal static string ErrorName(Exception error) => error switch
		{
			AggregateException { InnerExceptions.Count: 1 } aggregate => ErrorName(aggregate.InnerExceptions[0]),
			_ when Py.ErrorName(error) is { } name => name,
			Win32Exception start => Fs.OsErrorName(start.NativeErrorCode),
			FileNotFoundException or DirectoryNotFoundException => "FileNotFoundError",
			UnauthorizedAccessException => "PermissionError",
			IOException => "OSError",
			_ => error.GetType().Name,
		};

		// The files around the change, as the Python's context_files and the functions it calls found them.
		internal sealed class Context(Func<string, string?> env, TextWriter stdout, DiffLimits limits)
		{
			/// <summary>git's stdout (Latin-1 text) in the checkout, or null when it fails.</summary>
			static string? GitOut(params string[] args)
			{
				var (code, output) = GitBytes(args, null);
				return code == 0 ? output : null;
			}

			/// <summary>
			/// subprocess.run(["git", "-c", "core.quotePath=false", *args], capture_output=True, timeout=timeout): git's exit code and stdout
			/// (Latin-1 text), stdin inherited. Past the timeout, git and every process under it are killed: TimeoutExpired.
			/// </summary>
			internal static (int Code, string Stdout) GitBytes(string[] args, TimeSpan? timeout)
			{
				var start = new ProcessStartInfo
				{
					RedirectStandardOutput = true,
					RedirectStandardError = true,
					UseShellExecute = false,
				};
				foreach (var arg in (string[])["-c", "core.quotePath=false", .. args])
					start.ArgumentList.Add(arg);
				using var run = Script.Start(start, "git", Environment.GetEnvironmentVariable("PATH"));
				var output = new MemoryStream();
				var done = Task.WhenAll(run.WaitForExitAsync(), run.StandardOutput.BaseStream.CopyToAsync(output),
					run.StandardError.BaseStream.CopyToAsync(Stream.Null));
				if (timeout is { } limit)
				{
					if (!done.Wait(limit))
					{
						try
						{
							run.Kill(entireProcessTree: true);
							run.WaitForExit(TimeSpan.FromSeconds(5));
						}
						catch (Exception error) when (error is InvalidOperationException or Win32Exception)
						{
							// It ended between the timeout and the kill: still a timeout, as subprocess.run's is.
						}
						throw new PyError("TimeoutExpired", $"git {string.Join(' ', args)} timed out after {limit.TotalSeconds} seconds");
					}
				}
				else
					done.Wait();
				return (run.ExitCode, Latin1.GetString(output.ToArray()));
			}

			/// <summary>
			/// The files worth reading whole at the head, in order, as (path, why, reader): the changed ones by kind, with the pinned actions'
			/// gatekeeping source between the changed code and the changed docs, then unchanged ones a changed file names, then unchanged
			/// ones that name a changed file. Only regular text files Copilot reviews, read from git.
			/// </summary>
			public List<(string Path, string Why, Func<string?> Load)> Files(string @base, string head)
			{
				var tree = GitOut("ls-tree", "-r", "-z", "-l", head);
				var changed = GitOut("diff", "--name-only", "-z", "--no-renames", "--diff-filter=AM", $"{@base}...{head}");
				if (tree is null || changed is null)
					return [];
				var blobs = new OrderedDictionary<string, long>(StringComparer.Ordinal);
				foreach (var entry in tree.Split('\0'))
				{
					var tab = entry.IndexOf('\t', StringComparison.Ordinal);
					var (meta, name) = tab < 0 ? (entry, "") : (entry[..tab], entry[(tab + 1)..]);
					var fields = meta.Split([' ', '\t', '\n', '\r', '\v', '\f'], StringSplitOptions.RemoveEmptyEntries);
					var path = Utf8Replaced(name);
					if (fields.Length == 4 && fields[0] is "100644" or "100755" && !CopilotExcludes(path))
						blobs[path] = long.Parse(fields[3], NumberStyles.None, CultureInfo.InvariantCulture);
				}
				var byName = new OrderedDictionary<string, List<string>>(StringComparer.Ordinal);
				foreach (var path in blobs.Keys)
				{
					var name = Basename(path);
					if (!byName.TryGetValue(name, out var paths))
						byName[name] = paths = [];
					paths.Add(path);
				}
				static bool Followed(string path) => KindOf([], path) is "workflow" or "script" or "test"
					|| KindOf([], path) == "source" && Code.IsMatch(Py.Lower(path));
				var edited = changed.Split('\0').Where(name => name.Length > 0).Select(Utf8Replaced).Where(blobs.ContainsKey).OrderBy(Rank).ToList();
				var chosen = new OrderedDictionary<string, string>(StringComparer.Ordinal);
				foreach (var path in edited)
					chosen[path] = "changed in this PR";
				var actions = new List<((string Label, Func<string?> Read) Found, string Why)>();
				var walked = new Dictionary<(string, string, string, string), List<(string Label, Func<string?> Read)>>();
				var names = new List<(string Path, string Why)>();
				var namedBy = new List<(string Path, string Why)>();
				var stems = new List<(string Path, string Stem)>();
				// The files around the change are optional, so no failure finding them fails the step.
				try
				{
					foreach (var path in edited)
					{
						if (KindOf([], path) == "docs")
							continue;
						var text = Utf8Replaced(GitOut("cat-file", "blob", $"{head}:{path}") ?? "");
						if (KindOf([], path) == "workflow" && ChangesMoreThanComments(@base, head, path))
						{
							foreach (var pin in UsesIn(text).Distinct())
							{
								if (walked.ContainsKey(pin))
									continue; // each action once, credited to the first workflow that pins it
								walked[pin] = ActionFiles(pin.Item1, pin.Item2, pin.Item3, pin.Item4);
								actions.AddRange(walked[pin].Select(found => (found, $"source of {pin.Item1}/{pin.Item2}, which {path} pins")));
							}
						}
						foreach (var named in NamedIn(text).Distinct(StringComparer.Ordinal))
						{
							// A leading /, ./ or ../ goes, but not the dot of .github.
							var token = Leading.Replace(named, "", 1);
							List<string> hits = blobs.ContainsKey(token) ? [token]
								: !token.Contains('/', StringComparison.Ordinal) && byName.TryGetValue(token, out var found) ? found : [];
							if (hits.Count == 1 && !chosen.ContainsKey(hits[0]) && Followed(hits[0]))
								names.Add((hits[0], $"named by {path}"));
						}
						// The file's name without its extension, as a whole word. A newline would split it into two patterns.
						var basename = Basename(path);
						var stem = basename.Contains('.', StringComparison.Ordinal) ? basename[..basename.LastIndexOf('.')] : basename;
						if (Py.Length(stem) >= 5 && !stem.Contains('\n', StringComparison.Ordinal))
							stems.Add((path, stem));
					}
					// One grep for all the stems, not one each. Its failure loses the users only, not the actions and names found above.
					OrderedDictionary<string, List<string>> users;
					try
					{
						users = UsersOf(head, [.. stems.Select(item => item.Stem).Distinct(StringComparer.Ordinal)]);
					}
					catch (Exception error) when (error is not OutOfMemoryException)
					{
						stdout.Write($"::warning::Couldn't find the files that name the changed ones ({ErrorName(error)}), so "
							+ "the review leaves them out.\n");
						users = new(StringComparer.Ordinal);
					}
					// A user is credited to a followed changed file before one no one follows.
					foreach (var (path, stem) in stems.OrderBy(item => !Followed(item.Path)))
					{
						var found = (users.TryGetValue(stem, out var all) ? all : []).Where(p => blobs.ContainsKey(p) && p != path && Followed(p)).ToList();
						if (found.Count <= limits.ContextUsers) // more, and the name is too common to say anything
							namedBy.AddRange(found.Select(user => (user, $"names {path}")));
					}
				}
				catch (Exception error) when (error is not OutOfMemoryException)
				{
					stdout.Write($"::warning::Couldn't find the files around the change ({ErrorName(error)}), so the review "
						+ "reads the changed files only.\n");
					actions = [];
					names = [];
					namedBy = [];
				}
				foreach (var (path, why) in names.OrderBy(item => Rank(item.Path)).Concat(namedBy.OrderBy(item => Rank(item.Path))))
					chosen.TryAdd(path, why);
				var entries = chosen.Select(pair => (pair.Key, pair.Value, BlobReader(head, pair.Key,
					pair.Value == "changed in this PR" ? limits.ChangedFileBytes : limits.RelatedFileBytes, blobs))).ToList();
				// A pinned action's gatekeeping code comes after the changed code and tests, and before the changed docs, then its action.yml.
				var seen = new HashSet<string>(StringComparer.Ordinal);
				var ordered = actions.Where(action => seen.Add(action.Found.Label)).Select(action => (action.Found.Label, action.Why, action.Found.Read))
					.OrderBy(item => ActionYml.IsMatch(item.Label)).ToList();
				var code = edited.Count(path => KindOf([], path) != "docs");
				return [.. entries.Take(code), .. ordered, .. entries.Skip(code)];
			}

			static Func<string?> BlobReader(string head, string path, int limit, OrderedDictionary<string, long> blobs) =>
				() => blobs[path] <= limit ? GitOut("cat-file", "blob", $"{head}:{path}") : null;

			/// <summary>
			/// For each stem, the files at head that hold it as a whole word, from one git grep: with -F -w, each -o match is exactly one stem.
			/// The stems go in a temp file, as the Python's NamedTemporaryFile. Throws on a failed or timed-out grep.
			/// </summary>
			OrderedDictionary<string, List<string>> UsersOf(string head, List<string> stems)
			{
				var users = new OrderedDictionary<string, OrderedDictionary<string, bool>>(StringComparer.Ordinal);
				if (stems.Count == 0)
					return new(StringComparer.Ordinal);
				(int Code, string Stdout) done;
				// Written through the handle that created it, and open while git reads it, as NamedTemporaryFile's is: never reopened by name.
				var patterns = TempFile(".stems");
				try
				{
					patterns.Write(Py.Utf8.GetBytes(string.Concat(stems.Select(stem => stem + "\n"))));
					patterns.Flush();
					done = GitBytes(["grep", "-a", "-o", "-z", "-w", "-F", "-f", patterns.Name, "--no-line-number", "--no-column", "--no-color", head, "--"],
						TimeSpan.FromSeconds(limits.UsersTimeout));
				}
				finally
				{
					patterns.Dispose();
					File.Delete(patterns.Name);
				}
				if (done.Code == 1) // nothing matched
					return new(StringComparer.Ordinal);
				if (done.Code != 0)
					throw new PyError("RuntimeError", $"git grep exited {done.Code.ToString(CultureInfo.InvariantCulture)}");
				// name\0match\n for each match, where a name (head:path) may hold a newline but a match can't.
				var records = done.Stdout.Split('\0');
				var name = records[0];
				foreach (var record in records.Skip(1))
				{
					var newline = record.IndexOf('\n', StringComparison.Ordinal);
					var (match, next) = newline < 0 ? (record, "") : (record[..newline], record[(newline + 1)..]);
					var decoded = Utf8Replaced(name);
					var colon = decoded.IndexOf(':', StringComparison.Ordinal);
					var path = colon < 0 ? decoded : decoded[(colon + 1)..];
					var stem = Utf8Replaced(match);
					if (!users.TryGetValue(stem, out var paths))
						users[stem] = paths = new(StringComparer.Ordinal);
					paths[path] = true;
					name = next;
				}
				var result = new OrderedDictionary<string, List<string>>(StringComparer.Ordinal);
				foreach (var (stem, paths) in users)
					result[stem] = [.. paths.Keys];
				return result;
			}

			/// <summary>tempfile.TMP_MAX: the names tempfile tries in a folder (20 since Python 3.14.3; the runner has 3.14.4).</summary>
			const int TmpMax = 20;

			/// <summary>
			/// A new empty file, mode 0600, open for writing, as NamedTemporaryFile makes it: named tmp, eight of tempfile's characters and
			/// suffix, in the folder tempfile.gettempdir() picks (TempDir).
			/// </summary>
			internal FileStream TempFile(string suffix) => CreateIn(TempDir(TempDirCandidates(env), RandomName), suffix, RandomName);

			/// <summary>
			/// tempfile._candidate_tempdir_list(): TMPDIR, TEMP and TMP (each when set and not empty), /tmp, /var/tmp, /usr/tmp, then the
			/// current folder, or "." when there is none.
			/// </summary>
			internal static string[] TempDirCandidates(Func<string, string?> env)
			{
				string current;
				try
				{
					current = Environment.CurrentDirectory;
				}
				catch (Exception error) when (Fs.IsOsError(error))
				{
					current = ".";
				}
				return [.. ((string?[])[env("TMPDIR"), env("TEMP"), env("TMP")]).Where(dir => !string.IsNullOrEmpty(dir)).Select(dir => dir!),
					"/tmp", "/var/tmp", "/usr/tmp", current];
			}

			/// <summary>
			/// tempfile._get_default_tempdir(candidates): the first candidate, made absolute (all but "."), where a probe file named by namer
			/// can be made, written and removed. A name that is taken is tried again under the next, up to TmpMax; any other failure, at the
			/// open, the write, the close or the removal, moves on to the next folder. None found is FileNotFoundError. create opens a
			/// probe (Create, but for a test's).
			/// </summary>
			internal static string TempDir(IReadOnlyList<string> candidates, Func<string> namer, Func<string, FileStream>? create = null)
			{
				create ??= Create;
				foreach (var candidate in candidates)
				{
					var folder = candidate == "." ? candidate : Path.GetFullPath(candidate);
					for (var attempt = 0; attempt < TmpMax; attempt++)
					{
						var probe = Fs.Join(folder, namer());
						FileStream file;
						try
						{
							file = create(probe);
						}
						catch (Exception error) when (Fs.IsOsError(error))
						{
							if (Taken(probe, error))
								continue;
							break;
						}
						try
						{
							try
							{
								using (file)
									file.Write("blat"u8);
							}
							finally
							{
								File.Delete(probe);
							}
							return folder;
						}
						catch (Exception error) when (Fs.IsOsError(error))
						{
							break;
						}
					}
				}
				throw new FileNotFoundException($"No usable temporary directory found in [{string.Join(", ", candidates.Select(Py.Repr))}]");
			}

			/// <summary>
			/// tempfile._mkstemp_inner: the temp file itself, in folder, named by namer: a name that is taken is tried again under the next,
			/// up to TmpMax, then FileExistsError.
			/// </summary>
			internal static FileStream CreateIn(string folder, string suffix, Func<string> namer)
			{
				for (var attempt = 0; attempt < TmpMax; attempt++)
				{
					var name = Fs.Join(Path.GetFullPath(folder), "tmp" + namer() + suffix);
					try
					{
						return Create(name);
					}
					catch (Exception error) when (Fs.IsOsError(error) && Taken(name, error))
					{
						// Taken: try another name, as tempfile does.
					}
				}
				throw new PyError("FileExistsError", "No usable temporary file name found");
			}

			/// <summary>Whether the open that failed with error failed because name is already there (FileExistsError).</summary>
			static bool Taken(string name, Exception error) => error is IOException && Fs.Stat(name, follow: false) is not null;

			/// <summary>name, created new with mode 0600 and open for writing: O_CREAT|O_EXCL, so a file or a link already there fails.</summary>
			static FileStream Create(string name)
			{
				var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
				if (!OperatingSystem.IsWindows())
					options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
				return new FileStream(name, options);
			}

			/// <summary>Eight of tempfile's characters, at random.</summary>
			static string RandomName()
			{
				const string letters = "abcdefghijklmnopqrstuvwxyz0123456789_";
				return string.Concat(Enumerable.Range(0, 8).Select(_ => letters[RandomNumberGenerator.GetInt32(letters.Length)]));
			}

			/// <summary>Each (owner, repo, path, ref) a uses: line of text pins, in order, matched on its Py.View.</summary>
			static IEnumerable<(string, string, string, string)> UsesIn(string text)
			{
				var (view, starts) = Mapped(text);
				string Group(Group group) => text[starts[group.Index]..starts[group.Index + group.Length]];
				foreach (Match match in Uses.Matches(view))
					yield return (Group(match.Groups[1]), Group(match.Groups[2]), Group(match.Groups[3]), Group(match.Groups[4]));
			}

			/// <summary>
			/// Py.View of text, as Python's re sees it (a character outside the BMP one character), and each view character's index in text,
			/// with text's length after the last.
			/// </summary>
			static (string View, int[] Starts) Mapped(string text)
			{
				var view = Py.View(text);
				var starts = new int[view.Length + 1];
				var at = 0;
				for (var i = 0; i < view.Length; i++)
				{
					starts[i] = at;
					at += char.IsSurrogatePair(text, at) ? 2 : 1;
				}
				starts[view.Length] = text.Length;
				return (view, starts);
			}

			static bool IsWord(string text, int index) =>
				text[index] == '_' || CharUnicodeInfo.GetUnicodeCategory(text, index) is UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter
					or UnicodeCategory.TitlecaseLetter or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter
					or UnicodeCategory.DecimalDigitNumber or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber;

			static bool IsPathCharacter(string text, int index) => text[index] is '.' or '-' or '/' || IsWord(text, index);

			static int Width(string text, int index) => char.IsSurrogatePair(text, index) ? 2 : 1;

			/// <summary>
			/// The paths text names: each run of path characters ([\w.\-/]+) up to its last ".ext" (.+\.\w+ matched at its start), scanned by
			/// code point, as Python's re matched them.
			/// </summary>
			internal static List<string> NamedIn(string text)
			{
				var found = new List<string>();
				for (var i = 0; i < text.Length;)
				{
					if (!IsPathCharacter(text, i))
					{
						i += Width(text, i);
						continue;
					}
					var start = i;
					while (i < text.Length && IsPathCharacter(text, i))
						i += Width(text, i);
					var run = text[start..i];
					// The last dot after the first character with a word character after it, then every word character after that.
					var match = -1;
					for (var dot = run.Length - 1; dot >= 1; dot--)
					{
						if (run[dot] == '.' && dot + 1 < run.Length && IsWord(run, dot + 1))
						{
							match = dot;
							break;
						}
					}
					if (match < 0)
						continue;
					var end = match + 1;
					while (end < run.Length && IsWord(run, end))
						end += Width(run, end);
					found.Add(run[..end]);
				}
				return found;
			}

			/// <summary>
			/// Whether the PR changes a line of path that isn't blank or a comment, a # line inside a block scalar counting as content; a diff
			/// with no lines to judge counts as a change.
			/// </summary>
			static bool ChangesMoreThanComments(string @base, string head, string path)
			{
				var diff = GitOut("--attr-source", @base, "diff", "-U0", "--text", "--no-textconv", "--no-ext-diff",
					"--no-renames", $"{@base}...{head}", "--", path);
				var fork = Py.Strip(Py.Decode(Latin1.GetBytes(GitOut("merge-base", @base, head) ?? "")));
				// No merge base, no base lines to place.
				var inside = new Dictionary<char, HashSet<long>>
				{
					['-'] = fork.Length > 0 ? BlockScalarLines(fork, path) : [],
					['+'] = BlockScalarLines(head, path),
				};
				var number = new Dictionary<char, long> { ['-'] = 0, ['+'] = 0 };
				bool judged = false, inHunk = false;
				foreach (var raw in Utf8Replaced(diff ?? "").Split('\n'))
				{
					var line = raw.EndsWith('\r') ? raw[..^1] : raw;
					var hunk = TextHunk.Match(line);
					if (hunk.Success)
					{
						number = new Dictionary<char, long>
						{
							['-'] = (long)Py.Int(hunk.Groups[1].Value),
							['+'] = (long)Py.Int(hunk.Groups[2].Value),
						};
						inHunk = true;
						continue;
					}
					if (!inHunk || line.Length == 0 || line[0] is not ('+' or '-'))
						continue;
					var side = line[0];
					judged = true;
					var body = Py.Strip(line[1..]);
					if (body.Length > 0 && (!body.StartsWith('#') || inside[side].Contains(number[side])))
						return true;
					number[side]++;
				}
				return !judged;
			}

			/// <summary>The numbers of path's lines at commit that sit inside a YAML block scalar, as YAML has it.</summary>
			static HashSet<long> BlockScalarLines(string commit, string path)
			{
				var text = Utf8Replaced(GitOut("cat-file", "blob", $"{commit}:{path}") ?? "");
				var inside = new HashSet<long>();
				int? header = null, block = null;
				long number = 0;
				foreach (var raw in text.Split('\n'))
				{
					number++;
					var line = raw.EndsWith('\r') ? raw[..^1] : raw;
					var indent = line.Length - line.TrimStart(' ', '\t').Length;
					if (header is { } headerIndent)
					{
						if (Py.Strip(line).Length == 0)
						{
							inside.Add(number);
							continue;
						}
						if (block is null && indent > headerIndent)
							block = indent;
						if (block is { } blockIndent && indent >= blockIndent)
						{
							inside.Add(number);
							continue;
						}
					}
					(header, block) = (indent, null);
					var opened = BlockScalarHeader(line);
					if (opened is null)
						header = null;
					else if (opened >= 0)
						block = opened;
				}
				return inside;
			}

			/// <summary>
			/// Whether line opens a YAML block scalar: null if not, else the block's indent when the indicator fixes it (the key's column plus
			/// its digit, in code points), or -1 when its first line decides. By tokens, not one pattern.
			/// </summary>
			internal static int? BlockScalarHeader(string line)
			{
				var cut = Comment.Match(line);
				var body = cut.Success ? line[..cut.Index] : line;
				var tokens = new List<(int Column, string Token)>();
				var column = 0;
				var last = 0;
				foreach (Match match in Token.Matches(body))
				{
					column += Py.Length(body[last..match.Index]);
					tokens.Add((column, match.Value));
					column += Py.Length(match.Value);
					last = match.Index + match.Length;
				}
				if (tokens.Count == 0)
					return null;
				var indicator = BlockIndicator.Match(tokens[^1].Token);
				if (!indicator.Success)
					return null;
				var rest = tokens[..^1];
				while (rest.Count > 0 && rest[^1].Token[0] is '!' or '&')
					rest.RemoveAt(rest.Count - 1);
				if (rest.Count > 0 && !(rest[^1].Token.EndsWith(':') || rest[^1].Token == "-"))
					return null;
				if (indicator.Groups[1].Length == 0)
					return -1;
				var key = rest.Where(token => token.Token != "-").Select(token => (int?)token.Column).FirstOrDefault() ?? (rest.Count > 0 ? rest[0].Column : 0);
				return key + (indicator.Groups[1].Value[0] - '0');
			}

			/// <summary>
			/// (label, reader) for a pinned action's action.yml and gatekeeping source, from the runner's _actions. Regular files only, inside
			/// the action's own folder: nothing a symlink in its source points at. Names are read as bytes (Fs), as Python's os module reads them.
			/// </summary>
			List<(string Label, Func<string?> Read)> ActionFiles(string owner, string repo, string sub, string @ref)
			{
				var actions = Fs.RealPath(Fs.Join(env("GITHUB_WORKSPACE") ?? "/nonexistent", "..", "..", "_actions"));
				var root = Fs.RealPath(Fs.Join(actions, owner, repo, @ref));
				if (!root.StartsWith(actions + "/", StringComparison.Ordinal) || !Fs.IsDir(root))
					return [];

				Func<string?> Reader(string full) => () =>
				{
					var info = Fs.Stat(full, follow: false) ?? throw Fs.Error(full);
					if (!Fs.IsFile(full) || Fs.IsLink(full) || info.Size > limits.RelatedFileBytes
						|| !Fs.RealPath(full).StartsWith(root + "/", StringComparison.Ordinal))
						return null;
					return Latin1.GetString(Fs.Read(full));
				};

				var found = new List<string>();
				var home = Fs.Join(root, sub.Trim('/'));
				foreach (var name in (string[])["action.yml", "action.yaml"])
				{
					if (Fs.IsFile(Fs.Join(home, name)))
					{
						found.Add(Fs.Join(home, name));
						break;
					}
				}
				foreach (var (folder, dirs, names) in Fs.Walk(root))
				{
					var kept = dirs.Where(dir => !NotSource.IsMatch(Fs.RelPath(Fs.Join(folder, dir), root) + "/")).Order(Py.CodePointOrder).ToList();
					dirs.Clear();
					dirs.AddRange(kept);
					foreach (var name in names.Order(Py.CodePointOrder))
					{
						var relative = Fs.RelPath(Fs.Join(folder, name), root);
						if (Gatekeeping.IsMatch(name) && !NotSource.IsMatch(relative))
							found.Add(Fs.Join(folder, name));
					}
				}
				return [.. found.Select(full => ($"_actions/{owner}/{repo}/{@ref}/{Fs.RelPath(full, root)}", Reader(full)))];
			}
		}
	}

	// The filesystem as Python's os and os.path see it on Linux, through libc: a name is its bytes, as a string where each byte that isn't
	// part of a whole UTF-8 character is the lone surrogate U+DC80 to U+DCFF (os.fsdecode's surrogateescape), and back. .NET's own file
	// APIs decode a name that isn't UTF-8 with replacement characters, which name no file.
	static class Fs
	{
		const int AtFdCwd = -100;
		const int AtSymlinkNoFollow = 0x100;
		const uint StatxTypeAndSize = 0x1 | 0x200;
		const int ReadOnlyCloseOnExec = 0x80000;
		const int TypeMask = 0xF000, Directory = 0x4000, Regular = 0x8000, Link = 0xA000;
		const byte DirectoryEntry = 4, LinkEntry = 10, UnknownEntry = 0;

		/// <summary>os.fsencode: the name's bytes, with a NUL after them for libc.</summary>
		static byte[] Encode(string path)
		{
			var bytes = new List<byte>(path.Length + 1);
			Span<byte> utf8 = stackalloc byte[4];
			for (var i = 0; i < path.Length; i++)
			{
				if (path[i] is >= '\uDC80' and <= '\uDCFF')
				{
					bytes.Add((byte)(path[i] - 0xDC00));
					continue;
				}
				var rune = Rune.GetRuneAt(path, i);
				var written = rune.EncodeToUtf8(utf8);
				for (var k = 0; k < written; k++)
					bytes.Add(utf8[k]);
				if (rune.IsBmp is false)
					i++;
			}
			bytes.Add(0);
			return [.. bytes];
		}

		/// <summary>bytes decoded as UTF-8, each byte that isn't part of a whole character as bad(byte): surrogateescape or backslashreplace.</summary>
		public static string Decode(ReadOnlySpan<byte> bytes, Func<byte, string>? bad = null)
		{
			var text = new StringBuilder(bytes.Length);
			for (var i = 0; i < bytes.Length;)
			{
				var length = Whole(bytes, i);
				if (length == 0)
				{
					text.Append(bad is null ? ((char)(0xDC00 + bytes[i])).ToString() : bad(bytes[i]));
					i++;
					continue;
				}
				text.Append(Encoding.UTF8.GetString(bytes.Slice(i, length)));
				i += length;
			}
			return text.ToString();
		}

		// The length of the well-formed UTF-8 character at bytes[i] (Unicode's table 3-7), or 0 when none starts there.
		static int Whole(ReadOnlySpan<byte> bytes, int i)
		{
			var first = bytes[i];
			if (first < 0x80)
				return 1;
			int length;
			byte low = 0x80, high = 0xBF;
			switch (first)
			{
				case >= 0xC2 and <= 0xDF:
					length = 2;
					break;
				case 0xE0:
					(length, low) = (3, 0xA0);
					break;
				case 0xED:
					(length, high) = (3, 0x9F);
					break;
				case >= 0xE1 and <= 0xEF:
					length = 3;
					break;
				case 0xF0:
					(length, low) = (4, 0x90);
					break;
				case >= 0xF1 and <= 0xF3:
					length = 4;
					break;
				case 0xF4:
					(length, high) = (4, 0x8F);
					break;
				default:
					return 0;
			}
			if (i + length > bytes.Length || bytes[i + 1] < low || bytes[i + 1] > high)
				return 0;
			for (var k = 2; k < length; k++)
			{
				if (bytes[i + k] is < 0x80 or > 0xBF)
					return 0;
			}
			return length;
		}

		/// <summary>An OSError of errno for path, which the step's except OSError catches.</summary>
		public static IOException Error(string path, int? errno = null)
		{
			var code = errno ?? Marshal.GetLastPInvokeError();
			return new IOException($"[Errno {code.ToString(CultureInfo.InvariantCulture)}] {Marshal.GetPInvokeErrorMessage(code)}: {Py.Repr(path)}", code);
		}

		/// <summary>Whether error is one Python's except OSError catches.</summary>
		public static bool IsOsError(Exception error) => error is IOException or UnauthorizedAccessException or Win32Exception;

		/// <summary>
		/// The OSError subclass Python raises for errno, as a failed start of a program (Process.Start's Win32Exception) carries it: the
		/// ones a start can fail with, and OSError for the rest.
		/// </summary>
		public static string OsErrorName(int errno) => errno switch
		{
			2 => "FileNotFoundError",
			1 or 13 => "PermissionError",
			20 => "NotADirectoryError",
			21 => "IsADirectoryError",
			_ => "OSError",
		};

		/// <summary>os.stat(path) (os.lstat with follow false): its mode and size, or null when it fails.</summary>
		public static (int Mode, long Size)? Stat(string path, bool follow)
		{
			var buffer = new byte[256];
			if (StatX(AtFdCwd, Encode(path), follow ? 0 : AtSymlinkNoFollow, StatxTypeAndSize, buffer) != 0)
				return null;
			return (BitConverter.ToUInt16(buffer, 28), (long)BitConverter.ToUInt64(buffer, 40));
		}

		public static bool IsDir(string path) => Stat(path, true) is { } info && (info.Mode & TypeMask) == Directory;

		public static bool IsFile(string path) => Stat(path, true) is { } info && (info.Mode & TypeMask) == Regular;

		public static bool IsLink(string path) => Stat(path, false) is { } info && (info.Mode & TypeMask) == Link;

		/// <summary>open(path, "rb").read(): the file's bytes, or an OSError.</summary>
		public static byte[] Read(string path)
		{
			var fd = Open(Encode(path), ReadOnlyCloseOnExec);
			if (fd < 0)
				throw Error(path);
			using var handle = new SafeFileHandle(fd, ownsHandle: true);
			using var file = new FileStream(handle, FileAccess.Read, 1);
			using var content = new MemoryStream();
			file.CopyTo(content);
			return content.ToArray();
		}

		/// <summary>os.readlink(path), or null when it fails.</summary>
		static string? ReadLink(string path)
		{
			var encoded = Encode(path);
			for (var size = 4096; ; size *= 2)
			{
				var buffer = new byte[size];
				var length = (int)ReadLinkAt(encoded, buffer, size);
				if (length < 0)
					return null;
				if (length < size)
					return Decode(buffer.AsSpan(0, length));
			}
		}

		/// <summary>
		/// os.scandir(folder)'s entries but . and .., each with whether it's a folder as DirEntry.is_dir() says (its type from readdir,
		/// or a stat that follows a link, a failure being false); null when the folder can't be listed, or a read of it fails.
		/// </summary>
		static List<(string Name, bool IsDir)>? List(string folder)
		{
			var dir = OpenDir(Encode(folder));
			if (dir == IntPtr.Zero)
				return null;
			try
			{
				var entries = new List<(string, bool)>();
				while (true)
				{
					Marshal.SetLastPInvokeError(0);
					var entry = ReadDir(dir);
					if (entry == IntPtr.Zero)
						return Marshal.GetLastPInvokeError() == 0 ? entries : null;
					var type = Marshal.ReadByte(entry, 18);
					var bytes = new List<byte>();
					for (var offset = 19; Marshal.ReadByte(entry, offset) is var b and not 0; offset++)
						bytes.Add(b);
					var name = Decode(bytes.ToArray());
					if (name is "." or "..")
						continue;
					var isDir = type is LinkEntry or UnknownEntry ? IsDir(Join(folder, name)) : type == DirectoryEntry;
					entries.Add((name, isDir));
				}
			}
			finally
			{
				_ = CloseDir(dir);
			}
		}

		/// <summary>
		/// os.walk(top): each folder top-down as (folder, dirs, names), with no error raised. A caller that changes dirs before the next
		/// folder changes which folders are walked, and in what order. A link to a folder is in dirs but isn't walked.
		/// </summary>
		public static IEnumerable<(string Folder, List<string> Dirs, List<string> Names)> Walk(string top)
		{
			var stack = new Stack<string>([top]);
			while (stack.TryPop(out var folder))
			{
				if (List(folder) is not { } entries)
					continue;
				var dirs = entries.Where(entry => entry.IsDir).Select(entry => entry.Name).ToList();
				var names = entries.Where(entry => !entry.IsDir).Select(entry => entry.Name).ToList();
				yield return (folder, dirs, names);
				for (var i = dirs.Count - 1; i >= 0; i--)
				{
					var next = Join(folder, dirs[i]);
					if (!IsLink(next))
						stack.Push(next);
				}
			}
		}

		/// <summary>os.path.join.</summary>
		public static string Join(string first, params string[] rest)
		{
			var path = first;
			foreach (var part in rest)
			{
				if (part.StartsWith('/'))
					path = part;
				else if (path.Length == 0 || path.EndsWith('/'))
					path += part;
				else
					path += "/" + part;
			}
			return path;
		}

		// os.path.abspath(path)'s parts: path from the current folder when it's relative, with ., .. and empty parts resolved.
		static List<string> AbsoluteParts(string path)
		{
			var parts = new List<string>();
			foreach (var part in (path.StartsWith('/') ? path : Join(Environment.CurrentDirectory, path)).Split('/'))
			{
				if (part is "" or ".")
					continue;
				if (part == "..")
				{
					if (parts.Count > 0)
						parts.RemoveAt(parts.Count - 1);
				}
				else
					parts.Add(part);
			}
			return parts;
		}

		/// <summary>os.path.relpath(path, start).</summary>
		public static string RelPath(string path, string start)
		{
			var from = AbsoluteParts(start);
			var to = AbsoluteParts(path);
			var common = 0;
			while (common < from.Count && common < to.Count && from[common] == to[common])
				common++;
			var relative = Enumerable.Repeat("..", from.Count - common).Concat(to.Skip(common)).ToList();
			return relative.Count == 0 ? "." : string.Join('/', relative);
		}

		/// <summary>
		/// os.path.realpath(path), not strict, as Python 3.13 on resolves it: part by part, each link replaced by its target, a part that
		/// fails to lstat or readlink taken as it is, and a link met again before it resolves (a loop) left as it is.
		/// </summary>
		public static string RealPath(string filename)
		{
			var rest = new List<string?>(filename.Split('/').Reverse());
			var partCount = rest.Count;
			var path = filename.StartsWith('/') ? "/" : Environment.CurrentDirectory;
			var seen = new Dictionary<string, string?>(StringComparer.Ordinal);
			string? Pop()
			{
				var last = rest[^1];
				rest.RemoveAt(rest.Count - 1);
				return last;
			}
			while (partCount > 0)
			{
				var name = Pop();
				if (name is null)
				{
					seen[Pop()!] = path;
					continue;
				}
				partCount--;
				if (name is "" or ".")
					continue;
				if (name == "..")
				{
					path = path[..path.LastIndexOf('/')];
					if (path.Length == 0)
						path = "/";
					continue;
				}
				var newPath = path == "/" ? path + name : path + "/" + name;
				if (Stat(newPath, follow: false) is not { } info || (info.Mode & TypeMask) != Link)
				{
					path = newPath;
					continue;
				}
				if (seen.TryGetValue(newPath, out var known))
				{
					path = known ?? newPath;
					continue;
				}
				if (ReadLink(newPath) is not { } target)
				{
					path = newPath;
					continue;
				}
				if (target.StartsWith('/'))
					path = "/";
				seen[newPath] = null;
				rest.Add(newPath);
				rest.Add(null);
				var targetParts = target.Split('/');
				rest.AddRange(targetParts.Reverse());
				partCount += targetParts.Length;
			}
			return path;
		}

		[DllImport("libc", EntryPoint = "statx", SetLastError = true)]
		static extern int StatX(int dirfd, byte[] path, int flags, uint mask, byte[] buffer);

		[DllImport("libc", EntryPoint = "open", SetLastError = true)]
		static extern int Open(byte[] path, int flags);

		[DllImport("libc", EntryPoint = "readlink", SetLastError = true)]
		static extern nint ReadLinkAt(byte[] path, byte[] buffer, nint size);

		[DllImport("libc", EntryPoint = "opendir", SetLastError = true)]
		static extern IntPtr OpenDir(byte[] path);

		[DllImport("libc", EntryPoint = "readdir", SetLastError = true)]
		static extern IntPtr ReadDir(IntPtr dir);

		[DllImport("libc", EntryPoint = "closedir", SetLastError = true)]
		static extern int CloseDir(IntPtr dir);
	}

}
