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
	static readonly string Term = "sand" + "castle";

	// An ADR path that names no record, put together at run time, as AdrLinkTests reads this file too.
	static readonly string NoRecord = "docs/adr/" + "9999-no-such-record.md";

	// The repo's own config-pins.test.sh and check-blog-posts.sh, copied to where WritePost runs them under root.
	static void CopyPostChecks(string root)
	{
		foreach (var file in new[] { ReleasePost.EmailPinFile, ReleasePost.BlogCheckFile })
		{
			var target = Path.Join(root, file);
			Directory.CreateDirectory(Path.GetDirectoryName(target)!);
			File.Copy(global::Repo.Path(file), target);
		}
	}

	// PR 42, whose changed files and commits name the term.
	sealed class TermGitHub(string term) : IReleaseGitHub
	{
		readonly FakeGitHub inner = new();

		public JsonNode? Pull(long number) => inner.Pull(number);

		public string PullTitle(BigInteger number) => inner.PullTitle(number);

		public List<JsonNode?> Commits(long number) =>
		[
			new JsonObject { ["sha"] = "abcdef1234567", ["commit"] = new JsonObject { ["message"] = $"test: Exempt the .{term}/ fixture\n\nIts .{term}/x.sh row." } },
			new JsonObject { ["sha"] = "1234567abcdef", ["commit"] = new JsonObject { ["message"] = "feat(ui): Add theme tokens" } },
		];

		public List<JsonNode?> Files(long number) =>
		[
			new JsonObject { ["filename"] = "src/Web/Theme.cs", ["additions"] = 10, ["deletions"] = 2 },
			new JsonObject { ["filename"] = $"tests/fixture/dot-{term}/x.sh.fixture", ["additions"] = 1, ["deletions"] = 0 },
		];

		public List<JsonNode?> Releases() => inner.Releases();
	}

	static string WriteTermPost(string root, string? summary, StringWriter log)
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

	// Pins that can't run (exit 2, as for a git grep that fails) remove nothing and say so; check-blog-posts.sh then fails the post.
	[Fact]
	public void RedactTerms_PinsCannotRun_LeavesThePostAndWarns()
	{
		Write(Path.Join(tmp, ReleasePost.EmailPinFile), "exit 2\n");
		StringWriter log = new();
		var post = $"# T\n\nNames {Term}.\n";

		Assert.Equal(post, ReleasePost.RedactTerms(post, tmp, 42, log));
		Assert.Contains("::warning::config-pins.test.sh --terms-only couldn't run (exit 2), so no line of PR #42's post was removed; check-blog-posts.sh still checks it.",
				log.ToString());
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
}
