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

	// An install that never exits would hang the test host: Write ends it at the deadline and fails.
	[Fact]
	public void Write_AnInstallThatHangs_IsEndedAtTheDeadline_AndThrows()
	{
		using var folder = new TempFolder();
		var scratch = folder.Folder("scratch");
		var install = Executables.Write(folder.File("install"), "#!/bin/sh\nexec sleep 60\n");
		var clock = Stopwatch.StartNew();

		var thrown = Assert.Throws<IOException>(() =>
			Executables.Write(folder.File("tool"), "x"u8.ToArray(), Executables.Rwx, scratch, install, TimeSpan.FromMilliseconds(300)));

		Assert.Contains("didn't finish", thrown.Message, StringComparison.Ordinal);
		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(30), $"took {clock.Elapsed}");
		Assert.Empty(Directory.GetFileSystemEntries(scratch));
	}

	// The #280 reproduction, a stress test: a thread forks as a parallel test does while the test makes an executable and starts it at
	// once. With the write in the test host (File.WriteAllText, then File.SetUnixFileMode, in place of Executables.Write below) this
	// loop failed 19 of its 1000 starts with ETXTBSY on the author's machine, at b6885da; how often depends on the machine and its load,
	// so a pass with the in-host write is unlikely but possible. Through Executables.Write the host never holds a write handle on the
	// file, and none fails.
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
				forkFailed = ExceptionDispatchInfo.Capture(e);
			}
		});
		forker.Start();
		var busy = 0;
		try
		{
			for (var i = 0; i < 1000 && forkFailed is null; i++)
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
