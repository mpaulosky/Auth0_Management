using System.Diagnostics;

using Baseline.GhRepo;

namespace Baseline.Tests;

// The check_gh_repo tests that hold the checker to a wall-clock limit (and the one that sets GH_TOKEN in the test host's
// environment). They run alone, in ReleasePostTimingTests' collection, after the parallel tests: beside them, a busy machine
// would stretch what they time.
[Collection(nameof(ReleasePostTimingTests))]
public sealed class CheckGhRepoTimingTests : CheckGhRepoFixture
{
	[Fact]
	public void Untold_ALongFileOfShortLinesInLinearTime_Reads()
	{
		var clock = Stopwatch.StartNew();

		var found = Untold("export GH_REPO=o/r\n" + R("echo hi\n", 40_000) + "gh pr view 1\n");

		Assert.Empty(found);
		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(30), $"took {clock.Elapsed}");
	}

	[Fact]
	public void Untold_AFileOfHeredocHeadersWithoutATerminatorInLinearTime_Reads()
	{
		var clock = Stopwatch.StartNew();

		var found = Untold(R("cat <<EOF\n", 30_000) + "gh pr view 1\n");

		Assert.Equal([30_001], LinesOf(found));
		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(20), $"took {clock.Elapsed}");
	}

	[Fact]
	public void Untold_AFileOfContinuedLinesInLinearTime_Reads()
	{
		var clock = Stopwatch.StartNew();

		var found = Untold(R("x \\\n", 20_000) + "gh pr view 1\n");

		Assert.Equal([20_001], LinesOf(found));
		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(20), $"took {clock.Elapsed}");
	}

	[Fact]
	public void Untold_ALongChainOfLinesWithAQuotedHashInLinearTime_Reads()
	{
		var clock = Stopwatch.StartNew();

		var found = Untold(R("echo '#' \\\n", 20_000) + "gh pr view 1\n");

		Assert.Equal([20_001], LinesOf(found));
		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(20), $"took {clock.Elapsed}");
	}

	[Fact]
	public void Untold_AFileWithAnIfThatNeverHasAThenInLinearTime_Reads()
	{
		var text = "if x\n" + R("echo hi\n", 50_000) + "gh pr view 1\n";
		var clock = Stopwatch.StartNew();

		var found = Untold(text);

		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"took {clock.Elapsed}");
		Assert.Equal([50_002], LinesOf(found));
	}

	public static TheoryData<byte[]> BackslashRunsALongLineIsReadInOnePassCases => new()
	{
		{ B(R("#", 200000)) },
		{ B("# " + R("\\", 200000) + "x") },
		{ B("# " + R("\\", 200000)) },
		{ B(R("x", 200000) + "#\\") },
		{ B(R("x", 200000) + "\\") },
	};

	[Theory]
	[MemberData(nameof(BackslashRunsALongLineIsReadInOnePassCases))]
	public void BackslashRuns_ALongLine_IsReadInOnePass(byte[] line)
	{
		var data = B("a\n").Concat(line).Concat(B("\nb\n")).ToArray();
		var clock = Stopwatch.StartNew();

		var runs = GhRepoChecker.BackslashRuns(data);

		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(1), $"took {clock.Elapsed}");
		var stripped = line.Length;
		while (stripped > 0 && line[stripped - 1] == (byte)'\\')
			stripped--;
		var expected = stripped < line.Length && Array.IndexOf(line, (byte)'#', 0, stripped) >= 0
			? new Dictionary<(int Start, int End), int> { [(2 + stripped, 2 + line.Length)] = 2 }
			: [];
		Assert.Equal(expected, runs);
	}

	[Fact]
	public void CheckRepo_ShfmtItsVersionOnceAndRunsItInAnEmptyFolderWithOnlyPath_Asks()
	{
		var real = OnPath("shfmt");
		var log = Path.Join(tmp, "log");
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/a.sh"] = ToldScript, ["scripts/b.sh"] = ToldScript, [".editorconfig"] = "[*]\nindent_style = tab\n" });
		var fake = FakeShfmt($"printf \"%s|%s|%s\\n\" \"$1\" \"$PWD\" \"$(env | sed \"s/=.*//\" | sort | tr \"\\n\" \" \")\" >> {log}\nexec {real} \"$@\"\n");
		var token = Environment.GetEnvironmentVariable("GH_TOKEN");
		Environment.SetEnvironmentVariable("GH_TOKEN", "secret");
		IReadOnlyList<string> found;
		try
		{
			found = new GhRepoChecker { Shfmt = fake }.CheckRepo(repo);
		}
		finally
		{
			Environment.SetEnvironmentVariable("GH_TOKEN", token);
		}

		var calls = File.ReadAllLines(log).Select(line => line.Split('|')).ToList();
		Assert.Empty(found);
		Assert.Equal(["--version", "-ln", "-ln"], calls.Select(call => call[0]));
		var folder = Assert.Single(calls.Select(call => call[1]).Distinct());
		Assert.Empty(Directory.EnumerateFileSystemEntries(folder));
		foreach (var call in calls)
		{
			var names = call[2].Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
			Assert.Contains("PATH", names);
			Assert.Subset(new HashSet<string> { "PATH", "PWD", "OLDPWD", "SHLVL", "_" }, names);
		}
	}
}
