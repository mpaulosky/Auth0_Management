using System.Xml.Linq;

using Baseline;

namespace Scripts.Tests.Unit.Wiring;

// The script test projects are part of the build: the solution lists them under /tests/, so `dotnet build` of the slnx (and an IDE)
// compiles them, and discover_tests.cs, which CI's test matrix and the pre-push hook read, finds both as test projects.
public class SolutionWiringTests
{
	public static TheoryData<string> ScriptTestProjects => new(
			"tests/Scripts.Tests.Unit/Scripts.Tests.Unit.csproj",
			"tests/Scripts.Tests.Integration/Scripts.Tests.Integration.csproj");

	[Theory]
	[MemberData(nameof(ScriptTestProjects))]
	public void Slnx_ScriptTestProject_IsListedUnderTheTestsFolder(string project)
	{
		var solution = XDocument.Load(Repo.Path("Auth0_Management.slnx"));

		var tests = solution.Root!.Elements("Folder").Single(folder => (string?)folder.Attribute("Name") == "/tests/");

		Assert.Contains(project, tests.Elements("Project").Select(element => (string?)element.Attribute("Path")));
		Assert.True(File.Exists(Repo.Path(project)), $"{project} is listed but doesn't exist");
	}

	[Fact]
	public void DiscoverTestsList_RepoRoot_ListsBothScriptTestProjects()
	{
		StringWriter stdout = new(), stderr = new();

		var code = DiscoverTests.Run(["--root", Repo.Root, "--list"], stdout, stderr);

		Assert.Equal(0, code);
		var listed = stdout.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
		Assert.Subset(listed.ToHashSet(), ScriptTestProjects.Select(row => row.Data).ToHashSet());
	}
}
