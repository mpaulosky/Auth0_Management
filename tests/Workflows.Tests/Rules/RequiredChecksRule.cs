using System.Text.RegularExpressions;

namespace Workflows.Tests.Rules;

// The checks main's ruleset (main-rules) requires, and whether docs/PROCESS.md and ci.yml's job comments agree with them (#229, #239).
// The only copy of the list: Workflows.Tests' RequiredChecksDocsTests runs it in the test matrix, and
// .github/scripts/check_required_checks_docs.cs takes this file with #:include and runs it in Hook tests on every PR, docs-only included.
// So the file holds no #: directive and uses nothing outside the base library.
//
// The list is main-rules' required status checks, copied from the live ruleset (gh api repos/{owner}/{repo}/rulesets/{id}). Nothing
// here calls the API: when the ruleset changes, change this list, docs/PROCESS.md's "Required checks" bullet and ci.yml's job comments
// together.
internal static partial class RequiredChecksRule
{
	internal static readonly string[] RequiredChecks =
	[
		"Branch name", "Build Solution", "Cleanup script tests", "Hook tests", "PR title", "PR watcher script tests", "Test Suite",
		"actionlint", "markdownlint", "shellcheck", "yamllint", "zizmor", "Auto-merge tests", "PR size", "PR description",
	];

	internal const string ProcessDoc = "docs/PROCESS.md";

	internal const string CiWorkflow = ".github/workflows/ci.yml";

	[GeneratedRegex(@"^- \*\*Required checks:\*\* (?<names>[^.]*)\.", RegexOptions.Multiline)]
	private static partial Regex RequiredChecksBullet();

	// The bullet's label wherever it stands: at a line's start, after "<!--" or in a code block. Each counts as a bullet, so a list kept
	// in a comment or a code block can't stand in for a different visible one (#249, River's and Mal's F2).
	[GeneratedRegex(@"\*\*Required checks:\*\*")]
	private static partial Regex BulletLabel();

	[GeneratedRegex(@"\n  (?=\S)")]
	private static partial Regex ContinuationLine();

	[GeneratedRegex(@", (?:and )?| and ")]
	private static partial Regex Separator();

	[GeneratedRegex(@"^    name: ""?(?<name>[^""]+)""?$")]
	private static partial Regex JobName();

	[GeneratedRegex(@"^  [A-Za-z0-9_-]+:\s*$")]
	private static partial Regex JobKey();

	[GeneratedRegex(@"not a required (status )?check", RegexOptions.IgnoreCase)]
	private static partial Regex NotRequired();

	// Text with CRLF line endings folded to LF, so a checkout with Windows line endings reads the same.
	internal static string Lf(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);

	// docs/PROCESS.md's bullet, "A, B, ... and Z.", folded onto one line and split into names; null when the doc has no such bullet.
	internal static List<string>? ListedChecks(string processText)
	{
		var match = RequiredChecksBullet().Match(ContinuationLine().Replace(Lf(processText), " "));
		return match.Success ? [.. Separator().Split(match.Groups["names"].Value).Select(name => name.Trim())] : null;
	}

	// The names of the required jobs in a workflow whose comment block, the run of "  #" lines right above the job's key, calls it "not a
	// required (status) check". The key is the nearest two-space "  key:" line above the job's "    name:".
	internal static List<string> RequiredJobsCalledNotRequired(string[] lines)
	{
		var wrong = new List<string>();
		for (var i = 0; i < lines.Length; i++)
		{
			var name = JobName().Match(lines[i]);
			if (!name.Success || !RequiredChecks.Contains(name.Groups["name"].Value, StringComparer.Ordinal))
				continue;
			var key = i - 1;
			while (key >= 0 && !JobKey().IsMatch(lines[key]))
				key--;
			var comment = string.Join(" ", lines[..Math.Max(key, 0)].Reverse().TakeWhile(line => line.StartsWith("  #", StringComparison.Ordinal)));
			if (NotRequired().IsMatch(comment))
				wrong.Add(name.Groups["name"].Value);
		}

		return wrong;
	}

	// Every way docs/PROCESS.md's text and ci.yml's text disagree with the list, one message each; empty when they agree.
	internal static List<string> FindViolations(string processText, string ciText)
	{
		var violations = new List<string>();
		var listed = ListedChecks(processText);
		if (listed is null)
			violations.Add($"{ProcessDoc} has no \"- **Required checks:** ...\" bullet");
		else
		{
			violations.AddRange(RequiredChecks.Where(name => !listed.Contains(name, StringComparer.Ordinal))
				.Select(name => $"{ProcessDoc}'s Required checks bullet leaves out {name}, which main-rules requires"));
			violations.AddRange(listed.Distinct(StringComparer.Ordinal).Where(name => !RequiredChecks.Contains(name, StringComparer.Ordinal))
				.Select(name => $"{ProcessDoc}'s Required checks bullet names {name}, which main-rules doesn't require"));
			violations.AddRange(listed.GroupBy(name => name, StringComparer.Ordinal).Where(group => group.Count() > 1)
				.Select(group => $"{ProcessDoc}'s Required checks bullet names {group.Key} twice"));
		}

		var bullets = BulletLabel().Count(processText);
		if (bullets > 1)
			violations.Add($"{ProcessDoc} has {bullets} \"- **Required checks:** ...\" bullets, counting any in an HTML comment or a code block; keep one");

		violations.AddRange(RequiredJobsCalledNotRequired(Lf(ciText).Split('\n'))
			.Select(name => $"{CiWorkflow}'s comment above the {name} job calls it not a required check, but main-rules requires it"));
		return violations;
	}
}
