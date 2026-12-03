using System.ComponentModel;
using System.Diagnostics;

namespace Workflows.Tests.Support;

// The executables a test makes and then runs (#283): what Executables.Write leaves, and that starting it at once never fails with ETXTBSY.
public class ExecutablesTests
{
	const int TextFileBusy = 26;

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
	public void Write_IntoAFolderThatIsntThere_Throws()
	{
		using var folder = new TempFolder();

		var thrown = Assert.Throws<IOException>(() => Executables.Write(Path.Combine(folder.Path, "missing", "tool"), "#!/bin/sh\n"));

		Assert.Contains("install couldn't make", thrown.Message, StringComparison.Ordinal);
	}

	// The #280 reproduction: a thread forks as a parallel test does while the test makes an executable and starts it at once. Writing it
	// in the test host (File.WriteAllText, then File.SetUnixFileMode) failed 48 of 3000 starts with ETXTBSY there, so this many starts
	// would see about 16; through Executables.Write the host never holds a write handle on it, and none fails.
	[Fact]
	public void Write_ThenStartAtOnceWhileAnotherThreadForks_NeverFailsWithTextFileBusy()
	{
		using var folder = new TempFolder();
		var stop = false;
		var forker = new Thread(() =>
		{
			while (!Volatile.Read(ref stop))
			{
				using var child = Process.Start(new ProcessStartInfo(RequiredTools.Require("true")) { UseShellExecute = false })!;
				child.WaitForExit();
			}
		});
		forker.Start();
		var busy = 0;
		try
		{
			for (var i = 0; i < 1000; i++)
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

		Assert.Equal(0, busy);
	}
}
