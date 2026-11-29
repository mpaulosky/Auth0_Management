using System.Collections.Concurrent;

namespace Scripts.Tests.Integration.Parity;

// Builds each script's entry file once per test run, as CI does before it runs one: `dotnet build .github/scripts/<script>.cs` from the
// repository root, so the SDK is the one global.json names. Every case then runs it with `dotnet run --no-build --file`, which keeps the
// build out of each case's time and its output out of each case's stderr.
static class ScriptBuilds
{
	static readonly ConcurrentDictionary<string, Lazy<Task<string>>> Builds = new(StringComparer.Ordinal);

	// The dotnet host: the one that runs these tests when it can be found, else the first on PATH.
	public static readonly string Dotnet = FindDotnet();

	// The entry file's full path, once its build has succeeded.
	public static Task<string> EntryAsync(string script) =>
		Builds.GetOrAdd(script, name => new Lazy<Task<string>>(() => BuildAsync(name))).Value;

	static async Task<string> BuildAsync(string script)
	{
		var entry = Repo.Path(".github", "scripts", $"{script}.cs");
		if (!File.Exists(entry))
			throw new FileNotFoundException($"no script {entry}", entry);

		var environment = BuildEnvironment();
		var ran = await Tool.RunAsync(Dotnet, ["build", entry], Repo.Root, environment, timeout: TimeSpan.FromMinutes(5));
		if (ran.Code != 0)
			throw new InvalidOperationException($"dotnet build {entry} exited {ran.Code?.ToString() ?? "(timed out)"}:\n{ran.StdoutText}{ran.StderrText}");
		return entry;
	}

	// The caller's environment, cleaned, with the CLI's telemetry, first-run text and build servers off, so no server outlives the run.
	public static Dictionary<string, string> BuildEnvironment()
	{
		var environment = Tool.CleanEnvironment();
		environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
		environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1";
		environment["DOTNET_NOLOGO"] = "1";
		environment["MSBUILDDISABLENODEREUSE"] = "1";
		environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
		environment["UseSharedCompilation"] = "false";
		return environment;
	}

	static string FindDotnet()
	{
		var host = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
		if (!string.IsNullOrEmpty(host) && File.Exists(host))
			return host;
		return Tool.Which("dotnet") ?? throw new InvalidOperationException("dotnet is not on PATH");
	}
}
