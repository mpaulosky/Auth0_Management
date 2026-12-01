using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// Pins which token each gh call in the blog-PR steps uses.
//
// release.yml's "Open or update the blog PR" and backfill-blog-posts.yml's "Open or update the backfill PR" run as RELEASE_PR_PAT,
// so a PR they open is a person's and its checks start. The PAT is the owner's account, whose REST allowance everything acting as
// the owner shares, so only the calls GitHub must treat as a person's use it. The lookups (gh pr list) and the docs-only label
// (gh api) are made with GITHUB_TOKEN, which has an allowance of its own for the repo.
//
// Ported from .github/scripts/tests/test_pat_calls.py (#3); docs/migration/pytest-map-workflows.tsv maps each case.
public partial class PatCallsTests
{
	public static TheoryData<string, string> BlogPrSteps => new()
	{
		{ "release.yml", "Open or update the blog PR" },
		{ "backfill-blog-posts.yml", "Open or update the backfill PR" },
	};

	const string JobToken = "${{ secrets.GITHUB_TOKEN }}";
	const string Pat = "${{ secrets.RELEASE_PR_PAT || secrets.GITHUB_TOKEN }}";

	[GeneratedRegex(@"GH_TOKEN=""\$JOB_TOKEN"" gh (pr list|api)\b")]
	private static partial Regex ReadWithJobToken();

	// The step's run lines, trimmed, that aren't comments and run a gh command matching pattern.
	static List<string> Commands(WorkflowStep step, string pattern) =>
		[.. step.Run.Split('\n').Select(line => line.Trim()).Where(line => !line.StartsWith('#', StringComparison.Ordinal) && Regex.IsMatch(line, pattern))];

	[Theory]
	[MemberData(nameof(BlogPrSteps))]
	public void BlogPrStep_Env_KeepsThePatAsItsGhTokenAndAddsAJobToken(string workflow, string name)
	{
		var step = WorkflowFiles.Step(workflow, name);

		Assert.Equal(Pat, step.Env.GetValueOrDefault("GH_TOKEN"));
		Assert.Equal(JobToken, step.Env.GetValueOrDefault("JOB_TOKEN"));
	}

	[Theory]
	[MemberData(nameof(BlogPrSteps))]
	public void BlogPrStep_PrLookups_UseTheJobToken(string workflow, string name)
	{
		var lists = Commands(WorkflowFiles.Step(workflow, name), @"\bgh pr list\b");

		// The lookup before opening or editing the PR, and the one before labelling it.
		Assert.Equal(2, lists.Count);
		Assert.All(lists, line => Assert.Matches(ReadWithJobToken(), line));
	}

	[Theory]
	[MemberData(nameof(BlogPrSteps))]
	public void BlogPrStep_DocsOnlyLabel_IsAddedWithTheJobToken(string workflow, string name)
	{
		var labels = Commands(WorkflowFiles.Step(workflow, name), @"\bgh api\b");

		var label = Assert.Single(labels);
		Assert.Matches(ReadWithJobToken(), label);
		Assert.Contains("docs-only", label, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(BlogPrSteps))]
	public void BlogPrStep_CreatingAndMergingThePr_UseThePat(string workflow, string name)
	{
		// A PR a person authored starts its pull_request runs without "Approve and run", and GitHub merges an auto-merge as
		// whoever armed it.
		var writes = Commands(WorkflowFiles.Step(workflow, name), @"\bgh pr (create|edit|merge)\b");

		Assert.Contains(writes, line => line.Contains("gh pr create", StringComparison.Ordinal));
		Assert.Contains(writes, line => line.Contains("gh pr merge", StringComparison.Ordinal));
		Assert.All(writes, line => Assert.DoesNotContain("JOB_TOKEN", line, StringComparison.Ordinal));
	}

	[Theory]
	[MemberData(nameof(BlogPrSteps))]
	public void BlogPrStep_GhCalls_AreAllCoveredByThePins(string workflow, string name)
	{
		var calls = Commands(WorkflowFiles.Step(workflow, name), @"\bgh [a-z]");

		Assert.DoesNotContain(calls, line => !Regex.IsMatch(line, @"\bgh (pr (list|create|edit|merge)|api)\b"));
	}

	[Fact]
	public void ReleaseBlogPrStep_PrEdit_UsesThePat()
	{
		var edits = Commands(WorkflowFiles.Step("release.yml", "Open or update the blog PR"), @"\bgh pr edit\b");

		// PR Title has to re-check the edited title, and a GITHUB_TOKEN edit starts no workflow.
		var edit = Assert.Single(edits);
		Assert.DoesNotContain("JOB_TOKEN", edit, StringComparison.Ordinal);
	}
}
