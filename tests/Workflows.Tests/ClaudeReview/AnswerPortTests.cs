using Workflows.Tests.Support;

using static Workflows.Tests.ClaudeReview.AnswerCheck;

namespace Workflows.Tests.ClaudeReview;

// The answer check's C# (post_claude_review.cs answer, #7 part D) on execution files System.Text.Json wouldn't read as Python's json reads
// them: NaN and Infinity, lone surrogates, repeated keys, huge integers, a BOM, ids that match as numbers. These runs aren't recorded:
// Steps.RunAlike holds the C#'s run to the Python's, byte for byte, and Steps.RunEach does where the Python's stderr is a traceback.
public class AnswerPortTests
{
	const string Prefix = """[{"type": "system"}, {"type": "assistant"}, """;

	static Dictionary<string, string> Env(TempFolder tmp, string execution, string[]? secrets = null,
		IReadOnlyDictionary<string, string>? extra = null)
	{
		var path = tmp.File("execution.json");
		File.WriteAllText(path, execution);
		var output = tmp.File("output");
		File.WriteAllText(output, "");
		var env = new Dictionary<string, string>
		{
			["GITHUB_OUTPUT"] = output,
			["EXECUTION_FILE_1"] = path,
			["ANSWERED_1"] = "true",
			["OAUTH_TOKEN"] = secrets is { Length: > 0 } ? secrets[0] : "",
			["JOB_TOKEN"] = secrets is { Length: > 1 } ? secrets[1] : "",
		};
		foreach (var (name, value) in extra ?? new Dictionary<string, string>())
			env[name] = value;
		return env;
	}

	/// <summary>An execution file whose result's structured_output is answer, written as JSON text as it stands.</summary>
	static string Answering(string answer, string messages = "") =>
		Prefix + messages + """{"type": "result", "subtype": "success", "structured_output": """ + answer + "}]";

	/// <summary>Runs the step's Python, then the C#, over execution, the C#'s run held to the Python's; the C#'s run.</summary>
	static ProcessResult Alike(string execution, string[]? secrets = null, IReadOnlyDictionary<string, string>? extra = null,
		TempFolder? folder = null)
	{
		using var own = new TempFolder();
		var tmp = folder ?? own;
		return Steps.RunAlike(Step, Env(tmp, execution, secrets, extra));
	}

	[Theory]
	// NaN, Infinity and -Infinity are floats to Python's json: a line that's one is malformed, and one elsewhere is passed on.
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "line": NaN, "body": "b"}]}""")]
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "line": -Infinity, "body": "b"}]}""")]
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "line": 1.0, "body": "b"}]}""")]
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "line": 1e2, "body": "b"}]}""")]
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "line": true, "body": "b"}]}""")]
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "line": 1000001, "body": "b"}]}""")]
	[InlineData("""{"summary": "s", "extra": NaN, "findings": [{"path": "a.py", "line": 1, "body": "b", "x": Infinity}]}""")]
	// A lone surrogate stays one, and json.dumps writes it as its escape.
	[InlineData("""{"summary": "s \ud800 t", "findings": [{"path": "a\udc00.py", "line": 1, "body": "\ud83d\ude00 \udfff"}]}""")]
	// A repeated key keeps its first place and takes its last value.
	[InlineData("""{"findings": [], "summary": "first", "summary": "last", "findings": [{"path": "a.py", "line": 2, "body": "b"}]}""")]
	[InlineData("""{"summary": "s", "summary": 1, "findings": []}""")]
	// Escapes and characters json.dumps writes as escapes.
	[InlineData("{\"summary\": \"\\\"\\\\\\/\\b\\f\\n\\r\\t\\u0001\\u007f\\u00e9\\u2028\", \"findings\": []}")]
	// A severity json gives as a str only.
	[InlineData("""{"summary": "s", "findings": [{"path": "a.py", "line": 1, "severity": "HIGH", "body": "b"}]}""")]
	// Whitespace json reads around values.
	[InlineData(" \t\r\n{ \"summary\" : \"s\" ,\n\"findings\":[ ] } \n")]
	// A falsy answer is no answer, and NaN is truthy.
	[InlineData("0")]
	[InlineData("0.0")]
	[InlineData("NaN")]
	[InlineData("\"\"")]
	[InlineData("[]")]
	[InlineData("{}")]
	[InlineData("[1, 2]")]
	public void AnswerCheck_AnAnswerJsonReadsAsPythonDoes_RunsAlike(string answer) => Alike(Answering(answer));

	[Theory]
	// Not JSON to Python: no answer, so the step fails saying so.
	[InlineData("\uFEFF[]")]
	[InlineData("""[{"type": "result", "structured_output": {"summary": "s", "findings": [],}}]""")]
	[InlineData("""[{"type": "result", "structured_output": {"summary": "s\u0001", "findings": []}}]""")]
	[InlineData("""[{"type": "result", "structured_output": {"summary": "\x", "findings": []}}]""")]
	[InlineData("""[{"type": "result", "structured_output": {"summary": "\u12", "findings": []}}]""")]
	[InlineData("""[{"type": "result", "structured_output": {"summary": "s", "findings": [01]}}]""")]
	[InlineData("""[{"type": "result", "structured_output": {"summary": "s", "findings": [-]}}]""")]
	[InlineData("""[{"type": "result", "structured_output": {"summary": "s", "findings": [nan]}}]""")]
	[InlineData("""[{"type": "result", "structured_output": {1: "s"}}]""")]
	[InlineData("""[] []""")]
	[InlineData("")]
	[InlineData("{}")]
	[InlineData("""[{"type": "result", "structured_output": {"summary": "s", "findings": []}}, {"type": "result", "structured_output": {}}]""")]
	public void AnswerCheck_AnExecutionFileJsonDoesntRead_RunsAlike(string execution) => Alike(execution);

	[Fact]
	public void AnswerCheck_AnIntegerPastIntsLimit_IsNoAnswer() =>
		Alike(Answering("""{"summary": "s", "findings": [{"path": "a.py", "line": """ + new string('9', 4301) + """, "body": "b"}]}"""));

	[Fact]
	public void AnswerCheck_AnIntegerAtIntsLimit_IsMalformed() =>
		Alike(Answering("""{"summary": "s", "findings": [{"path": "a.py", "line": -""" + new string('9', 4300) + """, "body": "b"}]}"""));

	[Fact]
	public void AnswerCheck_AFileThatIsntUtf8_IsNoAnswer()
	{
		using var tmp = new TempFolder();
		var env = Env(tmp, "");
		File.WriteAllBytes(env["EXECUTION_FILE_1"], [.. "[{\"type\": \"result\", \"structured_output\": {\"summary\": \""u8, 0xff, .. "\"}}]"u8]);

		Steps.RunAlike(Step, env);
	}

	// A secret quoted around a lone surrogate, which splits the text Python normalizes as .NET can't: the letters on either side still join.
	[Theory]
	[InlineData("\\ud800")]
	[InlineData("\\udfff")]
	[InlineData("\\u0301")]
	[InlineData("\\uff21")]
	public void AnswerCheck_ASecretSplitBySomethingNormalizationDrops_RunsAlike(string between) =>
		Alike(Answering($$"""{"summary": "{{Secret[13..21]}}{{between}}{{Secret[21..29]}}", "findings": []}"""), [Secret]);

	// A finding's line spells a character: a surrogate's line is one, and lines past U+10FFFF aren't.
	[Theory]
	[InlineData(0xD800)]
	[InlineData(0x10FFFF)]
	[InlineData(0x110000)]
	public void AnswerCheck_ALineThatIsASurrogateOrPastUnicode_RunsAlike(int line) =>
		Alike(Answering($$"""{"summary": "s", "findings": [{"path": "a.py", "line": {{line}}, "body": "b"}, {"path": "a.py", "line": true, "body": "b"}]}"""), [Secret]);

	// A tool use's id matches its result's as a dict key does: 1, 1.0 and true alike, and NaN too, since json gives the one NaN object
	// for each and a dict finds a key by identity first.
	[Theory]
	[InlineData("1", "1.0")]
	[InlineData("1", "true")]
	[InlineData("0", "false")]
	[InlineData("10000000000000000", "1e16")]
	[InlineData("\"a\"", "\"a\"")]
	[InlineData("null", "null")]
	[InlineData("1.5", "1.5")]
	[InlineData("\"1\"", "1")]
	[InlineData("NaN", "NaN")]
	public void AnswerCheck_AReadsIdMatchesAsADictKey_RunsAlike(string useId, string resultId)
	{
		using var tmp = new TempFolder();
		var folder = PiecesFolder(tmp);
		File.WriteAllText(Path.Combine(folder, "INDEX"), "header\n001.diff\t40 lines\tread\n\tsource\tsrc/app.py\n");
		var read = $$$"""
			{"type": "assistant", "message": {"content": [{"type": "tool_use", "id": {{{useId}}}, "name": "Read", "input": {"file_path": "{{{folder}}}/./001.diff"}}]}},
			{"type": "user", "message": {"content": [{"type": "tool_result", "tool_use_id": {{{resultId}}}}]},
			 "tool_use_result": {"file": {"startLine": 1.0, "numLines": 40, "totalLines": 40}}
			},
			""";

		Alike(Answering("""{"summary": "s", "findings": []}""", read), extra: new Dictionary<string, string>
		{
			["PIECES_DIR"] = folder + "//",
			["LISTED_1"] = "001.diff",
		}, folder: tmp);
	}

	// What the Python's read_whole takes as read and what it doesn't.
	[Theory]
	[InlineData("""{"startLine": true, "numLines": 41, "totalLines": 40}""")]
	[InlineData("""{"startLine": 1, "numLines": true, "totalLines": 1}""")]
	[InlineData("""{"startLine": 1, "numLines": 40.0, "totalLines": 40}""")]
	[InlineData("""{"startLine": 1, "numLines": 40, "totalLines": 40, "truncatedByTokenCap": NaN}""")]
	[InlineData("""{"startLine": 1, "numLines": 40, "totalLines": 40, "truncatedByTokenCap": ""}""")]
	[InlineData("""[]""")]
	public void AnswerCheck_AReadsAccount_RunsAlike(string file)
	{
		using var tmp = new TempFolder();
		var folder = PiecesFolder(tmp);
		File.WriteAllText(Path.Combine(folder, "INDEX"), "header\r\n001.diff\t40 lines\tread\r\n\tsource\tsrc/app.py\r002.diff\tx\n");
		var read = $$$"""
			{"type": "assistant", "message": {"content": [{"type": "tool_use", "id": "a", "name": "Read", "input": {"file_path": "{{{folder}}}/001.diff"}}, 7]}},
			{"type": "user", "message": {"content": [{"type": "tool_result", "tool_use_id": "a", "is_error": 0}, "x"]},
			 "tool_use_result": {"file": {{{file}}}}},
			""";

		Alike(Answering("""{"summary": "s", "findings": []}""", read), extra: new Dictionary<string, string>
		{
			["PIECES_DIR"] = folder,
			["LISTED_1"] = " 001.diff\t",
			["SKIPPED"] = "002.diff",
		}, folder: tmp);
	}

	// A message whose content Python's (x or {}).get can't read, or an id it can't hash: a traceback, exit 1, and the rest alike.
	[Theory]
	[InlineData("""{"type": "assistant", "message": "text"},""")]
	[InlineData("""{"type": "assistant", "message": {"content": [{"type": "tool_use", "input": [1]}]}},""")]
	[InlineData("""{"type": "assistant", "message": {"content": [{"type": "tool_use", "name": "Read", "id": [1], "input": {"file_path": "DIR/001.diff"}}]}},""")]
	public void AnswerCheck_AMessagePythonCantRead_FailsAlike(string message)
	{
		ArgumentNullException.ThrowIfNull(message);
		using var tmp = new TempFolder();
		var folder = PiecesFolder(tmp);
		var env = Env(tmp, Answering("""{"summary": "s", "findings": []}""", message.Replace("DIR", folder, StringComparison.Ordinal)),
			extra: new Dictionary<string, string> { ["PIECES_DIR"] = folder, ["LISTED_1"] = "001.diff" });
		var runs = new Dictionary<string, (int Code, string Out, string Output)>(StringComparer.Ordinal);
		var stderr = new Dictionary<string, string>(StringComparer.Ordinal);

		Steps.RunEach(Step, env, (which, run) =>
		{
			runs[which] = (run.ExitCode, run.Stdout, File.ReadAllText(env["GITHUB_OUTPUT"]));
			stderr[which] = run.Stderr;
		});

		Assert.Equal(["Python", "C#"], runs.Keys);
		Assert.Equal((1, "", ""), runs["Python"]);
		Assert.Equal(runs["Python"], runs["C#"]);
		SameError(stderr["Python"], stderr["C#"]);
	}

	// BATCHES and HELD as str.isdigit() and int() read them: a superscript is a digit int() refuses, a traceback.
	[Theory]
	[InlineData("2", "")]
	[InlineData("\u0662", "")]
	[InlineData("9", "0")]
	[InlineData("-1", "x")]
	[InlineData(" 2", "\u0663")]
	public void AnswerCheck_BatchesAndHeldAsPythonReadsThem_RunAlike(string batches, string held)
	{
		using var tmp = new TempFolder();
		var folder = PiecesFolder(tmp);
		File.WriteAllText(Path.Combine(folder, "INDEX"), "header\nheld\tx\n\tbinary\tlib/Tool.dll\n");

		Alike(Answering("""{"summary": "s", "findings": []}"""), extra: new Dictionary<string, string>
		{
			["PIECES_DIR"] = folder,
			["BATCHES"] = batches,
			["HELD"] = held,
		}, folder: tmp);
	}

	[Fact]
	public void AnswerCheck_ASuperscriptHeld_FailsAlike()
	{
		using var tmp = new TempFolder();
		var env = Env(tmp, Answering("""{"summary": "s", "findings": []}"""), extra: new Dictionary<string, string> { ["HELD"] = "\u00b2" });
		var runs = new Dictionary<string, (int Code, string Out, string Output)>(StringComparer.Ordinal);
		var stderr = new Dictionary<string, string>(StringComparer.Ordinal);

		Steps.RunEach(Step, env, (which, run) =>
		{
			runs[which] = (run.ExitCode, run.Stdout, File.ReadAllText(env["GITHUB_OUTPUT"]));
			stderr[which] = run.Stderr;
		});

		Assert.Equal((1, "", ""), runs["Python"]);
		Assert.Equal(runs["Python"], runs["C#"]);
		SameError(stderr["Python"], stderr["C#"]);
	}

	// A path is redacted by RedactPath, which leaves a long name holding a credential start alone (a file's row and a finding's), up to
	// MaxPath code points; past that it gets the full rule.
	[Theory]
	[InlineData(1023)]
	[InlineData(1024)]
	[InlineData(1025)]
	public void AnswerCheck_APathHoldingALongRunWithACredentialStart_IsRedactedOnlyPastMaxPath(int length)
	{
		var name = "tests/test_eyJ" + new string('a', 130) + ".py";
		var path = name + new string('b', length - name.Length);
		Alike(Answering($$"""{"overview": "o", "files": [{"path": "{{path}}", "description": "d"}], "findings": [{"path": "{{path}}", "line": 1, "body": "b"}]}"""));
	}

	/// <summary>
	/// The C# failed as the Python did: a PyError whose message is in the traceback's last line, which Python 3.14 words more fully than
	/// 3.12 ("cannot use 'list' as a dict key (unhashable type: 'list')").
	/// </summary>
	static void SameError(string python, string csharp)
	{
		var raised = python.TrimEnd('\n').Split('\n')[^1];
		Assert.StartsWith("PyError: ", csharp, StringComparison.Ordinal);
		var message = csharp["PyError: ".Length..csharp.IndexOf('\n', StringComparison.Ordinal)];
		Assert.True(message.Length > 0 && raised.Contains(message, StringComparison.Ordinal), $"{python}\n{csharp}");
	}

	// Two batches whose answers carry what Joined measures in code points: astral characters, \r\n and an open HTML comment.
	[Fact]
	public void AnswerCheck_BatchesCutByCodePoints_RunAlike()
	{
		using var tmp = new TempFolder();
		var long1 = string.Concat(Enumerable.Repeat("\\ud83d\\ude00 <!-- x\\r\\n", 1500));
		var second = tmp.File("execution2.json");
		File.WriteAllText(second, Answering($$"""{"overview": "{{long1}}", "not_reviewed": "{{long1}}", "files": [{"path": "a\\ud800", "description": "{{long1}}"}], "findings": [{"path": "a.py", "line": 1, "body": "b"}]}"""));
		var env = Env(tmp, Answering("""{"summary": "s", "findings": [{"path": "a.py", "line": 1, "severity": "low", "body": "b"}]}"""),
			extra: new Dictionary<string, string>
			{
				["BATCHES"] = "3",
				["EXECUTION_FILE_2"] = second,
				["ANSWERED_2"] = "true",
			});

		Steps.RunAlike(Step, env);
	}
}
