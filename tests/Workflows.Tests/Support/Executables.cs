using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text;

namespace Workflows.Tests.Support;

/// <summary>
/// The executables a test makes and then runs, or has git or a script run (#283). The test host never opens one for writing: a process
/// it forks for a parallel test holds every write handle the host has open until that process's exec, and starting a file in that
/// window fails with ETXTBSY ("Text file busy", errno 26) instead of running it (#280). So the text goes to a file in a temp folder of its
/// own, which nothing runs, and a child process, install, makes the executable from it and exits before Write returns: the only write
/// handle on the executable is install's, which no process the host forks inherits. A fake whose text is fixed is simpler as a link to
/// a checked-in file, as Workflows.Tests' Fakes and Scripts.Tests.Unit's ScriptStartTests do.
/// </summary>
internal static class Executables
{
	/// <summary>Read, write and execute for the owner: the mode most fakes need.</summary>
	public const UnixFileMode Rwx = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

	/// <summary>How long the public Write gives install before it ends install and throws.</summary>
	internal static readonly TimeSpan DefaultDeadline = TimeSpan.FromMinutes(1);

	/// <summary>Makes path a file holding text (UTF-8, no BOM, as File.WriteAllText writes it) with mode, replacing any file there.</summary>
	public static string Write(string path, string text, UnixFileMode mode = Rwx)
	{
		ArgumentNullException.ThrowIfNull(text);
		return Write(path, new UTF8Encoding(false).GetBytes(text), mode);
	}

	/// <summary>
	/// Makes path a file holding bytes with mode, replacing any file there (or a link: install replaces it rather than writing through
	/// it), and returns path. On Windows, where a running file can be written and there are no Unix modes, it writes the bytes and leaves
	/// the mode. It fails when path is a folder, when install fails, and when install hasn't finished by DefaultDeadline (a minute).
	/// </summary>
	public static string Write(string path, byte[] bytes, UnixFileMode mode = Rwx)
	{
		ArgumentNullException.ThrowIfNull(path);
		ArgumentNullException.ThrowIfNull(bytes);
		// No test runs this branch: CI runs the tests on Linux only.
		if (OperatingSystem.IsWindows())
		{
			File.WriteAllBytes(path, bytes);
			return path;
		}
		return Write(path, bytes, mode, Path.GetTempPath(), RequiredTools.Require("install"), DefaultDeadline);
	}

	/// <summary>
	/// Write with its seams open for tests: the source goes in a new folder under scratch that only the owner can open, install is the
	/// program that makes the file from it, and install is ended, with any process it started, if it hasn't finished by deadline.
	/// </summary>
	[UnsupportedOSPlatform("windows")]
	internal static string Write(string path, byte[] bytes, UnixFileMode mode, string scratch, string install, TimeSpan deadline)
	{
		if (Directory.Exists(path))
			throw new IOException($"{path} is a folder, so install would make the file inside it");
		var folder = Directory.CreateDirectory(Path.Combine(scratch, $"executable-source-{Guid.NewGuid():N}"),
			UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		try
		{
			var source = Path.Combine(folder.FullName, "source");
			File.WriteAllBytes(source, bytes);
			var start = new ProcessStartInfo(install)
			{
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
			};
			// The files after --, so a path that starts with - is never read as an option.
			foreach (var arg in (string[])["-m", Convert.ToString((int)mode, 8), "--", source, path])
				start.ArgumentList.Add(arg);
			using var child = Process.Start(start)!;
			var stdout = child.StandardOutput.ReadToEndAsync();
			var stderr = child.StandardError.ReadToEndAsync();
			if (!child.WaitForExit(deadline))
			{
				// Kill returns quietly when install has exited since the deadline, and it still missed the deadline.
				child.Kill(entireProcessTree: true);
				child.WaitForExit();
				throw new IOException($"install didn't finish making {path} in {deadline}, so it was ended");
			}
			if (child.ExitCode != 0)
				throw new IOException($"install couldn't make {path} (exit {child.ExitCode}): {stdout.Result}{stderr.Result}");
		}
		finally
		{
			folder.Delete(recursive: true);
		}
		return path;
	}
}
