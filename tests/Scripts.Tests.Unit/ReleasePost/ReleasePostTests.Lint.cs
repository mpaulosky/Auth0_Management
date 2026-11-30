using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Baseline.Tests;

// The release blog posts pass markdownlint (issue #48). PR text can break a rule the generator can fix without changing what renders:
// trailing spaces (MD009), hard tabs (MD010), a line-start "#" that isn't a heading (MD018, MD020), and a heading's spacing or closing "#"s
// (MD003, MD019, MD021). TidyLines and NestHeadings fix those; the last test runs the real markdownlint-cli2, under the repo's config, on a
// post made from PR text that breaks each of them.
public sealed partial class ReleasePostTests
{
	[Theory]
	// MD009: one space, or a tab, is dropped; two or more spaces are a hard break, kept as exactly two.
	[InlineData("a \nb", "a\nb")]
	[InlineData("a\t\nb", "a\nb")]
	[InlineData("a   \nb", "a  \nb")]
	[InlineData("a  \nb", "a  \nb")]
	[InlineData("a\n   \nb", "a\n\nb")]
	[InlineData("> a \n>  \n> b", "> a\n>\n> b")]
	// A ">" or list marker that continues a paragraph is text, not a container, so the spaces after it are a hard break and stay.
	[InlineData("e\n    >      \n2) f", "e\n    >  \n2) f")]
	[InlineData("d f\n  1.  \nx", "d f\n  1.  \nx")]
	[InlineData("  e e\n    > 1. -  \n  2) f", "  e e\n    > 1. -  \n  2) f")]
	// An empty list item that opens no paragraph is a blank line's worth of text, so its spaces go.
	[InlineData("- a\n-  \n- b", "- a\n-\n- b")]
	public void TidyLines_TrailingWhitespace_KeepsOnlyAHardBreak(string text, string expected) =>
			Assert.Equal(expected, ReleasePost.TidyLines(text));

	[Theory]
	// MD010: a tab in a line's indentation or after its container markers is spaces to the next 4-column stop, as CommonMark reads it;
	// any other tab is an entity, which renders as the tab it was.
	[InlineData("-\tlist", "-   list")]
	[InlineData("\t- nested", "    - nested")]
	[InlineData(">\tquote", ">   quote")]
	[InlineData("a\tb", "a&#9;b")]
	[InlineData("- a\tb", "- a&#9;b")]
	public void TidyLines_HardTabs_BecomeSpacesOrAnEntity(string text, string expected) =>
			Assert.Equal(expected, ReleasePost.TidyLines(text));

	[Theory]
	// MD018, MD020: a "#" run that starts a line's text but isn't followed by a space is text, so a backslash keeps it text for markdownlint
	// too. It renders the same.
	[InlineData("#20 is the issue", "\\#20 is the issue")]
	[InlineData("##hashtag", "\\##hashtag")]
	[InlineData("#no closed#", "\\#no closed#")]
	[InlineData("- #20 is the issue", "- \\#20 is the issue")]
	[InlineData("> #20", "> \\#20")]
	[InlineData("  #20", "  \\#20")]
	[InlineData("text\n#20", "text\n\\#20")]
	// Headings, an empty heading, text that's already escaped and a "#" later in the line are left alone.
	[InlineData("## Heading", "## Heading")]
	[InlineData("#", "#")]
	[InlineData("\\#20", "\\#20")]
	[InlineData("See #20", "See #20")]
	public void TidyLines_LineStartHash_IsEscapedUnlessAHeading(string text, string expected) =>
			Assert.Equal(expected, ReleasePost.TidyLines(text));

	[Theory]
	// A code span's text is left alone: a backslash in it is literal and its spaces are its text, so neither the "#" escape nor the
	// whitespace rules can touch it. A span that crosses a line break is joined onto one line, which renders the same (CommonMark reads
	// the line ending as a space, and the next line's container markers and indentation as not the span's), so no line starts or ends
	// inside one.
	[InlineData("Use `foo\n#bar` here.", "Use `foo #bar` here.")]
	[InlineData("Use `a     \nb` here.", "Use `a      b` here.")]
	[InlineData("Use `a \n#b` here.", "Use `a  #b` here.")]
	[InlineData("Use ``x`\n#y`` here.", "Use ``x` #y`` here.")]
	[InlineData("Use ```a\n##b``` here.", "Use ```a ##b``` here.")]
	[InlineData("Use `a ``\n#b` here.", "Use `a `` #b` here.")]
	[InlineData("Use ``a\n#b\n  #c `` here.", "Use ``a #b #c `` here.")]
	[InlineData("> Use `foo\n> #bar` here.", "> Use `foo #bar` here.")]
	[InlineData("- Use `foo   \n  #bar` here.", "- Use `foo    #bar` here.")]
	// Only the quote markers the span's paragraph has are stripped, each with its optional space. A ">" after them that 4 or more columns
	// of indentation put out of a marker's reach is span text, which GitHub renders as "&gt;", so it stays.
	[InlineData("Run `make all\n     > build.log` first.", "Run `make all > build.log` first.")]
	[InlineData("> Use `foo\n>     >bar` here.", "> Use `foo >bar` here.")]
	// A lazy line, one without all of the paragraph's containers, keeps the whitespace after the ones it has, as GitHub renders it.
	[InlineData("> `a\n    >b`", "> `a     >b`")]
	[InlineData("> `a\n    b`", "> `a     b`")]
	[InlineData("- `a\n b`", "- `a  b`")]
	[InlineData("> > `a\n>    b`", "> > `a    b`")]
	[InlineData("> x\n`a\n    b`", "> x\n`a     b`")]
	// A line with all of them strips its indentation.
	[InlineData("> `a\n>     b`", "> `a b`")]
	[InlineData("- `a\n    b`", "- `a b`")]
	// A quote inside a list item: its marker may sit at the item's content column, and is still stripped.
	[InlineData("- > Use `a\n  > b` here.", "- > Use `a b` here.")]
	// A span that starts on a lazy line takes its quote markers from the line that opened its paragraph, so a later line's marker is stripped.
	[InlineData("> Some text\nand `foo\n> bar` here.", "> Some text\nand `foo bar` here.")]
	[InlineData("- > Some text\n  and `foo\n  > bar` here.", "- > Some text\n  and `foo bar` here.")]
	[InlineData("> Some text\nmore\nand `foo\n> bar` here.", "> Some text\nmore\nand `foo bar` here.")]
	// A code span on one line keeps its text too, a tab included: only the tabs outside it become entities.
	[InlineData("`#x  `", "`#x  `")]
	[InlineData("`a\tb` c\td", "`a\tb` c&#9;d")]
	[InlineData("-\t`a\tb` c\td", "-   `a\tb` c&#9;d")]
	// A backtick that no run closes opens no span, so the next line's "#" is text and is escaped.
	[InlineData("Use `foo\n#bar here", "Use `foo\n\\#bar here")]
	[InlineData("Use ``foo\n#bar` here", "Use ``foo\n\\#bar` here")]
	// A "``" that no "``" closes is text, so the "`" after it opens the span instead.
	[InlineData("Use ``foo`\n#bar` here", "Use ``foo` #bar` here")]
	public void TidyLines_CodeSpan_IsLeftAsItRenders(string text, string expected) =>
			Assert.Equal(expected, ReleasePost.TidyLines(text));

	[Fact]
	public void RenderPost_MultiLineCodeSpanWithATab_WritesItAsCodeHtml()
	{
		var post = ReleasePost.RenderPost(new JsonObject { ["number"] = 7, ["body"] = "Run `a\tb\nc` now." }, "T", "v1.2.3", "2026-09-26", [], [], null, "m");
		Assert.Contains("Run <code>a&#9;b c</code> now.", post);
		Assert.DoesNotContain('\t', post);
	}

	[Theory]
	// A risky span becomes <code> with its line breaks joined the same way: a ">" that isn't one of its paragraph's quote markers is text.
	[InlineData("Run `a<b\n     > c` now.", "Run <code>a&#60;b &#62; c</code> now.")]
	[InlineData("> Run `a<b\n>     >c` now.", "> Run <code>a&#60;b &#62;c</code> now.")]
	[InlineData("> Run `a<b\n> c` now.", "> Run <code>a&#60;b c</code> now.")]
	// A span that starts on a lazy line takes its quote markers from the line that opened its paragraph.
	[InlineData("> Some text\nand `a<b\n> c` here.", "and <code>a&#60;b c</code> here.")]
	public void RenderPost_MultiLineRiskyCodeSpan_KeepsAGreaterThanThatIsText(string body, string expected)
	{
		var post = ReleasePost.RenderPost(new JsonObject { ["number"] = 7, ["body"] = body }, "T", "v1.2.3", "2026-09-26", [], [], null, "m");
		Assert.Contains(expected, post);
	}

	[Fact]
	public void TidyLines_FencedCode_IsLeftAsWritten()
	{
		var text = "```text\n#20 \tx  \n\tindented   \n```";
		Assert.Equal(text, ReleasePost.TidyLines(text));
	}

	[Theory]
	// MD019, MD021, MD003: one space after the "#"s, and no closing sequence, which CommonMark doesn't render.
	[InlineData("##  Two spaces", "### Two spaces")]
	[InlineData("#\tA tab", "### A tab")]
	[InlineData("## Closed ##", "### Closed")]
	[InlineData("# Closed  two  #", "### Closed  two")]
	[InlineData("## Hash \\#", "### Hash \\#")]
	[InlineData("## C#", "### C#")]
	[InlineData("## ##", "###")]
	[InlineData("> ##  Quoted ##", "> ### Quoted")]
	// A setext heading's trailing "#"s are its text, so they're escaped rather than dropped.
	[InlineData("Setext ##\n---", "### Setext \\#\\#")]
	[InlineData("> Title #\n> ===", "> ### Title \\#")]
	public void NestHeadings_HeadingSpacing_IsOneSpaceAndNoClosingHashes(string text, string expected) =>
			Assert.Equal(expected, ReleasePost.NestHeadings(text));

	[Fact]
	public void RenderPost_CodeSpanWithATab_WritesItAsCodeHtml()
	{
		var post = ReleasePost.RenderPost(new JsonObject { ["number"] = 7, ["body"] = "Run `a\tb` now." }, "T", "v1.2.3", "2026-09-26", [], [], null, "m");
		Assert.Contains("Run <code>a&#9;b</code> now.", post);
		Assert.DoesNotContain('\t', post);
	}

	[Fact]
	public void UpdateBlogIndex_Index_StartsWithAnH1()
	{
		// MD041: the index's first line is a top-level heading.
		var blogDir = Path.Join(MakeRepo(tmp), "docs", "blogs");
		ReleasePost.UpdateBlogIndex(blogDir, "2026-09-24", "feat(ui): Next", "2026-09-24-pr-8-feat-ui-next.md");
		Assert.StartsWith("# Release review posts\n", Read(Path.Join(blogDir, "README.md")));
	}

	// PR text that breaks each rule TidyLines and NestHeadings fix, besides those the generator already met. Three tabs are left out: one
	// after a list marker or before a nested one becomes the spaces it stands for, which MD030 or MD007 counts, and one in a code span
	// becomes <code>, which MD033 counts. None can change without changing what renders.
	const string LintBreakingBody =
			"Line with trailing   \nspaces and one \n\nText\twith a tab.\n\n#20 starts this line.\n\n#no closed#\n\n"
			+ "##  Two spaces\n\ntext\n\n## Closed ##\n\ntext\n\n# Closed  two  #\n\ntext\n\nSetext ##\n---\n\ntext\n\n"
			+ "Use `a     \nb` here.\n\nUse ``foo`\n#bar`` here.";

	[Fact]
	public async Task RenderPost_LintBreakingPrText_PassesMarkdownlint()
	{
		// The real linter, when it's installed: a machine or CI job may not have it.
		var linter = FindOnPath("markdownlint-cli2");
		if (linter is null)
			Assert.Skip("markdownlint-cli2 is not installed, so the post isn't linted");
		var commits = Many("""[{"sha": "abc1234def", "commit": {"message": "#20 a subject with a\ttab "}}]""");
		var files = Many("""[{"filename": "src/A.cs", "additions": 1, "deletions": 0}]""");
		var pr = new JsonObject { ["number"] = 7, ["html_url"] = "https://github.com/o/r/pull/7", ["body"] = LintBreakingBody };
		var post = ReleasePost.RenderPost(pr, "fix: A title", "v1.2.3", "2026-09-26", commits, files, "##  Gist ##\n\nShort. ", "m");
		File.Copy(global::Repo.Path(".markdownlint-cli2.jsonc"), Path.Join(tmp, ".markdownlint-cli2.jsonc"));
		Write(Path.Join(tmp, "post.md"), post);

		var start = new ProcessStartInfo(linter, ":post.md") { WorkingDirectory = tmp, RedirectStandardOutput = true, RedirectStandardError = true };
		using var run = Process.Start(start)!;
		var output = run.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
		var errors = run.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
		await run.WaitForExitAsync(TestContext.Current.CancellationToken);
		Assert.True(run.ExitCode == 0, $"markdownlint-cli2 exited {run.ExitCode}:\n{await output}{await errors}\n\n{post}");
	}

	static string? FindOnPath(string name) =>
			(Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).Where(Path.IsPathFullyQualified)
				.Select(dir => Path.Join(dir, name)).FirstOrDefault(File.Exists);
}
