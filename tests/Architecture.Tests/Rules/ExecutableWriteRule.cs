// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     ExecutableWriteRule.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

using System.Buffers;
using System.Text.RegularExpressions;

namespace Architecture.Tests.Rules;

// Says where a test file makes an executable in the test host (#283). A test that writes a file, gives it an execute bit and then
// runs it, or has git or a script run it, races every process the host forks for a parallel test: the forked child holds the host's
// write handle until its own exec, and starting the file in that window fails with ETXTBSY ("Text file busy", errno 26) (#280). Such a
// test goes through tests/Workflows.Tests/Support/Executables.cs's Write, which has a child process make the file, or links a
// checked-in file. So the rule reports every File.SetUnixFileMode call, and every assignment to a FileSystemInfo's UnixFileMode (=
// or any compound one but &=, which only clears bits), whose mode isn't a set of UnixFileMode flags written out with no execute bit
// among them, every UnixCreateMode, and File.SetUnixFileMode named as a method group. Only a File.SetUnixFileMode call with two
// arguments can be exempted, by its file, first argument and mode (R12): one that sets a folder's mode, or marks a file nothing
// runs. An exemption covers each such call in its file with that target and that mode, so a second one there passes too; a call that
// gives the target another mode is reported. The list is checked too: an exemption that matches no call, or is listed twice, is
// reported, so it can't outlive its call and let a new one through.
//
// It reads text, not syntax: a line whose first text is // is skipped (a line ends at each break C# knows), and anything else that
// names the call is read as one (a call in a string or a /* */ comment is reported). It doesn't see a mode set by a chmod or install
// the test starts, a P/Invoke, or File.Copy of a file that already has one; a test that copies an executable in the host
// (Folders.Copy does) starts the copy through bash, never itself. Nor does it see a write in the host over a file that is already
// executable (File.WriteAllText on a fake a test made through Executables.Write, then runs again): that write sets no mode, so
// nothing here names it, and it races the same way. #310 tracks finding those writes and the copies.
internal static partial class ExecutableWriteRule
{
	internal sealed record Exemption(string Path, string Target, string Mode, string Reason);

	// A mode as a call writes it, with its whitespace collapsed: read, write and search for the owner.
	private const string Rwx = "UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute";

	internal static readonly IReadOnlyList<Exemption> Exemptions =
	[
		new("tests/Scripts.Tests.Unit/ClaudeReviewSteps/DiffTempFileTests.cs", "folder.FullName", Rwx,
			"a scratch folder, made searchable again before it's deleted"),
		// That file's own constant, which its call names as Rwx.
		new("tests/Scripts.Tests.Unit/ClaudeReviewSteps/DiffTempFileTests.cs", "folder.FullName", "Rwx",
			"a scratch folder, made searchable again before it's deleted"),
		new("tests/Scripts.Tests.Unit/ClaudeReviewSteps/DiffTempFileTests.cs", "folder", "mode",
			"Folder() sets the mode of the folder it makes"),
		new("tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs", "locked", Rwx,
			"a folder, made searchable again after the test"),
		new("tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Terms.cs", "blogs", Rwx,
			"a folder, made listable again after the test"),
		new("tests/Workflows.Tests/ClaudeReview/DiffParityTests.cs", "Path.Combine(repo.Path, path)",
			"File.GetUnixFileMode(Path.Combine(repo.Path, path)) | UnixFileMode.UserExecute",
			"a file git records as executable in a diff; nothing runs it"),
		new("tests/Workflows.Tests/ClaudeReview/DiffParityTests.EdgeCases.cs", "probe", Rwx,
			"a folder, made searchable again after the probe"),
		new("tests/Workflows.Tests/ClaudeReview/DiffParityTests.EdgeCases.cs", "locked", Rwx,
			"a folder, made searchable again after the test"),
		new("tests/Workflows.Tests/ClaudeReview/DiffParityTests.EdgeCases.cs", "readOnly", "UnixFileMode.UserRead | UnixFileMode.UserExecute",
			"a folder the step can't write to"),
		new("tests/Workflows.Tests/ClaudeReview/DiffParityTests.EdgeCases.cs", "readOnly", Rwx, "the same folder, made writable again"),
	];

	// The rule's own files, which name the calls it looks for in their text and comments.
	internal static readonly IReadOnlySet<string> Skipped = new HashSet<string>(StringComparer.Ordinal)
	{
		"tests/Architecture.Tests/Rules/ExecutableWriteRule.cs",
		"tests/Architecture.Tests/Rules/ExecutableWriteRuleTests.cs",
		"tests/Architecture.Tests/ExecutableWriteTests.cs",
	};

	// A setter is UnixFileMode after a . { or , with = or a compound assignment (not ==, =>, <=, >= or !=); op is what comes before
	// the = of a compound one. A SetUnixFileMode with no ( after it is a method group.
	[GeneratedRegex(@"\bSetUnixFileMode\b(?<call>\s*\()?|\bUnixCreateMode\b|(?<=[.{,]\s*)\bUnixFileMode\s*(?<op>\?\?|<<|>>>|>>|[-+*/%|^&])?=(?![=>])")]
	private static partial Regex Call();

	[GeneratedRegex(@"^\(*\s*UnixFileMode\.(None|UserRead|UserWrite|GroupRead|GroupWrite|OtherRead|OtherWrite)\s*\)*$")]
	private static partial Regex NoExecuteFlag();

	[GeneratedRegex(@"\s+")]
	private static partial Regex Space();

	// Each call in files (path from the repository root with / between folders, and text) that may make an executable and that
	// exemptions doesn't exempt, as "path:line: call", then each exemption listed twice and each that matched no call.
	internal static IReadOnlyList<string> FindViolations(IEnumerable<(string Path, string Text)> files, IReadOnlyList<Exemption> exemptions)
	{
		ArgumentNullException.ThrowIfNull(files);
		ArgumentNullException.ThrowIfNull(exemptions);
		List<string> violations = [];
		// An exemption is its file, target and mode; its reason only explains it.
		HashSet<(string Path, string Target, string Mode)> used = [];
		foreach ((string path, string text) in files)
		{
			if (Skipped.Contains(path))
				continue;
			foreach (Match match in Call().Matches(text))
			{
				if (InComment(text, match.Index))
					continue;
				int line = Lines(text.AsSpan(0, match.Index)) + 1;
				string? target;
				string? mode = null;
				string shown;
				if (match.Value.StartsWith("UnixCreateMode", StringComparison.Ordinal))
				{
					target = "UnixCreateMode";
					shown = "UnixCreateMode";
				}
				else if (match.Value.StartsWith("UnixFileMode", StringComparison.Ordinal))
				{
					// &= only clears bits, so it can't add an execute bit.
					string op = match.Groups["op"].Value;
					if (op == "&")
						continue;
					string value = Value(text, match.Index + match.Length);
					shown = $"UnixFileMode {op}= {value}";
					if (value.Split('|').All(flag => NoExecuteFlag().IsMatch(flag.Trim())))
						continue;
					target = null;
				}
				else if (!match.Groups["call"].Success)
				{
					// The mode it will be called with isn't here, so it can't be exempted.
					target = null;
					shown = "SetUnixFileMode, a method group,";
				}
				else
				{
					List<string>? args = Arguments(text, match.Index + match.Length);
					shown = args is null ? "SetUnixFileMode(" : $"SetUnixFileMode({string.Join(", ", args)})";
					if (args is { Count: 2 } && args[1].Split('|').All(flag => NoExecuteFlag().IsMatch(flag.Trim())))
						continue;
					target = args is { Count: 2 } ? args[0] : null;
					mode = args is { Count: 2 } ? args[1] : null;
				}
				Exemption? exemption = exemptions.FirstOrDefault(e => e.Path == path && e.Target == target && e.Mode == mode);
				if (exemption is not null)
				{
					used.Add((exemption.Path, exemption.Target, exemption.Mode));
					continue;
				}
				violations.Add($"{path}:{line}: {shown} may make an executable in the test host; use Executables.Write or a link to a "
					+ "checked-in file (#283)");
			}
		}
		violations.AddRange(exemptions.GroupBy(e => (e.Path, e.Target, e.Mode)).Where(group => group.Count() > 1)
			.Select(group => $"{group.Key.Path}: the exemption for {group.Key.Target} with {group.Key.Mode} is listed more than once; remove one"));
		violations.AddRange(exemptions.DistinctBy(e => (e.Path, e.Target, e.Mode)).Where(e => !used.Contains((e.Path, e.Target, e.Mode)))
			.Select(e => $"{e.Path}: the exemption for {e.Target} with {e.Mode} matches no call; remove it"));
		return violations;
	}

	// The characters that end a line in C#: \n, \r, U+0085, U+2028 and U+2029.
	private static readonly SearchValues<char> LineBreaks = SearchValues.Create("\n\r\u0085\u2028\u2029");

	// Whether index is on a line whose first text is // (or ///). A // later on a line may be in a string, so it isn't read as a comment.
	private static bool InComment(string text, int index)
	{
		int start = text.AsSpan(0, index).LastIndexOfAny(LineBreaks) + 1;
		return text.AsSpan(start, index - start).TrimStart().StartsWith("//", StringComparison.Ordinal);
	}

	// The line breaks in text: \n, \r\n, a lone \r, U+0085, U+2028 and U+2029 each count once.
	private static int Lines(ReadOnlySpan<char> text) =>
		text.Count('\n') + text.Count('\r') - text.Count("\r\n") + text.Count('\u0085') + text.Count('\u2028') + text.Count('\u2029');

	// The value assigned from start up to the ; , ) ] or } that ends it at its depth, with its whitespace collapsed.
	private static string Value(string text, int start)
	{
		int depth = 0;
		for (int i = start; i < text.Length; i++)
		{
			char c = text[i];
			if (c is '(' or '[' or '{')
				depth++;
			else if ((c is ')' or ']' or '}') && depth > 0)
				depth--;
			else if (c is ';' or ',' or ')' or ']' or '}')
				return Collapse(text[start..i]);
		}
		return Collapse(text[start..]);
	}

	// The arguments of the call whose ( ends just before start, each with its whitespace collapsed to one space; null when the
	// call never closes.
	private static List<string>? Arguments(string text, int start)
	{
		List<string> args = [];
		int depth = 0;
		int from = start;
		for (int i = start; i < text.Length; i++)
		{
			char c = text[i];
			if (c is '(' or '[' or '{')
			{
				depth++;
			}
			else if (c is ')' or ']' or '}')
			{
				if (depth == 0)
				{
					args.Add(Collapse(text[from..i]));
					return args;
				}
				depth--;
			}
			else if (c == ',' && depth == 0)
			{
				args.Add(Collapse(text[from..i]));
				from = i + 1;
			}
		}
		return null;
	}

	private static string Collapse(string arg) => Space().Replace(arg.Trim(), " ");
}
