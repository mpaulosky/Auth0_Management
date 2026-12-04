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
	// read from it: what counts as a mention of the words is Fold's and MentionCounts', which read far more spellings than this one.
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
	// "$$...$$" and "$`...`$" all start with one); a footnote is "[^", a reference or a definition; an image is "![", or an <img> or
	// <image> tag (HTML5 reads <image> as <img>).
	[GeneratedRegex(@"\$")]
	private static partial Regex MathSign();

	[GeneratedRegex(@"\[\^")]
	private static partial Regex Footnote();

	[GeneratedRegex(@"!\[|<(?:img|image)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex ImageMarkup();

	// A <pre> tag with an attribute: GitHub draws <pre lang="mermaid"> as a diagram, and lang="math", "geojson", "topojson" or "stl" as
	// math, a map or a model, inline or as a block (gh api markdown, H10 on #249's round 6 re-review). A plain <pre> shows its text.
	[GeneratedRegex(@"<pre(?:[\s/]|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex PreWithAttributes();

	// What may come before a block on its line in a container: whitespace, a quote's ">", and a list item's marker and its space.
	const string BlockPrefix = @"(?:[ \t]|>|[-*+][ \t]|[0-9]{1,9}[.)][ \t])";

	// A fence or comment opener after an indent, a quote or a list marker (H1 on #249's round 6 re-review). SurelyHidden takes only one
	// at a line's start, but CommonMark takes 0-3 spaces before an opener and a closer, and a quote or a list item holds its own: such
	// a line may open or close a block SurelyHidden doesn't, and so show what it hides. Refused outright, not read as CommonMark does.
	[GeneratedRegex("^" + BlockPrefix + @"+(?:`{3,}|~{3,}|<!--)", RegexOptions.NonBacktracking)]
	private static partial Regex IndentedOpener();

	// A fence or comment opener, at a line's start or after a block prefix.
	[GeneratedRegex("^" + BlockPrefix + @"*(?:`{3,}|~{3,}|<!--)", RegexOptions.NonBacktracking)]
	private static partial Regex AnyOpener();

	// A line that may start an HTML block (H2 on #249's round 6 re-review): GitHub reads the lines after it as HTML to a blank line or an
	// end tag, so a fence or comment opener there opens nothing, and SurelyHidden would hide what GitHub shows. Any shown line starting,
	// after any indent, quote or list marker (BlockPrefix), with "<" and a letter, "/", "?" or "!" counts, an autolink or a shown "<!--"
	// included: refusing an opener after one that starts no HTML block only over-refuses (K5 on #249's last pre-push review).
	[GeneratedRegex("^" + BlockPrefix + @"*<[A-Za-z/?!]")]
	private static partial Regex HtmlBlockStart();

	// What Tag may drop as GitHub does: a CommonMark open or closing tag on one line, or a URI or email autolink. Any other Tag match is
	// refused (G3 on #249's round 6): Tag is looser than CommonMark ("<x it's Requ<b></b>ired checks>" is no tag, and GitHub shows it),
	// so a reading that drops it could drop text a reader sees.
	[GeneratedRegex(@"^(?:<[A-Za-z][A-Za-z0-9-]*(?:[ \t]+[A-Za-z_:][A-Za-z0-9_.:-]*(?:[ \t]*=[ \t]*(?:[^ \t\n""'=<>`]+|'[^'\n]*'|""[^""\n]*""))?)*[ \t]*/?>|</[A-Za-z][A-Za-z0-9-]*[ \t]*>|<[A-Za-z][A-Za-z0-9+.-]{1,31}:[^\s<>]*>|<[A-Za-z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)*>)$")]
	private static partial Regex StrictTag();

	// A math block's opening fence: 3 or more backticks or tildes, then "math" as the info string's first word, anywhere on a line, so
	// one in a quote, a list item or an indent counts too (G1 on #249's round 6). GitHub renders it as math, though Hidden takes it for
	// a code block (Mal's F10). Anywhere errs toward refusing: a code span that holds one is refused too. A run starts only at its first
	// character, so a long run of backticks or tildes is read in linear time, not tried from each of its characters (H8 on #249's
	// round 6 re-review: 64 KB of backticks took 257 ms, 16 KB 16 ms).
	// Any whitespace may come before the word, a line break from "&#10;" included: cmark-gfm decodes the info string and trims 9-13 and
	// 32 from it (J1 on #249's round 7 re-review, Q111 1).
	[GeneratedRegex(@"(?:(?<!`)`{3,}|(?<!~)~{3,})\s*math(?![A-Za-z0-9_-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex MathFence();

	// A Mermaid diagram's opening fence, found as MathFence is: GitHub draws its node labels as text, though Hidden takes it for a code
	// block (G11 on #249's round 6, the owner's Q107 1).
	[GeneratedRegex(@"(?:(?<!`)`{3,}|(?<!~)~{3,})\s*mermaid(?![A-Za-z0-9_-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex MermaidFence();

	// A map's or a model's opening fence, found as MathFence is: GitHub draws geojson and topojson as a map, where a feature's property
	// may show as text, and stl as a 3D model (J4 on #249's round 7 re-review, the owner's Q112 1).
	[GeneratedRegex(@"(?:(?<!`)`{3,}|(?<!~)~{3,})\s*(?:geojson|topojson|stl)(?![A-Za-z0-9_-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex MapFence();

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

	// Text with CRLF and lone CR line endings folded to LF, so a checkout with Windows line endings reads the same, and a lone CR, a
	// CommonMark line ending, starts a line as GitHub reads it (G5 on #249's round 6).
	internal static string Lf(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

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

	// Which characters of text a reader surely can't see, erring toward showing, the opposite of Hidden (G2 on #249's round 6): only an
	// HTML comment block opening with "<!--" at a line's start and closed by "-->" ("<!-->" and "<!--->" aside), and a fenced code block
	// opening and closing at a line's start, read in order so a fence inside a comment, or a comment inside a fence, hides nothing of
	// its own. A backtick fence whose info string holds a backtick is inline code, and opens nothing. Anything else is shown: a comment
	// mid-line or in a code span, an unclosed comment or fence, an indented one, and the rest of a comment's closing line. The refusals
	// read this mask, so text Hidden takes for hidden can't escape them, and MentionCounts reads both masks.
	static bool[] SurelyHidden(string text)
	{
		var hidden = new bool[text.Length];

		// Each line that could close a fence (3 or more of one fence character, then only spaces and tabs), in order, and the longest
		// run of each character at or after each, so an opener with no closer is answered at once: a doc of unclosed openers is read in
		// linear time, not quadratic.
		var closers = new List<(int Start, int End, char Fence, int Run)>();
		for (var start = 0; start < text.Length; start = LineEnd(text, start))
		{
			var row = text.AsSpan(start, LineEnd(text, start) - start).TrimEnd('\n');
			if (row.Length >= 3 && row[0] is '`' or '~')
			{
				var run = row.Length - row.TrimStart(row[0]).Length;
				if (run >= 3 && row[run..].TrimEnd(" \t").IsEmpty)
					closers.Add((start, LineEnd(text, start), row[0], run));
			}
		}

		int[][] longest = [new int[closers.Count + 1], new int[closers.Count + 1]];
		for (var at = closers.Count - 1; at >= 0; at--)
		{
			for (var kind = 0; kind < 2; kind++)
				longest[kind][at] = Math.Max(longest[kind][at + 1], closers[at].Fence == "`~"[kind] ? closers[at].Run : 0);
		}

		var searchComments = true;
		var first = 0;
		for (var start = 0; start < text.Length;)
		{
			var end = LineEnd(text, start);
			var line = text[start..end].TrimEnd('\n');
			int to = -1, close = -1;
			if (line.StartsWith("<!--", StringComparison.Ordinal) && !line.StartsWith("<!-->", StringComparison.Ordinal) && !line.StartsWith("<!--->", StringComparison.Ordinal))
			{
				// Once no "-->" follows a comment, none follows a later one. The closing line is HTML to its end, so the scan goes on
				// at the next line, and the rest of this one stays shown.
				var shut = searchComments ? text.IndexOf("-->", start + 4, StringComparison.Ordinal) : -1;
				searchComments = shut >= 0;
				(to, close) = shut < 0 ? (-1, -1) : (shut + 3, LineEnd(text, shut));
			}
			else if (FenceOpen().Match(line) is { Success: true, Index: 0 } open && line.StartsWith(open.Groups["fence"].Value, StringComparison.Ordinal)
				&& !(open.Groups["fence"].Value[0] == '`' && line[open.Groups["fence"].Length..].Contains('`', StringComparison.Ordinal)))
			{
				var fence = open.Groups["fence"].Value;
				while (first < closers.Count && closers[first].Start < end)
					first++;
				if (longest[fence[0] == '`' ? 0 : 1][first] >= fence.Length)
				{
					var at = first;
					while (closers[at].Fence != fence[0] || closers[at].Run < fence.Length)
						at++;
					to = close = closers[at].End;
				}
			}

			if (close < 0)
				start = end;
			else
			{
				Array.Fill(hidden, true, start, to - start);
				start = close;
			}
		}

		return hidden;
	}

	// The index just past text's line that starts at start, its "\n" included.
	static int LineEnd(string text, int start)
	{
		var end = text.AsSpan(start).IndexOf('\n');
		return end < 0 ? text.Length : start + end + 1;
	}

	// docs/PROCESS.md's text a reader sees and the text a reader doesn't, LF-folded. Each keeps its own characters and drops the others
	// with nothing left in their place, so "Req<!-- -->uired" shows as "Required" (River's F3 on #249). The shown text keeps every line
	// break, so a bullet right after a closing fence still starts a line (Mal's N5); the hidden text needs none, since Fold joins lines.
	// Fold drops a comment's delimiters in the hidden text, as ASCII punctuation, so the words inside a comment count. Hidden runs on
	// the doc's own characters, with no Normalize first: GitHub opens no comment at "<!-" + ZWSP + "-" (Mal's N2).
	static (string Shown, string Unseen) Parts(string processText, Func<string, bool[]>? mask = null)
	{
		var text = Lf(processText);
		var hidden = (mask ?? Hidden)(text);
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

	// How many times the doc holds the words as a reader sees them, anywhere (Q93 1 on #249), in each reading: a bullet, a table cell, a
	// heading, a sentence, with any separator or none after them. A fold that holds them inside a longer word ("requiredchecksum",
	// "check_required_checks_docs") counts too: the fold has no word boundaries, so the guard fails closed there. A reading is a mask
	// (Hidden, which errs toward hiding, or SurelyHidden, which errs toward showing), tags dropped or kept, and images and link targets
	// dropped or kept (River's R1 on #249, Q97 1): eight in all, each the shown text's count plus the hidden text's. FindViolations
	// needs every reading to count exactly one, the bullet (G4 on #249's round 6): a label one reading misses and another mention only
	// that reading sees would make one in each, though a reader sees two.
	static List<int> MentionCounts(string processText)
	{
		var counts = new List<int>(8);
		foreach (var mask in (Func<string, bool[]>[])[Hidden, SurelyHidden])
		{
			var (shown, unseen) = Parts(processText, mask);
			foreach (var dropTags in (bool[])[true, false])
			{
				foreach (var dropTargets in (bool[])[true, false])
					counts.Add(Count(Fold(shown, dropTags, dropTargets)) + Count(Fold(unseen, dropTags, dropTargets)));
			}
		}

		return counts;
	}

	static int Count(string folded)
	{
		var count = 0;
		for (var at = folded.IndexOf(Word, StringComparison.Ordinal); at >= 0; at = folded.IndexOf(Word, at + Word.Length, StringComparison.Ordinal))
			count++;
		return count;
	}

	// Each Markdown feature the guard refuses in the text SurelyHidden shows, as "TeX math ($) on line 3", first use only (Q97 1 on
	// #249). A line is read as written and decoded, so "&#36;" and "\[^" count. A math, Mermaid, map or model fence is looked for in
	// the whole doc, comments and code included, since a mask takes it for a code block; line-start hiding covers only the other
	// refusals. So are a fence or comment opener after an indent, a quote or a list marker, and one after a shown line that may start
	// an HTML block (H1, H2 on #249's round 6 re-review), each on the raw line only; a control character, or an entity for one; a
	// "--!>"; a first line starting "---" (J1, J2, J4 and J5 on #249's round 7 re-review, Q111 1 and Q112 1); and "<!-->" or "<!--->",
	// which GitHub closes at once though Hidden reads each as opening a comment to the next "-->" (River's R2 on #249 at c9a3ef9),
	// raw or decoded. A Tag match that
	// isn't StrictTag, or that follows an odd run of backslashes (GitHub shows "\<" as "<"), or holds a "<" or a backtick past its first character (a code span or a second tag may cut it), and a link target holding
	// whitespace or "[", are refused too (G3 on #249's round 6, H3): a reading that drops either could drop text a reader sees.
	static List<string> RefusedMarkup(string shown, string text)
	{
		(string Feature, Regex Pattern)[] features =
		[
			("TeX math ($)", MathSign()),
			("a footnote ([^)", Footnote()),
			("an image (![ or <img>)", ImageMarkup()),
			("a pre tag with an attribute (<pre ...>)", PreWithAttributes()),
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
		var diagram = Array.FindIndex(text.Split('\n'), row => MermaidFence().IsMatch(row) || MermaidFence().IsMatch(Decode(row)));
		if (diagram >= 0)
			found.Add($"a Mermaid diagram (```mermaid) on line {diagram + 1}");
		var lines = text.Split('\n');
		var map = Array.FindIndex(lines, row => MapFence().IsMatch(row) || MapFence().IsMatch(Decode(row)));
		if (map >= 0)
			found.Add($"a map or a model (```geojson, ```topojson or ```stl) on line {map + 1}");
		if (FirstControl(text) is var (what, at))
			found.Add($"a control character, or an entity for one ({what}) on line {LineOf(text, at)}");
		var bang = Array.FindIndex(lines, row => row.Contains("--!>", StringComparison.Ordinal) || Decode(row).Contains("--!>", StringComparison.Ordinal));
		if (bang >= 0)
			found.Add($"a comment end HTML5 reads (--!>) on line {bang + 1}");
		var empty = Array.FindIndex(lines, row => EmptyComment(row) || EmptyComment(Decode(row)));
		if (empty >= 0)
			found.Add($"an empty comment GitHub closes at once (<!--> or <!--->) on line {empty + 1}");
		if (lines[0].StartsWith("---", StringComparison.Ordinal))
			found.Add("front matter (---) on line 1");
		var indented = Array.FindIndex(lines, row => IndentedOpener().IsMatch(row));
		if (indented >= 0)
			found.Add($"a fence or comment opener after an indent, a quote or a list marker (``` or <!--) on line {indented + 1}");
		var html = Array.FindIndex(shownLines, row => HtmlBlockStart().IsMatch(row));
		var inHtml = html < 0 ? -1 : Array.FindIndex(lines, html + 1, row => AnyOpener().IsMatch(row));
		if (inHtml >= 0)
			found.Add($"a fence or comment opener after an HTML block's start (<) on line {inHtml + 1}");
		if (Tag().Matches(shown).FirstOrDefault(tag => !StrictTag().IsMatch(tag.Value) || tag.ValueSpan[1..].IndexOfAny("<`") >= 0
			|| Escaped(shown, tag.Index)) is Match loose)
			found.Add($"markup GitHub may show as text, not as a tag (<) on line {LineOf(shown, loose.Index)}");
		if (LinkTarget().Matches(shown).FirstOrDefault(target => target.ValueSpan[2..^1].IndexOfAny(" \t\n[") >= 0) is Match target)
			found.Add($"a link target with a space or a bracket in it (]) on line {LineOf(shown, target.Index)}");
		return found;
	}

	// The first control character other than a tab or a line feed, as "U+000C", or the first entity for any control character, tab,
	// line feed and NUL included, as written ("&#10;", "&NewLine;"), with its index; null when there is none (J1 on #249's round 7
	// re-review, Q111 1). A numeric entity counts by its number, so "&#0;" counts though Decode shows U+FFFD (K6).
	static (string What, int Index)? FirstControl(string text)
	{
		var raw = -1;
		for (var at = 0; at < text.Length && raw < 0; at++)
		{
			if (char.IsControl(text[at]) && text[at] is not ('\t' or '\n'))
				raw = at;
		}

		foreach (Match match in EscapeOrEntity().Matches(text))
		{
			if (raw >= 0 && match.Index > raw)
				break;
			// An escape decodes to ASCII punctuation, never a control character.
			var control = match.Groups["decimal"].Success ? IsControl(int.Parse(match.Groups["decimal"].Value, CultureInfo.InvariantCulture))
				: match.Groups["hex"].Success ? IsControl(int.Parse(match.Groups["hex"].Value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture))
				: Decode(match.Value).Any(char.IsControl);
			if (control)
				return (match.Value, match.Index);
		}

		return raw < 0 ? null : ($"U+{(int)text[raw]:X4}", raw);
	}

	static bool IsControl(int value) => value is < 0x20 or (>= 0x7F and <= 0x9F);

	// Whether row holds "<!-->" or "<!--->", an empty comment GitHub closes at once (River's R2 on #249 at c9a3ef9).
	static bool EmptyComment(string row) => row.Contains("<!-->", StringComparison.Ordinal) || row.Contains("<!--->", StringComparison.Ordinal);

	// Whether text's character at index follows an odd run of backslashes, so GitHub shows it as written.
	static bool Escaped(string text, int index)
	{
		var before = text.AsSpan(0, index);
		return (before.Length - before.TrimEnd('\\').Length) % 2 == 1;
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

	static int LineOf(string text, int index) => text.AsSpan(0, index).Count('\n') + 1;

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

		var counts = MentionCounts(processText);
		if (counts.Max() > 1)
			violations.Add($"{ProcessDoc} has {counts.Max()} Required checks labels, counting any in an HTML comment or a code block; keep one");
		if (listed is not null && counts.Min() == 0)
			violations.Add($"{ProcessDoc}'s Required checks label is lost in a reading that drops a comment, a tag or a link target; write it as plain text, outside any markup");
		if (listed is not null && !RequiredChecksBullet().IsMatch(ContinuationLine().Replace(shown, " ")))
			violations.Add($"{ProcessDoc}'s Required checks label is written with a tag, an entity or an escape; write it as \"- **Required checks:**\"");

		var text = Lf(processText);
		violations.AddRange(RefusedMarkup(Parts(processText, SurelyHidden).Shown, text)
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
