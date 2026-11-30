namespace Workflows.Tests.Support;

// No process a test starts runs in the checkout: it defaults to a temp folder of its own, and a folder in the checkout is refused.
public class ProcessesTests
{
	[Fact]
	public void Run_NoWorkingDirectory_RunsOutsideTheRepo()
	{
		var result = Processes.Run("bash", ["-c", "pwd -P"], new Dictionary<string, string> { ["PATH"] = Environment.GetEnvironmentVariable("PATH") ?? "" });

		var folder = result.Stdout.TrimEnd('\n');
		Assert.False(folder == Repo.Root || folder.StartsWith(Repo.Root + "/", StringComparison.Ordinal), $"it ran in {folder}, in the checkout");
	}

	[Fact]
	public void Run_AWorkingDirectoryInTheRepo_IsRejected() =>
		Assert.Throws<ArgumentException>(() => Processes.Run("bash", ["-c", "true"],
			new Dictionary<string, string> { ["PATH"] = Environment.GetEnvironmentVariable("PATH") ?? "" }, workingDirectory: Repo.Path("tests")));
}
