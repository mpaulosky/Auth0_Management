namespace Workflows.Tests.Support;

// A developer's git config (a global hook, commit signing, an identity) must not reach a test's repositories, a repository's own hooks
// don't run, and git reaches no remote but a local path.
public class GitEnvironmentTests
{
	[Fact]
	public void Isolated_Git_ReadsNoUserOrSystemConfig()
	{
		using var folder = new TempFolder();

		var result = Processes.Run("git", ["config", "--list", "--show-scope"], GitEnvironment.Isolated(folder.Folder("home")), workingDirectory: folder.Folder("work"));

		// Only the hooks setting the environment itself gives: any global or system file would add lines.
		Assert.Equal("command\tcore.hookspath=/dev/null\n", result.Stdout);
	}

	[Fact]
	public void Isolated_Git_CommitsAsTheTestIdentity()
	{
		using var folder = new TempFolder();
		var env = GitEnvironment.Isolated(folder.Folder("home"));
		var repo = folder.Folder("repo");
		Assert.Equal(0, Processes.Run("git", ["init", "-q"], env, workingDirectory: repo).ExitCode);
		Assert.Equal(0, Processes.Run("git", ["commit", "-q", "--allow-empty", "-m", "test"], env, workingDirectory: repo).ExitCode);

		var result = Processes.Run("git", ["log", "-1", "--format=%an <%ae> %cn <%ce>"], env, workingDirectory: repo);

		Assert.Equal("Test <test@example.com> Test <test@example.com>\n", result.Stdout);
	}

	[Fact]
	public void Isolated_Git_RunsNoHooks()
	{
		using var folder = new TempFolder();
		var env = GitEnvironment.Isolated(folder.Folder("home"));
		var repo = folder.Folder("repo");
		Assert.Equal(0, Processes.Run("git", ["init", "-q"], env, workingDirectory: repo).ExitCode);
		var hook = System.IO.Path.Combine(repo, ".git", "hooks", "pre-commit");
		File.WriteAllText(hook, "#!/bin/sh\necho HOOK RAN >&2\nexit 1\n");
		File.SetUnixFileMode(hook, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

		var result = Processes.Run("git", ["commit", "-q", "--allow-empty", "-m", "test"], env, workingDirectory: repo);

		Assert.True(result.ExitCode == 0, result.Stderr);
	}

	[Fact]
	public void Isolated_Git_ReachesNoRemoteOverHttps()
	{
		using var folder = new TempFolder();

		var result = Processes.Run("git", ["ls-remote", "https://github.com/github/gitignore"], GitEnvironment.Isolated(folder.Folder("home")),
			workingDirectory: folder.Folder("work"));

		Assert.NotEqual(0, result.ExitCode);
		// Refused before any connection. A machine that is merely offline would fail to resolve the host instead.
		Assert.Contains("transport 'https' not allowed", result.Stderr, StringComparison.Ordinal);
	}

	[Fact]
	public void Isolated_Home_IsTheDirectoryGiven()
	{
		using var folder = new TempFolder();
		var home = folder.Folder("home");

		var env = GitEnvironment.Isolated(home);

		Assert.Equal(home, env["HOME"]);
		Assert.Equal(System.IO.Path.Combine(home, ".config"), env["XDG_CONFIG_HOME"]);
		Assert.Equal(System.IO.Path.Combine(home, ".config", "gh"), env["GH_CONFIG_DIR"]);
	}
}
