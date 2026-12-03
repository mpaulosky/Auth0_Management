using System.Runtime.Versioning;
using System.Text.RegularExpressions;

using Baseline.ReviewSteps;

namespace Scripts.Tests.Unit.ClaudeReviewSteps;

// The users grep's stems file in claude_review_steps.cs's diff step (#7 part C2): made as Python's NamedTemporaryFile makes it, in the
// folder tempfile.gettempdir() picks, and returned open, so it is written through the handle that made it and never reopened by name
// (where a link swapped in after it was made could send the write elsewhere). Linux only, as the step's Fs is.
[SupportedOSPlatform("linux")]
public sealed class DiffTempFileTests : IDisposable
{
	readonly DirectoryInfo scratch = Directory.CreateTempSubdirectory("diff-tempfile-");

	public void Dispose()
	{
		foreach (var folder in scratch.EnumerateDirectories())
			File.SetUnixFileMode(folder.FullName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		scratch.Delete(recursive: true);
	}

	string Folder(string name, UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute)
	{
		var folder = Directory.CreateDirectory(Path.Combine(scratch.FullName, name)).FullName;
		File.SetUnixFileMode(folder, mode);
		return folder;
	}

	static FileStream TempFile(Dictionary<string, string> env) =>
		new Diff.Context(name => env.GetValueOrDefault(name), TextWriter.Null, DiffLimits.Default).TempFile(".stems");

	[Fact]
	public void TempFile_IsANewFileOpenForWriting_Mode0600_NamedAsTempfileNamesIt()
	{
		var tmp = Folder("tmp");

		using var file = TempFile(new() { ["TMPDIR"] = tmp });

		Assert.True(file.CanWrite);
		Assert.Equal(tmp, Path.GetDirectoryName(file.Name));
		Assert.Matches(new Regex(@"\Atmp[a-z0-9_]{8}\.stems\z"), Path.GetFileName(file.Name));
		Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file.Name));
		Assert.Equal(0, new FileInfo(file.Name).Length);
	}

	// That the users grep writes through this handle and never reopens the file by name is held by review: its content and the file's
	// presence are the same either way, so no test of the step's output can tell.
	[Fact]
	public void TempFile_ReturnsAnOpenWritableHandle_OnTheNamedFile()
	{
		using var file = TempFile(new() { ["TMPDIR"] = Folder("tmp") });

		file.Write("stem\n"u8);
		file.Flush();

		Assert.Equal("stem\n", File.ReadAllText(file.Name));
	}

	[Fact]
	public void TempFile_SkipsAFolderItCantWrite_AndOneThatIsntThere_ForTheNextItCan()
	{
		var readOnly = Folder("read-only", UnixFileMode.UserRead | UnixFileMode.UserExecute);
		if (CanWrite(readOnly))
		{
			Assert.Skip("a folder of mode 555 can still be written (the tests run as root)");
			return;
		}
		var writable = Folder("writable");

		using var file = TempFile(new() { ["TMPDIR"] = readOnly, ["TEMP"] = Path.Combine(writable, "missing"), ["TMP"] = writable });

		Assert.Equal(writable, Path.GetDirectoryName(file.Name));
		// The probe that found the folder writable is gone: only the temp file is left.
		Assert.Equal([file.Name], Directory.GetFiles(writable));
	}

	static bool CanWrite(string folder)
	{
		try
		{
			File.WriteAllText(Path.Combine(folder, "probe"), "");
			File.Delete(Path.Combine(folder, "probe"));
			return true;
		}
		catch (UnauthorizedAccessException)
		{
			return false;
		}
	}
}

// TempFile's folder and name loops, as tempfile's _get_default_tempdir and _mkstemp_inner run them, driven through their seam: the
// candidate folders and the names to try are given, so a name that is taken and a list with no usable folder can be made on purpose.
[SupportedOSPlatform("linux")]
public sealed class DiffTempDirTests : IDisposable
{
	const UnixFileMode Rwx = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
	readonly DirectoryInfo scratch = Directory.CreateTempSubdirectory("diff-tempdir-");

	public void Dispose()
	{
		foreach (var folder in scratch.EnumerateDirectories())
			File.SetUnixFileMode(folder.FullName, Rwx);
		scratch.Delete(recursive: true);
	}

	string Folder(string name)
	{
		var folder = Path.Combine(scratch.FullName, name);
		Directory.CreateDirectory(folder);
		return folder;
	}

	static Func<string> Names(params string[] names)
	{
		var queue = new Queue<string>(names);
		return () => queue.Dequeue();
	}

	[Fact]
	public void TempDir_AProbeNameThatIsTaken_ByAFileOrADanglingLink_IsTriedAgainUnderTheNext()
	{
		var folder = Folder("tmp");
		File.WriteAllText(Path.Combine(folder, "taken1"), "mine");
		var target = Path.Combine(scratch.FullName, "elsewhere");
		File.CreateSymbolicLink(Path.Combine(folder, "taken2"), target);

		Assert.Equal(folder, Diff.Context.TempDir([folder], Names("taken1", "taken2", "free")));

		Assert.Equal("mine", File.ReadAllText(Path.Combine(folder, "taken1")));
		Assert.False(File.Exists(target));
		Assert.False(File.Exists(Path.Combine(folder, "free")));
	}

	[Fact]
	public void TempDir_AFolderWhoseNamesAreAllTaken_After20_MovesOnToTheNext()
	{
		var full = Folder("full");
		var names = Enumerable.Range(0, 20).Select(i => $"n{i}").ToArray();
		foreach (var name in names)
			File.WriteAllText(Path.Combine(full, name), "");
		var next = Folder("next");
		var queue = new Queue<string>([.. names, "free"]);

		Assert.Equal(next, Diff.Context.TempDir([full, next], queue.Dequeue));
		// All 20 asked in full, and the next name in next: none fewer, none more.
		Assert.Empty(queue);
	}

	[Fact]
	public void TempDir_NoUsableFolder_IsFileNotFoundError_NamingTheCandidates()
	{
		var missing = Path.Combine(scratch.FullName, "missing");
		var file = Path.Combine(scratch.FullName, "a-file");
		File.WriteAllText(file, "");

		var error = Assert.Throws<FileNotFoundException>(() => Diff.Context.TempDir([missing, file], Names("a", "b")));

		Assert.Equal($"No usable temporary directory found in ['{missing}', '{file}']", error.Message);
		Assert.Equal("FileNotFoundError", Diff.ErrorName(error));
	}

	[Fact]
	public void TempDir_TheCurrentFolderFallback_IsTakenAsItIs_NotMadeAbsolute()
	{
		var missing = Path.Combine(scratch.FullName, "missing");

		Assert.Equal(".", Diff.Context.TempDir([missing, "."], Names("a", ProbeName())));
	}

	// A name no file in the test's working folder has.
	static string ProbeName() => "diff-tempdir-probe-" + Guid.NewGuid().ToString("N");

	[Fact]
	public void TempDir_RelativeCandidates_AreMadeAbsolute()
	{
		var folder = Folder("relative");
		var relative = Path.GetRelativePath(Environment.CurrentDirectory, folder);

		Assert.Equal(folder, Diff.Context.TempDir([relative], Names("a")));
	}

	[Fact]
	public void TempDir_AProbeThatCantBeWritten_IsRemoved_AndTheNextFolderTried()
	{
		var full = Folder("full");
		var next = Folder("next");
		// In full, the probe is made, but what is written to it goes to /dev/full, whose write (here, at the flush on close) fails with
		// ENOSPC. In next, the probe is made as the step makes it.
		FileStream FillsUp(string name)
		{
			var file = new FileStream(name, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write });
			if (Path.GetDirectoryName(name) != full)
				return file;
			file.Dispose();
			return new FileStream("/dev/full", FileMode.Open, FileAccess.Write);
		}

		Assert.Equal(next, Diff.Context.TempDir([full, next], Names("a", "b", "c"), FillsUp));
		Assert.Empty(Directory.GetFileSystemEntries(next));

		Assert.Empty(Directory.GetFileSystemEntries(full));
	}

	[Fact]
	public void TempDir_TheProbe_IsGoneAfterwards()
	{
		var folder = Folder("tmp");

		Diff.Context.TempDir([folder], Names("probe"));

		Assert.Empty(Directory.GetFileSystemEntries(folder));
	}

	[Fact]
	public void CreateIn_ANameThatIsTaken_IsTriedAgain_AndTheTakenFileIsLeftAsItWas()
	{
		var folder = Folder("tmp");
		File.WriteAllText(Path.Combine(folder, "tmptaken.stems"), "mine");

		using var file = Diff.Context.CreateIn(folder, ".stems", Names("taken", "free"));

		Assert.Equal(Path.Combine(folder, "tmpfree.stems"), file.Name);
		Assert.Equal("mine", File.ReadAllText(Path.Combine(folder, "tmptaken.stems")));
	}

	[Fact]
	public void CreateIn_20NamesTaken_IsFileExistsError()
	{
		var folder = Folder("tmp");
		var names = Enumerable.Range(0, 20).Select(i => $"n{i}").ToArray();
		foreach (var name in names)
			File.WriteAllText(Path.Combine(folder, $"tmp{name}.stems"), "");

		var queue = new Queue<string>([.. names, "free"]);

		var error = Assert.Throws<PyError>(() => Diff.Context.CreateIn(folder, ".stems", queue.Dequeue));

		// All 20 asked, and no more.
		Assert.Equal(["free"], queue);

		Assert.Equal("No usable temporary file name found", error.Message);
		Assert.Equal("FileExistsError", Diff.ErrorName(error));
	}

	[Fact]
	public void TempDirCandidates_AreTheSetOnesOfTMPDIR_TEMP_TMP_ThenTheSystemsFolders_ThenTheCurrentFolder()
	{
		var env = new Dictionary<string, string> { ["TMPDIR"] = "/a", ["TEMP"] = "", ["TMP"] = "/c" };

		Assert.Equal(["/a", "/c", "/tmp", "/var/tmp", "/usr/tmp", Environment.CurrentDirectory],
			Diff.Context.TempDirCandidates(name => env.GetValueOrDefault(name)));
	}
}
