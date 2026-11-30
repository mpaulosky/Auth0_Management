using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Baseline.Tests;

// A post sits in docs/blogs/, but the PR text it copies writes paths from the repo root (issue #51). RepoLinks rewrites each relative link
// outside code so it resolves from docs/blogs/. Code, a code span that wraps over lines included, is left as written. An ADR path that names
// no record is the PR description check's to stop, while the PR is open.
public sealed partial class ReleasePostTests
{
	const string RepoUrl = "https://github.com/o/r";
	// Split, so AdrLinkTests, which reads every tracked file for docs/adr/NNNN-*.md paths, doesn't read this file's made-up records.
	const string Adr = "docs/" + "adr/";

	// A repo with two ADRs, a post beside the one being written, and a source file.
	string LinkRepo()
	{
		var root = MakeRepo(tmp);
		Write(Path.Join(root, "docs", "adr", "0004-target-net-11.md"), "# ADR 0004\n");
		Write(Path.Join(root, "docs", "adr", "0015-aspire-17.md"), "# ADR 0015\n");
		Write(Path.Join(root, "docs", "blogs", "2026-01-01-pr-1-older.md"), "post\n");
		Write(Path.Join(root, "src", "A.cs"), "class A;\n");
		return root;
	}

	[Theory]
	// A docs/ file is linked relative to docs/blogs/, so it resolves on GitHub and on the Pages site.
	[InlineData("[ADR 0015](" + Adr + "0015-aspire-17.md)", "[ADR 0015](../adr/0015-aspire-17.md)")]
	[InlineData("[ADR](" + Adr + "0015-aspire-17.md#context)", "[ADR](../adr/0015-aspire-17.md#context)")]
	[InlineData("[ADR](./" + Adr + "0015-aspire-17.md)", "[ADR](../adr/0015-aspire-17.md)")]
	[InlineData("[ADR](/" + Adr + "0015-aspire-17.md)", "[ADR](../adr/0015-aspire-17.md)")]
	[InlineData("- [ADR](" + Adr + "0004-target-net-11.md) and [the other](" + Adr + "0015-aspire-17.md)",
			"- [ADR](../adr/0004-target-net-11.md) and [the other](../adr/0015-aspire-17.md)")]
	// Anything else in the repo, or a path it doesn't hold, is the file on GitHub.
	[InlineData("[A](src/A.cs)", "[A](https://github.com/o/r/blob/main/src/A.cs)")]
	[InlineData("[A](src/A.cs#L3)", "[A](https://github.com/o/r/blob/main/src/A.cs#L3)")]
	[InlineData("[gone](docs/old.md)", "[gone](https://github.com/o/r/blob/main/docs/old.md)")]
	// A link that already resolves from docs/blogs/, an absolute or fragment link and code are left alone.
	[InlineData("[older](2026-01-01-pr-1-older.md)", "[older](2026-01-01-pr-1-older.md)")]
	[InlineData("[ADR](../adr/0015-aspire-17.md)", "[ADR](../adr/0015-aspire-17.md)")]
	[InlineData("[site](https://example.com/docs/a.md)", "[site](https://example.com/docs/a.md)")]
	[InlineData("[mail](mailto:a@example.com)", "[mail](mailto:a@example.com)")]
	[InlineData("[here](#context)", "[here](#context)")]
	[InlineData("`[A](src/A.cs)`", "`[A](src/A.cs)`")]
	[InlineData("```text\n[A](src/A.cs)\n```", "```text\n[A](src/A.cs)\n```")]
	public void RepoLinks_RepoRelativeLink_ResolvesFromTheBlogFolder(string text, string expected) =>
			Assert.Equal(expected, ReleasePost.RepoLinks(text, LinkRepo(), RepoUrl));

	[Fact]
	public void RepoLinks_NoRepoUrl_LinksTheFileFromTheRepoRoot() =>
			Assert.Equal("[A](../../src/A.cs)", ReleasePost.RepoLinks("[A](src/A.cs)", LinkRepo(), null));

	[Theory]
	// A code span can wrap onto the next line of its paragraph; the link-shaped text in it is code, and stays as written.
	[InlineData("Run `[A](src/A.cs)\nnow` here.")]
	[InlineData("Run `x\n[A](src/A.cs)` here.")]
	[InlineData("- Run ``a ` b\n  [A](src/A.cs)`` here.")]
	[InlineData("Run `x\ny\n[A](src/A.cs) z` here.")]
	public void RepoLinks_LinkInACodeSpanOverLines_IsLeftAsWritten(string text) =>
			Assert.Equal(text, ReleasePost.RepoLinks(text, LinkRepo(), RepoUrl));

	[Theory]
	// A span closes within its paragraph, so a backtick a blank line or a fence ends is literal, and the link after it is prose.
	[InlineData("Run `x\n\n[A](src/A.cs) now.", "Run `x\n\n[A](https://github.com/o/r/blob/main/src/A.cs) now.")]
	[InlineData("Run `x\n```\ny\n```\n[A](src/A.cs)`", "Run `x\n```\ny\n```\n[A](https://github.com/o/r/blob/main/src/A.cs)`")]
	// A link after a span that wrapped is prose.
	[InlineData("Run `x\ny` and [A](src/A.cs).", "Run `x\ny` and [A](https://github.com/o/r/blob/main/src/A.cs).")]
	// An escaped backtick opens no span.
	[InlineData("A \\` and [A](src/A.cs) `x`", "A \\` and [A](https://github.com/o/r/blob/main/src/A.cs) `x`")]
	public void RepoLinks_LinkOutsideACodeSpan_IsRelinked(string text, string expected) =>
			Assert.Equal(expected, ReleasePost.RepoLinks(text, LinkRepo(), RepoUrl));

	[Theory]
	// Indented code is code, at the top level or in a list item, so the link-shaped text in it stays as written.
	[InlineData("Before.\n\n    [A](src/A.cs)")]
	[InlineData("Before.\n\n\t[A](src/A.cs)\n\n    [B](src/A.cs)")]
	[InlineData("- An item\n\n      [A](src/A.cs)")]
	public void RepoLinks_LinkInIndentedCode_IsLeftAsWritten(string text) =>
			Assert.Equal(text, ReleasePost.RepoLinks(text, LinkRepo(), RepoUrl));

	[Theory]
	// A line indented 4 columns that continues a paragraph is prose, and so is a list item's later paragraph and the line after indented code.
	[InlineData("Before\n    [A](src/A.cs)", "Before\n    [A](https://github.com/o/r/blob/main/src/A.cs)")]
	[InlineData("- An item\n\n    [A](src/A.cs)", "- An item\n\n    [A](https://github.com/o/r/blob/main/src/A.cs)")]
	[InlineData("Before.\n\n    code\n[A](src/A.cs)", "Before.\n\n    code\n[A](https://github.com/o/r/blob/main/src/A.cs)")]
	public void RepoLinks_IndentedProse_IsRelinked(string text, string expected) =>
			Assert.Equal(expected, ReleasePost.RepoLinks(text, LinkRepo(), RepoUrl));

	// The post fences a description's indented code, and the link-shaped text in it stays as written there too.
	[Fact]
	public void RenderPost_LinkInIndentedCode_IsLeftAsWritten()
	{
		var root = LinkRepo();
		var gh = new FakeGitHub();
		gh.Pulls[42]["body"] = "Before.\n\n    [A](src/A.cs)\n\nAfter.";
		ReleasePost.WritePost(gh, 42, "v1.2.3", root);
		var text = Read(Directory.GetFiles(Path.Join(root, "docs", "blogs"), "*-pr-42-*.md").Single());
		Assert.Contains("\n[A](src/A.cs)\n", text);
		Assert.DoesNotContain("blob/main/src/A.cs", text);
	}

	// A link to an ADR that isn't a record links where it would be on GitHub; the PR description check stops the name before the merge.
	[Fact]
	public void RepoLinks_LinkToAMissingAdr_LinksTheFileOnGitHub() =>
			Assert.Equal("[x](https://github.com/o/r/blob/main/" + Adr + "9999-missing.md)",
					ReleasePost.RepoLinks("[x](" + Adr + "9999-missing.md)", LinkRepo(), RepoUrl));

	// ADR paths outside links are the PR text's own words, left as written.
	[Theory]
	[InlineData("See " + Adr + "0015-aspire-17.md.")]
	[InlineData("Run `" + Adr + "0004-target-net-11.md` now.")]
	public void RepoLinks_AdrPathOutsideALink_IsLeftAsWritten(string text) =>
			Assert.Equal(text, ReleasePost.RepoLinks(text, LinkRepo(), RepoUrl));

	// What #40's description held, which failed check-blog-posts.sh, with a link to code that wraps over two lines.
	const string BrokenLinksBody = "[ADR 0015](" + Adr + "0015-aspire-17.md) says so, and [the code](src/A.cs) does it.\n\n"
			+ "It runs `handlers[i](args) for each\nhandler`, as " + Adr + "0004-target-net-11.md says.";

	[Fact]
	public void WritePost_RepoRelativeLinks_PassesTheBlogPostCheck()
	{
		var root = LinkRepo();
		var gh = new FakeGitHub();
		gh.Pulls[42]["body"] = BrokenLinksBody;
		ReleasePost.WritePost(gh, 42, "v1.2.3", root);
		var post = Directory.GetFiles(Path.Join(root, "docs", "blogs"), "*-pr-42-*.md").Single();
		var text = Read(post);
		Assert.Contains("[ADR 0015](../adr/0015-aspire-17.md)", text);
		Assert.Contains($"[the code](https://github.com/{Repo}/blob/main/src/A.cs)", text);
		Assert.DoesNotContain("blob/main/args", text);
		Assert.Empty(MissingAdrRecords(text, root));
		Assert.Empty(UnresolvedAdrLinks(text, root));
		Assert.Empty(UnresolvedLinks(text, Path.Join(root, "docs", "blogs")));
	}

	[Fact]
	public async Task WritePost_RepoRelativeLinks_PassesCheckBlogPostsSh()
	{
		var root = LinkRepo();
		File.Delete(Path.Join(root, "docs", "blogs", "2026-01-01-pr-1-older.md"));
		var gh = new FakeGitHub();
		gh.Pulls[42]["body"] = BrokenLinksBody;
		ReleasePost.WritePost(gh, 42, "v1.2.3", root);

		var start = new ProcessStartInfo("bash", [global::Repo.Path(".github", "ci", "check-blog-posts.sh"), root])
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		using var run = Process.Start(start)!;
		var output = run.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
		var errors = run.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
		await run.WaitForExitAsync(TestContext.Current.CancellationToken);
		Assert.True(run.ExitCode == 0, $"check-blog-posts.sh exited {run.ExitCode}:\n{await output}{await errors}");
	}

	// The post WritePost writes for a description, and what the real check-blog-posts.sh says of it: RepoLinks runs on SanitizeMarkdown's
	// output, so only the whole path shows what a post holds.
	async Task<(string Post, int Exit, string Output)> WriteAndCheckPost(string body)
	{
		var root = LinkRepo();
		File.Delete(Path.Join(root, "docs", "blogs", "2026-01-01-pr-1-older.md"));
		var gh = new FakeGitHub();
		gh.Pulls[42]["body"] = body;
		ReleasePost.WritePost(gh, 42, "v1.2.3", root);
		var post = Read(Directory.GetFiles(Path.Join(root, "docs", "blogs"), "*-pr-42-*.md").Single());

		var start = new ProcessStartInfo("bash", [global::Repo.Path(".github", "ci", "check-blog-posts.sh"), root])
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		using var run = Process.Start(start)!;
		var output = run.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
		var errors = run.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
		await run.WaitForExitAsync(TestContext.Current.CancellationToken);
		return (post, run.ExitCode, await output + await errors);
	}

	// Each kind of link a description can write, through WritePost, then check-blog-posts.sh: the post holds a link that resolves, and the
	// check passes. REPO is the repository's path on GitHub.
	[Theory]
	// An image is the file itself (raw), not GitHub's page for it (blob), which an <img> can't show. The alt text can hold brackets or code.
	[InlineData("![img](src/a.png)", "![img](https://github.com/REPO/raw/main/src/a.png)")]
	[InlineData("![a [b] c](src/a.png)", "![a [b] c](https://github.com/REPO/raw/main/src/a.png)")]
	[InlineData("![`x`](src/a.png)", "![`x`](https://github.com/REPO/raw/main/src/a.png)")]
	// An escaped "!" makes it a link, not an image.
	[InlineData("\\![img](src/a.png)", "\\![img](https://github.com/REPO/blob/main/src/a.png)")]
	// An angle-bracket destination: SanitizeMarkdown writes it bare, with a space as %20, before RepoLinks reads it.
	[InlineData("[A](<src/A.cs>)", "[A](https://github.com/REPO/blob/main/src/A.cs)")]
	[InlineData("[B](<src/my file.md>)", "[B](https://github.com/REPO/blob/main/src/my%20file.md)")]
	// A reference definition's destination, with or without a title, in angle brackets, under docs/ or in a quote.
	[InlineData("See [A][r].\n\n[r]: src/A.cs", "[r]: https://github.com/REPO/blob/main/src/A.cs")]
	[InlineData("See [A][s].\n\n[s]: src/A.cs \"t\"", "[s]: https://github.com/REPO/blob/main/src/A.cs \"t\"")]
	[InlineData("See [A][u].\n\n[u]: <src/A.cs>", "[u]: https://github.com/REPO/blob/main/src/A.cs")]
	[InlineData("See [ADR][d].\n\n[d]: " + Adr + "0015-aspire-17.md", "[d]: ../adr/0015-aspire-17.md")]
	[InlineData("> See [A][q].\n>\n> [q]: src/A.cs", "> [q]: https://github.com/REPO/blob/main/src/A.cs")]
	// A footnote's text and a line that only looks like a definition aren't destinations, and stay as written.
	[InlineData("See this.[^1]\n\n[^1]: Read src/A.cs first.", "[^1]: Read src/A.cs first.")]
	[InlineData("[x]: hello world", "[x]: hello world")]
	// An escaped "]" closes no link, so the text stays as written; after an escaped backslash, the "]" is real.
	[InlineData("\\[x\\](src/A.cs)", "\\[x\\](src/A.cs)")]
	[InlineData("[x\\\\](src/A.cs)", "[x\\\\](https://github.com/REPO/blob/main/src/A.cs)")]
	// Titles, nested brackets, parentheses in the path, a query and an anchor, a table cell and a quote: relinked as before.
	[InlineData("[A](src/A.cs \"t\")", "[A](https://github.com/REPO/blob/main/src/A.cs \"t\")")]
	[InlineData("[a [b] c](src/A.cs)", "[a [b] c](https://github.com/REPO/blob/main/src/A.cs)")]
	[InlineData("[f](src/f(1).cs)", "[f](https://github.com/REPO/blob/main/src/f(1).cs)")]
	[InlineData("[q](src/A.cs?plain=1#L3 \"t\")", "[q](https://github.com/REPO/blob/main/src/A.cs?plain=1#L3 \"t\")")]
	[InlineData("| a |\n| - |\n| [A](src/A.cs) |", "| [A](https://github.com/REPO/blob/main/src/A.cs) |")]
	[InlineData("> [A](src/A.cs)", "> [A](https://github.com/REPO/blob/main/src/A.cs)")]
	public async Task WritePost_LinkKind_ResolvesAndPassesCheckBlogPostsSh(string body, string expected)
	{
		var (post, exit, output) = await WriteAndCheckPost(body);

		Assert.Contains(expected.Replace("REPO", Repo, StringComparison.Ordinal), post);
		Assert.True(exit == 0, $"check-blog-posts.sh exited {exit}:\n{output}");
	}

	// A backslash escape in a destination stands for the character after it, so the path isn't the one written. It's left as written, and
	// the check fails it loudly, rather than RepoLinks reading the backslash as a separator and linking another file.
	[Fact]
	public async Task WritePost_DestinationWithABackslashEscape_IsLeftForTheCheckToFail()
	{
		var (post, exit, output) = await WriteAndCheckPost("[esc](src\\_A.cs)");

		Assert.DoesNotContain("blob/main/src/_A.cs", post);
		Assert.Contains("[esc](src\\_A.cs)", post);
		Assert.Equal(1, exit);
		Assert.Contains("the link (src\\_A.cs) doesn't resolve from docs/blogs/", output);
	}

	// Called on its own, RepoLinks leaves an angle-bracket or backslash destination as written, so the check fails it, whatever order the
	// calls run in.
	[Theory]
	[InlineData("[A](<src/A.cs>)")]
	[InlineData("[r]: <src/A.cs>")]
	[InlineData("[esc](src\\_A.cs)")]
	[InlineData("[r]: src\\_A.cs")]
	public void RepoLinks_DestinationItCantReadAsAPath_IsLeftAsWritten(string text) =>
			Assert.Equal(text, ReleasePost.RepoLinks(text, LinkRepo(), RepoUrl));

	// AdrLinkTests.RepositoryFiles_AdrFileLinks_ResolveToARecord: each docs/adr/NNNN-*.md named anywhere must be a record.
	static List<string> MissingAdrRecords(string text, string root) =>
			[.. Regex.Matches(text, @"docs/adr/(?<file>\d{4}-[A-Za-z0-9.-]+?\.md)").Select(m => m.Groups["file"].Value)
				.Where(file => !File.Exists(Path.Join(root, "docs", "adr", file)))];

	// AdrLinkTests.MarkdownFiles_RelativeAdrLinks_ResolveFromTheLinkingFile, for a file in docs/blogs/.
	static List<string> UnresolvedAdrLinks(string text, string root) =>
			[.. Regex.Matches(text, @"\]\((?<target>(?:[A-Za-z0-9._-]+/)*\d{4}-[A-Za-z0-9.-]+?\.md)[)#]").Select(m => m.Groups["target"].Value)
				.Where(target => target.Contains("adr/", StringComparison.Ordinal) && !File.Exists(Path.GetFullPath(Path.Join(root, "docs", "blogs", target))))];

	// check-blog-posts.sh's link check, outside code: each relative target must be a file read from docs/blogs/.
	static List<string> UnresolvedLinks(string text, string blogs) =>
			[.. Regex.Matches(Regex.Replace(text, @"\\[\\`]|(`+)(?!`).*?(?<!`)\1(?!`)", m => m.Groups[1].Success ? "" : m.Value), @"\]\(([^)\s]+)")
				.Select(m => m.Groups[1].Value.Split('#')[0])
				.Where(path => path.Length > 0 && !Regex.IsMatch(path, "^[A-Za-z][A-Za-z0-9+.-]*:")
					&& (path.StartsWith('/') || !File.Exists(Path.Join(blogs, path))))];
}
