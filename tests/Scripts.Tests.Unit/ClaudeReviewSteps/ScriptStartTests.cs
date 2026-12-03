using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.Versioning;

using Baseline.ReviewSteps;

namespace Scripts.Tests.Unit.ClaudeReviewSteps;

// How claude_review_steps.cs starts git and gh (#7 part C2, Copilot's 40WU on #237): as Python's subprocess does (CPython's
// Modules/_posixsubprocess.c, child_exec), each folder of PATH in turn, going on past any start that fails, and when none starts, the
// first error that isn't ENOENT or ENOTDIR, or else the last. Only absolute folders are tried. Linux only, as the steps are.
[SupportedOSPlatform("linux")]
public sealed class ScriptStartTests : IDisposable
{
	/// <summary>Each checked-in tool, by kind, and whether its file is executable.</summary>
	static readonly Dictionary<string, bool> Tools = new(StringComparer.Ordinal)
	{
		["runs"] = true,
		["no-interpreter"] = true,
		["not-executable"] = false,
		["not-a-program"] = true,
	};

	readonly DirectoryInfo scratch = Directory.CreateTempSubdirectory("script-start-");
	int folders;

	public void Dispose() => scratch.Delete(recursive: true);

	/// <summary>A PATH folder holding a tool of the kind given, by its name in the test: its path.</summary>
	/// <remarks>
	/// The tool is a link to the checked-in ScriptStart/{kind} (#280). Writing an executable and running it would race: a process forked for
	/// a parallel test, in the window before its exec, holds the write handle the File call had open, and starting the file then fails with
	/// ETXTBSY ("Text file busy", errno 26) instead of the error the test expects. These tests never open a file they run for writing;
	/// other tests in this assembly still do (#283). The target is checked before linking: a link to a missing file fails with ENOENT,
	/// the no-interpreter case's own errno, so a lost fixture would pass unnoticed, and a lost execute bit would change the errno.
	/// </remarks>
	string Folder(string kind)
	{
		var folder = Path.Combine(scratch.FullName, $"{folders++}-{kind}");
		if (kind == "missing")
			return folder;
		if (kind == "file")
		{
			// Never run: a PATH entry that is a file, so folder/tool fails with ENOTDIR.
			File.WriteAllText(folder, "a file\n");
			return folder;
		}
		if (!Tools.TryGetValue(kind, out var executable))
			throw new ArgumentException(kind, nameof(kind));
		var target = Repo.Path("tests", "Scripts.Tests.Unit", "ClaudeReviewSteps", "ScriptStart", kind);
		Assert.True(File.Exists(target), $"{target} is missing");
		Assert.True(executable == File.GetUnixFileMode(target).HasFlag(UnixFileMode.UserExecute),
				$"{target} should {(executable ? "" : "not ")}be executable");
		File.CreateSymbolicLink(Path.Combine(Directory.CreateDirectory(folder).FullName, "tool"), target);
		return folder;
	}

	static string Ran(Process run)
	{
		var stdout = run.StandardOutput.ReadToEnd();
		run.WaitForExit();
		return stdout;
	}

	static ProcessStartInfo Info() => new() { RedirectStandardOutput = true, UseShellExecute = false };

	[Theory]
	[InlineData("no-interpreter")]
	[InlineData("not-executable")]
	[InlineData("not-a-program")]
	[InlineData("file")]
	[InlineData("missing")]
	public void Start_AToolThatCantStart_GoesOnToTheNextFolder(string kind)
	{
		var failing = Folder(kind);
		var runs = Folder("runs");
		var later = Folder("runs");

		using var run = Script.Start(Info(), "tool", $"{failing}:{runs}:{later}");

		Assert.Equal(runs, Ran(run));
	}

	[Theory]
	[InlineData(new[] { "not-executable" }, 13)]
	[InlineData(new[] { "not-executable", "no-interpreter" }, 13)]
	[InlineData(new[] { "no-interpreter", "not-executable" }, 13)]
	[InlineData(new[] { "file", "not-a-program", "not-executable" }, 8)]
	[InlineData(new[] { "not-a-program", "not-executable" }, 8)]
	[InlineData(new[] { "no-interpreter" }, 2)]
	[InlineData(new[] { "missing", "file" }, 20)]
	[InlineData(new[] { "file", "no-interpreter" }, 2)]
	[InlineData(new[] { "file", "missing" }, 2)]
	public void Start_NoneStarts_ThrowsTheErrorSubprocessPicks(string[] kinds, int errno)
	{
		var path = string.Join(':', kinds.Select(Folder));

		var error = Assert.Throws<Win32Exception>(() => Script.Start(Info(), "tool", path));

		Assert.Equal(errno, error.NativeErrorCode);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("relative:.")]
	public void Start_NoAbsoluteFolder_ThrowsFileNotFound(string? path) =>
		Assert.Throws<FileNotFoundException>(() => Script.Start(Info(), "tool", path));
}
