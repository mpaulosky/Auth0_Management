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

	// The bullet the list is read from: "- " at a line's start, then the label in any case, the colon in or out of the bold, ** or __ or
	// neither, any whitespace between the words. Read on the visible text, tags dropped and entities decoded (Read). Only the list is
	// read from it: what counts as a mention of the words is Fold's and MentionCount's, which read far more spellings than this one.
	const string Label = @"[*_]*required\s+checks[*_]*\s*:";

	[GeneratedRegex(@"^- " + Label + @"[*_]*[ \t]*(?<names>[^.]*)\.", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex RequiredChecksBullet();

	// An HTML comment, or one left open to the end of the doc, as GitHub hides it.
	[GeneratedRegex(@"<!--[\s\S]*?(?:-->|\z)")]
	private static partial Regex HtmlComment();

	// A code fence's opening line: up to 3 spaces, then 3 or more backticks or tildes.
	[GeneratedRegex(@"^ {0,3}(?<fence>`{3,}|~{3,})")]
	private static partial Regex FenceOpen();

	// Markup GitHub shows none of: an HTML tag with its attributes, quoted ones holding a ">" included (<b>, </b>, <wbr/>,
	// <span title="a>b">), an autolink's brackets and URL, a processing instruction, a declaration and CDATA.
	//
	// Tag and Image run NonBacktracking: each has a branch that scans to the end of the doc when its closer is missing, so with
	// backtracking a run of unclosed openers ("<?a ", "<!a ", "<![CDATA[ " or "![" repeated) took quadratic time, 1 MB of "<?a "
	// 29.9 s against Hook tests' 5-minute timeout (River's round-4 finding on #249). NonBacktracking finds every match in linear time,
	// with the same matches here: neither uses a lookaround or a backreference. HtmlComment and LinkTarget are linear as they are.
	// Both are internal so a unit test can pin the option, which a timing test alone shows only by chance (River's R2 on #249).
	[GeneratedRegex(@"</?[A-Za-z][A-Za-z0-9-]*(?:[^<>""']|""[^""]*""|'[^']*')*>|<\?[\s\S]*?\?>|<![A-Za-z][^>]*>|<!\[CDATA\[[\s\S]*?\]\]>", RegexOptions.NonBacktracking)]
	internal static partial Regex Tag();

	// An image, which shows as a picture and none of its text: ![alt](target) or ![alt][ref].
	[GeneratedRegex(@"!\[[^\]]*\](?:\((?:[^()]|\([^()]*\))*\)|\[[^\]]*\])", RegexOptions.NonBacktracking)]
	internal static partial Regex Image();

	// A link's target, which GitHub doesn't show: "(url)" or "[ref]" after a link's text, one level of nested parentheses included.
	[GeneratedRegex(@"\](?:\((?:[^()]|\([^()]*\))*\)|\[[^\]]*\])")]
	private static partial Regex LinkTarget();

	// Markdown the guard refuses rather than decodes in the text a reader sees (Q97 1 on #249, Mal's F10-F12): each turns source letters
	// into something else on screen, so a mention could hide in it, or text Fold keeps could vanish. TeX math is any "$" ("$...$",
	// "$$...$$" and "$`...`$" all start with one); a footnote is "[^", a reference or a definition; an image is "![" or an <img> tag.
	[GeneratedRegex(@"\$")]
	private static partial Regex MathSign();

	[GeneratedRegex(@"\[\^")]
	private static partial Regex Footnote();

	[GeneratedRegex(@"!\[|<img\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex ImageMarkup();

	// A math block's opening fence: up to 3 spaces, 3 or more backticks or tildes, then "math" as the info string's first word. GitHub
	// renders it as math, though Hidden takes it for a code block (Mal's F10).
	[GeneratedRegex(@"^ {0,3}(?:`{3,}|~{3,})[ \t]*math(?![A-Za-z0-9_-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex MathFence();

	// In one pass, so a decoded "&amp;colon;" stays "&colon;": a backslash escape (a backslash before ASCII punctuation, which GitHub
	// shows as the punctuation) or an entity, decimal, hex or named, ";" required as CommonMark requires it.
	[GeneratedRegex(@"\\(?<escaped>[!-/:-@\[-`{-~])|&(?:#(?<decimal>[0-9]{1,7})|#[xX](?<hex>[0-9A-Fa-f]{1,6})|(?<name>[A-Za-z][A-Za-z0-9]{0,31}));")]
	private static partial Regex EscapeOrEntity();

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

	// docs/PROCESS.md's text a reader sees and the text a reader doesn't, LF-folded. Each keeps its own characters and drops the others
	// with nothing left in their place, so "Req<!-- -->uired" shows as "Required" (River's F3 on #249). The shown text keeps every line
	// break, so a bullet right after a closing fence still starts a line (Mal's N5); the hidden text needs none, since Fold joins lines.
	// Fold drops a comment's delimiters in the hidden text, as ASCII punctuation, so the words inside a comment count. Hidden runs on
	// the doc's own characters, with no Normalize first: GitHub opens no comment at "<!-" + ZWSP + "-" (Mal's N2).
	static (string Shown, string Unseen) Parts(string processText)
	{
		var text = Lf(processText);
		var hidden = Hidden(text);
		StringBuilder shown = new(text.Length), unseen = new(text.Length);
		for (var i = 0; i < text.Length; i++)
		{
			if (text[i] == '\n' || !hidden[i])
				shown.Append(text[i]);
			if (hidden[i])
				unseen.Append(text[i]);
		}

		return (shown.ToString(), unseen.ToString());
	}

	// The line breaks inside a match, which a dropped match leaves behind so the lines around it stay where they were.
	static string Lines(Match match) => new('\n', match.ValueSpan.Count('\n'));

	// HTML5 named entities that give ASCII, a space or a format character, past the HTML 4 set WebUtility.HtmlDecode knows. Any other
	// name is an entity the guard doesn't decode, and FindViolations fails on it: it could give a letter (&Ropf; is U+211D, which NFKC
	// makes "R").
	static readonly Dictionary<string, string> Html5Entities = new(StringComparer.Ordinal)
	{
		["Tab"] = "\t",
		["NewLine"] = "\n",
		["excl"] = "!",
		["QUOT"] = "\"",
		["num"] = "#",
		["dollar"] = "$",
		["percnt"] = "%",
		["AMP"] = "&",
		["apos"] = "'",
		["lpar"] = "(",
		["rpar"] = ")",
		["ast"] = "*",
		["midast"] = "*",
		["plus"] = "+",
		["comma"] = ",",
		["period"] = ".",
		["sol"] = "/",
		["colon"] = ":",
		["semi"] = ";",
		["LT"] = "<",
		["equals"] = "=",
		["GT"] = ">",
		["quest"] = "?",
		["commat"] = "@",
		["lsqb"] = "[",
		["lbrack"] = "[",
		["bsol"] = "\\",
		["rsqb"] = "]",
		["rbrack"] = "]",
		["Hat"] = "^",
		["lowbar"] = "_",
		["UnderBar"] = "_",
		["grave"] = "`",
		["DiacriticalGrave"] = "`",
		["lcub"] = "{",
		["lbrace"] = "{",
		["verbar"] = "|",
		["vert"] = "|",
		["VerticalLine"] = "|",
		["rcub"] = "}",
		["rbrace"] = "}",
		["fjlig"] = "fj",
		["NonBreakingSpace"] = "\u00A0",
		["ZeroWidthSpace"] = "\u200B",
		["NegativeVeryThinSpace"] = "\u200B",
		["NegativeThinSpace"] = "\u200B",
		["NegativeMediumSpace"] = "\u200B",
		["NegativeThickSpace"] = "\u200B",
		["NoBreak"] = "\u2060",
		["ThinSpace"] = "\u2009",
		["hairsp"] = "\u200A",
		["VeryThinSpace"] = "\u200A",
		["MediumSpace"] = "\u205F",
		["emsp13"] = "\u2004",
		["emsp14"] = "\u2005",
		["numsp"] = "\u2007",
		["puncsp"] = "\u2008",
		["ApplyFunction"] = "\u2061",
		["af"] = "\u2061",
		["InvisibleTimes"] = "\u2062",
		["it"] = "\u2062",
		["InvisibleComma"] = "\u2063",
		["ic"] = "\u2063",
		["Colon"] = "\u2237",
		["ratio"] = "\u2236",
	};

	// text with each backslash escape and entity as GitHub shows it, in one pass. A named entity neither WebUtility.HtmlDecode nor
	// Html5Entities knows stays as written and goes to unknown, with its index.
	static string Decode(string text, List<(int Index, string Entity)>? unknown = null) =>
		EscapeOrEntity().Replace(text, match =>
		{
			if (match.Groups["escaped"].Success)
				return match.Groups["escaped"].Value;
			if (match.Groups["decimal"].Success)
				return CodePoint(int.Parse(match.Groups["decimal"].Value, CultureInfo.InvariantCulture));
			if (match.Groups["hex"].Success)
				return CodePoint(int.Parse(match.Groups["hex"].Value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
			var html4 = WebUtility.HtmlDecode(match.Value);
			if (html4 != match.Value)
				return html4;
			if (Html5Entities.TryGetValue(match.Groups["name"].Value, out var html5))
				return html5;
			unknown?.Add((match.Index, match.Value));
			return match.Value;
		});

	// A numeric entity's character; U+FFFD for 0, a surrogate or one past U+10FFFF, as CommonMark has it.
	static string CodePoint(int value) => Rune.IsValid(value) && value != 0 ? char.ConvertFromUtf32(value) : "\uFFFD";

	// The visible text the list is read from: tags dropped, escapes and entities decoded, then Normalize.
	static string Read(string shown) => Normalize(Decode(Tag().Replace(shown, Lines)));

	// docs/PROCESS.md's visible bullet, "A, B, ... and Z.", folded onto one line and split into names; null when the doc has no such bullet
	// outside its HTML comments and code blocks.
	internal static List<string>? ListedChecks(string processText) => Listed(Read(Parts(processText).Shown));

	static List<string>? Listed(string shown)
	{
		var match = RequiredChecksBullet().Match(ContinuationLine().Replace(shown, " "));
		return match.Success ? [.. Separator().Split(match.Groups["names"].Value).Select(name => name.Trim())] : null;
	}

	// The words as folded: nothing between them.
	const string Word = "requiredchecks";

	// text as a reader sees it, as far as the words go, its lines joined (#249, Mal's F4 and F7, River's round-3 F1-F4). Tags dropped
	// when dropTags (attributes included), images and link targets dropped when dropTargets, escapes and entities decoded, then NFKC.
	// Then only letters and digits are kept, letters folded to lower case: so markup, emphasis, code, link, table and escape
	// punctuation, every separator, whitespace and line break, marks (FirstNonAscii fails on any), symbols, and format, control,
	// unassigned and private-use characters all go. A digit stays, so "required 2 checks" isn't the words.
	static string Fold(string text, bool dropTags, bool dropTargets)
	{
		if (dropTags)
			text = Tag().Replace(text, "");
		if (dropTargets)
			text = LinkTarget().Replace(Image().Replace(text, ""), "]");
		text = Decode(text);
		var folded = new StringBuilder(text.Length);
		foreach (var rune in text.Normalize(NormalizationForm.FormKC).EnumerateRunes())
		{
			if (Rune.IsLetterOrDigit(rune))
				folded.Append(Rune.ToLowerInvariant(rune));
		}

		return folded.ToString();
	}

	// How many times text holds the words as a reader sees them, anywhere (Q93 1 on #249): a bullet, a table cell, a heading, a
	// sentence, with any separator or none after them. A fold that holds them inside a longer word ("requiredchecksum",
	// "check_required_checks_docs") counts too: the fold has no word boundaries, so the guard fails closed there. Each reading is
	// counted, tags dropped or kept and images and link targets dropped or kept, and the most of any is the count: the right bullet is
	// one mention in each, so any other mention a reading sees fails the guard. The readings that drop no image or link target are
	// there because Image and LinkTarget are looser than CommonMark (they span blank lines and take a destination with spaces), so a
	// drop can take text a reader sees (River's R1 on #249, Q97 1).
	static int MentionCount(string text)
	{
		var most = 0;
		foreach (var dropTags in (bool[])[true, false])
		{
			foreach (var dropTargets in (bool[])[true, false])
			{
				var folded = Fold(text, dropTags, dropTargets);
				var count = 0;
				for (var at = folded.IndexOf(Word, StringComparison.Ordinal); at >= 0; at = folded.IndexOf(Word, at + Word.Length, StringComparison.Ordinal))
					count++;
				most = Math.Max(most, count);
			}
		}

		return most;
	}

	// Each Markdown feature the guard refuses in the text a reader sees, as "TeX math ($) on line 3", first use only (Q97 1 on #249). A
	// line is read as written and decoded, so "&#36;" and "\[^" count. A math fence is looked for in the whole doc, since Hidden takes
	// it for a code block.
	static List<string> RefusedMarkup(string shown, string text)
	{
		(string Feature, Regex Pattern)[] features =
		[
			("TeX math ($)", MathSign()),
			("a footnote ([^)", Footnote()),
			("an image (![ or <img>)", ImageMarkup()),
		];
		var found = new List<string>();
		var shownLines = shown.Split('\n');
		foreach (var (feature, pattern) in features)
		{
			var line = Array.FindIndex(shownLines, row => pattern.IsMatch(row) || pattern.IsMatch(Decode(row)));
			if (line >= 0)
				found.Add($"{feature} on line {line + 1}");
		}

		var fence = Array.FindIndex(text.Split('\n'), row => MathFence().IsMatch(row) || MathFence().IsMatch(Decode(row)));
		if (fence >= 0)
			found.Add($"a math block (```math) on line {fence + 1}");
		return found;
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
		var listed = Listed(Read(shown));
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

		var labels = MentionCount(shown) + MentionCount(unseen);
		if (labels > 1)
			violations.Add($"{ProcessDoc} has {labels} Required checks labels, counting any in an HTML comment or a code block; keep one");

		var text = Lf(processText);
		violations.AddRange(RefusedMarkup(shown, text)
			.Select(use => $"{ProcessDoc} uses {use}, which the guard doesn't decode, so it could hide a Required checks label; write the doc without it"));

		var unknown = new List<(int Index, string Entity)>();
		if (FirstNonAscii(Normalize(Decode(text, unknown))) is string first)
			violations.Add($"{ProcessDoc} has a non-ASCII letter or mark, {first}, so a lookalike could spell a label; write the doc in ASCII");
		if (unknown.Count > 0)
			violations.Add($"{ProcessDoc} has an entity the guard doesn't decode, {unknown[0].Entity} on line {text.AsSpan(0, unknown[0].Index).Count('\n') + 1}, so it could spell a label; write the doc in ASCII");

		violations.AddRange(RequiredJobsCalledNotRequired(Lf(ciText).Split('\n'))
			.Select(name => $"{CiWorkflow}'s comment above the {name} job calls it not a required check, but main-rules requires it"));
		return violations;
	}
}
