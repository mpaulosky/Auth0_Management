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
	const UnixFileMode Executable = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

	readonly DirectoryInfo scratch = Directory.CreateTempSubdirectory("script-start-");
	int folders;

	public void Dispose() => scratch.Delete(recursive: true);

	/// <summary>A PATH folder holding a tool of the kind given, by its name in the test: its path.</summary>
	string Folder(string kind)
	{
		var folder = Path.Combine(scratch.FullName, $"{folders++}-{kind}");
		if (kind == "missing")
			return folder;
		if (kind == "file")
		{
			File.WriteAllText(folder, "a file\n");
			return folder;
		}
		var tool = Path.Combine(Directory.CreateDirectory(folder).FullName, "tool");
		switch (kind)
		{
			case "runs":
				// Prints its own folder, so a test can tell which one ran.
				File.WriteAllText(tool, "#!/bin/sh\nprintf '%s' \"${0%/tool}\"\n");
				File.SetUnixFileMode(tool, Executable);
				break;
			case "no-interpreter":
				File.WriteAllText(tool, "#!/nonexistent/interpreter\n");
				File.SetUnixFileMode(tool, Executable);
				break;
			case "not-executable":
				File.WriteAllText(tool, "#!/bin/sh\n");
				File.SetUnixFileMode(tool, UnixFileMode.UserRead | UnixFileMode.UserWrite);
				break;
			case "not-a-program":
				File.WriteAllBytes(tool, [0x01, 0x02, 0x03, (byte)'\n']);
				File.SetUnixFileMode(tool, Executable);
				break;
			default:
				throw new ArgumentException(kind, nameof(kind));
		}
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
