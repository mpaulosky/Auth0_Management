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

	// A link to the checkout, and a folder in the checkout reached through a link to it: neither path names the checkout as written.
	[Theory]
	[InlineData("")]
	[InlineData("tests")]
	public void Run_AWorkingDirectoryThatLinksIntoTheRepo_IsRejected(string under)
	{
		using var folder = new TempFolder();
		var link = folder.File("checkout");
		Directory.CreateSymbolicLink(link, Repo.Root);

		Assert.Throws<ArgumentException>(() => Processes.Run("bash", ["-c", "true"],
			new Dictionary<string, string> { ["PATH"] = Environment.GetEnvironmentVariable("PATH") ?? "" },
			workingDirectory: System.IO.Path.Combine(link, under)));
	}
}
