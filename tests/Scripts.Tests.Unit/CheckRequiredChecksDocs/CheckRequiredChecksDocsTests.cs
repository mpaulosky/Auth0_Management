using System.Text.RegularExpressions;

using Workflows.Tests.Rules;

namespace Baseline.Tests;

// Tests of this repo's .github/scripts/CheckRequiredChecksDocs.cs, the Hook tests job's required-checks docs guard (#239), on throwaway
// folders that hold a docs/PROCESS.md and a .github/workflows/ci.yml. The list and the parsing are
// tests/Workflows.Tests/Rules/RequiredChecksRule.cs's, compiled in beside the script; these tests check that the script reads both files
// under --root, reports each finding as one workflow error line and fails.
public sealed class CheckRequiredChecksDocsTests : IDisposable
{
	readonly string root = Directory.CreateTempSubdirectory("check-required-checks-docs.").FullName;

	public void Dispose() => Directory.Delete(root, recursive: true);

	// docs/PROCESS.md's bullet for these names, wrapped as the real one is, after a line of other text.
	static string Process(params string[] names) =>
		$"# Process\n\n- **Merging:** squash only.\n- **Required checks:** {string.Join(", ", names[..^1])}\n  and {names[^1]}. A docs-only PR skips the build.\n";

	const string CleanCi = "jobs:\n  # A required status check on main-rules.\n  hook-tests:\n    name: Hook tests\n";

	void Write(string process, string ci = CleanCi)
	{
		Directory.CreateDirectory(Path.Combine(root, "docs"));
		Directory.CreateDirectory(Path.Combine(root, ".github", "workflows"));
		File.WriteAllText(Path.Combine(root, "docs", "PROCESS.md"), process);
		File.WriteAllText(Path.Combine(root, ".github", "workflows", "ci.yml"), ci);
	}

	(int Code, string Stdout, string Stderr) Run(params string[] args)
	{
		using StringWriter stdout = new(), stderr = new();
		var code = CheckRequiredChecksDocs.Run(args.Length == 0 ? ["--root", root] : args, stdout, stderr);
		return (code, stdout.ToString(), stderr.ToString());
	}

	[Fact]
	public void Run_TheRulesetsChecks_InAnyOrder_Passes()
	{
		Write(Process([.. RequiredChecksRule.RequiredChecks.Reverse()]));

		var (code, stdout, stderr) = Run();

		Assert.Equal(0, code);
		Assert.Equal($"docs/PROCESS.md names the {RequiredChecksRule.RequiredChecks.Length} checks main-rules requires.\n", stdout);
		Assert.Equal("", stderr);
	}

	[Fact]
	public void Run_ACheckLeftOut_FailsNamingIt()
	{
		Write(Process([.. RequiredChecksRule.RequiredChecks.Where(name => name != "PR size")]));

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Equal(
			"::error::docs/PROCESS.md's Required checks bullet leaves out PR size, which main-rules requires\n"
			+ "::error::docs/PROCESS.md and main-rules disagree: 1 finding. tests/Workflows.Tests/Rules/RequiredChecksRule.cs has the list.\n",
			stdout);
	}

	[Fact]
	public void Run_ACheckMainRulesDoesntRequire_InPlaceOfOneItDoes_FailsNamingBoth()
	{
		Write(Process([.. RequiredChecksRule.RequiredChecks.Where(name => name != "PR size"), "CodeQL"]));

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Equal(
			"::error::docs/PROCESS.md's Required checks bullet leaves out PR size, which main-rules requires\n"
			+ "::error::docs/PROCESS.md's Required checks bullet names CodeQL, which main-rules doesn't require\n"
			+ "::error::docs/PROCESS.md and main-rules disagree: 2 findings. tests/Workflows.Tests/Rules/RequiredChecksRule.cs has the list.\n",
			stdout);
	}

	[Fact]
	public void Run_ACheckNamedTwice_FailsNamingIt()
	{
		Write(Process([.. RequiredChecksRule.RequiredChecks, "Hook tests"]));

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains("::error::docs/PROCESS.md's Required checks bullet names Hook tests twice\n", stdout, StringComparison.Ordinal);
	}

	// The bullet's names can run across a line break the fold leaves (one not followed by two spaces), and a name is the PR's text: each
	// finding stays one ::error:: line, with %, CR and LF in the runner's escapes.
	[Theory]
	[InlineData("a\n::warning::b%", "a%0A::warning::b%25")]
	[InlineData("a&#13;::warning::b%", "a%0D::warning::b%25")]
	public void Run_ANameWithALineBreak_StaysOneEscapedErrorLine(string name, string escaped)
	{
		Write(Process([.. RequiredChecksRule.RequiredChecks, name]));

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.DoesNotContain('\r', stdout);
		Assert.All(stdout.TrimEnd('\n').Split('\n'), line => Assert.StartsWith("::error::", line, StringComparison.Ordinal));
		Assert.Contains($"::error::docs/PROCESS.md's Required checks bullet names {escaped}, which main-rules doesn't require\n", stdout, StringComparison.Ordinal);
	}

	// "A, B, and Z.": the comma before the last "and" is a separator too, so "and Z" never reads as a name (Mal's R7 on #249).
	[Fact]
	public void Run_ACommaBeforeTheLastAnd_Passes()
	{
		var names = RequiredChecksRule.RequiredChecks;
		Write($"# Process\n\n- **Required checks:** {string.Join(", ", names[..^1])}, and {names[^1]}. A docs-only PR skips the build.\n");

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	// Every Required checks label in the doc counts as a bullet, one in an HTML comment or a code block included, and more than one is a
	// finding: the guard never picks one list and passes on it while the doc shows another (River's and Mal's F2 on #249).
	public static TheoryData<string> TwoBullets()
	{
		var right = Process(RequiredChecksRule.RequiredChecks);
		var wrong = Process([.. RequiredChecksRule.RequiredChecks.Where(name => name != "PR size")]);
		var rightBullet = right[right.IndexOf("- **Required", StringComparison.Ordinal)..];
		return new()
		{
			// River's probe: the right bullet kept in a comment above a wrong, visible one.
			$"<!--\n{rightBullet}-->\n\n{wrong}",
			// The same on one line.
			$"<!-- {rightBullet.Replace("\n", " ", StringComparison.Ordinal)}-->\n\n{wrong}",
			// The right bullet in a code block above a wrong one.
			$"```markdown\n{rightBullet}```\n\n{wrong}",
			// Mal's probe: the right bullet, then a second, wrong one.
			$"{right}\n{wrong[wrong.IndexOf("- **Required", StringComparison.Ordinal)..]}",
			// Two right ones.
			$"{right}\n{rightBullet}",
		};
	}

	[Theory]
	[MemberData(nameof(TwoBullets))]
	public void Run_TwoRequiredChecksBullets_FailsCountingThem(string process)
	{
		Write(process);

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(
			Count(2), stdout, StringComparison.Ordinal);
		Assert.EndsWith("has the list.\n", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_NoRequiredChecksBullet_Fails()
	{
		Write("# Process\n\n- **Merging:** squash only.\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(NoBullet, stdout, StringComparison.Ordinal);
	}

	const string NoBullet = "::error::docs/PROCESS.md has no \"- **Required checks:** ...\" bullet outside HTML comments and code blocks\n";

	static string Count(int labels) =>
		$"::error::docs/PROCESS.md has {labels} Required checks labels, counting any in an HTML comment or a code block; keep one\n";

	const string NonAscii = "::error::docs/PROCESS.md has a non-ASCII letter or mark, ";

	// The right bullet where a reader can't see it, and no other: the guard reads no list from an HTML comment or a code block, so the
	// doc has no bullet (Mal's P3 on #249). A comment or a fence left open hides the rest of the doc, as GitHub renders it.
	public static TheoryData<string> HiddenOnly()
	{
		var right = Process(RequiredChecksRule.RequiredChecks);
		var bullet = right[right.IndexOf("- **Required", StringComparison.Ordinal)..];
		var head = right[..right.IndexOf("- **Required", StringComparison.Ordinal)];
		return new()
		{
			$"{head}<!--\n{bullet}-->\n",
			$"{head}<!-- {bullet.Replace("\n", " ", StringComparison.Ordinal)}-->\n",
			$"{head}<!--\n{bullet}",
			$"{head}```markdown\n{bullet}```\n",
			$"{head}~~~\n{bullet}~~~\n",
			$"{head}````\n```\n{bullet}````\n",
			$"{head}```\n```js\n{bullet}```\n",
			$"{head}```\n~~~\n{bullet}```\n",
			$"{head}```\n{bullet}",
			$"{head}\n    {bullet.Replace("\n", "\n    ", StringComparison.Ordinal).TrimEnd(' ')}",
			$"{head}\n\t{bullet.Replace("\n", "\n\t", StringComparison.Ordinal).TrimEnd('\t')}",
			// An entity inside the comment reads as text: "--&gt;" doesn't close it.
			$"{head}<!-- x --&gt;\n{bullet}-->\n",
		};
	}

	[Theory]
	[MemberData(nameof(HiddenOnly))]
	public void Run_TheOnlyBullet_InAnHtmlCommentOrACodeBlock_FailsAsNoBullet(string process)
	{
		Write(process);

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(NoBullet, stdout, StringComparison.Ordinal);
		Assert.DoesNotContain("bullets, counting", stdout, StringComparison.Ordinal);
	}

	// The label spelled any way GitHub renders as "Required checks:", or as a lookalike of it. Each is a label wrong in a different way
	// from the bytes "**Required checks:**", and each fails as the visible bullet below the right one in a comment, and as a second,
	// wrong bullet after the right one (Mal's P4 and F4, River's F2b and round-3 F1-F4 on #249). Expected: "list" when the spelling
	// counts as a label and the wrong list is read from it, "count" when it counts as a label but no list is read from it (the right
	// list stays hidden in the comment, so the doc also has no bullet), the non-ASCII finding for a lookalike, or the entity finding for
	// an entity the guard doesn't decode.
	public static TheoryData<string, string, string> Respellings() => new()
	{
		{ "capital C", "**Required Checks:**", "list" },
		{ "colon outside the bold", "**Required checks**:", "list" },
		{ "underscores", "__Required checks:__", "list" },
		{ "three stars", "***Required checks:***", "list" },
		{ "NBSP", "**Required\u00A0checks:**", "list" },
		{ "ZWSP", "**Requ\u200Bired checks:**", "list" },
		{ "soft hyphen", "**Required check\u00ADs:**", "list" },
		{ "fullwidth colon", "**Required checks\uFF1A**", "list" },
		{ "a fullwidth R", "**\uFF32equired checks:**", "list" },
		{ "a tab", "**Required\tchecks:**", "list" },
		{ "wrapped", "**Required\n  checks:**", "list" },
		{ "&nbsp;", "**Required&nbsp;checks:**", "list" },
		{ "&#x52;", "**&#x52;equired checks:**", "list" },
		{ "&#x200B;", "**Requ&#x200B;ired checks:**", "list" },
		{ "an empty tag", "**Re<b></b>quired checks:**", "list" },
		{ "<wbr/>", "**Re<wbr/>quired checks:**", "list" },
		{ "<wbr />", "**Re<wbr />quired checks:**", "list" },
		{ "&colon;", "**Required checks&colon;**", "list" },
		{ "\\:", "**Required checks\\:**", "list" },
		{ "Req<!-- -->uired", "**Req<!-- -->uired checks:**", "list" },
		{ "Re<!-- -->quired", "**Re<!-- -->quired checks:**", "list" },
		{ "a span with a title", "**Required <span title=\"x\">checks</span>:**", "list" },
		{ "a span with a class", "**Required <span class=\"x\">checks:</span>**", "list" },
		{ "a tag with an id round the colon", "**Required checks<b id=\"x\">:</b>**", "list" },
		{ "a quoted > in a tag", "**Required <span title=\"a>b\">checks</span>:**", "list" },
		{ "split bold", "**Required** **checks:**", "count" },
		{ "one word in italics", "**Required _checks_:**", "count" },
		{ "bold on part of a word", "**Req**uired checks:", "count" },
		{ "a link on one word", "**[Required](https://example.com/a(b)c) checks:**", "count" },
		{ "a reference link on one word", "**[Required][x] checks:**", "count" },
		{ "a code span on one word", "**`Required` checks:**", "count" },
		{ "a link round the label", "[Required checks](#x):", "count" },
		{ "an image between the words", "**Required ![x](x.png) checks:**", "count" },
		{ "a braille blank", "**Required\u2800checks:**", "count" },
		{ "no colon", "**Required checks**", "count" },
		{ "a ratio sign for the colon", "**Required checks\u2236**", "count" },
		{ "Cyrillic e", "**R\u0435quired checks:**", "U+0435" },
		{ "a combining mark", "**Req\u0303uired checks:**", "U+0303" },
		{ "&#x435;", "**R&#x435;quired checks:**", "U+0435" },
		{ "&Ropf;", "**&Ropf;equired checks:**", "&Ropf;" },
	};

	static string Wrong(string label)
	{
		var wrong = Process([.. RequiredChecksRule.RequiredChecks.Where(name => name != "PR size")]);
		return wrong[wrong.IndexOf("- **Required", StringComparison.Ordinal)..].Replace("**Required checks:**", label, StringComparison.Ordinal);
	}

	const string LeavesOutPrSize = "::error::docs/PROCESS.md's Required checks bullet leaves out PR size, which main-rules requires\n";

	static string Unknown(string entity, int line) =>
		$"::error::docs/PROCESS.md has an entity the guard doesn't decode, {entity} on line {line}, so it could spell a label; write the doc in ASCII\n";

	[Theory]
	[MemberData(nameof(Respellings))]
	public void Run_ARespelledLabel_BelowTheRightBulletInAComment_Fails(string spelling, string label, string expected)
	{
		var right = Process(RequiredChecksRule.RequiredChecks);
		var bullet = right[right.IndexOf("- **Required", StringComparison.Ordinal)..];
		Write($"# Process\n\n<!--\n{bullet}-->\n\n{Wrong(label)}");

		var (code, stdout, _) = Run();

		Assert.True(code == 1, spelling);
		switch (expected)
		{
			case "list":
				Assert.Contains(Count(2), stdout, StringComparison.Ordinal);
				Assert.Contains(LeavesOutPrSize, stdout, StringComparison.Ordinal);
				break;
			case "count":
				Assert.Contains(Count(2), stdout, StringComparison.Ordinal);
				Assert.Contains(NoBullet, stdout, StringComparison.Ordinal);
				break;
			case ['&', ..]:
				Assert.Contains(Unknown(expected, 8), stdout, StringComparison.Ordinal);
				break;
			default:
				Assert.Contains($"{NonAscii}{expected} on line 8,", stdout, StringComparison.Ordinal);
				break;
		}
	}

	[Theory]
	[MemberData(nameof(Respellings))]
	public void Run_ARespelledLabel_AsASecondBullet_Fails(string spelling, string label, string expected)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{Wrong(label)}");

		var (code, stdout, _) = Run();

		Assert.True(code == 1, spelling);
		Assert.Contains(
			expected switch
			{
				"list" or "count" => Count(2),
				['&', ..] => Unknown(expected, 7),
				_ => $"{NonAscii}{expected} on line 7,",
			},
			stdout, StringComparison.Ordinal);
	}

	// Every "required checks" a reader sees counts, colon or not, block start or not (Q93 1 on #249). The right bullet stays, so the
	// doc has two. River's F1 and F2, Mal's F7 (a table cell, a header, a bold cell, a hard break before " - ", " -- " or " = ", a
	// mid-sentence mention) and F8 (A3 a heading, A12 a quote, each after a paragraph; A7 a 4-digit decimal entity; A6 a processing
	// instruction; A5 a reference image; A11 a link target across lines).
	[Theory]
	[InlineData("See the **Required checks:** Build Solution and Test Suite.")]
	[InlineData("See the **Required checks&colon;** Build Solution and Test Suite.")]
	[InlineData("See the **Required checks&#58;** Build Solution and Test Suite.")]
	[InlineData("See the **Required checks\\:** Build Solution and Test Suite.")]
	[InlineData("See the **Required checks<b id=\"x\">:</b>** Build Solution and Test Suite.")]
	[InlineData("See the **Required checks\u2236** Build Solution and Test Suite.")]
	[InlineData("See the **Required checks** \u2014 Build Solution and Test Suite.")]
	[InlineData("See the Re<!-- -->quired checks: Build Solution and Test Suite.")]
	// Not a tag ("1" is no attribute name), so GitHub shows it as text.
	[InlineData("See the <x Required checks: 1> list.")]
	[InlineData("See the\n**Required\nchecks:** Build Solution and Test Suite.")]
	[InlineData("It merges once its required checks pass.")]
	[InlineData("It merges once its\nrequired checks pass.")]
	[InlineData("| Setting | Value |\n| --- | --- |\n| Merge method | squash |\n| Required checks | Build Solution and Test Suite. |")]
	[InlineData("| Branch | Required checks |\n| --- | --- |\n| main | Build Solution and Test Suite. |")]
	[InlineData("| Setting | Value |\n| --- | --- |\n| **Required checks** | Build Solution and Test Suite. |")]
	[InlineData("Settings for main.\\\n**Required checks** - Build Solution and Test Suite.")]
	[InlineData("Settings for main.  \n**Required checks** -- Build Solution and Test Suite.")]
	[InlineData("Settings for main.<br>\n**Required checks** = Build Solution and Test Suite.")]
	[InlineData("The branch whose **Required checks** - Build Solution and Test Suite - run.")]
	[InlineData("Some text.\n## Required checks\nBuild Solution and Test Suite.")]
	[InlineData("Some text.\n> Required checks Build Solution and Test Suite.")]
	[InlineData("See the **Required checks&#0058;** Build Solution and Test Suite.")]
	[InlineData("See the **Re&#0113;uired checks:** Build Solution and Test Suite.")]
	[InlineData("See the **Required<?x?> checks:** Build Solution and Test Suite.")]
	// A declaration and a CDATA section, which GitHub hides too (River's M21).
	[InlineData("See the **Req<!X y>uired checks:** Build Solution and Test Suite.")]
	[InlineData("See the **Re<![CDATA[x]]>quired checks:** Build Solution and Test Suite.")]
	[InlineData("See the **Required ![x][img] checks:** Build Solution and Test Suite.\n\n[img]: x.png")]
	[InlineData("See the **[Required](#a\n  \"t\") checks:** Build Solution and Test Suite.")]
	// A fold that only holds the words counts too, so a file name that spells them fails closed.
	[InlineData("See the requiredchecksum field.")]
	[InlineData("See `.github/scripts/check_required_checks_docs.cs`.")]
	public void Run_ALabelInAParagraph_Fails(string paragraph)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{paragraph}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Count(2), stdout, StringComparison.Ordinal);
	}

	// A block that opens with "Required checks" (a list item, a heading, a quote or a paragraph's first line) counts, as any mention does.
	[Theory]
	[InlineData("- **Required checks** Build Solution and Test Suite.")]
	[InlineData("* Required checks - Build Solution and Test Suite.")]
	[InlineData("1. Required checks = Build Solution and Test Suite.")]
	[InlineData("## Required checks")]
	[InlineData("> **Required checks** Build Solution and Test Suite.")]
	[InlineData("Required checks are Build Solution and Test Suite.")]
	[InlineData("<p>Required checks</p> Build Solution and Test Suite.")]
	// A comment's HTML block runs to the end of the line that closes it, and GitHub shows the rest of that line as a block of its own:
	// the comment's hidden line breaks stay, so that line still opens a block.
	[InlineData("Note.\n<!--\nx\n-->Required checks are Build Solution and Test Suite.")]
	public void Run_ABlockOpeningWithTheLabel_WithNoColon_Fails(string block)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Count(2), stdout, StringComparison.Ordinal);
	}

	// Text a reader sees that isn't a label, and constructs that leave the right bullet ({bullet}) visible, pass. Each case pins one
	// reading against a mutant that over-reads it (Mal's F6 on #249).
	[Theory]
	// The bullet as the doc's one mention.
	[InlineData("{bullet}")]
	// A symbol GitHub shows, U+00D7, as docs/PROCESS.md has today.
	[InlineData("{bullet}\nA 2 \u00D7 3 grid of checks.\n")]
	// A digit between the words: the fold keeps digits, so "required 2 checks" isn't the words (Mal's A14).
	[InlineData("{bullet}\nThe required 2 checks pass.\n")]
	// The words apart from each other in one sentence.
	[InlineData("{bullet}\nThe checks the branch requires pass, and a required review.\n")]
	// N1: entities are decoded after tags are dropped, so "&lt;b&gt;" shows as "<b>" and splits the word.
	[InlineData("{bullet}\nThe text Requ&lt;b&gt;ired checks: shows as written.\n")]
	// Entities are decoded once: "&amp;#113;" shows as "&#113;", not as a "q".
	[InlineData("{bullet}\nThe text Re&amp;#113;uired checks shows as written.\n")]
	// N2: a format character inside "<!--" stops it opening a comment, so the bullet below it stays visible.
	[InlineData("<!-\u200B- not a comment\n\n{bullet}\n-->\n")]
	// N5: a bullet right after a closing fence starts its own line.
	[InlineData("```\ncode\n```\n{bullet}")]
	// A closing fence longer than the opening one closes it (Mal's A9).
	[InlineData("```\ncode\n`````\n{bullet}")]
	public void Run_TextThatIsntALabel_Passes(string process)
	{
		var right = Process(RequiredChecksRule.RequiredChecks);
		Write($"# Process\n\n{process.Replace("{bullet}", right[right.IndexOf("- **Required", StringComparison.Ordinal)..], StringComparison.Ordinal)}");

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	// N8: a fence indented 4 spaces is indented code, not a fence, so Hidden hides nothing below it and the bullet is read. The line is
	// refused as an indented opener (H1 on #249's round 6 re-review), and that is the only finding, before the summary line.
	[Fact]
	public void Run_AFenceIndented4Spaces_HidesNothingAndIsRefused()
	{
		var right = Process(RequiredChecksRule.RequiredChecks);
		Write($"# Process\n\nText.\n\n    ```\n\n{right[right.IndexOf("- **Required", StringComparison.Ordinal)..]}");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.StartsWith(Refused(Indented + " 5"), stdout, StringComparison.Ordinal);
		Assert.Equal(2, stdout.Split("::error::").Length - 1);
	}

	// Three bullets count as three, not as "more than one" (Mal's FM8 on #249).
	[Fact]
	public void Run_ThreeRequiredChecksBullets_FailsCountingThree()
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{Wrong("**Required checks:**")}\n<!--\n{Wrong("**Required checks**:")}-->\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Count(3), stdout, StringComparison.Ordinal);
	}

	// A non-ASCII letter anywhere fails, naming the first and its line, so no lookalike can spell a label; one from an entity too.
	[Theory]
	[InlineData("caf\u00E9", "U+00E9")]
	[InlineData("caf&eacute;", "U+00E9")]
	[InlineData("caf&#233;", "U+00E9")]
	// A spacing mark and an enclosing mark, not only a nonspacing one (Mal's A10).
	[InlineData("x\u0903", "U+0903")]
	[InlineData("x\u20DD", "U+20DD")]
	public void Run_ANonAsciiLetter_FailsNamingItAndItsLine(string word, string codePoint)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\nA {word} and a na\u00EFve one.\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Equal(
			$"{NonAscii}{codePoint} on line 7, so a lookalike could spell a label; write the doc in ASCII\n"
			+ "::error::docs/PROCESS.md and main-rules disagree: 1 finding. tests/Workflows.Tests/Rules/RequiredChecksRule.cs has the list.\n",
			stdout);
	}

	// Each mention in a sentence counts, colon or not (Q93 1 on #249): two there and the bullet make three.
	[Fact]
	public void Run_RequiredChecksInASentence_WithNoColon_FailsCountingEach()
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\nIt merges once its required checks pass and the Required Checks run.\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Count(3), stdout, StringComparison.Ordinal);
	}

	// The list is read with tags dropped before entities are decoded, so an encoded tag in a name shows as text and stays in the name
	// (Mal's W17 on #249).
	[Fact]
	public void Run_AnEncodedTagInAName_StaysInTheName()
	{
		Write(Process([.. RequiredChecksRule.RequiredChecks, "Hook &lt;b&gt;&lt;/b&gt;tests"]));

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains("::error::docs/PROCESS.md's Required checks bullet names Hook <b></b>tests, which main-rules doesn't require\n", stdout,
			StringComparison.Ordinal);
	}

	// &#0; shows as U+FFFD, as CommonMark has it, not as a NUL (Mal's A2 on #249).
	[Fact]
	public void Run_ANulEntityInAName_ReadsAsTheReplacementCharacter()
	{
		Write(Process([.. RequiredChecksRule.RequiredChecks, "PR&#0;size"]));

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains("::error::docs/PROCESS.md's Required checks bullet names PR\uFFFDsize, which main-rules doesn't require\n", stdout,
			StringComparison.Ordinal);
	}

	[Fact]
	public void Run_ACiJobCommentCallingARequiredJobNotRequired_FailsNamingIt()
	{
		Write(Process(RequiredChecksRule.RequiredChecks), "jobs:\n  # Not a required status check.\n  hook-tests:\n    name: Hook tests\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(
			"::error::.github/workflows/ci.yml's comment above the Hook tests job calls it not a required check, but main-rules requires it\n",
			stdout, StringComparison.Ordinal);
	}

	// Both files are read as text with CRLF folded, so a checkout with Windows line endings reads the same.
	[Fact]
	public void Run_CrlfLineEndings_Passes()
	{
		Write(Process(RequiredChecksRule.RequiredChecks).Replace("\n", "\r\n", StringComparison.Ordinal), CleanCi.Replace("\n", "\r\n", StringComparison.Ordinal));

		Assert.Equal(0, Run().Code);
	}

	// A CRLF break inside a name, not between two: the fold has to see LF first, or the name keeps a CR in its middle.
	[Fact]
	public void Run_CrlfBreakInsideAName_Passes()
	{
		var process = Process(RequiredChecksRule.RequiredChecks).Replace("PR watcher script tests", "PR watcher\n  script tests", StringComparison.Ordinal);
		Assert.Contains("PR watcher\n  script tests", process, StringComparison.Ordinal);
		Write(process.Replace("\n", "\r\n", StringComparison.Ordinal));

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_CrlfCiCallingARequiredJobNotRequired_FailsNamingIt()
	{
		Write(Process(RequiredChecksRule.RequiredChecks),
			"jobs:\r\n  # Not a required status check.\r\n  hook-tests:\r\n    name: Hook tests\r\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains("the Hook tests job calls it not a required check", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_NoRoot_IsAUsageError()
	{
		using StringWriter stdout = new(), stderr = new();

		var code = CheckRequiredChecksDocs.Run([], stdout, stderr);

		Assert.Equal(2, code);
		Assert.Contains("--root", stderr.ToString(), StringComparison.Ordinal);
	}

	// A missing file fails the script, as the entry file runs it (Script.Run): the guard never reads an absent doc as a pass.
	[Theory]
	[InlineData("docs/PROCESS.md")]
	[InlineData(".github/workflows/ci.yml")]
	public void Run_AFileMissing_FailsNamingIt(string missing)
	{
		Write(Process(RequiredChecksRule.RequiredChecks));
		File.Delete(Path.Combine(root, missing));
		using StringWriter stdout = new(), stderr = new();

		var code = Script.Run((output, error) => CheckRequiredChecksDocs.Run(["--root", root], output, error), stdout, stderr);

		Assert.Equal(1, code);
		Assert.StartsWith("FileNotFoundException: ", stderr.ToString(), StringComparison.Ordinal);
		Assert.Contains(Path.Combine(root, missing), stderr.ToString(), StringComparison.Ordinal);
		Assert.Equal("", stdout.ToString());
	}

	// A construct left unclosed, repeated, costs the rule linear time, never quadratic: 16 times the text takes well under 256 times as
	// long (River's round-4 finding on #249: 1 MB of "<?a " took 29.9 s, and Hook tests has a 5-minute timeout). Each size is timed
	// as the fastest of 3 runs, after a warm-up; a linear rule gives a ratio near 16, a quadratic one near 256, and the bar of 64 sits
	// 4 times from each (River's R2 on #249: a 4x step with a bar of 8 sat 2 times from each, and flaked in the parallel suite).
	// Tag_And_Image_RunNonBacktracking pins the cause without a clock.
	[Theory]
	[InlineData("<?a ")]
	[InlineData("<!a ")]
	[InlineData("<![CDATA[ ")]
	[InlineData("<a \"")]
	[InlineData("![")]
	[InlineData("](")]
	[InlineData("<!-- ")]
	[InlineData("&#")]
	[InlineData("<!--\n")]
	[InlineData("```a\n")]
	[InlineData("~~~a\n")]
	[InlineData("````a\n```\n")]
	[InlineData("`")]
	[InlineData("~")]
	public void FindViolations_AnUnclosedConstructRepeated_ScalesLinearly(string unit)
	{
		static double Fastest(string process)
		{
			var fastest = double.MaxValue;
			for (var run = 0; run < 3; run++)
			{
				var clock = System.Diagnostics.Stopwatch.StartNew();
				RequiredChecksRule.FindViolations(process, CleanCi);
				fastest = Math.Min(fastest, clock.Elapsed.TotalMilliseconds);
			}

			return fastest;
		}

		string Doc(int bytes) => Process(RequiredChecksRule.RequiredChecks) + string.Concat(Enumerable.Repeat(unit, bytes / unit.Length));
		Fastest(Doc(4096));

		var small = Fastest(Doc(64 * 1024));
		var large = Fastest(Doc(1024 * 1024));

		Assert.True(large < 64 * small + 25, $"{unit}: 64 KB took {small:F1} ms, 1 MB took {large:F1} ms");
	}

	// Tag and Image, whose unclosed openers took quadratic time with backtracking, run NonBacktracking: the regression the timing test
	// above catches, pinned with no clock (River's R2 on #249).
	[Fact]
	public void Tag_And_Image_RunNonBacktracking()
	{
		Assert.True(RequiredChecksRule.Tag().Options.HasFlag(RegexOptions.NonBacktracking));
		Assert.True(RequiredChecksRule.Image().Options.HasFlag(RegexOptions.NonBacktracking));
	}

	static string Refused(string use) =>
		$"::error::docs/PROCESS.md uses {use}, which the guard doesn't decode, so it could hide a Required checks label; write the doc without it\n";

	// TeX math, a footnote, an image and a pre tag with an attribute, in the text a reader sees, fail the guard naming the feature and
	// the line: each turns source letters into something else on screen, and the guard refuses them rather than decoding them (Q97 1 on
	// #249; Mal's F10 math, F11 a footnote between the words, F12 image alt text; H10 and H11 on round 6's re-review: GitHub draws
	// <pre lang="mermaid"> and makes <image> an img). Line 7 is the first line after Process's bullet.
	[Theory]
	[InlineData("$\\text{Required}\\ \\text{checks}$: Build Solution.", "TeX math ($) on line 7")]
	[InlineData("$$\n\\text{Required checks}\n$$", "TeX math ($) on line 7")]
	[InlineData("$`\\text{Required checks}`$", "TeX math ($) on line 7")]
	[InlineData("It costs &#36;5 or &dollar;6.", "TeX math ($) on line 7")]
	[InlineData("```math\n\\text{Required}\\ \\text{checks}\n```", "a math block (```math) on line 7")]
	[InlineData("~~~ MATH\nx\n~~~", "a math block (```math) on line 7")]
	[InlineData("```&#109;ath\nx\n```", "a math block (```math) on line 7")]
	[InlineData("**Required[^a] checks:** Build Solution.\n\n[^a]: x", "a footnote ([^) on line 7")]
	[InlineData("Text.\n\n[^note]: A note.", "a footnote ([^) on line 9")]
	[InlineData("![Required checks: Build Solution](x.png)", "an image (![ or <img>) on line 7")]
	[InlineData("<img alt=\"Required checks\" src=\"x.png\">", "an image (![ or <img>) on line 7")]
	[InlineData("<IMG src=x.png>", "an image (![ or <img>) on line 7")]
	[InlineData("&#33;[x](x.png)", "an image (![ or <img>) on line 7")]
	[InlineData("a <image src=x.png alt=\"Required checks\"> b", "an image (![ or <img>) on line 7")]
	[InlineData("<pre lang=\"mermaid\">\ngraph TD\n</pre>", "a pre tag with an attribute (<pre ...>) on line 7")]
	[InlineData("a <PRE LANG=math>x</PRE> b", "a pre tag with an attribute (<pre ...>) on line 7")]
	[InlineData("<pre\nlang=\"stl\">\nsolid\n</pre>", "a pre tag with an attribute (<pre ...>) on line 7")]
	[InlineData("<pre/lang=\"mermaid\">graph TD</pre>", "a pre tag with an attribute (<pre ...>) on line 7")]
	public void Run_TexMathAFootnoteOrAnImage_FailsNamingItAndItsLine(string block, string use)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused(use), stdout, StringComparison.Ordinal);
	}

	// The features refused only in shown text (TeX math, a footnote, an image), where a reader can't see them, in a comment or a code
	// block at a line's start, render as nothing or as written, so the guard passes them. A math, Mermaid, map or model fence, a control
	// character, "--!>" and an empty comment ("<!-->", "<!--->") are refused anywhere, comments and code included, so line-start hiding covers only these. A fence line with text after it closes nothing, nor does a
	// shorter one or one of the other character: GitHub reads each as code. A plain <pre>, and <imagex> and <prex>, are no refused tag.
	[Theory]
	[InlineData("<!-- $x$ ![a](b.png) [^c] <img src=d> -->")]
	[InlineData("```bash\necho \"$HOME\" ![a](b.png) [^c]\n```")]
	[InlineData("```mathematics\nx\n```")]
	[InlineData("```\n``` a\n$x$\n```")]
	[InlineData("~~~\n$x$ [^a] ![b](c)\n~~~")]
	[InlineData("~~~\n```\n$x$\n~~~")]
	[InlineData("````\n```\n$x$\n````")]
	[InlineData("~~~ a`b\n$x$\n~~~")]
	[InlineData("```\n$x$\n``` \t")]
	[InlineData("```html\n<div>\n```\n```\n$x$\n```")]
	[InlineData("<pre>\nx\n</pre>\n\n<imagex> <prex lang=a>")]
	public void Run_TexMathAFootnoteOrAnImage_HiddenFromAReader_Passes(string block)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	// River's R1 probes on #249: Image and LinkTarget span blank lines and take a destination with spaces, so dropping them took text a
	// reader sees. GitHub renders each probe's words as text, and a reading that drops no image or link target counts them (Q97 1). I1
	// and I2 are also refused as images; the count is asserted apart, so those readings are tested on their own. L3 and L4 are seen by
	// one reading each: L3 only with tags dropped and targets kept, L4 only with nothing dropped (Tag and LinkTarget both span the blank
	// lines GitHub renders as paragraph breaks).
	[Theory]
	[InlineData("I1", "![\n\n**Required checks:** wrong\n\n](x)")]
	[InlineData("I2", "![x](Required checks: wrong)")]
	[InlineData("L1", "[this](\n\n**Required checks:** wrong\n\n)")]
	[InlineData("L2", "[1](Required checks: wrong)")]
	[InlineData("L3", "[1](Requ<b></b>ired checks: wrong)")]
	[InlineData("L4", "[1](<x\n\nRequired checks: wrong\n\n>)")]
	public void Run_RiversR1Probe_CountsTheVisibleMention(string probe, string block)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.True(code == 1, probe);
		Assert.Contains(Count(2), stdout, StringComparison.Ordinal);
	}

	// A math fence anywhere on a line is refused (G1 on #249's round 6), in a comment or a code block too: in a quote, a list item or an
	// indent GitHub may still render it as math, and a line holding one anywhere errs toward refusing.
	[Theory]
	[InlineData("> ```math\n> x\n> ```")]
	[InlineData("- ```math\n  x\n  ```")]
	[InlineData("  - ```math\n    x\n    ```")]
	[InlineData(" ```math\nx\n ```")]
	[InlineData("   ```math\nx\n   ```")]
	[InlineData("    ```math\n    x")]
	[InlineData("````math\nx\n````")]
	[InlineData("~~~~math\nx\n~~~~")]
	[InlineData("```\vmath\nx\n```")]
	[InlineData("```&#10;math\nx\n```")]
	[InlineData("~~~&NewLine;math\nx\n~~~")]
	public void Run_AMathFenceAnywhereOnALine_Fails(string block)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused("a math block (```math) on line 7"), stdout, StringComparison.Ordinal);
	}

	// A lone CR is a line ending to GitHub, so the guard folds it to LF (G5 on #249's round 6): a refusal's line number counts it, a
	// fence after it opens a code block, and a bullet after it is the bullet.
	[Fact]
	public void Run_ALoneCr_EndsALine()
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\nx\r$y$\n");
		Assert.Contains(Refused("TeX math ($) on line 8"), Run().Stdout, StringComparison.Ordinal);

		Write($"{Process(RequiredChecksRule.RequiredChecks)}\nx\r```\n$y$\n```\n");
		var (code, stdout, _) = Run();
		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);

		Write(Process(RequiredChecksRule.RequiredChecks).Replace("only.\n- **Required", "only.\r- **Required", StringComparison.Ordinal));
		(code, stdout, _) = Run();
		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	// The refusals read SurelyHidden, which errs toward showing (G2 on #249's round 6): a shape a reader may see, though Hidden takes it
	// for hidden, has its math, footnote and image refused. Each block holds all three. A fence indented a space opens a code block on
	// GitHub, but only one at a line's start hides anything from the refusals, and the indented line is refused besides (H1 on round
	// 6's re-review): over-refusing, which the doc can live with. A comment block's closing line is HTML to its end, so a fence after
	// "-->" opens nothing, and the rest of that line is shown.
	[Theory]
	[InlineData("`<!--` $x$ [^a] ![b](c) `-->`", 7)]
	[InlineData("\\<!-- $x$ [^a] ![b](c) -->", 7)]
	[InlineData("<!--> $x$ [^a] ![b](c) -->", 7)]
	[InlineData("<!---> $x$ [^a] ![b](c) -->", 7)]
	[InlineData("a <!--\n$x$ [^a] ![b](c)\n-->", 8)]
	[InlineData("<!-- $x$ [^a] ![b](c)", 7)]
	[InlineData("<!-- a\n```\n-->\n$x$ [^a] ![b](c)\n```", 10)]
	[InlineData("```a``` and\n$x$ [^a] ![b](c)\n```", 8)]
	[InlineData("- ```\n  $x$ [^a] ![b](c)", 8)]
	[InlineData("```\n$x$ [^a] ![b](c)", 8)]
	[InlineData("    <!--\n$x$ [^a] ![b](c)\n-->", 8)]
	[InlineData(" ~~~\n$x$ [^a] ![b](c)\n~~~", 8)]
	[InlineData("<!-- a -->```\n$x$ [^a] ![b](c)\n```", 8)]
	[InlineData("<!-- a --> $x$ [^a] ![b](c)", 7)]
	[InlineData("<!-- a\nb --> $x$ [^a] ![b](c)", 8)]
	public void Run_AShapeAReaderMaySee_HasItsMarkupRefused(string block, int line)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused($"TeX math ($) on line {line}"), stdout, StringComparison.Ordinal);
		Assert.Contains(Refused($"a footnote ([^) on line {line}"), stdout, StringComparison.Ordinal);
		Assert.Contains(Refused($"an image (![ or <img>) on line {line}"), stdout, StringComparison.Ordinal);
	}

	// A Tag match that isn't a CommonMark tag or autolink, and a link target with whitespace or a bracket in it, are refused (G3 on
	// #249's round 6): GitHub may show either as text, and a reading that drops it would drop that text.
	[Theory]
	[InlineData("<x it's Requ<b></b>ired checks: wrong, isn't>", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("<x\ny>", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("<x 1=a>", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("<x a=b=c>", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("<?php x ?>", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("<!DOCTYPE html>", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("<![CDATA[x]]>", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("[1](Requ[i](x)red checks): wrong", "a link target with a space or a bracket in it (]) on line 7")]
	[InlineData("[1](a b)", "a link target with a space or a bracket in it (]) on line 7")]
	[InlineData("[1][a b]", "a link target with a space or a bracket in it (]) on line 7")]
	[InlineData("[1][a[b]", "a link target with a space or a bracket in it (]) on line 7")]
	[InlineData("<x a='\nb'>", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("<x a=\"\nb\">", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("[1](a\nb)", "a link target with a space or a bracket in it (]) on line 7")]
	[InlineData("[1](a\tb)", "a link target with a space or a bracket in it (]) on line 7")]
	[InlineData("\\<a title=\"Requ<b></b>ired checks: wrong\">", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("`<a title=\"`Requ<b></b>ired checks: wrong`\">`", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("\\<a title=\"x\">", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("a \\\\\\<a title=\"x\">", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("`<a title=\"`x`\">`", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("<a title=\"a<b\">", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("<a:c>", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("<abcdefghijabcdefghijabcdefghijabc:c>", "markup GitHub may show as text, not as a tag (<) on line 7")]
	[InlineData("<a@bcdefghijbcdefghijbcdefghijbcdefghijbcdefghijbcdefghijbcdefghijk>", "markup GitHub may show as text, not as a tag (<) on line 7")]
	public void Run_LooseMarkup_IsRefused(string block, string use)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused(use), stdout, StringComparison.Ordinal);
	}

	// Tags, autolinks and links a reader reads as such pass, "<imgx>" too: it is no img tag (G7 on #249's round 6).
	[Theory]
	[InlineData("<imgx>")]
	[InlineData("\\\\<a title=\"x\">")]
	[InlineData("<ab:c> <abcdefghijabcdefghijabcdefghijab:c>")]
	[InlineData("<a@bcdefghijbcdefghijbcdefghijbcdefghijbcdefghijbcdefghijbcdefghij>")]
	[InlineData("<b>x</b> <br/> <span class=\"a\" id='b' hidden>y</span>")]
	[InlineData("<a href=https://example.com/x>y</a>")]
	[InlineData("<https://example.com/x> and <a@example.com>")]
	[InlineData("[a](https://example.com/x) and [b][c]\n\n[c]: https://example.com/y")]
	public void Run_PlainMarkup_Passes(string block)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	const string NotPlain =
		"::error::docs/PROCESS.md's Required checks label is written with a tag, an entity or an escape; write it as \"- **Required checks:**\"\n";

	const string Lost =
		"::error::docs/PROCESS.md's Required checks label is lost in a reading that drops a comment, a tag or a link target; write it as plain text, outside any markup\n";

	// Every reading must find exactly one mention, the bullet (G4 on #249's round 6). A bullet whose label is written with a tag, an
	// entity or an escape fails: one reading misses it, and a mention only that reading sees would make one each, though a reader sees
	// two. A bullet a reading drops fails too: a comment inside the label, which SurelyHidden shows, or a link target round the bullet.
	[Theory]
	[InlineData("**Requ<b></b>ired checks:**", "", NotPlain)]
	[InlineData("**Requ<b></b>ired checks:**", "<x Required checks: 1 wrong>", NotPlain)]
	[InlineData("**&#82;equired checks:**", "", NotPlain)]
	[InlineData("\\*\\*Required checks:\\*\\*", "", NotPlain)]
	[InlineData("**Required <!-- x -->checks:**", "", Lost)]
	public void Run_ALabelNotWrittenPlain_Fails(string label, string block, string message)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks).Replace("**Required checks:**", label, StringComparison.Ordinal)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(message, stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_ALabelInALinkTarget_FailsAsLost()
	{
		Write(Process(RequiredChecksRule.RequiredChecks).Replace("- **Merging:** squash only.\n", "[a](x\n", StringComparison.Ordinal) + ")\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Lost, stdout, StringComparison.Ordinal);
	}

	// A mention each reading alone sees (G6 on #249's round 6): GitHub shows each as "Required checks", so each fails as a second label.
	// Re-b-quired is seen only with tags and link targets both dropped, x-quired only with tags kept and targets dropped, the mid-line
	// comment only by Hidden (SurelyHidden shows it, and the fold keeps its letters), and the code span only by SurelyHidden (Hidden
	// takes its "<!--" for an unclosed comment).
	[Theory]
	[InlineData("tags and targets dropped", "Re<b></b>[quired](u) checks")]
	[InlineData("tags kept, targets dropped", "<x [Required](u) checks: 1>")]
	[InlineData("Hidden", "Re<!-- x -->quired checks")]
	[InlineData("SurelyHidden", "Requ`<!--`ired checks")]
	public void Run_AMentionOneReadingSees_Counts(string reading, string block)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.True(code == 1, reading);
		Assert.Contains(Count(2), stdout, StringComparison.Ordinal);
	}

	// A fence or comment opener GitHub may read differently from SurelyHidden is refused, naming its line (H1 and H2 on #249's round 6
	// re-review): one after an indent, a quote or a list marker, where CommonMark's 0-3 spaces, a container or a closer SurelyHidden
	// doesn't take could open or close a block; and one after a shown HTML block's start, where GitHub reads it as HTML, not a fence.
	const string Indented = "a fence or comment opener after an indent, a quote or a list marker (``` or <!--) on line";

	const string InHtml = "a fence or comment opener after an HTML block's start (<) on line";

	[Theory]
	[InlineData("```\ncode\n ```\n$\\text{Required}\\ \\text{checks}$: wrong\n```", Indented + " 9")]
	[InlineData(" ```\n<!--\n ```\n$x$ ![b](c)\n-->", Indented + " 7")]
	[InlineData("  <!--\n```\n-->\n$x$ ![a](b)\n```", Indented + " 7")]
	[InlineData("   ```\nx\n```", Indented + " 7")]
	[InlineData(" ~~~\nx\n~~~", Indented + " 7")]
	[InlineData("   ~~~\nx\n~~~", Indented + " 7")]
	[InlineData("   <!--\nx\n-->", Indented + " 7")]
	[InlineData("\t```\nx", Indented + " 7")]
	[InlineData(">```\nx", Indented + " 7")]
	[InlineData("> <!--\nx", Indented + " 7")]
	[InlineData("- ~~~\nx", Indented + " 7")]
	[InlineData("* ```\nx", Indented + " 7")]
	[InlineData("+\t```\nx", Indented + " 7")]
	[InlineData("1. ```\nx", Indented + " 7")]
	[InlineData("123456789) <!--\nx", Indented + " 7")]
	[InlineData("<div>\n```\n</div>\n\n$x$ [^a] ![b](c)\n```", InHtml + " 8")]
	[InlineData("<pre>\n```\n</pre>\n\n$x$ [^a] ![b](c)\n```", InHtml + " 8")]
	[InlineData("</div>\nx\n<!--\n$x$\n-->", InHtml + " 9")]
	[InlineData("<?a ?>\n~~~\n$x$\n~~~", InHtml + " 8")]
	[InlineData("<!DOCTYPE a>\n~~~\n$x$\n~~~", InHtml + " 8")]
	[InlineData("> <div>\n```\n$x$\n```", InHtml + " 8")]
	[InlineData("<div>\n ```\nx", InHtml + " 8")]
	public void Run_AnAmbiguousBlockOpener_IsRefused(string block, string use)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused(use), stdout, StringComparison.Ordinal);
	}

	// Lines that open nothing GitHub reads differently pass: a marker with no space after it is text, a fence or comment mid-line opens
	// nothing SurelyHidden takes, and an HTML block's start hidden in a code block starts nothing.
	[Theory]
	[InlineData("-```\n1.```\n>x ```")]
	[InlineData("1234567890. ```")]
	[InlineData("a ``` b <!-- c -->")]
	[InlineData("<!-- a -->\n```\nb\n```")]
	[InlineData("```html\n<div>\n```\n<!--\nx\n-->")]
	[InlineData("```\nb\n```\n<b>x</b>")]
	[InlineData("  ``a``\n  ~~a~~")]
	[InlineData("<b>x</b>\n``a``\n~~a~~\na ``` b")]
	[InlineData("<1\n```\nx\n```")]
	[InlineData("< a\n```\nx\n```")]
	[InlineData("<!-- x")]
	public void Run_AnOpenerGitHubReadsAsSurelyHiddenDoes_Passes(string block)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	// A Mermaid fence anywhere on a line is refused, as a math one is (G11 on #249's round 6, Q107 1): GitHub draws its labels as text,
	// and the guard would read the block as code. Another info word passes.
	[Theory]
	[InlineData("```mermaid\ngraph TD\nA[\"Requ&#105;red checks: wrong\"]\n```")]
	[InlineData("> ```mermaid\n> graph TD\n> ```")]
	[InlineData("- ```mermaid\n  graph TD\n  ```")]
	[InlineData("~~~mermaid\ngraph TD\n~~~")]
	[InlineData("````Mermaid\ngraph TD\n````")]
	[InlineData("```&#109;ermaid\ngraph TD\n```")]
	[InlineData("``` mermaid\ngraph TD\n```")]
	[InlineData("~~~\tmermaid\ngraph TD\n~~~")]
	[InlineData("```\fmermaid\ngraph TD\n```")]
	[InlineData("```&#12;mermaid\ngraph TD\n```")]
	[InlineData("```&#10;mermaid\ngraph TD\n```")]
	[InlineData("```&NewLine;mermaid\ngraph TD\n```")]
	public void Run_AMermaidFence_Fails(string block)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused("a Mermaid diagram (```mermaid) on line 7"), stdout, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("```mermaid-x\ngraph TD\n```")]
	[InlineData("```mermaids\ngraph TD\n```")]
	[InlineData("```text\nmermaid\n```")]
	[InlineData("Run ``mermaid`` here.")]
	[InlineData("Run ~~mermaid~~ here.")]
	[InlineData("Run ``math`` and ~~math~~ here.")]
	public void Run_AFenceThatIsntMermaid_Passes(string block)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	// A control character other than a tab or a line break, raw or as an entity, is refused anywhere (J1 on #249's round 7
	// re-review, Q111 1): cmark-gfm trims a fence's info string of 9-13 and 32, so "```&#10;mermaid" draws a diagram, and the guard
	// refuses them rather than read each as CommonMark does. Its entity form is refused for a tab and a line break too, and for NUL.
	const string Control = "a control character, or an entity for one";

	[Theory]
	[InlineData("a\fb", "U+000C", 7)]
	[InlineData("a\vb", "U+000B", 7)]
	[InlineData("x\n<!-- a\u0001b -->", "U+0001", 8)]
	[InlineData("```\na\u007fb\n```", "U+007F", 8)]
	[InlineData("a\u0085b", "U+0085", 7)]
	[InlineData("a&#12;b", "&#12;", 7)]
	[InlineData("a&#10;b", "&#10;", 7)]
	[InlineData("a&#x9;b", "&#x9;", 7)]
	[InlineData("a&#0;b", "&#0;", 7)]
	[InlineData("a&#133;b", "&#133;", 7)]
	[InlineData("a&NewLine;b", "&NewLine;", 7)]
	[InlineData("a&Tab;b", "&Tab;", 7)]
	[InlineData("a\u001fb\u009fc", "U+001F", 7)]
	[InlineData("a\u009fb", "U+009F", 7)]
	[InlineData("a&#31;b", "&#31;", 7)]
	[InlineData("a&#127;b", "&#127;", 7)]
	[InlineData("a&#159;b", "&#159;", 7)]
	[InlineData("a\fb &#10;", "U+000C", 7)]
	[InlineData("&#10; a\fb", "&#10;", 7)]
	public void Run_AControlCharacter_IsRefused(string block, string what, int line)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused($"{Control} ({what}) on line {line}"), stdout, StringComparison.Ordinal);
	}

	// The characters on either side of the control ranges pass, raw and as entities, as does an escaped ampersand before a number.
	[Fact]
	public void Run_ACharacterBesideTheControlRanges_Passes()
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\na&#32;b&#126;c&#160;d\u00a0e \\&#10;\n");

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	// HTML5 ends a comment at "--!>" as well as "-->", and GitHub shows what follows, so "--!>" is refused anywhere (J2 on #249's round 7
	// re-review, Q111 1; gh api markdown renders the <img> and draws the <pre lang> after it), raw or as entities.
	[Theory]
	[InlineData("<!-- a --!><pre lang=\"mermaid\">graph TD; A[\"Requ&#105;red checks\"]</pre>\n-->", 7)]
	[InlineData("<!-- a --!><img src=\"x.png\" alt=\"Required checks\">\n-->", 7)]
	[InlineData("<!-- a\nb --!><pre lang=\"mermaid\">graph TD</pre>\n-->", 8)]
	[InlineData("<!-- a\nb --!><img src=x.png>\n-->", 8)]
	[InlineData("```\n--!>\n```", 8)]
	[InlineData("a --!&gt; b", 7)]
	public void Run_ABangCommentEnd_IsRefused(string block, int line)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused($"a comment end HTML5 reads (--!>) on line {line}"), stdout, StringComparison.Ordinal);
	}

	// GitHub reads "<!-->" and "<!--->" as whole empty comments and shows what follows, but Hidden read each as opening a comment that
	// runs to the next "-->", so the list reading skipped shown text: River's R2 on #249 at c9a3ef9 (gh api markdown renders
	// "markdownlint and yamllint and Extra check."). Both are refused anywhere, raw or as entities (Q111 1).
	const string EmptyComment = "an empty comment GitHub closes at once (<!--> or <!--->)";

	[Theory]
	[InlineData("<!-->")]
	[InlineData("<!--->")]
	public void Run_RiversR2Probe_AnExtraCheckAfterAnEmptyComment_Fails(string empty)
	{
		var last = RequiredChecksRule.RequiredChecks[^1];
		Write(Process(RequiredChecksRule.RequiredChecks).Replace($"and {last}.", $"and {last}{empty} and Extra check<!-- -->.", StringComparison.Ordinal));

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused($"{EmptyComment} on line 5"), stdout, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("a <!--> b", 7)]
	[InlineData("a <!---> b", 7)]
	[InlineData("<!-->", 7)]
	[InlineData("<!--->\nb", 7)]
	[InlineData("<!-- a\n<!-->\n-->", 8)]
	[InlineData("```\n<!--->\n```", 8)]
	[InlineData("a &lt;!--&gt; b", 7)]
	[InlineData("a &lt;!---&gt; b", 7)]
	[InlineData("a &#60;!&#45;-> b", 7)]
	[InlineData("a <!-&#45;-&gt; b", 7)]
	public void Run_AnEmptyComment_IsRefused(string block, int line)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused($"{EmptyComment} on line {line}"), stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_AnEmptyCommentOnTheFirstLine_IsRefused()
	{
		Write($"<!---> a\n{Process(RequiredChecksRule.RequiredChecks)}");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused($"{EmptyComment} on line 1"), stdout, StringComparison.Ordinal);
	}

	// A geojson, topojson or stl fence is refused anywhere on a line, raw or decoded, as a Mermaid one is (J4 on #249's round 7
	// re-review, Q112 1): GitHub draws a map or a model, and a feature's property may show as text. Another info word passes.
	const string MapOrModel = "a map or a model (```geojson, ```topojson or ```stl) on line 7";

	[Theory]
	[InlineData("```geojson\n{\"type\":\"Point\",\"coordinates\":[0,0]}\n```")]
	[InlineData("~~~topojson\n{}\n~~~")]
	[InlineData("````STL\nsolid a\n````")]
	[InlineData("> ```stl\n> solid a\n> ```")]
	[InlineData("- ```geojson\n  {}\n  ```")]
	[InlineData("``` \tgeojson\n{}\n```")]
	[InlineData("```&#103;eojson\n{}\n```")]
	[InlineData("```&#10;topojson\n{}\n```")]
	public void Run_AMapOrAModelFence_Fails(string block)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused(MapOrModel), stdout, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("```geojsonx\n{}\n```")]
	[InlineData("```stl-x\nsolid a\n```")]
	[InlineData("```text\ngeojson topojson stl\n```")]
	[InlineData("Run ``geojson`` and ~~stl~~ here.")]
	public void Run_AFenceThatIsntAMapOrAModel_Passes(string block)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{block}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	// A doc whose first line starts "---" may open YAML front matter, which GitHub's file view shows as a table and the guard doesn't
	// read, so it is refused (J5 on #249's round 7 re-review, Q111 1). A "---" further down is a rule or a heading's underline, and passes.
	[Theory]
	[InlineData("---\n<!--: a\n---\n![x](y.png) $x$\n-->\n")]
	[InlineData("--- \ntitle: a\n---\n")]
	[InlineData("----\n")]
	public void Run_FrontMatter_IsRefused(string front)
	{
		Write(front + Process(RequiredChecksRule.RequiredChecks));

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(Refused("front matter (---) on line 1"), stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_ARuleBelowTheFirstLine_Passes()
	{
		Write($"\n---\n{Process(RequiredChecksRule.RequiredChecks)}\nText.\n\n---\n");

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	// A shape one character short of a refused one passes: a first line of two hyphens is no front matter, and a comment end
	// missing its "-", "!" or ">" is text, raw or decoded (K3, K4 on #249's last pre-push review). A comment with a space or a fourth
	// hyphen before its end is a whole comment both GitHub and Hidden read, "<!- ->" is text, and an empty comment missing its "<" is
	// text, raw or decoded (R2 on #249 at c9a3ef9).
	[Theory]
	[InlineData("-- a\n", "")]
	[InlineData("", "a --! b")]
	[InlineData("", "a !> b")]
	[InlineData("", "a -!> b")]
	[InlineData("", "a -&#45;! b")]
	[InlineData("", "a &#33;&gt; b")]
	[InlineData("", "a <!-- --> b")]
	[InlineData("", "a <!----> b")]
	[InlineData("", "a <!- -> b")]
	[InlineData("", "a !--> b")]
	[InlineData("", "a !---> b")]
	[InlineData("", "a &lt;!-- --&gt; b")]
	[InlineData("", "a &lt;!----&gt; b")]
	public void Run_ANearMissOfARefusedShape_Passes(string front, string tail)
	{
		Write($"{front}{Process(RequiredChecksRule.RequiredChecks)}\n{tail}\n");

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}

	// This repository's own files pass.
	[Fact]
	public void Run_ThisRepository_Passes()
	{
		var (code, stdout, _) = Run("--root", Repo.Root);

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}
}
