using System.Text;
using System.Text.Json;

namespace Workflows.Tests.Support;

// StepRecordings: which runs it records, which files count as the run's, what it replaces so a recording holds across runs, how it
// writes a part, and how it puts the files back between a ported step's two runs.
public class StepRecordingsTests
{
	static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

	static string Apply(StepRecordings.Normalizer normalizer, string text) => Encoding.UTF8.GetString(normalizer.Apply(Utf8(text)));

	static WorkflowStep Step(string workflow, string? id, string? name) => new(workflow, id, name, "true\n", new Dictionary<string, string>());

	[Fact]
	public void StepName_TheNotesStep_IsRecordedUnderItsId() =>
		Assert.Equal("notes", StepRecordings.StepName(Step("claude-review.yml", "notes", "Read the author's accepted findings")));

	[Fact]
	public void StepName_TheWarnStep_IsRecordedByItsName() =>
		Assert.Equal("warn", StepRecordings.StepName(Step("claude-review.yml", null, "Warn when Claude didn't review")));

	// The steps a later part of #7 ports are recorded in that part.
	[Theory]
	[InlineData("claude-review.yml", "check", null)]
	[InlineData("claude-review.yml", "diff", null)]
	[InlineData("claude-review.yml", "resolved", null)]
	[InlineData("claude-review.yml", "answer", null)]
	[InlineData("claude-review.yml", "post", null)]
	[InlineData("pr-automerge.yml", "notes", null)]
	[InlineData("claude-review.yml", null, null)]
	public void StepName_AnyOtherStep_IsNotRecorded(string workflow, string? id, string? name) =>
		Assert.Null(StepRecordings.StepName(Step(workflow, id, name)));

	[Fact]
	public void Normalizer_ARandomDelimiterOrNonce_IsNumberedByFirstAppearance()
	{
		var normalizer = new StepRecordings.Normalizer("");

		var text = Apply(normalizer, "notes<<EOF_00112233445566aa\nREVIEW-NOTES-0123456789abcdef\nx\nREVIEW-NOTES-0123456789abcdef\nEOF_00112233445566aa\n");

		Assert.Equal("notes<<EOF_<R1>\nREVIEW-NOTES-<R2>\nx\nREVIEW-NOTES-<R2>\nEOF_<R1>\n", text);
	}

	[Fact]
	public void Normalizer_ATokenThatIsInTheInputs_IsKept()
	{
		var normalizer = new StepRecordings.Normalizer("a body with EOF_0123456789abcdef in it");

		Assert.Equal("EOF_0123456789abcdef EOF_<R1>", Apply(normalizer, "EOF_0123456789abcdef EOF_fedcba9876543210"));
	}

	[Fact]
	public void Normalizer_AShaOrALongerRun_IsKept()
	{
		var sha = new string('b', 40);

		Assert.Equal($"{sha} EOF_{sha}\n", Apply(new StepRecordings.Normalizer(""), $"{sha} EOF_{sha}\n"));
	}

	[Fact]
	public void Normalizer_TheNumbering_RunsAcrossEveryPartOfTheRun()
	{
		var normalizer = new StepRecordings.Normalizer("");

		Assert.Equal("EOF_<R1>", Apply(normalizer, "EOF_1111111111111111"));
		Assert.Equal("EOF_<R2> EOF_<R1>", Apply(normalizer, "EOF_2222222222222222 EOF_1111111111111111"));
	}

	[Fact]
	public void Normalizer_AFolderUnderTheTempFolder_IsNumbered()
	{
		using var one = new TempFolder();
		using var two = new TempFolder();
		var normalizer = new StepRecordings.Normalizer("");

		var text = Apply(normalizer, $"{two.Path}/a {one.Path}/b {two.Path}\n");

		Assert.Equal("<TMP1>/a <TMP2>/b <TMP1>\n", text);
	}

	[Fact]
	public void Normalizer_OtherBytes_PassThroughUnchanged()
	{
		byte[] bytes = [0xff, 0x00, 0xc3, 0xa9, (byte)'\r', (byte)'\n'];

		Assert.Equal(bytes, new StepRecordings.Normalizer("").Apply(bytes));
	}

	[Fact]
	public void Roots_TheWorkingFolderAndEachAbsolutePathOutsideTheCheckout_CountButNotOneInsideAnother()
	{
		using var tmp = new TempFolder();
		var work = tmp.Folder("work");
		var runner = tmp.Folder("runner");
		var output = Path.Combine(runner, "output");
		var calls = tmp.File("calls");
		File.WriteAllText(calls, "");

		var roots = StepRecordings.Roots(new Dictionary<string, string>
		{
			["PATH"] = Fakes.OnPath("PullDescription"),
			["RUNNER_TEMP"] = runner,
			["GITHUB_OUTPUT"] = output,
			["FAKE_CALLS"] = calls,
			["FAKE_DIR"] = Fakes.Folder("PullDescription"),
			["REPOSITORY"] = "o/r",
			["MISSING"] = "/no/such/folder/file",
		}, work);

		Assert.Equal([("work", Processes.Resolved(work)), ("FAKE_CALLS", Processes.Resolved(calls)), ("RUNNER_TEMP", Processes.Resolved(runner))],
			roots.OrderBy(root => root.Label == "work" ? "" : root.Label, StringComparer.Ordinal));
	}

	[Fact]
	public void Snapshot_ListsFilesUnderEachRoot_LeavingOutGit()
	{
		using var tmp = new TempFolder();
		var work = tmp.Folder("work");
		Directory.CreateDirectory(Path.Combine(work, ".git"));
		File.WriteAllText(Path.Combine(work, ".git", "HEAD"), "x");
		Directory.CreateDirectory(Path.Combine(work, "diff"));
		File.WriteAllText(Path.Combine(work, "diff", "001.diff"), "piece");
		var output = tmp.File("output");
		File.WriteAllText(output, "out");

		var files = StepRecordings.Snapshot([("work", work), ("GITHUB_OUTPUT", output)]);

		Assert.Equal(["GITHUB_OUTPUT", "work/diff/001.diff"], files.Keys.Order(StringComparer.Ordinal));
		Assert.Equal("piece", Encoding.UTF8.GetString(files["work/diff/001.diff"]));
	}

	[Fact]
	public void Restore_PutsBackWhatARunChanged_AndRemovesWhatItMade()
	{
		using var tmp = new TempFolder();
		var work = tmp.Folder("work");
		File.WriteAllText(Path.Combine(work, "changed"), "before");
		File.WriteAllText(Path.Combine(work, "removed"), "kept");
		var output = tmp.File("output");
		var before = StepRecordings.Take(new Dictionary<string, string> { ["GITHUB_OUTPUT"] = output }, null, work);

		File.WriteAllText(Path.Combine(work, "changed"), "after");
		File.Delete(Path.Combine(work, "removed"));
		Directory.CreateDirectory(Path.Combine(work, "made", "deeper"));
		File.WriteAllText(Path.Combine(work, "made", "deeper", "file"), "x");
		File.WriteAllText(output, "notes<<EOF\n");
		before.Restore();

		Assert.Equal(["changed", "removed"], Directory.EnumerateFileSystemEntries(work).Select(Path.GetFileName).Order(StringComparer.Ordinal));
		Assert.Equal("before", File.ReadAllText(Path.Combine(work, "changed")));
		Assert.Equal("kept", File.ReadAllText(Path.Combine(work, "removed")));
		Assert.False(File.Exists(output));
	}

	static string PartOf(byte[] content)
	{
		using var buffer = new MemoryStream();
		using (var json = new Utf8JsonWriter(buffer))
			StepRecordings.Part(json, content);
		return Encoding.UTF8.GetString(buffer.ToArray());
	}

	[Fact]
	public void Part_UTF8_IsItsText_AndAnythingElseItsBase64()
	{
		Assert.Equal("\"a\\nb\"", PartOf(Utf8("a\nb")));
		Assert.Equal("{\"base64\":\"/2E=\"}", PartOf([0xff, (byte)'a']));
	}

	[Fact]
	public void Part_OverTheLimit_KeepsItsHashAndLength_AndOneAtTheLimitStaysWhole()
	{
		var big = new byte[StepRecordings.MaxKept + 1];
		var atLimit = Utf8(new string('a', StepRecordings.MaxKept));

		Assert.Equal($"{{\"sha256\":\"{Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(big))}\",\"length\":{big.Length}}}", PartOf(big));
		Assert.Equal($"\"{new string('a', StepRecordings.MaxKept)}\"", PartOf(atLimit));
	}

	// A recording is one of Claude Review's diff pieces at most (MAX_PIECE_BYTES in its diff step), so the PR that records a step stays
	// within the size check's target (#192) rather than spend pieces on bytes a hash pins as well.
	[Fact]
	public void Recordings_EachFitsInOneOfClaudeReviewsDiffPieces()
	{
		var workflow = File.ReadAllText(Repo.Path(".github", "workflows", "claude-review.yml"));
		var limit = int.Parse(System.Text.RegularExpressions.Regex.Match(workflow, @"\bMAX_PIECE_BYTES = ([0-9_]+)").Groups[1].Value.Replace("_", "", StringComparison.Ordinal),
			System.Globalization.CultureInfo.InvariantCulture);
		var recordings = Directory.GetFiles(StepRecordings.Folder, "*.jsonl");

		Assert.NotEmpty(recordings);
		Assert.All(recordings, file => Assert.True(new FileInfo(file).Length <= limit,
			$"{Path.GetFileName(file)} is {new FileInfo(file).Length} bytes, over a diff piece's {limit}"));
	}

	[Fact]
	public void Differences_NamesEachFieldThatDiffers_WithItsFirstDifferentLine() =>
		Assert.Equal("code differs: recorded \"0\", this run \"1\"\nstdout differs:\n  line 2, recorded: \"b\"\n  line 2, this run: \"c\"",
			StepRecordings.Differences("{\"code\":0,\"stdout\":\"a\\nb\\n\",\"files\":{}}", "{\"code\":1,\"stdout\":\"a\\nc\\n\",\"files\":{}}"));

	[Fact]
	public void Differences_NamesAFileOnlyOneSideHas() =>
		Assert.Equal("files.GITHUB_OUTPUT: recorded, but this run has none",
			StepRecordings.Differences("{\"files\":{\"GITHUB_OUTPUT\":\"x\"}}", "{\"files\":{}}"));
}
