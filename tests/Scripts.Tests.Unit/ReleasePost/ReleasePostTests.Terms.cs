using System.Diagnostics;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Baseline.Tests;

// A post line that names a term the config pins forbid (#204). check-blog-posts.sh fails a post that names one, and the docs job then pushes
// none of the run's posts, so one PR's text held every post. check-pr-description.sh checks a PR's title, description and commit subjects
// while it's open, but not the files it changes, and a file's path can name a term the pins forbid in a file's text (#165's
// .../dot-<term>/x.sh.fixture). WritePost now removes each line of the post that names one, found by config-pins' own pins, and drops an AI
// summary that fails check-blog-posts.sh. The term is put together at run time, so this file holds none for the pins to find.
public sealed partial class ReleasePostTests
{
	internal static readonly string Term = "sand" + "castle";

	// An ADR path that names no record, put together at run time, as AdrLinkTests reads this file too.
	static readonly string NoRecord = "docs/adr/" + "9999-no-such-record.md";

	// The repo's own config-pins.test.sh and check-blog-posts.sh, copied to where WritePost runs them under root.
	internal static void CopyPostChecks(string root)
	{
		foreach (var file in new[] { ReleasePost.EmailPinFile, ReleasePost.BlogCheckFile })
		{
			var target = Path.Join(root, file);
			Directory.CreateDirectory(Path.GetDirectoryName(target)!);
			File.Copy(global::Repo.Path(file), target);
		}
	}

	// PR 42, whose changed files and commits name the term; or, with only the fixture given, one whose sole hit is that changed file's path,
	// as #165's; and with a title given, PR 42 under that title.
	sealed class TermGitHub(string term, string? title = null, string? fixture = null) : IReleaseGitHub
	{
		readonly FakeGitHub inner = new();

		public JsonNode? Pull(long number)
		{
			var pull = inner.Pull(number)!.DeepClone();
			if (title is not null)
				pull["title"] = title;
			return pull;
		}

		public string PullTitle(BigInteger number) => inner.PullTitle(number);

		public List<JsonNode?> Commits(long number) => fixture is not null
				? [new JsonObject { ["sha"] = "abcdef1234567", ["commit"] = new JsonObject { ["message"] = "test: Add the parity fixture" } }]
				:
				[
					new JsonObject { ["sha"] = "abcdef1234567", ["commit"] = new JsonObject { ["message"] = $"test: Exempt the .{term}/ fixture\n\nIts .{term}/x.sh row." } },
					new JsonObject { ["sha"] = "1234567abcdef", ["commit"] = new JsonObject { ["message"] = "feat(ui): Add theme tokens" } },
				];

		public List<JsonNode?> Files(long number) =>
		[
			new JsonObject { ["filename"] = "src/Web/Theme.cs", ["additions"] = 10, ["deletions"] = 2 },
			new JsonObject { ["filename"] = fixture ?? $"tests/fixture/dot-{term}/x.sh.fixture", ["additions"] = 1, ["deletions"] = 0 },
		];

		public List<JsonNode?> Releases() => inner.Releases();
	}

	// A repo under root that WritePost writes posts into, with the post checks it runs.
	internal static void MakeTermRepo(string root)
	{
		MakeRepo(root);
		CopyPostChecks(root);
	}

	internal static string WriteTermPost(string root, string? summary, StringWriter log)
	{
		Dictionary<long, string>? summaries = summary is null ? null : new() { [42] = summary };
		ReleasePost.WritePost(new TermGitHub(Term), 42, "v0.0.3", root, summaries, ReleasePost.DefaultModel, log);
		return PostText(root);
	}

	// check-blog-posts.sh's exit code over root, as the docs job runs it.
	static int CheckBlogPosts(string root)
	{
		using var run = Process.Start(new ProcessStartInfo("bash", [Path.Join(root, ReleasePost.BlogCheckFile), root])
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		})!;
		run.StandardOutput.ReadToEnd();
		run.StandardError.ReadToEnd();
		run.WaitForExit();
		return run.ExitCode;
	}

	[Fact]
	public void WritePost_AFileAndACommitNameAForbiddenTerm_WritesAPostThatPassesCheckBlogPosts()
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		StringWriter log = new();

		var post = WriteTermPost(tmp, null, log);

		Assert.Equal(0, CheckBlogPosts(tmp));
		Assert.DoesNotContain(Term, post, StringComparison.OrdinalIgnoreCase);
		Assert.Contains($"- {ReleasePost.RemovedLine}\n", post);
		Assert.Equal(2, Count(post, ReleasePost.RemovedLine));
		Assert.Contains("`src/Web/Theme.cs`", post);
		Assert.Contains("feat(ui): Add theme tokens", post);
		Assert.Contains("::warning::Removed 2 lines from PR #42's post: each names a term the config pins forbid.", log.ToString());
		Assert.DoesNotContain(Term, log.ToString(), StringComparison.OrdinalIgnoreCase);
		// The real pins' hit lists parse in full, so nothing is left unaccounted for.
		Assert.DoesNotContain("no line could be found", log.ToString());
	}

	[Fact]
	public void WritePost_ASummaryNamesAForbiddenTerm_DropsTheSummaryWithAWarning()
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		StringWriter log = new();

		var post = WriteTermPost(tmp, $"It exempts the {Term} fixture.", log);

		Assert.DoesNotContain("## Summary", post);
		Assert.Contains("No AI summary.", post);
		Assert.Contains("::warning::PR #42's AI summary fails check-blog-posts.sh once written; writing the post without it.", log.ToString());
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	// Not only a term: a summary that fails any of the post checks, here an ADR path that names no record, is dropped.
	[Fact]
	public void WritePost_ASummaryNamesNoADRRecord_DropsTheSummary()
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		StringWriter log = new();

		var post = WriteTermPost(tmp, $"See {NoRecord} for why.", log);

		Assert.DoesNotContain("## Summary", post);
		Assert.Contains("::warning::PR #42's AI summary fails check-blog-posts.sh once written", log.ToString());
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	[Fact]
	public void WritePost_ASummaryThatPasses_KeepsIt()
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		StringWriter log = new();

		var post = WriteTermPost(tmp, "It adds a theme.", log);

		Assert.Contains("## Summary\n\nIt adds a theme.\n", post);
		Assert.DoesNotContain("AI summary", log.ToString());
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	// A root without the checks (the parity cases' trees, most tests' folders) writes the post as rendered and says nothing.
	[Fact]
	public void WritePost_NoChecksUnderRoot_WritesThePostAsRendered()
	{
		MakeRepo(tmp);
		StringWriter log = new();

		var post = WriteTermPost(tmp, null, log);

		Assert.Contains($"dot-{Term}/x.sh.fixture", post);
		Assert.Contains($"test: Exempt the .{Term}/ fixture", post);
		Assert.DoesNotContain(ReleasePost.RemovedLine, post);
		Assert.DoesNotContain("::warning::", log.ToString());
		Assert.DoesNotContain("Removed", log.ToString());
	}

	// With only config-pins.test.sh under root, as the email tests' folders have it, the summary is kept unchecked and the lines still go.
	[Fact]
	public void WritePost_NoBlogCheckUnderRoot_KeepsTheSummaryAndRemovesTheLines()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		StringWriter log = new();

		var post = WriteTermPost(tmp, $"See {NoRecord} for why.", log);

		Assert.Contains("## Summary", post);
		Assert.DoesNotContain(Term, post, StringComparison.OrdinalIgnoreCase);
		Assert.DoesNotContain("AI summary", log.ToString());
		Assert.Contains("::warning::Removed 2 lines from PR #42's post", log.ToString());
	}

	// The pins' exit code read as check-blog-posts.sh reads it (River's final review of #206). Only exit 1 with a FAIL line is a term hit, and
	// only then is a line removed. Exit 0 is no hit, with or without a FAIL line. Any other exit, and 1 without a FAIL line, means the pins
	// couldn't run (exit 2 with a FAIL per pin is a git grep that fails): nothing is removed and the warning names the exit; check-blog-posts.sh
	// then fails the post. The stub's hit list names line 2 and a line the post doesn't have, which is skipped. Its scratch repo is deleted.
	[Theory]
	[InlineData(0, false)]
	[InlineData(0, true)]
	[InlineData(1, false)]
	[InlineData(1, true)]
	[InlineData(2, false)]
	[InlineData(2, true)]
	[InlineData(3, true)]
	[InlineData(127, false)]
	[InlineData(128, true)]
	public void RedactTerms_ThePinsExitCode_RemovesALineOnlyOnExit1WithAFailLine(int code, bool failLine)
	{
		var record = Path.Join(tmp, "pins-scratch");
		Write(Path.Join(tmp, ReleasePost.EmailPinFile),
				$"printf '%s' \"$2\" > '{record}'\n{(failLine ? "echo 'FAIL - stub pin'\n" : "")}echo '     named in: docs/blogs/2.md docs/blogs/99.md'\nexit {code}\n");
		StringWriter log = new();
		var post = "# T\n\nNames it.\n";

		var redacted = ReleasePost.RedactTerms(post, tmp, 42, log);

		if (code == 1 && failLine)
		{
			Assert.Equal($"# T\n\n{ReleasePost.RemovedLine}\n", redacted);
			Assert.Equal("::warning::Removed 1 line from PR #42's post: each names a term the config pins forbid.\n", log.ToString());
		}
		else if (code == 0)
		{
			Assert.Equal(post, redacted);
			Assert.Equal("", log.ToString());
		}
		else
		{
			Assert.Equal(post, redacted);
			Assert.Equal($"::warning::config-pins.test.sh --terms-only couldn't run (exit {code}), so no line of PR #42's post was removed; check-blog-posts.sh still checks it.\n",
					log.ToString());
		}
		var scratch = Read(record);
		Assert.Contains("release-post-terms.", scratch);
		Assert.False(Directory.Exists(scratch), scratch);
	}

	// The front matter is the lines between its two "---" delimiters, not the delimiters themselves. No real pin names "---", so a stub's hit
	// list names both: each gets the plain note, not the YAML comment a front matter line with no key gets.
	[Fact]
	public void RedactTerms_AHitOnAFrontMatterDelimiter_GetsThePlainReplacement()
	{
		Write(Path.Join(tmp, ReleasePost.EmailPinFile), "echo 'FAIL - stub pin'\necho '     named in: docs/blogs/0.md docs/blogs/2.md'\nexit 1\n");
		var post = "---\npost_title: \"T\"\n---\n# T\n";

		Assert.Equal($"{ReleasePost.RemovedLine}\npost_title: \"T\"\n{ReleasePost.RemovedLine}\n# T\n", ReleasePost.RedactTerms(post, tmp, 42, TextWriter.Null));
	}

	// A front matter line with no key of its own (a list item under a key) becomes a YAML comment, so the front matter still parses.
	[Fact]
	public void RedactTerms_AFrontMatterLineWithNoKey_BecomesAComment()
	{
		CopyPostChecks(tmp);
		var post = $"---\npost_title: \"T\"\ntags:\n  - {Term}\n---\n# T\n";

		Assert.Equal($"---\npost_title: \"T\"\ntags:\n# {ReleasePost.RemovedLine}\n---\n# T\n", ReleasePost.RedactTerms(post, tmp, 42, TextWriter.Null));
	}

	// Each removed line keeps what holds the post's structure: a front matter key, a fence and its info string's place, the list, quote and
	// heading markers before it. A line that names no term is left as it was.
	[Fact]
	public void RedactTerms_LinesNamingATerm_KeepTheirStructure()
	{
		CopyPostChecks(tmp);
		var removed = ReleasePost.RemovedLine;
		var post = string.Join("\n", (string[])
		[
			"---",
			$"post_title: \"Drop {Term}\"",
			"author1: mpaulosky",
			"---",
			$"# Drop {Term}",
			"",
			$"> - Quoted {Term} item",
			$"   2. Numbered .{Term}/ item",
			$"```{Term}",
			$"code {Term}",
			"```",
			$"| a | {Term} |",
			"Plain line.",
			"",
		]);

		var redacted = ReleasePost.RedactTerms(post, tmp, 42, TextWriter.Null);

		Assert.Equal(string.Join("\n", (string[])
		[
			"---",
			$"post_title: \"{removed}\"",
			"author1: mpaulosky",
			"---",
			$"# {removed}",
			"",
			$"> - {removed}",
			$"   2. {removed}",
			$"```{removed}",
			removed,
			"```",
			removed,
			"Plain line.",
			"",
		]), redacted);
	}

	[Fact]
	public void RedactTerms_NoLineNamesATerm_ReturnsThePostAndLogsNothing()
	{
		CopyPostChecks(tmp);
		StringWriter log = new();
		var post = "# T\n\n- `src/Web/Theme.cs` (+1 / -0)\n";

		Assert.Equal(post, ReleasePost.RedactTerms(post, tmp, 42, log));
		Assert.Equal("", log.ToString());
	}

	// A title that names a term (#206 round 1). It is in the post's title lines, its file name and its row in docs/blogs/README.md, which
	// check-blog-posts.sh reads too, so removing the post's lines alone still failed the run. The post, its row and its file name use the
	// neutral title "PR #<n>" instead, and check-blog-posts.sh passes over the whole of docs/blogs.
	// The second title names none as given, but the row's sanitized title drops its HTML comment and so names one.
	[Theory]
	[InlineData("")]
	[InlineData("<!-- x -->")]
	public void WritePost_TheTitleNamesAForbiddenTerm_UsesANeutralTitleEverywhere(string split)
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		StringWriter log = new();
		var named = Term[..4] + split + Term[4..];

		var (_, titleLine) = ReleasePost.WritePost(new TermGitHub(Term, title: $"chore: Drop the {named} label"), 42, "v0.0.3", tmp, null,
				ReleasePost.DefaultModel, log);

		Assert.Equal("PR #42", titleLine);
		var blogs = Path.Join(tmp, "docs", "blogs");
		var post = Read(Path.Join(blogs, "2026-09-24-pr-42-pr-42.md"));
		Assert.Contains("post_title: \"PR #42\"", post);
		Assert.Contains("\n# PR #42\n", post);
		var index = Read(Path.Join(blogs, "README.md"));
		Assert.Contains("| 2026-09-24 | [PR #42](2026-09-24-pr-42-pr-42.md) | release,automation |", index);
		foreach (var file in Directory.EnumerateFiles(blogs))
		{
			Assert.DoesNotContain(Term, Path.GetFileName(file), StringComparison.OrdinalIgnoreCase);
			Assert.DoesNotContain(Term, Read(file), StringComparison.OrdinalIgnoreCase);
		}
		Assert.Contains("::warning::PR #42's title names a term the config pins forbid; its post, file name and blog index row use \"PR #42\" instead.",
				log.ToString());
		Assert.DoesNotContain(Term, log.ToString(), StringComparison.OrdinalIgnoreCase);
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	// The other way round: a title that names a term only inside an HTML comment. The row's sanitized title drops the comment, and the file
	// name's slug turns "_" into "-", so neither names it, but post_title holds the title as given. The title as given is checked too, so the
	// post still takes the neutral title rather than lose its post_title line.
	[Fact]
	public void WritePost_TheTitleNamesATermOnlyInAComment_UsesANeutralTitle()
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		StringWriter log = new();
		var term = "check" + "_owned_files";

		var (_, titleLine) = ReleasePost.WritePost(new TermGitHub(Term, title: $"chore: Drop the <!-- {term} --> note"), 42, "v0.0.3", tmp, null,
				ReleasePost.DefaultModel, log);

		Assert.Equal("PR #42", titleLine);
		var post = Read(Path.Join(tmp, "docs", "blogs", "2026-09-24-pr-42-pr-42.md"));
		Assert.Contains("post_title: \"PR #42\"", post);
		Assert.DoesNotContain(term, post);
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	// A title that names none keeps its own post name and row.
	[Fact]
	public void WritePost_TheTitleNamesNoTerm_KeepsIt()
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		StringWriter log = new();

		var (_, titleLine) = ReleasePost.WritePost(new TermGitHub(Term), 42, "v0.0.3", tmp, null, ReleasePost.DefaultModel, log);

		Assert.Equal("feat(ui): Add the \"dark\" theme", titleLine);
		Assert.Contains("# feat(ui): Add the \"dark\" theme\n", PostText(tmp));
		Assert.DoesNotContain("title names a term", log.ToString());
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	// #165's real case: its only hit is a changed file's path, the parity fixture's. Only that line goes.
	[Fact]
	public void WritePost_Pr165sFixturePath_RemovesOnlyThatLine()
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		StringWriter log = new();
		var fixture = ".github/scripts/parity/check_gh_repo/024-check-repo-only-walks-scripts-github-ci-and-skills/fixture/dot-" + Term + "/x.sh.fixture";

		ReleasePost.WritePost(new TermGitHub(Term, fixture: fixture), 42, "v0.0.3", tmp, null, ReleasePost.DefaultModel, log);
		var post = PostText(tmp);

		Assert.Equal(1, Count(post, ReleasePost.RemovedLine));
		Assert.Contains($"- {ReleasePost.RemovedLine}\n", post);
		Assert.Contains("`src/Web/Theme.cs`", post);
		Assert.Contains("test: Add the parity fixture", post);
		Assert.DoesNotContain(Term, post, StringComparison.OrdinalIgnoreCase);
		Assert.Contains("::warning::Removed 1 line from PR #42's post: each names a term the config pins forbid.", log.ToString());
		Assert.DoesNotContain("no line could be found", log.ToString());
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	// A line that starts with a backtick run but has a backtick after it isn't a fence: a backtick info string can't hold one, so it reads as a
	// code span in a paragraph. Keeping its marker would open a fence nothing closes, and the rest of the post would render as code. Only a
	// line check-blog-posts.sh reads as a fence keeps its marker.
	[Fact]
	public void RedactTerms_ABacktickRunThatIsNoFence_GetsThePlainReplacement()
	{
		CopyPostChecks(tmp);
		var removed = ReleasePost.RemovedLine;
		var post = $"Intro.\n```js `{Term}`\n[x](y.md)\n~~~js `{Term}`\nc\n~~~\n```` x\n{Term}\n````\nEnd.\n";

		Assert.Equal($"Intro.\n{removed}\n[x](y.md)\n~~~{removed}\nc\n~~~\n```` x\n{removed}\n````\nEnd.\n",
				ReleasePost.RedactTerms(post, tmp, 42, TextWriter.Null));
	}

	// Simon's round-1 probe: the summary check links docs/blogs' entries, so a summary that links a sibling post passes and is kept.
	[Fact]
	public void WritePost_ASummaryLinksAnotherPost_KeepsIt()
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		Write(Path.Join(tmp, "docs", "blogs", "2026-01-01-pr-1-x.md"), "# X\n");
		StringWriter log = new();

		var post = WriteTermPost(tmp, "See [the earlier post](2026-01-01-pr-1-x.md).", log);

		Assert.Contains("## Summary", post);
		Assert.Contains("(2026-01-01-pr-1-x.md)", post);
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	// A summary RedactSummary has already dropped (here one that still holds an address once sanitized) isn't checked again: the post is
	// written without it, after RedactSummary's warning alone.
	[Fact]
	public void WritePost_ASummaryRedactSummaryDrops_IsNotCheckedAgain()
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		StringWriter log = new();

		var post = WriteTermPost(tmp, "> A note on `x\n\n`someone@`mail" + "." + "example.co.uk for access.", log);

		Assert.DoesNotContain("## Summary", post);
		Assert.Contains("::warning::The AI summary still holds an email address once sanitized; writing the post without it.", log.ToString());
		Assert.DoesNotContain("fails check-blog-posts.sh", log.ToString());
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	// The summary check's own post is docs/blogs/ai-summary-check.md in a scratch root whose entries link root's (River's final review of
	// #206). When root holds an entry of that name, its link is deleted before the summary is written, so the summary never goes through it
	// into root or wherever a symlink there points, and the summary still passes. Root's entry is left as it was.
	[Theory]
	[InlineData("file")]
	[InlineData("symlink")]
	[InlineData("dangling symlink")]
	[InlineData("directory")]
	public void WritePost_RootHoldsTheSummaryChecksPostName_LeavesItAndKeepsTheSummary(string kind)
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		var entry = Path.Join(tmp, "docs", "blogs", "ai-summary-check.md");
		var target = Path.Join(tmp, "outside", "real.md");
		Directory.CreateDirectory(Path.GetDirectoryName(target)!);
		switch (kind)
		{
			case "file":
				Write(entry, "# Kept\n");
				break;
			case "symlink":
				Write(target, "# Kept\n");
				File.CreateSymbolicLink(entry, target);
				break;
			case "dangling symlink":
				File.CreateSymbolicLink(entry, target);
				break;
			default:
				Directory.CreateDirectory(entry);
				break;
		}
		StringWriter log = new();

		var post = WriteTermPost(tmp, "It adds a theme.", log);

		Assert.Contains("## Summary\n\nIt adds a theme.\n", post);
		Assert.DoesNotContain("AI summary", log.ToString());
		switch (kind)
		{
			case "file":
				Assert.Equal("# Kept\n", Read(entry));
				break;
			case "symlink":
				Assert.Equal(target, new FileInfo(entry).LinkTarget);
				Assert.Equal("# Kept\n", Read(target));
				break;
			case "dangling symlink":
				Assert.Equal(target, new FileInfo(entry).LinkTarget);
				Assert.False(File.Exists(target));
				break;
			default:
				Assert.True(Directory.Exists(entry));
				Assert.Empty(Directory.EnumerateFileSystemEntries(entry));
				break;
		}
	}

	// A root with no docs/ or no docs/blogs/ yet (a repo's first post) links what it has, and the summary still passes.
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void SummaryPassesPostChecks_RootHasNoBlogsFolder_Passes(bool docs)
	{
		CopyPostChecks(tmp);
		if (docs)
			Directory.CreateDirectory(Path.Join(tmp, "docs"));
		StringWriter log = new();

		Assert.True(ReleasePost.SummaryPassesPostChecks("It adds a theme.", tmp, 42, log));
		Assert.Equal("", log.ToString());
	}

	// With a stub check-blog-posts.sh: it runs over a scratch root that links root's entries but not its .git, and holds the summary's own
	// post; the scratch is deleted after; its exit decides, and a failure says so.
	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	public void SummaryPassesPostChecks_TheCheck_RunsOverAScratchRootWithoutGitAndDeletesIt(int code)
	{
		var record = Path.Join(tmp, "check-scratch");
		Write(Path.Join(tmp, ReleasePost.BlogCheckFile),
				$"{{ printf '%s\\n' \"$1\"; [[ -e $1/.git ]] && echo .git; ls \"$1\" \"$1/docs/blogs\"; }} > '{record}'\nexit {code}\n");
		Directory.CreateDirectory(Path.Join(tmp, ".git"));
		Write(Path.Join(tmp, "docs", "blogs", "2026-01-01-pr-1-x.md"), "# X\n");
		StringWriter log = new();

		Assert.Equal(code == 0, ReleasePost.SummaryPassesPostChecks("It adds a theme.", tmp, 42, log));

		Assert.Equal(code == 0 ? "" : "::warning::PR #42's AI summary fails check-blog-posts.sh once written; writing the post without it.\n", log.ToString());
		var lines = Read(record).Split('\n');
		Assert.Contains("release-post-summary.", lines[0]);
		Assert.False(Directory.Exists(lines[0]), lines[0]);
		Assert.DoesNotContain(".git", lines);
		Assert.Contains("ai-summary-check.md", lines);
		Assert.Contains("2026-01-01-pr-1-x.md", lines);
	}

	// An entry the scratch root can't link (a folder it can't list) drops the summary after a warning, and doesn't throw.
	[Fact]
	public void SummaryPassesPostChecks_AFolderItCannotList_FailsWithAWarning()
	{
		if (OperatingSystem.IsWindows())
		{
			Assert.Skip("the folder is made unlistable with Unix permissions");
			return;
		}
		CopyPostChecks(tmp);
		var blogs = Path.Join(tmp, "docs", "blogs");
		Directory.CreateDirectory(blogs);
		File.SetUnixFileMode(blogs, UnixFileMode.None);
		try
		{
			// Root, as in a container, lists a folder whatever its mode, so there is nothing for the scratch root to fail on.
			if (Listable(blogs))
			{
				Assert.Skip("the folder is still listable after chmod 000 (the tests run as root)");
				return;
			}
			StringWriter log = new();

			Assert.False(ReleasePost.SummaryPassesPostChecks("It adds a theme.", tmp, 42, log));
			Assert.Equal("::warning::PR #42's AI summary fails check-blog-posts.sh once written; writing the post without it.\n", log.ToString());
		}
		finally
		{
			File.SetUnixFileMode(blogs, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		}
	}

	// Whether this process can still list folder: a probe, since what a mode denies depends on who runs the tests, not on a user name.
	static bool Listable(string folder)
	{
		try
		{
			_ = Directory.EnumerateFileSystemEntries(folder).ToList();
			return true;
		}
		catch (UnauthorizedAccessException)
		{
			return false;
		}
	}

	// A hit list entry too big for an int (no line the post has) is skipped like any line the post doesn't have; the others still go.
	[Fact]
	public void RedactTerms_AHitThatWontParse_IsSkippedAndTheOthersRemoved()
	{
		Write(Path.Join(tmp, ReleasePost.EmailPinFile),
				"echo 'FAIL - stub pin'\necho '     named in: docs/blogs/99999999999.md docs/blogs/2.md'\nexit 1\n");
		StringWriter log = new();

		Assert.Equal($"# T\n\n{ReleasePost.RemovedLine}\n", ReleasePost.RedactTerms("# T\n\nNames it.\n", tmp, 42, log));
		Assert.Equal("::warning::Removed 1 line from PR #42's post: each names a term the config pins forbid.\n", log.ToString());
	}

	// What RedactTerms logs when the pins failed but their hit lists don't account for every hit (Claude's review of #206 at 79acf8d).
	const string MissWarning = "::warning::config-pins.test.sh --terms-only named a term in PR #42's post that no line could be found for, "
			+ "so it was left in; check-blog-posts.sh still checks it.\n";

	const string RemovedOne = "::warning::Removed 1 line from PR #42's post: each names a term the config pins forbid.\n";
	const string RemovedTwo = "::warning::Removed 2 lines from PR #42's post: each names a term the config pins forbid.\n";

	// Each way the pins' output can disagree with what TermLines parses. config-pins.test.sh prints a failing pin's hit list as
	// "     named in: " or "     matched in: " and git grep -l's paths, joined by single spaces, on the line before its "FAIL - " line; the
	// scratch repo holds only docs/blogs/<n>.md, so every path it prints is one of those. Nothing else is parsed: a FAIL with no hit list, a
	// hit list with no path or with a path in another form, and fewer hit lists than FAIL lines each warn, without quoting any of the output,
	// and the lines that did parse are still removed. A hit list that parses in full, in either order or either word, warns of nothing.
	[Theory]
	// No hit at all: no hit list, an empty one, or one whose path is in another form.
	[InlineData("echo 'FAIL - a'", "# T\n\nNames it.\n", "", true)]
	[InlineData("echo '     named in: '; echo 'FAIL - a'", "# T\n\nNames it.\n", "", true)]
	[InlineData("echo '     named in: ./docs/blogs/2.md'; echo 'FAIL - a'", "# T\n\nNames it.\n", "", true)]
	[InlineData("echo '     named in: docs/blogs/2.md,'; echo 'FAIL - a'", "# T\n\nNames it.\n", "", true)]
	[InlineData("echo '     named in: docs/bl'; echo 'FAIL - a'", "# T\n\nNames it.\n", "", true)]
	[InlineData("echo '     named in:docs/blogs/2.md'; echo 'FAIL - a'", "# T\n\nNames it.\n", "", true)]
	[InlineData("echo '    named in: docs/blogs/2.md'; echo 'FAIL - a'", "# T\n\nNames it.\n", "", true)]
	[InlineData("echo '     found in: docs/blogs/2.md'; echo 'FAIL - a'", "# T\n\nNames it.\n", "", true)]
	// Some hits: the paths that parse go, and the rest warn.
	[InlineData("echo '     named in: docs/blogs/0.md ./docs/blogs/2.md'; echo 'FAIL - a'", "# R\n\nNames it.\n", RemovedOne, true)]
	[InlineData("echo '     named in: docs/blogs/0.md docs/blogs/2.md,'; echo 'FAIL - a'", "# R\n\nNames it.\n", RemovedOne, true)]
	[InlineData("echo '     named in: docs/blogs/0.md docs/bl'; echo 'FAIL - a'", "# R\n\nNames it.\n", RemovedOne, true)]
	// Several FAIL blocks: one with no hit list, one whose hit list won't parse, and two that parse in full.
	[InlineData("echo '     named in: docs/blogs/2.md'; echo 'FAIL - a'; echo 'FAIL - b'", "# T\n\nR\n", RemovedOne, true)]
	[InlineData("echo 'FAIL - a'; echo '     named in: docs/blogs/2.md'; echo 'FAIL - b'", "# T\n\nR\n", RemovedOne, true)]
	[InlineData("echo '     named in: docs/blogs/2.md'; echo 'FAIL - a'; echo '     matched in: docs/2.md'; echo 'FAIL - b'", "# T\n\nR\n", RemovedOne, true)]
	[InlineData("echo '     named in: docs/blogs/0.md'; echo 'FAIL - a'; echo '     matched in: docs/blogs/2.md'; echo 'FAIL - b'", "# R\n\nR\n", RemovedTwo, false)]
	[InlineData("echo 'FAIL - a'; echo '     matched in: docs/blogs/0.md docs/blogs/2.md'", "# R\n\nR\n", RemovedTwo, false)]
	// Only a line that starts with "FAIL - " is a FAIL line, as check-blog-posts.sh reads them; a pin that passes may name one in its text.
	[InlineData("echo '     named in: docs/blogs/2.md'; echo 'FAIL - a'; echo 'ok   - b, not FAIL - c'", "# T\n\nR\n", RemovedOne, false)]
	public void RedactTerms_AHitListThatDoesNotParse_WarnsAndRemovesTheLinesThatDo(string pins, string expected, string removedLog, bool missed)
	{
		Write(Path.Join(tmp, ReleasePost.EmailPinFile), $"{pins}\nexit 1\n");
		StringWriter log = new();

		var redacted = ReleasePost.RedactTerms("# T\n\nNames it.\n", tmp, 42, log);

		Assert.Equal(expected.Replace("R", ReleasePost.RemovedLine, StringComparison.Ordinal), redacted);
		Assert.Equal(removedLog + (missed ? MissWarning : ""), log.ToString());
	}

	// The same for the title: a FAIL with no hit list that parses means the title or its row names a term, so the neutral title is used.
	[Fact]
	public void WritePost_TheTitlesPinsFailWithNoHitThatParses_UsesANeutralTitle()
	{
		MakeRepo(tmp);
		Write(Path.Join(tmp, ReleasePost.EmailPinFile), "echo 'FAIL - a'\nexit 1\n");
		StringWriter log = new();

		var (_, titleLine) = ReleasePost.WritePost(new TermGitHub(Term), 42, "v0.0.3", tmp, null, ReleasePost.DefaultModel, log);

		Assert.Equal("PR #42", titleLine);
		Assert.Contains("::warning::PR #42's title names a term the config pins forbid", log.ToString());
		Assert.Contains(MissWarning, log.ToString());
	}

	// A scratch folder that can't be deleted after the pins ran (here the stub deletes it first, so the delete finds nothing) doesn't throw,
	// and the pins' answer still stands.
	[Fact]
	public void RedactTerms_TheScratchCantBeDeleted_KeepsThePinsAnswer()
	{
		Write(Path.Join(tmp, ReleasePost.EmailPinFile),
				"rm -rf \"$2\"\necho 'FAIL - stub pin'\necho '     named in: docs/blogs/2.md'\nexit 1\n");
		StringWriter log = new();

		Assert.Equal($"# T\n\n{ReleasePost.RemovedLine}\n", ReleasePost.RedactTerms("# T\n\nNames it.\n", tmp, 42, log));
		Assert.Equal("::warning::Removed 1 line from PR #42's post: each names a term the config pins forbid.\n", log.ToString());
	}

	// The same for the summary's scratch root: the check's exit still decides, and only a failing one warns.
	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	public void SummaryPassesPostChecks_TheScratchCantBeDeleted_KeepsTheChecksAnswer(int code)
	{
		Write(Path.Join(tmp, ReleasePost.BlogCheckFile), $"rm -rf \"$1\"\nexit {code}\n");
		StringWriter log = new();

		Assert.Equal(code == 0, ReleasePost.SummaryPassesPostChecks("It adds a theme.", tmp, 42, log));
		Assert.Equal(code == 0 ? "" : "::warning::PR #42's AI summary fails check-blog-posts.sh once written; writing the post without it.\n", log.ToString());
	}
}
