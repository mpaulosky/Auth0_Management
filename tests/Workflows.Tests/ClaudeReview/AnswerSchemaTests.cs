using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Json.Schema;

using Workflows.Tests.Support;

using static Workflows.Tests.ClaudeReview.AnswerCheck;

namespace Workflows.Tests.ClaudeReview;

// What claude-review.yml asks Claude for and how it reads the answer: its header, the --json-schema the Review steps give, the prompt,
// and the answer check's credential patterns, run on their own through python3 -I - with the step's own definitions.
//
// The schema cases validate with JsonSchema.Net, pinned in Directory.Packages.props, under Draft 2020-12, as the Python suite's
// jsonschema.Draft202012Validator did.
//
// Ported from .github/scripts/tests/test_claude_review_workflow.py (#4); docs/migration/pytest-map-claude-review.tsv maps each case.
public partial class AnswerSchemaTests
{
	[Fact]
	public void Header_NamesPrAutomergeAmongWhatAddsReviewClaude()
	{
		// The header lists what adds review:claude. PR Auto-Merge does too, with the PAT.
		var header = new List<string>();
		foreach (var line in WorkflowText.Split('\n'))
		{
			if (line.StartsWith("\"on\":", StringComparison.Ordinal) || line.StartsWith("on:", StringComparison.Ordinal))
				break;
			if (line.StartsWith('#', StringComparison.Ordinal))
				header.Add(line.TrimStart('#').Trim());
		}
		var sentences = Regex.Split(string.Join(' ', header), @"(?<=[.!?])\s+");
		var adders = sentences.Where(sentence => Regex.IsMatch(sentence, @"\badds?\b") && sentence.Contains("review:claude", StringComparison.Ordinal)).ToList();

		Assert.True(adders.Count > 0, "the header has no sentence about what adds review:claude");
		Assert.Contains(adders, sentence => sentence.Contains("PR Auto-Merge", StringComparison.Ordinal));
	}

	static string ClaudeArgs => ReviewStepsTests.Get(ReviewStepsTests.Map(
		ReviewStepsTests.JobSteps("review").Single(step => ReviewStepsTests.Get(step, "id") == "claude_1"), "with")!, "claude_args")!;

	/// <summary>The --json-schema the Review steps give Claude.</summary>
	static string SchemaText => Regex.Match(ClaudeArgs, "--json-schema '([^']*)'").Groups[1].Value;

	static JsonObject Schema => JsonNode.Parse(SchemaText)!.AsObject();

	[Fact]
	public void Schema_AsksForTheStructuredFieldsAndASeverityOnEachFinding()
	{
		var schema = Schema;
		var properties = schema["properties"]!.AsObject();

		Equal(Strings("overview", "changes", "files", "findings"), schema["required"]);
		Assert.Equal(["advisory", "changes", "files", "findings", "not_reviewed", "overview"], properties.Select(pair => pair.Key).Order(StringComparer.Ordinal));
		var (files, finding) = (properties["files"]!["items"]!.AsObject(), properties["findings"]!["items"]!.AsObject());
		Equal(Strings("path", "description"), files["required"]);
		Assert.Equal(["description", "path"], files["properties"]!.AsObject().Select(pair => pair.Key).Order(StringComparer.Ordinal));
		Equal(Strings("path", "line", "severity", "body"), finding["required"]);
		Equal(Obj(("type", "string"), ("enum", Strings(Severities))), finding["properties"]!["severity"]);
		// The types, pinned here as well as by the validation cases below.
		var strings = Obj(("type", "array"), ("items", Obj(("type", "string"))));
		Equal(Obj(("type", "string")), properties["overview"]);
		Equal(Obj(("type", "string")), properties["not_reviewed"]);
		Equal(strings, properties["changes"]);
		Equal(strings, properties["advisory"]);
		Assert.Equal(("array", "array"), (Text(properties["files"]!["type"]), Text(properties["findings"]!["type"])));
		Assert.Equal(("object", "object"), (Text(files["type"]), Text(finding["type"])));
		Equal(Obj(("path", Obj(("type", "string"))), ("description", Obj(("type", "string")))), files["properties"]);
		Equal(Obj(("type", "string")), finding["properties"]!["path"]);
		Equal(Obj(("type", "string")), finding["properties"]!["body"]);
		Equal(Obj(("type", "integer"), ("minimum", 0), ("maximum", 1_000_000)), finding["properties"]!["line"]);
		// Claude may answer only in the fields that get posted.
		Assert.All((JsonObject[])[schema, files, finding], part => Assert.Equal(JsonValueKind.False, part["additionalProperties"]!.GetValueKind()));
	}

	[Theory]
	[InlineData("good", true)]
	[InlineData("without-advisory-and-not-reviewed", true)]
	[InlineData("finding-without-severity", false)]
	[InlineData("unknown-severity", false)]
	[InlineData("extra-field", false)]
	[InlineData("without-files", false)]
	[InlineData("file-without-description", false)]
	public void Schema_AcceptsAStructuredAnswerAndRefusesAFindingWithoutASeverity(string shape, bool valid)
	{
		var answer = shape switch
		{
			"good" => GoodAnswer,
			"without-advisory-and-not-reviewed" => Without(GoodAnswer, "advisory", "not_reviewed"),
			"finding-without-severity" => With(GoodAnswer, "findings", Arr(Finding("a.py", 1, "b"))),
			"unknown-severity" => With(GoodAnswer, "findings", Arr(Finding("a.py", 1, "b", "critical"))),
			"extra-field" => With(GoodAnswer, "summary", "s"),
			"without-files" => Without(GoodAnswer, "files"),
			_ => With(GoodAnswer, "files", Arr(Obj(("path", "a.py")))),
		};
		var schema = JsonSchema.FromText(SchemaText, new BuildOptions { Dialect = Dialect.Draft202012 });
		using var instance = JsonDocument.Parse(answer.ToJsonString());

		var result = schema.Evaluate(instance.RootElement);

		Assert.Equal(valid, result.IsValid);
	}

	[Fact]
	public void Prompt_AsksForTheStructuredFieldsSeveritiesAndTitledFindings()
	{
		var prompt = string.Join(' ', WorkflowText.Split((char[])[' ', '\t', '\n', '\r', '\f', '\v'], StringSplitOptions.RemoveEmptyEntries));

		foreach (var field in (string[])["- overview:", "- changes:", "- files:", "- advisory:", "- not_reviewed:"])
			Assert.Contains(field, prompt, StringComparison.Ordinal);
		Assert.Contains("Give no verdict", prompt, StringComparison.Ordinal);
		foreach (var level in Severities)
			Assert.Contains($"- {level}:", prompt, StringComparison.Ordinal);
		Assert.Contains("Start each finding's body with a bold one-line title", prompt, StringComparison.Ordinal);
		// A PR's review runs the base's posting script, so the prompt asks for suggestions only once that script vets them, in a later
		// change.
		Assert.DoesNotContain("suggestion", prompt, StringComparison.OrdinalIgnoreCase);
	}

	// ── The answer check's credential definitions, run on their own ──

	/// <summary>The step's script from the line that starts at to the line that starts until, as Python to run.</summary>
	static string Fragment(string at, string until)
	{
		var script = Script;
		var start = script.IndexOf(at, StringComparison.Ordinal);
		Assert.True(start >= 0, at);
		var end = script.IndexOf(until, start, StringComparison.Ordinal);
		Assert.True(end >= 0, until);
		return script[start..end];
	}

	static string Credentials => Fragment("CREDENTIAL = re.compile(", "\n\n\ndef answer_in");

	/// <summary>Runs Python: the step's credential definitions, then driver, with TEXT the contents of a file; what driver printed, parsed.</summary>
	static JsonNode RunCredentials(string text, string driver, string? more = null)
	{
		using var tmp = new TempFolder();
		var input = tmp.File("text");
		File.WriteAllText(input, text, new UTF8Encoding(false));
		var body = "import json, os, re, sys, unicodedata\n\n" + Credentials + "\n\n" + (more ?? "") + "\n\n"
			+ "with open(os.environ[\"TEXT_FILE\"], encoding=\"utf-8\") as file:\n    TEXT = file.read()\n" + driver;

		var done = Steps.RunStep(Steps.Python(body), new Dictionary<string, string> { ["TEXT_FILE"] = input });

		Assert.True(done.ExitCode == 0, done.Stderr);
		return JsonNode.Parse(done.Stdout)!;
	}

	/// <summary>redact_credentials(text): the text it returned, its count, and whether CREDENTIAL still matches the text.</summary>
	static (string Redacted, int Count, bool Found) Redact(string text)
	{
		var result = RunCredentials(text,
			"redacted, count = redact_credentials(TEXT)\nprint(json.dumps({\"redacted\": redacted, \"count\": count, \"found\": bool(CREDENTIAL.search(redacted))}))\n");
		return (Text(result["redacted"]), (int)result["count"]!, (bool)result["found"]!);
	}

	static string AJwt(int first = 12, int second = 12, int third = 12, string prefix = "eyJ") =>
		$"{prefix}{new string('a', first)}.eyJ{new string('b', second)}.{new string('c', third)}";

	static readonly string Glued = "ghp_" + new string('A', 36) + "_" + AJwt();

	[Theory]
	[InlineData("jwt")]
	[InlineData("prefixed")]
	[InlineData("glued to ghp")]
	[InlineData("installation token")]
	[InlineData("long payload")]
	[InlineData("long header")]
	[InlineData("long signature")]
	[InlineData("run of eyJ")]
	[InlineData("in parentheses")]
	public void Redaction_NoCredentialShapedText_Survives(string shape)
	{
		var text = shape switch
		{
			"jwt" => AJwt(),
			"prefixed" => "x-" + AJwt(),
			"glued to ghp" => Glued,
			"installation token" => "ghs_123_" + AJwt(),
			// A payload past MAX_TOKEN_RUN: the signature goes too.
			"long payload" => AJwt(second: 200),
			"long header" => AJwt(first: 200),
			"long signature" => AJwt(third: 300),
			"run of eyJ" => string.Concat(Enumerable.Repeat("eyJ", 70_000)),
			_ => "(" + AJwt() + ")",
		};

		var (redacted, count, found) = Redact($"see {text} end");

		Assert.True(count >= 1);
		Assert.StartsWith("see ", redacted, StringComparison.Ordinal);
		Assert.EndsWith(" end", redacted, StringComparison.Ordinal);
		Assert.False(found);
		Assert.DoesNotContain("bbbbbbbb", redacted, StringComparison.Ordinal);
		Assert.DoesNotContain("cccccccc", redacted, StringComparison.Ordinal);
	}

	static readonly string LongName = "tests/Get_Articles_When_" + new string('A', 130) + "_Returns_401.cs";

	// Long tokens that start no credential: a generated test's name, an identifier, a hex digest, a base64 blob.
	[Theory]
	[InlineData("test name")]
	[InlineData("identifier")]
	[InlineData("sha512 digest")]
	[InlineData("base64 blob")]
	[InlineData("dotted name")]
	public void Redaction_ALongTokenThatStartsNoCredential_IsLeftAloneWithNoWarning(string shape)
	{
		var text = shape switch
		{
			"test name" => LongName,
			"identifier" => "Get" + string.Concat(Enumerable.Repeat("Articles", 30)) + "ForTheCurrentUser",
			"sha512 digest" => string.Concat(Enumerable.Repeat("9f86d081884c7d659a2feaa0c55ad015", 8)),
			"base64 blob" => string.Concat(Enumerable.Repeat("QUJDREVGR0hJSktMTU5PUFFSU1RVVldYWVo", 5)) + "==",
			_ => "Company." + string.Concat(Enumerable.Repeat("Segment", 30)) + ".Service",
		};
		var sentence = $"The finding is in {text}, which is not a secret.";

		var (redacted, count, _) = Redact(sentence);

		Assert.Equal((sentence, 0), (redacted, count));
	}

	// Each one starts a credential and holds a run over MAX_TOKEN_RUN. CREDENTIAL alone either leaves part of it behind (the ghp, ghu and
	// sk-ant cases) or matches none of it (the others), so only the long-run rule replaces it whole, and each start it looks for is pinned.
	[Theory]
	[InlineData("ghp")]
	[InlineData("ghu")]
	[InlineData("sk-ant")]
	[InlineData("github_pat")]
	[InlineData("eyJ in the middle")]
	[InlineData("start in the first segment")]
	[InlineData("start in a later segment")]
	[InlineData("start before the long segment")]
	public void Redaction_ALongTokenThatStartsACredential_IsStillReplacedWhole(string shape)
	{
		var text = shape switch
		{
			"ghp" => "ghp_" + new string('A', 40) + "_" + new string('b', 200),
			"ghu" => "ghu_" + new string('A', 40) + "_" + new string('b', 200),
			"sk-ant" => "sk-ant-" + new string('a', 30) + "." + new string('b', 200),
			"github_pat" => "github_pat_" + new string('a', 300),
			"eyJ in the middle" => "prefix" + new string('q', 140) + "eyJ" + new string('q', 140),
			"start in the first segment" => "ghp_1." + new string('b', 200),
			"start in a later segment" => new string('a', 200) + ".eyJ" + new string('b', 20),
			_ => "sk-ant-" + new string('a', 5) + "." + new string('b', 200),
		};

		var (redacted, count, _) = Redact($"see {text} end");

		Assert.Equal(("see [redacted] end", 1), (redacted, count));
	}

	[Fact]
	public void Redaction_ALongRunInAChainWithNoStart_IsLeftAloneWhereverItSits()
	{
		var text = "see " + new string('x', 200) + ".Service and Company." + new string('y', 200) + " end";

		var (redacted, count, _) = Redact(text);

		Assert.Equal((text, 0), (redacted, count));
	}

	[Fact]
	public void Redaction_TheWorkflowsRedact_LeavesALongFileNameInAPathFieldAlone()
	{
		var answer = Obj(("summary", "see " + AJwt()), ("findings", Arr(Obj(("path", LongName), ("line", 3), ("body", "see " + AJwt())))));

		var result = RunCredentials(answer.ToJsonString(), "redacted, count = redact(json.loads(TEXT))\nprint(json.dumps({\"redacted\": redacted, \"count\": count}))\n",
			Fragment("def redact(value, key=None):", "def write_outputs"));

		var redacted = result["redacted"]!;
		Assert.Equal(LongName, Text(redacted["findings"]![0]!["path"]));
		Assert.DoesNotContain("bbbbbbbb", Text(redacted["summary"]), StringComparison.Ordinal);
		Assert.DoesNotContain("bbbbbbbb", Text(redacted["findings"]![0]!["body"]), StringComparison.Ordinal);
		Assert.Equal(2, (int)result["count"]!);
	}
}
