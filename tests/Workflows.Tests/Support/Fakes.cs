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
	public static string OnPath(string name) => OnPath(name, Environment.GetEnvironmentVariable("PATH"));

	/// <summary>
	/// A PATH with the fake name's folder first, then path. The fakes are bash scripts, so it fails the test, naming bash and how to
	/// install it, when that PATH has no bash: a Python step would read the fake's failure to start as the API failing.
	/// </summary>
	internal static string OnPath(string name, string? path)
	{
		var onPath = $"{Folder(name)}{System.IO.Path.PathSeparator}{path}";
		RequiredTools.Require("bash", onPath);
		return onPath;
	}
}
