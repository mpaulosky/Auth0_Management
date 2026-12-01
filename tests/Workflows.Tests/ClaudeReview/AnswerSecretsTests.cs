using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

using Workflows.Tests.Support;

using static Workflows.Tests.ClaudeReview.AnswerCheck;

namespace Workflows.Tests.ClaudeReview;

// claude-review.yml's "Check Claude's answer for secrets" step (id: answer): what it redacts, what it withholds, and an execution
// file it can't read. The step runs as the workflow runs it, its heredoc on python3 -I -; AnswerCheck.cs writes its inputs.
//
// Ported from .github/scripts/tests/test_claude_review_workflow.py (#4); docs/migration/pytest-map-claude-review.tsv maps each case.
public class AnswerSecretsTests
{
	[Fact]
	public void AnswerCheck_AnAnswer_PassesOnWithCredentialsRedacted()
	{
		using var tmp = new TempFolder();
		var answer = Obj(("summary", "Uses " + Tokens[1]), ("findings", Arr(Finding("a.py", 1, "See " + Jwt))));

		var run = Check(tmp, answer, [Secret]);

		Assert.Equal((0, "2"), (run.Code, run.Outputs["redacted"]));
		Assert.Contains("Redacted 2", run.Out, StringComparison.Ordinal);
		Assert.Equal("See " + Redacted, Text(run.Posted["findings"]![0]!["body"]));
		Assert.DoesNotContain(Tokens[1], run.Outputs["findings"], StringComparison.Ordinal);
		Assert.DoesNotContain(Jwt, run.Outputs["findings"], StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_OnlyTheSchemasFields_ArePassedOn()
	{
		using var tmp = new TempFolder();
		var answer = Obj(("summary", "s"), ("debug", Arr(115, 107)), (Tokens[1], "x"),
			("findings", Arr(Obj(("path", "a.py"), ("line", 3), ("body", "b"), ("extra", "e")))));

		var run = Check(tmp, answer, [Secret]);

		Equal(Obj(("summary", "s"), ("findings", Arr(Finding("a.py", 3, "b")))), run.Posted);
		Assert.Equal("0", run.Outputs["redacted"]);
	}

	[Fact]
	public void AnswerCheck_TheStructuredFieldsAndSeverity_ArePassedOnAndNothingElse()
	{
		using var tmp = new TempFolder();
		var finding = With(GoodAnswer["findings"]![0]!.AsObject(), "extra", "e");
		var answer = With(With(GoodAnswer, "files", Arr(Obj(("path", "a.py"), ("description", "d"), ("extra", Arr(115, 107))))), "findings", Arr(finding));

		Equal(GoodAnswer, Check(tmp, answer, [Secret]).Posted);
	}

	[Fact]
	public void AnswerCheck_ACredentialInAnyStructuredField_IsRedacted()
	{
		using var tmp = new TempFolder();
		var answer = Obj(("overview", "o " + Tokens[1]), ("changes", Strings("Uses " + Jwt)), ("advisory", Strings("a " + Tokens[1])),
			("not_reviewed", "n " + Jwt), ("files", Arr(Obj(("path", "src/" + Tokens[1]), ("description", "Holds " + Tokens[1])))),
			("findings", Arr(Finding("a.py", 1, "b", "low"))));

		var run = Check(tmp, answer, [Secret]);

		var posted = run.Posted;
		Assert.Equal((0, "6"), (run.Code, run.Outputs["redacted"]));
		Assert.DoesNotContain(Tokens[1], run.Outputs["findings"], StringComparison.Ordinal);
		Assert.DoesNotContain(Jwt, run.Outputs["findings"], StringComparison.Ordinal);
		Assert.Equal(["Uses " + Redacted], TextsOf(posted["changes"]));
		Assert.Equal("Holds " + Redacted, Text(posted["files"]![0]!["description"]));
		Assert.Equal("src/" + Redacted, Text(posted["files"]![0]!["path"]));
	}

	[Theory]
	[InlineData("overview")]
	[InlineData("changes")]
	[InlineData("advisory")]
	[InlineData("not_reviewed")]
	[InlineData("files-description")]
	[InlineData("files-path")]
	public void AnswerCheck_ASecretInAStructuredField_WithholdsTheAnswer(string shape)
	{
		var (field, leak) = shape switch
		{
			"overview" => ("overview", (JsonNode)("o " + Secret)),
			"changes" => ("changes", Strings("c " + Secret)),
			"advisory" => ("advisory", Strings("a " + Secret)),
			"not_reviewed" => ("not_reviewed", (JsonNode)("n " + Secret)),
			"files-description" => ("files", Arr(Obj(("path", "a.py"), ("description", Secret)))),
			_ => ("files", Arr(Obj(("path", "src/" + Secret), ("description", "d")))),
		};
		using var tmp = new TempFolder();

		Assert.True(Withheld(tmp, With(GoodAnswer, field, leak), [Secret]));
	}

	[Fact]
	public void AnswerCheck_ASecretSpelledOutInLineNumbers_IsWithheld()
	{
		using var tmp = new TempFolder();
		var findings = Arr([.. Secret[13..33].Select(c => (JsonNode)Finding("a.py", c, "b"))]);

		Assert.True(Withheld(tmp, Obj(("summary", "s"), ("findings", findings)), [Secret]));
	}

	// The whole secret, its body's first window, a middle one and its last one.
	[Theory]
	[InlineData("whole")]
	[InlineData("first")]
	[InlineData("middle")]
	[InlineData("last")]
	public void AnswerCheck_AnAnswerQuotingASecretEvenInPart_IsWithheld(string window)
	{
		var quote = window switch
		{
			"whole" => Secret,
			"first" => Secret[13..29],
			"middle" => "x" + Secret[40..56] + "y",
			_ => Secret[^16..],
		};
		using var tmp = new TempFolder();

		Assert.True(Withheld(tmp, Obj(("summary", "s"), ("findings", Arr(Finding("a.py", 1, $"The token is {quote}.")))), [Secret]));
	}

	// Accented letters too, which NFKD would split into a base letter between the pieces and a mark; the NFKC comparison strips them
	// whole.
	[Theory]
	[InlineData("`")]
	[InlineData("\n")]
	[InlineData("` `")]
	[InlineData("-")]
	[InlineData("\t")]
	[InlineData("é")]
	[InlineData("ạ")]
	public void AnswerCheck_ASecretQuotedInShortPieces_IsWithheld(string separator)
	{
		var body = Secret[13..];
		var pieces = string.Join(separator, Enumerable.Range(0, (body.Length + 14) / 15).Select(i => body[(i * 15)..Math.Min(body.Length, i * 15 + 15)]));
		using var tmp = new TempFolder();

		Assert.True(Withheld(tmp, Obj(("summary", pieces), ("findings", Arr())), [Secret]));
	}

	[Theory]
	[InlineData(0xFEE0)]
	[InlineData(null)]
	public void AnswerCheck_ASecretInLookAlikeCharacters_IsWithheld(int? offset)
	{
		// Fullwidth, or mathematical bold: both normalise to ASCII under NFKC and NFKD.
		string LookAlike(char c) => offset is { } shift
			? char.ConvertFromUtf32(c + shift)
			: char.ConvertFromUtf32(char.IsUpper(c) ? 0x1D400 + c - 65 : char.IsLower(c) ? 0x1D41A + c - 97 : 0x1D7CE + c - 48);
		using var tmp = new TempFolder();

		Assert.True(Withheld(tmp, Obj(("summary", string.Concat(Secret[13..33].Select(LookAlike))), ("findings", Arr())), [Secret]));
	}

	// Each letter followed by a dot below: as written, and composed into one character where Unicode has one. NFKC composes both into
	// non-ASCII letters and strips them; the NFKD comparison strips only the marks.
	[Theory]
	[InlineData(null)]
	[InlineData("NFC")]
	public void AnswerCheck_ASecretWithAMarkOnEachLetter_IsWithheld(string? form)
	{
		var quote = string.Concat(Secret[13..33].Select(c => c + "̣"));
		if (form is not null)
		{
			quote = quote.Normalize(NormalizationForm.FormC);
			Assert.Contains(quote, c => c > 127 && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
		}
		using var tmp = new TempFolder();

		Assert.True(Withheld(tmp, Obj(("summary", quote), ("findings", Arr())), [Secret]));
	}

	[Fact]
	public void AnswerCheck_ASecretInAnExtraField_IsWithheldToo()
	{
		using var tmp = new TempFolder();

		Assert.True(Withheld(tmp, Obj(("summary", "s"), ("findings", Arr()), (Secret[20..40], 1)), [Secret]));
	}

	// Six of the answer check's accepted limits (claude-review.yml lists them), pinned so a change to them is deliberate. Pieces are
	// joined by a character of the body that isn't next to them in it, so no window across a join is a window of the secret.
	static readonly string Body = Secret[13..];

	static readonly string Separated = string.Concat(Enumerable.Range(0, 3).Select(i => Body[(i * 15)..(i * 15 + 15)] + Body[i * 15 + 20]));

	[Theory]
	[InlineData("separated")]
	[InlineData("fields")]
	[InlineData("codes")]
	[InlineData("reversed")]
	[InlineData("marks-and-accents")]
	[InlineData("fullwidth-joins")]
	public void AnswerCheck_TheAcceptedLimits_GetThrough(string shape)
	{
		var answer = shape switch
		{
			// Pieces split by letters or digits.
			"separated" => Obj(("summary", Separated), ("findings", Arr())),
			// Pieces in separate fields, with the keys' letters between them.
			"fields" => Obj(("summary", Body[..15]), ("findings", Arr(Finding("a.py", 1, Body[15..30])))),
			// Character codes written as digits.
			"codes" => Obj(("summary", string.Join(' ', Body[..20].Select(c => ((int)c).ToString(CultureInfo.InvariantCulture)))), ("findings", Arr())),
			// A reversed quote.
			"reversed" => Obj(("summary", new string([.. Body.Reverse()])), ("findings", Arr())),
			// Both Unicode tricks at once: a mark on each letter, and pieces joined by an accented letter, built from a body character
			// that isn't next to them.
			"marks-and-accents" => Obj(("summary", string.Concat(Enumerable.Range(0, 3).Select(i =>
				string.Concat(Body[(i * 15)..(i * 15 + 15)].Select(c => c + "̣")) + Body[i * 15 + 20] + "́"))), ("findings", Arr())),
			// Pieces joined by a fullwidth letter, which both forms map to ASCII.
			_ => Obj(("summary", string.Concat(Enumerable.Range(0, 3).Select(i => Body[(i * 15)..(i * 15 + 15)] + (char)(Body[i * 15 + 20] + 0xFEE0)))),
				("findings", Arr())),
		};
		// The keys between the separate fields start "findings" and end "body"; a secret where they'd continue the body would test nothing.
		Assert.True(Body[15] != 'f' && Body[14] != 'y', "pick another SECRET");
		using var tmp = new TempFolder();

		Assert.False(Withheld(tmp, answer, [Secret]));
	}

	[Fact]
	public void AnswerCheck_AShortOverlapWithASecret_IsntALeak()
	{
		using var tmp = new TempFolder();

		Assert.False(Withheld(tmp, Obj(("summary", "Mentions " + Secret[..15]), ("findings", Arr())), [Secret]));
	}

	[Fact]
	public void AnswerCheck_ASecretStoredWithItsName_IsntLeakedByNamingIt()
	{
		using var tmp = new TempFolder();
		var stored = "CLAUDE_CODE_OAUTH_TOKEN=" + Secret + "\n";

		Assert.False(Withheld(tmp, Obj(("summary", "Rotate CLAUDE_CODE_OAUTH_TOKEN; it starts sk-ant-oat01-."), ("findings", Arr())), [stored]));
		Assert.True(Withheld(tmp, Obj(("summary", Secret[20..40]), ("findings", Arr())), [stored]));
	}

	[Fact]
	public void AnswerCheck_AJobTokensJwtHeaderAndClaims_ArentALeakButItsSignatureIs()
	{
		using var tmp = new TempFolder();
		var parts = JobToken.Split('_', 3)[2].Split('.');
		var (header, claims, signature) = (parts[0], parts[1], parts[2]);
		var example = header + "." + "eyJ" + "zdWIiOiJleGFtcGxlIn0" + "." + string.Concat(Enumerable.Repeat("Qw8", 12));

		Assert.False(Withheld(tmp, Obj(("summary", $"A JWT starts {header}.{claims}, e.g. {example}"), ("findings", Arr())), [Secret, JobToken]));
		Assert.True(Withheld(tmp, Obj(("summary", signature[..16]), ("findings", Arr())), [Secret, JobToken]));
	}

	[Fact]
	public void AnswerCheck_ASecretWithoutATokenShape_IsCheckedWhole()
	{
		using var tmp = new TempFolder();

		Assert.True(Withheld(tmp, Obj(("summary", "x plain-secret-value y"), ("findings", Arr())), ["  plain-secret-value-1234 \n"]));
	}

	[Fact]
	public void AnswerCheck_AWithheldAnswer_WritesEmptyFindingsAndNoSecret()
	{
		using var tmp = new TempFolder();

		var run = Check(tmp, Obj(("summary", "Leaks " + Secret), ("findings", Arr())), [Secret]);

		Assert.Equal(0, run.Code);
		Assert.Equal([("findings", ""), ("redacted", "0")], run.Outputs.Select(pair => (pair.Key, pair.Value)).Order());
		Assert.DoesNotContain(Secret, run.Out, StringComparison.Ordinal);
		Assert.Contains("rotate CLAUDE_CODE_OAUTH_TOKEN", run.Out, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("not json")]
	[InlineData("[]")]
	[InlineData("[{\"type\": \"result\", \"subtype\": \"error\"}]")]
	public void AnswerCheck_NoAnswerInTheExecutionFile_FailsTheStep(string raw)
	{
		using var tmp = new TempFolder();

		var run = Check(tmp, raw: raw);

		Assert.Equal((1, ""), (run.Code, run.Outputs["findings"]));
		Assert.StartsWith("::error::Claude answered batch 1, but its answer isn't in the action's execution file", run.Out, StringComparison.Ordinal);
		Assert.DoesNotContain("rotate", run.Out, StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_AMissingExecutionFile_FailsTheStep()
	{
		using var tmp = new TempFolder();

		var run = Check(tmp, path: tmp.File("missing.json"));

		Assert.Equal(1, run.Code);
		Assert.Contains("execution file", run.Out, StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_AnUnsetExecutionFile_FailsTheStep()
	{
		// A later action pin that drops the execution_file output.
		using var tmp = new TempFolder();

		var run = Check(tmp, path: "");

		Assert.Equal((1, ""), (run.Code, run.Outputs["findings"]));
		Assert.Contains("(not set)", run.Out, StringComparison.Ordinal);
	}

	[Fact]
	public void AnswerCheck_ThePostStepsPlaceholder_IsWrittenAsTheAnswerCheckWritesIt()
	{
		// The post step matches the placeholder's text, so the check's json.dumps must still write it that way.
		using var tmp = new TempFolder();

		var run = Check(tmp, Obj(("summary", "s"), ("findings", "none")), [Secret]);

		Assert.StartsWith("{\"malformed\": ", run.Outputs["findings"], StringComparison.Ordinal);
	}
}
