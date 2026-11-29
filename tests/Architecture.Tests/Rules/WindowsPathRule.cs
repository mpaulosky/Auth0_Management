// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     WindowsPathRule.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

namespace Architecture.Tests.Rules;

// Says which repository paths (as git ls-files prints them, / separated and relative to the root) Git for Windows or
// a case-insensitive filesystem can't check out: a name with a character NTFS forbids, a name ending in a dot or a
// space (Windows drops it), a reserved device name, a path over MAX_PATH, or two paths that differ only in case.
internal static class WindowsPathRule
{
	internal const int MaxPathLength = 260;

	// CON, PRN, AUX, NUL, COM1-9 and LPT1-9 with the superscript ¹ ² ³ forms Windows reserves too, and the console's
	// CONIN$ and CONOUT$ (Git for Windows refuses those as well). A name is reserved whatever its case and extension:
	// con.txt and Nul.json are devices, not files.
	private static readonly HashSet<string> s_reservedNames = new(
		new[] { "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$" }
			.Concat("123456789\u00b9\u00b2\u00b3".SelectMany(digit => new[] { $"COM{digit}", $"LPT{digit}" })),
		StringComparer.OrdinalIgnoreCase);

	// The characters NTFS forbids in a name: U+0001 to U+001F (and U+0000, which git can't hold anyway) and < > : " | ? * \.
	private static readonly System.Buffers.SearchValues<char> s_forbidden = System.Buffers.SearchValues.Create(
		new string(Enumerable.Range(0, 32).Select(code => (char)code).ToArray()) + "<>:\"|?*\\");

	internal static IReadOnlyList<string> FindViolations(IEnumerable<string> paths)
	{
		List<string> all = paths.ToList();
		List<string> violations = [];

		foreach (string path in all)
		{
			violations.AddRange(NameViolations(path));

			if (path.Length > MaxPathLength)
			{
				violations.Add($"{path}: is {path.Length} characters, over {MaxPathLength}");
			}
		}

		violations.AddRange(CaseCollisions(all));

		return violations;
	}

	private static IEnumerable<string> NameViolations(string path)
	{
		foreach (string name in path.Split('/'))
		{
			int forbidden = name.AsSpan().IndexOfAny(s_forbidden);

			if (forbidden >= 0)
			{
				yield return $"{path}: '{name}' holds {Describe(name[forbidden])}, which Windows forbids in a name";
			}

			if (name.EndsWith('.') || name.EndsWith(' '))
			{
				yield return $"{path}: '{name}' ends in a dot or a space, which Windows drops";
			}

			string stem = name.Split('.')[0].TrimEnd(' ');

			if (s_reservedNames.Contains(stem))
			{
				yield return $"{path}: '{name}' is the reserved device name {stem.ToUpperInvariant()}";
			}
		}
	}

	// A file and every folder above it is a name that must be unique whatever its case: Docs/a.md and docs/b.md would
	// share one folder on Windows, and a file A beside a folder a/ can't both exist.
	private static IEnumerable<string> CaseCollisions(IEnumerable<string> paths)
	{
		HashSet<string> names = new(StringComparer.Ordinal);

		foreach (string path in paths)
		{
			names.Add(path);

			for (int index = 1; index < path.Length; index++)
			{
				if (path[index] == '/')
				{
					names.Add(path[..index]);
				}
			}
		}

		return names
			.GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
			.Where(group => group.Count() > 1)
			.Select(group => group.Order(StringComparer.Ordinal).ToList())
			.OrderBy(group => group[0], StringComparer.Ordinal)
			.Select(group => $"{string.Join(" and ", group)}: differ only in case");
	}

	private static string Describe(char c) => c < ' ' ? $"the control character U+{(int)c:X4}" : $"'{c}'";
}
