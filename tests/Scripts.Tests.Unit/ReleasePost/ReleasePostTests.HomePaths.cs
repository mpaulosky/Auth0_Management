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

	// home_path_files' own pattern, read from config-pins.test.sh. A method, not a static field: if the line can't be read, only the tests that
	// use it fail, not the type initializer and with it every test in this partial class.
	static string HomePinPattern() =>
			Regex.Matches(File.ReadAllText(Path.Join(global::Repo.Root, ".github", "ci", "tests", "config-pins.test.sh")),
					@"^home_path_files\(\) \{\n(?:[^\n]*\n){0,3}?[^\n]*grep -lIP -- '([^']+)'", RegexOptions.Multiline)
				.Single().Groups[1].Value;

	[Fact]
	public void HomePathPattern_IsThePinsOwn() => Assert.Equal(ReleasePost.HomePathPattern, HomePinPattern());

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
			+ $"| Plant `{HomePath("runner/work/x")}` or `{HomePath("u/.nuget")}` | passes |\n";

		Run(root, gh);

		var post = Read(Directory.GetFiles(Path.Join(root, "docs", "blogs"), "*-pr-42-*.md").Single());
		Assert.Contains($"| Plant {ReleasePost.CodeHtml(HomePath("someone/x"))} | fails 1 |\n", post);
		Assert.Contains($"| Plant `{HomePath("runner/work/x")}` or `{HomePath("u/.nuget")}` | passes |\n", post);
		var (code, output) = AllPins(root);
		Assert.True(code == 0, output);
		Assert.Contains("ok   - Q38: no tracked file names a /home/ path but /home/runner or a placeholder\n", output);
	}
}
