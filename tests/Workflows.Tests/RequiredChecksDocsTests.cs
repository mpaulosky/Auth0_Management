using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// The docs name the checks main's ruleset (main-rules) requires, and agree with it (#229, Copilot on #233).
//
// The list below is main-rules' required status checks, copied from the live ruleset
// (gh api repos/{owner}/{repo}/rulesets/{id}). The tests don't call the API: when the ruleset changes, change this list, docs/PROCESS.md's
// "Required checks" bullet and ci.yml's job comments together.
public partial class RequiredChecksDocsTests
{
	static readonly string[] RequiredChecks =
	[
		"Branch name", "Build Solution", "Cleanup script tests", "Hook tests", "PR title", "PR watcher script tests", "Test Suite",
		"actionlint", "markdownlint", "shellcheck", "yamllint", "zizmor", "Auto-merge tests", "PR size", "PR description",
	];

	[GeneratedRegex(@"^- \*\*Required checks:\*\* (?<names>[^.]*)\.", RegexOptions.Multiline)]
	private static partial Regex RequiredChecksBullet();

	// docs/PROCESS.md's bullet, "A, B, ... and Z.", folded onto one line.
	static List<string> ProcessListedChecks()
	{
		var text = File.ReadAllText(Repo.Path("docs", "PROCESS.md")).Replace("\r\n", "\n", StringComparison.Ordinal);
		var match = RequiredChecksBullet().Match(Regex.Replace(text, @"\n  (?=\S)", " "));
		Assert.True(match.Success, "docs/PROCESS.md has no \"- **Required checks:** ...\" bullet");
		return [.. Regex.Split(match.Groups["names"].Value, @", (?:and )?| and ").Select(name => name.Trim())];
	}

	[Fact]
	public void ProcessDoc_RequiredChecks_AreTheRulesetsChecks()
	{
		var listed = ProcessListedChecks();

		Assert.Equal(listed.Count, listed.Distinct(StringComparer.Ordinal).Count());
		Assert.Equal(RequiredChecks.Order(StringComparer.Ordinal), listed.Order(StringComparer.Ordinal));
	}

	// The comment block right above a ci.yml job that main-rules requires doesn't call it "not a required status check".
	[Fact]
	public void CiJobComments_OfARequiredJob_DontSayItIsntRequired() =>
			Assert.Empty(RequiredJobsCalledNotRequired(File.ReadAllLines(Repo.Path(".github", "workflows", "ci.yml"))));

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

		Assert.Equal(["Test Suite"], RequiredJobsCalledNotRequired(lines));
	}

	// The names of the required jobs in a workflow whose comment block, the run of "  #" lines right above the job's key, calls it "not a
	// required (status) check". The key is the nearest two-space "  key:" line above the job's "    name:".
	static List<string> RequiredJobsCalledNotRequired(string[] lines)
	{
		var wrong = new List<string>();
		for (var i = 0; i < lines.Length; i++)
		{
			var name = Regex.Match(lines[i], @"^    name: ""?(?<name>[^""]+)""?$");
			if (!name.Success || !RequiredChecks.Contains(name.Groups["name"].Value, StringComparer.Ordinal))
				continue;
			var key = i - 1;
			while (key >= 0 && !Regex.IsMatch(lines[key], @"^  [A-Za-z0-9_-]+:\s*$"))
				key--;
			var comment = string.Join(" ", lines[..Math.Max(key, 0)].Reverse().TakeWhile(line => line.StartsWith("  #", StringComparison.Ordinal)));
			if (Regex.IsMatch(comment, @"not a required (status )?check", RegexOptions.IgnoreCase))
				wrong.Add(name.Groups["name"].Value);
		}

		return wrong;
	}
}
