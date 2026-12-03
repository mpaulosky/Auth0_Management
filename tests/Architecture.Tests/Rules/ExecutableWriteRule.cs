// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     ExecutableWriteRule.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

using System.Text.RegularExpressions;

namespace Architecture.Tests.Rules;

// Says where a test file makes an executable in the test host (#283). A test that writes a file, gives it an execute bit and then
// runs it, or has git or a script run it, races every process the host forks for a parallel test: the forked child holds the host's
// write handle until its own exec, and starting the file in that window fails with ETXTBSY ("Text file busy", errno 26) (#280). Such a
// test goes through tests/Workflows.Tests/Support/Executables.cs's Write, which has a child process make the file, or links a
// checked-in file. So the rule reports every File.SetUnixFileMode call whose mode isn't a set of UnixFileMode flags written out with no
// execute bit among them, and every UnixCreateMode, except a call this list exempts by its file and first argument: one that sets a
// folder's mode, or marks a file nothing runs. The list is checked too: an exemption that matches no call is reported, so it can't
// outlive its call and let a new one through.
internal static partial class ExecutableWriteRule
{
	internal sealed record Exemption(string Path, string Target, string Reason);

	internal static readonly IReadOnlyList<Exemption> Exemptions =
	[
		new("tests/Scripts.Tests.Unit/ClaudeReviewSteps/DiffTempFileTests.cs", "folder.FullName",
			"a scratch folder, made searchable again before it's deleted"),
		new("tests/Scripts.Tests.Unit/ClaudeReviewSteps/DiffTempFileTests.cs", "folder", "Folder() sets the mode of the folder it makes"),
		new("tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs", "locked", "a folder, made searchable again after the test"),
		new("tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Terms.cs", "blogs", "a folder, made listable again after the test"),
		new("tests/Workflows.Tests/ClaudeReview/DiffParityTests.cs", "Path.Combine(repo.Path, path)",
			"a file git records as executable in a diff; nothing runs it"),
		new("tests/Workflows.Tests/ClaudeReview/DiffParityTests.EdgeCases.cs", "probe", "a folder, made searchable again after the probe"),
		new("tests/Workflows.Tests/ClaudeReview/DiffParityTests.EdgeCases.cs", "locked", "a folder, made searchable again after the test"),
		new("tests/Workflows.Tests/ClaudeReview/DiffParityTests.EdgeCases.cs", "readOnly", "a folder the step can't write to, then can"),
	];

	// The rule's own files, which name the calls it looks for in their text and comments.
	internal static readonly IReadOnlySet<string> Skipped = new HashSet<string>(StringComparer.Ordinal)
	{
		"tests/Architecture.Tests/Rules/ExecutableWriteRule.cs",
		"tests/Architecture.Tests/Rules/ExecutableWriteRuleTests.cs",
		"tests/Architecture.Tests/ExecutableWriteTests.cs",
	};

	[GeneratedRegex(@"\bSetUnixFileMode\s*\(|\bUnixCreateMode\b")]
	private static partial Regex Call();

	[GeneratedRegex(@"^\(*\s*UnixFileMode\.(None|UserRead|UserWrite|GroupRead|GroupWrite|OtherRead|OtherWrite)\s*\)*$")]
	private static partial Regex NoExecuteFlag();

	[GeneratedRegex(@"\s+")]
	private static partial Regex Space();

	// Each call in files (path as git ls-files prints it, and text) that may make an executable and that exemptions doesn't exempt, as
	// "path:line: call", then each exemption that matched no call.
	internal static IReadOnlyList<string> FindViolations(IEnumerable<(string Path, string Text)> files, IReadOnlyList<Exemption> exemptions)
	{
		ArgumentNullException.ThrowIfNull(files);
		ArgumentNullException.ThrowIfNull(exemptions);
		List<string> violations = [];
		HashSet<Exemption> used = [];
		foreach ((string path, string text) in files)
		{
			if (Skipped.Contains(path))
				continue;
			foreach (Match match in Call().Matches(text))
			{
				if (InComment(text, match.Index))
					continue;
				int line = text.AsSpan(0, match.Index).Count('\n') + 1;
				string? target;
				string shown;
				if (match.Value.StartsWith("UnixCreateMode", StringComparison.Ordinal))
				{
					target = "UnixCreateMode";
					shown = "UnixCreateMode";
				}
				else
				{
					List<string>? args = Arguments(text, match.Index + match.Length);
					shown = args is null ? "SetUnixFileMode(" : $"SetUnixFileMode({string.Join(", ", args)})";
					if (args is { Count: 2 } && args[1].Split('|').All(flag => NoExecuteFlag().IsMatch(flag.Trim())))
						continue;
					target = args is { Count: 2 } ? args[0] : null;
				}
				Exemption? exemption = exemptions.FirstOrDefault(e => e.Path == path && e.Target == target);
				if (exemption is not null)
				{
					used.Add(exemption);
					continue;
				}
				violations.Add($"{path}:{line}: {shown} may make an executable in the test host; use Executables.Write or a link to a "
					+ "checked-in file (#283)");
			}
		}
		violations.AddRange(exemptions.Where(e => !used.Contains(e))
			.Select(e => $"{e.Path}: the exemption for {e.Target} matches no call; remove it"));
		return violations;
	}

	// Whether index is in a // comment: the line holds // before it (good enough for test code, where no string holds the call).
	private static bool InComment(string text, int index)
	{
		int start = text.AsSpan(0, index).LastIndexOf('\n') + 1;
		return text.AsSpan(start, index - start).Contains("//", StringComparison.Ordinal);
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
