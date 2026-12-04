using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Baseline.Tests;

// Q38 outside a code span (#226): #222 wrote a code span that names a /home/<name> path as <code>, and a path in the PR text's prose, in one
// of its code blocks, in the AI summary or in the PR's title was still copied into the post as written, which then failed the pin after the
// source PR had merged. The generator now writes each one so the file holds no path: prose with the path's second slash as an entity and a
// code block as <pre><code> with every symbol an entity, which render the same text; a URL, bare or between "<" and ">", with the path's
// "h" percent-encoded, which is the same URL shown as encoded; and a title as "PR #<n>". Each path is put together at run time, so this file holds none of them for the pin to find either.
public sealed partial class ReleasePostTests
{
	// A path as prose holds it: the slash after "home" as an entity, so the pin's pattern finds nothing and the text renders the same.
	static string ProsePath(string rest) => "/home&#47;" + rest;

	// The pin's own pattern finds no path, and neither does the generator's wider reading of it.
	static void AssertNamesNoHomePath(string text)
	{
		Assert.DoesNotMatch(new Regex(HomePinPattern()), text);
		Assert.False(ReleasePost.NamesAHomePath(text), text);
	}

	[Theory]
	[MemberData(nameof(SpansNamingAHomePath))]
	public void SanitizeMarkdown_ProseNamingAHomePath_WritesThePathsSecondSlashAsAnEntity(string path)
	{
		var body = $"Run it from {path} today.";

		var post = ReleasePost.SanitizeMarkdown(body);

		Assert.Equal(body.Replace(HomePath(""), ProsePath(""), StringComparison.Ordinal), post);
		// The same text renders, and the file holds no path the pin reads.
		Assert.Equal(body, WebUtility.HtmlDecode(post));
		AssertNamesNoHomePath(post);
	}

	// CI's runner, the placeholders, a path that isn't under /home/, and /home/ alone stay as they were written.
	[Theory]
	[MemberData(nameof(SpansThePinAllows))]
	public void SanitizeMarkdown_ProseThePinAllows_StaysAsWritten(string path)
	{
		var body = $"Run it from {path} today.";

		Assert.Equal(body, ReleasePost.SanitizeMarkdown(body));
	}

	// Wherever prose sits: at a line's start, twice on a line, in a heading, a list item, a quote, a table cell and emphasis, after a
	// backslash (which escapes the first slash, not the entity), split by an HTML comment, which the sanitizer drops, and on each side of a
	// code span.
	[Fact]
	public void SanitizeMarkdown_ProseNamingHomePathsInEveryPlace_RendersEachAndHoldsNone()
	{
		var bob = HomePath("bob/x");
		var body = $"{bob} then {HomePath("eve")}.\n\n# Under {bob}\n\n- item {bob}\n\n> quote {bob}\n\n| a | {bob} |\n| - | - |\n\n"
			+ $"*{bob}* and \\{bob}\n\n/home/<!-- hidden -->bob/x\n\nBefore {bob} `code` after {bob}.";

		var post = ReleasePost.SanitizeMarkdown(body);

		var written = ProsePath("bob/x");
		Assert.Equal(
			$"{written} then {ProsePath("eve")}.\n\n# Under {written}\n\n- item {written}\n\n> quote {written}\n\n| a | {written} |\n| - | - |\n\n"
			+ $"*{written}* and \\{written}\n\n{written}\n\nBefore {written} `code` after {written}.",
			post);
		AssertNamesNoHomePath(post);
	}

	// An entity isn't decoded in a URL that GitHub links by itself: between "<" and ">", or bare. So a path in any URL has its "h"
	// percent-encoded instead, which names the same URL, keeps the link live and shows the URL as encoded. A link's destination is written the
	// same way: "](" with no "[" before it is a bare URL to GitHub, and the encoded destination opens the same page.
	[Fact]
	public void SanitizeMarkdown_ALinkNamingAHomePath_KeepsTheLinkAndHoldsNoPath()
	{
		var url = "https://example.com" + HomePath("bob/x");
		var body = $"See <{url}>, [it]({url}) and {url}.";

		var post = ReleasePost.SanitizeMarkdown(body);

		var encoded = "https://example.com/%68ome/bob/x";
		Assert.Equal($"See <{encoded}>, [it]({encoded}) and {encoded}.", post);
		Assert.Equal(url, Uri.UnescapeDataString(encoded));
		AssertNamesNoHomePath(post);
	}

	// A mailto: autolink is no bare URL, so only the autolink's own encoding reaches it, once for each path under a path.
	[Theory]
	[InlineData("bob/x", "/%68ome/bob/x")]
	[InlineData("home/x", "/%68ome/%68ome/x")]
	public void SanitizeMarkdown_AMailtoAutolinkNamingAHomePath_PercentEncodesTheH(string rest, string encoded)
	{
		var post = ReleasePost.SanitizeMarkdown($"Write to <mailto:a@example.com{HomePath(rest)}>.");

		Assert.Equal($"Write to <mailto:a@example.com{encoded}>.", post);
		AssertNamesNoHomePath(post);
	}

	// Where GitHub reads a bare URL from the text as written, before it decodes entities (checked with `gh api markdown`, mode gfm): http://
	// and https:// in any case and www., which it links, and ftp:// in any case, which it doesn't link. With the slash as an entity the first
	// three rendered as a dead link that showed the entity, and ftp:// as plain text that showed it.
	[Theory]
	[InlineData("https://example.com")]
	[InlineData("http://example.com")]
	[InlineData("HTTPS://example.com")]
	[InlineData("www.example.com")]
	// www. is linked straight after an underscore too, in emphasis and inside a word.
	[InlineData("_www.example.com")]
	[InlineData("x_www.example.com")]
	[InlineData("ftp://example.com")]
	[InlineData("FTP://example.com")]
	[InlineData("fTp://example.com")]
	// GitHub shows the entity after ftp:// wherever it starts but straight after a letter: after a digit, an underscore, a hyphen or a dot too.
	[InlineData("1ftp://example.com")]
	[InlineData("_ftp://example.com")]
	[InlineData("x-ftp://example.com")]
	[InlineData("x.ftp://example.com")]
	// Straight after a letter GitHub decodes the entity, so this one is wider than it needs, as xhttps:// is below.
	[InlineData("xftp://example.com")]
	// A lower-case xmpp: address ends before a URL's scheme, in any case and with or without the "s", and at any character that isn't one
	// of its own, each of these among them, which GitHub links www. after. So a URL that starts there is read as one.
	[InlineData("xmpp:a@example.com/https://example.org")]
	[InlineData("xmpp:a@example.com/http://example.org")]
	[InlineData("xmpp:a@example.com/HTTPS://example.org")]
	[InlineData("xmpp:a@example.com/HTTP://example.org")]
	[InlineData("xmpp:a@example.com/ftp://example.org")]
	[InlineData("xmpp:a@example.com/FTP://example.org")]
	[InlineData("xmpp:a@example.com/_www.example.org")]
	[InlineData("xmpp:a@example.com/x~www.example.org")]
	[InlineData("xmpp:a@example.com/x(www.example.org")]
	[InlineData("xmpp:a@example.com/x*www.example.org")]
	[InlineData("https://example.com/x?next=")]
	[InlineData("no-link](https://example.com")]
	[InlineData("**https://example.com")]
	[InlineData("https://example.com/a\u00a0")] // GitHub reads a URL on through a no-break space and a form feed
	[InlineData("https://example.com/a\f")]
	[InlineData("https://example.com/a\v")]
	// A tab too: the post holds it as "&#9;" (TidyLines), which is no white space to GitHub, so what follows the tab is in the URL as written.
	[InlineData("https://example.com\t")]
	// Wider than what GitHub links, so a start it does link is never missed: after a letter or a dot, and text joined to a link's end, show
	// the path encoded though no link holds it.
	[InlineData("xhttps://example.com")]
	[InlineData("a.www.example.com")]
	// And a www. inside an upper-case XMPP: address, which GitHub doesn't link as xmpp:.
	[InlineData("XMPP:a@www.example.com")]
	[InlineData("[a](https://example.com)")]
	[InlineData("<https://example.com>")]
	public void SanitizeMarkdown_ABareUrlNamingAHomePath_PercentEncodesTheH(string before)
	{
		var body = $"See {before}{HomePath("bob/x")} today.";

		var post = ReleasePost.SanitizeMarkdown(body);

		Assert.Equal($"See {before}/%68ome/bob/x today.", post);
		Assert.Equal(body, Uri.UnescapeDataString(post));
		AssertNamesNoHomePath(post);
	}

	// The URL runs up to the space, or to the end of the text: its last character, which alone makes the path one, is in it.
	[Theory]
	[InlineData(" today.")]
	[InlineData("")]
	public void SanitizeMarkdown_ABareUrlWhoseLastCharacterCompletesAHomePath_PercentEncodesTheH(string after)
	{
		var post = ReleasePost.SanitizeMarkdown($"See https://example.com{HomePath("x")}{after}");

		Assert.Equal($"See https://example.com/%68ome/x{after}", post);
	}

	// A link's own text isn't linked again, and a URL in it is written as any other: it shows as encoded.
	[Fact]
	public void SanitizeMarkdown_ALinkWhoseTextIsAUrlNamingAHomePath_PercentEncodesTheH()
	{
		var post = ReleasePost.SanitizeMarkdown($"See [https://example.com{HomePath("bob/x")}](https://example.org) today.");

		Assert.Equal("See [https://example.com/%68ome/bob/x](https://example.org) today.", post);
	}

	// A URL whose host is "home" reads as a path from its second slash, so the host's "h" is encoded. GitHub doesn't link a bare URL with an
	// encoded host: the text shows unlinked, which is still no dead link.
	[Fact]
	public void SanitizeMarkdown_ABareUrlWhoseHostIsHome_PercentEncodesTheHostsH()
	{
		var post = ReleasePost.SanitizeMarkdown($"See https:/{HomePath("bob/x")} today.");

		Assert.Equal("See https://%68ome/bob/x today.", post);
		AssertNamesNoHomePath(post);
	}

	// Each place prose is written from: before a code span, after the last one, and a definition's destination.
	[Fact]
	public void SanitizeMarkdown_ABareUrlBeforeACodeSpanAndInADefinition_PercentEncodesTheH()
	{
		var url = "https://example.com" + HomePath("bob/x");

		var post = ReleasePost.SanitizeMarkdown($"See {url} and `x` or [s].\n\n[s]: {url}");

		Assert.Equal("See https://example.com/%68ome/bob/x and `x` or [s].\n\n[s]: https://example.com/%68ome/bob/x", post);
		AssertNamesNoHomePath(post);
	}

	// The whole post, after the passes that follow the sanitizer (TidyLines, RepoLinks): a bare URL, a link and the AI summary's bare URL
	// keep the encoded path, a tab after a URL is written as an entity and the path after it is encoded with the URL, and a target the PR
	// text wrote from the repo root is a URL once it is relinked, even after a "](" that closes no link, which GitHub reads as a bare URL.
	[Fact]
	public void RenderPost_BareUrlsNamingAHomePath_ArePercentEncodedInTheWrittenPost()
	{
		var path = HomePath("bob/x");
		var pr = new FakeGitHub().Pulls[42];
		pr["body"] = $"See https://example.com{path} and [it](https://example.com{path}).\n\nTab https://example.com\t{path} end.\n\n"
			+ $"Root [a]({path}) and no-link]({path}) end.";

		var post = ReleasePost.RenderPost(pr, "fix: Move it", "v0.0.3", "2026-09-24", [], [], $"Read www.example.com{path} first.",
			ReleasePost.DefaultModel, tmp);

		var blob = $"https://github.com/{Repo}/blob/main/%68ome/bob/x";
		Assert.Contains("See https://example.com/%68ome/bob/x and [it](https://example.com/%68ome/bob/x).\n", post);
		Assert.Contains("Tab https://example.com&#9;/%68ome/bob/x end.\n", post);
		Assert.Contains($"Root [a]({blob}) and no-link]({blob}) end.\n", post);
		Assert.Contains("Read www.example.com/%68ome/bob/x first.", post);
		Assert.DoesNotContain("&#47;", post);
		AssertNamesNoHomePath(post);
	}

	// A bare URL is read again until no path is left, as an autolink is.
	[Fact]
	public void SanitizeMarkdown_ABareUrlNamingAHomePathUnderHome_HoldsNoPath()
	{
		var post = ReleasePost.SanitizeMarkdown($"See https://example.com/home{HomePath("x")}.");

		Assert.Equal("See https://example.com/%68ome/%68ome/x.", post);
		AssertNamesNoHomePath(post);
	}

	// Only what follows the URL's start, up to the next space or line break, is the URL. A path before it, one that runs into its start, and
	// one in the next word or on the next line are prose, which shows the entity as a slash. So is one after a start GitHub doesn't link,
	// www. or xmpp: in upper case, and after mailto:, where it links the address alone. And so is one in a lower-case xmpp: address, which
	// GitHub links once it has decoded entities: the entity keeps that link, where "%68" would leave none. A www. inside the address (its
	// letters in either case, digits, "@", ".", "/" and "-") starts no URL of its own. An xmpp: address between "<" and ">" is no autolink
	// to the sanitizer, which escapes the "<", so it is the same address and GitHub links it the same way.
	[Theory]
	[InlineData("{bob}/https://example.com{eve}", "{BOB}/https://example.com/%68ome/eve")]
	[InlineData("{home}https://example.com/x", "/home&#47;https://example.com/x")]
	[InlineData("https://example.com {bob}", "https://example.com {BOB}")]
	[InlineData("https://example.com\n{bob}", "https://example.com\n{BOB}")]
	// A start with a space or a line break straight after it is a URL of no more than the start.
	[InlineData("https:// {bob}", "https:// {BOB}")]
	[InlineData("https://\n{bob}", "https://\n{BOB}")]
	[InlineData("www. {bob}", "www. {BOB}")]
	[InlineData("WWW.example.com{bob}", "WWW.example.com{BOB}")]
	[InlineData("Www.example.com{bob}", "Www.example.com{BOB}")]
	[InlineData("XMPP:a@example.com{bob}", "XMPP:a@example.com{BOB}")]
	[InlineData("xmpp:a@example.com{bob}", "xmpp:a@example.com{BOB}")]
	[InlineData("xmpp:a@www.example.com{bob}", "xmpp:a@www.example.com{BOB}")]
	[InlineData("xmpp:a@example.com/x-www.example.org{bob}", "xmpp:a@example.com/x-www.example.org{BOB}")]
	[InlineData("xmpp:A1b@www.example.com{bob}", "xmpp:A1b@www.example.com{BOB}")]
	[InlineData("<xmpp:a@example.com{bob}>", "&lt;xmpp:a@example.com{BOB}>")]
	[InlineData("mailto:a@example.com{bob}", "mailto:a@example.com{BOB}")]
	// An address after a link's or an autolink's end that no URL runs up to: a link with a title ends its URL at the space, and a link or
	// an autolink that holds no URL start has none to end.
	[InlineData("[a](https://example.com/x \"t\")xmpp:a@example.com{bob}", "[a](https://example.com/x \"t\")xmpp:a@example.com{BOB}")]
	[InlineData("[a](docs/x)xmpp:a@example.com{bob}", "[a](docs/x)xmpp:a@example.com{BOB}")]
	[InlineData("<mailto:a@example.com>xmpp:a@example.com{bob}", "<mailto:a@example.com>xmpp:a@example.com{BOB}")]
	public void SanitizeMarkdown_AHomePathOutsideABareUrl_IsWrittenAsProse(string body, string expected)
	{
		static string Fill(string text) => text.Replace("{bob}", HomePath("bob/x"), StringComparison.Ordinal)
			.Replace("{eve}", HomePath("eve"), StringComparison.Ordinal).Replace("{home}", HomePath(""), StringComparison.Ordinal)
			.Replace("{BOB}", ProsePath("bob/x"), StringComparison.Ordinal);

		var post = ReleasePost.SanitizeMarkdown($"See {Fill(body)} today.");

		Assert.Equal($"See {Fill(expected)} today.", post);
		AssertNamesNoHomePath(post);
	}

	// A URL is read to the next space, so a lower-case xmpp: address straight after the ")" of a link or an image, or the ">" of an
	// autolink, is in the URL, and its path is written with "%68" as the URL's is. GitHub ends the URL at that ")" or ">" and links the
	// address after it, once it has decoded entities, so the address shows as encoded and loses its link (#382). Reading the ")" as the
	// URL's end left a dead link that shows the entity wherever GitHub reads no link there (River's R1, round 4; the rows after these).
	// So it is with the destination written between "<" and ">" or holding brackets of its own, after a label of several words and after
	// a label that is a URL, after a mailto: autolink that holds a www., and for an autolink joined to a bare URL's end.
	[Theory]
	[InlineData("[a](https://example.com/x)xmpp:a@example.com{bob}", "[a](https://example.com/x)xmpp:a@example.com{PCT}")]
	[InlineData("<https://example.com/x>xmpp:a@example.com{bob}", "<https://example.com/x>xmpp:a@example.com{PCT}")]
	[InlineData("[a](<https://example.com/x>)xmpp:a@example.com{bob}", "[a](https://example.com/x)xmpp:a@example.com{PCT}")]
	[InlineData("![a](https://example.com/x.png)xmpp:a@example.com{bob}", "![a](https://example.com/x.png)xmpp:a@example.com{PCT}")]
	[InlineData("[a](https://example.com/x(y))xmpp:a@example.com{bob}", "[a](https://example.com/x(y))xmpp:a@example.com{PCT}")]
	[InlineData("[see this](https://example.com/x)xmpp:a@example.com{bob}", "[see this](https://example.com/x)xmpp:a@example.com{PCT}")]
	[InlineData("[https://example.com/x](https://example.org)xmpp:a@example.com{bob}", "[https://example.com/x](https://example.org)xmpp:a@example.com{PCT}")]
	[InlineData("<mailto:a@www.example.com>xmpp:a@example.com{bob}", "<mailto:a@www.example.com>xmpp:a@example.com{PCT}")]
	[InlineData("https://example.com/<https://example.org/y>xmpp:a@example.com{bob}", "https://example.com/<https://example.org/y>xmpp:a@example.com{PCT}")]
	// A URL in the label that stops at a space: the URL the address is in starts at the destination.
	[InlineData("[a https://example.com/x b](https://example.org/y)xmpp:a@example.com{bob}", "[a https://example.com/x b](https://example.org/y)xmpp:a@example.com{PCT}")]
	[InlineData("[see www.example.com now](https://example.org)xmpp:a@example.com{bob}", "[see www.example.com now](https://example.org)xmpp:a@example.com{PCT}")]
	// Two backslashes are a backslash, and the "<" after them opens an autolink.
	[InlineData("\\\\<https://example.com/x>xmpp:a@example.com{bob}", "\\\\<https://example.com/x>xmpp:a@example.com{PCT}")]
	// The link's own path is written the same way, and so is a path after a URL start that follows the address.
	[InlineData("[a](https://example.com{bob})xmpp:a@example.com{bob}", "[a](https://example.com/%68ome/bob/x)xmpp:a@example.com{PCT}")]
	[InlineData("<https://example.com{bob}>xmpp:a@example.com{bob}", "<https://example.com/%68ome/bob/x>xmpp:a@example.com{PCT}")]
	[InlineData("[a](https://example.com/x)xmpp:a@example.com/x_www.example.org{bob}", "[a](https://example.com/x)xmpp:a@example.com/x_www.example.org/%68ome/bob/x")]
	// A second address after a second link, with and without a code span between the two.
	[InlineData("[a](https://example.com/x)xmpp:a@example.com{bob} [b](https://example.org/y)xmpp:b@example.org{bob}",
		"[a](https://example.com/x)xmpp:a@example.com{PCT} [b](https://example.org/y)xmpp:b@example.org{PCT}")]
	[InlineData("[a](https://example.com/x)xmpp:a@example.com{bob} `c` [b](https://example.org/y)xmpp:b@example.org{bob}",
		"[a](https://example.com/x)xmpp:a@example.com{PCT} `c` [b](https://example.org/y)xmpp:b@example.org{PCT}")]
	// After an escaped "<" and other brackets.
	[InlineData("(y) [z] <b> [a](https://example.com/x)xmpp:a@example.com{bob}", "(y) [z] &lt;b> [a](https://example.com/x)xmpp:a@example.com{PCT}")]
	// An address in the label is no URL, and the URL after it runs through the link's end.
	[InlineData("[xmpp:a@example.org https://example.com/x](https://example.org)xmpp:a@example.com{bob}",
		"[xmpp:a@example.org https://example.com/x](https://example.org)xmpp:a@example.com{PCT}")]
	public void SanitizeMarkdown_AnXmppAddressStraightAfterALinksEnd_StaysInTheUrlAndKeepsThePercentEncodedH(string body, string expected)
	{
		static string Fill(string text) => text.Replace("{bob}", HomePath("bob/x"), StringComparison.Ordinal)
			.Replace("{PCT}", "/%68ome/bob/x", StringComparison.Ordinal);

		var post = ReleasePost.SanitizeMarkdown($"See {Fill(body)} today.");

		Assert.Equal($"See {Fill(expected)} today.", post);
		AssertNamesNoHomePath(post);
	}

	// The same for a link that starts its prose: the text, the prose after a code span, and the prose after a dropped comment.
	[Theory]
	[InlineData("")]
	[InlineData("`c`")]
	[InlineData("<!-- n -->")]
	public void SanitizeMarkdown_AnXmppAddressAfterALinkThatStartsItsProse_KeepsThePercentEncodedH(string before)
	{
		var post = ReleasePost.SanitizeMarkdown($"{before}[b](https://example.org/y)xmpp:b@example.org{HomePath("bob/x")}");

		Assert.Equal($"{before.Replace("<!-- n -->", "", StringComparison.Ordinal)}[b](https://example.org/y)xmpp:b@example.org/%68ome/bob/x", post);
	}

	// Three links GitHub doesn't read, where the address is in one bare URL to it as well, through the ")" (River's R1, round 4): after a
	// reference link that takes the brackets first, in a table row whose label holds the "|" that ends the cell, and after a backslash
	// that escapes the "[" once the comment between them is dropped. An entity there would show as the entity, in a dead link.
	[Theory]
	[InlineData("[a][b](https://example.com/x)xmpp:a@example.com{bob}\n\n[b]: https://example.com/r")]
	[InlineData("| h |\n| --- |\n| [a | b](https://example.com/x)xmpp:a@example.com{bob} |")]
	[InlineData("\\<!-- c -->[t](https://example.com/x)xmpp:a@example.com{bob}")]
	public void SanitizeMarkdown_AnXmppAddressAfterALinkGitHubDoesNotRead_KeepsThePercentEncodedH(string body)
	{
		var post = ReleasePost.SanitizeMarkdown(body.Replace("{bob}", HomePath("bob/x"), StringComparison.Ordinal));

		Assert.Contains("](https://example.com/x)xmpp:a@example.com/%68ome/bob/x", post);
		Assert.DoesNotContain("&#47;", post);
		AssertNamesNoHomePath(post);
	}

	// Where the ")" or ">" closes nothing, GitHub too reads one URL on through it and through the address: a "](" with no "[" before it or
	// with an escaped one, an escaped "<", a ">" with no "<" before it or in a bare URL that follows an autolink, and a link whose "[" is
	// inside a bare URL, which GitHub reads as that URL's text, whether the URL runs up to the link's end or stops at a space in the
	// label. An Xmpp: in another case is no address.
	// Wider than GitHub reads it, as the rows above are: an address after a link whose label holds a code span, a comment or an image,
	// and after a second link joined to the first. GitHub links those addresses, and the post shows them encoded and unlinked (#382).
	[Theory]
	[InlineData("no-link](https://example.com/x)xmpp:a@example.com")]
	[InlineData("\\[a](https://example.com/x)xmpp:a@example.com")]
	[InlineData("\\<https://example.com/x>xmpp:a@example.com")]
	[InlineData("<https://example.com/a>https://example.org/x>xmpp:a@example.com")]
	[InlineData("https://example.com/x>xmpp:a@example.com")]
	// A "[" in a URL ends nothing, with the address straight after it or not. It is in the URL straight after the URL's start too, where
	// GitHub reads no URL for want of a host and links the address: wider than GitHub reads it, as the last four forms are.
	[InlineData("https://example.com/[xmpp:a@example.com")]
	[InlineData("https://[a](b)xmpp:a@example.com")]
	[InlineData("<b> https://example.com/[a b](https://example.org/y)xmpp:a@example.com")]
	[InlineData("https://example.com/x[a](b)xmpp:a@example.com")]
	[InlineData("https://example.com/[a b](https://example.org/y)xmpp:a@example.com")]
	[InlineData("[a](https://example.com/x)Xmpp:a@example.com")]
	[InlineData("[a](https://example.com/x)XMPP:a@example.com")]
	[InlineData("[`c`](https://example.com/x)xmpp:a@example.com")]
	[InlineData("some longer words [a<!-- n -->](https://example.com/x)xmpp:a@example.com")]
	[InlineData("[![i](https://example.com/i.png)](https://example.com/x)xmpp:a@example.com")]
	[InlineData("[a](https://example.com/x)[b](https://example.org/y)xmpp:a@example.com")]
	public void SanitizeMarkdown_AnXmppAddressJoinedToAUrlThatNothingEnds_KeepsThePercentEncodedH(string before)
	{
		var body = $"See {before}{HomePath("bob/x")} today.";

		var post = ReleasePost.SanitizeMarkdown(body);

		var written = before.Replace("<!-- n -->", "", StringComparison.Ordinal).Replace("<b>", "&lt;b>", StringComparison.Ordinal);
		Assert.Equal($"See {written}/%68ome/bob/x today.", post);
		AssertNamesNoHomePath(post);
	}

	// The same in a title, which holds no definition, and in the whole post, after the passes that follow the sanitizer.
	[Fact]
	public void SanitizeInlineAndRenderPost_AnXmppAddressStraightAfterALinksEnd_KeepThePercentEncodedH()
	{
		var path = HomePath("bob/x");
		var pr = new FakeGitHub().Pulls[42];
		pr["body"] = $"See [it](https://example.com/x)xmpp:a@example.com{path} and <https://example.com/x>xmpp:a@example.com{path} end.";

		var title = ReleasePost.SanitizeInline($"fix: [it](https://example.com/x)xmpp:a@example.com{path}");
		var post = ReleasePost.RenderPost(pr, "fix: Move it", "v0.0.3", "2026-09-24", [], [], "", ReleasePost.DefaultModel, tmp);

		Assert.Equal("fix: [it](https://example.com/x)xmpp:a@example.com/%68ome/bob/x", title);
		Assert.Contains("See [it](https://example.com/x)xmpp:a@example.com/%68ome/bob/x and <https://example.com/x>xmpp:a@example.com/%68ome/bob/x end.\n", post);
		AssertNamesNoHomePath(post);
	}

	// GitHub reads a bare URL on through a code span's backticks, so a path after a span that is joined to a URL would be in the URL, where
	// its entity shows. A span straight after a URL is written as <code> instead, which ends the URL there: the path after it is prose and
	// shows as written. A span after a space, after a bare xmpp: address or after any other text stays as written.
	// The URL is whichever one runs up to the span: after an xmpp: address or an earlier URL, through a dropped comment, and with the span
	// crossing a line. A URL is read to the next space, so a span straight after a link's ")" or an autolink's ">" is <code> too, and so
	// is one after an xmpp: address that follows such an end, which is in that URL, though GitHub ends those URLs there: wider than it
	// needs, and the same text on screen.
	[Theory]
	[InlineData("xmpp:a@example.com/https://example.org`c`{bob}", "xmpp:a@example.com/https://example.org<code>c</code>{BOB}")]
	[InlineData("https://example.org/a https://example.com/x`c`{bob}", "https://example.org/a https://example.com/x<code>c</code>{BOB}")]
	[InlineData("https://example.org/a `c` https://example.com/x`d`{bob}", "https://example.org/a `c` https://example.com/x<code>d</code>{BOB}")]
	[InlineData("https://example.com/x<!-- n -->`c`{bob}", "https://example.com/x<code>c</code>{BOB}")]
	[InlineData("https://example.com/x`c\nd`{bob}", "https://example.com/x<code>c d</code>{BOB}")]
	[InlineData("[a](https://example.com/x)`c`{bob}", "[a](https://example.com/x)<code>c</code>{BOB}")]
	[InlineData("<https://example.com/x>`c`{bob}", "<https://example.com/x><code>c</code>{BOB}")]
	[InlineData("https://example.com/x`c`{bob}", "https://example.com/x<code>c</code>{BOB}")]
	[InlineData("www.example.com/x`c`{bob}", "www.example.com/x<code>c</code>{BOB}")]
	[InlineData("ftp://example.com/x`c`{bob}", "ftp://example.com/x<code>c</code>{BOB}")]
	[InlineData("https://example.com`c`{bob}", "https://example.com<code>c</code>{BOB}")]
	[InlineData("https://example.com/x`c`d`e`{bob}", "https://example.com/x<code>c</code>d`e`{BOB}")]
	[InlineData("https://example.com{bob}`c`{bob}", "https://example.com/%68ome/bob/x<code>c</code>{BOB}")]
	[InlineData("https://example.com/x `c`{bob}", "https://example.com/x `c`{BOB}")]
	[InlineData("https://example.com/x\n`c`{bob}", "https://example.com/x\n`c`{BOB}")]
	[InlineData("xmpp:a@example.com/x`c`{bob}", "xmpp:a@example.com/x`c`{BOB}")]
	// An address straight after a link's or an autolink's end is in the URL, so the span is <code>.
	[InlineData("[a](https://example.com/x)xmpp:a@example.com/x`c`{bob}", "[a](https://example.com/x)xmpp:a@example.com/x<code>c</code>{BOB}")]
	[InlineData("<https://example.com/x>xmpp:a@example.com/x`c`{bob}", "<https://example.com/x>xmpp:a@example.com/x<code>c</code>{BOB}")]
	[InlineData("word`c`{bob}", "word`c`{BOB}")]
	public void SanitizeMarkdown_ACodeSpanJoinedToABareUrl_IsWrittenAsCodeHtmlSoTheUrlEndsThere(string body, string expected)
	{
		static string Fill(string text) => text.Replace("{bob}", HomePath("bob/x"), StringComparison.Ordinal)
			.Replace("{BOB}", ProsePath("bob/x"), StringComparison.Ordinal);

		var post = ReleasePost.SanitizeMarkdown($"See {Fill(body)} today.");

		Assert.Equal($"See {Fill(expected)} today.", post);
		AssertNamesNoHomePath(post);
	}

	// A lone carriage return ends a line, and so a URL. Only inline text can hold one: a body's lines are split at it first.
	[Fact]
	public void SanitizeInline_ACarriageReturnAfterABareUrl_EndsTheUrl()
	{
		var title = ReleasePost.SanitizeInline($"fix: https://example.com\r{HomePath("bob/x")}");

		Assert.Equal($"fix: https://example.com\r{ProsePath("bob/x")}", title);
	}

	// A path under a folder or a user named home: the second path starts at the slash the first one's match ends on, so one pass over an
	// autolink would leave it, and it is read again until none is left. Prose and a card write that slash as an entity, which leaves no
	// second path there. Three deep, the middle "/home/" is followed by what was encoded, so it names no path.
	[Theory]
	[InlineData(2, "/%68ome/%68ome/x")]
	[InlineData(3, "/%68ome/home/%68ome/x")]
	public void SanitizeMarkdown_AHomePathUnderHome_HoldsNoPathInProseAnAutolinkOrACard(int depth, string encoded)
	{
		var nested = string.Concat(Enumerable.Repeat("/home", depth)) + "/x";

		var post = ReleasePost.SanitizeMarkdown($"See {nested} and <https://example.com{nested}>.");

		var prose = depth == 2 ? ProsePath("home/x") : ProsePath("home") + ProsePath("x");
		Assert.Equal($"See {prose} and <https://example.com{encoded}>.", post);
		Assert.Equal(nested, WebUtility.HtmlDecode(prose));
		Assert.Equal(nested, Uri.UnescapeDataString(encoded));
		AssertNamesNoHomePath(post);
		AssertNamesNoHomePath(ReleasePost.CardHtml(nested));
	}

	// A title in the README tables and the blog index row is sanitized with liquid set, where an autolink's braces are percent-encoded too.
	[Fact]
	public void SanitizeInline_ForLiquid_AnAutolinkNamingAHomePath_HasItsHAndItsBracesPercentEncoded()
	{
		var title = ReleasePost.SanitizeInline($"fix: <https://example.com{HomePath("bob/{x}")}>", liquid: true);

		Assert.Equal("fix: <https://example.com/%68ome/bob/%7Bx%7D>", title);
		AssertNamesNoHomePath(title);
	}

	// A PR description written in a browser has CRLF line endings: the paths are found all the same, and no line of a block keeps its CR.
	[Fact]
	public void SanitizeMarkdown_ABodyWithCrlfLineEndings_HoldsNoPathAndNoCarriageReturn()
	{
		var path = HomePath("someone/x");

		var post = ReleasePost.SanitizeMarkdown($"Run {path}.\r\n\r\n```bash\r\ncd {path}\r\nls\r\n```\r\n\r\nThen:\r\n\r\n    cd {path}\r\n");

		Assert.Equal(
			$"Run {ProsePath("someone/x")}.\n\n<pre>{ReleasePost.CodeHtml($"cd {path}\nls", trim: false)}</pre>\n\nThen:\n\n"
			+ $"<pre>{ReleasePost.CodeHtml($"cd {path}", trim: false)}</pre>",
			post);
		AssertNamesNoHomePath(post);
	}

	[Fact]
	public void SanitizeMarkdown_AnAutolinkThePinAllows_StaysAsWritten()
	{
		var body = $"See <https://example.com{HomePath("runner/x")}> and <https://example.com/homework/x>.";

		Assert.Equal(body, ReleasePost.SanitizeMarkdown(body));
	}

	// A commit subject and a release table's title are sanitized as prose too.
	[Fact]
	public void RenderCommits_ASubjectNamingAHomePath_WritesItAsProseDoes()
	{
		var commit = new JsonObject { ["sha"] = "abc1234", ["commit"] = new JsonObject { ["message"] = $"fix: Stop reading {HomePath("bob/x")}" } };

		Assert.Equal($"- fix: Stop reading {ProsePath("bob/x")} (`abc1234`)", ReleasePost.RenderCommits([commit]).Split('\n')[2]);
	}

	// A code block's lines, with what an entity must carry: a tab, a blank line, backticks, a "<", an "&", the tag that would close the block,
	// and a space at each end of the block, which a code span would lose and a block keeps.
	static readonly string[] BlockLines = [" cd " + "/home" + "/someone/x", "", "\tls `a` ```b``` <i> &amp; </pre></code> "];

	public static TheoryData<string, string> BlocksNamingAHomePath => new()
	{
		{ "a backtick fence", $"```bash\n{string.Join("\n", BlockLines)}\n```" },
		{ "a tilde fence", $"~~~\n{string.Join("\n", BlockLines)}\n~~~" },
		{ "a longer fence", $"`````text\n{string.Join("\n", BlockLines)}\n`````" },
		{ "an unclosed fence", $"```\n{string.Join("\n", BlockLines)}" },
	};

	[Theory]
	[MemberData(nameof(BlocksNamingAHomePath))]
	public void SanitizeMarkdown_ACodeBlockNamingAHomePath_IsPreCodeOnOneLineWithEverySymbolAnEntity(string kind, string block)
	{
		var post = ReleasePost.SanitizeMarkdown($"Before.\n\n{block}\n\nAfter.");

		// An unclosed fence runs to the end of the text, so it holds what follows it too.
		var unclosed = kind == "an unclosed fence";
		string[] content = unclosed ? [.. BlockLines, "", "After."] : BlockLines;
		var lines = post.Split('\n');
		Assert.Equal(unclosed ? ["Before.", "", lines[2]] : new[] { "Before.", "", lines[2], "", "After." }, lines);
		var html = Regex.Match(lines[2], "^<pre><code>(.*)</code></pre>$");
		Assert.True(html.Success, post);
		// The same text renders, every line break, space and symbol of it, and the file holds no path, no slash and no markup of the block's.
		Assert.Equal(string.Join("\n", content), WebUtility.HtmlDecode(html.Groups[1].Value));
		Assert.Matches("^(?:[A-Za-z0-9 ]|&#[0-9]+;)*$", html.Groups[1].Value);
		AssertNamesNoHomePath(post);
	}

	// An indented block, and a block inside a list item or a quote, which the sanitizer moves out to the top level as it does a fence. The
	// path is on the block's last line: any line of it counts.
	[Theory]
	[InlineData("Before.\n\n    ls\n    cd {0}\n\nAfter.")]
	[InlineData("- Before.\n\n  ```\n  ls\n  cd {0}\n  ```\n\nAfter.")]
	[InlineData("> ```\n> ls\n> cd {0}\n> ```\n\nAfter.")]
	public void SanitizeMarkdown_AnIndentedOrNestedCodeBlockNamingAHomePath_IsPreCodeToo(string body)
	{
		var path = HomePath("someone/x");

		var post = ReleasePost.SanitizeMarkdown(body.Replace("{0}", path, StringComparison.Ordinal));

		Assert.Contains($"\n\n<pre>{ReleasePost.CodeHtml($"ls\ncd {path}", trim: false)}</pre>\n\nAfter.", "\n\n" + post);
		AssertNamesNoHomePath(post);
	}

	// A block the pin allows stays the fence it was: CI's runner, a placeholder, and a path cut in two by a line break, which names none.
	[Fact]
	public void SanitizeMarkdown_ACodeBlockThePinAllows_StaysAFence()
	{
		var body = $"Before.\n\n```bash\ncd {HomePath("runner/work")}\nls {HomePath("u/.nuget")} ~/x\ncat /home/\nbob\n```\n\nAfter.";

		Assert.Equal(body, ReleasePost.SanitizeMarkdown(body));
	}

	// A fence's info string, with no path in the block's lines: the fence the post holds opens with the info's first word, read by a
	// pattern that has no slash (InfoWord), or with "text" when the info starts with anything else. So a path there never reaches the post:
	// at the info's start, after a tilde or a drive letter, after a language, joined to one, and on a tilde fence.
	public static TheoryData<string, string, string> FencesNamingAHomePathInTheInfo => new()
	{
		{ "```", HomePath("bob/x"), "text" },
		{ "```", " " + HomePath("bob/x"), "text" },
		{ "```", "~" + HomePath("bob/x"), "text" },
		{ "```", "~/x", "text" },
		{ "```", @"C:\Users\bob", "C" },
		{ "```", "C:" + HomePath("bob"), "C" },
		{ "```", "bash " + HomePath("bob"), "bash" },
		{ "```", "bash" + HomePath("bob"), "bash" },
		{ "```", "." + HomePath("bob"), "." },
		{ "~~~", HomePath("bob"), "text" },
		{ "~~~", "bash " + HomePath("bob/x"), "bash" },
		{ "~~~~", "sh `" + HomePath("bob") + "`", "sh" },
	};

	[Theory]
	[MemberData(nameof(FencesNamingAHomePathInTheInfo))]
	public void SanitizeMarkdown_AFenceNamingAHomePathInItsInfo_KeepsOnlyTheInfosFirstWord(string fence, string info, string word)
	{
		var post = ReleasePost.SanitizeMarkdown($"Before.\n\n{fence}{info}\nls\n{fence}\n\nAfter.");

		Assert.Equal($"Before.\n\n```{word}\nls\n```\n\nAfter.", post);
		AssertNamesNoHomePath(post);
	}

	// The post's later passes read the block as the raw HTML it is: TidyLines and RepoLinks leave it as written, and the card skips it for
	// the first paragraph of text.
	[Fact]
	public void RenderPost_ACodeBlockNamingAHomePath_IsLeftAsWrittenAndTheCardSkipsIt()
	{
		var path = HomePath("someone/x");
		var pr = new FakeGitHub().Pulls[42];
		pr["body"] = $"```bash\ncd {path}\n\tcat [a](docs/adr/x.md)\n```\n\nMoves the cache.";

		var post = ReleasePost.RenderPost(pr, "fix: Move it", "v0.0.3", "2026-09-24", [], [], null, ReleasePost.DefaultModel, tmp);

		Assert.Contains($"## PR description\n\n<pre>{ReleasePost.CodeHtml($"cd {path}\n\tcat [a](docs/adr/x.md)", trim: false)}</pre>\n\nMoves the cache.\n", post);
		Assert.Equal("Moves the cache.", ReleasePost.PostExcerpt(post));
		AssertNamesNoHomePath(post);
	}

	// A link the PR text wrote from the repo root into a folder named home names no path until RepoLinks puts the repo's URL and a slash before
	// it, so what RepoLinks writes is read for paths too.
	[Fact]
	public void RenderPost_ARepoLinkThatRelinksIntoAHomePath_HoldsNoPath()
	{
		var target = HomePath("bob/f.md")[1..];
		var pr = new FakeGitHub().Pulls[42];
		pr["body"] = $"See [a]({target}) and [s].\n\n[s]: {target}";

		var post = ReleasePost.RenderPost(pr, "fix: Move it", "v0.0.3", "2026-09-24", [], [], null, ReleasePost.DefaultModel, tmp);

		var relinked = $"https://github.com/{Repo}/blob/main/%68ome/bob/f.md";
		Assert.Contains($"See [a]({relinked}) and [s].\n\n[s]: {relinked}\n", post);
		AssertNamesNoHomePath(post);
	}

	// RepoLinks reads what the sanitizer wrote, so a target that names a path holds its entity. The entity is read back as the slash before
	// the target is resolved, so an anchor stays the anchor and a file under docs/ is found, and the result is written again: a URL with
	// "%68", a relative target (a docs/ file, or any when there is no repo URL) or one left as written with the entity. Only the sanitizer's
	// own entity is read back: any other "&#47;" stays.
	[Theory]
	[InlineData("[a]({P}#sec)", "[a]({U}/%68ome/bob/x.md#sec)", "[a](../..{P}#sec)")]
	[InlineData("[s]: {P}", "[s]: {U}/%68ome/bob/x.md", "[s]: ../..{P}")]
	[InlineData("no-link]({P})", "no-link]({U}/%68ome/bob/x.md)", "no-link](../..{P})")]
	[InlineData("[a](docs{P}#sec)", "[a](..{P}#sec)", "[a](..{P}#sec)")]
	[InlineData("[a]({P}\\y)", "[a]({P}\\y)", "[a]({P}\\y)")]
	[InlineData("[a](src/a&#47;b)", "[a]({U}/src/a&#47;b)", "[a](../../src/a&#47;b)")]
	public void RepoLinks_ATargetTheSanitizerWroteWithAnEntity_IsResolvedFromItsPath(string text, string expected, string expectedWithNoRepoUrl)
	{
		var root = LinkRepo();
		Write(Path.Join(root, "docs", "home", "bob", "x.md"), "# A file under a folder named home\n");
		static string Fill(string value) => value.Replace("{P}", ProsePath("bob/x.md"), StringComparison.Ordinal)
			.Replace("{U}", RepoUrl + "/blob/main", StringComparison.Ordinal);

		var linked = ReleasePost.RepoLinks(Fill(text), root, RepoUrl);
		var relative = ReleasePost.RepoLinks(Fill(text), root, null);

		Assert.Equal(Fill(expected), linked);
		Assert.Equal(Fill(expectedWithNoRepoUrl), relative);
		AssertNamesNoHomePath(linked);
		AssertNamesNoHomePath(relative);
	}

	// A title is written in more places than the sanitizer reaches (post_title, the HTML tables and cards), so one that names a path gets the
	// neutral title, as one that names a forbidden term does (#206, #209): in the post, its file name, its row and the release tables. The
	// warning names no path.
	[Theory]
	[InlineData("fix: Stop reading {0}")]
	[InlineData("fix: Stop reading `{0}`")]
	public void Run_ATitleNamingAHomePath_UsesTheNeutralTitleEverywhere(string title)
	{
		MakeRepo(tmp);
		var path = HomePath("someone/x");
		FakeGitHub gh = new();
		gh.Pulls[42]["title"] = title.Replace("{0}", path, StringComparison.Ordinal);
		gh.Pulls[7]["title"] = $"fix: Older change under {path}";

		var log = Run(tmp, gh);

		var post = Read(Path.Join(tmp, "docs", "blogs", "2026-09-24-pr-42-pr-42.md"));
		Assert.Contains("post_title: \"PR #42\"\n", post);
		Assert.Contains("\n# PR #42\n", post);
		Assert.Contains("| 2026-09-24 | [PR #42](2026-09-24-pr-42-pr-42.md) | release,automation |", Read(Path.Join(tmp, "docs", "blogs", "README.md")));
		var readme = Read(Path.Join(tmp, "README.md"));
		Assert.Contains("| 2026-09-24 | PR #42 |", readme);
		Assert.Contains("| 2026-09-20 | PR #7 |", readme);
		var index = Read(Path.Join(tmp, "docs", "index.html"));
		Assert.Contains("<td>PR #42</td>", index);
		Assert.Contains("<td>PR #7</td>", index);
		Assert.Contains("::warning::PR #42's title names a /home/ path the config pins forbid; its post, file name and blog index row use \"PR #42\" instead.",
				log);
		foreach (var text in new[] { post, readme, index, log, Read(Path.Join(tmp, "docs", "README.md")), Read(Path.Join(tmp, "docs", "blogs", "README.md")) })
			AssertNamesNoHomePath(text);
	}

	// A release with no Source PR is listed under its own name, which no title policy reads. release.yml names each release "Release <tag>",
	// but a name can be edited on GitHub. The Markdown tables sanitize it as prose, and the HTML table writes it as a card's excerpt is written.
	[Fact]
	public void Run_AReleaseNameNamingAHomePath_TheTablesRenderItAndHoldNoPath()
	{
		MakeRepo(tmp);
		FakeGitHub gh = new(Many(
				$$"""[{"tag_name": "v0.0.2", "name": "fix: Stop <reading> {{HomePath("someone/x")}}", "published_at": "2026-09-20T10:00:00Z", "body": ""}]"""));

		Run(tmp, gh);

		var index = Read(Path.Join(tmp, "docs", "index.html"));
		Assert.Contains("<td>fix: Stop &lt;reading&gt; &#47;home&#47;someone/x</td>", index);
		var readme = Read(Path.Join(tmp, "README.md"));
		Assert.Contains($"| 2026-09-20 | fix: Stop &lt;reading> {ProsePath("someone/x")} |", readme);
		foreach (var text in new[] { index, readme, Read(Path.Join(tmp, "docs", "README.md")) })
			AssertNamesNoHomePath(text);
	}

	// The tables' other title check takes the PR number as a long and is skipped for a number past one (#209). This check reads the title
	// alone, so it holds whatever the number.
	[Fact]
	public void ReleaseEntries_ATitleNamingAHomePathWithASourcePrPastALong_UsesTheNeutralTitle()
	{
		MakeRepo(tmp);
		const string huge = "99999999999999999999";
		BigPrGitHub gh = new(Many($$"""
				[{"tag_name": "v0.0.9", "name": "Release v0.0.9", "published_at": "2026-09-21T10:00:00Z", "body": "Source PR: #{{huge}}\n"}]
				"""), $"fix: Stop reading {HomePath("someone/x")}");

		var entries = ReleasePost.ReleaseEntries(gh, Repo, tmp);

		Assert.Equal([(huge, $"PR #{huge}")], entries.Select(entry => (entry.Pr, entry.Title)));
	}

	// A title the pin allows keeps its own words.
	[Fact]
	public void Run_ATitleThePinAllows_KeepsIt()
	{
		MakeRepo(tmp);
		FakeGitHub gh = new();
		gh.Pulls[42]["title"] = $"fix: Stop reading {HomePath("runner/work")}";

		var log = Run(tmp, gh);

		Assert.Contains($"post_title: \"fix: Stop reading {HomePath("runner/work")}\"\n",
				Read(Directory.GetFiles(Path.Join(tmp, "docs", "blogs"), "*-pr-42-*.md").Single()));
		Assert.DoesNotContain("::warning::", log, StringComparison.Ordinal);
	}

	// #226's Done-when: a PR whose title, prose, code block and link name a path, and whose AI summary's prose and code block do, in a release
	// written into a copy of this repo. The post, its card, its row and the tables render each path and pass every pin.
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Run_APrNamingHomePathsInItsTitleProseCodeBlocksAndSummary_PassesEveryPin(bool withSummary)
	{
		var root = CopyOfThisRepo();
		var path = HomePath("someone/x");
		FakeGitHub gh = new();
		gh.Pulls[42]["merged_at"] = "2099-01-01T00:00:00Z";
		gh.Pulls[42]["title"] = $"chore: Move {path}";
		gh.Pulls[42]["body"] = $"Moves {path} to `~/x`, see <https://example.com{path}>.\n\n```bash\ncd {path}\nls {HomePath("runner/work")}\n```\n\n"
			+ $"- and {HomePath("²x")} too\n";
		var summary = $"Reads {path} no more.\n\n```text\nrm -r {path}\n```\n";

		var log = Run(root, gh, summary: withSummary ? summary : null);

		var post = Read(Path.Join(root, "docs", "blogs", "2099-01-01-pr-42-pr-42.md"));
		Assert.Contains($"Moves {ProsePath("someone/x")} to `~/x`, see <https://example.com/%68ome/someone/x>.\n", post);
		Assert.Contains($"\n<pre>{ReleasePost.CodeHtml($"cd {path}\nls {HomePath("runner/work")}", trim: false)}</pre>\n", post);
		Assert.Contains($"- and {ProsePath("²x")} too\n", post);
		Assert.Equal(withSummary, post.Contains($"## Summary\n\nReads {ProsePath("someone/x")} no more.\n\n<pre>{ReleasePost.CodeHtml($"rm -r {path}", trim: false)}</pre>\n",
				StringComparison.Ordinal));
		Assert.DoesNotContain("AI summary fails", log, StringComparison.Ordinal);
		// The card renders the path it read from the post's first paragraph.
		var card = Regex.Match(Read(Path.Join(root, "docs", "index.html")), "<p class=\"post-excerpt\">(.*)</p>");
		Assert.True(card.Success);
		Assert.StartsWith(withSummary ? $"Reads {path} no more." : $"Moves {path} to ~/x, see", WebUtility.HtmlDecode(card.Groups[1].Value), StringComparison.Ordinal);
		var (code, output) = AllPins(root);
		Assert.True(code == 0, output);
		Assert.Contains("ok   - Q38: no tracked file names a /home/ path but /home/runner or a placeholder\n", output);
	}
}
