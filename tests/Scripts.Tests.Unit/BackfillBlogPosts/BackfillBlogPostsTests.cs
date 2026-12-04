using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;

namespace Baseline.Tests;

// Tests of this repo's .github/scripts/BackfillBlogPosts.cs, one method each (named Method_Scenario_Expected), on throwaway folders: the
// script's behaviour first, then tests that only the C# port needs. A test that gives a post an AI summary hands Run the summaries
// ReadSummaries would read, one that replaces run or sleep hands Command or Run a stand-in, and the log writer Run takes holds what the
// script prints.
public sealed class BackfillBlogPostsTests : IDisposable
{
	const string Repo = "octo/demo";

	// A folder of the test's own, removed when it ends.
	readonly string tmp = Directory.CreateTempSubdirectory("backfill-blog-posts.").FullName;

	public void Dispose() => Directory.Delete(tmp, true);

	static JsonObject Release(string tag, long? pr, string published = "2026-09-20T10:00:00Z") => new()
	{
		["tag_name"] = tag,
		["name"] = $"Release {tag}",
		["published_at"] = published,
		["body"] = pr is not null ? $"Source PR: #{pr}\nSource PR URL: https://github.com/{Repo}/pull/{pr}\n" : "Notes.\n",
	};

	// Three releases for PRs 1, 2 (Dependabot) and 4, and one without a source PR.
	class FakeGitHub : IReleaseGitHub
	{
		public readonly Dictionary<long, JsonObject> Pulls = new()
		{
			[1] = new() { ["number"] = 1, ["title"] = "chore: First", ["body"] = "One.", ["merged_at"] = "2026-09-18T10:00:00Z" },
			[2] = new()
			{
				["number"] = 2,
				["title"] = "Bump codeql-action",
				["body"] = "Bumps.",
				["merged_at"] = "2026-09-19T10:00:00Z",
				["user"] = new JsonObject { ["login"] = "dependabot[bot]" },
			},
			[4] = new() { ["number"] = 4, ["title"] = "feat: Fourth", ["body"] = "Four.", ["merged_at"] = "2026-09-20T10:00:00Z" },
		};

		public readonly List<JsonObject> ReleasesData =
		[
			Release("v0.0.4", 4, "2026-09-20T11:00:00Z"),
			Release("v0.0.2", 2, "2026-09-19T11:00:00Z"),
			Release("v0.0.1", 1, "2026-09-18T11:00:00Z"),
			Release("v0.0.0", null, "2026-09-17T11:00:00Z"),
		];

		public readonly List<long> Pulled = [];

		public FakeGitHub()
		{
			foreach (var (number, pr) in Pulls)
				pr["html_url"] = $"https://github.com/{Repo}/pull/{number}";
		}

		public JsonNode? Pull(long number)
		{
			Pulled.Add(number);
			return Pulls[number].DeepClone();
		}

		public string PullTitle(BigInteger number) => (string)Pulls[(long)number]["title"]!;

		public List<JsonNode?> Commits(long number) =>
				[new JsonObject { ["sha"] = string.Concat(Enumerable.Repeat(number.ToString(System.Globalization.CultureInfo.InvariantCulture), 7)), ["commit"] = new JsonObject { ["message"] = $"change {number}" } }];

		public List<JsonNode?> Files(long number) =>
				[new JsonObject { ["filename"] = $"src/{number}.cs", ["additions"] = 1, ["deletions"] = 0, ["patch"] = "+x" }];

		public virtual List<JsonNode?> Releases() => [.. ReleasesData.Select(release => release.DeepClone())];
	}

	static void Write(string path, string text)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, text);
	}

	static string Read(string path) => File.ReadAllText(path);

	static string MakeRepo(string root)
	{
		Directory.CreateDirectory(Path.Join(root, "docs", "blogs"));
		Write(Path.Join(root, "README.md"), "# Demo\n\n## Releases\n\n<!-- RELEASES_START -->\nold\n<!-- RELEASES_END -->\n");
		Write(Path.Join(root, "docs", "README.md"), "# Demo\n");
		Write(Path.Join(root, "docs", "index.html"),
				"<!-- RELEASES_HTML_START -->\n<!-- RELEASES_HTML_END -->\n<!-- BLOGS_HTML_START -->\n<!-- BLOGS_HTML_END -->\n");
		return root;
	}

	static SortedDictionary<string, string> ReadAll(string root) =>
			new(Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).ToDictionary(path => Path.GetRelativePath(root, path), Read), StringComparer.Ordinal);

	static List<string> Posts(string root) =>
			[.. Directory.EnumerateFiles(Path.Join(root, "docs", "blogs"), "*-pr-*.md").Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)];

	static string BlogDir(string root) => Path.Join(root, "docs", "blogs");

	static HashSet<BigInteger> Set(params long[] numbers) => [.. numbers.Select(n => (BigInteger)n)];

	static List<BigInteger> List(params long[] numbers) => [.. numbers.Select(n => (BigInteger)n)];

	static List<(BigInteger, string)> Selected(params (long Pr, string Tag)[] pairs) => [.. pairs.Select(pair => ((BigInteger)pair.Pr, pair.Tag))];

	static List<(BigInteger, string)> Select(string blogDir, bool regenerate = false, ISet<BigInteger>? only = null) =>
			[.. BackfillBlogPosts.SelectReleases(new FakeGitHub().Releases(), blogDir, TextWriter.Null, regenerate, only).Select(pair => (pair.Pr, pair.Tag))];

	static List<BigInteger> Run(string root, IReleaseGitHub gh, bool regenerate = false, IReadOnlyDictionary<long, string>? summaries = null,
			ISet<BigInteger>? waitFor = null, Action<int>? sleep = null, TextWriter? log = null, string? promptsDir = null) =>
			BackfillBlogPosts.Run(Repo, gh, root, regenerate, summaries: summaries, promptsDir: promptsDir, waitFor: waitFor, sleep: sleep ?? (_ => { }),
				log: log ?? TextWriter.Null);

	public static TheoryData<string?, long[]?> PrNumbers => new()
	{
		{ "", null },
		{ "  ", null },
		{ null, null },
		{ "1", [1] },
		{ "1, 3,#4 ,", [1, 3, 4] },
	};

	[Theory]
	[MemberData(nameof(PrNumbers))]
	public void ParsePrNumbers_Text_ReturnsTheNumbersOrNull(string? text, long[]? expected)
	{
		var parsed = BackfillBlogPosts.ParsePrNumbers(text);

		if (expected is null)
			Assert.Null(parsed);
		else
			Assert.Equal(Set(expected).Order(), parsed!.Order());
	}

	[Fact]
	public void ParsePrNumbers_NonNumericEntry_Throws()
	{
		Assert.Throws<PrNumbersError>(() => BackfillBlogPosts.ParsePrNumbers("1, two"));
	}

	[Fact]
	public void SelectReleases_ReleasesWithoutAPost_SelectsThemOldestFirst()
	{
		var blogDir = BlogDir(MakeRepo(tmp));
		Write(Path.Join(blogDir, "2026-09-19-pr-2-bump.md"), "post\n");
		var selected = Select(blogDir);
		Assert.Equal(Selected((1, "v0.0.1"), (4, "v0.0.4")), selected);
	}

	[Fact]
	public void SelectReleases_Regenerate_SelectsEveryReleaseWithASourcePr()
	{
		var blogDir = BlogDir(MakeRepo(tmp));
		Write(Path.Join(blogDir, "2026-09-19-pr-2-bump.md"), "post\n");
		var selected = Select(blogDir, regenerate: true);
		Assert.Equal(Selected((1, "v0.0.1"), (2, "v0.0.2"), (4, "v0.0.4")), selected);
	}

	[Fact]
	public void SelectReleases_PrNumbersGiven_LimitsTheSelectionToThem()
	{
		var blogDir = BlogDir(MakeRepo(tmp));
		var selected = Select(blogDir, regenerate: true, only: Set(2, 99));
		Assert.Equal(Selected((2, "v0.0.2")), selected);
	}

	[Fact]
	public void SelectReleases_PostForPr1_DoesNotCountForPr10()
	{
		var blogDir = BlogDir(MakeRepo(tmp));
		Write(Path.Join(blogDir, "2026-09-18-pr-10-other.md"), "post\n");
		Assert.Contains(((BigInteger)1, "v0.0.1"), Select(blogDir));
	}

	[Fact]
	public void Run_MissingPosts_WritesThemWithTheExistingTags()
	{
		MakeRepo(tmp);
		var written = Run(tmp, new FakeGitHub());

		Assert.Equal(List(1, 2, 4), written);
		Assert.Equal(["2026-09-18-pr-1-chore-first.md", "2026-09-19-pr-2-bump-codeql-action.md", "2026-09-20-pr-4-feat-fourth.md"], Posts(tmp));
		var fourth = Read(Path.Join(BlogDir(tmp), "2026-09-20-pr-4-feat-fourth.md"));
		Assert.Contains("- **Release tag:** `v0.0.4`", fourth);
		Assert.Contains("## Commits", fourth);
		Assert.Contains("## Files changed", fourth);

		var index = Read(Path.Join(BlogDir(tmp), "README.md"));
		Assert.True(index.IndexOf("pr-4-", StringComparison.Ordinal) is var four and >= 0 && four < index.IndexOf("pr-2-", StringComparison.Ordinal));
		Assert.True(index.IndexOf("pr-2-", StringComparison.Ordinal) < index.IndexOf("pr-1-", StringComparison.Ordinal));

		var readme = Read(Path.Join(tmp, "README.md"));
		Assert.DoesNotContain("old", readme);
		Assert.Contains($"| [v0.0.4](https://github.com/{Repo}/releases/tag/v0.0.4) | 2026-09-20 | feat: Fourth | [Post](", readme);
		Assert.Contains("| [v0.0.0](https://github.com/octo/demo/releases/tag/v0.0.0) | 2026-09-17 | Release v0.0.0 | — |", readme);
		Assert.Equal(readme, Read(Path.Join(tmp, "docs", "README.md")));

		var html = Read(Path.Join(tmp, "docs", "index.html"));
		Assert.Equal(3, html.Split("\">Post</a>").Length - 1);
		Assert.Contains($"<a href=\"https://github.com/{Repo}/pull/2\">PR #2</a>", html);
	}

	[Fact]
	public void Run_DependabotRelease_WritesItsPostWithoutASummary()
	{
		MakeRepo(tmp);
		// The summary's email redaction reads pin_email's pattern from the repo's config-pins.test.sh, under the run's root.
		var pin = Path.Join(tmp, ReleasePost.EmailPinFile);
		Directory.CreateDirectory(Path.GetDirectoryName(pin)!);
		File.Copy(global::Repo.Path(ReleasePost.EmailPinFile), pin);

		Run(tmp, new FakeGitHub(), summaries: new Dictionary<long, string> { [1] = "A summary.", [2] = "A summary." });
		Assert.DoesNotContain("## Summary", Py.SplitLines(Read(Path.Join(BlogDir(tmp), "2026-09-19-pr-2-bump-codeql-action.md"))));
		Assert.Contains("## Summary", Py.SplitLines(Read(Path.Join(BlogDir(tmp), "2026-09-18-pr-1-chore-first.md"))));
	}

	[Fact]
	public void Run_SecondRunWithoutRegenerate_ChangesNothing()
	{
		MakeRepo(tmp);
		Run(tmp, new FakeGitHub());
		var first = ReadAll(tmp);

		FakeGitHub gh = new();
		Assert.Empty(Run(tmp, gh));
		Assert.Empty(gh.Pulled);
		Assert.Equal(first, ReadAll(tmp));
	}

	[Fact]
	public void Run_NoMissingPosts_StillCopiesAnEditedReadmeToDocs()
	{
		// A README-only PR merged with [skip-release] releases nothing, so every Release already has its post; docs/README.md must still
		// follow README.md.
		MakeRepo(tmp);
		Run(tmp, new FakeGitHub());
		var readme = Path.Join(tmp, "README.md");
		Write(readme, Read(readme) + "\n## Usage\n\nSee [the guide](docs/guide.md).\n");

		FakeGitHub gh = new();
		Assert.Empty(Run(tmp, gh));
		Assert.Empty(gh.Pulled);
		Assert.Contains("See [the guide](guide.md).", Read(Path.Join(tmp, "docs", "README.md")));

		// A repeated run changes nothing, so the docs job opens no PR.
		var first = ReadAll(tmp);
		Run(tmp, new FakeGitHub());
		Assert.Equal(first, ReadAll(tmp));
	}

	[Fact]
	public void Run_Regenerate_ReplacesOldFormatPosts()
	{
		var blogDir = BlogDir(MakeRepo(tmp));
		const string old = "2026-09-17-pr-1-chore-first.md";
		Write(Path.Join(blogDir, old), "---\npost_title: \"chore: First\"\n---\n## chore: First\n");

		Assert.Equal(List(1, 2, 4), Run(tmp, new FakeGitHub(), regenerate: true));
		Assert.DoesNotContain(old, Posts(tmp));
		Assert.Contains("2026-09-18-pr-1-chore-first.md", Posts(tmp));
		Assert.DoesNotContain(old, Read(Path.Join(blogDir, "README.md")));
	}

	[Fact]
	public void Run_RegenerateTwice_ChangesNothing()
	{
		MakeRepo(tmp);
		Run(tmp, new FakeGitHub(), regenerate: true);
		var first = ReadAll(tmp);
		Run(tmp, new FakeGitHub(), regenerate: true);
		Assert.Equal(first, ReadAll(tmp));
	}

	// main(argv) with run replaced, in an environment of the given variables alone.
	static BackfillBlogPosts.Inputs CallMain(string[] argv, Dictionary<string, string>? environment = null)
	{
		BackfillBlogPosts.Inputs? seen = null;
		var code = BackfillBlogPosts.Command(argv, TextWriter.Null, TextWriter.Null, inputs => seen = inputs, name => environment?.GetValueOrDefault(name));
		Assert.Equal(0, code);
		return seen!;
	}

	[Fact]
	public void Command_Inputs_PassesThemToRun()
	{
		var calls = CallMain(["--repo", Repo, "--regenerate", "true", "--pr-numbers", "3, 1"], new() { ["ANTHROPIC_API_KEY"] = " sk-test " });

		Assert.Equal(Repo, calls.Repository);
		Assert.True(calls.Regenerate);
		Assert.Equal(Set(1, 3).Order(), calls.Only!.Order());
		Assert.Null(calls.SummariesDir);
		Assert.Null(calls.SummaryPrs);
		Assert.Null(calls.PromptsDir);
		Assert.Equal(ReleasePost.DefaultModel, calls.Model);
		Assert.Null(calls.WaitFor);
	}

	[Fact]
	public void Command_SummariesOptions_PassesThemToRun()
	{
		var calls = CallMain(["--repo", Repo, "--summaries-dir", "/tmp/s", "--summary-prs", "4, 1"]);

		Assert.Equal("/tmp/s", calls.SummariesDir);
		Assert.Equal(Set(1, 4).Order(), calls.SummaryPrs!.Order());
	}

	// The docs job always names the list, empty when the prompts job wrote no prompt: then no summary is kept, whatever the folder holds.
	[Fact]
	public void Command_AnEmptySummaryPrs_IsAnEmptyListNotNoLimit()
	{
		var calls = CallMain(["--repo", Repo, "--summaries-dir", "/tmp/s", "--summary-prs", ""]);

		Assert.NotNull(calls.SummaryPrs);
		Assert.Empty(calls.SummaryPrs);
	}

	[Fact]
	public void Command_PromptsDir_PassesItToRun()
	{
		var calls = CallMain(["--repo", Repo, "--prompts-dir", "/tmp/p", "--wait-for-prs", "4"]);

		Assert.Equal("/tmp/p", calls.PromptsDir);
		Assert.Equal(Set(4).Order(), calls.WaitFor!.Order());
	}

	[Fact]
	public void Command_PromptsDirWithSummariesDir_IsAUsageError()
	{
		StringWriter stderr = new();
		var ran = false;

		var code = BackfillBlogPosts.Command(["--repo", Repo, "--prompts-dir", "/tmp/p", "--summaries-dir", "/tmp/s"], TextWriter.Null, stderr, _ => ran = true, _ => null);

		Assert.Equal(2, code);
		Assert.False(ran);
		Assert.Contains("--prompts-dir and --summaries-dir", stderr.ToString());
	}

	// The prompts job's run: a prompt for each post the docs job will write, Dependabot's aside, and no post or table.
	[Fact]
	public void Run_PromptsDir_WritesAPromptPerMissingPost_AndNoDocs()
	{
		MakeRepo(tmp);
		var before = ReadAll(tmp);
		var prompts = Directory.CreateTempSubdirectory("backfill-prompts.").FullName;
		try
		{
			var written = Run(tmp, new FakeGitHub(), promptsDir: prompts);

			Assert.Equal(List(1, 4), written);
			Assert.Equal(["1.txt", "4.txt"], Directory.EnumerateFileSystemEntries(prompts).Select(Path.GetFileName).Order(StringComparer.Ordinal));
			Assert.StartsWith("Write a 3-5 sentence narrative summary", Read(Path.Join(prompts, "1.txt")));
			Assert.Contains("<title>chore: First</title>", Read(Path.Join(prompts, "1.txt")));
			Assert.Equal(before, ReadAll(tmp));
		}
		finally
		{
			Directory.Delete(prompts, true);
		}
	}

	// Lists v0.0.4 (PR 4) only from the given call on, like a just-published Release.
	sealed class LaggingGitHub(int listedFromCall) : FakeGitHub
	{
		public int Calls;

		public override List<JsonNode?> Releases()
		{
			Calls++;
			var listed = base.Releases();
			return Calls < listedFromCall ? [.. listed.Where(release => (string?)release!["tag_name"] != "v0.0.4")] : listed;
		}
	}

	[Fact]
	public void Run_JustPublishedReleaseMissing_ListsAgainUntilItAppears()
	{
		MakeRepo(tmp);
		LaggingGitHub gh = new(3);
		List<int> slept = [];

		var written = Run(tmp, gh, waitFor: Set(4), sleep: slept.Add);

		Assert.Equal(List(1, 2, 4), written);
		Assert.Equal([BackfillBlogPosts.WaitDelay, BackfillBlogPosts.WaitDelay], slept);
		Assert.Contains("[v0.0.4]", Read(Path.Join(tmp, "README.md")));
	}

	[Fact]
	public void Run_ReleaseListing_UsesTheSameListingForTheTables()
	{
		MakeRepo(tmp);
		LaggingGitHub gh = new(2);

		Run(tmp, gh, waitFor: Set(4), sleep: _ => { });

		// One listing that lacked v0.0.4, one that had it; the tables reuse the second.
		Assert.Equal(2, gh.Calls);
		Assert.Contains("[v0.0.4]", Read(Path.Join(tmp, "README.md")));
	}

	[Fact]
	public void Run_ReleaseNeverAppears_WritesWhatIsListed()
	{
		MakeRepo(tmp);
		LaggingGitHub gh = new(99);
		List<int> slept = [];
		StringWriter log = new();

		var written = Run(tmp, gh, waitFor: Set(4), sleep: slept.Add, log: log);

		Assert.Equal(List(1, 2), written);
		Assert.Equal(BackfillBlogPosts.WaitAttempts, gh.Calls);
		Assert.Equal(BackfillBlogPosts.WaitAttempts - 1, slept.Count);
		Assert.Contains("::warning::No Release is listed yet for PR #4", log.ToString());
	}

	[Fact]
	public void Run_NoWaitFor_ListsOnce()
	{
		MakeRepo(tmp);
		LaggingGitHub gh = new(99);

		var written = Run(tmp, gh, sleep: _ => Assert.Fail("slept"));

		Assert.Equal(List(1, 2), written);
		Assert.Equal(1, gh.Calls);
	}

	[Fact]
	public void Command_WaitForPrs_PassesThemToRun()
	{
		var seen = CallMain(["--repo", Repo, "--wait-for-prs", "187, #188"]);

		Assert.Equal(Set(187, 188).Order(), seen.WaitFor!.Order());
	}

	// The port's own.

	[Theory]
	[InlineData("#٣, 001", new long[] { 3, 1 })]
	[InlineData("#, ,", null)]
	[InlineData("𝟓", new long[] { 5 })]
	public void ParsePrNumbers_UnicodeDigits_ReadsThemAsPythonDoes(string text, long[]? expected)
	{
		// Arabic-Indic and astral decimal digits are digits to both, and leading zeros are int()'s.
		var parsed = BackfillBlogPosts.ParsePrNumbers(text);

		if (expected is null)
			Assert.Null(parsed);
		else
			Assert.Equal(Set(expected).Order(), parsed!.Order());
	}

	[Theory]
	[InlineData("²", "invalid literal for int() with base 10: '²'")]
	[InlineData("1, two", "pr_numbers must be comma-separated PR numbers, got '1, two'")]
	[InlineData("1;2", "pr_numbers must be comma-separated PR numbers, got '1;2'")]
	[InlineData("# 3", "pr_numbers must be comma-separated PR numbers, got '# 3'")]
	public void ParsePrNumbers_NotANumber_FailsWithPythonsError(string text, string message)
	{
		// ² is a digit to str.isdigit() but not to int(), so its error is int()'s.
		var error = Assert.Throws<PrNumbersError>(() => BackfillBlogPosts.ParsePrNumbers(text));

		Assert.Equal(message, error.Message);
	}

	[Theory]
	[InlineData(" TRUE ", true)]
	[InlineData("yes", false)]
	[InlineData("false", false)]
	public void Command_RegenerateInput_IsTrueOnlyForTrueInAnyCase(string value, bool regenerate)
	{
		Assert.Equal(regenerate, CallMain(["--repo", Repo, "--regenerate", value]).Regenerate);
	}

	[Fact]
	public void Command_RepositoryVariables_PrefersRepositoryOverGithubRepository()
	{
		Assert.Equal("o/one", CallMain([], new() { ["REPOSITORY"] = "o/one", ["GITHUB_REPOSITORY"] = "o/two" }).Repository);
		Assert.Equal("o/two", CallMain([], new() { ["REPOSITORY"] = "", ["GITHUB_REPOSITORY"] = "o/two" }).Repository);
		Assert.Equal("o/three", CallMain(["--repo", "o/three"], new() { ["REPOSITORY"] = "o/one" }).Repository);
	}

	[Theory]
	[InlineData(new string[0], "--repo is required when REPOSITORY and GITHUB_REPOSITORY are unset")]
	[InlineData(new[] { "--repo", "" }, "--repo is required when REPOSITORY and GITHUB_REPOSITORY are unset")]
	[InlineData(new[] { "--repo", "o/app", "--wait-for-prs", "1;2" }, "pr_numbers must be comma-separated PR numbers, got '1;2'")]
	public void Command_UsageError_ExitsTwoWithTheWrappedUsage(string[] argv, string message)
	{
		StringWriter stdout = new(), stderr = new();

		var code = BackfillBlogPosts.Command(argv, stdout, stderr, _ => Assert.Fail("ran"), _ => null);

		Assert.Equal(2, code);
		Assert.Equal("", stdout.ToString());
		Assert.Equal("usage: backfill_blog_posts.cs [-h] [--regenerate REGENERATE]\n                              [--pr-numbers PR_NUMBERS]\n"
				+ "                              [--wait-for-prs WAIT_FOR_PRS] [--repo REPO]\n"
				+ "                              [--summaries-dir SUMMARIES_DIR]\n"
				+ "                              [--summary-prs SUMMARY_PRS]\n"
				+ $"                              [--prompts-dir PROMPTS_DIR]\nbackfill_blog_posts.cs: error: {message}\n", stderr.ToString());
	}

	[Fact]
	public void SelectReleases_UnmarkedRelease_SkipsItWithANotice()
	{
		StringWriter log = new();

		BackfillBlogPosts.SelectReleases(new FakeGitHub().Releases(), BlogDir(MakeRepo(tmp)), log);

		Assert.Equal("::notice::v0.0.0 has no 'Source PR: #n' line; skipping it.\n", log.ToString());
	}

	[Fact]
	public void Run_EveryPostWritten_SaysItRefreshesTheTablesOnly()
	{
		MakeRepo(tmp);
		Run(tmp, new FakeGitHub());
		StringWriter log = new();

		Run(tmp, new FakeGitHub(), log: log);

		Assert.Contains("Every selected release already has a blog post; refreshing the tables only.\n", log.ToString());
	}

	[Fact]
	public void ListedReleasesOf_Waiting_NamesTheMissingPrsInOrderAndTheDelay()
	{
		LaggingGitHub gh = new(2);
		StringWriter log = new();

		BackfillBlogPosts.ListedReleasesOf(gh, Set(9, 4, 7), log, attempts: 2, sleep: _ => { });

		Assert.Equal("The Release for PR #4, #7, #9 isn't listed yet; listing again in 2s.\n"
				+ "::warning::No Release is listed yet for PR #7, #9; writing posts for the listed ones only.\n", log.ToString());
	}

	// #209: a PR whose title names a term the config pins forbid gets the neutral title "PR #<n>" in its post (#206), and in the release
	// tables too: README.md, docs/README.md and docs/index.html, on the run that writes its post and on a later table-only refresh, which
	// reads the title again from the API.
	[Fact]
	public void Run_APrTitleNamesAForbiddenTerm_TheReleaseTablesUseTheNeutralTitle()
	{
		// Arrange
		var root = MakeRepo(tmp);
		ReleasePostTests.CopyPostChecks(root);
		FakeGitHub gh = new();
		gh.Pulls[4]["title"] = $"feat: Drop the {ReleasePostTests.Term} label";
		string[] tables = ["README.md", Path.Join("docs", "README.md"), Path.Join("docs", "index.html")];

		// Act
		Run(root, gh);
		var first = tables.ToDictionary(table => table, table => Read(Path.Join(root, table)));
		Run(root, gh);

		// Assert
		foreach (var table in tables)
		{
			foreach (var text in new[] { first[table], Read(Path.Join(root, table)) })
			{
				Assert.DoesNotContain(ReleasePostTests.Term, text, StringComparison.OrdinalIgnoreCase);
				Assert.Contains("PR #4", text);
			}
		}
		Assert.Contains("| [v0.0.4](https://github.com/octo/demo/releases/tag/v0.0.4) | 2026-09-20 | PR #4 |", Read(Path.Join(root, "README.md")));
		Assert.Contains("| [v0.0.1](https://github.com/octo/demo/releases/tag/v0.0.1) | 2026-09-18 | chore: First |", Read(Path.Join(root, "README.md")));
	}
}
