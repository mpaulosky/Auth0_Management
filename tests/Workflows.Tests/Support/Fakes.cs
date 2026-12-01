namespace Workflows.Tests.Support;

/// <summary>
/// The test doubles a step runs in place of a real tool: checked-in bash scripts under tests/Workflows.Tests/Fakes/, one folder
/// each, holding a file named for the tool. A test puts a folder first on the step's PATH. The scripts are run where they are
/// and never written by a test, so no test can hold one open for writing while another runs it (ETXTBSY, "Text file busy").
/// </summary>
internal static class Fakes
{
	/// <summary>The folder of the fake name, which holds its tool.</summary>
	public static string Folder(string name) => Repo.Path("tests", "Workflows.Tests", "Fakes", name);

	/// <summary>A PATH with the fake name's folder first, then this process's PATH.</summary>
	public static string OnPath(string name) => $"{Folder(name)}:{Environment.GetEnvironmentVariable("PATH")}";
}
