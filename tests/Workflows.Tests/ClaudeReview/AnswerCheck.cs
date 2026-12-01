using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

/// <summary>A run of the answer check: its exit code, its step outputs and what it printed.</summary>
internal sealed record Checked(int Code, OrderedDictionary<string, string> Outputs, string Out)
{
	/// <summary>The findings output, parsed.</summary>
	public JsonObject Posted => JsonNode.Parse(Outputs["findings"])!.AsObject();
}

/// <summary>
/// claude-review.yml's "Check Claude's answer for secrets" step (id: answer), run as the workflow runs it, its heredoc on python3 -I -,
/// over execution files a test writes; and the JSON its tests build.
/// </summary>
internal static partial class AnswerCheck
{
	// What post_claude_review.cs writes and checks, which these steps must agree with.
	public const string Redacted = "[redacted]";
	public static readonly string[] Severities = ["high", "medium", "low"];

	public static string WorkflowText => File.ReadAllText(Repo.Path(".github", "workflows", "claude-review.yml"), Encoding.UTF8);

	public static WorkflowStep Step => WorkflowFiles.Step("claude-review.yml", "answer");

	/// <summary>The Python the step runs: its heredoc's body.</summary>
	public static string Script
	{
		get
		{
			var run = Steps.Heredoc(Step).Run;
			return run[(run.IndexOf('\n', StringComparison.Ordinal) + 1)..run.LastIndexOf("PY\n", StringComparison.Ordinal)];
		}
	}

	// Built at runtime, so this file holds nothing credential-shaped for a review of it to quote.
	public const string Jwt = "eyJ" + "hbGciOiJIUzI1NiJ9" + "." + "eyJ" + "zdWIiOiIxMjM0NTY3ODkwIn0" + "." + "abcdefghijklmnop";

	public static readonly string[] Tokens = [
		"sk-ant-" + "oat01-" + new string('a', 40),
		"ghp_" + new string('b', 36),
		"github_pat_" + new string('c', 22) + "_" + new string('d', 59),
		Jwt,
		// Today's installation token: digits, then a JWT after an underscore.
		"ghs_" + "12345_" + Jwt,
	];

	// No character repeats in either secret part, so a 16-character window matches at one offset only, and a check that compared
	// only some windows would fail these tests. The pytest suite drew them with random.Random(7).sample and random.Random(11).sample
	// over ASCII letters and digits; these are the fixed strings those draws gave at the base the port started from.
	public const string Secret = "sk-ant-" + "oat01-" + "u8jzPde0IgxL4GncfBA3pTJSXKhoY6HNbrMQ7VRCFsWwOv29DilytaqE1Z5kUm";

	public const string JobToken = "ghs_" + "98765_" + "eyJ" + "hbGciOiJSUzI1NiIsInR5cCI6IkpXVCJ9" + "." + "eyJ" + "pc3MiOiJnaXRodWIifQ" + "."
		+ "C3J2XD9GLml6EONZg8tjfIcMzSkaHedbTKhRWyo7xs4qB";

	// ── JSON ──

	public static JsonObject Obj(params (string Key, JsonNode? Value)[] pairs)
	{
		var node = new JsonObject();
		foreach (var (key, value) in pairs)
			node[key] = value;
		return node;
	}

	public static JsonArray Arr(params JsonNode?[] items) => [.. items];

	public static JsonArray Strings(params string[] items) => [.. items.Select(item => (JsonNode)item)];

	public static JsonObject Finding(string path, int line, string body, string? severity = null) =>
		severity is null ? Obj(("path", path), ("line", line), ("body", body)) : Obj(("path", path), ("line", line), ("severity", severity), ("body", body));

	/// <summary>A copy of node with key set to value: Python's {**node, key: value}.</summary>
	public static JsonObject With(JsonObject node, string key, JsonNode? value)
	{
		var copy = node.DeepClone().AsObject();
		copy[key] = value?.DeepClone();
		return copy;
	}

	/// <summary>A copy of node without keys.</summary>
	public static JsonObject Without(JsonObject node, params string[] keys)
	{
		var copy = node.DeepClone().AsObject();
		foreach (var key in keys)
			copy.Remove(key);
		return copy;
	}

	public static JsonObject GoodAnswer => Obj(
		("overview", "o"), ("changes", Strings("c")), ("files", Arr(Obj(("path", "a.py"), ("description", "d")))),
		("advisory", Strings("v")), ("not_reviewed", "n"), ("findings", Arr(Finding("a.py", 1, "**T**\n\nb", "medium"))));

	public static JsonObject Answer => Obj(("summary", "s"), ("findings", Arr(Finding("a.py", 3, "x"))));

	public static void Equal(JsonNode? expected, JsonNode? actual) =>
		Assert.True(JsonNode.DeepEquals(expected, actual), $"expected {expected?.ToJsonString()}\nactual {actual?.ToJsonString()}");

	// ── Runs ──

	/// <summary>
	/// Runs the step. messages go in the execution file between the first two and the result; extra adds to the step's environment.
	/// path names the execution file (empty: unset); raw is its text instead of the answer's.
	/// </summary>
	public static Checked Check(TempFolder tmp, JsonNode? answer = null, string[]? secrets = null, string? path = null, string? raw = null,
		IEnumerable<JsonNode>? messages = null, IReadOnlyDictionary<string, string>? extra = null)
	{
		secrets ??= [];
		if (path is null)
		{
			path = tmp.File("execution.json");
			File.WriteAllText(path, raw ?? Arr([Obj(("type", "system")), Obj(("type", "assistant")), .. (messages ?? []).Select(message => message.DeepClone()),
				Obj(("type", "result"), ("subtype", "success"), ("structured_output", answer?.DeepClone()))]).ToJsonString());
		}
		var output = tmp.File("output");
		File.WriteAllText(output, "");
		var env = new Dictionary<string, string>
		{
			["GITHUB_OUTPUT"] = output,
			["EXECUTION_FILE_1"] = path,
			["ANSWERED_1"] = "true",
			["OAUTH_TOKEN"] = secrets.Length > 0 ? secrets[0] : "",
			["JOB_TOKEN"] = secrets.Length > 1 ? secrets[1] : "",
		};
		foreach (var (name, value) in extra ?? new Dictionary<string, string>())
			env[name] = value;
		var done = Steps.RunStep(Step, env);
		return new Checked(done.ExitCode, StepOutputs.Read(output), done.Stdout);
	}

	/// <summary>Whether the check withheld the answer: it passes, with empty findings and the error saying why.</summary>
	public static bool Withheld(TempFolder tmp, JsonNode answer, string[] secrets)
	{
		var run = Check(tmp, answer, secrets);
		Assert.Equal(0, run.Code);
		if (run.Outputs["findings"].Length > 0)
			return false;
		Assert.StartsWith("::error::Claude's answer quotes", run.Out, StringComparison.Ordinal);
		return true;
	}

	/// <summary>A Read of folder/name and its result, as the action's execution file holds them (Claude Code 2.1.29x).</summary>
	public static JsonNode[] ReadOf(string folder, string name, string callId, JsonObject? file = null, string? error = null)
	{
		var path = $"{folder}/{name}";
		var use = Obj(("type", "assistant"), ("message", Obj(("id", "msg_" + callId), ("content", Arr(
			Obj(("type", "tool_use"), ("id", callId), ("name", "Read"), ("input", Obj(("file_path", path)))))))));
		var result = Obj(("type", "tool_result"), ("tool_use_id", callId), ("content", error ?? "1\tdiff --git a/x b/x\n"));
		if (error is not null)
			result["is_error"] = true;
		JsonNode account;
		if (error is not null)
			account = $"Error: {error}";
		else
		{
			var details = Obj(("filePath", path), ("content", "\u2026"), ("startLine", 1), ("numLines", 40), ("totalLines", 40));
			foreach (var (key, value) in file ?? [])
				details[key] = value?.DeepClone();
			account = Obj(("type", "text"), ("file", details));
		}
		return [use, Obj(("type", "user"), ("message", Obj(("role", "user"), ("content", Arr(result)))), ("tool_use_result", account))];
	}

	public static string PiecesFolder(TempFolder tmp) => Directory.CreateDirectory(Path.Combine(tmp.Path, "claude-review", "diff")).FullName;

	/// <summary>Runs the check over pieces in tmp: the findings it added after Claude's, and what it printed.</summary>
	public static (JsonArray Added, string Out) Hold(TempFolder tmp, IEnumerable<JsonNode>? messages = null, string listed = "", string skipped = "",
		JsonNode? answer = null, string held = "")
	{
		var folder = PiecesFolder(tmp);
		File.WriteAllText(Path.Combine(folder, "INDEX"), "The PR's diff of 4 file(s) in 3 piece(s).\n"
			+ "001.diff\t40 lines\tread\n\tworkflow\t.github/workflows/ci.yml\n"
			+ "002.diff\t40 lines\tread\n\tsource\tsrc/app.py\n\tsource\t\"src/odd\\tname.py\"\n"
			+ "003.diff\t40 lines\tnot read\n\tdocs\tREADME.md\n"
			+ "excluded (Copilot doesn't review these)\n\texcluded\tyarn.lock\n"
			+ "\texcluded\tdist/index.js\n"
			+ "held\t(nobody reads these here, so they hold the merge for a person)\n"
			+ "\texcluded\tdist/index.js\n\tbinary\tlib/Tool.dll\n");
		var run = Check(tmp, answer ?? Answer, [Secret], messages: messages, extra: new Dictionary<string, string>
		{
			["PIECES_DIR"] = folder,
			["LISTED_1"] = listed,
			["SKIPPED"] = skipped,
			["HELD"] = held,
		});
		Assert.Equal(0, run.Code);
		var findings = run.Posted["findings"]!.AsArray();
		return ([.. findings.Skip(1).Select(finding => finding?.DeepClone())], run.Out);
	}

	/// <summary>The (path, line, severity) of each finding.</summary>
	public static List<(string?, int, string?)> Rows(JsonArray findings) =>
		[.. findings.Select(f => ((string?)f!["path"], (int)f["line"]!, (string?)f["severity"]))];

	/// <summary>The lines between the log's ::stop-commands:: token line and the line that resumes them.</summary>
	public static string Stopped(string log)
	{
		var token = Regex.Match(log, "^::stop-commands::([0-9a-f]{32})$", RegexOptions.Multiline);
		Assert.True(token.Success, log);
		var start = log.IndexOf($"::stop-commands::{token.Groups[1].Value}", StringComparison.Ordinal);
		return log[start..log.IndexOf($"::{token.Groups[1].Value}::", StringComparison.Ordinal)];
	}

	/// <summary>An execution file holding messages, then a result with answer (an error result when answer is null).</summary>
	public static string Execution(TempFolder tmp, string name, JsonNode? answer, IEnumerable<JsonNode>? messages = null)
	{
		var path = tmp.File(name);
		JsonNode result = answer is not null
			? Obj(("type", "result"), ("subtype", "success"), ("structured_output", answer.DeepClone()))
			: Obj(("type", "result"), ("subtype", "error_during_execution"), ("is_error", true));
		File.WriteAllText(path, Arr([Obj(("type", "system")), .. (messages ?? []).Select(message => message.DeepClone()), result]).ToJsonString());
		return path;
	}

	/// <summary>
	/// Runs the check over answers.Length batches; answers[n] is batch n + 1's answer, null when it didn't answer, and reads[n + 1] the
	/// Reads in its execution file. Returns the exit code, the posted answer (null when none) and the log.
	/// </summary>
	public static (int Code, JsonObject? Answer, string Out) Batched(TempFolder tmp, JsonNode?[] answers, string[] listed,
		Dictionary<int, JsonNode[]>? reads = null, string[]? secrets = null, string skipped = "")
	{
		var folder = PiecesFolder(tmp);
		File.WriteAllText(Path.Combine(folder, "INDEX"), "The PR's diff.\n" + string.Concat(listed.SelectMany((names, at) =>
			names.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(name =>
				$"{name}\t40 lines\tread in batch {at + 1} of {answers.Length}\n\tsource\tsrc/{name}.py\n"))));
		var extra = new Dictionary<string, string> { ["PIECES_DIR"] = folder, ["BATCHES"] = answers.Length.ToString(System.Globalization.CultureInfo.InvariantCulture), ["SKIPPED"] = skipped };
		for (var n = 1; n <= answers.Length; n++)
		{
			extra[$"EXECUTION_FILE_{n}"] = Execution(tmp, $"execution{n}.json", answers[n - 1], reads?.GetValueOrDefault(n));
			extra[$"ANSWERED_{n}"] = answers[n - 1] is not null ? "true" : "false";
			extra[$"LISTED_{n}"] = listed[n - 1];
		}
		var run = Check(tmp, secrets: secrets ?? [Secret], path: tmp.File("execution1.json"), extra: extra);
		var findings = run.Outputs.GetValueOrDefault("findings") ?? "";
		return (run.Code, findings.Length > 0 ? JsonNode.Parse(findings)!.AsObject() : null, run.Out);
	}

	public static JsonNode[] ReadWholeOf(TempFolder tmp, string names, string tag)
	{
		var folder = Path.Combine(tmp.Path, "claude-review", "diff");
		return [.. names.Split(' ', StringSplitOptions.RemoveEmptyEntries).SelectMany(name => ReadOf(folder, name, tag + name))];
	}

	/// <summary>Each of listed's pieces read whole in its own batch, the first batch's calls tagged a, the second's b.</summary>
	public static Dictionary<int, JsonNode[]> ReadEach(TempFolder tmp, string[] listed) =>
		listed.Select((names, at) => (at + 1, ReadWholeOf(tmp, names, ((char)('a' + at)).ToString()))).ToDictionary(pair => pair.Item1, pair => pair.Item2);

	/// <summary>The workflow's MAX_SUMMARY_CHARS: the most of one batch's summary the joined review keeps.</summary>
	public static int SummaryShare => int.Parse(Regex.Match(WorkflowText, @"^\s+MAX_SUMMARY_CHARS = ([\d_]+)", RegexOptions.Multiline).Groups[1].Value
		.Replace("_", "", StringComparison.Ordinal), System.Globalization.CultureInfo.InvariantCulture);

	/// <summary>The workflow's ROWS_CUT_NOTE, which a batch whose rows were cut ends its overview with: its string literals, joined.</summary>
	public static string RowsCutNote
	{
		get
		{
			var literal = Regex.Match(WorkflowText, "ROWS_CUT_NOTE = (\\((?:\\s*\"[^\"\\n]*\")+\\))");
			Assert.True(literal.Success);
			var parts = Regex.Matches(literal.Groups[1].Value, "\"([^\"\\n]*)\"").Select(part => part.Groups[1].Value).ToList();
			Assert.All(parts, part => Assert.DoesNotMatch(@"\\[^n]", part));
			return string.Concat(parts).Replace("\\n", "\n", StringComparison.Ordinal);
		}
	}

	/// <summary>{number: the text of its section} in a joined review's overview or not_reviewed.</summary>
	public static Dictionary<int, string> BatchSections(string summary, int count)
	{
		var parts = Regex.Split(summary, $@"(?:\n\n)?\*\*Batch (\d+) of {count}\*\*\n\n");
		Assert.True(parts.Length % 2 == 1);
		var sections = new Dictionary<int, string>();
		for (var at = 1; at < parts.Length; at += 2)
			sections[int.Parse(parts[at], System.Globalization.CultureInfo.InvariantCulture)] = parts[at + 1];
		return sections;
	}

	public static string Text(JsonNode? node) => (string)node!;

	public static JsonNode? Last(JsonNode? node) => node!.AsArray()[node.AsArray().Count - 1];

	public static List<string> TextsOf(JsonNode? node) => [.. node!.AsArray().Select(item => (string)item!)];

	public static string Json(object value) => JsonSerializer.Serialize(value);
}
