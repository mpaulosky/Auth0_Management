using System.Text.Json.Nodes;

using Workflows.Tests.Support;

using static Workflows.Tests.ClaudeReview.AnswerCheck;

namespace Workflows.Tests.ClaudeReview;

// claude-review.yml's "Warn when Claude didn't review" step, run as the workflow runs it, with bash -e -o pipefail -c, over execution
// files a test writes: its Python heredoc, then the build of claude_review_steps.cs whose warn ports it (#7), each held to the Python's
// recorded runs (Steps.RunStep).
//
// Ported from .github/scripts/tests/test_claude_review_workflow.py (#4); docs/migration/pytest-map-claude-review.tsv maps each case.
public class WarnStepTests
{
	static WorkflowStep Step => WorkflowFiles.Step("claude-review.yml", "Warn when Claude didn't review");

	/// <summary>What the step printed; it never fails.</summary>
	static string Warn(Dictionary<string, string> env)
	{
		var done = Steps.RunStep(Step, env);
		Assert.True(done.ExitCode == 0, done.Stderr);
		return done.Stdout;
	}

	static string Write(TempFolder tmp, string name, JsonNode content)
	{
		var path = tmp.File(name);
		File.WriteAllText(path, content.ToJsonString());
		return path;
	}

	static JsonObject Result(params (string Key, JsonNode? Value)[] fields) => Obj([("type", "result"), .. fields]);

	[Theory]
	[InlineData("bad-key", true)]
	[InlineData("expired-oauth", true)]
	[InlineData("401", true)]
	[InlineData("usage-limit", false)]
	[InlineData("overloaded", false)]
	[InlineData("costed", false)]
	[InlineData("no-error", false)]
	public void WarnStep_TheWarning_TellsASignInFailureFromALimit(string shape, bool signIn)
	{
		(string Key, JsonNode? Value)[] result = shape switch
		{
			"bad-key" => [("is_error", true), ("result", "Invalid API key · Please run /login")],
			"expired-oauth" => [("is_error", true), ("result", "OAuth token has expired. Please obtain a new token or refresh your existing token.")],
			"401" => [("is_error", true), ("result", "API Error: 401 {\"type\":\"error\",\"error\":{\"type\":\"authentication_error\"}}")],
			// 403 in the reset time.
			"usage-limit" => [("is_error", true), ("result", "Claude AI usage limit reached|1759940300")],
			"overloaded" => [("is_error", true), ("result", "API Error: 529 {\"type\":\"overloaded_error\"} request_id: req_011C403abc")],
			// It reached the model, whatever its text says.
			"costed" => [("is_error", true), ("result", "Invalid API key"), ("total_cost_usd", 0.41), ("modelUsage", Obj(("claude-opus-5-5", Obj())))],
			_ => [("is_error", false), ("result", "done")],
		};
		using var tmp = new TempFolder();
		var execution = Write(tmp, "execution.json", Arr(Obj(("type", "system")), Result([("total_cost_usd", 0), ("modelUsage", Obj()), .. result])));

		var log = Warn(new() { ["OUTCOME_1"] = "failure", ["EXECUTION_FILE_1"] = execution });

		Assert.Equal(signIn, log.Contains("Claude never reached the model", StringComparison.Ordinal));
		Assert.Equal(!signIn, log.Contains("once a usage limit has reset", StringComparison.Ordinal));
	}

	[Theory]
	[InlineData("error_max_budget_usd")]
	[InlineData("error_max_turns")]
	public void WarnStep_TheWarning_SaysACappedReviewShouldntBeRerun(string subtype)
	{
		using var tmp = new TempFolder();
		var execution = Write(tmp, "execution.json", Arr(Result(("subtype", subtype), ("is_error", true), ("result", ""), ("total_cost_usd", 2.97),
			("modelUsage", Obj(("claude-opus-5-5", Obj()))))));

		var log = Warn(new() { ["OUTCOME_1"] = "failure", ["EXECUTION_FILE_1"] = execution });

		Assert.Contains("hit its spending or turn cap", log, StringComparison.Ordinal);
		Assert.DoesNotContain("once a usage limit has reset", log, StringComparison.Ordinal);
	}

	[Fact]
	public void WarnStep_TheWarning_SaysAReviewTheActionRejectedForItsTurnsShouldntBeRerun()
	{
		// Claude Code reports success; the action rejects num_turns over --max-turns.
		using var tmp = new TempFolder();
		var execution = Write(tmp, "execution.json", Arr(Result(("subtype", "success"), ("is_error", false), ("num_turns", 31), ("total_cost_usd", 1.9),
			("modelUsage", Obj(("claude-opus-5-5", Obj()))))));
		var env = new Dictionary<string, string> { ["OUTCOME_1"] = "failure", ["EXECUTION_FILE_1"] = execution, ["MAX_TURNS"] = "30" };

		Assert.Contains("hit its spending or turn cap", Warn(env), StringComparison.Ordinal);
		env["MAX_TURNS"] = "31";
		Assert.Contains("once a usage limit has reset", Warn(env), StringComparison.Ordinal);
	}

	[Fact]
	public void WarnStep_ItsMaxTurns_IsTheReviewSteps()
	{
		// The Review step's claude_args must pass --max-turns, and every number given for it anywhere, comments included, must be the
		// warning step's MAX_TURNS.
		var text = WorkflowText;
		var lines = text.Split('\n');
		var step = Array.FindIndex(lines, line => line.Trim() == "- name: Review");
		Assert.True(step >= 0, "claude-review.yml has no step named Review");
		var stepEnd = Array.FindIndex(lines, step + 1, line => line.Trim().StartsWith("- name: ", StringComparison.Ordinal));
		stepEnd = stepEnd < 0 ? lines.Length : stepEnd;
		var start = Array.FindIndex(lines, step, stepEnd - step, line => line.Trim() == "claude_args: >-");
		Assert.True(start >= 0, "the Review step has no claude_args: >- block");
		static int Indent(string line) => line.Length - line.TrimStart().Length;
		var indent = Indent(lines[start]) + 1;
		var end = Array.FindIndex(lines, start + 1, line => line.Trim().Length > 0 && Indent(line) < indent);
		end = end < 0 ? lines.Length : end;
		const string maxTurns = "--max-turns(?:=|\\s+)\"?(\\d+)";
		var args = System.Text.RegularExpressions.Regex.Matches(string.Join('\n', lines[(start + 1)..end]), maxTurns).Select(match => match.Groups[1].Value).ToList();
		var limit = System.Text.RegularExpressions.Regex.Matches(text, "^\\s+MAX_TURNS: \"(\\d+)\"$", System.Text.RegularExpressions.RegexOptions.Multiline)
			.Select(match => match.Groups[1].Value).ToList();
		Assert.Single(args);
		Assert.Single(limit);
		Assert.Equal(limit, args);
		Assert.Equal(limit, System.Text.RegularExpressions.Regex.Matches(text, maxTurns).Select(match => match.Groups[1].Value).Distinct());
	}

	[Fact]
	public void WarnStep_NoWarning_WhenEveryBatchAnswered()
	{
		Assert.Equal("", Warn(new() { ["BATCHES"] = "2", ["ANSWERED_1"] = "true", ["ANSWERED_2"] = "true" }));
	}

	[Fact]
	public void WarnStep_TheWarning_RunsOnEveryReviewItCouldWarnAbout()
	{
		// Not only when no batch answered: a batch that didn't answer beside one that did is warned about too.
		var step = ReviewStepsTests.JobSteps("review").Single(step => ReviewStepsTests.Get(step, "name") == "Warn when Claude didn't review");

		Assert.Equal("steps.secret.outputs.enabled == 'true' && runner.debug != '1'", ReviewStepsTests.Get(step, "if"));
	}

	[Theory]
	[InlineData("", 1)]
	[InlineData("0", 1)]
	[InlineData("x", 1)]
	[InlineData("3", 3)]
	[InlineData("4", 4)]
	[InlineData("5", 4)]
	[InlineData("9", 4)]
	public void WarnStep_TheWarningsBatchCount_IsKeptBetweenOneAndTheReviewSteps(string batches, int counted)
	{
		var env = new Dictionary<string, string> { ["BATCHES"] = batches, ["ANSWERED_1"] = "true" };
		for (var n = 2; n < 10; n++)
			env[$"ANSWERED_{n}"] = "false";

		var log = Warn(env);

		Assert.Equal(Enumerable.Range(2, counted - 1).Select(n => $"::warning::Claude Review's batch {n} of {counted}"),
			log.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split(" ended")[0]));
	}

	[Fact]
	public void WarnStep_ABatchWithoutAnAnswerBesideOneThatAnswered_WarnsThatItsPiecesHold()
	{
		using var tmp = new TempFolder();
		var capped = Write(tmp, "capped.json", Arr(Result(("subtype", "error_max_budget_usd"), ("is_error", true))));

		var log = Warn(new()
		{
			["BATCHES"] = "3",
			["ANSWERED_1"] = "true",
			["ANSWERED_2"] = "false",
			["OUTCOME_2"] = "failure",
			["EXECUTION_FILE_2"] = capped,
			["ANSWERED_3"] = "false",
			["OUTCOME_3"] = "failure",
			["EXECUTION_FILE_3"] = tmp.File("missing.json"),
		});

		var lines = log.Split('\n', StringSplitOptions.RemoveEmptyEntries);
		Assert.Equal(2, lines.Length);
		Assert.All(lines, line => Assert.Contains("so its pieces hold the merge", line, StringComparison.Ordinal));
		Assert.StartsWith("::warning::Claude Review's batch 2 of 3", lines[0], StringComparison.Ordinal);
		Assert.Contains("spending or turn cap", lines[0], StringComparison.Ordinal);
		Assert.StartsWith("::warning::Claude Review's batch 3 of 3", lines[1], StringComparison.Ordinal);
		Assert.Contains("usage limit has reset", lines[1], StringComparison.Ordinal);
	}

	[Fact]
	public void WarnStep_BatchesPastTheCount_ArentWarnedAbout()
	{
		Assert.Equal("", Warn(new() { ["BATCHES"] = "1", ["ANSWERED_1"] = "true", ["ANSWERED_2"] = "false" }));
	}

	[Fact]
	public void WarnStep_WhenNoBatchAnswered_ASignInFailureComesFirst()
	{
		using var tmp = new TempFolder();
		var unreached = Write(tmp, "unreached.json", Arr(Result(("is_error", true), ("result", "Invalid API key · Please run /login"),
			("total_cost_usd", 0), ("modelUsage", Obj()))));
		var capped = Write(tmp, "capped.json", Arr(Result(("subtype", "error_max_turns"), ("is_error", true))));

		var log = Warn(new()
		{
			["BATCHES"] = "2",
			["EXECUTION_FILE_1"] = capped,
			["EXECUTION_FILE_2"] = unreached,
			["OUTCOME_1"] = "failure",
			["OUTCOME_2"] = "failure",
		});

		Assert.Equal(1, System.Text.RegularExpressions.Regex.Count(log, "::warning::"));
		Assert.Contains("Claude never reached the model", log, StringComparison.Ordinal);
	}

	// The result's text as Python's str() and lower() give it, searched with Python's \b: a word character is any Unicode letter or
	// number, or _. Each case was recorded from the Python step before claude_review_steps.cs took it over (#7).
	[Theory]
	[InlineData("\"Invalid API key (ref x429)\"", true)] // x429 is no whole word, so no limit
	[InlineData("\"HTTP 401\u00b2\"", false)] // superscript two is a number, so 401 isn't a whole word
	[InlineData("\"\u0130NVALID API KEY\"", false)] // lower() makes the dotted I two characters, i and a dot above
	[InlineData("401", true)] // str(401)
	[InlineData("[\"401\"]", true)] // ['401']
	[InlineData("[\"a\\n401\"]", false)] // ['a\\n401']: repr escapes the line break, so n401 is one word
	[InlineData("null", false)] // None
	[InlineData("{\"code\": 403, \"code\": 1}", false)] // {'code': 1}: the last value of a repeated key
	public void WarnStep_TheSignInSearch_ReadsTheResultAsPythonDid(string result, bool signIn)
	{
		using var tmp = new TempFolder();
		var execution = tmp.File("execution.json");
		File.WriteAllText(execution, $"[{{\"type\": \"result\", \"is_error\": true, \"result\": {result}, \"total_cost_usd\": 0}}]");

		var log = Warn(new() { ["OUTCOME_1"] = "failure", ["EXECUTION_FILE_1"] = execution });

		Assert.Equal(signIn, log.Contains("Claude never reached the model", StringComparison.Ordinal));
	}

	// A string with an unpaired surrogate escape, as Node's JSON.stringify writes a message cut in the middle of an emoji: Python's json
	// takes it as a string holding that surrogate and goes on, so the C# reads it too, wherever it reads a string or a key (#7).
	[Theory]
	[InlineData("\"result\": \"\\ud800 Invalid API key\"", true)]
	[InlineData("\"result\": \"Invalid API key \\udc00\"", true)]
	[InlineData("\"result\": \"\\ud800 usage limit reached\"", false)]
	[InlineData("\"result\": \"\\ud800 HTTP 401\\ud835\\udfce\"", false)] // a pair of escapes is one character, a bold zero: 401 isn't a word
	[InlineData("\"result\": [\"\\ud800\", \"Invalid API key\"]", true)] // ['\ud800', 'Invalid API key']
	[InlineData("\"result\": {\"\\ud800\": \"Invalid API key\"}", true)] // {'\ud800': 'Invalid API key'}
	[InlineData("\"\\ud800\": 1, \"result\": \"Invalid API key\"", true)] // a key that isn't the one looked for
	[InlineData("\"result\": \"Invalid API key\", \"is_error\": \"\\ud800\"", true)] // a string that isn't empty is true
	[InlineData("\"result\": \"Invalid API key\", \"subtype\": \"\\ud800\"", true)]
	[InlineData("\"result\": \"Invalid API key\", \"type\": \"\\ud800\"", false)] // the last type isn't result, so nothing is found
	public void WarnStep_ALoneSurrogateEscape_IsReadAsPythonDid(string fields, bool signIn)
	{
		using var tmp = new TempFolder();
		var execution = tmp.File("execution.json");
		File.WriteAllText(execution, $"[{{\"type\": \"result\", \"is_error\": true, \"total_cost_usd\": 0, {fields}}}]");

		var log = Warn(new() { ["OUTCOME_1"] = "failure", ["EXECUTION_FILE_1"] = execution });

		Assert.Equal(signIn, log.Contains("Claude never reached the model", StringComparison.Ordinal));
		Assert.Equal(!signIn, log.Contains("once a usage limit has reset", StringComparison.Ordinal));
	}

	// Python's truthiness: a cost of 0.0, -0.0 or 0e5 is no cost, and a turn count is an int only without a fraction or exponent.
	[Theory]
	[InlineData("\"total_cost_usd\": 0.0", "never reached the model")]
	[InlineData("\"total_cost_usd\": -0.0", "never reached the model")]
	[InlineData("\"total_cost_usd\": 0e5", "never reached the model")]
	[InlineData("\"total_cost_usd\": 1e-400", "never reached the model")] // 0.0 once read
	[InlineData("\"total_cost_usd\": 0.01", "once a usage limit has reset")]
	[InlineData("\"num_turns\": 31.0", "never reached the model")] // a float, which the turn cap ignores
	[InlineData("\"num_turns\": 31", "hit its spending or turn cap")]
	public void WarnStep_ACostOrTurnCount_IsReadAsPythonDid(string field, string expected)
	{
		using var tmp = new TempFolder();
		var execution = tmp.File("execution.json");
		File.WriteAllText(execution, $"[{{\"type\": \"result\", \"is_error\": true, \"result\": \"Invalid API key\", {field}}}]");

		Assert.Contains(expected, Warn(new() { ["OUTCOME_1"] = "failure", ["EXECUTION_FILE_1"] = execution }), StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("3_0", "hit its spending or turn cap")]
	[InlineData(" 31\t", "never reached the model")]
	[InlineData("+31", "never reached the model")]
	public void WarnStep_MaxTurns_IsReadAsPythonsIntReadsIt(string maxTurns, string expected)
	{
		using var tmp = new TempFolder();
		var execution = Write(tmp, "execution.json", Arr(Result(("is_error", true), ("result", "Invalid API key"), ("num_turns", 31))));

		Assert.Contains(expected, Warn(new() { ["OUTCOME_1"] = "failure", ["EXECUTION_FILE_1"] = execution, ["MAX_TURNS"] = maxTurns }),
			StringComparison.Ordinal);
	}

	[Fact]
	public void WarnStep_AnExecutionFileThatStartsWithABom_IsUnreadable()
	{
		using var tmp = new TempFolder();
		var execution = tmp.File("execution.json");
		File.WriteAllText(execution, "\uFEFF[{\"type\": \"result\", \"is_error\": true, \"result\": \"Invalid API key\"}]");

		Assert.Contains("once a usage limit has reset", Warn(new() { ["OUTCOME_1"] = "failure", ["EXECUTION_FILE_1"] = execution }),
			StringComparison.Ordinal);
	}

	[Fact]
	public void WarnStep_TheWarning_SurvivesAMissingExecutionFile()
	{
		using var tmp = new TempFolder();

		Assert.Contains("once a usage limit has reset", Warn(new() { ["OUTCOME_1"] = "failure", ["EXECUTION_FILE_1"] = tmp.File("x") }), StringComparison.Ordinal);
	}
}
