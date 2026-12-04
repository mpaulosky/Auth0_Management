using YamlDotNet.RepresentationModel;

namespace Workflows.Tests;

// #322: Detect Changes and Discover Test Projects judge a PR by what they write to GITHUB_OUTPUT, so a PR that rewrote either could skip
// Build Solution and Test Suite (code=false), or drop a test project from the matrix Test Suite runs, and a skipped or missing run passes.
// Each runs main's copy, as the checkers above do; these pin its verdicts, with the PR's copy rewritten to give the wrong one.
public sealed partial class BaseCheckerTests
{
	// A PR's classifier rewritten to say docs-only, whatever changed.
	const string SaysDocsOnly = """
		#:property PublishAot=false
		var at = System.Array.IndexOf(args, "--output");
		System.IO.File.AppendAllText(args[at + 1], "code=false\nskip_reason=docs-only\n");
		return 0;

		""";

	// A PR's discovery rewritten to find no test project.
	const string FindsNothing = """
		#:property PublishAot=false
		var at = System.Array.IndexOf(args, "--output");
		System.IO.File.AppendAllText(args[at + 1], "matrix<<EOF\n{\"include\": []}\nEOF\nhas_tests=false\n");
		return 0;

		""";

	public static TheoryData<string> ClassifierNames => [.. Checks.Where(check => check.Value.Classifier).Select(check => check.Key)];

	// The verdict reaches the jobs that need it through the job's outputs, so each output reads the classifier's step and no step
	// after it can write to GITHUB_OUTPUT over the base copy's verdict.
	[Theory]
	[MemberData(nameof(ClassifierNames))]
	public void AClassifiersJob_TakesEveryOutputFromItsStep_AndRunsNothingAfterIt(string name)
	{
		// Arrange
		var check = Checks[name];
		var job = Job(check);

		// Act
		var steps = StepsOf(job);
		var id = Text(steps[^1], "id");
		var outputs = Map(job, "outputs")!.Children.Select(output => ((YamlScalarNode)output.Value).Value).ToList();

		// Assert
		Assert.Equal(check.Step, Text(steps[^1], "name"));
		Assert.False(string.IsNullOrEmpty(id));
		Assert.NotEmpty(outputs);
		Assert.All(outputs, output => Assert.Matches($@"^\$\{{\{{ steps\.{id}\.outputs\.[a-z_]+ \}}\}}$", output));
	}

	static Dictionary<string, string?> WithEntry(Check check, Dictionary<string, string?>? files, string program) =>
		new(files ?? []) { [check.Files[0]] = program };

	[Fact]
	public void DetectChanges_APrThatChangesCode_GetsCodeTrue_ThoughItsClassifierSaysDocsOnly()
	{
		// Arrange
		var check = Checks["Detect Changes"];
		using var pr = new PullRequest(check, WithEntry(check, check.Bad.Files, SaysDocsOnly));

		// Act
		var (code, output, outputs) = pr.RunForOutputs(check.Bad.Event);

		// Assert
		Assert.True(code == 0, output);
		Assert.Contains("code=true\n", outputs, StringComparison.Ordinal);
		Assert.DoesNotContain("code=false", outputs, StringComparison.Ordinal);
	}

	[Fact]
	public void DetectChanges_ADocsOnlyPr_GetsCodeFalse_FromTheBasesClassifier()
	{
		// Arrange
		var check = Checks["Detect Changes"];
		using var pr = new PullRequest(check, check.Good.Files);

		// Act
		var (code, output, outputs) = pr.RunForOutputs(check.Good.Event);

		// Assert
		Assert.True(code == 0, output);
		Assert.Contains("code=false\n", outputs, StringComparison.Ordinal);
	}

	// A PR into another branch is classified by main's copy, not that branch's, as ci.yml's checkers are.
	[Fact]
	public void DetectChanges_APrIntoAnotherBranch_IsClassifiedByMainsCopy()
	{
		// Arrange
		var check = Checks["Detect Changes"];
		using var pr = new PullRequest(check, check.Bad.Files);
		var release = pr.Branch("release", WithEntry(check, [], SaysDocsOnly));

		// Act
		var (code, output, outputs) = pr.RunForOutputs(check.Bad.Event, baseSha: release, baseRef: "release");

		// Assert
		Assert.True(code == 0, output);
		Assert.Contains("code=true\n", outputs, StringComparison.Ordinal);
		Assert.DoesNotContain("code=false", outputs, StringComparison.Ordinal);
	}

	// A push or a dispatch runs everything, without asking the classifier.
	[Theory]
	[InlineData("push")]
	[InlineData("workflow_dispatch")]
	public void DetectChanges_OnAnyOtherEvent_SaysCodeTrue(string eventName)
	{
		// Arrange
		var check = Checks["Detect Changes"];
		using var pr = new PullRequest(check, check.Good.Files);

		// Act
		var (code, output, outputs) = pr.RunForOutputs(check.Good.Event, eventName);

		// Assert
		Assert.True(code == 0, output);
		Assert.Equal("code=true\n", outputs);
	}

	[Fact]
	public void DiscoverTestProjects_APrThatAddsATestProject_HasItInTheMatrix_ThoughItsDiscoveryFindsNothing()
	{
		// Arrange
		var check = Checks["Discover Test Projects"];
		using var pr = new PullRequest(check, WithEntry(check, check.Bad.Files, FindsNothing));

		// Act
		var (code, output, outputs) = pr.RunForOutputs(check.Bad.Event);

		// Assert
		Assert.True(code == 0, output);
		Assert.Contains($"\"project_path\": \"{AddedTestProject}\"", outputs, StringComparison.Ordinal);
		Assert.Contains("has_tests=true\n", outputs, StringComparison.Ordinal);
	}

	[Fact]
	public void DiscoverTestProjects_APrIntoAnotherBranch_IsDiscoveredByMainsCopy()
	{
		// Arrange
		var check = Checks["Discover Test Projects"];
		using var pr = new PullRequest(check, check.Bad.Files);
		var release = pr.Branch("release", WithEntry(check, [], FindsNothing));

		// Act
		var (code, output, outputs) = pr.RunForOutputs(check.Bad.Event, baseSha: release, baseRef: "release");

		// Assert
		Assert.True(code == 0, output);
		Assert.Contains($"\"project_path\": \"{AddedTestProject}\"", outputs, StringComparison.Ordinal);
	}
}
