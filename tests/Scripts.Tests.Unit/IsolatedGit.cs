using Workflows.Tests.Support;

namespace Baseline.Tests;

// The test-isolation rule of #2 for a script that runs git in this process (CheckWindowsPaths' git ls-files): this process's
// environment, and so every git it starts, gets Workflows.Tests' GitEnvironment.Isolated, with a temporary folder as HOME. Every GIT_*
// variable goes first (GIT_DIR, GIT_INDEX_FILE, GIT_CONFIG_PARAMETERS, a GIT_CONFIG_SYSTEM path), as Isolated starts from an empty
// environment. PATH stays. Dispose puts every variable back as it was and removes the folder.
//
// The environment is the process's, so a class that uses this must be in this collection: xUnit runs a collection with parallelization
// off on its own, after the others, so no other test's process starts under it.
[CollectionDefinition(nameof(IsolatedGit), DisableParallelization = true)]
public sealed class IsolatedGitCollection;

sealed class IsolatedGit : IDisposable
{
	readonly string home = Directory.CreateTempSubdirectory("isolated-git-home.").FullName;
	readonly Dictionary<string, string?> saved = new(StringComparer.Ordinal);

	public IsolatedGit()
	{
		foreach (var name in Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(name => name.StartsWith("GIT_", StringComparison.Ordinal)).ToList())
			Set(name, null);
		foreach (var (name, value) in GitEnvironment.Isolated(home).Where(variable => variable.Key != "PATH"))
			Set(name, value);
	}

	void Set(string name, string? value)
	{
		saved.TryAdd(name, Environment.GetEnvironmentVariable(name));
		Environment.SetEnvironmentVariable(name, value);
	}

	public void Dispose()
	{
		foreach (var (name, value) in saved)
			Environment.SetEnvironmentVariable(name, value);
		Directory.Delete(home, recursive: true);
	}
}
