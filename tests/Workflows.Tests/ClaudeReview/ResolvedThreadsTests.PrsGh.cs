using System.Text.Json.Nodes;

using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// Which gh the resolved step's C# runs (#250, M5): Gh.Run starts it through Script.Start, from the absolute PATH folders only, never the
// PR's gh in the checkout the step runs from. See ReviewNotesTests.PrsGh.cs, which holds the notes step, the other caller of Gh.Run.
public partial class ResolvedThreadsTests
{
	[Fact]
	public void ResolvedStep_AGhInTheCheckoutOrARelativePathFolder_TheCSharpNeverRuns()
	{
		using var folder = new TempFolder();
		var checkout = folder.Folder("checkout");
		var marker = folder.File("marker");
		PrPrograms.Plant(checkout, "gh", Path.Combine(Fakes.Folder("ThreadPages"), "gh"), marker);
		var cantStart = PrPrograms.CantStart(folder.Folder("cant-start"), "gh");
		var pagesFile = folder.File("pages.json");
		File.WriteAllText(pagesFile, Pages(Page(false, Thread([Comment("R1: a finding")]))).ToJsonString());
		var calls = folder.File("calls.txt");
		var output = folder.File("output.txt");

		foreach (var relative in PrPrograms.RelativeFolders)
		{
			var env = new Dictionary<string, string>
			{
				// Before the fake, an absolute folder whose gh can't start: the C# passes over it to the fake, as the Python does.
				["PATH"] = $"{relative}:{cantStart}:{Fakes.OnPath("ThreadPages")}",
				["GH_TOKEN"] = "token",
				["REPOSITORY"] = "owner/repo",
				["PR_NUMBER"] = "59",
				["GITHUB_OUTPUT"] = output,
				["FAKE_PAGES"] = pagesFile,
				["FAKE_CALLS"] = calls,
				["FAKE_AUTHOR"] = new JsonObject { ["login"] = "author", ["__typename"] = "User" }.ToJsonString(),
			};
			File.WriteAllText(calls, "");
			File.WriteAllText(output, "");

			Steps.RunEach(Step, env, (which, result) =>
			{
				// The Python runs the PR's gh, as subprocess searches every folder; the C# must not, and must still reach the fake.
				Assert.True(File.Exists(marker) == (which == "Python"), $"{which} with PATH '{relative}' ran the PR's gh: {(File.Exists(marker) ? File.ReadAllText(marker) : "")}");
				Assert.True(result.ExitCode == 0, $"{which} with PATH '{relative}': {result.Stdout}{result.Stderr}");
				Assert.True(StepOutputs.Read(output).ContainsKey("threads"), $"{which} with PATH '{relative}' wrote no threads");
				Assert.NotEmpty(File.ReadAllLines(calls));
				File.Delete(marker);
				File.WriteAllText(calls, "");
				File.WriteAllText(output, "");
			}, workingDirectory: checkout);
		}
	}
}
