namespace Workflows.Tests.Support;

/// <summary>An environment for git that no user or system config reaches.</summary>
internal static class GitEnvironment
{
	/// <summary>
	/// PATH, a HOME that doesn't exist, no global or system config, and a fixed author and committer. Processes.Run starts
	/// from an empty environment, so nothing else (GIT_DIR, GIT_INDEX_FILE, a developer's hooks or signing) gets in.
	/// </summary>
	public static Dictionary<string, string> Isolated() => throw new NotImplementedException();
}
