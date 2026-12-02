using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// Team decision Q32 a: a JSON value GitHub's GraphQL schema never gives (an integer createdAt, a list for a path, a float count, text
// where a list or an object belongs, NaN) is outside Q31 a's byte-for-byte rule. The C# may fail loudly there, exit 1, where the Python
// carried on. These runs aren't recorded: Steps.RunEach runs the Python and then the C#, and each test pins the C#'s failure (exit 1,
// nothing in GITHUB_OUTPUT, no file a later step could misread) and says what the Python did, so the difference is on record.
// A value the schema can give, a null where it's nullable or an empty list included, stays in scope: the C# matches the Python there.
public partial class ResolvedThreadsTests
{
	const string TypeErrorWarning = "::warning::Couldn't read the PR's review threads (TypeError), so Claude may raise "
		+ "a finding a maintainer already resolved.\n";

	sealed record Each(int ExitCode, string Stdout, string Output, int Calls, string[] Files);

	/// <summary>
	/// Runs the step's Python and then the C# (Steps.RunEach) against pages, as <see cref="Run"/> does, or against response, the text
	/// every gh call answers with; neither run is held to a recording. Each run's exit code, stdout, GITHUB_OUTPUT, gh call count and the
	/// folder's files, by "Python" and "C#".
	/// </summary>
	static Dictionary<string, Each> RunEach(JsonNode? pages, string? response = null)
	{
		using var folder = new TempFolder();
		var pagesFile = folder.File("pages.json");
		File.WriteAllText(pagesFile, (pages ?? new JsonArray()).ToJsonString());
		var calls = folder.File("calls.txt");
		File.WriteAllText(calls, "");
		var output = folder.File("output.txt");
		File.WriteAllText(output, "");
		var env = new Dictionary<string, string>
		{
			["PATH"] = Fakes.OnPath("ThreadPages"),
			["GH_TOKEN"] = "token",
			["REPOSITORY"] = "owner/repo",
			["PR_NUMBER"] = "59",
			["GITHUB_OUTPUT"] = output,
			["FAKE_PAGES"] = pagesFile,
			["FAKE_CALLS"] = calls,
			["FAKE_AUTHOR"] = """{"login":"author","__typename":"User"}""",
		};
		if (response is not null)
		{
			var responseFile = folder.File("response.json");
			File.WriteAllText(responseFile, response);
			env["FAKE_RESPONSE"] = responseFile;
		}

		var runs = new Dictionary<string, Each>(StringComparer.Ordinal);
		Steps.RunEach(Step, env, (which, result) => runs[which] = new(result.ExitCode, result.Stdout, File.ReadAllText(output),
			File.ReadAllLines(calls).Length, [.. Directory.GetFileSystemEntries(folder.Path).Select(Path.GetFileName).Order(StringComparer.Ordinal)!]));
		Assert.Equal(["Python", "C#"], runs.Keys);
		return runs;
	}

	/// <summary>The C# fails with exit 1, stdout as given, nothing in GITHUB_OUTPUT and no file but the test's own.</summary>
	static void AssertTheCSharpFails(Dictionary<string, Each> runs, string stdout)
	{
		var csharp = runs["C#"];
		Assert.Equal(1, csharp.ExitCode);
		Assert.Equal(stdout, csharp.Stdout);
		Assert.Equal("", csharp.Output);
		Assert.Equal(runs["Python"].Files, csharp.Files);
	}

	/// <summary>The Python reads the threads: exit 0, and the threads output written.</summary>
	static void AssertThePythonReadsThem(Dictionary<string, Each> runs)
	{
		var python = runs["Python"];
		Assert.True(python.ExitCode == 0, python.Stdout);
		Assert.StartsWith("threads<<EOF_", python.Output, StringComparison.Ordinal);
	}

	static JsonObject Resolved(string body, string at = "2026-10-20T01:00:00Z") => Thread([Comment(body, at: at)]);

	static JsonObject WithCreatedAt(JsonObject thread, JsonNode at)
	{
		foreach (var key in (string[])["finding", "replies"])
			thread[key]!["nodes"]![0]!["createdAt"] = at.DeepClone();
		return thread;
	}

	/// <summary>One page's GraphQL answer, as the fake writes it, with marker (a JSON string) replaced by raw.</summary>
	static string Response(JsonArray threads, string marker, string raw) => new JsonObject
	{
		["data"] = new JsonObject
		{
			["repository"] = new JsonObject
			{
				["pullRequest"] = new JsonObject
				{
					["author"] = new JsonObject { ["login"] = "author", ["__typename"] = "User" },
					["reviewThreads"] = new JsonObject
					{
						["pageInfo"] = new JsonObject { ["hasPreviousPage"] = false, ["startCursor"] = "1" },
						["nodes"] = threads,
					},
				},
			},
		},
	}.ToJsonString().Replace(JsonValue.Create(marker).ToJsonString(), raw, StringComparison.Ordinal);

	// ── Q32 a: values the schema never gives. The C# fails; the Python carried on, or failed another way ──

	public static TheoryData<string> CreatedAtsTheSchemaNeverGives => new() { "[1, 2]", "[1.5, true]", """[["a"], ["b"]]""" };

	[Theory]
	[MemberData(nameof(CreatedAtsTheSchemaNeverGives))]
	public void ResolvedStep_CreatedAtsThatArentText_FailTheCSharp(string ats)
	{
		// The Python sorts numbers, or lists, as it compares them; the C# sorts only text (createdAt is a DateTime string).
		var at = JsonNode.Parse(ats)!.AsArray();
		var runs = RunEach(Pages(Page(false, WithCreatedAt(Resolved("A"), at[0]!), WithCreatedAt(Resolved("B"), at[1]!))));

		AssertThePythonReadsThem(runs);
		Assert.StartsWith("2 of 2 resolved review thread(s)", runs["Python"].Stdout, StringComparison.Ordinal);
		AssertTheCSharpFails(runs, ""); // a TypeError in the sort, after the read's warning would have been printed
	}

	public static TheoryData<string> PathsTheSchemaNeverGives => new() { """["src/", "App.cs"]""", """{"src/App.cs": 1}""" };

	[Theory]
	[MemberData(nameof(PathsTheSchemaNeverGives))]
	public void ResolvedStep_APathThatIsntText_FailsTheCSharp(string path)
	{
		// The Python's printable goes through a list's strings, or a dict's keys, as it would a string's characters.
		var thread = Resolved("A");
		thread["path"] = JsonNode.Parse(path);
		var runs = RunEach(Pages(Page(false, thread)));

		AssertThePythonReadsThem(runs);
		AssertTheCSharpFails(runs, TypeErrorWarning);
	}

	[Fact]
	public void ResolvedStep_APathListingANumber_FailsBothButOnlyTheCSharpWarns()
	{
		// The Python fails on 1.isprintable(), an AttributeError it doesn't warn for; the C# fails on the list as a TypeError, and warns.
		var thread = Resolved("A");
		thread["path"] = new JsonArray(1);
		var runs = RunEach(Pages(Page(false, thread)));

		Assert.Equal(1, runs["Python"].ExitCode);
		Assert.Equal("", runs["Python"].Stdout);
		AssertTheCSharpFails(runs, TypeErrorWarning);
	}

	[Fact]
	public void ResolvedStep_AFloatTotalCount_FailsTheCSharp()
	{
		// totalCount is an Int!: the Python counted with 2.5 as it would 2; the C# counts only an integer (or a bool, which is one).
		var thread = Thread([Comment("A"), Comment("Reply", login: "owner", association: "OWNER")]);
		thread["replies"]!["totalCount"] = 2.5;
		var runs = RunEach(Pages(Page(false, thread)));

		AssertThePythonReadsThem(runs);
		AssertTheCSharpFails(runs, TypeErrorWarning);
	}

	public static TheoryData<string> EmptyNodesThatArentALists => new() { "\"\"", "{}" };

	[Theory]
	[MemberData(nameof(EmptyNodesThatArentALists))]
	public void ResolvedStep_EmptyNodesThatArentAList_FailTheCSharp(string nodes)
	{
		// The Python's nodes += "" (or {}) adds no thread; the C# takes only a list (or null, which fails both).
		var runs = RunEach(new JsonArray(new JsonArray(JsonNode.Parse(nodes), false)));

		Assert.Equal(0, runs["Python"].ExitCode);
		Assert.Contains("None: no thread of this PR from Claude Review is resolved yet.", runs["Python"].Output, StringComparison.Ordinal);
		AssertTheCSharpFails(runs, TypeErrorWarning);
	}

	[Fact]
	public void ResolvedStep_NodesOfText_FailTheCSharpBeforeTheNextPage()
	{
		// The Python adds "ab"'s characters as threads, reads the next page, then fails on "a"["finding"]; the C# fails on the first page.
		var runs = RunEach(new JsonArray(new JsonArray("ab", true), new JsonArray(new JsonArray(Resolved("A")), false)));

		Assert.Equal(1, runs["Python"].ExitCode);
		Assert.Equal(TypeErrorWarning, runs["Python"].Stdout);
		Assert.Equal(2, runs["Python"].Calls);
		AssertTheCSharpFails(runs, TypeErrorWarning);
		Assert.Equal(1, runs["C#"].Calls);
	}

	[Fact]
	public void ResolvedStep_CommentsOfEmptyText_FailTheCSharp()
	{
		// The Python's "" + "" is no comment, so the thread is no one's; the C# takes only a list of comments.
		var thread = Resolved("A");
		thread["finding"]!["nodes"] = "";
		thread["replies"]!["nodes"] = "";
		var runs = RunEach(Pages(Page(false, thread)));

		Assert.Equal(0, runs["Python"].ExitCode);
		Assert.Contains("None: no thread of this PR from Claude Review is resolved yet.", runs["Python"].Output, StringComparison.Ordinal);
		AssertTheCSharpFails(runs, TypeErrorWarning);
	}

	[Fact]
	public void ResolvedStep_CommentsOfText_FailBothButOnlyTheCSharpWarns()
	{
		// The Python's "ab" + "" is "ab", and "a".get is an AttributeError it doesn't warn for; the C# fails on the text as a TypeError.
		var thread = Resolved("A");
		thread["finding"]!["nodes"] = "ab";
		thread["replies"]!["nodes"] = "";
		var runs = RunEach(Pages(Page(false, thread)));

		Assert.Equal(1, runs["Python"].ExitCode);
		Assert.Equal("", runs["Python"].Stdout);
		AssertTheCSharpFails(runs, TypeErrorWarning);
	}

	[Fact]
	public void ResolvedStep_ANaNAnywhereInTheAnswer_FailsTheCSharp()
	{
		// NaN isn't JSON, but Python's json reads it; .NET's doesn't, so the C# fails to parse the page, even in a field nobody reads.
		var thread = Resolved("A");
		thread["unread"] = "NAN-HERE";
		var runs = RunEach(null, Response([thread], "NAN-HERE", "NaN"));

		AssertThePythonReadsThem(runs);
		AssertTheCSharpFails(runs, "::warning::Couldn't read the PR's review threads (JSONDecodeError), so Claude may raise "
			+ "a finding a maintainer already resolved.\n");
	}

	// ── Values the schema can give, null where it's nullable and empty lists: Q31 a, so the C# does what the Python does ──

	public static TheoryData<string> NullsAndEmptyListsTheSchemaGives => new()
	{
		"threads null", "a thread null", "no comments", "a finding null", "a reply null", "no resolver", "no line", "no author",
		"no review", "a reply with no author", "no pull request", "no repository", "no data",
	};

	[Theory]
	[MemberData(nameof(NullsAndEmptyListsTheSchemaGives))]
	public void ResolvedStep_NullsAndEmptyListsTheSchemaGives_AreReadAsThePythonReadsThem(string value)
	{
		static JsonObject With(Action<JsonObject> change)
		{
			var thread = Thread([Comment("A"), Comment("Reply", login: "author")]);
			change(thread);
			return thread;
		}

		var runs = value switch
		{
			"threads null" => RunEach(new JsonArray(new JsonArray(null, false))),
			"a thread null" => RunEach(Pages(new JsonArray(new JsonArray(Resolved("A"), null), false))),
			"no comments" => RunEach(Pages(Page(false, Thread([])))),
			"a finding null" => RunEach(Pages(Page(false, With(t => t["finding"]!["nodes"] = new JsonArray((JsonNode?)null))))),
			"a reply null" => RunEach(Pages(Page(false, With(t => t["replies"]!["nodes"]!.AsArray().Add(null))))),
			"no resolver" => RunEach(Pages(Page(false, With(t => t["resolvedBy"] = null)))),
			"no line" => RunEach(Pages(Page(false, With(t => { t["line"] = null; t["originalLine"] = null; })))),
			"no author" => RunEach(Pages(Page(false, With(t => t["finding"]!["nodes"]![0]!["author"] = null)))),
			"no review" => RunEach(Pages(Page(false, With(t => t["finding"]!["nodes"]![0]!["pullRequestReview"] = null)))),
			"a reply with no author" => RunEach(Pages(Page(false, With(t => t["replies"]!["nodes"]![1]!["author"] = null)))),
			"no pull request" => RunEach(null, """{"data":{"repository":{"pullRequest":null}}}"""),
			"no repository" => RunEach(null, """{"data":{"repository":null}}"""),
			"no data" => RunEach(null, """{"data":null}"""),
			_ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
		};

		var (python, csharp) = (runs["Python"], runs["C#"]);
		Assert.Equal(python.ExitCode, csharp.ExitCode);
		Assert.Equal(python.Stdout, csharp.Stdout);
		Assert.Equal(WithoutNonces(python.Output), WithoutNonces(csharp.Output));
		Assert.Equal(python.Calls, csharp.Calls);
		Assert.Equal(python.Files, csharp.Files);
	}

	static string WithoutNonces(string output) => Nonce().Replace(output, "$1<nonce>");

	[GeneratedRegex("(RESOLVED-THREADS-|EOF_)[0-9a-f]{16}")]
	private static partial Regex Nonce();
}
