using Workflows.Tests.Rules;
using Workflows.Tests.Support;

namespace Workflows.Tests;

// The docs name the checks main's ruleset (main-rules) requires, and agree with it (#229, Copilot on #233).
//
// The list and the parsing are Rules/RequiredChecksRule.cs's, its only copy: Hook tests runs the same rule on every PR through
// .github/scripts/check_required_checks_docs.cs, since a docs-only PR skips this matrix (#239, RequiredChecksDocsJobTests). When the
// ruleset changes, change that list, docs/PROCESS.md's "Required checks" bullet and ci.yml's job comments together.
public class RequiredChecksDocsTests
{
	[Fact]
	public void ProcessDoc_RequiredChecks_AreTheRulesetsChecks()
	{
		var listed = RequiredChecksRule.ListedChecks(File.ReadAllText(Repo.Path("docs", "PROCESS.md")));

		Assert.True(listed is not null, "docs/PROCESS.md has no \"- **Required checks:** ...\" bullet");
		Assert.Equal(listed.Count, listed.Distinct(StringComparer.Ordinal).Count());
		Assert.Equal(RequiredChecksRule.RequiredChecks.Order(StringComparer.Ordinal), listed.Order(StringComparer.Ordinal));
	}

	// The comment block right above a ci.yml job that main-rules requires doesn't call it "not a required status check".
	[Fact]
	public void CiJobComments_OfARequiredJob_DontSayItIsntRequired() =>
			Assert.Empty(RequiredChecksRule.RequiredJobsCalledNotRequired(File.ReadAllLines(Repo.Path(".github", "workflows", "ci.yml"))));

	// The scan finds a job's header comment when other lines sit between the job's key and its name: Test Suite's job (report) has an
	// if: and a comment of its own there (Copilot on #233).
	[Fact]
	public void RequiredJobsCalledNotRequired_AJobWithLinesBeforeItsName_ReadsTheCommentAboveItsKey()
	{
		string[] lines =
		[
			"jobs:",
			"  # Not a required status check.",
			"  report:",
			"    if: ${{ always() }}",
			"    # A required status check on main's ruleset: keep this name stable.",
			"    name: Test Suite",
			"    runs-on: ubuntu-latest",
		];

		Assert.Equal(["Test Suite"], RequiredChecksRule.RequiredJobsCalledNotRequired(lines));
	}

	// ListedChecks reads the list a reader sees, never one in an HTML comment (Mal's N7 and River's C4 on #249).
	[Fact]
	public void ListedChecks_ReadsOnlyTheVisibleBullet()
	{
		Assert.Null(RequiredChecksRule.ListedChecks("# Process\n\n<!--\n- **Required checks:** A and B.\n-->\n"));
		Assert.Equal(["C", "D"], RequiredChecksRule.ListedChecks("<!--\n- **Required checks:** A and B.\n-->\n- **Required checks:** C and D.\n"));
	}

	// ListedChecks reads the list as a reader sees it, tags dropped and entities decoded, as FindViolations does (Mal's K4 on #249).
	[Fact]
	public void ListedChecks_ReadsTheListAsShown() =>
			Assert.Equal(["Hook tests", "PR size"], RequiredChecksRule.ListedChecks("- **Required checks:** Hook<b></b>&#32;tests and PR&nbsp;size.\n"));

	// FindViolations, the guard's whole check, finds nothing in this repository's own files.
	[Fact]
	public void FindViolations_ThisRepository_FindsNothing() =>
			Assert.Empty(RequiredChecksRule.FindViolations(
				File.ReadAllText(Repo.Path("docs", "PROCESS.md")), File.ReadAllText(Repo.Path(".github", "workflows", "ci.yml"))));
}
