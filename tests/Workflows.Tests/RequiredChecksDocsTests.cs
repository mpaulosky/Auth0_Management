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
	public void CiJobComments_OfARequiredJob_DontSayItIsntRequired()
	{
		var lines = File.ReadAllLines(Repo.Path(".github", "workflows", "ci.yml"));
		var wrong = new List<string>();
		for (var i = 0; i < lines.Length; i++)
		{
			var name = Regex.Match(lines[i], @"^    name: ""?(?<name>[^""]+)""?$");
			if (!name.Success || !RequiredChecks.Contains(name.Groups["name"].Value, StringComparer.Ordinal))
				continue;
			// lines[i - 1] is the job's key; its comment is the run of "  #" lines above that.
			var comment = string.Join(" ", lines[..(i - 1)].Reverse().TakeWhile(line => line.StartsWith("  #", StringComparison.Ordinal)));
			if (Regex.IsMatch(comment, @"not a required (status )?check", RegexOptions.IgnoreCase))
				wrong.Add(name.Groups["name"].Value);
		}

		Assert.Empty(wrong);
	}
}
