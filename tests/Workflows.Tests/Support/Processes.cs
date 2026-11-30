using System.Diagnostics;

namespace Workflows.Tests.Support;

/// <summary>What a finished process left: its exit code and everything it wrote.</summary>
internal sealed record ProcessResult(int ExitCode, string Stdout, string Stderr);

/// <summary>Runs a process for a test, with a deadline that kills it.</summary>
internal static class Processes
{
	/// <summary>How long a process may run when a test names no deadline: the pytest suites' 120-second alarm.</summary>
	public static readonly TimeSpan DefaultDeadline = TimeSpan.FromSeconds(120);

	/// <summary>
	/// Runs tool (found with <see cref="RequiredTools.Require"/> on env's PATH) with args, in an environment that holds env and nothing
	/// else, with stdin written to it and closed. Past its deadline the process and every process under it are killed, and the
	/// test fails.
	/// </summary>
	public static ProcessResult Run(string tool, IEnumerable<string> args, IReadOnlyDictionary<string, string> env, string? stdin = null,
		string? workingDirectory = null, TimeSpan? deadline = null)
	{
		var limit = deadline ?? DefaultDeadline;
		var start = new ProcessStartInfo(RequiredTools.Require(tool, env.GetValueOrDefault("PATH", "")))
		{
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			WorkingDirectory = workingDirectory ?? Environment.CurrentDirectory,
		};
		foreach (var arg in args)
			start.ArgumentList.Add(arg);
		start.Environment.Clear();
		foreach (var (name, value) in env)
			start.Environment[name] = value;

		using var process = Process.Start(start)!;
		var stdout = process.StandardOutput.ReadToEndAsync();
		var stderr = process.StandardError.ReadToEndAsync();
		try
		{
			process.StandardInput.Write(stdin ?? "");
			process.StandardInput.Close();
		}
		catch (IOException)
		{
			// The process exited without reading all of stdin; what it wrote is still collected below.
		}

		if (!process.WaitForExit(limit))
		{
			process.Kill(entireProcessTree: true);
			process.WaitForExit();
			Assert.Fail($"{tool} {string.Join(' ', start.ArgumentList)} ran past its {limit.TotalSeconds}-second deadline and was killed "
				+ $"with every process under it. Its output so far:\n{Collected(stdout)}\n{Collected(stderr)}");
		}
		process.WaitForExit();
		return new ProcessResult(process.ExitCode, stdout.GetAwaiter().GetResult(), stderr.GetAwaiter().GetResult());
	}

	// What a killed process had written, if its pipe has closed within a few seconds (a process it orphaned may hold it open).
	static string Collected(Task<string> output) => output.Wait(TimeSpan.FromSeconds(5)) ? output.Result : "(its output never closed)";
}
