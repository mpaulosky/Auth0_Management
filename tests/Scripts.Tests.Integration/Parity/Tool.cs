using System.Diagnostics;

namespace Scripts.Tests.Integration.Parity;

// One finished process: its exit code (null when it timed out and was killed), stdout and stderr as bytes.
sealed record Ran(int? Code, byte[] Stdout, byte[] Stderr)
{
	public bool TimedOut => Code is null;

	public string StdoutText => System.Text.Encoding.UTF8.GetString(Stdout);

	public string StderrText => System.Text.Encoding.UTF8.GetString(Stderr);
}

// Runs a process with its arguments as given (no shell), in a folder, with an environment and stdin of the caller's choosing.
static class Tool
{
	// Variables that would let the caller's own build, test or CI context reach a child: MSBuild's, the test platform's and the runner's,
	// and the code coverage profiler's. `dotnet test --coverage` attaches the profiler through these, and a child that kept them would
	// be instrumented too, putting the scripts it runs into this project's coverage report.
	static readonly string[] InheritedPrefixes =
	[
		"MSBUILD", "MSBuild", "TESTINGPLATFORM_", "DOTNET_HOST_PATH",
		"CODE_COVERAGE_", "CORECLR_ENABLE_PROFILING", "CORECLR_PROFILER", "COR_ENABLE_PROFILING", "COR_PROFILER",
		"MicrosoftInstrumentationEngine_",
	];

	// The caller's environment without the variables a build started by `dotnet test` passes down.
	public static Dictionary<string, string> CleanEnvironment()
	{
		var environment = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
		{
			var name = (string)entry.Key;
			if (!InheritedPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
				environment[name] = (string?)entry.Value ?? "";
		}
		return environment;
	}

	public static async Task<Ran> RunAsync(string file, IEnumerable<string> args, string cwd, IReadOnlyDictionary<string, string>? environment = null,
		byte[]? stdin = null, TimeSpan? timeout = null, CancellationToken cancellation = default)
	{
		var start = new ProcessStartInfo(file)
		{
			WorkingDirectory = cwd,
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
		};
		foreach (var arg in args)
			start.ArgumentList.Add(arg);
		if (environment is not null)
		{
			start.Environment.Clear();
			foreach (var (name, value) in environment)
				start.Environment[name] = value;
		}

		using var process = Process.Start(start) ?? throw new InvalidOperationException($"{file} didn't start");
		using MemoryStream stdout = new(), stderr = new();
		var reading = Task.WhenAll(process.StandardOutput.BaseStream.CopyToAsync(stdout, cancellation),
			process.StandardError.BaseStream.CopyToAsync(stderr, cancellation));
		try
		{
			if (stdin is { Length: > 0 })
				await process.StandardInput.BaseStream.WriteAsync(stdin, cancellation);
			process.StandardInput.Close();
		}
		catch (IOException)
		{
			// The child exited, or closed its stdin, before reading it all: its exit says what happened.
		}

		using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
		limit.CancelAfter(timeout ?? TimeSpan.FromMinutes(5));
		try
		{
			await process.WaitForExitAsync(limit.Token);
		}
		catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
		{
			process.Kill(entireProcessTree: true);
			await process.WaitForExitAsync(CancellationToken.None);
			await reading;
			return new Ran(null, stdout.ToArray(), stderr.ToArray());
		}
		await reading;
		return new Ran(process.ExitCode, stdout.ToArray(), stderr.ToArray());
	}

	// The absolute path of a command on the caller's PATH, or null.
	public static string? Which(string command) =>
		(Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
			.Where(Path.IsPathRooted)
			.Select(folder => Path.Combine(folder, command))
			.FirstOrDefault(File.Exists);
}
