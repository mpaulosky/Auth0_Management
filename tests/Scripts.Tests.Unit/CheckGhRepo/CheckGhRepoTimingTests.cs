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

	// The real deadline, which Main_ShfmtHangs_Fails fakes: a shfmt that sleeps past its 1 s timeout (in a child of its own, to hold
	// the tree kill to its word) is killed, both processes, and the call throws in about the timeout, not the 20 s the sleep would take.
	// The sleep is bounded and the Fact has a timeout, so a broken deadline fails the test rather than hanging the run.
	[Fact(Timeout = 60_000)]
	public async Task RunProcessDefault_ShfmtSleepsPastItsTimeout_KillsItAndThrows()
	{
		var pids = Path.Join(tmp, "pids");
		var call = SleepyShfmt($"sleep 20 &\necho \"$$ $!\" > {pids}\nwait\n");
		var clock = Stopwatch.StartNew();

		var error = await Task.Run(() => Assert.Throws<TimeoutException>(() => GhRepoChecker.RunProcessDefault(call)),
			TestContext.Current.CancellationToken);

		var elapsed = clock.Elapsed;
		var started = Pids(pids);
		try
		{
			Assert.Equal($"{call.Program} didn't exit in {call.Timeout}", error.Message);
			Assert.True(elapsed < TimeSpan.FromSeconds(10), $"took {elapsed}");
			Assert.Equal(2, started.Count);
			Assert.Empty(await StillRunning(started));
		}
		finally
		{
			KillAll(started);
		}
	}

	// The second deadline: a shfmt that exits at once but leaves a child holding its stdout open past the timeout. The call throws in
	// about the timeout instead of waiting the 20 s for the output to close.
	[Fact(Timeout = 60_000)]
	public async Task RunProcessDefault_ShfmtLeavesItsOutputOpenPastItsTimeout_Throws()
	{
		var pids = Path.Join(tmp, "pids");
		var call = SleepyShfmt($"sleep 20 &\necho \"$!\" > {pids}\nexit 0\n");
		var clock = Stopwatch.StartNew();

		var error = await Task.Run(() => Assert.Throws<TimeoutException>(() => GhRepoChecker.RunProcessDefault(call)),
			TestContext.Current.CancellationToken);

		var elapsed = clock.Elapsed;
		try
		{
			Assert.Equal($"{call.Program}'s output didn't close in {call.Timeout}", error.Message);
			Assert.True(elapsed < TimeSpan.FromSeconds(10), $"took {elapsed}");
		}
		finally
		{
			KillAll(Pids(pids));
		}
	}

	// A call to a fake shfmt running body, with a 1 s timeout, in tmp, with only PATH.
	ShfmtCall SleepyShfmt(string body) =>
		new(FakeShfmt(body), [], [], TimeSpan.FromSeconds(1), tmp, new Dictionary<string, string> { ["PATH"] = "/bin:/usr/bin" });

	// The pids a fake shfmt wrote, none if it didn't get that far.
	static List<int> Pids(string path) =>
		File.Exists(path) ? [.. File.ReadAllText(path).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse)] : [];

	// The pids still running after up to 5 s: a killed process is gone once it's reaped, which the kill doesn't wait for.
	static async Task<List<int>> StillRunning(List<int> pids)
	{
		var clock = Stopwatch.StartNew();
		while (true)
		{
			var running = pids.Where(Running).ToList();
			if (running.Count == 0 || clock.Elapsed > TimeSpan.FromSeconds(5))
				return running;
			await Task.Delay(100, TestContext.Current.CancellationToken);
		}
	}

	static bool Running(int pid)
	{
		try
		{
			using var process = Process.GetProcessById(pid);
			return !process.HasExited;
		}
		catch (ArgumentException)
		{
			return false;
		}
	}

	static void KillAll(List<int> pids)
	{
		foreach (var pid in pids)
		{
			try
			{
				using var process = Process.GetProcessById(pid);
				process.Kill();
			}
			catch (Exception error) when (error is ArgumentException or InvalidOperationException)
			{
				// It's gone.
			}
		}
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
