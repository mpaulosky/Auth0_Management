using System.Diagnostics;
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

	/// <summary>Makes path a file holding text (UTF-8, no BOM, as File.WriteAllText writes it) with mode, replacing any file there.</summary>
	public static string Write(string path, string text, UnixFileMode mode = Rwx) => Write(path, new UTF8Encoding(false).GetBytes(text), mode);

	/// <summary>
	/// Makes path a file holding bytes with mode, replacing any file there, and returns path. On Windows, where a running file can be
	/// written and there are no Unix modes, it writes the bytes and leaves the mode.
	/// </summary>
	public static string Write(string path, byte[] bytes, UnixFileMode mode = Rwx)
	{
		ArgumentNullException.ThrowIfNull(path);
		ArgumentNullException.ThrowIfNull(bytes);
		if (OperatingSystem.IsWindows())
		{
			File.WriteAllBytes(path, bytes);
			return path;
		}
		var scratch = Directory.CreateTempSubdirectory("executable-source-");
		try
		{
			var source = Path.Combine(scratch.FullName, "source");
			File.WriteAllBytes(source, bytes);
			var start = new ProcessStartInfo(RequiredTools.Require("install"))
			{
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
			};
			foreach (var arg in (string[])["-m", Convert.ToString((int)mode, 8), source, path])
				start.ArgumentList.Add(arg);
			using var install = Process.Start(start)!;
			var stdout = install.StandardOutput.ReadToEndAsync();
			var stderr = install.StandardError.ReadToEndAsync();
			install.WaitForExit();
			if (install.ExitCode != 0)
				throw new IOException($"install couldn't make {path} (exit {install.ExitCode}): {stdout.Result}{stderr.Result}");
		}
		finally
		{
			scratch.Delete(recursive: true);
		}
		return path;
	}
}
