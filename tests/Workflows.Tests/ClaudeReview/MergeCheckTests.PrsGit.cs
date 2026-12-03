using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// Which git the check step's C# runs (#250, M4 and M6): Git.Started starts it through Script.Start, from the absolute PATH folders only.
// The step runs from the PR's checkout, where .NET's own lookup of the bare name "git" would find the PR's git first. As
// DiffStep_AGitInARelativePathFolder_TheCSharpNeverRuns, the Python is the foil: subprocess searches every PATH folder, the relative
// ones too, so it runs the PR's git.
public partial class MergeCheckTests
{
	[Fact]
	public void CheckStep_AGitInTheCheckoutOrARelativePathFolder_TheCSharpNeverRuns()
	{
		using var repo = new History();
		var head = repo.Merge("main");
		using var folder = new TempFolder();
		var marker = folder.File("marker");
		PrPrograms.Plant(repo.Path, "git", RequiredTools.Require("git"), marker);
		// Before the real git, an absolute folder whose git can't start: the C# passes over it to the real one, as the Python does.
		var cantStart = PrPrograms.CantStart(folder.Folder("cant-start"), "git");

		foreach (var relative in PrPrograms.RelativeFolders)
		{
			var check = repo.Check(head, [repo.Rev], path: $"{relative}:{cantStart}:{Fakes.OnPath("RoutedGh")}", each: (which, result) =>
			{
				// The Python runs the PR's git, as subprocess searches every folder; the C# must not, and must still reach the real one.
				Assert.True(File.Exists(marker) == (which == "Python"), $"{which} with PATH '{relative}' ran the PR's git: {(File.Exists(marker) ? File.ReadAllText(marker) : "")}");
				Assert.True(result.ExitCode == 0, $"{which} with PATH '{relative}': {result.Stdout}{result.Stderr}");
				Assert.StartsWith("::notice::", result.Stdout, StringComparison.Ordinal);
				File.Delete(marker);
			});

			AssertSkip("true", check);
		}
	}

	[Fact]
	public void CheckStep_NoAbsoluteGitStarts_TheCSharpRunsNoGitByItsBareName()
	{
		using var repo = new History();
		var head = repo.Merge("main");
		using var folder = new TempFolder();
		var marker = folder.File("marker");
		PrPrograms.Plant(repo.Path, "git", RequiredTools.Require("git"), marker);
		// Every absolute folder fails: one whose git can't start, the tools and the fake gh's, which have none. No relative folder, so
		// neither run looks in the checkout unless it falls back to the bare name.
		var cantStart = PrPrograms.CantStart(folder.Folder("cant-start"), "git");
		var tools = PrPrograms.Tools(folder.Folder("tools"), "bash", "python3", "dotnet", "jq");

		repo.Check(head, [repo.Rev], path: $"{cantStart}:{tools}:{Fakes.Folder("RoutedGh")}", each: (which, result) =>
		{
			// git can't start: an OSError the Python doesn't catch, and a Win32Exception the C# doesn't, so each fails the step.
			Assert.False(File.Exists(marker), $"{which} ran the PR's git: {(File.Exists(marker) ? File.ReadAllText(marker) : "")}");
			Assert.True(result.ExitCode == 1, $"{which}: exit {result.ExitCode}\n{result.Stdout}{result.Stderr}");
		});
	}
}
