using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Baseline.PostReview.Tests;

// This repo's .github/scripts/post_claude_review.cs: the script's tests in test_post_claude_review.py, one method each
// (renamed to Method_Scenario_Expected here), with the same cases and assertions. In the script's own namespace, so Arguments, Py and Script are its copies of
// Gh.cs's. The tests of claude-review.yml's heredocs and post step stay in the pytest file, and so do the two that build a body from the
// workflow's batch join (the longest joined summary, and one past GitHub's limit): parity case 33 posts a body past that limit.
// FileLength_GhFails_ReturnsUnknown adds two cases to the pytest's two (a gh that can't be started, an IOException), and
// PostClaudeReviewTests.Port.cs holds the port's own tests beside these, of what Python did for the .py.
public sealed partial class PostClaudeReviewTests
{
	const string Head = "abc123";

	static readonly string Patch = string.Join("\n",
			"@@ -1,3 +1,4 @@",
			" unchanged",
			"-removed",
			"+added one",
			"+added two",
			" context",
			"@@ -20,2 +21,2 @@",
			" later context",
			"+later added");

	static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement.Clone();

	static JsonElement Json(JsonNode node) => Json(node.ToJsonString());

	// findings_json(): the summary shape, each finding (path, line, body).
	static string FindingsJson(params (string Path, int Line, string Body)[] findings) => FindingsJsonWith("Looked at the diff.", findings);

	static string FindingsJsonWith(string summary, params (string Path, int Line, string Body)[] findings)
	{
		var list = new JsonArray();
		foreach (var (path, line, body) in findings)
			list.Add(new JsonObject { ["path"] = path, ["line"] = line, ["body"] = body });
		return new JsonObject { ["summary"] = summary, ["findings"] = list }.ToJsonString();
	}

	// structured(): FINDINGS in the structured shape, findings (path, line, body, severity or null), the overview "An overview." unless
	// the report gives one.
	static string Structured(JsonObject? report, params (string Path, int Line, string Body, string? Severity)[] findings)
	{
		report ??= [];
		if (!report.ContainsKey("overview"))
			report["overview"] = "An overview.";
		var list = new JsonArray();
		foreach (var (path, line, body, severity) in findings)
		{
			var finding = new JsonObject { ["path"] = path, ["line"] = line, ["body"] = body };
			if (severity is not null)
				finding["severity"] = severity;
			list.Add(finding);
		}
		report["findings"] = list;
		return report.ToJsonString();
	}

	// GitHub for Run(): the reviews posted, as GitHub got them, and their comments read back with a URL each, unless fail names a call
	// ("post", "read" or "update"), or ReadError, which reading the comments then throws. Answer, when set, is what the post returns.
	sealed class FakeGitHub(List<JsonElement>? files = null, Dictionary<string, int>? lengths = null, string? fail = null) : GitHub("octo/demo")
	{
		public Exception? ReadError { get; init; }

		readonly List<JsonElement> files = files ?? [Json(new JsonObject { ["filename"] = "src/app.py", ["patch"] = Patch })];

		// src/app.py runs to line 30: lines 5-20 and 23-30 are real but outside the diff.
		readonly Dictionary<string, int> lengths = lengths ?? new() { ["src/app.py"] = 30 };

		public List<(BigInteger Number, JsonElement Review)> Posted { get; } = [];
		public List<string> Updates { get; } = [];
		public Func<JsonElement>? Answer { get; init; }

		public override int? LineCount(string path, string reference)
		{
			Assert.Equal(Head, reference);
			return lengths.TryGetValue(path, out var n) ? n : null;
		}

		public override List<JsonElement> PullFiles(BigInteger number) => files;

		public override JsonElement CreateReview(BigInteger number, Review review)
		{
			if (fail == "post")
				throw new CalledProcessError(["gh", "api"], 1, "");
			// A copy: Posted holds the first body, as GitHub got it, even after Run edits the review.
			Posted.Add((number, Json(review.ToJson())));
			return Answer?.Invoke() ?? Json(new JsonObject { ["id"] = 99, ["body"] = review.Body });
		}

		public override List<JsonElement> ReviewComments(BigInteger number, string reviewId)
		{
			Assert.Equal((new BigInteger(7), "99"), (number, reviewId));
			if (fail == "read")
				throw new CalledProcessError(["gh", "api"], 1, "");
			if (ReadError is not null)
				throw ReadError;
			var comments = Posted[^1].Review.GetProperty("comments").EnumerateArray().ToList();
			return comments.Select((comment, index) =>
			{
				var node = JsonNode.Parse(comment.GetRawText())!.AsObject();
				node["html_url"] = $"https://github.com/octo/demo/pull/7#discussion_r{index + 1}";
				return Json(node);
			}).ToList();
		}

		public override void UpdateReview(BigInteger number, string reviewId, string body)
		{
			Assert.Equal((new BigInteger(7), "99"), (number, reviewId));
			if (fail == "update")
				throw new CalledProcessError(["gh", "api"], 1, "");
			Updates.Add(body);
		}

		public JsonElement Review(int index = 0) => Posted[index].Review;

		public string Body(int index = 0) => Review(index).GetProperty("body").GetString()!;

		public List<JsonElement> Comments(int index = 0) => Review(index).GetProperty("comments").EnumerateArray().ToList();
	}

	sealed record Result(int Code, string Out, string Err, FakeGitHub Gh);

	// main() with FINDINGS (and REDACTED) in its environment, --repo octo/demo --pr 7 --head abc123 and any extra arguments.
	static Result Run(string findings, FakeGitHub? gh = null, string[]? extra = null, string? redacted = null) =>
			RunWith(["--repo", "octo/demo", "--pr", "7", "--head", Head, .. extra ?? []], findings, gh, redacted);

	static Result RunWith(string[] args, string findings, FakeGitHub? gh = null, string? redacted = null)
	{
		gh ??= new FakeGitHub();
		StringWriter stdout = new(), stderr = new();
		var code = PostClaudeReview.Run(args, name => name switch
		{
			"FINDINGS" => findings,
			"REDACTED" => redacted,
			_ => null,
		}, stdout, stderr, repo =>
		{
			Assert.Equal("octo/demo", repo);
			return gh;
		});
		return new Result(code, stdout.ToString(), stderr.ToString(), gh);
	}

	static int LineOf(JsonElement comment) => comment.GetProperty("line").GetInt32();

	static string BodyOf(JsonElement comment) => comment.GetProperty("body").GetString()!;

	// diff_lines()

	[Fact]
	public void DiffLines_Patch_ReturnsTheNewSideLinesACommentCanSitOn()
	{
		var lines = PostClaudeReview.DiffLines([Json(new JsonObject { ["filename"] = "src/app.py", ["patch"] = Patch })]);

		Assert.Equal(["src/app.py"], lines.Keys);
		Assert.Equal([1, 2, 3, 4, 21, 22], lines["src/app.py"].Order().Select(n => (int)n));
	}

	[Fact]
	public void DiffLines_OtherLineBreaksInsideALine_DoNotShiftTheCount()
	{
		var patch = string.Join("\n", "@@ -1,2 +1,3 @@", " page one\fpage two", "+added\u0085text\u2028more", " context");

		var lines = PostClaudeReview.DiffLines([Json(new JsonObject { ["filename"] = "doc.txt", ["patch"] = patch })]);

		Assert.Equal([1, 2, 3], lines["doc.txt"].Order().Select(n => (int)n));
	}

	[Fact]
	public void DiffLines_FileWithoutAPatch_HasNoCommentableLines()
	{
		var lines = PostClaudeReview.DiffLines([Json(new JsonObject { ["filename"] = "logo.png" })]);

		Assert.Empty(Assert.Single(lines).Value);
	}

	// main()

	[Fact]
	public void Run_Findings_PostsOneReviewOnTheHeadCommit()
	{
		var gh = Run(FindingsJson(("src/app.py", 2, "Off by one."), ("src/app.py", 22, "Unused."))).Gh;

		var (number, review) = Assert.Single(gh.Posted);
		Assert.Equal(7, number);
		Assert.Equal(Head, review.GetProperty("commit_id").GetString());
		Assert.Equal("COMMENT", review.GetProperty("event").GetString());
		Assert.Equal(
				"""[{"path":"src/app.py","line":2,"side":"RIGHT","body":"Off by one."},{"path":"src/app.py","line":22,"side":"RIGHT","body":"Unused."}]""",
				JsonSerializer.Serialize(review.GetProperty("comments")));
		Assert.Contains("Looked at the diff.", gh.Body());
	}

	[Fact]
	public void Run_AnyFindings_PutsTheMarkerFirst()
	{
		foreach (var findings in new[] { FindingsJson(), FindingsJson(("src/app.py", 2, "x")), FindingsJson(("other.py", 1, "y")) })
			Assert.StartsWith(PostClaudeReview.Marker + "\n", Run(findings).Gh.Body());
	}

	[Fact]
	public void Run_FindingOffTheDiff_MovesItToTheBody()
	{
		var gh = Run(FindingsJson(("src/app.py", 2, "On the diff."), ("src/app.py", 10, "Off the diff."), ("README.md", 1, "Not changed."))).Gh;

		Assert.Equal([2], gh.Comments().Select(LineOf));
		Assert.Contains("`src/app.py:10`", gh.Body());
		Assert.Contains("Off the diff.", gh.Body());
		Assert.Contains("`README.md:1`", gh.Body());
		Assert.Contains("Not changed.", gh.Body());
	}

	[Fact]
	public void Run_FindingOffTheDiff_PassesWithAWarning()
	{
		// The marker, not the check, holds the merge: a failed check would leave the PR UNSTABLE, which PR Auto-Merge never merges.
		var result = Run(FindingsJson(("src/app.py", 2, "On."), ("README.md", 1, "Off.")));

		Assert.Equal(0, result.Code);
		Assert.Single(result.Gh.Posted);
		Assert.Contains("::warning::1 finding(s) outside the diff", result.Out);
		Assert.Contains("hold the merge", result.Gh.Body());
		// PR Auto-Merge reads this: it's the only thing holding the merge.
		Assert.StartsWith(PostClaudeReview.Marker + "\n" + PostClaudeReview.OffDiffMarker + "\n", result.Gh.Body());
	}

	[Fact]
	public void Run_LinePastTheEndOfAChangedFile_PutsItOnTheNearestDiffLine()
	{
		// A wrong line number on changed code, not a finding about unchanged code: a thread to resolve, not a hold on the merge.
		var result = Run(FindingsJson(("src/app.py", 598, "Wrong number."), ("src/app.py", 0, "Zero.")));

		var comments = result.Gh.Comments();
		Assert.Equal([(22, "RIGHT"), (1, "RIGHT")], comments.Select(c => (LineOf(c), c.GetProperty("side").GetString())));
		Assert.Contains("cited line 598, which isn't a line of this file", BodyOf(comments[0]));
		Assert.EndsWith("Wrong number.", BodyOf(comments[0]));
		Assert.DoesNotContain(PostClaudeReview.OffDiffMarker, result.Gh.Body());
		Assert.DoesNotContain("::warning::", result.Out);
	}

	const string Suggested = "**Wrong default**\n\nIt is 0.\n\n```suggestion\nvalue = 1\n```";

	[Fact]
	public void Run_SuggestionOnTheCitedLine_KeepsIt()
	{
		var gh = Run(FindingsJson(("src/app.py", 22, Suggested))).Gh;

		Assert.Equal(Suggested, BodyOf(gh.Comments()[0]));
	}

	[Fact]
	public void Run_SuggestionMovedToTheNearestLine_TurnsItIntoPlainText()
	{
		// The suggestion would replace the nearest diff line, not the line Claude meant.
		var body = BodyOf(Run(FindingsJson(("src/app.py", 598, Suggested))).Gh.Comments()[0]);

		Assert.DoesNotContain("```suggestion", body);
		Assert.Contains("```text\nvalue = 1\n```", body);
	}

	[Theory]
	[InlineData("```suggestion\nx\n```", "```text\nx\n```")]
	[InlineData("````suggestion\nx\n````", "````text\nx\n````")]
	[InlineData("~~~ suggestion\nx\n~~~", "~~~text\nx\n~~~")]
	[InlineData("```SUGGESTION\nx\n```", "```text\nx\n```")]
	[InlineData("   ```suggestion\nx\n```", "   ```text\nx\n```")]
	[InlineData("a `suggestion` word and ```suggestions``` inline", "a `suggestion` word and ```suggestions``` inline")]
	[InlineData("```python\nsuggestion = 1\n```", "```python\nsuggestion = 1\n```")]
	public void DefuseSuggestions_MixedFences_ChangesOnlySuggestionFences(string body, string expected) =>
			Assert.Equal(expected, PostClaudeReview.DefuseSuggestions(body));

	[Theory]
	[InlineData("> ```suggestion\nx\n> ```")]
	[InlineData("- ```suggestion\n  x\n  ```")]
	[InlineData("a\r```suggestion\nx\n```")]
	[InlineData("    ```suggestion\nx\n```")]
	[InlineData("```suggestion foo\nx\n```")]
	[InlineData("```suggestion:-1+1\nx\ny\n```")]
	[InlineData("````\n```suggestion\nx\n```\n````")]
	[InlineData("```suggestion\r\nx\r\n```")]
	[InlineData("```\vsuggestion\nx\n```")]
	[InlineData("```\fsuggestion\nx\n```")]
	public void DefuseSuggestions_EveryFenceForm_CatchesIt(string body) =>
			Assert.DoesNotMatch(PostClaudeReview.SuggestionFence, PostClaudeReview.DefuseSuggestions(body));

	[Fact]
	public void DefuseSuggestions_FenceAfterAQuoteMarker_DefusesItToText() =>
			Assert.Equal("> ```text\nx", PostClaudeReview.DefuseSuggestions("> ```suggestion\nx"));

	const string Good = "**T**\n\nWhy.\n\n```suggestion\n    value = 1\n```";

	public static TheoryData<string> KeptBodies => new(
			"No suggestion here.",
			Good,
			Good.Replace("```", "~~~", StringComparison.Ordinal),
			"```python\nsuggestion = 1\n```",
			"````suggestion\n```bash\n````", // content that can't close a longer fence
			"```suggestion\n\tvalue = 1  \n```", // a tab and trailing spaces are the line's own
			"```suggestion\n    ```\n```"); // four spaces make it indented text, not a closing fence

	[Theory]
	[MemberData(nameof(KeptBodies))]
	public void VetSuggestions_NoSuggestionOrOneGoodLine_KeepsIt(string body) =>
			Assert.Equal(body, PostClaudeReview.VetSuggestions(body));

	[Theory]
	[InlineData("```suggestion\na\nb\n```")] // two lines
	[InlineData("```suggestion\n\n```")] // nothing
	[InlineData("```suggestion\n   \n```")] // blank
	[InlineData("```suggestion:-1+1\nx\n```")] // the multi-line form
	[InlineData("```suggestion\nx\n```\n\n```suggestion\ny\n```")] // two blocks
	[InlineData("```suggestion\ntoken = [redacted]\n```")] // a click would write the redaction
	[InlineData("``` suggestion\nx\n```")] // not exactly the info string
	[InlineData("- ```suggestion\n  x\n  ```")] // not on its own lines
	[InlineData("```suggestion\nx\r\n```")] // a lone CR in the block
	[InlineData("```suggestion\n```\n```")] // the content closes the block: a click would delete the line
	[InlineData("~~~suggestion\n~~~\n~~~")]
	[InlineData("```suggestion\n  ```\n```")]
	[InlineData("````suggestion\n`````\n````")]
	[InlineData("```suggestion\nvalue = 1\n")] // never closed
	[InlineData("```suggestion\nvalue = 1\n~~~")] // closed by the other marker
	[InlineData("```suggestion\n\u200b\n```")] // a zero-width space is not a visible line
	[InlineData("```suggestion\nvalue\u202e = 1\n```")] // a bidirectional override
	[InlineData("```suggestion\nvalue\0 = 1\n```")]
	[InlineData("```suggestion\nvalue\u2028= 1\n```")]
	[InlineData("```suggestion\n\u3164\n```")] // a Hangul filler renders blank
	[InlineData("```suggestion\n \u2800 \n```")] // a blank Braille cell
	[InlineData("```suggestion\n\u0301\n```")] // a lone combining mark
	[InlineData("```suggestion\nx\n````")] // a closing fence longer than the opener
	[InlineData("```suggestion\nx\n  ```")] // a closing fence indented
	[InlineData("```\vsuggestion\nx\ny\n```")]
	public void VetSuggestions_AnythingButOneGoodLine_DefusesIt(string body)
	{
		var vetted = PostClaudeReview.VetSuggestions(body);

		Assert.NotEqual(body, vetted);
		Assert.DoesNotMatch(PostClaudeReview.SuggestionFence, vetted);
	}

	[Fact]
	public void Run_OnDiffComment_VetsItsSuggestions()
	{
		var body = BodyOf(Run(FindingsJson(("src/app.py", 22, "**T**\n\n```suggestion\na\nb\n```"))).Gh.Comments()[0]);

		Assert.DoesNotContain("```suggestion", body);
		Assert.Contains("```text\na\nb\n```", body);
	}

	[Fact]
	public void Run_OffDiffFindingWithATableAndAList_KeepsThemUnderItsBullet()
	{
		var lines = Run(FindingsJson(("src/app.py", 10, "**T**\n\n| a | b |\n| - | - |\n| 1 | 2 |\n\n- one\n- two"))).Gh.Body().Split('\n');

		foreach (var row in new[] { "  | a | b |", "  | - | - |", "  | 1 | 2 |", "  - one", "  - two" })
			Assert.Contains(row, lines);
	}

	[Fact]
	public void Run_OffDiffFindingWithParagraphs_KeepsThemAndDropsItsSuggestion()
	{
		var body = Run(FindingsJson(("src/app.py", 10, "**Title**\n\nWhat goes wrong.\n\n```suggestion\nx = 1\n```"))).Gh.Body();

		Assert.Contains("- `src/app.py:10`: **Title**\n  \n  What goes wrong.", body);
		Assert.DoesNotContain("```suggestion", body);
		Assert.Contains("  ```text\n  x = 1\n  ```", body);
	}

	[Fact]
	public void Run_RealLineOutsideTheHunks_StillHoldsTheMerge()
	{
		var gh = Run(FindingsJson(("src/app.py", 10, "Unchanged code."))).Gh;

		Assert.Empty(gh.Comments());
		Assert.StartsWith(PostClaudeReview.Marker + "\n" + PostClaudeReview.OffDiffMarker + "\n", gh.Body());
	}

	[Fact]
	public void Run_UnreadableFileLength_KeepsTheHold()
	{
		// Unknown length: it may be a real line, so it's treated as one.
		var gh = Run(FindingsJson(("src/app.py", 598, "Maybe real.")), new FakeGitHub(lengths: [])).Gh;

		Assert.Empty(gh.Comments());
		Assert.Contains(PostClaudeReview.OffDiffMarker, gh.Body());
	}

	[Fact]
	public void Run_FileTheDiffDoesNotTouch_StillHoldsTheMerge()
	{
		var gh = Run(FindingsJson(("README.md", 999, "Not changed."))).Gh;

		Assert.Empty(gh.Comments());
		Assert.Contains("`README.md:999`", gh.Body());
	}

	public static TheoryData<byte[], int> FileTexts => new()
	{
		{ [], 0 },
		{ "one\n"u8.ToArray(), 1 },
		{ "one\ntwo"u8.ToArray(), 2 },
		{ Encoding.UTF8.GetBytes("one\fstill one\u0085and\u2028one\n"), 1 },
		{ "a\nb\n"u8.ToArray(), 2 },
		{ [.. "caf"u8, 0xe9, .. "\nna"u8, 0xef, .. "ve\n"u8], 2 },
		{ "one\rstill one\n"u8.ToArray(), 1 },
	};

	// The pytest stubs subprocess.run; here gh is a script that answers the file's bytes and records its arguments, so LineCount
	// itself runs: the raw contents URL with the path quoted, and the count of bytes, not text.
	[Theory]
	[MemberData(nameof(FileTexts))]
	public void CountLines_Data_CountsNewlinesOnly(byte[] text, int lines)
	{
		using var folder = new FailingGh("printf '%s\\n' \"$@\" > \"$0.args\"\ncat \"$0.data\"\n");
		File.WriteAllBytes(folder.Gh + ".data", text);
		// Bytes, as gh returns them: a file that isn't UTF-8 (the Latin-1 case) still counts, and a lone \r isn't a newline.
		Assert.Equal(lines, new GitHub("octo/demo", () => folder.Gh).LineCount("docs/a b.md", Head));
		Assert.Equal(["api", "-H", "Accept: application/vnd.github.raw", "repos/octo/demo/contents/docs/a%20b.md?ref=abc123"],
				File.ReadAllLines(folder.Gh + ".args"));
		Assert.Equal(lines, GitHub.CountLines(text));
	}

	// The pytest's two errors from subprocess.run, a gh that fails and no gh at all, and the two other ways starting or reading gh fails
	// here: a gh that can't be started (Win32Exception) and an IOException, each from the gh GitHub is given.
	public static TheoryData<string> GhFailures => ["fails", "not on PATH", "can't start", "an IOException"];

	[Theory]
	[MemberData(nameof(GhFailures))]
	public void FileLength_GhFails_ReturnsUnknown(string failure)
	{
		using var folder = new FailingGh();
		Func<string> locate = failure switch
		{
			"fails" => () => folder.Gh,
			"not on PATH" => () => throw new FileNotFoundException("gh"),
			"can't start" => () => Path.Combine(folder.Path, "missing-gh"),
			_ => () => throw new IOException("gh"),
		};
		Assert.Null(new GitHub("octo/demo", locate).LineCount("docs/a.md", Head));
	}

	[Fact]
	public void Run_PostFails_Fails() =>
			Assert.Throws<CalledProcessError>(() => Run(FindingsJson(("README.md", 1, "Off.")), new FakeGitHub(fail: "post")));

	[Fact]
	public void Run_FindingsOnTheDiffOnly_Passes()
	{
		var gh = Run(FindingsJson(("src/app.py", 2, "On."))).Gh;

		Assert.DoesNotContain("hold the merge", gh.Body());
		Assert.DoesNotContain(PostClaudeReview.OffDiffMarker, gh.Body());
	}

	[Fact]
	public void Run_NoFindings_SaysSo()
	{
		var gh = Run(FindingsJson()).Gh;

		Assert.Empty(gh.Comments());
		Assert.Equal("### 🟢 No changes recommended", PostClaudeReview.NoChangesRecommended);
		Assert.Equal(PostClaudeReview.NoChangesRecommended, gh.Body().Split('\n')[1]);
		Assert.DoesNotContain("open issue", gh.Body());
	}

	// The body's layout

	// sections(): the body's parts, as the blank lines between them split it (a <details> block is one part).
	static List<string> Sections(string body)
	{
		List<string> parts = [], current = [];
		var depth = 0;
		foreach (var line in body.Split('\n'))
		{
			depth += Regex.Count(line, "<details") - Regex.Count(line, "</details>");
			if (line.Length == 0 && depth == 0 && current.Count > 0)
			{
				parts.Add(string.Join("\n", current));
				current = [];
			}
			else if (line.Length > 0 || depth != 0)
			{
				current.Add(line);
			}
		}
		if (current.Count > 0)
			parts.Add(string.Join("\n", current));
		return parts;
	}

	[Fact]
	public void Run_StringSummary_RendersTheLayoutWithTheSummaryFolded()
	{
		const string summary = "**Overview**\n\nAdds a cache.\n\n**Advisory (not blocking)**\n\n- A doc nit.";
		var body = Run(FindingsJsonWith(summary, ("src/app.py", 2, "**Off by one**\n\nThe loop stops early."))).Gh.Body();

		var lines = body.Split('\n');
		Assert.Equal(PostClaudeReview.Marker, lines[0]);
		Assert.Equal("### 🟡 Changes recommended", lines[1]);
		Assert.Equal("Off by one", lines[3]);
		Assert.Contains("<details open><summary><b>1 open issue</b></summary>\n\n- Off by one\n\n</details>", body);
		Assert.Contains($"<details><summary><b>What changed in this PR</b></summary>\n\n{summary}\n\n</details>", body);
		Assert.Equal("<sub>Claude Review</sub>", lines[^1]);
		Assert.DoesNotContain("**Claude Review**", body);
	}

	[Fact]
	public void Run_StructuredInput_RendersEachSection()
	{
		var findings = Structured(new JsonObject
		{
			["overview"] = "Adds a shared cache.",
			["changes"] = new JsonArray("Adds `cache.sh`.", "Wires it into CI."),
			["files"] = new JsonArray(new JsonObject { ["path"] = "src/app.py", ["description"] = "The cache | its setup" }),
			["advisory"] = new JsonArray("A comment is stale."),
			["not_reviewed"] = "The vendored code.",
		},
				("src/app.py", 2, "**Cache init can delete another run's cache**\n\nDetail.", "high"),
				("src/app.py", 22, "**Child outlives the command**\n\nDetail.", "medium"));

		var gh = Run(findings, extra: ["--effort", "high (claude-sonnet-5-5), 2 batches"]).Gh;

		Assert.Equal(
		[
			$"{PostClaudeReview.Marker}\n### 🟡 Changes recommended",
			"Cache init can delete another run's cache",
			"<details open><summary><b>2 open issues</b></summary>\n\n"
					+ "- ![High](https://img.shields.io/badge/High-d1242f?style=flat-square) Cache init can delete another run's cache\n"
					+ "- ![Medium](https://img.shields.io/badge/Medium-bf8700?style=flat-square) Child outlives the command\n\n"
					+ "</details>",
			"<details><summary><b>What changed in this PR</b></summary>\n\nAdds a shared cache.\n\n**Changes:**\n\n"
					+ "- Adds `cache.sh`.\n- Wires it into CI.\n\n| File | Description |\n| --- | --- |\n"
					+ "| `src/app.py` | The cache \\| its setup |\n\n</details>",
			"**Advisory (not blocking)**",
			"- A comment is stale.",
			"**Not reviewed**",
			"The vendored code.",
			"<sub>Claude Review · Review effort: high (claude-sonnet-5-5), 2 batches</sub>",
		], Sections(gh.Body()));
	}

	[Fact]
	public void Run_SectionLeftOutOfTheInput_LeavesItOutOfTheBody()
	{
		var body = Run(Structured(new JsonObject { ["overview"] = "Only an overview." }, ("src/app.py", 2, "**T**", null))).Gh.Body();

		Assert.Contains("Only an overview.", body);
		foreach (var absent in new[] { "**Changes:**", "| File |", "**Advisory", "**Not reviewed**", "Findings outside the diff" })
			Assert.DoesNotContain(absent, body);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("  ")]
	public void Run_NoEffort_FooterSaysOnlyClaudeReview(string? effort)
	{
		var gh = Run(FindingsJson(), extra: effort is null ? [] : ["--effort", effort]).Gh;

		Assert.EndsWith("\n\n<sub>Claude Review</sub>", gh.Body());
	}

	[Fact]
	public void Run_EffortWithLineBreaksOrTags_KeepsItOnOneLineWithoutATag()
	{
		var gh = Run(FindingsJson(), extra: ["--effort", "high\n- <b>x</b>"]).Gh;

		Assert.EndsWith("\n\n<sub>Claude Review · Review effort: high - &lt;b&gt;x&lt;/b&gt;</sub>", gh.Body());
	}

	[Theory]
	[InlineData(null, "low", "medium", "two")]
	[InlineData("low", "high", "high", "one")]
	[InlineData(null, null, null, "zero")]
	[InlineData("medium", "medium", "low", "zero")]
	public void Run_SeveralFindings_TopFindingIsTheMostSevereFirstOnATie(string? first, string? second, string? third, string top)
	{
		string?[] severities = [first, second, third];
		var findings = Structured(null, [.. new[] { "zero", "one", "two" }.Select((name, i) => ("src/app.py", 2, $"**{name}**\n\nBody.", severities[i]))]);

		Assert.Equal(top, Sections(Run(findings).Gh.Body())[1]);
	}

	[Fact]
	public void Run_OpenIssues_SortsBySeverityKeepingClaudesOrderWithinEach()
	{
		(string Name, string? Severity)[] order = [("a", null), ("b", "low"), ("c", "high"), ("d", "medium"), ("e", "high"), ("f", null), ("g", "low")];
		var body = Run(Structured(null, [.. order.Select(o => ("src/app.py", 2, $"**{o.Name}**", o.Severity))])).Gh.Body();

		var listed = body.Split('\n').Where(line => line.StartsWith("- ", StringComparison.Ordinal))
				.Select(line => line[(line.LastIndexOf(' ') + 1)..].Trim('[', ']').Split("](")[0]);
		Assert.Equal(["c", "e", "d", "b", "g", "a", "f"], listed);
	}

	[Fact]
	public void Run_FindingWithoutASeverity_HasNoBadge()
	{
		var body = Run(Structured(null, ("src/app.py", 2, "**Plain**", null))).Gh.Body();

		Assert.Contains("- Plain\n", body);
		Assert.DoesNotContain("img.shields.io", body);
	}

	[Theory]
	[InlineData("**Bold title.** Then the rest.\n\nMore.", "Bold title.")]
	[InlineData("No bold title here.\n\nSecond paragraph.", "No bold title here.")]
	[InlineData("\n  Leading blank line, **not bold at the start**", "Leading blank line, **not bold at the start**")]
	[InlineData("**  Spaced   title  **", "Spaced title")]
	public void TitleOf_Finding_ReturnsItsBoldFirstLineOrElseItsFirstLine(string body, string title) =>
			Assert.Equal(title, PostClaudeReview.TitleOf(body));

	[Fact]
	public void TitleOf_LongTitle_CutsItWithAnEllipsis()
	{
		var title = PostClaudeReview.TitleOf("**" + string.Concat(Enumerable.Repeat("word ", 100)) + "**");

		Assert.True(title.Length <= PostClaudeReview.MaxTitle);
		Assert.EndsWith("…", title);
	}

	[Fact]
	public void Run_OffDiffFindings_KeepsTheMarkersAndPutsTheSectionLastWithBullets()
	{
		var findings = Structured(new JsonObject
		{
			["overview"] = "O.",
			["changes"] = new JsonArray("c"),
			["advisory"] = new JsonArray("a"),
			["not_reviewed"] = "n",
		},
				("src/app.py", 2, "**On**\n\nText.", "high"), ("README.md", 1, "**Off one**\n\nLine two.", "low"), ("src/app.py", 10, "Off two", null));

		var lines = Run(findings).Gh.Body().Split('\n');

		Assert.Equal(PostClaudeReview.Marker, lines[0]);
		Assert.Equal(PostClaudeReview.OffDiffMarker, lines[1]);
		var header = Array.IndexOf(lines, "Findings outside the diff (no thread to resolve, so they hold the merge until the next push gets a fresh review):");
		var after = lines[(header + 1)..];
		Assert.Equal(["- `README.md:1`: **Off one**", "- `src/app.py:10`: Off two"], after.Where(line => line.StartsWith("- ", StringComparison.Ordinal)));
		Assert.Contains("  Line two.", after);
		Assert.StartsWith("<sub>", after[^1]);
	}

	[Fact]
	public void Run_ThreadsOpened_AddsTheirLinksByEditingThePostedReview()
	{
		var gh = Run(Structured(null, ("src/app.py", 2, "**Low one**", "low"), ("src/app.py", 22, "**High [one]**", "high"), ("README.md", 1, "Off.", null))).Gh;

		var first = gh.Body();
		Assert.DoesNotContain("discussion_r", first);
		var linked = Assert.Single(gh.Updates);
		Assert.Contains("- ![High](https://img.shields.io/badge/High-d1242f?style=flat-square) "
				+ "[High \\[one\\]](https://github.com/octo/demo/pull/7#discussion_r2)", linked);
		Assert.Contains("- ![Low](https://img.shields.io/badge/Low-0969da?style=flat-square) "
				+ "[Low one](https://github.com/octo/demo/pull/7#discussion_r1)", linked);
		// PR Auto-Merge reads the same markers and off-diff section before and after the edit.
		Assert.Equal(first.Split('\n')[..2], linked.Split('\n')[..2]);
		Assert.Equal(first[first.IndexOf("Findings outside", StringComparison.Ordinal)..], linked[linked.IndexOf("Findings outside", StringComparison.Ordinal)..]);
	}

	[Fact]
	public void Run_NoThreadOpened_DoesNotEditTheReview() => Assert.Empty(Run(FindingsJson(("README.md", 1, "Off."))).Gh.Updates);

	[Theory]
	[InlineData("read")]
	[InlineData("update")]
	public void Run_LinkReadOrUpdateFails_WarnsAndKeepsTheFirstBody(string fail)
	{
		var result = Run(FindingsJson(("src/app.py", 2, "**Title**")), new FakeGitHub(fail: fail));

		Assert.Equal(0, result.Code);
		Assert.Empty(result.Gh.Updates);
		Assert.Contains("- Title\n", result.Gh.Body());
		Assert.Contains("::warning::Couldn't link the review's threads", result.Out);
	}

	[Fact]
	public void Run_PostReturnsNoId_WarnsAndKeepsTheFirstBody()
	{
		var result = Run(FindingsJson(("src/app.py", 2, "**Title**")), new FakeGitHub { Answer = () => Json("{}") });

		Assert.Empty(result.Gh.Updates);
		Assert.Contains("::warning::Couldn't link", result.Out);
	}

	[Fact]
	public void ThreadLinks_Comments_MatchByPathAndBodyThenByOrder()
	{
		List<Comment> comments = [new("a", 1, "x"), new("a", 1, "y")];
		static List<JsonElement> Posted(string json) => Json(json).EnumerateArray().ToList();

		Assert.Equal(["https://g/1", "https://g/2"], PostClaudeReview.ThreadLinks(comments,
				Posted("""[{"path": "a", "body": "y", "html_url": "https://g/2"}, {"path": "a", "body": "x", "html_url": "https://g/1"}]""")));
		// GitHub changed a body: it takes the URL at its place.
		Assert.Equal(["https://g/1", "https://g/2"], PostClaudeReview.ThreadLinks(comments,
				Posted("""[{"path": "a", "body": "x\r\n", "html_url": "https://g/1"}, {"path": "a", "body": "y", "html_url": "https://g/2"}]""")));
		// A different count, or a URL that isn't https, links nothing it can't match.
		Assert.Equal([null, null], PostClaudeReview.ThreadLinks(comments, Posted("""[{"path": "a", "body": "q", "html_url": "https://g/1"}]""")));
		Assert.Equal([null, null], PostClaudeReview.ThreadLinks(comments,
				Posted("""[{"path": "a", "body": "x", "html_url": "javascript:x"}, {"path": "a", "body": "y"}]""")));
	}

	[Fact]
	public void Run_OpenIssuesPastTheLimit_LeavesThemOutWithANote()
	{
		var findings = new JsonArray();
		for (var i = 0; i < 400; i++)
			findings.Add(new JsonObject { ["path"] = "src/app.py", ["line"] = 2, ["body"] = $"**{new string('t', 199)}**", ["severity"] = "high" });
		var body = Run(new JsonObject { ["summary"] = new string('s', 1000), ["findings"] = findings }.ToJsonString()).Gh.Body();

		Assert.True(body.Length <= PostClaudeReview.MaxBody);
		Assert.Contains(PostClaudeReview.WhatChangedCut, body);
		Assert.Matches(@"_\d+ more in the threads below, left out to fit GitHub's limit\._", body);
		Assert.Contains("400 open issues", body);
	}

	public static TheoryData<string> LongExtras => new(
			new JsonObject { ["not_reviewed"] = new string('n', 70_000) }.ToJsonString(),
			new JsonObject { ["advisory"] = new JsonArray([.. Enumerable.Repeat(new string('a', 1000), 70).Select(a => JsonValue.Create(a))]) }.ToJsonString());

	[Theory]
	[MemberData(nameof(LongExtras))]
	public void Run_LongAdvisoryOrNotReviewed_LeavesItOutAndKeepsTheOffDiff(string extras)
	{
		var answer = JsonNode.Parse(extras)!.AsObject();
		answer["overview"] = "Short.";
		answer["findings"] = new JsonArray(new JsonObject { ["path"] = "README.md", ["line"] = 1, ["body"] = "Off the diff, whole." });

		var body = Run(answer.ToJsonString()).Gh.Body();

		Assert.True(body.Length <= PostClaudeReview.MaxBody);
		Assert.Contains(PostClaudeReview.ExtrasCut, body);
		Assert.Contains(PostClaudeReview.WhatChangedCut, body);
		Assert.StartsWith($"{PostClaudeReview.Marker}\n{PostClaudeReview.OffDiffMarker}\n", body);
		Assert.Contains("- `README.md:1`: Off the diff, whole.", body);
	}

	[Fact]
	public void Run_ShortAdvisoryAndNotReviewed_KeepsThem()
	{
		var body = Run("""{"overview": "Short.", "advisory": ["Rename it."], "not_reviewed": "The lock file.", "findings": []}""").Gh.Body();

		Assert.DoesNotContain(PostClaudeReview.ExtrasCut, body);
		Assert.Contains("- Rename it.", body);
		Assert.Contains("The lock file.", body);
	}

	[Fact]
	public void Run_LongEffort_CapsItInTheFooter()
	{
		var body = Run(FindingsJson(), extra: ["--effort", new string('e', 70_000)]).Gh.Body();

		Assert.True(body.Length <= PostClaudeReview.MaxBody);
		Assert.EndsWith($"<sub>Claude Review · Review effort: {new string('e', PostClaudeReview.MaxEffort - 1)}…</sub>", body);
	}

	[Fact]
	public void ParseFindings_FilesEntry_KeepsOnlyPathAndDescription()
	{
		const string answer = """{"overview": "o", "files": [{"path": "src/a.py", "description": "d", "additions": 1}], "findings": []}""";

		var (report, _) = PostClaudeReview.ParseFindings(answer);
		var body = Run(answer).Gh.Body();

		Assert.Equal([new FileRow("src/a.py", "d")], report.Files!);
		Assert.Contains("`src/a.py`", body);
	}

	[Theory]
	[InlineData("")]
	[InlineData("not json")]
	[InlineData("""{"findings": []}""")]
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "body": "no line"}]}""")]
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "line": "2", "body": "b"}]}""")]
	[InlineData("""{"summary": "s", "findings": "none"}""")]
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "line": 2, "body": "b", "severity": "critical"}]}""")]
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "line": 2, "body": "b", "severity": "High"}]}""")]
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "line": 2, "body": "b", "severity": null}]}""")]
	[InlineData("""{"summary": "s", "changes": "one change", "findings": []}""")]
	[InlineData("""{"summary": "s", "changes": ["ok", 3], "findings": []}""")]
	[InlineData("""{"summary": "s", "files": [{"path": "a.py"}], "findings": []}""")]
	[InlineData("""{"summary": "s", "files": {"path": "a.py", "description": "d"}, "findings": []}""")]
	[InlineData("""{"summary": "s", "files": [{"path": 1, "description": "d"}], "findings": []}""")]
	[InlineData("""{"summary": "s", "advisory": "a", "findings": []}""")]
	[InlineData("""{"summary": "s", "not_reviewed": ["n"], "findings": []}""")]
	[InlineData("""{"overview": 3, "findings": []}""")]
	[InlineData("""{"summary": 3, "overview": "o", "findings": []}""")]
	public void Run_MalformedFindings_FailsWithAClearMessageAndPostsNothing(string findings)
	{
		var result = Run(findings);

		Assert.Equal(1, result.Code);
		Assert.Contains("Claude Review's findings", result.Err);
		Assert.Empty(result.Gh.Posted);
	}

	[Theory]
	[InlineData("")]
	[InlineData("  \n")]
	public void Run_EmptyFindings_SaysASecretWasWithheldAndPostsNothing(string findings)
	{
		// The post job runs only once Claude has answered, so empty findings mean the answer quoted a secret and was withheld.
		var result = Run(findings);

		Assert.Equal(1, result.Code);
		Assert.StartsWith("::error::", result.Out);
		Assert.Contains("quoted a secret", result.Out);
		Assert.Contains("rotate CLAUDE_CODE_OAUTH_TOKEN", result.Out);
		Assert.Empty(result.Gh.Posted);
	}

	// Each of the three missing alone, so each operand of the check decides a row: no --repo, an empty one, a PR of 0, no --head.
	public static TheoryData<string[]> MissingPostingOptions => new()
	{
		new[] { "--pr", "7", "--head", Head },
		new[] { "--repo", "", "--pr", "7", "--head", Head },
		new[] { "--repo", "octo/demo", "--pr", "0", "--head", Head },
		new[] { "--repo", "octo/demo", "--pr", "7" },
	};

	[Theory]
	[MemberData(nameof(MissingPostingOptions))]
	public void Run_MissingRepoPrOrHead_FailsWithoutPosting(string[] args)
	{
		var result = RunWith(args, FindingsJson());
		Assert.Equal(2, result.Code);
		Assert.Contains("--repo, --pr and --head are required to post", result.Err);
		Assert.Empty(result.Gh.Posted);
	}

	public static TheoryData<string> LongSuggestionBodies => new(
			"```suggestion\n" + new string('a', 200_000),
			new string('`', 200_000),
			new string('~', 200_000),
			new string('`', 100_000) + new string(' ', 100_000),
			new string('~', 100_000) + new string('\t', 100_000),
			"```" + new string(' ', 200_000));

	[Theory]
	[MemberData(nameof(LongSuggestionBodies))]
	public void VetAndDefuseSuggestions_LongInput_TakesLinearTime(string body)
	{
		var clock = System.Diagnostics.Stopwatch.StartNew();
		PostClaudeReview.VetSuggestions(body);
		PostClaudeReview.DefuseSuggestions(body);

		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(2), $"took {clock.Elapsed}");
	}
}
