using System.Text;

using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// Which gh the notes step's C# runs (#250, M5 and M6): Gh.Run starts it through Script.Start, from the absolute PATH folders only. The
// step runs from the PR's checkout, where .NET's own lookup of the bare name "gh" would find the PR's gh first, and run it with GH_TOKEN.
// As DiffStep_AGitInARelativePathFolder_TheCSharpNeverRuns, the Python is the foil: subprocess searches every PATH folder, the
// relative ones too, so it runs the PR's gh, which shows the PR's gh is where a lookup that isn't held to absolute folders finds it.
public partial class ReviewNotesTests
{
	/// <summary>The env for a notes run in folder against Notes, with path as PATH; calls and the PR's gh's marker in folder.</summary>
	static Dictionary<string, string> PrsGhEnv(TempFolder folder, string path)
	{
		var output = folder.File("output");
		File.WriteAllText(output, "");
		var calls = folder.File("calls");
		File.WriteAllText(calls, "");
		var pullFile = folder.File("pull.json");
		File.WriteAllBytes(pullFile, Encoding.UTF8.GetBytes(Pull(Notes)));
		return new Dictionary<string, string>
		{
			["PATH"] = path,
			["GITHUB_OUTPUT"] = output,
			["GH_TOKEN"] = "x",
			["REPOSITORY"] = "o/r",
			["PR_NUMBER"] = "7",
			["FAKE_PULL_FILE"] = pullFile,
			["FAKE_CALLS"] = calls,
		};
	}

	[Fact]
	public void NotesStep_AGhInTheCheckoutOrARelativePathFolder_TheCSharpNeverRuns()
	{
		using var folder = new TempFolder();
		var checkout = folder.Folder("checkout");
		var marker = folder.File("marker");
		var fake = Path.Combine(Fakes.Folder("PullDescription"), "gh");
		PrPrograms.Plant(checkout, "gh", fake, marker);
		// Before the fake, an absolute folder whose gh can't start: the C# passes over it to the fake, as the Python does.
		var cantStart = PrPrograms.CantStart(folder.Folder("cant-start"), "gh");

		foreach (var relative in PrPrograms.RelativeFolders)
		{
			var env = PrsGhEnv(folder, $"{relative}:{cantStart}:{Fakes.OnPath("PullDescription")}");

			Steps.RunEach(Step, env, (which, result) =>
			{
				// The Python runs the PR's gh, as subprocess searches every folder; the C# must not, and must still reach the fake.
				Assert.True(File.Exists(marker) == (which == "Python"), $"{which} with PATH '{relative}' ran the PR's gh: {(File.Exists(marker) ? File.ReadAllText(marker) : "")}");
				Assert.True(result.ExitCode == 0, $"{which} with PATH '{relative}': {result.Stdout}{result.Stderr}");
				Assert.Contains("R3 (Advisory)", File.ReadAllText(env["GITHUB_OUTPUT"], Encoding.UTF8), StringComparison.Ordinal);
				Assert.NotEmpty(File.ReadAllLines(env["FAKE_CALLS"]));
				File.Delete(marker);
				File.WriteAllText(env["GITHUB_OUTPUT"], "");
				File.WriteAllText(env["FAKE_CALLS"], "");
			}, workingDirectory: checkout);
		}
	}

	[Fact]
	public void NotesStep_NoAbsoluteGhStarts_TheCSharpRunsNoGhByItsBareName()
	{
		using var folder = new TempFolder();
		var checkout = folder.Folder("checkout");
		var marker = folder.File("marker");
		PrPrograms.Plant(checkout, "gh", Path.Combine(Fakes.Folder("PullDescription"), "gh"), marker);
		// Every absolute folder fails: one whose gh can't start, and the tools, which have none. No relative folder, so neither run
		// looks in the checkout unless it falls back to the bare name.
		var cantStart = PrPrograms.CantStart(folder.Folder("cant-start"), "gh");
		var tools = PrPrograms.Tools(folder.Folder("tools"), "bash", "python3", "dotnet", "jq");
		var env = PrsGhEnv(folder, $"{cantStart}:{tools}");

		Steps.RunEach(Step, env, (which, result) =>
		{
			// gh can't start: an OSError the Python doesn't catch, and a Win32Exception the C# doesn't, so each fails the step.
			Assert.False(File.Exists(marker), $"{which} ran the PR's gh: {(File.Exists(marker) ? File.ReadAllText(marker) : "")}");
			Assert.True(result.ExitCode == 1, $"{which}: exit {result.ExitCode}\n{result.Stdout}{result.Stderr}");
		}, workingDirectory: checkout);
	}
}
