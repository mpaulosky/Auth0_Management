using Scripts.Tests.Integration.Parity;

namespace Scripts.Tests.Integration;

// Runs a .github/scripts/<script>.cs entry file as CI does, a built program in a child process, so a test can pin what CI acts on: its
// exit code. A unit test calls the script's logic, never the entry file's top-level statements, so it can't see an entry that drops the
// logic's exit code (River's E1 on #249). Any entry script can use this: check_required_checks_docs.cs (#239) and check_windows_paths.cs
// (#271) do.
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

	// An environment for an entry that runs git, and for its test's fixture git (#2's rule): from (BuildEnvironment() by default) with
	// every GIT_* variable dropped, as a hook's GIT_DIR or GIT_INDEX_FILE would point git at this repository, then Workflows.Tests'
	// GitEnvironment.Isolated(home) on top but its PATH (from's stays, so dotnet and git are found): home as HOME and XDG_CONFIG_HOME's
	// parent, no global or system config, hooks off, and the rest its own comment lists (no credential prompt, file transport only, a
	// fixed author and committer). GIT_CEILING_DIRECTORIES is ceiling, so git looks for no repository in it or above it. home must exist.
	public static Dictionary<string, string> GitIsolated(string home, string ceiling, IReadOnlyDictionary<string, string>? from = null)
	{
		var environment = new Dictionary<string, string>(from ?? ScriptBuilds.BuildEnvironment(), StringComparer.Ordinal);
		foreach (var name in environment.Keys.Where(name => name.StartsWith("GIT_", StringComparison.Ordinal)).ToList())
			environment.Remove(name);
		foreach (var (name, value) in Workflows.Tests.Support.GitEnvironment.Isolated(home).Where(variable => variable.Key != "PATH"))
			environment[name] = value;
		environment["GIT_CEILING_DIRECTORIES"] = ceiling;
		return environment;
	}

	// The repository's global.json, copied into folder.
	public static void CopyGlobalJson(string folder) => File.Copy(Repo.Path("global.json"), Path.Join(folder, "global.json"));
}
