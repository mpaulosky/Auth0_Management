using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Workflows.Tests.Support;

/// <summary>What a finished process left: its exit code and everything it wrote.</summary>
internal sealed record ProcessResult(int ExitCode, string Stdout, string Stderr);

/// <summary>Runs a process for a test, outside the checkout, with a deadline that ends it.</summary>
internal static class Processes
{
	// Starts its arguments as a session (and process group) of their own, the session's id being the process's: setsid, then exec,
	// so the process keeps the pid Process.Start returned. python3 because it's required already and setsid(1) isn't on macOS.
	const string NewSession = "import os, sys; os.setsid(); os.execv(sys.argv[1], sys.argv[1:])";

	const int SigKill = 9;

	[DllImport("libc", SetLastError = true)]
	[DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
	static extern int kill(int pid, int signal);

	/// <summary>How long a process may run when a test names no deadline: the pytest suites' 120-second alarm.</summary>
	public static readonly TimeSpan DefaultDeadline = TimeSpan.FromSeconds(120);

	/// <summary>
	/// Runs tool (found with <see cref="RequiredTools.Require"/> on env's PATH) with args, in an environment that holds env and nothing
	/// else, with stdin written to it and closed. It runs in workingDirectory, which can't be in the checkout, or by default in a temp
	/// folder of its own that is removed after. It starts as a process group of its own. One deadline covers its exit, both its
	/// outputs and the write of its stdin: past it, every process under it, then its process group, are killed and the test fails. That
	/// holds when the process never reads its stdin, when a child under it has a session of its own, and when it has exited but a
	/// process it left behind holds its output open: that one is still in the group, so it goes too.
	/// </summary>
	public static ProcessResult Run(string tool, IEnumerable<string> args, IReadOnlyDictionary<string, string> env, string? stdin = null,
		string? workingDirectory = null, TimeSpan? deadline = null)
	{
		ArgumentNullException.ThrowIfNull(args);
		ArgumentNullException.ThrowIfNull(env);
		if (workingDirectory is not null)
			RejectInRepo(workingDirectory, nameof(workingDirectory));
		using var scratch = workingDirectory is null ? new TempFolder() : null;

		var limit = deadline ?? DefaultDeadline;
		var program = RequiredTools.Require(tool, env.GetValueOrDefault("PATH", ""));
		var start = new ProcessStartInfo(RequiredTools.Require("python3"))
		{
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			WorkingDirectory = workingDirectory ?? scratch!.Path,
		};
		foreach (var arg in (string[])["-I", "-c", NewSession, program, .. args])
			start.ArgumentList.Add(arg);
		start.Environment.Clear();
		foreach (var (name, value) in env)
			start.Environment[name] = value;

		using var process = Process.Start(start)!;
		var stdout = process.StandardOutput.ReadToEndAsync();
		var stderr = process.StandardError.ReadToEndAsync();
		var write = Write(process.StandardInput, stdin ?? "");
		if (!Task.WhenAll(process.WaitForExitAsync(), stdout, stderr, write).Wait(limit))
		{
			var exited = process.HasExited;
			// The tree first, while every process in it is still under the leader: Kill stops each process and lists its children
			// before it kills it, so a child that left the group (a session of its own) is found before its parent dies and it is
			// reparented out of reach. Then the group, for an orphan the tree no longer holds; the kernel keeps the leader's pid
			// from being reused while any process in its group lives, so it still names the group.
			if (!exited)
				process.Kill(entireProcessTree: true);
			_ = kill(-process.Id, SigKill);
			Assert.Fail($"{tool} {string.Join(' ', args)} ran past its {limit.TotalSeconds}-second deadline. "
				+ (exited
					? "It had exited, but its output never closed: a process it left behind held it. Its process group was killed."
					: "It was killed, with its process group and every process under it.")
				+ $" Its output so far:\n{Collected(stdout)}\n{Collected(stderr)}");
		}
		return new ProcessResult(process.ExitCode, stdout.Result, stderr.Result);
	}

	/// <summary>
	/// Throws when folder is the checkout or in it, by its own path or through a symbolic link anywhere along it: a process run there
	/// would act on the real repository and its hooks.
	/// </summary>
	public static void RejectInRepo(string folder, string paramName)
	{
		var root = Resolved(Repo.Root);
		var full = Resolved(folder);
		if (full == root || full.StartsWith(root + "/", StringComparison.Ordinal))
			throw new ArgumentException($"{folder} is in the checkout, {Repo.Root}; run in a temp folder instead", paramName);
	}

	// path made absolute with every symbolic link along it followed, as realpath does: each part in turn, so a ".." after a link climbs
	// from where the link leads, as the kernel does, not from where the link sits. Parts that don't exist are kept as written.
	internal static string Resolved(string path, int depth = 0)
	{
		if (depth > 40)
			throw new IOException($"too many levels of symbolic links resolving {path}");
		var current = "/";
		var absolute = System.IO.Path.IsPathRooted(path) ? path : System.IO.Path.Combine(Directory.GetCurrentDirectory(), path);
		foreach (var part in absolute.Split('/', StringSplitOptions.RemoveEmptyEntries))
		{
			if (part == ".")
				continue;
			if (part == "..")
			{
				current = System.IO.Path.GetDirectoryName(current) ?? "/";
				continue;
			}
			var next = System.IO.Path.Combine(current, part);
			var target = new DirectoryInfo(next).LinkTarget;
			current = target is null ? next : Resolved(System.IO.Path.Combine(current, target), depth + 1);
		}
		return current;
	}

	// Writes stdin and closes it, on its own task, so a process that never reads it can't hold the clock up.
	static async Task Write(StreamWriter input, string text)
	{
		try
		{
			await input.WriteAsync(text).ConfigureAwait(false);
			input.Close();
		}
		catch (IOException)
		{
			// The process exited without reading all of it; what it wrote is still collected.
		}
	}

	// What a process had written, if its pipe has closed within a few seconds.
	static string Collected(Task<string> output) => output.Wait(TimeSpan.FromSeconds(5)) ? output.Result : "(its output never closed)";
}
