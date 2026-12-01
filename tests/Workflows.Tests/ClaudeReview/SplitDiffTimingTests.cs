using System.Diagnostics;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

using static Workflows.Tests.ClaudeReview.DiffStep;

namespace Workflows.Tests.ClaudeReview;

// The diff step's cases that time it: scans that were once quadratic or worse, and a git grep that hangs past its timeout. They run in
// the WallClock collection, alone, so other tests running beside them don't stretch what they time.
//
// Ported from .github/scripts/tests/test_claude_review_split_diff.py (#4); docs/migration/pytest-map-claude-review.tsv maps each case.
[Collection(DeadlineTests.WallClock)]
public class SplitDiffTimingTests
{
	const string Pins = "_actions/anthropics/act/v1/src/actor.ts (source of anthropics/act, which .github/workflows/ci.yml pins)";

	static readonly Dictionary<string, string> TwoFileAction = new() { ["action.yml"] = "runs: {}\n", ["src/actor.ts"] = "export function check() {}\n" };

	/// <summary>Runs the step for one case's repo, beside repo and sharing its runner's _actions; its headers and how long it took.</summary>
	static (List<string> Headers, TimeSpan Took) TimedCase(DiffRepo repo, string old, string updated)
	{
		using var @case = new DiffRepo { Workspace = repo.Workspace };
		@case.Base = @case.Commit(new() { [".github/workflows/ci.yml"] = old });
		var head = @case.Commit(new() { [".github/workflows/ci.yml"] = updated });
		var clock = Stopwatch.StartNew();
		var split = @case.Split(@case.Base, head);
		return (Headers(split), clock.Elapsed);
	}

	[Fact]
	public void DiffStep_ALongRunWithNoDot_DoesntSlowTheNamingScan()
	{
		// The scan was quadratic in a run of path characters with no ".ext" after it: this file took over ten seconds.
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["src/helper.py"] = "h = 1\n" });
		var blob = new string('x', Constant("MAX_CHANGED_FILE_BYTES") - 1000);
		var head = repo.Commit(new() { ["src/app.py"] = $"# uses src/helper.py\nDATA = '{blob}'\n" });

		var clock = Stopwatch.StartNew();
		var split = repo.Split(repo.Base, head);

		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), clock.Elapsed.ToString());
		Assert.Contains("src/helper.py (named by src/app.py)", Headers(split));
	}

	[Fact]
	public void DiffStep_AGrepThatTimesOutIn120Seconds_WarnsStillWritesTheDiffAndLeavesTheChangedFiles()
	{
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["lib/user.py"] = "import module_one\n" });
		var head = repo.Commit(new() { ["src/module_one.py"] = "x = 1\n" });
		var timeout = new Regex(@"\b120\b");
		Assert.True(timeout.IsMatch(Step.Run), "the grep's timeout is 120 seconds");
		// The same step with a one-second timeout, so the test needn't wait two minutes.
		using var shim = new GitShim("hang");

		var clock = Stopwatch.StartNew();
		var split = repo.Split(repo.Base, head, shim.Env, Step with { Run = timeout.Replace(Step.Run, "1") });

		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(30), clock.Elapsed.ToString());
		Assert.Single(shim.Greps());
		Assert.Matches(new Regex("^::warning::.+", RegexOptions.Multiline), split.Log);
		Assert.Contains("src/module_one.py", System.Text.Encoding.Latin1.GetString(split.Diff), StringComparison.Ordinal);
		Assert.Contains("src/module_one.py", File.ReadAllText(Path.Combine(split.Folder, "INDEX")), StringComparison.Ordinal);
		Assert.Equal(["src/module_one.py (changed in this PR)"], Headers(split));
	}

	[Fact]
	public void DiffStep_LongRunsOfBlanks_DontSlowThePinScan()
	{
		// The pin scan was cubic in a run of blank lines: 5,000 took over twenty seconds.
		using var repo = new DiffRepo();
		repo.RunnerActions(TwoFileAction);
		const string steps = "jobs:\n  b:\n    steps:\n";
		string[] runs = [new string('\n', 20000), new string(' ', 100000) + "\n", string.Concat(Enumerable.Repeat("\t \n", 10000))];
		for (var n = 0; n < runs.Length; n++)
		{
			// The blanks come last: before a uses: line the scan matches at once, and only a failed match backtracks.
			var (headers, took) = TimedCase(repo, steps + "      - uses: anthropics/act@v1\n" + runs[n],
				steps + "      - uses: anthropics/act@v1\n      - run: echo hi\n" + runs[n]);

			Assert.True(took < TimeSpan.FromSeconds(5), $"{n}: {took}");
			Assert.True(headers.Contains(Pins), $"{n}: {string.Join(" | ", headers)}");
		}
	}

	[Fact]
	public void DiffStep_ALongLineOfAnchors_DoesntSlowTheBlockScalarCheck()
	{
		// Finding a block scalar's header was quadratic in a line of "&- " tokens.
		using var repo = new DiffRepo();
		repo.RunnerActions(TwoFileAction);
		const string steps = "jobs:\n  b:\n    steps:\n      - uses: anthropics/act@v1\n";
		var header = "      key: " + string.Concat(Enumerable.Repeat("&a !t ", 15000)) + "|\n";
		// A comment line; a real header, with a note after its block; and the same header with the edit inside its block, where
		// following the pins shows the header was walked to its "|".
		(string Line, string Indent, bool Followed)[] cases = [
			("      # " + string.Concat(Enumerable.Repeat("&- ", 30000)) + "x\n", "      ", false),
			(header + "        text\n", "      ", false),
			(header, "        ", true),
		];
		for (var n = 0; n < cases.Length; n++)
		{
			var (line, indent, followed) = cases[n];
			var (headers, took) = TimedCase(repo, steps + line + indent + "# a\n", steps + line + indent + "# b\n");

			Assert.True(took < TimeSpan.FromSeconds(5), $"{n}: {took}");
			Assert.True(headers.Contains(Pins) == followed, $"{n}: {string.Join(" | ", headers)}");
		}
	}
}
