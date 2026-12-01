namespace Workflows.Tests.Support;

/// <summary>An environment for git that reads no user or system config, runs no hooks and reaches no remote but a local path.</summary>
internal static class GitEnvironment
{
	/// <summary>
	/// The environment for git, with home (a folder that exists) as HOME:
	/// <list type="bullet">
	/// <item>PATH; HOME, XDG_CONFIG_HOME (home/.config) and GH_CONFIG_DIR (home/.config/gh), the last two created;</item>
	/// <item>no global or system config (GIT_CONFIG_GLOBAL=/dev/null, GIT_CONFIG_NOSYSTEM=1);</item>
	/// <item>hooks off: core.hooksPath=/dev/null, given through GIT_CONFIG_COUNT, so it holds over a repository's own setting;</item>
	/// <item>no prompt for credentials (GIT_TERMINAL_PROMPT=0), and only the file transport (GIT_ALLOW_PROTOCOL=file);</item>
	/// <item>a fixed author and committer.</item>
	/// </list>
	/// Processes.Run starts from an empty environment, so nothing else (GIT_DIR, GIT_INDEX_FILE, a developer's signing) is inherited.
	/// </summary>
	public static Dictionary<string, string> Isolated(string home)
	{
		ArgumentNullException.ThrowIfNull(home);
		if (!Directory.Exists(home))
			throw new ArgumentException($"HOME must be a folder that exists: {home}", nameof(home));
		var config = Directory.CreateDirectory(System.IO.Path.Combine(home, ".config")).FullName;
		var gh = Directory.CreateDirectory(System.IO.Path.Combine(config, "gh")).FullName;
		return new(StringComparer.Ordinal)
		{
			["PATH"] = Environment.GetEnvironmentVariable("PATH") ?? "",
			["HOME"] = home,
			["XDG_CONFIG_HOME"] = config,
			["GH_CONFIG_DIR"] = gh,
			["GIT_CONFIG_GLOBAL"] = "/dev/null",
			["GIT_CONFIG_NOSYSTEM"] = "1",
			["GIT_CONFIG_COUNT"] = "1",
			["GIT_CONFIG_KEY_0"] = "core.hooksPath",
			["GIT_CONFIG_VALUE_0"] = "/dev/null",
			["GIT_TERMINAL_PROMPT"] = "0",
			["GIT_ALLOW_PROTOCOL"] = "file",
			["GIT_AUTHOR_NAME"] = "Test",
			["GIT_AUTHOR_EMAIL"] = "test@example.com",
			["GIT_COMMITTER_NAME"] = "Test",
			["GIT_COMMITTER_EMAIL"] = "test@example.com",
		};
	}
}
