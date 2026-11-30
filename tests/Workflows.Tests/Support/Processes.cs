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
		string? workingDirectory = null, TimeSpan? deadline = null) => throw new NotImplementedException();
}
