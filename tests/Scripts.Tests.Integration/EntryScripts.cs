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
	public static async Task<Ran> RunAsync(string script, IEnumerable<string> args, string cwd, CancellationToken cancellation)
	{
		var entry = await ScriptBuilds.EntryAsync(script);
		var ran = await Tool.RunAsync(ScriptBuilds.Dotnet, ["run", "--no-build", "--file", entry, "--", .. args], cwd, ScriptBuilds.BuildEnvironment(),
			timeout: Limit, cancellation: cancellation);
		Assert.False(ran.TimedOut, $"{script}.cs didn't exit in {Limit}");
		return ran;
	}

	// The repository's global.json, copied into folder.
	public static void CopyGlobalJson(string folder) => File.Copy(Repo.Path("global.json"), Path.Join(folder, "global.json"));
}
