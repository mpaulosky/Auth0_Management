using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Baseline.Tests;

// The AI summary's email redaction (#57): every match of pin_email's pattern that its allowlist doesn't cover becomes "[email address removed]",
// in the summary only. The pattern is read from .github/ci/tests/config-pins.test.sh, so these tests copy the repo's own file into the run's
// folder. The addresses outside the allowlist are put together at run time, so this file holds none for pin_email to find.
public sealed partial class ReleasePostTests
{
	static readonly string Outside = "someone" + "@" + "mail.example.co.uk";
	static readonly string OtherOutside = "a.b" + "@" + "example.co.uk";

	// The repo's own config-pins.test.sh, copied to where WritePost reads it under root.
	static void CopyEmailPin(string root)
	{
		var target = Path.Join(root, ReleasePost.EmailPinFile);
		Directory.CreateDirectory(Path.GetDirectoryName(target)!);
		File.Copy(global::Repo.Path(ReleasePost.EmailPinFile), target);
	}

	// pin_email's pattern, as the shell script defines it.
	static string PinEmailPattern()
	{
		var line = File.ReadLines(global::Repo.Path(ReleasePost.EmailPinFile)).Single(line => line.StartsWith("EMAIL_OUTSIDE_ALLOWLIST='", StringComparison.Ordinal));
		return line["EMAIL_OUTSIDE_ALLOWLIST='".Length..^1];
	}

	static UrlOpen SummaryOf(string text) => (_, _) =>
			FakeResponse(new JsonObject { ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }) }.ToJsonString());

	// The post's ## Summary section, up to the PR description.
	static string SummarySection(string post) => post[Index(post, "## Summary")..Index(post, "## PR description")];

	[Fact]
	public void EmailPattern_TheRepoPinSource_IsPinEmailsPattern()
	{
		var pattern = ReleasePost.EmailPattern(ReleasePost.ReadText(global::Repo.Path(ReleasePost.EmailPinFile)));

		Assert.Equal(PinEmailPattern(), pattern.ToString());
		Assert.Matches(pattern, $"Contact {Outside}.");
		Assert.DoesNotMatch(pattern, "Contact dev@example.com or 12345+someone@users.noreply.github.com.");
	}

	[Theory]
	[InlineData("pin_email() { unmatched \"$OTHER\" x; }\nEMAIL_OUTSIDE_ALLOWLIST='a@b'\n")]
	[InlineData("EMAIL_OUTSIDE_ALLOWLIST='a@b'\n")]
	[InlineData("pin_email() { unmatched \"$EMAIL_OUTSIDE_ALLOWLIST\" x; }\nEMAIL_OUTSIDE_ALLOWLIST='a'\nEMAIL_OUTSIDE_ALLOWLIST='b'\n")]
	public void EmailPattern_NoSingleDefinition_Throws(string source) =>
			Assert.Throws<InvalidDataException>(() => ReleasePost.EmailPattern(source));

	[Fact]
	public void RedactEmails_AnAddressOutsideTheAllowlist_ReplacesTheWholeAddress()
	{
		var pattern = ReleasePost.EmailPattern(ReleasePost.ReadText(global::Repo.Path(ReleasePost.EmailPinFile)));

		var redacted = ReleasePost.RedactEmails($"Ask {Outside}, {OtherOutside} or dev@example.com.", pattern, out var count);

		Assert.Equal("Ask [email address removed], [email address removed] or dev@example.com.", redacted);
		Assert.Equal(2, count);
	}

	[Fact]
	public void Run_SummaryHoldsAnAddressOutsideTheAllowlist_ReplacesItAndLogsOnlyTheCount()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf($"Mail {Outside} or {OtherOutside} for access."));
		var summary = SummarySection(PostText(tmp));

		Assert.DoesNotMatch(new Regex(PinEmailPattern()), PostText(tmp));
		Assert.DoesNotContain("someone", summary);
		Assert.DoesNotContain("example.co.uk", summary);
		Assert.Equal(2, Count(summary, "email address removed"));
		Assert.Contains("::notice::Replaced 2 email addresses in the AI summary.", output);
		Assert.DoesNotContain("example.co.uk", output);
		Assert.DoesNotContain("someone", output);
	}

	// An address that ends where a non-ASCII letter starts (请, é, の): a \b after its domain wouldn't end it there, since .NET's \b and git's
	// in a UTF-8 locale count those letters as word characters, so the address would be published. It's redacted, letter kept.
	[Theory]
	[InlineData("请联系")]
	[InlineData("é")]
	[InlineData("の")]
	public void Run_SummaryHoldsAnAddressFollowedByANonAsciiLetter_RedactsIt(string letters)
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf($"Mail {Outside}{letters} for access."));
		var post = PostText(tmp);
		var index = Read(Path.Join(tmp, "docs", "index.html"));

		Assert.Contains($"Mail {ReleasePost.RemovedEmail}{letters} for access.", SummarySection(post));
		Assert.DoesNotContain("someone", post);
		Assert.DoesNotContain("someone", index);
		Assert.Contains(ReleasePost.RemovedEmail, index);
		Assert.Contains("::notice::Replaced 1 email address in the AI summary.", output);
	}

	[Fact]
	public void Run_SummaryHoldsOnlyAllowedAddresses_KeepsThemAndLogsNothing()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		const string Text = "Thanks to 12345+someone@users.noreply.github.com, noreply@anthropic.com and dev@example.com.";

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf(Text));

		Assert.Contains(Text, SummarySection(PostText(tmp)));
		Assert.DoesNotContain("email address", output);
	}

	[Fact]
	public void Run_DescriptionHoldsAnAddress_LeavesItForThePrDescriptionCheck()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		FakeGitHub gh = new();
		gh.Pulls[42]["body"] = $"Ask {Outside} for access.";

		Run(tmp, gh: gh, apiKey: "sk-test", urlopen: SummaryOf($"Ask {Outside}."));
		var post = PostText(tmp);

		Assert.Contains($"Ask {Outside} for access.", post);
		Assert.DoesNotContain(Outside, SummarySection(post));
	}

	[Fact]
	public void Run_SummaryHoldsAnAddressAsAnEntity_LeavesNoAddressInThePost()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);

		Run(tmp, apiKey: "sk-test", urlopen: SummaryOf("Mail someone&#64;mail.example.co.uk or a.b&commat;example.co.uk."));

		Assert.DoesNotMatch(new Regex(PinEmailPattern()), PostText(tmp));
	}

	// docs/index.html's card excerpt reads the summary as plain text: PlainText drops links, code spans, emphasis and backslash escapes, and
	// decodes entities. An address that only that reading puts together would land on the landing page, which check-blog-posts.sh doesn't read,
	// and then fail pin_email on main. In each template LOCAL is the local part and DOMAIN the domain with its dots written as dot; FIRST and
	// REST are the domain's first label and the rest of it. The address is only put together here, at run time.
	[Theory]
	[InlineData("LOCAL&#64;DOMAIN", ".")]
	[InlineData("LOCAL&#x40;DOMAIN", ".")]
	[InlineData("LOCAL&#0000064;DOMAIN", ".")]
	[InlineData("LOCAL&commat;DOMAIN", ".")]
	[InlineData("LOCAL@DOMAIN", "&#46;")]
	[InlineData("LOCAL\\@DOMAIN", ".")]
	[InlineData("LOCAL@DOMAIN", "\\.")]
	[InlineData("**LOCAL**@DOMAIN", ".")]
	[InlineData("LOCAL@**FIRST**.REST", ".")]
	[InlineData("LOCAL@`FIRST`.REST", ".")]
	[InlineData("LOCAL@_FIRST_.REST", ".")]
	[InlineData("`LOCAL@`DOMAIN", ".")]
	[InlineData("LOCAL`@DOMAIN`", ".")]
	[InlineData("LOCAL*@*DOMAIN", ".")]
	[InlineData("[LOCAL](y)@DOMAIN", ".")]
	public void Run_SummaryHoldsAnAddressOnlyItsPlainTextReads_LeavesNoAddressInThePostOrTheIndex(string template, string dot)
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		string[] rest = ["example", "co", "uk"];
		var summary = template
				.Replace("DOMAIN", string.Join(dot, ["mail", .. rest]), StringComparison.Ordinal)
				.Replace("FIRST", "mail", StringComparison.Ordinal)
				.Replace("REST", string.Join(dot, rest), StringComparison.Ordinal)
				.Replace("LOCAL", "someone", StringComparison.Ordinal);

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf($"Mail {summary} for access."));
		var post = PostText(tmp);
		var index = Read(Path.Join(tmp, "docs", "index.html"));

		Assert.DoesNotMatch(new Regex(PinEmailPattern()), post);
		Assert.DoesNotMatch(new Regex(PinEmailPattern()), index);
		Assert.DoesNotContain("## Summary", post);
		Assert.Contains("::warning::The AI summary still holds an email address once sanitized; writing the post without it.", output);
		Assert.DoesNotContain("someone", output);
	}

	// The excerpt reads one paragraph at a time, so a backtick in a quote it skips doesn't pair with one in the paragraph it takes, as it would
	// in the summary read whole.
	[Fact]
	public void Run_SummaryHoldsAnAddressOnlyItsExcerptParagraphReads_LeavesNoAddressInTheIndex()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		var address = "`someone@`mail" + "." + "example.co.uk";

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf($"> A note on `x\n\n{address} for access."));

		Assert.DoesNotMatch(new Regex(PinEmailPattern()), Read(Path.Join(tmp, "docs", "index.html")));
		Assert.DoesNotContain("## Summary", PostText(tmp));
		Assert.Contains("::warning::The AI summary still holds an email address once sanitized; writing the post without it.", output);
	}

	// The card's excerpt is Shorten's cut of that paragraph, and with no space in its first 199 characters Shorten cuts mid-word. An allowed
	// address cut inside its domain's last label reads as one pin_email fails, since the pattern backtracks to a shorter top-level domain:
	// "b.github.c" leaves "b.github". The summary is a URL long enough that the cut lands there; kept is the part of the domain the cut keeps.
	[Theory]
	[InlineData("a", "b.github.com", "b.github.c")]
	[InlineData("dev", "mail.example.com", "mail.example.c")]
	[InlineData("x", "foo.test", "foo.te")]
	public void Run_SummaryHoldsAnAllowedAddressItsShortenedExcerptCuts_LeavesNoAddressInTheIndex(string local, string domain, string kept)
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		var address = local + "@" + domain;
		const string Start = "https://h/";
		var padding = new string('A', ReleasePost.ExcerptLength - 1 - Start.Length - 1 - local.Length - 1 - kept.Length);
		var summary = $"{Start}{padding}/{address}/ZZZZZZZZZZ";
		var pattern = new Regex(PinEmailPattern());
		Assert.DoesNotMatch(pattern, summary);
		Assert.Matches(pattern, ReleasePost.Shorten(summary));

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf(summary));

		Assert.DoesNotMatch(pattern, Read(Path.Join(tmp, "docs", "index.html")));
		Assert.DoesNotContain("## Summary", PostText(tmp));
		Assert.Contains("::warning::The AI summary still holds an email address once sanitized; writing the post without it.", output);
	}

	// RenderPost runs TidyLines over the whole post, after the summary is checked, and TidyLines writes a tab that isn't indentation as
	// "&#9;". A delimiter run's flanking is read from the source characters, so "*" then "&" can open emphasis where "*" then a tab can't.
	// The card's plain text then drops the pair, and an allowed address runs into the letters after the closing "*": its domain then ends
	// in ".coms", which isn't allowed. The check has to read the summary as the post holds it.
	[Theory]
	[InlineData("Write *\tto dev@example.com*s inbox.")]
	[InlineData("Write **\tto dev@example.com**s inbox.")]
	public void Run_SummaryWhoseTabTidyLinesTurnsIntoEmphasis_LeavesNoAddressInTheIndex(string summary)
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		var pattern = new Regex(PinEmailPattern());

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf(summary));

		Assert.DoesNotMatch(pattern, Read(Path.Join(tmp, "docs", "index.html")));
		Assert.DoesNotMatch(pattern, PostText(tmp));
		Assert.DoesNotContain("## Summary", PostText(tmp));
		Assert.Contains("::warning::The AI summary still holds an email address once sanitized; writing the post without it.", output);
	}

	// Every reading SummaryReadings checks, run over what RenderPost really writes rather than the section alone: random summaries mixing
	// allowed addresses, tabs, emphasis, line-start "#", Liquid openers and entities. A summary RedactSummary keeps must leave no pin_email
	// match in the post or in its card.
	[Fact]
	public void RedactSummary_KeptSummary_LeavesNoAddressInTheRenderedPostOrItsCard()
	{
		var pattern = new Regex(PinEmailPattern());
		string[] atoms =
		[
			"a", "dev", "x", "com", "github", "test", "u@github.com", "dev@example.com", "a@b.github.com", "x@foo.test", "@", ".", "-", "_x", "1",
			"\t", "\t\t", " ", "  ", "    ", "\n", "\n\n", "\n#", "#d", "\\", "*", "**", "_", "`", "``", "[", "](x)", "{%", "%}", "&#64;", "&#46;",
			"&amp;", ">", "- ", "1. ", "é", "AAAAAAAAAA",
		];
		Random random = new(64);
		var pr = new JsonObject { ["number"] = 7, ["body"] = "Body." };
		List<string> failures = [];
		for (var i = 0; i < 4000; i++)
		{
			var summary = string.Concat(Enumerable.Range(0, random.Next(3, 30)).Select(_ => atoms[random.Next(atoms.Length)]));
			var kept = ReleasePost.RedactSummary(summary, global::Repo.Root, TextWriter.Null);
			if (string.IsNullOrEmpty(kept))
				continue;
			var post = ReleasePost.RenderPost(pr, "T", "v1.2.3", "2026-09-26", [], [], kept, "m");
			if (pattern.IsMatch(post) || pattern.IsMatch(Html.Escape(ReleasePost.PostExcerpt(post))))
				failures.Add(summary);
		}
		Assert.Empty(failures);
	}

	static readonly string Personal = "someone" + "@" + "gmail.com";

	// Whether git grep -P, as pin_email runs it, finds the pattern in the file under the locale.
	static bool GitGrepFinds(string pattern, string file, string locale)
	{
		var start = new ProcessStartInfo("git", ["grep", "--no-index", "-qIP", "-e", pattern, "--", Path.GetFileName(file)])
		{
			WorkingDirectory = Path.GetDirectoryName(file),
			RedirectStandardError = true,
		};
		start.Environment["LC_ALL"] = locale;
		using var run = Process.Start(start)!;
		var errors = run.StandardError.ReadToEnd();
		run.WaitForExit();
		Assert.True(run.ExitCode is 0 or 1, $"git grep exited {run.ExitCode}: {errors}");
		return run.ExitCode == 0;
	}

	// Whether locale -a lists C.UTF-8, as config-pins.test.sh reads it. Without it git grep falls back to C, so a UTF-8 leg tests nothing.
	// No locale command (Windows) means no C.UTF-8.
	static bool HasCUtf8()
	{
		try
		{
			using var run = Process.Start(new ProcessStartInfo("locale", ["-a"]) { RedirectStandardOutput = true })!;
			var listing = run.StandardOutput.ReadToEnd();
			run.WaitForExit();
			return Regex.IsMatch(listing, @"^c\.utf-?8\r?$", RegexOptions.IgnoreCase | RegexOptions.Multiline);
		}
		catch (Win32Exception)
		{
			return false;
		}
	}

	// The long s (U+017F) and the Kelvin sign (U+212A) are the two characters a caseless match folds into an ASCII letter, and .NET and git
	// grep -P under C and under C.UTF-8 each folded them differently while pin_email's pattern was caseless (River's R1). Next to an address or
	// inside a domain, the post and its card must hold nothing pin_email finds in any of them, and no personal address. Without a C.UTF-8
	// locale the other checks still run; then CI, which has one, fails, and a machine without one (macOS, Alpine) skips.
	[Theory]
	[InlineData("Mail ADDRſ now.")]
	[InlineData("Mail ADDRK1 now.")]
	[InlineData("Mail ADDRK now.")]
	[InlineData("Mail dev@example.comſ now.")]
	[InlineData("Mail x@github.comK now.")]
	[InlineData("Mail x@gmaſl.com now.")]
	[InlineData("Mail x@gmaiK.com now.")]
	public void Run_SummaryHoldsACaseFoldingLetter_LeavesNoAddressPinEmailFindsInAnyLocale(string template)
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		var pattern = PinEmailPattern();

		Run(tmp, apiKey: "sk-test", urlopen: SummaryOf(template.Replace("ADDR", Personal, StringComparison.Ordinal)));
		var scan = Path.Join(tmp, "scan");
		Directory.CreateDirectory(scan);
		File.WriteAllText(Path.Join(scan, "post.md"), PostText(tmp));
		File.WriteAllText(Path.Join(scan, "index.html"), Read(Path.Join(tmp, "docs", "index.html")));

		var utf8 = HasCUtf8();
		string[] locales = utf8 ? ["C", "C.UTF-8"] : ["C"];
		foreach (var file in new[] { "post.md", "index.html" })
		{
			var text = File.ReadAllText(Path.Join(scan, file));
			Assert.DoesNotContain("someone", text);
			Assert.DoesNotMatch(new Regex(pattern), text);
			foreach (var locale in locales)
				Assert.False(GitGrepFinds(pattern, Path.Join(scan, file), locale), $"git grep -P finds an address in {file} under LC_ALL={locale}");
		}
		if (!utf8)
		{
			if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI")))
				Assert.Fail("locale -a lists no C.UTF-8, and CI has one, so git grep's UTF-8 leg didn't run");
			Assert.Skip("C.UTF-8 is not installed, so git grep's UTF-8 leg didn't run");
		}
	}

	// A pattern that folds case, as a Template copy of pin_email might still be, reads a long s as an "s". Read that way, the summary holds an
	// address, so it's dropped rather than left for such a pattern to find.
	[Fact]
	public void RedactSummary_SummaryThatReadsAsAnAddressWithTheLongSAsAnS_DropsIt()
	{
		StringWriter log = new();

		var kept = ReleasePost.RedactSummary("Mail x@gmaſl.com now.", global::Repo.Root, log);

		Assert.Null(kept);
		Assert.Contains("::warning::The AI summary still holds an email address once sanitized; writing the post without it.", log.ToString());
	}

	// RedactSummary checks the summary as SummaryAsWritten writes it, so that has to be what RenderPost writes: the same ## Summary section, and
	// the same card when the summary has a paragraph for it (Mal's review). The PR text around it holds what TidyLines and the sanitizer read
	// across lines: an open backtick, a tab beside "*" and a reference definition.
	// The summary is relinked as the rest of the post is (#51), so SummaryAsWritten, given the repo's root and URL, relinks it too: inline
	// links, an image, a reference definition, one on the next line, and a link that already resolves from docs/blogs/.
	[Fact]
	public void SummaryAsWritten_AnyPrText_WritesTheSummaryAsRenderPostDoes()
	{
		var root = MakeRepo(tmp);
		Write(Path.Join(root, "src", "A.cs"), "class A;\n");
		Write(Path.Join(root, "docs", "adr", "0004-a-record.md"), "# ADR 0004\n");
		string[] summaries =
		[
			"Adds a dark theme.", "Write *\tto dev@example.com*s inbox.", "Write **\tto x**s inbox.\n\nMore.", "Open `tick\n\nNext `one`.",
			"[x]: https://example.com/a \"t\"\n\nSee [x].", "# Heading\n\nText\twith a tab.", "- item\t*\n- two", "{% raw %} and {{ x }}", "Ends {% endraw %} early.", "```\nfence",
			"<!-- open\n\nText.", "Tabs\t\tend\t",
			"See [the code](src/A.cs).", "See ![i](src/a.png) and [d](docs/" + "adr/0004-a-record.md).", "[c]: src/A.cs\n\nSee [c].",
			"See [c].\n\n[c]:\n  src/A.cs \"t\"", "Already [ok](../" + "adr/0004-a-record.md).",
		];
		string[] bodies = ["Body.", "Open `tick", "*\tstar", "[ref]: https://example.com/r \"t\"", "```\nopen fence", "<!-- open", ""];
		string[] titles = ["T", "fix: open `tick", "T *\tx", "[r]: x"];
		string[] subjects = ["a subject", "open `tick", "*\ttab", "[d]: https://example.com/d"];
		List<string> failures = [];
		foreach (var summary in summaries)
		{
			var written = ReleasePost.SummaryAsWritten(summary, root, "https://github.com/o/r");
			var paragraph = ReleasePost.FirstParagraph(ReleasePost.Section(written, "Summary")).Length > 0;
			for (var i = 0; i < bodies.Length; i++)
			{
				var pr = new JsonObject { ["number"] = 7, ["html_url"] = "https://github.com/o/r/pull/7", ["body"] = bodies[i] };
				var commits = Many(new JsonArray(subjects.Select(subject => (JsonNode?)new JsonObject
				{
					["sha"] = "abc1234def",
					["commit"] = new JsonObject { ["message"] = $"{subject} {i}" },
				}).ToArray()).ToJsonString());
				var post = ReleasePost.RenderPost(pr, titles[i % titles.Length], "v1.2.3", "2026-09-26", commits, [], summary, "m", root);
				if (ReleasePost.Section(post, "Summary").TrimEnd() != ReleasePost.Section(written, "Summary").TrimEnd())
					failures.Add($"section: {summary} / {bodies[i]}");
				if (paragraph && ReleasePost.PostExcerpt(post) != ReleasePost.PostExcerpt(written))
					failures.Add($"excerpt: {summary} / {bodies[i]}");
			}
		}
		Assert.Empty(failures);
	}

	// A summary's repo-relative link is relinked, the summary is kept (pin_email reads the relinked text and finds no address), and the post
	// passes the real check-blog-posts.sh, pin_email included.
	[Fact]
	public async Task Run_SummaryWithARepoRelativeLink_IsRelinkedAndPassesTheChecks()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		Write(Path.Join(tmp, "src", "A.cs"), "class A;\n");

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf("See [the code](src/A.cs) and [c].\n\n[c]:\nsrc/A.cs"));
		var summary = SummarySection(PostText(tmp));

		Assert.DoesNotContain("::warning::", output);
		Assert.Contains($"[the code](https://github.com/{Repo}/blob/main/src/A.cs)", summary);
		Assert.Contains($"[c]:\nhttps://github.com/{Repo}/blob/main/src/A.cs", summary);
		Assert.Equal(ReleasePost.Section(ReleasePost.SummaryAsWritten(
				"See [the code](src/A.cs) and [c].\n\n[c]:\nsrc/A.cs", tmp, $"https://github.com/{Repo}"), "Summary").TrimEnd(),
				ReleasePost.Section(PostText(tmp), "Summary").TrimEnd());

		var start = new ProcessStartInfo("bash", [global::Repo.Path(".github", "ci", "check-blog-posts.sh"), tmp])
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		using var run = Process.Start(start)!;
		var stdout = run.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
		var stderr = run.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
		await run.WaitForExitAsync(TestContext.Current.CancellationToken);
		Assert.True(run.ExitCode == 0, $"check-blog-posts.sh exited {run.ExitCode}:\n{await stdout}{await stderr}");
	}

	// pin_email reads the summary relinked, as the post holds it: a relinked link carries the repo's URL, taken from the PR's html_url, so an
	// address in that URL (made up here; GitHub's logins hold no "@") shows only once the summary is relinked. It's found, and the summary
	// dropped, rather than published.
	[Fact]
	public void Run_SummaryWhoseRelinkedLinkHoldsAnAddress_IsDropped()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		Write(Path.Join(tmp, "src", "A.cs"), "class A;\n");
		var gh = new FakeGitHub();
		gh.Pulls[42]["html_url"] = $"https://github.com/{Outside}/r/pull/42";

		var output = Run(tmp, gh, apiKey: "sk-test", urlopen: SummaryOf("See [the code](src/A.cs)."));

		Assert.Contains("::warning::The AI summary still holds an email address once sanitized; writing the post without it.", output);
		Assert.DoesNotContain("## Summary", PostText(tmp));
	}

	[Fact]
	public void Run_SummaryHoldsMarkupButNoAddress_KeepsItInThePostAndTheIndex()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf("Adds a **dark** `theme` &amp; [docs](x), for dev@example.com."));

		Assert.Contains("## Summary", PostText(tmp));
		Assert.Contains("<p class=\"post-excerpt\">Adds a dark theme &amp; docs, for dev@example.com.</p>", Read(Path.Join(tmp, "docs", "index.html")));
		Assert.DoesNotContain("email address", output);
	}

	[Fact]
	public void Run_NoPinSource_WritesThePostWithoutTheSummary()
	{
		MakeRepo(tmp);

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf("This release adds a dark theme."));
		var post = PostText(tmp);

		Assert.DoesNotContain("## Summary", post);
		Assert.Contains("No AI summary.", post);
		Assert.Contains($"::warning::Could not read pin_email's pattern from {ReleasePost.EmailPinFile}", output);
	}
}
