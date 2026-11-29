using System.Numerics;

namespace Baseline.Tests;

// This repo's .github/scripts/DraftRelease.cs: test_draft_release.py's tests, one method each (renamed to Method_Scenario_Expected here), with
// the same cases and assertions, and the port's own after them. In the scripts' namespace, Baseline, beside their Script and Arguments. The
// tests that hold the markers to the planner's source_pr_of() ask ReleasePost.cs, which release_queue.cs reads them with.
public sealed class DraftReleaseTests : IDisposable
{
	const string Notes = "Source PR: #15\nSource PR URL: https://example.test/pull/15";

	// pytest's tmp_path: a folder of the test's own, removed when it ends.
	readonly string tmp = Directory.CreateTempSubdirectory("draft-release.").FullName;

	public void Dispose() => Directory.Delete(tmp, true);

	// release_post.source_pr_of({"body": body}), which the planner reads the markers with: ReleasePost.SourcePrOf since the cut-over
	// (mpaulosky/Application_Factory#128). The PR number, or null for None.
	static BigInteger? SourcePrOf(string body) => ReleasePost.SourcePrOf(new System.Text.Json.Nodes.JsonObject { ["body"] = body });

	// main(args) with stdin's text: (exit code, stdout, stderr).
	static (int Code, string Out, string Err) RunMain(string[] args, string stdin)
	{
		StringWriter stdout = new(), stderr = new();
		var code = DraftRelease.Run(args, () => stdin, stdout, stderr);
		return (code, stdout.ToString(), stderr.ToString());
	}

	[Fact]
	public void PublishBody_DraftWithoutAMarker_AppendsTheNotes()
	{
		var body = DraftRelease.PublishBody("Hand-written notes.", 15, Notes);

		Assert.Equal($"Hand-written notes.\n\n{Notes}\n", body);
	}

	[Fact]
	public void PublishBody_EmptyDraft_ReturnsJustTheNotes()
	{
		Assert.Equal($"{Notes}\n", DraftRelease.PublishBody("", 15, Notes));
		Assert.Equal($"{Notes}\n", DraftRelease.PublishBody(null, 15, Notes));
	}

	[Fact]
	public void PublishBody_DraftNamingThisPrOnItsOwnLine_ReturnsItUnchanged()
	{
		var body = "Notes.\n\n  Source PR: #15  \nMerge commit: abc";

		Assert.Equal(body, DraftRelease.PublishBody(body, 15, Notes));
	}

	[Fact]
	public void PublishBody_CrlfDraftNamingThisPr_ReturnsItUnchanged()
	{
		var body = "Notes.\r\nSource PR: #15\r\nMerge commit: abc\r\n";

		Assert.Equal(body, DraftRelease.PublishBody(body, 15, Notes));
	}

	[Fact]
	public void PublishBody_DraftNamingThisPrInsideALongerLine_AddsItsOwnLine()
	{
		var body = "- Source PR: #15";

		var result = DraftRelease.PublishBody(body, 15, Notes);

		Assert.Equal($"{body}\n\n{Notes}\n", result);
		Assert.Equal(15, SourcePrOf(result));
	}

	[Theory]
	[InlineData("Source PR: #5")]
	[InlineData("- Source PR: #5")]
	[InlineData("Notes.\nSource PR: #15\nSource PR: #5")]
	[InlineData("Source PR: #150")]
	[InlineData("Source PR: #1")]
	public void PublishBody_DraftNamingAnotherPr_Throws(string body) => Assert.Throws<OtherPrError>(() => DraftRelease.PublishBody(body, 15, Notes));

	[Fact]
	public void PublishBody_SimilarPrNumber_MatchesOnlyTheExactNumber()
	{
		// PR 5 against a draft naming #15 and #50, and the reverse.
		Assert.Contains("#15", Assert.Throws<OtherPrError>(() => DraftRelease.PublishBody("Source PR: #15", 5, Notes)).Message);
		Assert.Contains("#5,", Assert.Throws<OtherPrError>(() => DraftRelease.PublishBody("Source PR: #5", 50, Notes)).Message);
	}

	[Theory]
	[InlineData("Source PR: #7")]
	[InlineData("- Source PR: #7 (manual)")]
	[InlineData("x\n  Source PR: #7\n")]
	[InlineData("**Source PR:** [#7](url)")]
	public void NamedPrs_Markers_MatchThePlanner(string body)
	{
		var named = DraftRelease.NamedPrs(body);
		BigInteger? first = named.Count > 0 ? named[0] : null;

		Assert.Equal(SourcePrOf(body), first);
	}

	[Fact]
	public void Run_DraftAndNotes_PrintsTheBody()
	{
		var notes = Path.Join(tmp, "notes.txt");
		File.WriteAllText(notes, $"{Notes}\n");

		var (code, output, _) = RunMain(["--pr", "15", "--notes-file", notes], "Draft.");

		Assert.Equal(0, code);
		Assert.Equal($"Draft.\n\n{Notes}\n", output);
	}

	[Fact]
	public void Run_DraftNamingAnotherPr_FailsWithTheErrorOnStderr()
	{
		var notes = Path.Join(tmp, "notes.txt");
		File.WriteAllText(notes, Notes);

		var (code, output, err) = RunMain(["--pr", "15", "--tag", "v1.2.3", "--notes-file", notes], "Source PR: #5");

		Assert.Equal(1, code);
		Assert.Equal("", output);
		Assert.Contains("::error::The draft Release v1.2.3 names PR #5, not #15.", err);
	}

	// The port's own: what Python's \d and int() read that .NET's Regex and int.Parse don't, held to the planner.

	[Theory]
	[InlineData("Source PR: #\U0001D7D2\U0001D7D0")]
	[InlineData("Source PR: #\u0664\u0662 and Source PR: #7")]
	[InlineData("Source PR: #042")]
	[InlineData("Source PR: #123456789012345678901234567890")]
	[InlineData("Source PR: #")]
	[InlineData("Source PR: #Source PR: #9")]
	[InlineData("")]
	public void NamedPrs_MarkersWithAnyDecimalDigits_MatchThePlanner(string body)
	{
		var named = DraftRelease.NamedPrs(body);
		BigInteger? first = named.Count > 0 ? named[0] : null;

		Assert.Equal(SourcePrOf(body), first);
	}

	[Fact]
	public void NamedPrs_SeveralMarkers_NamesEachInOrder() =>
			Assert.Equal([42, 7, 42], DraftRelease.NamedPrs("Source PR: #\U0001D7D2\U0001D7D0\nSource PR: #7 Source PR: #0042"));

	[Theory]
	[InlineData("Source PR: #42", 42)]
	[InlineData("Source PR: #-42", -42)]
	[InlineData("Source PR: #0", 0)]
	public void PublishBody_ThisPrsNumberOnItsOwnLine_IsItsMarker(string body, int pr) =>
			// A negative or zero --pr is int() too, and its marker is str() of it: "#-42" names no PR, so it is that one's own line.
			Assert.Equal(body, DraftRelease.PublishBody(body, pr, Notes));

	[Fact]
	public void PublishBody_NegativePr_IsAnotherPrThanItsNumber() =>
			Assert.Equal("names PR #42, not #-42", Assert.Throws<OtherPrError>(() => DraftRelease.PublishBody("Source PR: #42", -42, Notes)).Message);

	[Fact]
	public void Run_NotesFile_ReadsItAsUtf8TranslatingLineEndingsAndKeepingTheBom()
	{
		var notes = Path.Join(tmp, "notes.txt");
		File.WriteAllBytes(notes, [0xef, 0xbb, 0xbf, (byte)'a', (byte)'\r', (byte)'\n', (byte)'b', (byte)'\r', (byte)'c', (byte)'\r', (byte)'\n', (byte)'\n']);

		var (code, output, _) = RunMain(["--pr", "15", "--notes-file", notes], "");

		Assert.Equal(0, code);
		Assert.Equal("\ufeffa\nb\nc\n", output);
	}

	[Fact]
	public void Run_NotesThatAreNotUtf8_Fails()
	{
		var notes = Path.Join(tmp, "notes.txt");
		File.WriteAllBytes(notes, [0xff]);

		Assert.Throws<System.Text.DecoderFallbackException>(() => RunMain(["--pr", "15", "--notes-file", notes], ""));
	}

	[Fact]
	public void Run_MissingNotesFile_FailsBeforeReadingStdin()
	{
		var read = false;

		Assert.Throws<FileNotFoundException>(() => DraftRelease.Run(["--pr", "15", "--notes-file", Path.Join(tmp, "missing")], () =>
		{
			read = true;
			return "";
		}, new StringWriter(), new StringWriter()));
		Assert.False(read);
	}

	[Fact]
	public void Run_DraftWithoutATag_NamesIt()
	{
		var notes = Path.Join(tmp, "notes.txt");
		File.WriteAllText(notes, Notes);

		var (code, _, err) = RunMain(["--pr", "15", "--notes-file", notes], "Source PR: #5");

		Assert.Equal(1, code);
		Assert.Equal("::error::The draft Release the draft names PR #5, not #15. Fix or delete the draft, then re-run.\n", err);
	}

	[Theory]
	[InlineData("x", "argument --pr: invalid int value: 'x'")]
	[InlineData("it's", "argument --pr: invalid int value: \"it's\"")]
	[InlineData("1__5", "argument --pr: invalid int value: '1__5'")]
	public void Run_PrThatIsNotAnInt_FailsWithAUsageError(string pr, string error)
	{
		var (code, output, err) = RunMain(["--pr", pr, "--notes-file", "unread"], "");

		Assert.Equal(2, code);
		Assert.Equal("", output);
		Assert.Equal($"usage: draft_release.cs [-h] --pr PR --notes-file NOTES_FILE [--tag TAG]\ndraft_release.cs: error: {error}\n", err);
	}

	[Fact]
	public void Run_Help_PrintsTheUsage()
	{
		var (code, output, _) = RunMain(["--help"], "");

		Assert.Equal(0, code);
		Assert.StartsWith("usage: draft_release.cs [-h] --pr PR --notes-file NOTES_FILE [--tag TAG]\n\nPrint the body to publish a draft Release with", output);
		Assert.Contains("  --pr PR               the PR being released\n", output);
	}
}
