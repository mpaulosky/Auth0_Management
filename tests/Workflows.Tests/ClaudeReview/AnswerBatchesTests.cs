using System.Globalization;
using System.Text.Json.Nodes;

using Workflows.Tests.Support;

using static Workflows.Tests.ClaudeReview.AnswerCheck;

namespace Workflows.Tests.ClaudeReview;

// The answer check over a diff read in batches, a Review step each: the joined review it posts, the holds on what a batch didn't read,
// and how each batch's summary and rows are cut to its share of GitHub's limit on a review's length.
//
// Ported from .github/scripts/tests/test_claude_review_workflow.py (#4); docs/migration/pytest-map-claude-review.tsv maps each case.
public class AnswerBatchesTests
{
	static readonly string[] Two = ["001.diff", "002.diff"];

	static JsonObject Overview(string overview) => Obj(("overview", overview), ("findings", Arr()));

	static JsonObject Summary(string summary, JsonArray? findings = null) => Obj(("summary", summary), ("findings", findings ?? Arr()));

	/// <summary>The joined review of two batches, each reading its own piece whole.</summary>
	static (int Code, JsonObject Answer, string Out) TwoBatches(TempFolder tmp, JsonNode first, JsonNode second)
	{
		var (code, answer, log) = Batched(tmp, [first, second], Two, ReadEach(tmp, Two));
		Assert.NotNull(answer);
		return (code, answer, log);
	}

	[Fact]
	public void AnswerCheck_AJoinedReview_LeavesOutTheRowsNoBatchGave()
	{
		using var tmp = new TempFolder();
		static JsonNode Empty(string overview) => Obj(("overview", overview), ("changes", Arr()), ("files", Arr()), ("findings", Arr()));

		var (_, answer, _) = TwoBatches(tmp, Empty("first"), Empty("second"));

		Assert.Equal(["findings", "overview"], answer.Select(pair => pair.Key).Order());
	}

	[Fact]
	public void AnswerCheck_ABatchWithoutAnOverview_GetsNoHeadingInIt()
	{
		using var tmp = new TempFolder();

		var (_, answer, _) = TwoBatches(tmp, Overview(""), Overview("second"));

		Assert.DoesNotContain("Batch 1 of 2", Text(answer["overview"]), StringComparison.Ordinal);
		Assert.Contains("**Batch 2 of 2**\n\nsecond", Text(answer["overview"]), StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_ABatchThatAnsweredWithASummary_HasItAsItsOverview()
	{
		// An answer from before the structured fields joins as today's does.
		using var tmp = new TempFolder();

		var (_, answer, _) = TwoBatches(tmp, Summary("old"), Overview("new"));

		Assert.False(answer.ContainsKey("summary"));
		Assert.Equal(new Dictionary<int, string> { [1] = "old", [2] = "new" }, BatchSections(Text(answer["overview"]), 2));
	}

	[Fact]
	public void AnswerCheck_OneBatch_PostsItsAnswerAsItIs()
	{
		using var tmp = new TempFolder();

		var (code, answer, _) = Batched(tmp, [Answer], ["001.diff"], new() { [1] = ReadWholeOf(tmp, "001.diff", "a") });

		Assert.Equal(0, code);
		Equal(Answer, answer);
	}

	[Fact]
	public void AnswerCheck_ABatchThatDidntAnswer_HoldsTheMergeOnItsPieces()
	{
		using var tmp = new TempFolder();
		string[] listed = ["001.diff", "002.diff 003.diff"];

		var (code, answer, log) = Batched(tmp, [Answer, null], listed, new() { [1] = ReadWholeOf(tmp, listed[0], "a") });

		Assert.Equal(0, code);
		Assert.Equal("**Batch 2 of 2**\n\nThis batch's review ended without an answer, so its pieces weren't reviewed.", Text(answer!["not_reviewed"]));
		Assert.DoesNotContain("Batch 2", Text(answer["overview"]), StringComparison.Ordinal);
		var findings = answer["findings"]!.AsArray();
		Equal(Answer["findings"]![0], findings[0]);
		Assert.Equal([("diff", 0, "high")], Rows([.. findings.Skip(1).Select(finding => finding!.DeepClone())]));
		Assert.Contains("pieces 002.diff, 003.diff:", Text(findings[1]!["body"]), StringComparison.Ordinal);
		Assert.Contains("src/002.diff.py", log, StringComparison.Ordinal);
		Assert.DoesNotContain("src/001.diff.py", log, StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_ABatchThatDidntAnswer_HoldsTheMergeEvenWithWholeReadsOfItsPieces()
	{
		// Reads in a batch whose review ended without an answer prove nothing was reviewed: counting them would drop the hold, and a
		// review that posts clean lets PR Auto-Merge merge pieces nobody reviewed.
		using var tmp = new TempFolder();
		string[] listed = ["001.diff", "002.diff 003.diff"];

		var (code, answer, log) = Batched(tmp, [Answer, null], listed, ReadEach(tmp, listed));

		Assert.Equal(0, code);
		var findings = answer!["findings"]!.AsArray();
		Assert.Equal([("diff", 0, "high")], Rows([.. findings.Skip(1).Select(finding => finding!.DeepClone())]));
		Assert.Contains("pieces 002.diff, 003.diff:", Text(findings[1]!["body"]), StringComparison.Ordinal);
		Assert.Contains("src/003.diff.py", log, StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_TwoBatchesFindingsOnOneLineWithOtherBodies_AreBothPosted()
	{
		// Only a finding the same in path, line and body is a repeat; two batches can find different things on one line.
		using var tmp = new TempFolder();
		var first = Overview("first");
		first["findings"] = Arr(Finding("a.py", 3, "one"));
		var second = Overview("second");
		second["findings"] = Arr(Finding("a.py", 3, "two"), Finding("a.py", 3, "one"));

		var (code, answer, _) = TwoBatches(tmp, first, second);

		Assert.Equal(0, code);
		Equal(Arr(Finding("a.py", 3, "one"), Finding("a.py", 3, "two")), answer["findings"]);
	}

	[Fact]
	public void AnswerCheck_TwoMalformedBatches_PostTheFirstOnesReason()
	{
		using var tmp = new TempFolder();
		var first = Obj(("summary", "s"));
		var second = Obj(("summary", "s"), ("findings", Arr(Obj(("path", "a.py"), ("line", "3"), ("body", "b")))));

		var (code, answer, _) = Batched(tmp, [Answer, first, second], ["001.diff", "002.diff", "003.diff"]);

		Assert.Equal(0, code);
		Equal(Obj(("malformed", "Claude's answer was withheld: findings is not a list")), answer);
	}

	[Fact]
	public void AnswerCheck_AnExecutionFileWithTwoResults_PostsTheLastOnesAnswer()
	{
		using var tmp = new TempFolder();
		var earlier = Obj(("summary", "earlier"), ("findings", Arr(Finding("a.py", 1, "old"))));
		var result = Obj(("type", "result"), ("subtype", "success"), ("structured_output", earlier));

		var run = Check(tmp, Answer, [Secret], messages: [result]);

		Assert.Equal(0, run.Code);
		Equal(Answer, run.Posted);
	}

	[Fact]
	public void AnswerCheck_OnlyALaterBatchAnswering_IsStillPosted()
	{
		using var tmp = new TempFolder();

		var (code, answer, _) = Batched(tmp, [null, Answer], Two, new() { [2] = ReadWholeOf(tmp, Two[1], "b") });

		Assert.Equal(0, code);
		Assert.Contains("pieces 001.diff:", Text(Last(answer!["findings"])!["body"]), StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_ALaterBatchsUnreadPiece_HoldsTheMerge()
	{
		using var tmp = new TempFolder();
		var reads = new Dictionary<int, JsonNode[]> { [1] = ReadWholeOf(tmp, "001.diff", "a"), [2] = ReadWholeOf(tmp, "002.diff", "b") };

		var (_, answer, _) = Batched(tmp, [Answer, Answer], ["001.diff", "002.diff 003.diff"], reads);

		Assert.Contains("pieces 003.diff:", Text(Last(answer!["findings"])!["body"]), StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_APieceReadByAnotherBatch_DoesntCount()
	{
		// Batch 2's pieces must be read in batch 2's review: batch 1 reading them proves nothing about batch 2's answer.
		using var tmp = new TempFolder();

		var (_, answer, _) = Batched(tmp, [Answer, Answer], Two, new() { [1] = ReadWholeOf(tmp, "001.diff 002.diff", "a") });

		Assert.Contains("pieces 002.diff:", Text(Last(answer!["findings"])!["body"]), StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_ASecretInAnyBatch_WithholdsTheWholeReview()
	{
		using var tmp = new TempFolder();

		var (code, answer, log) = Batched(tmp, [Answer, Summary("s " + Secret)], Two);

		Assert.Equal(0, code);
		Assert.Null(answer);
		Assert.StartsWith("::error::Claude's answer quotes", log, StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_AMalformedBatch_WithholdsTheWholeReview()
	{
		using var tmp = new TempFolder();

		var (code, answer, log) = Batched(tmp, [Answer, Obj(("summary", "s"))], Two);

		Assert.Equal(0, code);
		Assert.Equal(["malformed"], answer!.Select(pair => pair.Key));
		Assert.Contains("doesn't fit the schema", log, StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_ABatchThatAnsweredWithNoAnswerInItsFile_FailsTheStep()
	{
		using var tmp = new TempFolder();
		var folder = PiecesFolder(tmp);
		File.WriteAllText(Path.Combine(folder, "INDEX"), "x\n");
		var second = tmp.File("execution2.json");
		File.WriteAllText(second, "[]");

		var run = Check(tmp, Answer, [Secret], extra: new Dictionary<string, string>
		{
			["PIECES_DIR"] = folder,
			["BATCHES"] = "2",
			["EXECUTION_FILE_2"] = second,
			["ANSWERED_2"] = "true",
		});

		Assert.Equal((1, ""), (run.Code, run.Outputs["findings"]));
		Assert.Contains("answered batch 2, but its answer isn't", run.Out, StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_NoBatchThatCouldBeRead_FailsTheStep()
	{
		// The step runs because a Review step answered, but the batch count leaves it out.
		using var tmp = new TempFolder();

		var run = Check(tmp, Answer, [Secret], extra: new Dictionary<string, string> { ["BATCHES"] = "1", ["ANSWERED_1"] = "false" });

		Assert.Equal((1, ""), (run.Code, run.Outputs["findings"]));
		Assert.Contains("No answer of the 1 batch(es)", run.Out, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("", 1)]
	[InlineData("0", 1)]
	[InlineData("x", 1)]
	[InlineData("9", 4)]
	public void AnswerCheck_TheBatchCount_IsKeptBetweenOneAndTheReviewSteps(string batches, int counted)
	{
		using var tmp = new TempFolder();
		var extra = new Dictionary<string, string> { ["BATCHES"] = batches, ["PIECES_DIR"] = tmp.Path };
		for (var n = 1; n <= 4; n++)
			extra[$"LISTED_{n}"] = $"00{n}.diff";
		for (var n = 2; n <= 4; n++)
			extra[$"ANSWERED_{n}"] = "false";

		var run = Check(tmp, Answer, [Secret], extra: extra);

		var held = Text(Last(run.Posted["findings"])!["body"]);
		Assert.StartsWith("Claude Review didn't read all of diff pieces "
			+ string.Join(", ", Enumerable.Range(1, counted).Select(n => $"00{n}.diff")) + ":", held, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("3", 3)]
	[InlineData("4", 4)]
	[InlineData("5", 4)]
	public void AnswerCheck_TheReview_HasASectionForEachCountedBatchAndNoMore(string batches, int counted)
	{
		using var tmp = new TempFolder();
		var extra = new Dictionary<string, string> { ["BATCHES"] = batches, ["PIECES_DIR"] = tmp.Path };
		for (var n = 2; n <= 5; n++)
			extra[$"ANSWERED_{n}"] = "false";

		var posted = Check(tmp, Answer, [Secret], extra: extra).Posted;

		Assert.StartsWith($"Claude Review read this PR's diff in {counted} batches", Text(posted["overview"]), StringComparison.Ordinal);
		Assert.Equal(new Dictionary<int, string> { [1] = "s" }, BatchSections(Text(posted["overview"]), counted));
		Assert.Equal(Enumerable.Range(2, counted - 1).ToDictionary(n => n, _ => "This batch's review ended without an answer, so its pieces weren't reviewed."),
			BatchSections(Text(posted["not_reviewed"]), counted));
	}

	[Fact]
	public void AnswerCheck_AFindingTwoBatchesBothReport_IsPostedOnce()
	{
		using var tmp = new TempFolder();
		var same = Finding("a.py", 1, "one");
		var first = Summary("first", Arr(same.DeepClone(), Finding("a.py", 1, "other")));
		var second = Summary("second", Arr(same.DeepClone(), Finding("a.py", 2, "one"), Finding("a.py", 2, "one")));

		var (code, answer, _) = TwoBatches(tmp, first, second);

		// Only a repeat of an earlier batch's goes: the same line with another body, the same body on another line, and a batch's own
		// repeat stay.
		Assert.Equal(0, code);
		Equal(Arr(same.DeepClone(), Finding("a.py", 1, "other"), Finding("a.py", 2, "one"), Finding("a.py", 2, "one")), answer["findings"]);
	}

	[Fact]
	public void AnswerCheck_AFindingTwoBatchesGradeDifferently_IsPostedOnceWithTheFirstBatchsSeverity()
	{
		using var tmp = new TempFolder();
		var first = Finding("a.py", 1, "one", "high");

		var (code, answer, _) = TwoBatches(tmp, With(GoodAnswer, "findings", Arr(first.DeepClone())),
			With(GoodAnswer, "findings", Arr(With(first, "severity", "low"))));

		Assert.Equal(0, code);
		Equal(Arr(first.DeepClone()), answer["findings"]);
	}

	[Fact]
	public void AnswerCheck_AFindingWithAnotherPathThanAnEarlierBatchs_IsPosted()
	{
		using var tmp = new TempFolder();
		var first = Finding("a.py", 1, "one", "high");

		var (code, answer, _) = TwoBatches(tmp, With(GoodAnswer, "findings", Arr(first.DeepClone())),
			With(GoodAnswer, "findings", Arr(With(first, "path", "b.py"))));

		Assert.Equal(0, code);
		Equal(Arr(first.DeepClone(), With(first, "path", "b.py")), answer["findings"]);
	}

	[Fact]
	public void AnswerCheck_AFindingOneBatchReportsTwice_IsKeptAsItWas()
	{
		// One batch alone is posted as it answered, as before batches.
		using var tmp = new TempFolder();
		var same = Finding("a.py", 1, "one");

		var (code, posted, _) = Batched(tmp, [Summary("s", Arr(same.DeepClone(), same.DeepClone()))], ["001.diff"],
			new() { [1] = ReadWholeOf(tmp, "001.diff", "a") });

		Assert.Equal(0, code);
		Equal(Arr(same.DeepClone(), same.DeepClone()), posted!["findings"]);
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(0)]
	[InlineData(1)]
	public void AnswerCheck_ABatchsSummary_IsCutToItsShareWithANoteAndOnlyPastIt(int extra)
	{
		using var tmp = new TempFolder();
		var share = SummaryShare;
		var text = new string('x', share + extra);
		var findings = Arr(Finding("a.py", 1, new string('y', share)));

		var (code, answer, _) = TwoBatches(tmp, Summary(text, findings), Summary("second"));

		var sections = BatchSections(Text(answer["overview"]), 2);
		Assert.Equal((0, "second"), (code, sections[2]));
		Equal(findings, answer["findings"]);
		if (extra <= 0)
			Assert.Equal(text, sections[1]);
		else
		{
			// One line longer than the share: its start, quoted, room left only for a comment's closer.
			var part = QuotedPart(sections[1]);
			Assert.StartsWith("> x", part, StringComparison.Ordinal);
			Assert.Equal(['x'], part[2..].Distinct());
			Assert.Contains("was cut", sections[1], StringComparison.Ordinal);
			Assert.Equal(share - " -->".Length, sections[1].Length);
		}
	}

	[Fact]
	public void AnswerCheck_TheJoinedSummary_LeavesRoomForTheFindingsUnderGithubsLimit()
	{
		// A review's body is at most 65,536 characters; the findings outside the diff go in it after the summary, whole.
		using var tmp = new TempFolder();
		string[] listed = ["001.diff", "002.diff", "003.diff", "004.diff"];
		var reads = listed.Select((name, at) => (at + 1, ReadWholeOf(tmp, name, $"r{at + 1}"))).ToDictionary(pair => pair.Item1, pair => pair.Item2);

		var (code, answer, _) = Batched(tmp, [.. Enumerable.Range(0, 4).Select(_ => (JsonNode)Summary(new string('z', 100_000)))], listed, reads);

		Assert.Equal(0, code);
		Assert.True(Text(answer!["overview"]).Length <= 4 * SummaryShare + 200);
		Assert.True(4 * SummaryShare + 200 <= 65_536 - 20_000);
	}

	const string Cut = "\n\n_This batch";

	/// <summary>A cut section's summary part, before its note.</summary>
	static string QuotedPart(string section) => section[..section.IndexOf(Cut, StringComparison.Ordinal)];

	/// <summary>The first section of a two-batch review whose first batch answered summary, checked for its share and note.</summary>
	static string CutSection(TempFolder tmp, string summary)
	{
		var (code, answer, _) = TwoBatches(tmp, Summary(summary), Summary("second"));
		Assert.Equal(0, code);
		var sections = BatchSections(Text(answer["overview"]), 2);
		Assert.Equal("second", sections[2]);
		Assert.Contains("was cut", sections[1], StringComparison.Ordinal);
		// Room is kept for a comment's closer, so a section without one is that much shorter.
		var closed = QuotedPart(sections[1]).EndsWith(" -->", StringComparison.Ordinal);
		Assert.True(sections[1].Length <= SummaryShare - (closed ? 0 : " -->".Length));
		return sections[1];
	}

	[Theory]
	[InlineData("abc def gh")]
	[InlineData("abc def g")]
	[InlineData("abcdefghijklm")]
	public void AnswerCheck_ACut_EndsAtALinesEnd(string line)
	{
		// Lines of several lengths, so the share falls inside one.
		using var tmp = new TempFolder();

		var section = CutSection(tmp, string.Concat(Enumerable.Repeat(line + "\n", 2_000)));

		Assert.Equal([$"> {line}"], QuotedPart(section).Split('\n').Distinct());
	}

	[Fact]
	public void AnswerCheck_ALongLineAfterTheFirst_IsLeftOutWhole()
	{
		using var tmp = new TempFolder();

		Assert.Equal("> short", QuotedPart(CutSection(tmp, "short\n" + new string('y', 20_000))));
	}

	[Fact]
	public void AnswerCheck_ACutSummary_IsQuotedLineByLineBlankLinesToo()
	{
		// Markdown ends a code fence with the quote holding it, however the fence is indented, and the HTML parser a <details> at the
		// quote's end, so whatever the cut leaves open ends before the note.
		using var tmp = new TempFolder();

		var section = CutSection(tmp, "One.\n\n    - item\n\n      ```python\n" + string.Concat(Enumerable.Repeat("code = 1\n", 3_000)));

		var lines = QuotedPart(section).Split('\n');
		Assert.Equal(["> One.", ">", ">     - item", ">", ">       ```python", "> code = 1"], lines[..6]);
		Assert.All(lines, line => Assert.StartsWith(">", line, StringComparison.Ordinal));
		// A blank line ends the quote, and the note is a paragraph of its own after it.
		Assert.StartsWith(Cut, section[QuotedPart(section).Length..], StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_ALineThatWouldPassTheBudgetOnlyByItsNewline_IsLeftOut()
	{
		using var tmp = new TempFolder();
		var share = SummaryShare;
		var oneLine = CutSection(tmp, new string('x', share + 1));
		// What one line longer than the share keeps.
		var budget = QuotedPart(oneLine).Length;
		// The first line and 2,000 quoted "a" lines (4 characters with the newline before each) leave 3 characters of the budget, which
		// the next "a" line fits only without its newline.
		var first = budget - "> ".Length - 4 * 2_000 - 3;

		var part = QuotedPart(CutSection(tmp, new string('b', first) + string.Concat(Enumerable.Repeat("\na", 5_000))));

		Assert.Equal(2_000, part.Count(c => c == '\n'));
		Assert.Equal(budget - 3, part.Length);
	}

	[Theory]
	[InlineData("\r")]
	[InlineData("\r\n")]
	public void AnswerCheck_EveryLineMarkdownSeesInACutSummary_IsQuoted(string end)
	{
		// Markdown ends a line at "\r\n" and a lone "\r" too: one without its "> " would end the quote, and a fence on it would open
		// outside it.
		using var tmp = new TempFolder();

		var part = QuotedPart(CutSection(tmp, $"Intro{end}```python{end}" + string.Concat(Enumerable.Repeat($"code = 1{end}", 3_000))));

		Assert.DoesNotContain('\r', part);
		Assert.All(part.Split('\n'), line => Assert.StartsWith(">", line, StringComparison.Ordinal));
		Assert.Equal(["> Intro", "> ```python", "> code = 1"], part.Split('\n')[..3]);
	}

	[Fact]
	public void AnswerCheck_ACommentLeftOpenInACrlfSummary_IsClosedOnItsQuotedLine()
	{
		using var tmp = new TempFolder();

		var part = QuotedPart(CutSection(tmp, "Seen.\r\n<!-- hidden\r\n" + string.Concat(Enumerable.Repeat("still hidden\r\n", 1_000))));

		Assert.EndsWith("> still hidden -->", part, StringComparison.Ordinal);
		Assert.DoesNotContain('\r', part);
	}

	[Fact]
	public void AnswerCheck_ASummaryWithinTheShareOnceItsLineEndsAreOneCharacter_IsPostedWhole()
	{
		using var tmp = new TempFolder();

		var (code, answer, _) = TwoBatches(tmp, Summary(string.Concat(Enumerable.Repeat("a\r\n", 4_000))), Summary("second"));

		Assert.Equal(0, code);
		Assert.Equal(string.Concat(Enumerable.Repeat("a\n", 4_000)), BatchSections(Text(answer["overview"]), 2)[1]);
	}

	[Fact]
	public void AnswerCheck_Quoting_CountsTowardTheShare()
	{
		// Short lines nearly double when quoted; CutSection checks the share holds, this that it is filled.
		using var tmp = new TempFolder();

		var section = CutSection(tmp, string.Concat(Enumerable.Repeat("a\n", 6_000)));

		Assert.True(section.Length > SummaryShare - " -->".Length - "\n> a".Length);
	}

	[Fact]
	public void AnswerCheck_ACutInsideAnHtmlComment_ClosesItBeforeTheNote()
	{
		using var tmp = new TempFolder();

		var part = QuotedPart(CutSection(tmp, "Seen.\n<!-- hidden\n" + string.Concat(Enumerable.Repeat("still hidden\n", 1_000))));

		Assert.EndsWith(" -->", part, StringComparison.Ordinal);
		Assert.Equal(1, System.Text.RegularExpressions.Regex.Count(part, "-->"));
	}

	[Theory]
	[InlineData("<!-- a -->")]
	[InlineData("<!-->")]
	public void AnswerCheck_ACommentClosedBeforeTheCut_GetsNoCloser(string comment)
	{
		using var tmp = new TempFolder();

		var part = QuotedPart(CutSection(tmp, $"{comment}\n" + string.Concat(Enumerable.Repeat("plain\n", 3_000))));

		Assert.Equal(1, System.Text.RegularExpressions.Regex.Count(part, "-->"));
		Assert.False(part.EndsWith(" -->", StringComparison.Ordinal));
	}

	const string RowsCut = "later Changes, File and Advisory rows were left out";

	const string RowsCutTail = "its findings are whole._";

	/// <summary>The joined review of two batches, the first answering first; the second's fields are tiny.</summary>
	static JsonObject JoinedFirst(TempFolder tmp, JsonObject first)
	{
		var answer = Obj(("findings", Arr()));
		foreach (var (key, value) in first)
			answer[key] = value?.DeepClone();
		var (code, joined, _) = TwoBatches(tmp, answer, Obj(("overview", "second"), ("changes", Strings("s")), ("findings", Arr())));
		Assert.Equal(0, code);
		Assert.Equal("second", BatchSections(Text(joined["overview"]), 2)[2]);
		Assert.Equal("s", Text(Last(joined["changes"])));
		return joined;
	}

	/// <summary>The characters of batch 1's fields in a joined answer, its overview given.</summary>
	static int BatchSize(JsonObject answer, string overview) =>
		overview.Length
		+ (answer["changes"] is JsonArray changes ? changes.SkipLast(1).Sum(row => Text(row).Length) : 0)
		+ (answer["advisory"] is JsonArray advisory ? advisory.Sum(row => Text(row).Length) : 0)
		+ (answer["files"] is JsonArray files ? files.Sum(row => Text(row!["path"]).Length + Text(row!["description"]).Length) : 0);

	static string Section(JsonObject answer, string field = "overview") => BatchSections(Text(answer[field]), 2)[1];

	static JsonArray Repeat(string row, int count) => Strings([.. Enumerable.Repeat(row, count)]);

	[Fact]
	public void AnswerCheck_RowsPastABatchsShare_GoFilesFirstLastFirstWithANote()
	{
		using var tmp = new TempFolder();
		var files = Arr([.. Enumerable.Range(0, 4).Select(n => (JsonNode)Obj(("path", $"f{n}.py"), ("description", new string('d', 2_000))))]);
		var first = Obj(("overview", "o"), ("changes", Repeat(new string('c', 2_000), 2)), ("files", files), ("advisory", Strings(new string('a', 1_000))));

		var answer = JoinedFirst(tmp, first);

		var overview = Section(answer);
		Assert.StartsWith("o\n\n", overview, StringComparison.Ordinal);
		Assert.Contains(RowsCut, overview, StringComparison.Ordinal);
		Assert.Equal(["f0.py", "f1.py"], answer["files"]!.AsArray().Select(row => Text(row!["path"])));
		Assert.Equal(TextsOf(first["changes"]), TextsOf(answer["changes"])[..^1]);
		Equal(first["advisory"], answer["advisory"]);
		Assert.True(BatchSize(answer, overview) <= SummaryShare);
	}

	[Theory]
	[InlineData(2, 2)]
	[InlineData(3, 2)]
	public void AnswerCheck_ChangesThenAdvisory_GoOnceNoFilesAreLeft(int advisory, int kept)
	{
		using var tmp = new TempFolder();
		var first = Obj(("overview", "o"), ("changes", Repeat(new string('c', 4_000), 3)),
			("files", Arr(Obj(("path", "f.py"), ("description", new string('d', 4_000))))), ("advisory", Repeat(new string('a', 4_000), advisory)));

		var answer = JoinedFirst(tmp, first);

		var overview = Section(answer);
		Assert.False(answer.ContainsKey("files"));
		Assert.Equal(["s"], TextsOf(answer["changes"]));
		Assert.Equal(TextsOf(first["advisory"])[..kept], TextsOf(answer["advisory"]));
		Assert.Contains(RowsCut, overview, StringComparison.Ordinal);
		Assert.True(BatchSize(answer, overview) <= SummaryShare);
	}

	[Fact]
	public void AnswerCheck_FieldsWithinABatchsShare_AreKeptWhole()
	{
		using var tmp = new TempFolder();
		var first = Obj(("overview", "o"), ("changes", Strings(new string('c', 3_000))),
			("files", Arr(Obj(("path", "f.py"), ("description", new string('d', 3_000))))), ("advisory", Strings(new string('a', 3_000))));

		var answer = JoinedFirst(tmp, first);

		Assert.DoesNotContain(RowsCut, Text(answer["overview"]), StringComparison.Ordinal);
		Equal(first["files"], answer["files"]);
		Equal(first["advisory"], answer["advisory"]);
	}

	[Fact]
	public void AnswerCheck_ALongOverviewAndNotReviewed_AreCutOnceNoRowsAreLeft()
	{
		using var tmp = new TempFolder();
		var share = SummaryShare;
		var first = Obj(("overview", string.Concat(Enumerable.Repeat("o\n", share))), ("changes", Strings(new string('c', 100))),
			("not_reviewed", string.Concat(Enumerable.Repeat("n\n", share))));

		var answer = JoinedFirst(tmp, first);

		var (overview, notReviewed) = (Section(answer), Section(answer, "not_reviewed"));
		Assert.Equal(["s"], TextsOf(answer["changes"]));
		Assert.EndsWith(RowsCutTail, overview, StringComparison.Ordinal);
		Assert.Contains("was cut", overview, StringComparison.Ordinal);
		Assert.Contains("was cut", notReviewed, StringComparison.Ordinal);
		Assert.True(notReviewed.Length <= share / 4);
		Assert.True(overview.Length + notReviewed.Length <= share);
		Assert.StartsWith("> n", QuotedPart(notReviewed), StringComparison.Ordinal);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	public void AnswerCheck_ABatchAnsweringASummaryAndAnOverview_GetsBothInItsSection(int extra)
	{
		using var tmp = new TempFolder();
		var share = SummaryShare;
		var first = Obj(("summary", new string('s', 10)), ("overview", new string('o', share - 13 + extra)), ("changes", Strings("c")));

		var answer = JoinedFirst(tmp, first);

		// Both count toward the share, with the blank line between them: one more character and the row goes.
		var section = Section(answer);
		if (extra == 0)
		{
			Assert.Equal(new string('s', 10) + "\n\n" + Text(first["overview"]), section);
			Assert.Equal(["c", "s"], TextsOf(answer["changes"]));
		}
		else
		{
			// The overview, one line too long to fit quoted after the summary, is left out whole.
			Assert.Equal("> " + new string('s', 10) + "\n>", QuotedPart(section));
			Assert.Contains(RowsCut, section, StringComparison.Ordinal);
			Assert.Equal(["s"], TextsOf(answer["changes"]));
		}
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(0)]
	[InlineData(1)]
	public void AnswerCheck_ABatch_IsKeptWholeUpToItsShareAndLosesARowPastIt(int extra)
	{
		using var tmp = new TempFolder();
		var changed = new string('c', SummaryShare - 1 + extra);

		var answer = JoinedFirst(tmp, Obj(("overview", "o"), ("changes", Strings(changed))));

		var overview = Section(answer);
		if (extra <= 0)
		{
			Assert.Equal("o", overview);
			Assert.Equal([changed, "s"], TextsOf(answer["changes"]));
		}
		else
		{
			Assert.Equal("o" + RowsCutNote, overview);
			Assert.Equal(["s"], TextsOf(answer["changes"]));
		}
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(0)]
	[InlineData(1)]
	public void AnswerCheck_AKeptRow_LeavesRoomForTheRowsNote(int extra)
	{
		using var tmp = new TempFolder();
		var (share, note) = (SummaryShare, RowsCutNote);
		var kept = new string('c', share - 1 - note.Length + extra);

		var answer = JoinedFirst(tmp, Obj(("overview", "o"), ("changes", Strings(kept, new string('d', share)))));

		var overview = Section(answer);
		Assert.Equal("o" + note, overview);
		Assert.Equal(extra <= 0 ? [kept, "s"] : ["s"], TextsOf(answer["changes"]));
		Assert.True(BatchSize(answer, overview) <= share);
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(0)]
	[InlineData(1)]
	public void AnswerCheck_AnOverview_IsCutOnlyPastWhatTheRowsNoteLeaves(int extra)
	{
		using var tmp = new TempFolder();
		var (share, note) = (SummaryShare, RowsCutNote);
		var text = new string('o', share - note.Length + extra);

		var answer = JoinedFirst(tmp, Obj(("overview", text), ("changes", Strings(new string('c', share)))));

		var overview = Section(answer);
		Assert.Equal(["s"], TextsOf(answer["changes"]));
		Assert.EndsWith(note, overview, StringComparison.Ordinal);
		if (extra <= 0)
			Assert.Equal(text + note, overview);
		else
		{
			Assert.StartsWith("> o", QuotedPart(overview), StringComparison.Ordinal);
			Assert.Contains("was cut", overview, StringComparison.Ordinal);
			Assert.True(overview.Length <= share);
		}
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(0)]
	[InlineData(1)]
	public void AnswerCheck_NotReviewed_IsCutToAQuarterOfTheShareBeforeRowsGo(int extra)
	{
		using var tmp = new TempFolder();
		var share = SummaryShare;
		var quarter = share / 4;
		var notReviewed = new string('n', quarter + extra);
		// A batch that fits its share keeps not_reviewed whole; one past it, by not_reviewed alone, has it cut and keeps the rest.
		var first = Obj(("overview", new string('o', share - quarter - 1)), ("changes", Strings("c")), ("not_reviewed", notReviewed));

		var answer = JoinedFirst(tmp, first);

		var section = Section(answer, "not_reviewed");
		Assert.Equal(Text(first["overview"]), Section(answer));
		Assert.Equal(["c", "s"], TextsOf(answer["changes"]));
		if (extra <= 0)
			Assert.Equal(notReviewed, section);
		else
		{
			// Cut to the quarter: one line longer than it keeps all it can, room left only for a comment's closer.
			Assert.StartsWith("> n", QuotedPart(section), StringComparison.Ordinal);
			Assert.Contains("was cut", section, StringComparison.Ordinal);
			Assert.Equal(quarter - " -->".Length, section.Length);
		}
	}

	[Fact]
	public void AnswerCheck_ANotReviewedPastAQuarterInABatchWithinItsShare_IsKeptWhole()
	{
		using var tmp = new TempFolder();
		var notReviewed = new string('n', SummaryShare / 4 + 500);

		var answer = JoinedFirst(tmp, Obj(("overview", "o"), ("changes", Strings("c")), ("not_reviewed", notReviewed)));

		Assert.Equal(notReviewed, Section(answer, "not_reviewed"));
		Assert.Equal(["c", "s"], TextsOf(answer["changes"]));
	}

	[Fact]
	public void AnswerCheck_ALongNotReviewed_IsCutAndShortRowsAreKept()
	{
		using var tmp = new TempFolder();
		var first = Obj(("overview", "o"), ("changes", Strings(new string('c', 100))), ("files", Arr(Obj(("path", "f.py"), ("description", "d")))),
			("not_reviewed", string.Concat(Enumerable.Repeat("n\n", SummaryShare))));

		var answer = JoinedFirst(tmp, first);

		Assert.Equal([new string('c', 100), "s"], TextsOf(answer["changes"]));
		Equal(first["files"], answer["files"]);
		Assert.DoesNotContain(RowsCut, Text(answer["overview"]), StringComparison.Ordinal);
		Assert.Contains("was cut", Section(answer, "not_reviewed"), StringComparison.Ordinal);
	}
}
