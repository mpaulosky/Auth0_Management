using System.Text.Json.Nodes;

using Workflows.Tests.Support;

using static Workflows.Tests.ClaudeReview.AnswerCheck;

namespace Workflows.Tests.ClaudeReview;

// The answer check's hold on pieces Claude didn't read whole, and on files nobody read: a finding that holds the merge.
//
// Ported from .github/scripts/tests/test_claude_review_workflow.py (#4); docs/migration/pytest-map-claude-review.tsv maps each case.
public class AnswerHoldTests
{
	[Fact]
	public void AnswerCheck_PiecesReadWhole_HoldNothing()
	{
		using var tmp = new TempFolder();
		var folder = PiecesFolder(tmp);

		var (added, log) = Hold(tmp, [.. ReadOf(folder, "001.diff", "a"), .. ReadOf(folder, "002.diff", "b")], listed: "001.diff 002.diff");

		Assert.Empty(added);
		Assert.DoesNotContain("::warning::", log, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("token-cap")]
	[InlineData("part")]
	[InlineData("error")]
	[InlineData("never")]
	[InlineData("elsewhere")]
	public void AnswerCheck_AListedPieceNotReadWhole_HoldsTheMerge(string shape)
	{
		using var tmp = new TempFolder();
		var folder = PiecesFolder(tmp);
		JsonNode[] reads = shape switch
		{
			// Cut at the token cap: the text carries no banner, only the tool's account says so.
			"token-cap" => ReadOf(folder, "002.diff", "b", Obj(("numLines", 12), ("truncatedByTokenCap", true))),
			"part" => ReadOf(folder, "002.diff", "b", Obj(("startLine", 30), ("numLines", 11))),
			"error" => ReadOf(folder, "002.diff", "b", error: "File content (31000 tokens) exceeds maximum allowed tokens (25000)."),
			"never" => [],
			// The same name somewhere else isn't the piece.
			_ => ReadOf(Path.GetDirectoryName(folder)!, "002.diff", "b"),
		};

		var (added, log) = Hold(tmp, [.. ReadOf(folder, "001.diff", "a"), .. reads], listed: "001.diff 002.diff");

		Assert.Equal([("diff", 0, "high")], Rows(added));
		Assert.Contains("didn't read all of diff pieces 002.diff:", Text(added[0]!["body"]), StringComparison.Ordinal);
		Assert.Contains("merge by hand", Text(added[0]!["body"]), StringComparison.Ordinal);
		// The log names the piece's files, with workflow commands stopped around the PR's paths.
		var listed = Stopped(log);
		Assert.Contains("src/app.py", listed, StringComparison.Ordinal);
		Assert.Contains("\"src/odd\\tname.py\"", listed, StringComparison.Ordinal);
		Assert.DoesNotContain("ci.yml", listed, StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_TwoResultsInOneMessage_DontCountAsReadWhole()
	{
		using var tmp = new TempFolder();
		var folder = PiecesFolder(tmp);
		var (first, second) = (ReadOf(folder, "001.diff", "a"), ReadOf(folder, "002.diff", "b"));
		second[1]["message"]!["content"]!.AsArray().Insert(0, first[1]["message"]!["content"]![0]!.DeepClone());

		var (added, _) = Hold(tmp, [first[0], second[0], second[1]], listed: "001.diff 002.diff");

		Assert.Contains("pieces 001.diff, 002.diff:", Text(added[0]!["body"]), StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_PiecesPastTheBudget_HoldTheMerge()
	{
		using var tmp = new TempFolder();

		var (added, log) = Hold(tmp, ReadOf(PiecesFolder(tmp), "001.diff", "a"), listed: "001.diff", skipped: "003.diff");

		Assert.Contains("pieces 003.diff:", Text(added[0]!["body"]), StringComparison.Ordinal);
		Assert.Equal("high", Text(added[0]!["severity"]));
		Assert.Contains("README.md", log, StringComparison.Ordinal);
		Assert.DoesNotContain("src/app.py", log, StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_FilesNobodyRead_HoldTheMerge()
	{
		using var tmp = new TempFolder();

		var (added, log) = Hold(tmp, ReadOf(PiecesFolder(tmp), "001.diff", "a"), listed: "001.diff", held: "2");

		Assert.Equal([("diff", 0, "high")], Rows(added));
		Assert.Contains("didn't read 2 changed file(s)", Text(added[0]!["body"]), StringComparison.Ordinal);
		Assert.Contains("merge by hand", Text(added[0]!["body"]), StringComparison.Ordinal);
		var listed = Stopped(log);
		Assert.Contains("dist/index.js", listed, StringComparison.Ordinal);
		Assert.Contains("lib/Tool.dll", listed, StringComparison.Ordinal);
		Assert.DoesNotContain("yarn.lock", listed, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("")]
	[InlineData("0")]
	public void AnswerCheck_NoHeldFiles_HoldNothing(string held)
	{
		using var tmp = new TempFolder();

		var (added, log) = Hold(tmp, ReadOf(PiecesFolder(tmp), "001.diff", "a"), listed: "001.diff", held: held);

		Assert.Empty(added);
		Assert.DoesNotContain("::warning::", log, StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_AnAnswerWithoutFindings_GetsNoHold()
	{
		// A malformed answer becomes the placeholder; adding to it would let it through as findings.
		using var tmp = new TempFolder();

		var run = Check(tmp, Obj(("summary", "s")), [Secret], extra: new Dictionary<string, string>
		{
			["PIECES_DIR"] = tmp.Path,
			["LISTED_1"] = "001.diff",
			["SKIPPED"] = "002.diff",
		});

		Assert.Equal(0, run.Code);
		Assert.Equal(["malformed"], run.Posted.Select(pair => pair.Key));
	}
}
