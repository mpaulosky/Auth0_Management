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
	// A code span on one line keeps its text: a backslash in it is literal and its spaces are its text, so neither the "#" escape nor the
	// whitespace rules touch it, and a tab in it stays a tab. Only the tabs outside it become entities.
	[InlineData("`#x  `", "`#x  `")]
	[InlineData("`a\tb` c\td", "`a\tb` c&#9;d")]
	[InlineData("-\t`a\tb` c\td", "-   `a\tb` c&#9;d")]
	// A backtick that no run closes opens no span, so the next line's "#" is text and is escaped.
	[InlineData("Use `foo\n#bar here", "Use `foo\n\\#bar here")]
	[InlineData("Use ``foo\n#bar` here", "Use ``foo\n\\#bar` here")]
	public void TidyLines_CodeSpan_IsLeftAsItRenders(string text, string expected) =>
			Assert.Equal(expected, ReleasePost.TidyLines(text));

	[Theory]
	// A code span that crosses a line break is left as main writes it (Q43 A): every line it touches is left as written, whitespace, tabs,
	// quote markers and a line-start "#" included, so the post renders it exactly as the PR text does.
	[InlineData("Use `foo\n#bar` here.")]
	[InlineData("Use `a     \nb` here.")]
	[InlineData("Use `a \n#b` here.")]
	[InlineData("Use ``x`\n#y`` here.")]
	[InlineData("Use ```a\n##b``` here.")]
	[InlineData("Use `a ``\n#b` here.")]
	[InlineData("Use ``a\n#b\n  #c `` here.")]
	[InlineData("Use ``foo`\n#bar` here")]
	[InlineData("> Use `foo\n> #bar` here.")]
	[InlineData("- Use `foo   \n  #bar` here.")]
	[InlineData("Run `make all\n     > build.log` first.")]
	[InlineData("> Use `foo\n>     >bar` here.")]
	[InlineData("> `a\n    >b`")]
	[InlineData("> `a\n    b`")]
	[InlineData("- `a\n b`")]
	[InlineData("> > `a\n>    b`")]
	[InlineData("> x\n`a\n    b`")]
	[InlineData("> `a\n>     b`")]
	[InlineData("- `a\n    b`")]
	[InlineData("- > Use `a\n  > b` here.")]
	[InlineData("> Some text\nand `foo\n> bar` here.")]
	[InlineData("- > Some text\n  and `foo\n  > bar` here.")]
	[InlineData("> Some text\nmore\nand `foo\n> bar` here.")]
	// A quote in a list item, 4 or more columns in (the four cases of Mal's REJECT 11573bc1).
	[InlineData("- x\n\n    > a `b\n    > c` d")]
	[InlineData("- x\n  - y\n\n      > a `b\n      > c` d")]
	[InlineData("- 2)\n    > a `b\n    > c` d")]
	[InlineData("- 2)\n    > f`g\n    > f`g f`g e")]
	// The rest of a line the span touches is left as written too: its tabs, trailing spaces and line-start "#".
	[InlineData("#x\t`a  \n\tb`\tc ")]
	[InlineData("- `a\n\tb` c\td  ")]
	public void TidyLines_MultiLineCodeSpan_IsLeftAsWritten(string text) =>
			Assert.Equal(text, ReleasePost.TidyLines(text));

	[Fact]
	public void TidyLines_MultiLineCodeSpan_LeavesOnlyItsOwnLinesAsWritten() =>
			Assert.Equal("\\#1 a\n\nUse `a  \nb` c\n\n\\#2&#9;d", ReleasePost.TidyLines("#1 a \n\nUse `a  \nb` c\n\n#2\td "));

	[Fact]
	public void RenderPost_MultiLineCodeSpanWithATab_IsLeftAsWritten()
	{
		// Main writes a span over lines whose only risk is a tab between its backticks as it is, so the post does too.
		var post = ReleasePost.RenderPost(new JsonObject { ["number"] = 7, ["body"] = "Run `a\tb\nc` now." }, "T", "v1.2.3", "2026-09-26", [], [], null, "m");
		Assert.Contains("Run `a\tb\nc` now.", post);
	}

	[Theory]
	// A risky span over lines becomes <code> exactly as main writes it: each later line loses its leading whitespace and ">"s.
	[InlineData("> Run `a<b\n> c` now.", "> Run <code>a&#60;b c</code> now.")]
	[InlineData("> Some text\nand `a<b\n> c` here.", "and <code>a&#60;b c</code> here.")]
	// A quote in a list item, 4 or more columns in (Mal's REJECT 11573bc1), which GitHub renders as "b< c" too.
	[InlineData("- x\n\n    > a `b<\n    > c` d", "> a <code>b&#60; c</code> d")]
	[InlineData("- x\n  - y\n\n      > a `b<\n      > c` d", "> a <code>b&#60; c</code> d")]
	[InlineData("- 2)\n    > a `b<\n    > c` d", "> a <code>b&#60; c</code> d")]
	public void RenderPost_MultiLineRiskyCodeSpan_IsWrittenAsMainWritesIt(string body, string expected)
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

	// The post's ## PR description section: the text between its heading and ## Commits.
	static string DescriptionSection(string post) =>
			post[(post.IndexOf("## PR description\n\n", StringComparison.Ordinal) + "## PR description\n\n".Length)..post.IndexOf("## Commits", StringComparison.Ordinal)];

	[Theory]
	// Issue #69: a description that opens with indented code keeps its first line's indentation, so the line stays code, as GitHub renders
	// it. Only whole blank lines go from the start.
	[InlineData("\tvar x = 1;\n\tvar y = 2;")]
	[InlineData("    var x = 1;\n    var y = 2;")]
	[InlineData("\n \n\tvar x = 1;\n\tvar y = 2;\n\n")]
	[InlineData("\r\n\t\r\n    var x = 1;\r\n    var y = 2;\r\n")]
	public void RenderPost_DescriptionOpeningWithIndentedCode_KeepsTheFirstLineAsCode(string body)
	{
		var post = ReleasePost.RenderPost(new JsonObject { ["number"] = 7, ["body"] = body }, "T", "v1.2.3", "2026-09-26", [], [], null, "m");
		Assert.Equal("```text\nvar x = 1;\nvar y = 2;\n```\n\n", DescriptionSection(post));
	}

	[Theory]
	// CommonMark counts a line blank only when it holds nothing but spaces and tabs. A first line of NBSP, \f, \v, U+0085, U+2028 or \x1c
	// isn't blank, so it opens a paragraph and the indented line after it continues that paragraph: indented code can't interrupt one.
	[InlineData("\u00a0\n    code", "\u00a0\n    code\n\n")]
	[InlineData("\f\n    code", "\f\n    code\n\n")]
	[InlineData("\v\n    code", "\v\n    code\n\n")]
	[InlineData("\u0085\n    code", "\u0085\n    code\n\n")]
	[InlineData("\u2028\n    code", "\u2028\n    code\n\n")]
	[InlineData("\x1c\n    code", "\x1c\n    code\n\n")]
	// The line's trailing spaces are cut to two, a hard break, as TidyLines cuts them anywhere (MD009): the line is still a paragraph.
	[InlineData("\u00a0   \n    code", "\u00a0  \n    code\n\n")]
	public void RenderPost_DescriptionOpeningWithAWhitespaceLineThatIsNotBlank_KeepsTheIndentedLineInAParagraph(string body, string expected)
	{
		var post = ReleasePost.RenderPost(new JsonObject { ["number"] = 7, ["body"] = body }, "T", "v1.2.3", "2026-09-26", [], [], null, "m");
		Assert.Equal(expected, DescriptionSection(post));
	}

	[Theory]
	// The first kept line loses up to 3 leading spaces when it isn't indented code, as main's strip did: 1-3 spaces don't make code, and
	// a heading they're left on fails MD023.
	[InlineData(" a", "a\n\n")]
	[InlineData("   # H", "### H\n\n")]
	[InlineData("\n \n   # H", "### H\n\n")]
	[InlineData("  - item", "- item\n\n")]
	// Code is 4 or more columns of indentation, a tab reaching the next multiple-of-4 tab stop, and keeps its line whole.
	[InlineData("    code", "```text\ncode\n```\n\n")]
	[InlineData("\tcode", "```text\ncode\n```\n\n")]
	[InlineData(" \tcode", "```text\ncode\n```\n\n")]
	[InlineData("  \tcode", "```text\ncode\n```\n\n")]
	[InlineData("   \tcode", "```text\ncode\n```\n\n")]
	public void RenderPost_DescriptionFirstLineIndentation_IsDroppedUnlessItIsCode(string body, string expected)
	{
		var post = ReleasePost.RenderPost(new JsonObject { ["number"] = 7, ["body"] = body }, "T", "v1.2.3", "2026-09-26", [], [], null, "m");
		Assert.Equal(expected, DescriptionSection(post));
	}

	[Theory]
	// The end is stripped as before: the last line's trailing whitespace goes, along with the blank lines after it.
	[InlineData("Some text.  ", "Some text.\n\n")]
	[InlineData("Some text. \n\t\n ", "Some text.\n\n")]
	[InlineData("\tcode  \n\n", "```text\ncode\n```\n\n")]
	public void RenderPost_DescriptionEndingInWhitespace_DropsIt(string body, string expected)
	{
		var post = ReleasePost.RenderPost(new JsonObject { ["number"] = 7, ["body"] = body }, "T", "v1.2.3", "2026-09-26", [], [], null, "m");
		Assert.Equal(expected, DescriptionSection(post));
	}

	[Fact]
	public void RenderPost_IndentedCodeWithATabAndALineStartHash_IsLeftAsWritten()
	{
		// TidyLines runs after SanitizeMarkdown has fenced the code, so it leaves the tab and the "#" as written: run before, it would
		// write "&#9;" and "\#" into the code.
		var post = ReleasePost.RenderPost(new JsonObject { ["number"] = 7, ["body"] = "Run this:\n\n\t#x\ty\n\tz" }, "T", "v1.2.3", "2026-09-26", [], [], null, "m");
		Assert.Equal("Run this:\n\n```text\n#x\ty\nz\n```\n\n", DescriptionSection(post));
	}

	[Theory]
	[InlineData("")]
	[InlineData(" \n\t\r\n")]
	public void RenderPost_BlankDescription_SaysNoneWasProvided(string body)
	{
		var post = ReleasePost.RenderPost(new JsonObject { ["number"] = 7, ["body"] = body }, "T", "v1.2.3", "2026-09-26", [], [], null, "m");
		Assert.Equal("No PR description was provided.\n\n", DescriptionSection(post));
	}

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
	// becomes <code>, which MD033 counts. A code span over lines is left out too: its lines are left as written (Q43 A), so trailing spaces
	// or a line-start "#" in one still break MD009 or MD018. None can change without changing what renders.
	const string LintBreakingBody =
			"Line with trailing   \nspaces and one \n\nText\twith a tab.\n\n#20 starts this line.\n\n#no closed#\n\n"
			+ "##  Two spaces\n\ntext\n\n## Closed ##\n\ntext\n\n# Closed  two  #\n\ntext\n\nSetext ##\n---\n\ntext";

	[Fact]
	public async Task RenderPost_LintBreakingPrText_PassesMarkdownlint()
	{
		var linter = RequireLinter();
		var commits = Many("""[{"sha": "abc1234def", "commit": {"message": "#20 a subject with a\ttab "}}]""");
		var files = Many("""[{"filename": "src/A.cs", "additions": 1, "deletions": 0}]""");
		var pr = new JsonObject { ["number"] = 7, ["html_url"] = "https://github.com/o/r/pull/7", ["body"] = LintBreakingBody };
		var post = ReleasePost.RenderPost(pr, "fix: A title", "v1.2.3", "2026-09-26", commits, files, "##  Gist ##\n\nShort. ", "m");

		var (exit, output) = await Lint(linter, post);

		Assert.True(exit == 0, $"markdownlint-cli2 exited {exit}:\n{output}\n\n{post}");
	}

	// The negative control for the test above: markdownlint-cli2 given no file to lint exits 0, so that test passes only if the post reaches
	// it. The same command on a post that breaks MD009 has to fail (Mal's REJECT 3eb564cf).
	[Fact]
	public async Task Lint_PostWithATrailingSpace_FailsMarkdownlint()
	{
		var linter = RequireLinter();

		var (exit, output) = await Lint(linter, "# Title\n\nA line with a trailing space \nand the next.\n");

		Assert.True(exit != 0, $"markdownlint-cli2 exited 0 on a post with a trailing space:\n{output}");
		Assert.Contains("MD009", output);
	}

	// The real linter: the repo's own (.github/ci/prepare.sh and the pre-push hook's prepare step install the package in the repo's
	// node_modules, which isn't on PATH), else a global install beside a PATH folder, else an executable on PATH. CI installs it, so there a
	// missing linter fails the test rather than skipping the only end-to-end lint of a post; a machine without it skips. A package runs as
	// node on its script, so a Windows checkout runs it too (#70).
	static NodeCommand RequireLinter()
	{
		var linter = FindLinter("markdownlint-cli2", global::Repo.Root, Environment.GetEnvironmentVariable("PATH"),
				Environment.GetEnvironmentVariable("PATHEXT"));
		if (linter is not null)
			return linter;
		const string missing = "markdownlint-cli2 wasn't found: neither its package (a package.json in the repo's node_modules, or in a global "
				+ "node_modules beside a PATH folder) with node on PATH, nor a markdownlint-cli2 executable on PATH";
		if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI")))
			Assert.Fail($"{missing}. CI installs it, so the post isn't linted");
		Assert.Skip($"{missing}, so the post isn't linted");
		return null!;
	}

	// Lints text as post.md under the repo's markdownlint config, in tmp: the exit code, and stdout then stderr.
	async Task<(int Exit, string Output)> Lint(NodeCommand linter, string post)
	{
		File.Copy(global::Repo.Path(".markdownlint-cli2.jsonc"), Path.Join(tmp, ".markdownlint-cli2.jsonc"), overwrite: true);
		Write(Path.Join(tmp, "post.md"), post);

		var start = linter.Start(":post.md");
		start.WorkingDirectory = tmp;
		start.RedirectStandardOutput = true;
		start.RedirectStandardError = true;
		using var run = Process.Start(start)!;
		var output = run.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
		var errors = run.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
		await run.WaitForExitAsync(TestContext.Current.CancellationToken);
		return (run.ExitCode, await output + await errors);
	}

	// Start passes the arguments after the script, or alone when the command runs itself.
	[Theory]
	[InlineData("node", "/m/bin.mjs", new[] { "/m/bin.mjs", ":post.md", "--x" })]
	[InlineData("/bin/markdownlint-cli2", null, new[] { ":post.md", "--x" })]
	public void NodeCommand_Start_PassesTheScriptThenTheArguments(string fileName, string? script, string[] expected)
	{
		var start = new NodeCommand(fileName, script).Start(":post.md", "--x");

		Assert.Equal(fileName, start.FileName);
		Assert.Equal(expected, start.ArgumentList);
	}

	// FindLinter over fake layouts: a node_modules/.bin or npm global folder that holds only a .cmd shim, as on Windows, a global install's
	// lib/node_modules, and a PATH with or without node.
	string Touch(params string[] parts)
	{
		var file = Path.Join([tmp, .. parts]);
		Directory.CreateDirectory(Path.GetDirectoryName(file)!);
		File.WriteAllText(file, "");
		return file;
	}

	// A markdownlint-cli2 package under the node_modules folder, its package.json's "bin" written as given, and the script it names.
	string Package(string modules, string bin = """{"markdownlint-cli2": "./markdownlint-cli2-bin.mjs"}""")
	{
		var package = Path.Join(tmp, modules, "markdownlint-cli2");
		Directory.CreateDirectory(package);
		File.WriteAllText(Path.Join(package, "package.json"), $$"""{"name": "markdownlint-cli2", "bin": {{bin}}}""");
		return Touch(modules, "markdownlint-cli2", "markdownlint-cli2-bin.mjs");
	}

	static string PathOf(params string[] dirs) => string.Join(Path.PathSeparator, dirs);

	[Fact]
	public void FindLinter_RepoPackageWithACmdShim_RunsNodeOnItsBinScript()
	{
		Touch("repo", "node_modules", ".bin", "markdownlint-cli2.cmd");
		var script = Package(Path.Join("repo", "node_modules"));
		var node = Touch("node", "node");

		Assert.Equal(new NodeCommand(node, script), FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "node")), null));
	}

	[Fact]
	public void FindLinter_BinAsAString_RunsNodeOnThatScript()
	{
		var script = Package(Path.Join("repo", "node_modules"), "\"./markdownlint-cli2-bin.mjs\"");
		var node = Touch("node", "node");

		Assert.Equal(new NodeCommand(node, script), FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "node")), null));
	}

	[Fact]
	public void FindLinter_WindowsGlobalInstall_RunsNodeExeOnTheScriptBesideTheCmdShim()
	{
		Directory.CreateDirectory(Path.Join(tmp, "repo"));
		Touch("npm", "markdownlint-cli2");
		Touch("npm", "markdownlint-cli2.cmd");
		var script = Package(Path.Join("npm", "node_modules"));
		var node = Touch("nodejs", "node.exe");

		var linter = FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "nodejs"), Path.Join(tmp, "npm")), ".COM;.EXE;.BAT;.CMD");

		Assert.Equal(new NodeCommand(node, script), linter);
	}

	// Windows matches PATHEXT's extensions in any case, and FindLinter returns the file as it's named on disk, not the name it built. Each
	// row's case differs between the file and PATHEXT, so on Linux, whose file system tells case apart, a lookup of the built name finds none.
	[Theory]
	[InlineData("node.exe", ".EXE")]
	[InlineData("node.exe", ".Exe")]
	[InlineData("node.EXE", ".exe")]
	[InlineData("Node.Exe", ".COM;.EXE")]
	public void FindLinter_PathExtInAnotherCaseThanTheFile_RunsTheNodeOnDisk(string file, string pathExt)
	{
		var script = Package(Path.Join("repo", "node_modules"));
		var node = Touch("nodejs", file);

		Assert.Equal(new NodeCommand(node, script), FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "nodejs")), pathExt));
	}

	// Two files whose names differ only in case can sit side by side only where case counts (Linux). Windows would have run either, so
	// FindLinter takes the first in ordinal order, "node.EXE" before "node.exe", the same on every run. node.EXE is made first, so a file
	// system that lists the newest first (tmpfs) gives node.exe first and a missing sort fails; one that lists by hash (ext4) can't be made to.
	[Fact]
	public void FindLinter_TwoNodesThatDifferOnlyInCase_RunsTheFirstInOrdinalOrder()
	{
		var script = Package(Path.Join("repo", "node_modules"));
		var upper = Touch("nodejs", "node.EXE");
		Touch("nodejs", "node.exe");
		Assert.SkipWhen(Directory.GetFiles(Path.Join(tmp, "nodejs")).Length < 2, "this file system doesn't tell case apart");

		Assert.Equal(new NodeCommand(upper, script), FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "nodejs")), ".EXE"));
	}

	// Windows tries PATHEXT's extensions in its order, so with node.cmd and node.exe side by side, ".COM;.EXE;.BAT;.CMD" runs node.exe,
	// not node.cmd, which can't start without a shell (#70); and ".CMD;.EXE" runs node.cmd. Neither is the files' name order.
	[Theory]
	[InlineData(".COM;.EXE;.BAT;.CMD", "node.exe")]
	[InlineData(".CMD;.EXE", "node.cmd")]
	public void FindLinter_NodeCmdBesideNodeExe_RunsTheFirstInPathExtsOrder(string pathExt, string runs)
	{
		var script = Package(Path.Join("repo", "node_modules"));
		var nodes = new Dictionary<string, string> { ["node.cmd"] = Touch("nodejs", "node.cmd"), ["node.exe"] = Touch("nodejs", "node.exe") };

		Assert.Equal(new NodeCommand(nodes[runs], script), FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "nodejs")), pathExt));
	}

	// A PATH folder that's missing, or that can't be read, holds no node to run, so the search goes on to the next one.
	[Fact]
	public void FindLinter_MissingPathFolderUnderPathExt_IsSkipped()
	{
		var script = Package(Path.Join("repo", "node_modules"));
		var node = Touch("nodejs", "node.exe");

		Assert.Equal(new NodeCommand(node, script),
				FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "missing"), Path.Join(tmp, "nodejs")), ".EXE"));
	}

	[Fact]
	public void FindLinter_UnreadablePathFolderUnderPathExt_IsSkipped()
	{
		if (OperatingSystem.IsWindows())
		{
			Assert.Skip("the folder is made unreadable with Unix permissions");
			return;
		}
		var script = Package(Path.Join("repo", "node_modules"));
		var node = Touch("nodejs", "node.exe");
		var locked = Path.Join(tmp, "locked");
		Directory.CreateDirectory(locked);
		File.SetUnixFileMode(locked, UnixFileMode.None);
		try
		{
			Assert.Equal(new NodeCommand(node, script),
					FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(locked, Path.Join(tmp, "nodejs")), ".EXE"));
		}
		finally
		{
			File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		}
	}

	[Fact]
	public void FindLinter_UnixGlobalInstall_RunsNodeOnTheScriptInLibNodeModules()
	{
		Directory.CreateDirectory(Path.Join(tmp, "repo"));
		Touch("usr", "bin", "markdownlint-cli2");
		var node = Touch("usr", "bin", "node");
		var script = Package(Path.Join("usr", "lib", "node_modules"));

		Assert.Equal(new NodeCommand(node, script), FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "usr", "bin")), null));
	}

	[Fact]
	public void FindLinter_RepoPackageAndAGlobalOne_PrefersTheRepos()
	{
		var script = Package(Path.Join("repo", "node_modules"));
		Package(Path.Join("usr", "lib", "node_modules"));
		Touch("usr", "bin", "markdownlint-cli2");
		var node = Touch("usr", "bin", "node");

		Assert.Equal(new NodeCommand(node, script), FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "usr", "bin")), null));
	}

	[Fact]
	public void FindLinter_OnlyAnExecutableOnPath_RunsIt()
	{
		Directory.CreateDirectory(Path.Join(tmp, "repo"));
		var linter = Touch("bin", "markdownlint-cli2");

		Assert.Equal(new NodeCommand(linter, null), FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "bin")), null));
	}

	// PATH order, as FindLinter's comment says: a bare executable in an earlier folder wins over a package beside a later one.
	[Fact]
	public void FindLinter_ExecutableInAnEarlierPathFolderAndALaterPackage_RunsTheExecutable()
	{
		Directory.CreateDirectory(Path.Join(tmp, "repo"));
		var linter = Touch("bin", "markdownlint-cli2");
		Package(Path.Join("usr", "lib", "node_modules"));
		Touch("usr", "bin", "node");

		Assert.Equal(new NodeCommand(linter, null),
				FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "bin"), Path.Join(tmp, "usr", "bin")), null));
	}

	[Theory]
	[InlineData(null)]
	[InlineData(".COM;.EXE;.BAT;.CMD")]
	public void FindLinter_OnlyACmdShimOnWindows_IsNotFound(string? pathExt)
	{
		Directory.CreateDirectory(Path.Join(tmp, "repo"));
		Touch("npm", "markdownlint-cli2.cmd");
		if (pathExt is not null)
			Touch("npm", "markdownlint-cli2");
		Touch("nodejs", "node.exe");

		Assert.Null(FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "nodejs"), Path.Join(tmp, "npm")), pathExt));
	}

	[Fact]
	public void FindLinter_PackageButNoNode_IsNotFound()
	{
		Package(Path.Join("repo", "node_modules"));

		Assert.Null(FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "empty")), null));
	}

	[Theory]
	[InlineData("""{"other": "./markdownlint-cli2-bin.mjs"}""")]
	[InlineData("""{"markdownlint-cli2": "./missing.mjs"}""")]
	[InlineData("7")]
	public void FindLinter_BinThatNamesNoScriptOfIt_IsNotFound(string bin)
	{
		Package(Path.Join("repo", "node_modules"), bin);
		Touch("node", "node");

		Assert.Null(FindLinter("markdownlint-cli2", Path.Join(tmp, "repo"), PathOf(Path.Join(tmp, "node")), null));
	}

	// How to run a Node package's command: node on the script its package.json "bin" names, or the command itself when only an executable
	// stands for it. On Windows, npm and pnpm write a .cmd shim in node_modules/.bin and in a global install's folder, and Process.Start can't
	// run a .cmd without the shell (#70), so the package's own script is read instead, and node on it works the same on every OS.
	sealed record NodeCommand(string FileName, string? Script)
	{
		public ProcessStartInfo Start(params string[] arguments)
		{
			var start = new ProcessStartInfo(FileName);
			if (Script is not null)
				start.ArgumentList.Add(Script);
			foreach (var argument in arguments)
				start.ArgumentList.Add(argument);
			return start;
		}
	}

	// The command, from the repo's node_modules, else from PATH. Null when neither has it, or when its script is found but no node is.
	// With PATHEXT set, as on Windows, a command on PATH runs only through its package's script: the shims npm writes there, a .cmd and an
	// extensionless shell script, can't be started without a shell. PATH is read in order, one folder at a time, as a shell reads it: without
	// PATHEXT, a bare executable in an earlier folder wins over a package found beside a later one. The repo's package wins over both.
	static NodeCommand? FindLinter(string name, string root, string? path, string? pathExt)
	{
		var dirs = (path ?? "").Split(Path.PathSeparator).Where(Path.IsPathFullyQualified).ToList();
		var script = BinScript(Path.Join(root, "node_modules", name), name);
		foreach (var dir in dirs)
		{
			if (script is not null)
				break;
			// npm's global folder on Windows holds the package beside its shims; elsewhere it's in the prefix's lib/node_modules.
			script = BinScript(Path.Join(dir, "node_modules", name), name) ?? BinScript(Path.Join(dir, "..", "lib", "node_modules", name), name);
			if (script is null && string.IsNullOrEmpty(pathExt) && File.Exists(Path.Join(dir, name)))
				return new(Path.Join(dir, name), null);
		}
		if (script is null)
			return null;
		var node = dirs.Select(dir => NodeIn(dir, pathExt)).FirstOrDefault(found => found is not null);
		return node is null ? null : new(node, script);
	}

	// The path of node in the folder, as the file is named on disk. Without PATHEXT, the file named exactly "node". With it, as Windows does:
	// "node" with one of its extensions, in PATHEXT's order, matched against the folder's files without regard to case. Where the file system
	// tells case apart and holds two such names, such as "node.EXE" and "node.exe", the first in ordinal order wins, so every run picks the same.
	// A folder that's missing or can't be read holds no node to run, so it's skipped.
	static string? NodeIn(string dir, string? pathExt)
	{
		if (string.IsNullOrEmpty(pathExt))
			return File.Exists(Path.Join(dir, "node")) ? Path.Join(dir, "node") : null;
		if (!Directory.Exists(dir))
			return null;
		List<string> files;
		try
		{
			files = [.. Directory.EnumerateFiles(dir).Order(StringComparer.Ordinal)];
		}
		catch (UnauthorizedAccessException)
		{
			return null;
		}
		return Executables(pathExt)
				.Select(extension => files.FirstOrDefault(file => string.Equals(Path.GetFileName(file), "node" + extension, StringComparison.OrdinalIgnoreCase)))
				.FirstOrDefault(file => file is not null);
	}

	// PATHEXT's extensions in its order, each once whatever its case.
	static IEnumerable<string> Executables(string pathExt) =>
			pathExt.Split(';', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase);

	// The full path of the script the package's package.json "bin" names for the command (a string, or a map from command to script), if
	// that script is there.
	static string? BinScript(string package, string name)
	{
		var manifest = Path.Join(package, "package.json");
		if (!File.Exists(manifest))
			return null;
		var bin = JsonNode.Parse(File.ReadAllText(manifest))?["bin"];
		var relative = bin switch
		{
			JsonValue value when value.TryGetValue<string>(out var text) => text,
			JsonObject map when map[name] is JsonValue value && value.TryGetValue<string>(out var text) => text,
			_ => null,
		};
		if (relative is null)
			return null;
		var script = Path.GetFullPath(Path.Join(package, relative));
		return File.Exists(script) ? script : null;
	}
}
