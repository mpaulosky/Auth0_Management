using System.Text.RegularExpressions;

namespace Baseline.Tests;

// A summary that spells a forbidden term in pieces (#204, Claude's review of #206 at b6a68fb). check-blog-posts.sh reads the post as written,
// but the card in docs/index.html reads the summary as plain text (PostExcerpt, PlainText), which drops emphasis, code spans, backslash
// escapes and links and decodes entities, so a term the written summary doesn't hold can be put together there, and the term pins scan every
// tracked file, docs/index.html included. Each case writes the pieces with one markup trick; whatever the trick, neither the post nor the
// landing page may hold the term, and the post still passes check-blog-posts.sh. The pieces are put together at run time ("§1", "§2"), so
// this file holds no term for the pins to find.
public sealed partial class ReleasePostTests
{
	// Three of the pins' terms, as config-pins.test.sh matches them, in the pieces a case writes: the D4 term (matched in any case), the old
	// gate script's name and the D4 term's hand-over phrase. Each pattern is put together at run time, as the term is.
	static readonly (string First, string Second, Regex Pin)[] SplitTerms =
	[
		("sand", "castle", new Regex("(?i)" + "sand" + "castle")),
		("gate", "sh", new Regex(@"(?<![\w-])gate\." + @"sh(?!\w)")),
		("hand", "back", new Regex(@"(?i)\bhand(ed)?[- ]?" + "back")),
	];

	[Theory]
	// Emphasis.
	[InlineData(0, "§1**§2**")]
	[InlineData(0, "**§1**§2")]
	[InlineData(0, "§1*§2*")]
	[InlineData(0, "*§1*§2")]
	[InlineData(0, "§1***§2***")]
	[InlineData(0, "§1__§2__")]
	[InlineData(0, "__§1__§2")]
	[InlineData(0, "§1~~§2~~")]
	[InlineData(0, "SAND**CASTLE**")]
	// Code spans.
	[InlineData(0, "§1`§2`")]
	[InlineData(0, "`§1`§2")]
	[InlineData(0, "§1``§2``")]
	// Backslash escapes.
	[InlineData(1, @"§1\.§2")]
	[InlineData(2, @"§1\-§2")]
	// Entities: decimal, hex in either case, padded, and named.
	[InlineData(0, "§1&#99;astle")]
	[InlineData(0, "§1&#x63;astle")]
	[InlineData(0, "§1&#X63;astle")]
	[InlineData(0, "§1&#0099;astle")]
	[InlineData(1, "§1&period;§2")]
	[InlineData(2, "§1&hyphen;§2")]
	[InlineData(2, "§1&dash;§2")]
	// Links, images and autolinks.
	[InlineData(0, "[§1](https://example.com)§2")]
	[InlineData(0, "§1[§2](https://example.com)")]
	[InlineData(0, "![§1](https://example.com/x.png)§2")]
	[InlineData(0, "<https://example.com/§1>§2")]
	[InlineData(0, "[§1][r]§2\n\n[r]: https://example.com")]
	// Comments and HTML tags.
	[InlineData(0, "§1<!-- -->§2")]
	[InlineData(0, "<!-- x -->§1<!-- -->§2")]
	[InlineData(0, "§1<code>§2</code>")]
	[InlineData(0, "§1<b>§2</b>")]
	[InlineData(0, "§1<span></span>§2")]
	[InlineData(0, "§1&lt;!-- --&gt;§2")]
	// Line breaks.
	[InlineData(0, "§1\n§2")]
	[InlineData(0, "§1  \n§2")]
	[InlineData(0, "§1\\\n§2")]
	[InlineData(0, "§1<br>§2")]
	[InlineData(0, "- §1\n- §2")]
	// Tricks combined.
	[InlineData(0, "§1**&#99;**astle")]
	[InlineData(0, "§1`&#99;`astle")]
	// A later paragraph, which the card doesn't show: no published file joins it, so the summary is kept.
	[InlineData(0, "a theme.\n\nIt names §1**§2**")]
	public void Run_ASummarySpellsATermInPieces_PublishesItNowhere(int term, string pieces)
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		var (first, second, pin) = SplitTerms[term];
		var summary = $"It adds a theme for {pieces.Replace("§1", first, StringComparison.Ordinal).Replace("§2", second, StringComparison.Ordinal)}.";

		Run(tmp, summary: summary);
		var post = PostText(tmp);
		var index = Read(Path.Join(tmp, "docs", "index.html"));

		Assert.DoesNotMatch(pin, post);
		Assert.DoesNotMatch(pin, index);
		Assert.DoesNotMatch(pin, System.Net.WebUtility.HtmlDecode(index));
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	// A summary whose post or card holds the term is left out of both, after the check's warning, which names neither the summary nor the
	// term. The card joins emphasis and an entity; the post joins a comment, which SanitizeMarkdown drops; and a later paragraph, which the
	// card doesn't show, is in the post as written, so each of the two is checked.
	[Theory]
	[InlineData("§1**§2**")]
	[InlineData("§1<!-- -->§2")]
	[InlineData("§1&#99;astle")]
	[InlineData("a theme.\n\nIt names §1§2")]
	public void Run_ASummaryWhosePostOrCardJoinsATerm_IsDroppedWithAWarning(string pieces)
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		var summary = $"It adds a theme for {pieces.Replace("§1", "sand", StringComparison.Ordinal).Replace("§2", "castle", StringComparison.Ordinal)}.";

		var output = Run(tmp, summary: summary);
		var post = PostText(tmp);

		Assert.DoesNotContain("## Summary", post);
		Assert.Contains("No AI summary.", post);
		Assert.Contains("::warning::PR #42's AI summary fails check-blog-posts.sh once written; writing the post without it.", output);
		Assert.DoesNotMatch(SplitTerms[0].Pin, output);
		Assert.DoesNotContain("It adds a theme for", output);
	}

	// No markup at all: the card cuts a summary longer than ExcerptLength, and a cut with no space before it ends mid-word, so a word that
	// only starts with a term ends the card with it. The post doesn't hold the term, but the card does, so the summary is dropped.
	[Fact]
	public void Run_TheCardsCutEndsAWordOnATerm_DropsTheSummary()
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		var summary = new string('x', ReleasePost.ExcerptLength - 9) + "/gate." + "shell and more.";
		Assert.Equal(ReleasePost.ExcerptLength - 1, Index(summary, "shell") + 2);

		var output = Run(tmp, summary: summary);
		var post = PostText(tmp);

		Assert.DoesNotContain("## Summary", post);
		Assert.Contains("::warning::PR #42's AI summary fails check-blog-posts.sh once written; writing the post without it.", output);
		Assert.DoesNotMatch(SplitTerms[1].Pin, Read(Path.Join(tmp, "docs", "index.html")));
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	// Markup that joins no term costs the summary nothing: every reading passes, so the post and its card keep it.
	[Theory]
	[InlineData("It adds **a** theme.", "It adds a theme.")]
	[InlineData("It adds `Theme.cs` and &amp; [docs](https://example.com).", "It adds Theme.cs and &amp; docs.")]
	[InlineData("It adds a <!-- note --> theme.", "It adds a theme.")]
	// A reading that is only "---": checked under a heading, it opens no front matter that never closes.
	[InlineData("\\---", "---")]
	public void Run_ASummaryWhoseReadingsJoinNoTerm_IsKept(string summary, string card)
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);

		var output = Run(tmp, summary: summary);
		var post = PostText(tmp);
		var index = Read(Path.Join(tmp, "docs", "index.html"));

		Assert.Contains("## Summary", post);
		Assert.Contains($"<p class=\"post-excerpt\">{card}</p>", index);
		Assert.DoesNotContain("AI summary", output);
		Assert.Equal(0, CheckBlogPosts(tmp));
	}

	// The card's scratch post, like the summary's own, never goes through an entry of root's that has its name: the link is deleted first,
	// so a symlink in root to a file outside it is left pointing at nothing, and the summary is kept.
	[Fact]
	public void WritePost_RootHoldsTheCardsPostName_LeavesItAndKeepsTheSummary()
	{
		MakeRepo(tmp);
		CopyPostChecks(tmp);
		var entry = Path.Join(tmp, "docs", "blogs", "ai-summary-check-card.md");
		var target = Path.Join(tmp, "outside", "real.md");
		Directory.CreateDirectory(Path.GetDirectoryName(target)!);
		File.CreateSymbolicLink(entry, target);
		StringWriter log = new();

		var post = WriteTermPost(tmp, "It adds a theme.", log);

		Assert.Contains("## Summary\n\nIt adds a theme.\n", post);
		Assert.DoesNotContain("AI summary", log.ToString());
		Assert.Equal(target, new FileInfo(entry).LinkTarget);
		Assert.False(File.Exists(target));
	}
}
