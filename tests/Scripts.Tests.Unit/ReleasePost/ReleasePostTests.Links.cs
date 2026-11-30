using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Baseline.Tests;

// A post sits in docs/blogs/, but the PR text it copies writes paths from the repo root (issue #51). RepoLinks rewrites each relative link
// check-blog-posts.sh reads, outside code, so it resolves from docs/blogs/, and keeps a docs/adr/NNNN-*.md path that names no record from
// matching AdrLinkTests' pattern, without changing what renders.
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
	// A path that names a record is left alone.
	[InlineData("See " + Adr + "0015-aspire-17.md.", "See " + Adr + "0015-aspire-17.md.")]
	// One that names none (an elided name, say) keeps its text, with entities for its slashes, which render the same.
	[InlineData("See " + Adr + "0004-...md.", "See docs&#47;adr&#47;0004-...md.")]
	public void RepoLinks_AdrPathInProse_MatchesNoMissingRecord(string text, string expected) =>
			Assert.Equal(expected, ReleasePost.RepoLinks(text, LinkRepo(), RepoUrl));

	[Theory]
	[InlineData("Run `" + Adr + "0004-...md` now.")]
	[InlineData("Run `[ADR](" + Adr + "0015-aspire-17.md)` now.")]
	[InlineData("[x](" + Adr + "9999-missing.md)")]
	public void RepoLinks_AdrPathOrLinkThatWouldFail_PassesAdrLinkTestsPatterns(string text)
	{
		var root = LinkRepo();
		var linked = ReleasePost.RepoLinks(text, root, RepoUrl);
		Assert.Empty(MissingAdrRecords(linked, root));
		Assert.Empty(UnresolvedAdrLinks(linked, root));
	}

	[Fact]
	public void RepoLinks_CodeSpanThatWouldFail_RendersItsTextAsCodeHtml()
	{
		var linked = ReleasePost.RepoLinks("Run `" + Adr + "0004-...md` now.", LinkRepo(), RepoUrl);
		Assert.Equal($"Run {ReleasePost.CodeHtml("" + Adr + "0004-...md")} now.", linked);
	}

	// What #31's and #40's descriptions held, which failed check-blog-posts.sh.
	const string BrokenLinksBody = "[ADR 0015](" + Adr + "0015-aspire-17.md) says so, and [the code](src/A.cs) does it.\n\n"
			+ "#30 merged a post that names an elided `" + Adr + "0004-...md`, and " + Adr + "0004-...md in prose too.";

	[Fact]
	public void WritePost_RepoRelativeLinksAndElidedAdrPaths_PassesTheBlogPostCheck()
	{
		var root = LinkRepo();
		var gh = new FakeGitHub();
		gh.Pulls[42]["body"] = BrokenLinksBody;
		ReleasePost.WritePost(gh, 42, "v1.2.3", root);
		var post = Directory.GetFiles(Path.Join(root, "docs", "blogs"), "*-pr-42-*.md").Single();
		var text = Read(post);
		Assert.Contains("[ADR 0015](../adr/0015-aspire-17.md)", text);
		Assert.Empty(MissingAdrRecords(text, root));
		Assert.Empty(UnresolvedAdrLinks(text, root));
		Assert.Empty(UnresolvedLinks(text, Path.Join(root, "docs", "blogs")));
	}

	[Fact]
	public async Task WritePost_RepoRelativeLinksAndElidedAdrPaths_PassesCheckBlogPostsSh()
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
