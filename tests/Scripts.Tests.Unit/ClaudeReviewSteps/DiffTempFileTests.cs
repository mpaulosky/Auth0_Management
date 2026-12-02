using System.Runtime.Versioning;
using System.Text.RegularExpressions;

using Baseline.ReviewSteps;

namespace Scripts.Tests.Unit.ClaudeReviewSteps;

// The users grep's stems file in claude_review_steps.cs's diff step (#7 part C2): made as Python's NamedTemporaryFile makes it, in the
// folder tempfile.gettempdir() picks, and handed back open, so it is written through the handle that made it and never reopened by name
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

	[Fact]
	public void TempFile_WrittenThroughItsHandle_IsTheFileTheNameNames()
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
