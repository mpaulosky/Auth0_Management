namespace Workflows.Tests.Support;

/// <summary>An environment for git that no user or system config reaches.</summary>
internal static class GitEnvironment
{
	/// <summary>
	/// PATH, a HOME that doesn't exist, no global or system config, and a fixed author and committer. Processes.Run starts
	/// from an empty environment, so nothing else (GIT_DIR, GIT_INDEX_FILE, a developer's hooks or signing) gets in.
	/// </summary>
	public static Dictionary<string, string> Isolated(string home) => home is null ? throw new ArgumentNullException(nameof(home)) : new(StringComparer.Ordinal)
	{
		["PATH"] = Environment.GetEnvironmentVariable("PATH") ?? "",
		["HOME"] = "/nonexistent/workflows-tests-home",
		["GIT_CONFIG_GLOBAL"] = "/dev/null",
		["GIT_CONFIG_NOSYSTEM"] = "1",
		["GIT_AUTHOR_NAME"] = "Test",
		["GIT_AUTHOR_EMAIL"] = "test@example.com",
		["GIT_COMMITTER_NAME"] = "Test",
		["GIT_COMMITTER_EMAIL"] = "test@example.com",
	};
}
