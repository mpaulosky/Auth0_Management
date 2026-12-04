using System.Text;

namespace Baseline.Tests;

// CopyTrackedFiles, which the full-pin tests copy this repo with (#221). It used to pipe git ls-files through GNU tar's --ignore-failed-read,
// which the BSD tar macOS ships refuses, so the tests failed on a Mac. It runs no tar now; these pin what it copies, in a scratch repo.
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
	public void CopyTrackedFiles_WithBsdTarOnPath_CopiesContentsModesAndSymlinks()
	{
		if (OperatingSystem.IsWindows())
		{
			Assert.Skip("the scripts run on Linux and macOS");
			return;
		}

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
		if (OperatingSystem.IsWindows())
		{
			Assert.Skip("the scripts run on Linux and macOS");
			return;
		}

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

	[Fact]
	public void CopyTrackedFiles_AnUnmergedPathGitListsOncePerStage_IsCopiedOnce()
	{
		if (OperatingSystem.IsWindows())
		{
			Assert.Skip("the scripts run on Linux and macOS");
			return;
		}

		// Arrange
		var source = ScratchRepoToCopy();
		// The developer's own git config (commit signing, a global hooks path) stays out of these commits and the merge.
		var (code, output) = Bash(source,
				"export GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_NOSYSTEM=1 && " +
				"git -c user.name=t -c user.email=t@t commit -qam one && git checkout -qb side && echo side > a.txt && git -c user.name=t -c user.email=t@t commit -qam side && " +
				"git checkout -q - && echo main > a.txt && git -c user.name=t -c user.email=t@t commit -qam main && { git -c user.name=t -c user.email=t@t merge -q side || true; } && " +
				"git ls-files -z | tr '\\0' '\\n' | grep -c '^a.txt$'");
		Assert.True(code == 0, output);
		Assert.Equal("3", output.Trim().Split('\n')[^1]);
		var copy = Path.Join(tmp, "copy");
		Directory.CreateDirectory(copy);

		// Act
		CopyTrackedFiles(source, copy, Environment.GetEnvironmentVariable("PATH"));

		// Assert
		Assert.Contains("<<<<<<<", File.ReadAllText(Path.Join(copy, "a.txt")));
	}

	[Fact]
	public void CopyTrackedFiles_ANameThatIsntUtf8_FailsTheCopy()
	{
		if (OperatingSystem.IsWindows())
		{
			Assert.Skip("the scripts run on Linux and macOS");
			return;
		}

		// Arrange
		var source = ScratchRepoToCopy();
		var (code, output) = Bash(source, "touch $'bad\\xffname.txt' && git add -A");
		Assert.SkipWhen(code != 0, $"this file system refuses a name that isn't UTF-8: {output}");
		var copy = Path.Join(tmp, "copy");
		Directory.CreateDirectory(copy);

		try
		{
			// Act
			var copying = () => CopyTrackedFiles(source, copy, Environment.GetEnvironmentVariable("PATH"));

			// Assert
			Assert.Throws<DecoderFallbackException>(copying);
		}
		finally
		{
			// .NET can't name the file to delete it with the rest of tmp.
			Bash(source, "rm -f -- $'bad\\xffname.txt'");
		}
	}
}
