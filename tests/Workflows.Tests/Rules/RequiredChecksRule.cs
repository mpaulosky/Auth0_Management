using System.Globalization;
using System.Net;
using System.Text;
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

	// The bullet's label, as GitHub renders "Required checks:": any case, the colon in or out of the bold, ** or __ or neither, any
	// whitespace between the words (NBSP and a line break included). Read on text Normalize has run on (#249, Mal's P4, River's F2b).
	const string Label = @"[*_]*required\s+checks[*_]*\s*:";

	[GeneratedRegex(@"^- " + Label + @"[*_]*[ \t]*(?<names>[^.]*)\.", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex RequiredChecksBullet();

	// The label wherever it stands, a sentence's "required checks pass" not included: it has no colon.
	[GeneratedRegex(Label, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex BulletLabel();

	// An HTML comment, or one left open to the end of the doc, as GitHub hides it.
	[GeneratedRegex(@"<!--[\s\S]*?(?:-->|\z)")]
	private static partial Regex HtmlComment();

	// A code fence's opening line: up to 3 spaces, then 3 or more backticks or tildes.
	[GeneratedRegex(@"^ {0,3}(?<fence>`{3,}|~{3,})")]
	private static partial Regex FenceOpen();

	// An HTML tag with no attributes, such as <b>, </b> or <wbr/>: GitHub shows none of it, so it can sit inside a label.
	[GeneratedRegex(@"</?[A-Za-z][A-Za-z0-9-]*\s*/?>")]
	private static partial Regex EmptyTag();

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

	// Text with Unicode format characters (ZWSP, ZWJ, a soft hyphen, ...) removed, then NFKC applied, so NBSP reads as a space and a
	// fullwidth colon as a colon: the text a reader sees, as far as a label goes (#249, River's F2b).
	internal static string Normalize(string text)
	{
		var kept = new StringBuilder(text.Length);
		foreach (var rune in text.EnumerateRunes())
		{
			if (Rune.GetUnicodeCategory(rune) != UnicodeCategory.Format)
				kept.Append(rune);
		}

		return kept.ToString().Normalize(NormalizationForm.FormKC);
	}

	// Which characters of text a reader can't see: HTML comments and fenced code blocks, one left open running to the end. It errs toward
	// hiding: a hidden label still counts as a bullet, and only a visible one is read, so hiding too much fails the guard and never passes
	// it (#249, Mal's F3). An indented code block needs no rule: the bullet is read only from a line's start.
	static bool[] Hidden(string text)
	{
		var hidden = new bool[text.Length];
		foreach (Match comment in HtmlComment().Matches(text))
			Array.Fill(hidden, true, comment.Index, comment.Length);

		string? fence = null;
		for (var start = 0; start < text.Length;)
		{
			var end = text.AsSpan(start).IndexOf('\n');
			end = end < 0 ? text.Length : start + end + 1;
			var line = text[start..end].TrimEnd('\n');
			var open = FenceOpen().Match(line);
			var inCode = fence is not null || open.Success;
			if (fence is null && open.Success)
				fence = open.Groups["fence"].Value;
			else if (fence is not null && open.Success && open.Groups["fence"].Value.Length >= fence.Length && line.Trim().Trim(fence[0]).Length == 0)
				fence = null;
			if (inCode)
				Array.Fill(hidden, true, start, end - start);
			start = end;
		}

		return hidden;
	}

	// text's characters that hidden marks as shown (or, with shown false, as hidden), the others made spaces, line breaks kept; then each
	// empty tag dropped and each entity decoded, and Normalize run again on what the entities gave.
	static string Part(string text, bool[] hidden, bool shown)
	{
		var part = new StringBuilder(text.Length);
		for (var i = 0; i < text.Length; i++)
			part.Append(hidden[i] != shown || text[i] == '\n' ? text[i] : ' ');
		return Read(part.ToString());
	}

	static string Read(string text) => Normalize(WebUtility.HtmlDecode(EmptyTag().Replace(text, "")));

	// docs/PROCESS.md's text a reader sees and the text a reader doesn't, each normalised.
	static (string Shown, string Unseen) Parts(string processText)
	{
		var text = Normalize(Lf(processText));
		var hidden = Hidden(text);
		return (Part(text, hidden, shown: true), Part(text, hidden, shown: false));
	}

	// docs/PROCESS.md's visible bullet, "A, B, ... and Z.", folded onto one line and split into names; null when the doc has no such bullet
	// outside its HTML comments and code blocks.
	internal static List<string>? ListedChecks(string processText) => Listed(Parts(processText).Shown);

	static List<string>? Listed(string shown)
	{
		var match = RequiredChecksBullet().Match(ContinuationLine().Replace(shown, " "));
		return match.Success ? [.. Separator().Split(match.Groups["names"].Value).Select(name => name.Trim())] : null;
	}

	// The first letter or mark outside ASCII, as "U+0435 on line 3", or null. docs/PROCESS.md has none, and a lookalike (a Cyrillic е in
	// "Required") would spell a label no regex reads as one (#249, River's F2b).
	static string? FirstNonAscii(string text)
	{
		var line = 1;
		foreach (var rune in text.EnumerateRunes())
		{
			if (rune.Value == '\n')
				line++;
			else if (!rune.IsAscii && (Rune.IsLetter(rune) || IsMark(Rune.GetUnicodeCategory(rune))))
				return $"U+{rune.Value:X4} on line {line}";
		}

		return null;
	}

	static bool IsMark(UnicodeCategory category) =>
		category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;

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
		var (shown, unseen) = Parts(processText);
		var listed = Listed(shown);
		if (listed is null)
			violations.Add($"{ProcessDoc} has no \"- **Required checks:** ...\" bullet outside HTML comments and code blocks");
		else
		{
			violations.AddRange(RequiredChecks.Where(name => !listed.Contains(name, StringComparer.Ordinal))
				.Select(name => $"{ProcessDoc}'s Required checks bullet leaves out {name}, which main-rules requires"));
			violations.AddRange(listed.Distinct(StringComparer.Ordinal).Where(name => !RequiredChecks.Contains(name, StringComparer.Ordinal))
				.Select(name => $"{ProcessDoc}'s Required checks bullet names {name}, which main-rules doesn't require"));
			violations.AddRange(listed.GroupBy(name => name, StringComparer.Ordinal).Where(group => group.Count() > 1)
				.Select(group => $"{ProcessDoc}'s Required checks bullet names {group.Key} twice"));
		}

		var bullets = BulletLabel().Count(shown) + BulletLabel().Count(unseen);
		if (bullets > 1)
			violations.Add($"{ProcessDoc} has {bullets} \"- **Required checks:** ...\" bullets, counting any in an HTML comment or a code block; keep one");

		if (FirstNonAscii(Read(Normalize(Lf(processText)))) is string first)
			violations.Add($"{ProcessDoc} has a non-ASCII letter or mark, {first}, so a lookalike could spell a label; write the doc in ASCII");

		violations.AddRange(RequiredJobsCalledNotRequired(Lf(ciText).Split('\n'))
			.Select(name => $"{CiWorkflow}'s comment above the {name} job calls it not a required check, but main-rules requires it"));
		return violations;
	}
}
