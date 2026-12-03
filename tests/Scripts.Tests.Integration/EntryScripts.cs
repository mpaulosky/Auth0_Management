using Scripts.Tests.Integration.Parity;

namespace Scripts.Tests.Integration;

// Runs a .github/scripts/<script>.cs entry file as CI does, a built program in a child process, so a test can pin what CI acts on: its
// exit code. A unit test calls the script's logic, never the entry file's top-level statements, so it can't see an entry that drops the
// logic's exit code (River's E1 on #249). Any entry script can use this; the first is check_required_checks_docs.cs (#239).
static class EntryScripts
{
	static readonly TimeSpan Limit = TimeSpan.FromSeconds(120);

	// Builds the entry once per test run (ScriptBuilds), then runs `dotnet run --no-build --file <entry> -- <args>` in cwd. Pass a cwd
	// outside the repository only with a copy of its global.json in it or above it (CopyGlobalJson), so dotnet picks the SDK that built it.
	// The run's environment is ScriptBuilds.BuildEnvironment() unless the caller gives one (GitIsolated, for an entry that runs git).
	public static async Task<Ran> RunAsync(string script, IEnumerable<string> args, string cwd, CancellationToken cancellation,
		IReadOnlyDictionary<string, string>? environment = null)
	{
		var entry = await ScriptBuilds.EntryAsync(script);
		var ran = await Tool.RunAsync(ScriptBuilds.Dotnet, ["run", "--no-build", "--file", entry, "--", .. args], cwd,
			environment ?? ScriptBuilds.BuildEnvironment(), timeout: Limit, cancellation: cancellation);
		Assert.False(ran.TimedOut, $"{script}.cs didn't exit in {Limit}");
		return ran;
	}

	// BuildEnvironment() without any GIT_* variable (a hook's GIT_DIR or GIT_INDEX_FILE would point git at this repository), with no
	// global or system config and no repository looked for above ceiling, so a git the entry runs, and a fixture's, see only the
	// fixture (#2).
	public static Dictionary<string, string> GitIsolated(string ceiling)
	{
		var environment = ScriptBuilds.BuildEnvironment();
		foreach (var name in environment.Keys.Where(name => name.StartsWith("GIT_", StringComparison.Ordinal)).ToList())
			environment.Remove(name);
		environment["GIT_CONFIG_GLOBAL"] = "/dev/null";
		environment["GIT_CONFIG_NOSYSTEM"] = "1";
		environment["GIT_CEILING_DIRECTORIES"] = ceiling;
		environment["GIT_TERMINAL_PROMPT"] = "0";
		return environment;
	}

	// The repository's global.json, copied into folder.
	public static void CopyGlobalJson(string folder) => File.Copy(Repo.Path("global.json"), Path.Join(folder, "global.json"));
}
