namespace Workflows.Tests.Support;

// A developer's git config (a global hook, commit signing, an identity) must not reach a test's repositories.
public class GitEnvironmentTests
{
	[Fact]
	public void Isolated_Git_ReadsNoUserOrSystemConfig()
	{
		var folder = Directory.CreateTempSubdirectory("workflows-tests-");
		try
		{
			var result = Processes.Run("git", ["config", "--list", "--show-origin"], GitEnvironment.Isolated(), workingDirectory: folder.FullName);

			Assert.Equal("", result.Stdout);
		}
		finally
		{
			folder.Delete(recursive: true);
		}
	}

	[Fact]
	public void Isolated_Git_CommitsAsTheTestIdentity()
	{
		var folder = Directory.CreateTempSubdirectory("workflows-tests-");
		try
		{
			var env = GitEnvironment.Isolated();
			Assert.Equal(0, Processes.Run("git", ["init", "-q"], env, workingDirectory: folder.FullName).ExitCode);
			Assert.Equal(0, Processes.Run("git", ["commit", "-q", "--allow-empty", "-m", "test"], env, workingDirectory: folder.FullName).ExitCode);

			var result = Processes.Run("git", ["log", "-1", "--format=%an <%ae> %cn <%ce>"], env, workingDirectory: folder.FullName);

			Assert.Equal("Test <test@example.com> Test <test@example.com>\n", result.Stdout);
		}
		finally
		{
			folder.Delete(recursive: true);
		}
	}

	[Fact]
	public void Isolated_Home_DoesNotExist()
	{
		var home = GitEnvironment.Isolated()["HOME"];

		Assert.False(Directory.Exists(home), home);
	}
}
