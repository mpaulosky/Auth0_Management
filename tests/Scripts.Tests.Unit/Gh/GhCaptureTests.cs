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
	// The deadline the timeout tests give Capture. sh starts and writes its pids in 3 to 4 ms on an idle machine (measured for #240), so
	// 5 seconds is over 1000 times that.
	static readonly TimeSpan Short = TimeSpan.FromSeconds(5);

	// How long a test lets Capture run before it calls Capture hung: 12 times Short.
	static readonly TimeSpan Hung = TimeSpan.FromSeconds(60);

	// A caller that names no deadline gets Script.Deadline, 2 minutes; one that names a deadline gets that one.
	[Fact]
	public void DeadlineOf_NoneNamed_IsTwoMinutes()
	{
		Assert.Equal(TimeSpan.FromMinutes(2), Script.Deadline);
		Assert.Equal(Script.Deadline, Script.DeadlineOf(null));
		Assert.Equal(TimeSpan.FromSeconds(5), Script.DeadlineOf(TimeSpan.FromSeconds(5)));
	}

	// The deadlines Task.Wait takes: from one tick up to int.MaxValue milliseconds.
	[Theory]
	[InlineData(1L)]
	[InlineData(int.MaxValue * TimeSpan.TicksPerMillisecond)]
	public void DeadlineOf_InRange_IsThatDeadline(long ticks) =>
			Assert.Equal(TimeSpan.FromTicks(ticks), Script.DeadlineOf(TimeSpan.FromTicks(ticks)));

	// A deadline of zero or less (Timeout.InfiniteTimeSpan among them), or past int.MaxValue milliseconds, is refused before the program
	// starts, so nothing is left running when Task.Wait would have refused it.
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
		// Time for a program that did start to touch the marker. A slow start could only miss a program that started, never fail this test.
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
			KillLeft(pids);
		}
	}

	// A child that exits but leaves a process holding its output open: the deadline covers the reads too, so Capture doesn't wait on that
	// process. Capture can't reach it (it is no longer under the child), so the test kills it.
	[Fact]
	public async Task ScriptCapture_OrphanHoldsTheOutput_TimesOut()
	{
		if (!OperatingSystem.IsLinux())
			Assert.Skip("the scripts run on Linux");
		using var folder = new TempFolder();
		var pids = folder.File("pids");
		string[] argv = ["sh", "-c", $"sleep 600 & echo $! > '{pids}'"];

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
			KillLeft(pids);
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

	// Kills every process in the pids file that is still running, so a failing run leaves nothing behind either. A pid whose process
	// is no longer the test's sh or sleep (gone, and the pid reused) is left alone.
	static void KillLeft(string file)
	{
		foreach (var pid in Pids(file))
		{
			try
			{
				var program = File.ReadAllText($"/proc/{pid}/cmdline").Split('\0')[0];
				if (program is not ("sh" or "sleep"))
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
