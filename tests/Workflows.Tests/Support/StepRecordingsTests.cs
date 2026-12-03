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

	// Part B of #7 ports the merge-from-main check and the resolved threads.
	[Theory]
	[InlineData("check", "Skip a stale head, or a clean merge of main into a reviewed commit")]
	[InlineData("resolved", "Read the PR's resolved review threads")]
	public void StepName_PartBsSteps_AreRecordedUnderTheirIds(string id, string name) =>
		Assert.Equal(id, StepRecordings.StepName(Step("claude-review.yml", id, name)));

	// Part C of #7 records the diff step, from DiffParityTests alone (DiffRepo.Split with recorded: true).
	[Fact]
	public void StepName_TheDiffStep_IsRecordedUnderItsId() =>
		Assert.Equal("diff", StepRecordings.StepName(Step("claude-review.yml", "diff", "Write the PR's diff")));

	// Part D of #7 ports the answer check, to post_claude_review.cs.
	[Fact]
	public void StepName_TheAnswerCheck_IsRecordedUnderItsId() =>
		Assert.Equal("answer", StepRecordings.StepName(Step("claude-review.yml", "answer", "Check Claude's answer for secrets")));

	// Each ported step runs the build of the script that holds its port: the answer check post_claude_review.cs's, the others
	// claude_review_steps.cs's.
	[Theory]
	[InlineData("answer", "claude-review-post")]
	[InlineData("check", "claude-review-steps")]
	[InlineData("resolved", "claude-review-steps")]
	[InlineData("diff", "claude-review-steps")]
	[InlineData("notes", "claude-review-steps")]
	public void Build_IsTheScriptThatHoldsThePort(string id, string folder) =>
		Assert.Equal(folder, StepRecordings.Build(Step("claude-review.yml", id, null))!.Link);

	[Fact]
	public void TestName_LeavesOutOnlyTheLeadingWorkflowsTestsNamespace() =>
		Assert.Equal("ClaudeReview.WarnStepTests.Warn_X(a: \"Workflows.Tests.\")",
			StepRecordings.TestName("Workflows.Tests.ClaudeReview.WarnStepTests.Warn_X(a: \"Workflows.Tests.\")"));

	[Fact]
	public void TestName_ANameInAnotherNamespace_IsKeptWhole() =>
		Assert.Equal("Other.Tests.Warn_X", StepRecordings.TestName("Other.Tests.Warn_X"));

	// A test's runs are in its method's file: a theory's data, which may hold a dot or a bracket, and its class are left out.
	[Theory]
	[InlineData("ClaudeReview.WarnStepTests.Warn_X", "Warn_X.jsonl")]
	[InlineData("ClaudeReview.WarnStepTests.Warn_X(a: \"x.y(z)\")", "Warn_X.jsonl")]
	[InlineData("Warn_X", "Warn_X.jsonl")]
	public void FileName_IsTheTestsMethod(string test, string file) =>
		Assert.Equal(file, StepRecordings.FileName(test));

	// The steps a later part of #7 ports are recorded in that part.
	[Theory]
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
	public void Normalizer_TheResolvedThreadsNonce_IsNumbered()
	{
		var normalizer = new StepRecordings.Normalizer("");

		var text = Apply(normalizer, "threads<<EOF_00112233445566aa\nRESOLVED-THREADS-0123456789abcdef\nx\nRESOLVED-THREADS-0123456789abcdef\nEOF_00112233445566aa\n");

		Assert.Equal("threads<<EOF_<R1>\nRESOLVED-THREADS-<R2>\nx\nRESOLVED-THREADS-<R2>\nEOF_<R1>\n", text);
	}

	// The answer check's ::stop-commands:: token, 32 hex characters, and the line that resumes the commands with it.
	[Fact]
	public void Normalizer_TheStopCommandsToken_IsNumbered()
	{
		var normalizer = new StepRecordings.Normalizer("");
		const string token = "00112233445566778899aabbccddeeff";

		var text = Apply(normalizer, $"::warning::x\n::stop-commands::{token}\n  a.py\n::{token}::\nfindings<<EOF_0123456789abcdef\n");

		Assert.Equal("::warning::x\n::stop-commands::<R1>\n  a.py\n::<R1>::\nfindings<<EOF_<R2>\n", text);
	}

	// Only at a line's start, as the runner reads a command: a row the check prints is indented, and 32 hex characters in it are kept.
	[Theory]
	[InlineData("  ::00112233445566778899aabbccddeeff::\n")]
	[InlineData("x::stop-commands::00112233445566778899aabbccddeeff\n")]
	[InlineData("::stop-commands::00112233445566778899aabbccddeeff0\n")]
	[InlineData("::00112233445566778899aabbccddeeff:\n")]
	public void Normalizer_ThirtyTwoHexCharactersElsewhere_AreKept(string text) =>
		Assert.Equal(text, Apply(new StepRecordings.Normalizer(""), text));

	[Fact]
	public void WithoutFrames_KeepsATracebacksFirstAndLastLines_AndTheRest()
	{
		const string stderr = "before\nTraceback (most recent call last):\n  File \"<stdin>\", line 9, in <module>\n    x()\n"
			+ "  File \"/usr/lib/python3.14/subprocess.py\", line 577, in run\nsubprocess.CalledProcessError: Command '['git']' returned non-zero exit status 128.\n";

		Assert.Equal("before\nTraceback (most recent call last):\n  (frames left out)\nsubprocess.CalledProcessError: Command '['git']' returned non-zero exit status 128.\n",
			StepRecordings.WithoutFrames(stderr));
		Assert.Equal("no traceback\n  indented\n", StepRecordings.WithoutFrames("no traceback\n  indented\n"));
	}

	const string ATraceback = "Traceback (most recent call last):\n  (frames left out)\nsubprocess.CalledProcessError: Command '['git']' returned non-zero exit status 128.\n";

	// Q31 a: stderr is exempt only where the Python's is a traceback and nothing else.
	[Theory]
	[InlineData(ATraceback, true)]
	[InlineData("Traceback (most recent call last):\n  (frames left out)\nKeyboardInterrupt\n", true)]
	[InlineData("", false)]
	[InlineData("::warning::Couldn't read the threads.\n", false)]
	[InlineData("a warning first\n" + ATraceback, false)]
	[InlineData(ATraceback + "and a line after\n", false)]
	[InlineData(ATraceback + ATraceback, false)]
	[InlineData("Traceback (most recent call last):\n  File \"<stdin>\", line 9, in <module>\nValueError: x\n", false)]
	public void IsTraceback_IsOnlyARecordedTracebackAndNothingElse(string stderr, bool traceback) =>
		Assert.Equal(traceback, StepRecordings.IsTraceback(stderr));

	[Fact]
	public void ExemptStderr_ATracebackRun_ComparesAllButStderr()
	{
		var recorded = "{\"test\":\"t\",\"run\":1,\"code\":1,\"stdout\":\"\",\"stderr\":" + System.Text.Json.JsonSerializer.Serialize(ATraceback) + "}";

		var (expected, line) = StepRecordings.ExemptStderr(recorded, "{\"test\":\"t\",\"run\":1,\"code\":1,\"stdout\":\"\",\"stderr\":\"CalledProcessError: x\\n\"}");

		Assert.Equal("{\"test\":\"t\",\"run\":1,\"code\":1,\"stdout\":\"\"}", expected);
		Assert.Equal(expected, line);
	}

	[Theory]
	[InlineData("")]
	[InlineData("::warning::Couldn't read the threads.\n")]
	[InlineData("a warning first\n" + ATraceback)]
	public void ExemptStderr_ARunWhoseRecordedStderrIsntATraceback_Fails(string stderr)
	{
		var recorded = "{\"test\":\"t\",\"run\":1,\"code\":1,\"stdout\":\"\",\"stderr\":" + System.Text.Json.JsonSerializer.Serialize(stderr) + "}";

		Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => StepRecordings.ExemptStderr(recorded, recorded));
	}

	[Fact]
	public void WithoutStderr_LeavesOutOnlyStderr() =>
		Assert.Equal("{\"test\":\"t\",\"run\":1,\"code\":1,\"stdout\":\"é\\n\",\"files\":{\"a\":null}}",
			StepRecordings.WithoutStderr("{\"test\":\"t\",\"run\":1,\"code\":1,\"stdout\":\"é\\n\",\"stderr\":\"Traceback\",\"files\":{\"a\":null}}"));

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

	// An executable the run changed goes back through Executables.Write (#283): install makes a new file with the old mode, so a handle
	// opened on the run's file still reads the run's text. A file with no execute bit is written over in place, as before.
	[Theory]
	[InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute, true)]
	[InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherExecute, true)]
	[InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, true)]
	[InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.GroupExecute, true)]
	[InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead, false)]
	public void Restore_AFileTheRunChanged_ComesBackWithItsMode_AnExecutableAsANewFile(UnixFileMode mode, bool replaced)
	{
		using var tmp = new TempFolder();
		var work = tmp.Folder("work");
		var tool = Executables.Write(Path.Combine(work, "tool"), "old\n", mode);
		var before = StepRecordings.Take(new Dictionary<string, string>(), null, work);
		File.WriteAllText(tool, "new\n");
		using var runs = new FileStream(tool, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

		before.Restore();

		Assert.Equal("old\n", File.ReadAllText(tool));
		Assert.Equal(mode, File.GetUnixFileMode(tool));
		Assert.Equal(replaced ? "new\n" : "old\n", new StreamReader(runs).ReadToEnd());
		Assert.Equal([tool], Directory.GetFileSystemEntries(work));
	}

	// A link the run points at another executable is written over in place, so it stays a link rather than becoming the file
	// Executables.Write would make. What goes through it is its snapshot, the text "-> target", which doesn't put the old link back: a
	// gap older than #283, which this pins rather than fixes.
	[Fact]
	public void Restore_ALinkTheRunRetargeted_StaysALink()
	{
		using var tmp = new TempFolder();
		var work = tmp.Folder("work");
		var first = Executables.Write(tmp.File("first"), "#!/bin/sh\n");
		var second = Executables.Write(tmp.File("second"), "#!/bin/sh\n");
		var tool = Path.Combine(work, "tool");
		File.CreateSymbolicLink(tool, first);
		var before = StepRecordings.Take(new Dictionary<string, string>(), null, work);
		File.Delete(tool);
		File.CreateSymbolicLink(tool, second);

		before.Restore();

		Assert.NotNull(new FileInfo(tool).LinkTarget);
	}

	// A live run (Steps.RunAlike) has no recording: the C#'s run is held to the Python's, so one that differs must fail.
	[Theory]
	[InlineData(0, "b\n", "")]
	[InlineData(1, "a\n", "")]
	[InlineData(0, "a\n", "e\n")]
	public void LiveRun_ACSharpRunThatDiffersFromThePythons_Fails(int code, string stdout, string stderr)
	{
		using var tmp = new TempFolder();
		var live = StepRecordings.Live(Step("claude-review.yml", "diff", "Write the PR's diff"));
		var before = StepRecordings.Take(new Dictionary<string, string>(), null, tmp.Path);
		live.Taken(before);
		live.Python(new ProcessResult(0, "a\n", ""));
		live.Taken(before);

		var error = Assert.ThrowsAny<Exception>(() => live.CSharp(new ProcessResult(code, stdout, stderr)));

		Assert.Contains("The C#'s run differs from the Python's", error.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void LiveRun_ACSharpRunThatLeavesADifferentFile_Fails()
	{
		using var tmp = new TempFolder();
		var live = StepRecordings.Live(Step("claude-review.yml", "diff", "Write the PR's diff"));
		var before = StepRecordings.Take(new Dictionary<string, string>(), null, tmp.Path);
		live.Taken(before);
		File.WriteAllText(Path.Combine(tmp.Path, "piece"), "python's");
		live.Python(new ProcessResult(0, "a\n", ""));
		before.Restore();
		live.Taken(before);
		File.WriteAllText(Path.Combine(tmp.Path, "piece"), "c#'s");

		var error = Assert.ThrowsAny<Exception>(() => live.CSharp(new ProcessResult(0, "a\n", "")));

		Assert.Contains("The C#'s run differs from the Python's", error.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void LiveRun_ACSharpRunLikeThePythons_Passes()
	{
		using var tmp = new TempFolder();
		var live = StepRecordings.Live(Step("claude-review.yml", "diff", "Write the PR's diff"));
		var before = StepRecordings.Take(new Dictionary<string, string>(), null, tmp.Path);
		live.Taken(before);
		live.Python(new ProcessResult(0, "a\n", ""));
		live.Taken(before);

		live.CSharp(new ProcessResult(0, "a\n", ""));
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
	public void Part_OverTheLimit_KeepsItsHashLengthAndRuns_AndOneAtTheLimitStaysWhole()
	{
		var big = Utf8("a\n" + new string('x', StepRecordings.MaxKept) + "\nb");
		var atLimit = Utf8(new string('a', StepRecordings.MaxKept));

		Assert.Equal($"{{\"sha256\":\"{Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(big))}\",\"length\":{big.Length},"
			+ $"\"runs\":\"a\\n{{x*{StepRecordings.MaxKept}}}\\nb\"}}", PartOf(big));
		Assert.Equal($"\"{new string('a', StepRecordings.MaxKept)}\"", PartOf(atLimit));
	}

	[Fact]
	public void Part_OverTheLimitWithoutRuns_KeepsOnlyItsHashAndLength()
	{
		var big = Utf8(new string('x', StepRecordings.MaxKept + 1));
		using var buffer = new MemoryStream();
		using (var json = new Utf8JsonWriter(buffer))
			StepRecordings.Part(json, big, runs: false);

		Assert.Equal($"{{\"sha256\":\"{Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(big))}\",\"length\":{big.Length}}}",
			Encoding.UTF8.GetString(buffer.ToArray()));
	}

	[Fact]
	public void Part_Hashed_KeepsOnlyItsHashAndLength_HoweverSmall()
	{
		var small = Utf8("diff --git a/x b/x\n");
		using var buffer = new MemoryStream();
		using (var json = new Utf8JsonWriter(buffer))
			StepRecordings.Part(json, small, runs: false, hashed: true);

		Assert.Equal($"{{\"sha256\":\"{Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(small))}\",\"length\":{small.Length}}}",
			Encoding.UTF8.GetString(buffer.ToArray()));
	}

	[Fact]
	public void Sorted_PutsASetsLinesInOrder_AndLeavesTextWithoutAFinalNewlineAsItIs()
	{
		Assert.Equal("a\nb\nc\n", Encoding.UTF8.GetString(StepRecordings.Sorted(Utf8("c\na\nb\n"))));
		Assert.Equal("c\na", Encoding.UTF8.GetString(StepRecordings.Sorted(Utf8("c\na"))));
		Assert.Empty(StepRecordings.Sorted([]));
	}

	[Fact]
	public void Part_OverTheLimitAndNotUtf8_KeepsOnlyItsHashAndLength()
	{
		var big = new byte[StepRecordings.MaxKept + 1];
		big[0] = 0xff;

		Assert.Equal($"{{\"sha256\":\"{Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(big))}\",\"length\":{big.Length}}}", PartOf(big));
	}

	[Fact]
	public void Runs_ARunOfACharacter_IsShownOnceWithItsCount_AndAShortOneAsItIs()
	{
		var text = "R1: " + string.Concat(Enumerable.Repeat("😀", 3_000)) + "é" + new string('x', StepRecordings.MinRun - 1) + "\n";

		Assert.Equal("R1: {😀*3000}é" + new string('x', StepRecordings.MinRun - 1) + "\n", StepRecordings.Runs(text));
	}

	[Fact]
	public void Runs_OverTheShownLimit_KeepsItsEnd_AndSaysWhatItLeftOut()
	{
		var text = string.Concat(Enumerable.Range(0, 1_000).Select(i => $"line {i}\n"));

		var runs = StepRecordings.Runs(text);

		Assert.StartsWith("(", runs, StringComparison.Ordinal);
		Assert.EndsWith("line 999\n", runs, StringComparison.Ordinal);
		Assert.InRange(Encoding.UTF8.GetByteCount(runs), StepRecordings.MaxShown, StepRecordings.MaxShown + 80);
	}

	// A hashed part pins its bytes, and its runs say where a run differs from the recording.
	[Fact]
	public void Differences_AHashedPartThatDiffersInItsRuns_NamesTheLineThatDoes()
	{
		static string Line(string notes)
		{
			using var buffer = new MemoryStream();
			using (var json = new Utf8JsonWriter(buffer))
			{
				json.WriteStartObject();
				json.WritePropertyName("stdout");
				StepRecordings.Part(json, Utf8(notes));
				json.WriteEndObject();
			}
			return Encoding.UTF8.GetString(buffer.ToArray());
		}
		var recorded = Line("REVIEW-NOTES-<R1>\n  " + string.Concat(Enumerable.Repeat("é", 3_999)) + "\n  (cut for length)\n");
		var run = Line("REVIEW-NOTES-<R1>\n  " + string.Concat(Enumerable.Repeat("è", 3_999)) + "\n  (cut for length)\n");

		Assert.Equal("stdout differs (shown as its runs):\n  line 2, recorded: \"  {é*3999}\"\n  line 2, this run: \"  {è*3999}\"",
			StepRecordings.Differences(recorded, run));
	}

	[Fact]
	public void Differences_AHashedPartWithTheSameRuns_GivesBothLengthsAndHashes()
	{
		var recorded = "{\"stdout\":{\"sha256\":\"aa\",\"length\":5000,\"runs\":\"{x*5000}\"}}";
		var run = "{\"stdout\":{\"sha256\":\"bb\",\"length\":5000,\"runs\":\"{x*5000}\"}}";

		Assert.Equal("stdout differs: recorded {\"sha256\":\"aa\",\"length\":5000}, this run {\"sha256\":\"bb\",\"length\":5000}, the same runs shown",
			StepRecordings.Differences(recorded, run));
	}

	[Fact]
	public void Differences_APartThatCrossesTheLimit_ComparesTheTextWithTheHashedPartsRuns()
	{
		var recorded = "{\"stdout\":{\"sha256\":\"aa\",\"length\":5000,\"runs\":\"a\\n{x*4998}\"}}";
		var run = "{\"stdout\":\"a\\nb\"}";

		Assert.Equal("stdout differs (shown as its runs):\n  line 2, recorded: \"{x*4998}\"\n  line 2, this run: \"b\"",
			StepRecordings.Differences(recorded, run));
	}

	// A recording is one of Claude Review's diff pieces at most, so the PR that records a step stays within the size check's target (#192)
	// rather than spend pieces on bytes a hash pins as well. The piece is what the diff step itself cuts from the recording added as a new
	// file: its bytes with a "+" on each line, the file's diff header and its hunk header, within MAX_PIECE_BYTES and MAX_PIECE_LINES. A
	// file that doesn't fit is split, and INDEX lists each of its parts as "path (part n of m)".
	[Fact]
	public void Recordings_EachFitsInOneOfClaudeReviewsDiffPieces()
	{
		var recordings = Directory.GetFiles(StepRecordings.Folder, "*.jsonl", SearchOption.AllDirectories)
			.Select(file => Path.GetRelativePath(Repo.Root, file).Replace('\\', '/')).Order(StringComparer.Ordinal).ToList();
		Assert.NotEmpty(recordings);
		using var repo = new ClaudeReview.DiffRepo();
		var head = repo.Commit(recordings.ToDictionary(path => path, path => (object?)File.ReadAllBytes(Repo.Path(path))));

		var split = repo.Split(repo.Base, head);

		var listed = ClaudeReview.DiffStep.Index(split.Folder).Values.SelectMany(piece => piece.Files).Select(file => file.Path);
		Assert.Equal(recordings, listed.Order(StringComparer.Ordinal));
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
