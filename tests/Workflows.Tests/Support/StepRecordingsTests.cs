using System.Text;

namespace Workflows.Tests.Support;

// StepRecordings: which runs it records, which files count as the run's, and what it replaces so a recording holds across runs.
public class StepRecordingsTests
{
	static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

	static string Apply(StepRecordings.Normalizer normalizer, string text) => Encoding.UTF8.GetString(normalizer.Apply(Utf8(text)));

	static WorkflowStep Step(string workflow, string? id, string? name) => new(workflow, id, name, "true\n", new Dictionary<string, string>());

	[Theory]
	[InlineData("check", "check")]
	[InlineData("diff", "diff")]
	[InlineData("resolved", "resolved")]
	[InlineData("notes", "notes")]
	[InlineData("answer", "answer")]
	public void StepFolder_EachPythonStepOfClaudeReview_IsRecordedUnderItsId(string id, string folder) =>
		Assert.Equal(folder, StepRecordings.StepFolder(Step("claude-review.yml", id, "Some name")));

	[Fact]
	public void StepFolder_TheWarnStep_IsRecordedByItsName() =>
		Assert.Equal("warn", StepRecordings.StepFolder(Step("claude-review.yml", null, "Warn when Claude didn't review")));

	[Theory]
	[InlineData("claude-review.yml", "post", null)]
	[InlineData("claude-review.yml", null, "Post the review on the head commit")]
	[InlineData("pr-automerge.yml", "notes", null)]
	[InlineData("claude-review.yml", null, null)]
	public void StepFolder_AnyOtherStep_IsNotRecorded(string workflow, string? id, string? name) =>
		Assert.Null(StepRecordings.StepFolder(Step(workflow, id, name)));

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
	public void Normalizer_AStopCommandsToken_IsReplaced_ButNotAShaOrALongerRun()
	{
		var token = new string('a', 32);
		var sha = new string('b', 40);
		var normalizer = new StepRecordings.Normalizer("");

		Assert.Equal($"::stop-commands::<R1>\n::<R1>::\n{sha}\n", Apply(normalizer, $"::stop-commands::{token}\n::{token}::\n{sha}\n"));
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
	public void Condense_APartOverTheLimit_KeepsItsHashAndLength_AndOneAtTheLimitStaysWhole()
	{
		var big = new byte[StepRecordings.MaxKept + 1];
		var atLimit = new byte[StepRecordings.MaxKept];
		var files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal) { ["files/0001"] = big, ["stdout"] = atLimit };

		StepRecordings.Condense(files);

		Assert.Equal(["files/0001.sha256", "stdout"], files.Keys);
		Assert.Equal($"{Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(big))} {big.Length}\n", Encoding.UTF8.GetString(files["files/0001.sha256"]));
		Assert.Same(atLimit, files["stdout"]);
	}

	[Fact]
	public void WithoutFrames_ATracebacksFrames_AreLeftOutAndItsExceptionKept()
	{
		const string stderr = "HTTP 502\nTraceback (most recent call last):\n  File \"<stdin>\", line 7, in git\n    raise X(\nsubprocess.CalledProcessError: boom\n";

		Assert.Equal("HTTP 502\nTraceback (most recent call last):\n  (frames left out)\nsubprocess.CalledProcessError: boom\n",
			StepRecordings.WithoutFrames(stderr));
	}

	[Theory]
	[InlineData("b\na\nc\n", "a\nb\nc\n")]
	[InlineData("b\na", "a\nb\n")]
	[InlineData("", "")]
	public void SortedLines_SortsTheLinesByTheirBytes(string content, string sorted) =>
		Assert.Equal(sorted, Encoding.UTF8.GetString(StepRecordings.SortedLines(Utf8(content))));

	[Fact]
	public void FirstDifference_NamesTheLineAndBothSides() =>
		Assert.Equal("  line 2, recorded: \"b\"\n  line 2, this run: \"c\"", StepRecordings.FirstDifference(Utf8("a\nb\n"), Utf8("a\nc\n")));
}
