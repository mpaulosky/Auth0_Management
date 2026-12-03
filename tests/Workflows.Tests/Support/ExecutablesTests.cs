using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.ExceptionServices;

namespace Workflows.Tests.Support;

// The executables a test makes and then runs (#283): what Executables.Write leaves, how it runs install, and that starting the file at
// once never fails with ETXTBSY.
public class ExecutablesTests
{
	const int TextFileBusy = 26;

	static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

	[Theory]
	[InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute)]
	[InlineData(UnixFileMode.UserRead | UnixFileMode.UserExecute)]
	[InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite)]
	[InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute)]
	public void Write_AText_LeavesItsUtf8BytesWithTheMode_AndNothingElseBesideIt(UnixFileMode mode)
	{
		using var folder = new TempFolder();
		var path = folder.File("tool");

		var written = Executables.Write(path, "#!/bin/sh\necho é\n", mode);

		Assert.Equal(path, written);
		// UTF-8 with no byte order mark, as File.WriteAllText writes it.
		Assert.Equal("#!/bin/sh\necho é\n"u8.ToArray(), File.ReadAllBytes(path));
		Assert.Equal(mode, File.GetUnixFileMode(path));
		Assert.Equal([path], Directory.GetFileSystemEntries(folder.Path));
	}

	[Fact]
	public void Write_TheDefaultMode_IsReadWriteAndExecuteForTheOwner()
	{
		using var folder = new TempFolder();

		var path = Executables.Write(folder.File("tool"), [0x01, 0x02, 0x03, (byte)'\n']);

		Assert.Equal(Executables.Rwx, File.GetUnixFileMode(path));
		Assert.Equal(new byte[] { 0x01, 0x02, 0x03, (byte)'\n' }, File.ReadAllBytes(path));
	}

	// The public Write gives install this long, so a hung install fails the test instead of hanging the run (E14).
	[Fact]
	public void DefaultDeadline_IsOneMinute()
	{
		Assert.Equal(TimeSpan.FromMinutes(1), Executables.DefaultDeadline);
	}

	// Each argument is checked by name before anything is written.
	[Fact]
	public void Write_ANullArgument_ThrowsNamingIt()
	{
		using var folder = new TempFolder();

		Assert.Throws<ArgumentNullException>("path", () => Executables.Write(null!, "x"));
		Assert.Throws<ArgumentNullException>("path", () => Executables.Write(null!, [0x01]));
		Assert.Throws<ArgumentNullException>("text", () => Executables.Write(folder.File("tool"), (string)null!));
		Assert.Throws<ArgumentNullException>("bytes", () => Executables.Write(folder.File("tool"), (byte[])null!));
		Assert.Empty(Directory.GetFileSystemEntries(folder.Path));
	}

	[Fact]
	public void Write_OverAFileItCantWrite_ReplacesIt()
	{
		using var folder = new TempFolder();
		var path = Executables.Write(folder.File("tool"), "#!/bin/sh\nexit 1\n", UnixFileMode.UserRead | UnixFileMode.UserExecute);

		Executables.Write(path, "#!/bin/sh\nexit 0\n");

		Assert.Equal("#!/bin/sh\nexit 0\n", File.ReadAllText(path));
		Assert.Equal(Executables.Rwx, File.GetUnixFileMode(path));
	}

	[Fact]
	public void Write_IntoAFolderThatIsntThere_Throws_AndLeavesNoScratchBehind()
	{
		using var folder = new TempFolder();
		var scratch = folder.Folder("scratch");

		var thrown = Assert.Throws<IOException>(() =>
			Executables.Write(Path.Combine(folder.Path, "missing", "tool"), "#!/bin/sh\n"u8.ToArray(), Executables.Rwx, scratch,
				RequiredTools.Require("install"), Minute));

		Assert.Contains("install couldn't make", thrown.Message, StringComparison.Ordinal);
		Assert.Empty(Directory.GetFileSystemEntries(scratch));
	}

	[Fact]
	public void Write_ThatInstallMakes_LeavesNoScratchBehind()
	{
		using var folder = new TempFolder();
		var scratch = folder.Folder("scratch");

		Executables.Write(folder.File("tool"), "#!/bin/sh\n"u8.ToArray(), Executables.Rwx, scratch, RequiredTools.Require("install"), Minute);

		Assert.Equal("#!/bin/sh\n", File.ReadAllText(folder.File("tool")));
		Assert.Empty(Directory.GetFileSystemEntries(scratch));
	}

	// The mode goes in octal, and the source and the path after --, so a path that starts with - is never read as an option.
	[Fact]
	public void Write_RunsInstallWithTheModeInOctal_AndTheFilesAfterDoubleDash()
	{
		using var folder = new TempFolder();
		var scratch = folder.Folder("scratch");
		var log = folder.File("args");
		var install = Executables.Write(folder.File("install"), $"#!/bin/sh\nprintf '%s\\n' \"$@\" > '{log}'\n");
		var path = folder.File("-tool");

		Executables.Write(path, "x"u8.ToArray(), UnixFileMode.UserRead | UnixFileMode.UserExecute | UnixFileMode.GroupExecute, scratch, install,
			Minute);

		var args = File.ReadAllLines(log);
		Assert.Equal(["-m", "510", "--"], args[..3]);
		Assert.StartsWith(scratch + Path.DirectorySeparatorChar, args[3], StringComparison.Ordinal);
		Assert.Equal(path, args[4]);
		Assert.Equal(5, args.Length);
	}

	// The source sits in /tmp until install has read it, so its folder is the owner's only, as Directory.CreateTempSubdirectory makes one.
	// A umask of 077 makes every new folder 700, so under it the test can't tell and is skipped.
	[Fact]
	public void Write_KeepsTheSourceInAFolderOnlyTheOwnerCanOpen()
	{
		using var folder = new TempFolder();
		var scratch = folder.Folder("scratch");
		var others = UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute | UnixFileMode.OtherRead
			| UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;
		if ((File.GetUnixFileMode(scratch) & others) == 0)
			Assert.Skip("the umask gives every new folder mode 700, so the test can't tell");
		var log = folder.File("mode");
		var install = Executables.Write(folder.File("install"),
			$"#!/bin/sh\nd=$(dirname \"$4\")\nstat -c %a \"$d\" > '{log}' 2>/dev/null || stat -f %Lp \"$d\" > '{log}'\n");

		Executables.Write(folder.File("tool"), "x"u8.ToArray(), Executables.Rwx, scratch, install, Minute);

		Assert.Equal("700", File.ReadAllText(log).Trim());
	}

	// install unlinks a link at path and makes a file there, so the link's target is left as it was.
	[Fact]
	public void Write_OverALink_ReplacesTheLink_AndLeavesItsTarget()
	{
		using var folder = new TempFolder();
		var target = Executables.Write(folder.File("target"), "#!/bin/sh\nexit 1\n");
		var path = folder.File("tool");
		File.CreateSymbolicLink(path, target);

		Executables.Write(path, "#!/bin/sh\nexit 0\n");

		Assert.Null(new FileInfo(path).LinkTarget);
		Assert.Equal("#!/bin/sh\nexit 0\n", File.ReadAllText(path));
		Assert.Equal("#!/bin/sh\nexit 1\n", File.ReadAllText(target));
	}

	// install would put the file inside a folder at path, and Write would say it made path.
	[Fact]
	public void Write_OverAFolder_Throws_AndLeavesTheFolderAsItWas()
	{
		using var folder = new TempFolder();
		var path = folder.Folder("tool");

		var thrown = Assert.Throws<IOException>(() => Executables.Write(path, "#!/bin/sh\n"));

		Assert.Contains("is a folder", thrown.Message, StringComparison.Ordinal);
		Assert.Empty(Directory.GetFileSystemEntries(path));
	}

	// An install that never exits would hang the test host: Write ends it, and the process it started, at the deadline and fails. The
	// fake starts a sleep and puts its pid in a file (whole, through a rename) before it waits: about 2 ms on the author's machine at a
	// load average of 12 to 47 (100 runs of the fake's lines in sh, at d836137), so the 3 s deadline is over 1000 times that.
	[Fact]
	public void Write_AnInstallThatHangs_IsEndedWithItsChildrenAtTheDeadline_AndThrows()
	{
		using var folder = new TempFolder();
		var scratch = folder.Folder("scratch");
		var pidFile = folder.File("pid");
		var install = Executables.Write(folder.File("install"),
			$"#!/bin/sh\nsleep 600 &\necho $! > '{pidFile}.new' && mv '{pidFile}.new' '{pidFile}'\nwait\n");
		var clock = Stopwatch.StartNew();

		var thrown = Assert.Throws<IOException>(() =>
			Executables.Write(folder.File("tool"), "x"u8.ToArray(), Executables.Rwx, scratch, install, TimeSpan.FromSeconds(3)));

		Assert.Contains("didn't finish", thrown.Message, StringComparison.Ordinal);
		// 30 s is 10 times the deadline, and only a Write that waited for the 600 s sleep goes over it.
		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(30), $"took {clock.Elapsed}");
		Assert.Empty(Directory.GetFileSystemEntries(scratch));
		Assert.True(File.Exists(pidFile), "the fake install was ended before it wrote its sleep's pid");
		Assert.True(Ended(int.Parse(File.ReadAllText(pidFile).Trim(), System.Globalization.CultureInfo.InvariantCulture),
			RequiredTools.Require("ps"), TimeSpan.FromSeconds(10)), "install's sleep outlived it");
	}

	// Ended is the hang test's only proof that the sleep died, so a ps that can't answer (here false, which exits 1 with no output as
	// ps does for a pid that has gone, and true, which exits 0 with none) must fail the test, not pass it (R38).
	[Theory]
	[InlineData("false")]
	[InlineData("true")]
	public void Ended_WhenPsCannotAnswer_Throws(string ps)
	{
		var sleep = Sleep();
		try
		{
			var path = RequiredTools.Require(ps);

			var thrown = Assert.Throws<InvalidOperationException>(() => Ended(sleep.Id, path, TimeSpan.FromSeconds(1)));

			Assert.StartsWith(path + " ", thrown.Message, StringComparison.Ordinal);
		}
		finally
		{
			Stop(sleep);
		}
	}

	// Each answer a ps can give, from a fake that gives one answer for the sleep's pid and another for this process's. A zombie, or a
	// pid that is now another program's, has ended; procps's "gone" (exit 1, no output) counts only once ps has answered, with a line,
	// about this process; anything else that isn't a line throws, never "ended" (R38).
	[Theory]
	[InlineData("echo 'S sleep'", "echo 'S dotnet'", "running")]
	[InlineData("echo 'Z sleep'", "echo 'S dotnet'", "ended")]
	[InlineData("echo 'S bash'", "echo 'S dotnet'", "ended")]
	[InlineData("exit 1", "echo 'S dotnet'", "ended")]
	[InlineData("exit 1", "exit 0", "can't answer: it exited 0 with \"\"")]
	[InlineData("exit 1", "exit 1", "can't answer: it exited 1 with \"\"")]
	[InlineData("exit 1", "echo 'S dotnet'; exit 1", "can't answer: it exited 1 with \"S dotnet\"")]
	[InlineData("exit 0", "echo 'S dotnet'", "exited 0 with \"\"")]
	[InlineData("exit 2", "echo 'S dotnet'", "exited 2 with \"\"")]
	[InlineData("echo 'S sleep'; exit 1", "echo 'S dotnet'", "exited 1 with \"S sleep\"")]
	public void Ended_ReadsEachAnswerOfPs(string forTheSleep, string forThisProcess, string expected)
	{
		using var folder = new TempFolder();
		var self = Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture);
		var ps = Executables.Write(folder.File("ps"),
			$"#!/bin/sh\nif [ \"$4\" = {self} ]; then\n{forThisProcess}\nelse\n{forTheSleep}\nfi\n");
		// A pid the fake reads only as "not this process".
		var sleep = Environment.ProcessId == 1 ? 2 : 1;

		switch (expected)
		{
			case "running":
				Assert.False(Ended(sleep, ps, TimeSpan.FromMilliseconds(300)));
				break;
			case "ended":
				Assert.True(Ended(sleep, ps, TimeSpan.FromSeconds(10)));
				break;
			default:
				var thrown = Assert.Throws<InvalidOperationException>(() => Ended(sleep, ps, TimeSpan.FromSeconds(10)));
				Assert.StartsWith($"{ps} {expected} ", thrown.Message, StringComparison.Ordinal);
				break;
		}
	}

	[Fact]
	public void Ended_ASleepThatRuns_IsFalse_AndOnceKilledAndReaped_IsTrue()
	{
		var ps = RequiredTools.Require("ps");
		var sleep = Sleep();
		var pid = sleep.Id;
		try
		{
			Assert.False(Ended(pid, ps, TimeSpan.FromMilliseconds(300)));
		}
		finally
		{
			Stop(sleep);
		}

		Assert.True(Ended(pid, ps, TimeSpan.FromSeconds(10)));
	}

	// A sleep that outlives the longest wait of Ended (10 s) by far, but not by much if a test host that dies leaves it, with its
	// streams its own so a leaked one can't hold the test runner's open.
	static Process Sleep()
	{
		var start = new ProcessStartInfo(RequiredTools.Require("sleep"))
		{
			UseShellExecute = false,
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		start.ArgumentList.Add("60");
		return Process.Start(start)!;
	}

	static void Stop(Process process)
	{
		using (process)
		{
			process.Kill();
			process.WaitForExit();
		}
	}

	// Whether the sleep with pid has ended within wait of a kill that was sent but not waited for. ps reads its state and name
	// in one go; a zombie (state Z) has ended and waits only to be reaped, and a pid that has gone, or is now another program's, has too.
	// ps -p for a pid that has gone exits 1 and prints nothing, as a ps that can't run at all may, so that answer counts only once ps
	// has shown it can answer, about this process. Any other answer that isn't a line is an error, never "ended" (R38).
	static bool Ended(int pid, string ps, TimeSpan wait)
	{
		var clock = Stopwatch.StartNew();
		while (clock.Elapsed < wait)
		{
			var (exit, line) = Ps(ps, pid);
			if (exit == 0 && line.Length > 0)
			{
				if (line[0] == 'Z' || !line.EndsWith("sleep", StringComparison.Ordinal))
					return true;
			}
			else if (exit == 1 && line.Length == 0)
			{
				var (selfExit, self) = Ps(ps, Environment.ProcessId);
				if (selfExit != 0 || self.Length == 0)
					throw new InvalidOperationException($"{ps} can't answer: it exited {selfExit} with \"{self}\" for this process");
				return true;
			}
			else
			{
				throw new InvalidOperationException($"{ps} exited {exit} with \"{line}\" for pid {pid}");
			}
			Thread.Sleep(50);
		}
		return false;
	}

	// ps's exit code, and its output trimmed, for pid's state and name.
	static (int Exit, string Line) Ps(string ps, int pid)
	{
		var start = new ProcessStartInfo(ps) { RedirectStandardOutput = true, UseShellExecute = false };
		foreach (var arg in (string[])["-o", "stat=,comm=", "-p", pid.ToString(System.Globalization.CultureInfo.InvariantCulture)])
			start.ArgumentList.Add(arg);
		using var child = Process.Start(start)!;
		var line = child.StandardOutput.ReadToEnd().Trim();
		child.WaitForExit();
		return (child.ExitCode, line);
	}

	// The #280 reproduction, a stress test: a thread forks as a parallel test does while the test makes an executable and starts it
	// at once. With the write in the test host this loop failed 19 of its 1000 starts with ETXTBSY, a one-off measurement on the
	// author's machine at b6885da: the Executables.Write line below replaced by File.WriteAllText(path, "#!/bin/sh\nexit 0\n") and
	// File.SetUnixFileMode(path, Executables.Rwx), then dotnet test --project tests/Workflows.Tests -- --filter-class
	// Workflows.Tests.Support.ExecutablesTests. How often depends on the machine and its load, so a pass with the in-host write is
	// unlikely but possible. Through Executables.Write the host never holds a write handle on the file, and none fails.
	[Fact]
	public void Write_ThenStartAtOnceWhileAnotherThreadForks_NeverFailsWithTextFileBusy()
	{
		using var folder = new TempFolder();
		var truth = RequiredTools.Require("true");
		var stop = false;
		ExceptionDispatchInfo? forkFailed = null;
		// An exception on a thread of its own would end the test host, so the thread keeps it for the test to throw.
		var forker = new Thread(() =>
		{
			try
			{
				while (!Volatile.Read(ref stop))
				{
					using var child = Process.Start(new ProcessStartInfo(truth) { UseShellExecute = false })!;
					child.WaitForExit();
				}
			}
			catch (Exception e) when (e is Win32Exception or InvalidOperationException or IOException)
			{
				Volatile.Write(ref forkFailed, ExceptionDispatchInfo.Capture(e));
			}
		});
		forker.Start();
		var busy = 0;
		try
		{
			for (var i = 0; i < 1000 && Volatile.Read(ref forkFailed) is null; i++)
			{
				var path = Executables.Write(folder.File($"tool{i}"), "#!/bin/sh\nexit 0\n");
				try
				{
					using var tool = Process.Start(new ProcessStartInfo(path) { UseShellExecute = false })!;
					tool.WaitForExit();
					Assert.Equal(0, tool.ExitCode);
				}
				catch (Win32Exception e) when (e.NativeErrorCode == TextFileBusy)
				{
					busy++;
				}
			}
		}
		finally
		{
			Volatile.Write(ref stop, true);
			forker.Join();
		}

		forkFailed?.Throw();
		Assert.Equal(0, busy);
	}
}
