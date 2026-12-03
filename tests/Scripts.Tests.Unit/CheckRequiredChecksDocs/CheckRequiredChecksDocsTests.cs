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
	[InlineData("a\r::warning::b%", "a%0D::warning::b%25")]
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
			"::error::docs/PROCESS.md has 2 \"- **Required checks:** ...\" bullets, counting any in an HTML comment or a code block; keep one\n",
			stdout, StringComparison.Ordinal);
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

	static string Count(int bullets) =>
		$"::error::docs/PROCESS.md has {bullets} \"- **Required checks:** ...\" bullets, counting any in an HTML comment or a code block; keep one\n";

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
	// wrong bullet after the right one (Mal's P4 and River's F2b on #249). Expected: the count finding when the spelling reads as the
	// label, or the non-ASCII finding for a lookalike.
	public static TheoryData<string, string, string> Respellings() => new()
	{
		{ "capital C", "**Required Checks:**", "count" },
		{ "colon outside the bold", "**Required checks**:", "count" },
		{ "underscores", "__Required checks:__", "count" },
		{ "three stars", "***Required checks:***", "count" },
		{ "NBSP", "**Required\u00A0checks:**", "count" },
		{ "ZWSP", "**Requ\u200Bired checks:**", "count" },
		{ "soft hyphen", "**Required check\u00ADs:**", "count" },
		{ "fullwidth colon", "**Required checks\uFF1A**", "count" },
		{ "a tab", "**Required\tchecks:**", "count" },
		{ "wrapped", "**Required\n  checks:**", "count" },
		{ "&nbsp;", "**Required&nbsp;checks:**", "count" },
		{ "&#x52;", "**&#x52;equired checks:**", "count" },
		{ "&#x200B;", "**Requ&#x200B;ired checks:**", "count" },
		{ "an empty tag", "**Re<b></b>quired checks:**", "count" },
		{ "Cyrillic e", "**R\u0435quired checks:**", "U+0435" },
		{ "a combining mark", "**Req\u0303uired checks:**", "U+0303" },
		{ "&#x435;", "**R&#x435;quired checks:**", "U+0435" },
	};

	static string Wrong(string label)
	{
		var wrong = Process([.. RequiredChecksRule.RequiredChecks.Where(name => name != "PR size")]);
		return wrong[wrong.IndexOf("- **Required", StringComparison.Ordinal)..].Replace("**Required checks:**", label, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(Respellings))]
	public void Run_ARespelledLabel_BelowTheRightBulletInAComment_Fails(string spelling, string label, string expected)
	{
		var right = Process(RequiredChecksRule.RequiredChecks);
		var bullet = right[right.IndexOf("- **Required", StringComparison.Ordinal)..];
		Write($"# Process\n\n<!--\n{bullet}-->\n\n{Wrong(label)}");

		var (code, stdout, _) = Run();

		Assert.True(code == 1, spelling);
		if (expected == "count")
		{
			Assert.Contains(Count(2), stdout, StringComparison.Ordinal);
			Assert.Contains("::error::docs/PROCESS.md's Required checks bullet leaves out PR size, which main-rules requires\n", stdout,
				StringComparison.Ordinal);
		}
		else
			Assert.Contains($"{NonAscii}{expected} on line 8,", stdout, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(Respellings))]
	public void Run_ARespelledLabel_AsASecondBullet_Fails(string spelling, string label, string expected)
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\n{Wrong(label)}");

		var (code, stdout, _) = Run();

		Assert.True(code == 1, spelling);
		Assert.Contains(expected == "count" ? Count(2) : $"{NonAscii}{expected} on line 7,", stdout, StringComparison.Ordinal);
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

	// Only a label with a colon counts: "its required checks pass" in a sentence isn't a bullet (docs/PROCESS.md's line 213 today).
	[Fact]
	public void Run_RequiredChecksInASentence_WithNoColon_Passes()
	{
		Write($"{Process(RequiredChecksRule.RequiredChecks)}\nIt merges once its required checks pass and the Required Checks run.\n");

		var (code, stdout, _) = Run();

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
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

	// This repository's own files pass.
	[Fact]
	public void Run_ThisRepository_Passes()
	{
		var (code, stdout, _) = Run("--root", Repo.Root);

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}
}
