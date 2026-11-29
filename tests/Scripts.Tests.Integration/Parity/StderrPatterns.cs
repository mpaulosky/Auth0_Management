using System.Text.RegularExpressions;

namespace Scripts.Tests.Integration.Parity;

// How a run's stderr is held to a case's expected.stderr: one extended regular expression per line, in order, each found anywhere in its
// line (as grep -E finds it). A line that is exactly ... stands for any number of lines, none included, so a usage block wrapped by the
// argument parser is matched by its first line and ... alone. Without a ... line, stderr has exactly as many lines as there are patterns.
// stderr carries the error text of the language, so only its shape is compared.
static class StderrPatterns
{
	public const string AnyLines = "...";

	// The lines of a text as bash's mapfile reads them: split at each \n, a last line kept with or without its \n.
	public static List<string> Lines(string text)
	{
		var lines = text.Split('\n').ToList();
		if (lines[^1].Length == 0)
			lines.RemoveAt(lines.Count - 1);
		return lines;
	}

	// The ways stderr doesn't fit the patterns, none when it does.
	public static List<string> Problems(IReadOnlyList<string> patterns, string stderr)
	{
		var lines = Lines(stderr);
		var regexes = patterns.Select(pattern => pattern == AnyLines ? null : new Regex(pattern, RegexOptions.CultureInvariant)).ToList();
		if (regexes.Contains(null))
			return Fits(regexes, lines) ? [] : [$"stderr doesn't fit its patterns (a ... line stands for any number of lines):\n{stderr}"];
		if (lines.Count != patterns.Count)
			return [$"{lines.Count} stderr line(s), expected {patterns.Count}:\n{stderr}"];
		return [.. lines.Select((line, i) => (line, i))
			.Where(pair => !regexes[pair.i]!.IsMatch(pair.line))
			.Select(pair => $"stderr line {pair.i + 1} '{pair.line}' doesn't match '{patterns[pair.i]}'")];
	}

	// Glob matching with one backtrack point: a pattern matches one line, and on a mismatch the last ... takes one more line.
	static bool Fits(List<Regex?> patterns, List<string> lines)
	{
		int p = 0, l = 0, star = -1, mark = 0;
		while (l < lines.Count)
		{
			if (p < patterns.Count && patterns[p] is null)
			{
				star = p;
				mark = l;
				p++;
			}
			else if (p < patterns.Count && patterns[p]!.IsMatch(lines[l]))
			{
				p++;
				l++;
			}
			else if (star >= 0)
			{
				mark++;
				p = star + 1;
				l = mark;
			}
			else
			{
				return false;
			}
		}
		while (p < patterns.Count && patterns[p] is null)
			p++;
		return p == patterns.Count;
	}
}
