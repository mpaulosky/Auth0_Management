namespace Baseline.Tests;

// CopyTrackedFiles, which the full-pin tests copy this repo with (#221). It used to pipe git ls-files through GNU tar's --ignore-failed-read,
// which the BSD tar macOS ships refuses, so the tests failed on a Mac. These run it in a scratch repo, with a PATH whose tar refuses that option.
public sealed partial class ReleasePostTests
{
	// A git repo under tmp holding a plain file, a file in a folder, an executable, a symlink, and a tracked file deleted from the work tree.
	string ScratchRepoToCopy()
	{
		if (OperatingSystem.IsWindows())
			throw new PlatformNotSupportedException("the scripts run on Linux and macOS");
		var source = Path.Join(tmp, "source");
		Directory.CreateDirectory(Path.Join(source, "sub"));
		File.WriteAllText(Path.Join(source, "a.txt"), "a\n");
		File.WriteAllText(Path.Join(source, "sub", "b.txt"), "b\n");
		File.WriteAllText(Path.Join(source, "run.sh"), "#!/usr/bin/env bash\n");
		File.SetUnixFileMode(Path.Join(source, "run.sh"), File.GetUnixFileMode(Path.Join(source, "run.sh")) | UnixFileMode.UserExecute);
		File.CreateSymbolicLink(Path.Join(source, "link.txt"), "sub/b.txt");
		File.WriteAllText(Path.Join(source, "gone.txt"), "gone\n");
		var (code, output) = Bash(source, "git init -q && git add -A && rm gone.txt");
		Assert.True(code == 0, output);
		return source;
	}

	// A folder for PATH holding a tar that refuses --ignore-failed-read, as BSD tar does, and runs the real tar otherwise.
	string BsdTarFolder()
	{
		if (OperatingSystem.IsWindows())
			throw new PlatformNotSupportedException("the scripts run on Linux and macOS");
		var folder = Path.Join(tmp, "bsd-tar");
		Directory.CreateDirectory(folder);
		var tar = Path.Join(folder, "tar");
		File.WriteAllText(tar,
				"#!/usr/bin/env bash\nfor a in \"$@\"; do [[ \"$a\" != --ignore-failed-read ]] || { echo 'tar: Option --ignore-failed-read is not supported' >&2; exit 1; }; done\n" +
				"exec /usr/bin/env -S PATH=/usr/local/bin:/usr/bin:/bin tar \"$@\"\n");
		File.SetUnixFileMode(tar, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		return folder;
	}

	[Fact]
	public void CopyTrackedFiles_WithBsdTarOnPath_CopiesEachTrackedFileAsItIs()
	{
		if (OperatingSystem.IsWindows())
			return; // the scripts run on Linux and macOS

		// Arrange
		var source = ScratchRepoToCopy();
		var copy = Path.Join(tmp, "copy");
		Directory.CreateDirectory(copy);
		var path = BsdTarFolder() + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");

		// Act
		CopyTrackedFiles(source, copy, path);

		// Assert
		Assert.Equal("a\n", File.ReadAllText(Path.Join(copy, "a.txt")));
		Assert.Equal("b\n", File.ReadAllText(Path.Join(copy, "sub", "b.txt")));
		Assert.True(File.GetUnixFileMode(Path.Join(copy, "run.sh")).HasFlag(UnixFileMode.UserExecute));
		Assert.Equal("sub/b.txt", new FileInfo(Path.Join(copy, "link.txt")).LinkTarget);
	}

	[Fact]
	public void CopyTrackedFiles_ATrackedFileDeletedFromTheWorkTree_IsSkipped()
	{
		// Arrange
		var source = ScratchRepoToCopy();
		var copy = Path.Join(tmp, "copy");
		Directory.CreateDirectory(copy);

		// Act
		CopyTrackedFiles(source, copy, Environment.GetEnvironmentVariable("PATH"));

		// Assert
		Assert.False(File.Exists(Path.Join(copy, "gone.txt")));
		Assert.True(File.Exists(Path.Join(copy, "a.txt")));
	}
}
