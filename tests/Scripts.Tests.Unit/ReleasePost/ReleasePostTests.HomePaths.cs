using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace Baseline.Tests;

// Q38 (#222): no tracked file may name a /home/<name> path but CI's runner or a placeholder, and the release posts are tracked. #211's post for
// #208 quoted #208's test table, whose code spans named such paths, and failed the pin. The sanitizer now writes a code span the pin's pattern
// matches as <code>, every symbol an entity, which renders the same text and holds no path for the pin to find. Each path is put together at
// run time, so this file holds none of them for the pin to find either.
public sealed partial class ReleasePostTests
{
	static string HomePath(string rest) => "/home" + "/" + rest;

	// home_path_files' own pattern, read from config-pins.test.sh: its one HOME_PATH_PATTERN assignment line (hoisted there for
	// scripts/squad-state-sync.sh, #316), once home_path_files is shown to grep for that variable. A method, not a static field: if a line
	// can't be read, only the tests that use it fail, not the type initializer and with it every test in this partial class.
	static string HomePinPattern()
	{
		var pins = File.ReadAllText(Path.Join(global::Repo.Root, ".github", "ci", "tests", "config-pins.test.sh"));
		Assert.Single(Regex.Matches(pins, @"^home_path_files\(\) \{\n(?:[^\n]*\n){0,3}?[^\n]*grep -lIP -- ""\$HOME_PATH_PATTERN"" ",
			RegexOptions.Multiline));
		return Regex.Matches(pins, @"^HOME_PATH_PATTERN='([^']+)'$", RegexOptions.Multiline).Single().Groups[1].Value;
	}

	// The generator reads the pin's pattern with every [\w.-] widened to [\w\p{N}\p{Cs}\p{Cn}.-], on purpose: git grep -P under CI's UTF-8
	// locale reads \w as Unicode letters, numbers and _, by code point and from its own Unicode tables. .NET's \w leaves out the numbers that
	// aren't decimal digits (², Ⅷ), sees a character past U+FFFF as two surrogates, neither a word character, and knows no character newer than
	// its tables. Widening the class in the path and in the placeholder lookahead alike only ever makes the generator encode more than the pin
	// would find, never less.
	[Fact]
	public void HomePathPattern_IsThePinsOwn_AndTheGeneratorReadsItWidenedToASuperset()
	{
		var pin = HomePinPattern();

		Assert.Equal(ReleasePost.HomePathPattern, pin);
		Assert.Equal(pin.Replace(@"[\w.-]", @"[\w\p{N}\p{Cs}\p{Cn}.-]", StringComparison.Ordinal), ReleasePost.HomePathSuperset);
		// Every \w in the pin is in a [\w.-] class, so the widening reaches each one.
		Assert.DoesNotContain(@"\w", pin.Replace(@"[\w.-]", "", StringComparison.Ordinal), StringComparison.Ordinal);
	}

	// Every line git grep -P finds with the pin's own pattern under C.UTF-8, as config-pins.test.sh runs it in CI, the generator finds too: a
	// path under /home/ followed by each code point, and a placeholder followed by each one.
	[Fact]
	public void HomePath_TheGeneratorFindsEveryLineTheGitGrepPinFinds_ForEveryCodePoint()
	{
		if (!HasCUtf8())
		{
			if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI")))
				Assert.Fail("locale -a lists no C.UTF-8, and CI has one, so git grep's UTF-8 reading wasn't compared");
			Assert.Skip("locale -a lists no C.UTF-8, so git grep reads \\w as ASCII here");
			return;
		}
		List<string> lines = [];
		for (var point = 1; point <= 0x10FFFF; point++)
		{
			if (point == '\n' || point is >= 0xD800 and <= 0xDFFF)
				continue;
			var text = char.ConvertFromUtf32(point);
			lines.Add(HomePath(text + "x"));
			lines.Add(HomePath("u" + text));
		}
		var file = Path.Join(tmp, "paths.txt");
		File.WriteAllText(file, string.Join("\n", lines) + "\n");
		var start = new ProcessStartInfo("git", ["grep", "--no-index", "-n", "-h", "-P", "-e", HomePinPattern(), "--", "paths.txt"])
		{
			WorkingDirectory = tmp,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		start.Environment["LC_ALL"] = "C.UTF-8";
		using var run = Process.Start(start)!;
		// git grep writes at most a line or two of errors, so reading them after the output can't fill the pipe and hang it.
		var found = run.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
			.Select(line => int.Parse(line[..line.IndexOf(':', StringComparison.Ordinal)], CultureInfo.InvariantCulture) - 1).ToHashSet();
		var errors = run.StandardError.ReadToEnd();
		run.WaitForExit();
		Assert.True(run.ExitCode == 0, $"git grep exited {run.ExitCode}: {errors}");

		// git grep read \w as Unicode: it found what .NET's \w leaves out (a number that isn't a decimal digit, a letter past U+FFFF), so the
		// comparison below means something.
		foreach (var path in new[] { HomePath("²x"), HomePath("u²"), HomePath("Ⅷx"), HomePath("𝐀x"), HomePath("u𝟒") })
			Assert.Contains(lines.IndexOf(path), found);
		var missed = found.Where(index => !ReleasePost.NamesAHomePath(lines[index]))
			.Select(index => string.Join(" ", lines[index].EnumerateRunes().Skip(6).Select(rune => $"U+{rune.Value:X4}"))).Take(10).ToList();
		Assert.Empty(missed);
	}

	// The paths #208's table planted (a name that only starts with runner or user is no placeholder), a bare one at a span's end, a
	// placeholder name followed by a "-", one not at the path's start, and one inside a longer command.
	public static TheoryData<string> SpansNamingAHomePath => new()
	{
		HomePath("someone/x"),
		HomePath("runner2/x"),
		HomePath("user.name/x"),
		HomePath("alice"),
		HomePath("u-2/.nuget"),
		"/srv" + HomePath("x"),
		$"cd {HomePath("alice")} && ls",
		// What git grep's Unicode \w reads as a word character and .NET's \w doesn't: numbers that aren't decimal digits (after /home/, after
		// a placeholder, and alone), and a letter past U+FFFF.
		HomePath("²x"),
		HomePath("u²"),
		HomePath("Ⅷ"),
		HomePath("𝐀"),
	};

	[Theory]
	[MemberData(nameof(SpansNamingAHomePath))]
	public void SanitizeMarkdown_ACodeSpanNamingAHomePath_IsCodeWithEveryPathSymbolAnEntity(string span)
	{
		var post = ReleasePost.SanitizeMarkdown($"| Plant `{span}` in it | fails 1 |");

		var code = Regex.Match(post, "<code>(.*?)</code>");
		Assert.True(code.Success, post);
		Assert.Equal($"| Plant {code.Value} in it | fails 1 |", post);
		// The same text renders, and the file holds no path the pin reads.
		Assert.Equal(span, WebUtility.HtmlDecode(code.Groups[1].Value));
		Assert.DoesNotContain("/", code.Groups[1].Value, StringComparison.Ordinal);
		Assert.DoesNotMatch(new Regex(HomePinPattern()), post);
	}

	// CI's runner, the placeholders, a path that isn't under /home/, and /home/ alone stay as the code spans they were.
	public static TheoryData<string> SpansThePinAllows => new()
	{
		HomePath("runner/work/x"),
		HomePath("runner"),
		HomePath("user"),
		HomePath("username/x"),
		HomePath("u/.nuget"),
		HomePath(""),
		"~/x",
		"/homework/x",
	};

	[Theory]
	[MemberData(nameof(SpansThePinAllows))]
	public void SanitizeMarkdown_ACodeSpanThePinAllows_StaysACodeSpan(string span)
	{
		var body = $"| Plant `{span}` in it | passes |";

		Assert.Equal(body, ReleasePost.SanitizeMarkdown(body));
	}

	// #208's table, as #211's post quoted it, in a release written into a copy of this repo: the post renders each path and passes every pin.
	[Fact]
	public void Run_APostQuotingHomePathsInCodeSpans_PassesEveryPin()
	{
		var root = CopyOfThisRepo();
		FakeGitHub gh = new();
		gh.Pulls[42]["merged_at"] = "2099-01-01T00:00:00Z";
		gh.Pulls[42]["title"] = "chore: Plant some paths";
		gh.Pulls[42]["body"] = "Plants paths the pin fails on.\n\n| Plant | Result |\n| --- | --- |\n"
			+ $"| Plant `{HomePath("someone/x")}` | fails 1 |\n"
			+ $"| Plant `{HomePath("runner2/x")}`, `{HomePath("user.name/x")}`, or a bare `{HomePath("alice")}` | each fails 1 |\n"
			+ $"| Plant `{HomePath("²x")}`, `{HomePath("u²")}` or `{HomePath("𝐀")}` | each fails 1 under C.UTF-8 |\n"
			+ $"| Plant `{HomePath("runner/work/x")}` or `{HomePath("u/.nuget")}` | passes |\n";

		Run(root, gh);

		var post = Read(Directory.GetFiles(Path.Join(root, "docs", "blogs"), "*-pr-42-*.md").Single());
		Assert.Contains($"| Plant {ReleasePost.CodeHtml(HomePath("someone/x"))} | fails 1 |\n", post);
		Assert.Contains(
			$"| Plant {ReleasePost.CodeHtml(HomePath("²x"))}, {ReleasePost.CodeHtml(HomePath("u²"))} or {ReleasePost.CodeHtml(HomePath("𝐀"))} "
			+ "| each fails 1 under C.UTF-8 |\n", post);
		Assert.Contains($"| Plant `{HomePath("runner/work/x")}` or `{HomePath("u/.nuget")}` | passes |\n", post);
		var (code, output) = AllPins(root);
		Assert.True(code == 0, output);
		Assert.Contains("ok   - Q38: no tracked file names a /home/ path but /home/runner or a placeholder\n", output);
	}

	// The card in docs/index.html is the first paragraph as plain text, so a code span's path comes back out of its <code> there. The card
	// writes each path the pattern finds with its slashes as entities: it renders the same text, and the page passes the pin too (#222's first
	// Done-when). The first paragraph is the AI summary's when there is one, else the PR description's.
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Run_APostWhoseFirstParagraphNamesAHomePath_ItsCardRendersItAndPassesEveryPin(bool fromSummary)
	{
		var root = CopyOfThisRepo();
		FakeGitHub gh = new();
		gh.Pulls[42]["merged_at"] = "2099-01-01T00:00:00Z";
		gh.Pulls[42]["title"] = "chore: Move some paths";
		var paragraph = $"Moves `{HomePath("someone/x")}` and `{HomePath("²x")}` to `~/x`, and keeps `{HomePath("runner/work")}`.";
		gh.Pulls[42]["body"] = fromSummary ? "Moves paths." : paragraph;

		Run(root, gh, summary: fromSummary ? paragraph + "\n" : null);

		var plain = $"Moves {HomePath("someone/x")} and {HomePath("²x")} to ~/x, and keeps {HomePath("runner/work")}.";
		var index = Read(Path.Join(root, "docs", "index.html"));
		var card = Regex.Match(index, "<p class=\"post-excerpt\">(.*)</p>");
		Assert.True(card.Success, index);
		Assert.Equal(plain, WebUtility.HtmlDecode(card.Groups[1].Value));
		Assert.Equal(ReleasePost.CardHtml(plain), card.Groups[1].Value);
		Assert.Contains($"keeps {HomePath("runner/work")}.", card.Groups[1].Value);
		var post = Read(Directory.GetFiles(Path.Join(root, "docs", "blogs"), "*-pr-42-*.md").Single());
		Assert.Contains(ReleasePost.CodeHtml(HomePath("someone/x")), post);
		var (code, output) = AllPins(root);
		Assert.True(code == 0, output);
		Assert.Contains("ok   - Q38: no tracked file names a /home/ path but /home/runner or a placeholder\n", output);
	}

	// A card with paths the pin reads in it: each one's slashes become entities, the rest is Html.Escape's, and it renders the text.
	[Fact]
	public void CardHtml_WritesEachHomePathsSlashesAsEntities_AndRendersTheText()
	{
		var plain = $"a < b: {HomePath("someone/x")}, {HomePath("u²")}, {HomePath("u")} and {HomePath("runner/x")} & more";

		var card = ReleasePost.CardHtml(plain);

		Assert.Equal(plain, WebUtility.HtmlDecode(card));
		Assert.Equal(
			$"a &lt; b: &#47;home&#47;someone/x, &#47;home&#47;u², {HomePath("u")} and {HomePath("runner/x")} &amp; more",
			card);
		Assert.DoesNotMatch(new Regex(HomePinPattern()), card);
	}
}
