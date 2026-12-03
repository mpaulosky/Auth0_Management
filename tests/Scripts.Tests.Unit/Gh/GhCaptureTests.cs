using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

using Workflows.Tests.Support;

namespace Baseline.Tests;

// Script.Capture's deadline (#240). The tests that wait on it run alone, in ReleasePostTimingTests' collection, after the parallel
// tests: beside them, a busy machine could hold the shell back past the deadline before it writes its pids.
[Collection(nameof(ReleasePostTimingTests))]
public sealed class GhCaptureTests
{
	// The deadline the timeout tests give Capture: over 1000 times the 3 to 4 ms sh takes to start and write its pids on an idle machine
	// (the PR for #240 gives the command that timed it).
	static readonly TimeSpan Short = TimeSpan.FromSeconds(5);

	// How long a test lets Capture run before it calls Capture hung: 12 times Short.
	static readonly TimeSpan Hung = TimeSpan.FromSeconds(60);

	// The command the timeout tests' shells start in the background.
	static readonly string[] Sleeper = ["sleep", "600"];

	// A caller that names no deadline gets Script.Deadline, 2 minutes; one that names a deadline gets that one.
	[Fact]
	public void DeadlineOf_NoneNamed_IsTwoMinutes()
	{
		Assert.Equal(TimeSpan.FromMinutes(2), Script.Deadline);
		Assert.Equal(Script.Deadline, Script.DeadlineOf(null));
		Assert.Equal(TimeSpan.FromSeconds(5), Script.DeadlineOf(TimeSpan.FromSeconds(5)));
	}

	// DefaultDeadline is the tests' seam alone (the #7 part C ruling: a test that production never uses it). In the C# under .github, it
	// is named outside a comment only where Gh.cs, and its copy in post_claude_review.cs, declare it and where DeadlineOf reads it. So no
	// script sets it, and Capture has no fallback of its own past DeadlineOf's: the tests that set it hold what a caller naming no
	// deadline gets when it is unset too. A line that names it in code and in a comment after the code counts as code.
	[Fact]
	public void DefaultDeadline_InTheScripts_IsNamedOnlyInItsDeclarationAndDeadlineOf()
	{
		string[] expected =
		[
			"public static readonly AsyncLocal<TimeSpan?> DefaultDeadline = new();",
			"public static TimeSpan DeadlineOf(TimeSpan? deadline)",
			"var limit = deadline ?? DefaultDeadline.Value ?? Deadline;",
		];
		var named = new Dictionary<string, string[]>();
		foreach (var file in Directory.EnumerateFiles(Repo.Path(".github"), "*.cs", SearchOption.AllDirectories))
		{
			var lines = File.ReadAllLines(file);
			var at = Enumerable.Range(0, lines.Length)
				.Where(i => lines[i].Contains(nameof(Script.DefaultDeadline), StringComparison.Ordinal) && !lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal))
				.ToArray();
			// Each line naming it after the first, with the line two above it: DeadlineOf's signature, before its opening brace.
			if (at.Length > 0)
				named[Path.GetFileName(file)] = [lines[at[0]].Trim(), .. at.Skip(1).SelectMany(i => new[] { lines[Math.Max(i - 2, 0)].Trim(), lines[i].Trim() })];
		}

		Assert.Equal(["Gh.cs", "post_claude_review.cs"], named.Keys.Order(StringComparer.Ordinal));
		Assert.Equal(expected, named["Gh.cs"]);
		Assert.Equal(expected, named["post_claude_review.cs"]);
	}

	// DefaultDeadline, once set, stands in for Deadline when no deadline is named, and a named one still wins. It reaches a task started
	// after it was set, and not one started before, as a test running beside the one that sets it was.
	[Fact]
	public async Task DeadlineOf_DefaultDeadlineSet_StandsInForDeadlineHereOnly()
	{
		var gate = new TaskCompletionSource();
		var before = Task.Run(async () =>
		{
			await gate.Task;
			return Script.DeadlineOf(null);
		}, TestContext.Current.CancellationToken);
		Script.DefaultDeadline.Value = Short;
		try
		{
			var after = Task.Run(() => Script.DeadlineOf(null), TestContext.Current.CancellationToken);
			gate.SetResult();

			Assert.Equal(Short, Script.DeadlineOf(null));
			Assert.Equal(TimeSpan.FromSeconds(30), Script.DeadlineOf(TimeSpan.FromSeconds(30)));
			Assert.Equal(Short, await after);
			Assert.Equal(Script.Deadline, await before);
		}
		finally
		{
			Script.DefaultDeadline.Value = null;
		}
	}

	// A DefaultDeadline out of range is refused as a named one is: zero or less, or past int.MaxValue milliseconds.
	[Theory]
	[InlineData(0L)]
	[InlineData(-1L)]
	[InlineData(int.MaxValue * TimeSpan.TicksPerMillisecond + 1)]
	public void DeadlineOf_DefaultDeadlineOutOfRange_Throws(long ticks)
	{
		Script.DefaultDeadline.Value = TimeSpan.FromTicks(ticks);
		try
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => Script.DeadlineOf(null));
		}
		finally
		{
			Script.DefaultDeadline.Value = null;
		}
	}

	// The deadlines Task.Wait takes: from one tick up to int.MaxValue milliseconds.
	[Theory]
	[InlineData(1L)]
	[InlineData(int.MaxValue * TimeSpan.TicksPerMillisecond)]
	public void DeadlineOf_InRange_IsThatDeadline(long ticks) =>
			Assert.Equal(TimeSpan.FromTicks(ticks), Script.DeadlineOf(TimeSpan.FromTicks(ticks)));

	// A deadline of zero or less (Timeout.InfiniteTimeSpan among them, which Task.Wait reads as no deadline), or past int.MaxValue
	// milliseconds by as little as a tick, is refused before the program starts. Task.Wait refuses one a whole millisecond past, once the
	// program runs; DeadlineOf draws its line a tick sooner.
	[Theory]
	[InlineData(0L)]
	[InlineData(-1L)]
	[InlineData(-TimeSpan.TicksPerMillisecond)]
	[InlineData(int.MaxValue * TimeSpan.TicksPerMillisecond + 1)]
	public void ScriptCapture_DeadlineOutOfRange_ThrowsBeforeTheProgramStarts(long ticks)
	{
		if (OperatingSystem.IsWindows())
			Assert.Skip("sh isn't on Windows' PATH");
		using var folder = new TempFolder();
		var marker = folder.File("started");

		Assert.Throws<ArgumentOutOfRangeException>(() => Script.Capture(["sh", "-c", $"touch '{marker}'"], deadline: TimeSpan.FromTicks(ticks)));
		// Time for a program that did start to touch the marker. A start slower than that would let this test pass wrongly, not fail.
		Thread.Sleep(TimeSpan.FromSeconds(1));
		Assert.False(File.Exists(marker), "the program started");
	}

	// A child that never exits, with a child of its own: Capture gives up at its deadline with TimeoutExpired, which names the command, and
	// kills both. Capture runs on a task the test bounds, so a Capture with no deadline fails here instead of hanging the suite, and the
	// test kills whatever is left either way.
	[Fact]
	public async Task ScriptCapture_ChildNeverExits_TimesOutAndKillsTheTree()
	{
		if (!OperatingSystem.IsLinux())
			Assert.Skip("the scripts run on Linux, and Alive reads /proc");
		using var folder = new TempFolder();
		var pids = folder.File("pids");
		string[] argv = ["sh", "-c", $"sleep 600 & echo $$ $! > '{pids}'; wait"];

		var capture = Task.Run(() => Script.Capture(argv, deadline: Short), TestContext.Current.CancellationToken);
		try
		{
			var finished = await Task.WhenAny(capture, Task.Delay(Hung, TestContext.Current.CancellationToken));

			Assert.True(finished == capture, $"Capture still hadn't returned {Hung.TotalSeconds} seconds on");
			var error = await Assert.ThrowsAsync<TimeoutExpired>(() => capture);
			Assert.Equal($"Command '{string.Join(" ", argv)}' timed out after 5 seconds", error.Message);
			var left = Pids(pids);
			Assert.Equal(2, left.Length);
			Assert.All(left, pid => Assert.False(Alive(pid), $"process {pid} was left running"));
		}
		finally
		{
			KillLeft(pids, argv, Sleeper);
		}
	}

	// A child that closes both its outputs, then never exits, with a child of its own: the reads end at once, and the deadline still covers
	// the exit, so Capture gives up at it and kills both.
	[Fact]
	public async Task ScriptCapture_ChildClosesItsOutputsAndNeverExits_TimesOutAndKillsTheTree()
	{
		if (!OperatingSystem.IsLinux())
			Assert.Skip("the scripts run on Linux, and Alive reads /proc");
		using var folder = new TempFolder();
		var pids = folder.File("pids");
		string[] argv = ["sh", "-c", $"exec >&- 2>&-; sleep 600 & echo $$ $! > '{pids}'; wait"];

		var capture = Task.Run(() => Script.Capture(argv, deadline: Short), TestContext.Current.CancellationToken);
		try
		{
			var finished = await Task.WhenAny(capture, Task.Delay(Hung, TestContext.Current.CancellationToken));

			Assert.True(finished == capture, $"Capture still hadn't returned {Hung.TotalSeconds} seconds on");
			var error = await Assert.ThrowsAsync<TimeoutExpired>(() => capture);
			Assert.Equal($"Command '{string.Join(" ", argv)}' timed out after 5 seconds", error.Message);
			var left = Pids(pids);
			Assert.Equal(2, left.Length);
			Assert.All(left, pid => Assert.False(Alive(pid), $"process {pid} was left running"));
		}
		finally
		{
			KillLeft(pids, argv, Sleeper);
		}
	}

	// A child that exits but leaves a process holding one of its outputs open (stdout or stderr, the other sent to /dev/null): the deadline
	// covers each read too, so Capture doesn't wait on that process. Capture can't reach it (it is no longer under the child), so the test
	// kills it.
	[Theory]
	[InlineData("2>/dev/null")]
	[InlineData(">/dev/null")]
	public async Task ScriptCapture_OrphanHoldsOneOutput_TimesOut(string other)
	{
		if (!OperatingSystem.IsLinux())
			Assert.Skip("the scripts run on Linux");
		using var folder = new TempFolder();
		var pids = folder.File("pids");
		string[] argv = ["sh", "-c", $"sleep 600 {other} & echo $! > '{pids}'"];

		var capture = Task.Run(() => Script.Capture(argv, deadline: Short), TestContext.Current.CancellationToken);
		try
		{
			var finished = await Task.WhenAny(capture, Task.Delay(Hung, TestContext.Current.CancellationToken));

			Assert.True(finished == capture, $"Capture still hadn't returned {Hung.TotalSeconds} seconds on");
			var error = await Assert.ThrowsAsync<TimeoutExpired>(() => capture);
			Assert.Equal($"Command '{string.Join(" ", argv)}' timed out after 5 seconds", error.Message);
		}
		finally
		{
			KillLeft(pids, Sleeper);
		}
	}

	// A caller that names no deadline gets the default: Capture's and CheckOutput's alike, with DefaultDeadline set to Short so the test
	// doesn't wait the 2 minutes of Deadline (DeadlineOf_NoneNamed_IsTwoMinutes pins those). A Capture or CheckOutput that waited on a
	// deadline of its own instead would still be running at Hung.
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task ScriptCapture_NoDeadlineNamed_TimesOutAtTheDefault(bool checkOutput)
	{
		if (!OperatingSystem.IsLinux())
			Assert.Skip("the scripts run on Linux, and KillLeft reads /proc");
		using var folder = new TempFolder();
		var pids = folder.File("pids");
		string[] argv = ["sh", "-c", $"sleep 600 & echo $$ $! > '{pids}'; wait"];

		Script.DefaultDeadline.Value = Short;
		Task capture;
		try
		{
			capture = Task.Run(() => checkOutput ? Script.CheckOutput(argv) : Script.Capture(argv).Stdout, TestContext.Current.CancellationToken);
		}
		finally
		{
			Script.DefaultDeadline.Value = null;
		}
		try
		{
			var finished = await Task.WhenAny(capture, Task.Delay(Hung, TestContext.Current.CancellationToken));

			Assert.True(finished == capture, $"Capture still hadn't returned {Hung.TotalSeconds} seconds on");
			var error = await Assert.ThrowsAsync<TimeoutExpired>(() => capture);
			Assert.Equal($"Command '{string.Join(" ", argv)}' timed out after 5 seconds", error.Message);
		}
		finally
		{
			KillLeft(pids, argv, Sleeper);
		}
	}

	// A program that finishes in time: Capture returns its exit code and the bytes it wrote, as it did before it had a deadline.
	[Fact]
	public void ScriptCapture_ProgramFinishesInTime_ReturnsItsOutputAndCode()
	{
		if (OperatingSystem.IsWindows())
			Assert.Skip("sh isn't on Windows' PATH");

		var ran = Script.Capture(["sh", "-c", "printf 'out\\377'; printf err >&2; exit 3"], deadline: TimeSpan.FromSeconds(30));

		Assert.Equal(3, ran.Code);
		Assert.Equal(new byte[] { 0x6f, 0x75, 0x74, 0xff }, ran.Stdout);
		Assert.Equal("err"u8.ToArray(), ran.Stderr);
	}

	// A program that closes its outputs before it exits: Capture still waits for its exit, inside the deadline, for its exit code.
	[Fact]
	public void ScriptCapture_OutputsCloseBeforeTheExit_WaitsForTheExitCode()
	{
		if (OperatingSystem.IsWindows())
			Assert.Skip("sh isn't on Windows' PATH");

		var ran = Script.Capture(["sh", "-c", "printf out; exec >&- 2>&-; sleep 1; exit 3"], deadline: TimeSpan.FromSeconds(30));

		Assert.Equal(3, ran.Code);
		Assert.Equal("out"u8.ToArray(), ran.Stdout);
	}

	// A program that reads its stdin to the end: Capture closes it before anything waits, so the program sees its end at once, not at
	// the deadline.
	[Fact]
	public void ScriptCapture_ProgramReadsStdin_SeesItsEnd()
	{
		if (OperatingSystem.IsWindows())
			Assert.Skip("sh isn't on Windows' PATH");

		var ran = Script.Capture(["sh", "-c", "cat; echo done"], deadline: TimeSpan.FromSeconds(30));

		Assert.Equal(0, ran.Code);
		Assert.Equal("done\n"u8.ToArray(), ran.Stdout);
	}

	// KillLeft kills a pid only while it runs one of the commands named: the test's sh, started by the absolute path Which finds as
	// Capture starts it, and a sleep 600. A pid running anything else is left alone.
	[Fact]
	public void KillLeft_TheCommandsNamed_KillsThoseOnly()
	{
		if (!OperatingSystem.IsLinux())
			Assert.Skip("KillLeft reads /proc");
		using var folder = new TempFolder();
		var pids = folder.File("pids");
		string[] shell = ["sh", "-c", $"read line # {pids}"];
		using var sh = Start(shell, stdin: true);
		using var sleeper = Start(Sleeper);
		using var other = Start(["sleep", "601"]);
		try
		{
			File.WriteAllText(pids, $"{sh.Id} {sleeper.Id}\n{other.Id}\n");

			KillLeft(pids, shell, Sleeper);

			Assert.True(sh.WaitForExit(TimeSpan.FromSeconds(5)), "the test's sh was left running");
			Assert.True(sleeper.WaitForExit(TimeSpan.FromSeconds(5)), "sleep 600 was left running");
			Assert.False(other.WaitForExit(TimeSpan.FromSeconds(1)), "sleep 601, which the test didn't name, was killed");
		}
		finally
		{
			foreach (var process in new[] { sh, sleeper, other })
				if (!process.HasExited)
					process.Kill();
		}
	}

	// argv started as Capture starts it: the program by the absolute path Which finds, with stdin open when asked.
	static Process Start(IReadOnlyList<string> argv, bool stdin = false)
	{
		var start = new ProcessStartInfo(Script.Which(argv[0], Environment.GetEnvironmentVariable("PATH"))) { RedirectStandardInput = stdin, UseShellExecute = false };
		foreach (var arg in argv.Skip(1))
			start.ArgumentList.Add(arg);
		return Process.Start(start)!;
	}

	// The pids the shell wrote, once it has written them.
	static int[] Pids(string file)
	{
		var text = File.Exists(file) ? File.ReadAllText(file) : "";
		return [.. text.Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(pid => int.Parse(pid, CultureInfo.InvariantCulture))];
	}

	// Whether pid is a live process (a zombie isn't), waiting up to 5 seconds for a killed one to go.
	static bool Alive(int pid)
	{
		var clock = Stopwatch.StartNew();
		while (true)
		{
			string stat;
			try
			{
				stat = File.ReadAllText($"/proc/{pid}/stat");
			}
			catch (IOException)
			{
				return false;
			}
			if (stat[stat.LastIndexOf(')') + 2] == 'Z')
				return false;
			if (clock.Elapsed > TimeSpan.FromSeconds(5))
				return true;
			Thread.Sleep(50);
		}
	}

	// Kills each process in the pids file still running one of the commands named (its program matched by file name, as Capture starts
	// it by its absolute path), so a failing run leaves nothing behind either. A pid now running anything else, gone and reused, is left
	// alone.
	static void KillLeft(string file, params IReadOnlyList<string>[] commands)
	{
		foreach (var pid in Pids(file))
		{
			try
			{
				var running = File.ReadAllText($"/proc/{pid}/cmdline").TrimEnd('\0').Split('\0');
				if (!commands.Any(command => command[0] == Path.GetFileName(running[0]) && command.Skip(1).SequenceEqual(running.Skip(1))))
					continue;
				using var process = Process.GetProcessById(pid);
				process.Kill();
			}
			catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or Win32Exception)
			{
				// It is gone already.
			}
		}
	}
}
