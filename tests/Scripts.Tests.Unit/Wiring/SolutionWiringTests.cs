using System.Xml.Linq;

using Baseline;

namespace Scripts.Tests.Unit.Wiring;

// The script test projects and Workflows.Tests are part of the build: the solution lists them under /tests/, so `dotnet build` of
// the slnx (and an IDE) compiles them, and discover_tests.cs, which CI's test matrix and the pre-push hook read, finds each as a
// test project. The hook builds the solution, then tests each project with --no-build: a project the solution doesn't list isn't
// built, so the hook's run of it fails.
public class SolutionWiringTests
{
	public static TheoryData<string> WiredTestProjects => new(
			"tests/Scripts.Tests.Unit/Scripts.Tests.Unit.csproj",
			"tests/Scripts.Tests.Integration/Scripts.Tests.Integration.csproj",
			"tests/Workflows.Tests/Workflows.Tests.csproj");

	[Theory]
	[MemberData(nameof(WiredTestProjects))]
	public void Slnx_WiredTestProject_IsListedUnderTheTestsFolder(string project)
	{
		var solution = XDocument.Load(Repo.Path("Auth0_Management.slnx"));

		var tests = solution.Root!.Elements("Folder").Single(folder => (string?)folder.Attribute("Name") == "/tests/");

		Assert.Contains(project, tests.Elements("Project").Select(element => (string?)element.Attribute("Path")));
		Assert.True(File.Exists(Repo.Path(project)), $"{project} is listed but doesn't exist");
	}

	[Fact]
	public void DiscoverTestsList_RepoRoot_ListsEachWiredTestProject()
	{
		StringWriter stdout = new(), stderr = new();

		var code = DiscoverTests.Run(["--root", Repo.Root, "--list"], stdout, stderr);

		Assert.Equal(0, code);
		var listed = stdout.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
		Assert.Subset(listed.ToHashSet(), WiredTestProjects.Select(row => row.Data).ToHashSet());
	}
}
