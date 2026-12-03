using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// A docs-only PR skips ci.yml's build and test matrix (Q58 b), and #239 keeps it so: the required-checks docs guard runs in Hook tests
// rather than turning the matrix on for docs-only PRs.
//
// The contract:
// - Detect Changes' code output is the Classify changed files step's, which detect_changes.cs sets to false for a docs-only PR
//   (DetectChangesTests).
// - Build Solution needs Detect Changes and runs only when its code output is 'true'.
// - Discover Test Projects and the test matrix need Build Solution, with no always(), failure() or cancelled() in an if, so a skipped
//   build skips them.
// - Coverage Analysis runs only when Discover Test Projects' has_tests is 'true', which a skipped job leaves empty.
public partial class CiDocsOnlySkipsMatrixTests
{
	static JsonObject Job(string id) => WorkflowFiles.Json("ci.yml")["jobs"]![id]!.AsObject();

	static string[] Needs(JsonObject job) => job["needs"] switch
	{
		JsonArray list => [.. list.Select(WorkflowFiles.Text)],
		JsonNode one => [WorkflowFiles.Text(one)],
		null => [],
	};

	[GeneratedRegex(@"\s+")]
	private static partial Regex Whitespace();

	static string If(JsonObject job) => Whitespace().Replace(WorkflowFiles.Text(job["if"]), " ").Trim();

	[Fact]
	public void DetectChanges_CodeOutput_IsTheClassifyStepsOutput()
	{
		var changes = Job("changes");

		Assert.Equal("${{ steps.diff.outputs.code }}", WorkflowFiles.Text(changes["outputs"]!["code"]));
		Assert.Contains(changes["steps"]!.AsArray(), step => WorkflowFiles.Text(step!["id"]) == "diff"
			&& WorkflowFiles.Text(step["run"]).Contains("detect_changes.cs", StringComparison.Ordinal));
	}

	[Fact]
	public void Build_RunsOnlyOnACodeChange()
	{
		var build = Job("build");

		Assert.Contains("changes", Needs(build));
		Assert.Equal("needs.changes.outputs.code == 'true'", If(build));
	}

	[Theory]
	[InlineData("discover-tests")]
	[InlineData("test")]
	public void MatrixJob_NeedsTheBuild_AndRunsOnlyWhenItRan(string id)
	{
		var job = Job(id);

		Assert.Contains("build", Needs(job));
		Assert.DoesNotMatch(@"\b(always|failure|cancelled)\(\)", If(job));
	}

	[Fact]
	public void Coverage_RunsOnlyWhenTestsWereDiscovered()
	{
		var coverage = Job("coverage");

		Assert.Contains("discover-tests", Needs(coverage));
		Assert.Contains("needs.discover-tests.outputs.has_tests == 'true'", If(coverage), StringComparison.Ordinal);
	}
}
