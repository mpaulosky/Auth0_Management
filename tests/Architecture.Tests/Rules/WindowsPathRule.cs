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
// space (Windows drops it), a reserved device name, a path too long for MAX_PATH once cloned, or two paths that differ
// only in case.
internal static class WindowsPathRule
{
	// Windows applies MAX_PATH to the absolute path, and git ls-files prints the path relative to the clone's root.
	internal const int MaxPathLength = 260;

	// What the clone's root takes of MAX_PATH: its folder with the separator after it, and the terminating NUL MAX_PATH
	// counts. C:\Users\<name>\source\repos\Auth0_Management\ is about 50 characters, and a CI runner's
	// D:\a\Auth0_Management\Auth0_Management\ about 38; a clone deeper than 60 needs core.longpaths.
	internal const int CloneRootBudget = 60;

	internal const int MaxTrackedPathLength = MaxPathLength - CloneRootBudget;

	// Git for Windows makes each folder with CreateDirectoryW, whose limit is shorter: compat/mingw.c's mingw_mkdir
	// passes a max_path of 248 ("CreateDirectoryW path limit is 248 (MAX_PATH - 8.3 file name)"). A folder holding a
	// short file can pass the file limit and still be too long to create.
	internal const int MaxDirectoryPathLength = 248;

	internal const int MaxTrackedDirectoryLength = MaxDirectoryPathLength - CloneRootBudget;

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

			if (path.Length > MaxTrackedPathLength)
			{
				violations.Add(
					$"{path}: is {path.Length} characters, over {MaxTrackedPathLength} (MAX_PATH's {MaxPathLength} less {CloneRootBudget} for the clone's root)");
			}
		}

		violations.AddRange(DirectoryLengthViolations(all));
		violations.AddRange(CaseCollisions(all));

		return violations;
	}

	// Each folder above a tracked path, once however many files it holds, that is too long for CreateDirectoryW once
	// the clone's root is in front of it.
	private static IEnumerable<string> DirectoryLengthViolations(IEnumerable<string> paths)
	{
		HashSet<string> seen = new(StringComparer.Ordinal);

		foreach (string path in paths)
		{
			for (int index = MaxTrackedDirectoryLength + 1; index < path.Length; index++)
			{
				if (path[index] != '/')
				{
					continue;
				}

				string directory = path[..index];

				if (seen.Add(directory))
				{
					yield return
						$"{directory}: is a folder of {directory.Length} characters, over {MaxTrackedDirectoryLength} (CreateDirectoryW's {MaxDirectoryPathLength} less {CloneRootBudget} for the clone's root)";
				}
			}
		}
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

			if (name.EndsWith('.', StringComparison.Ordinal) || name.EndsWith(' ', StringComparison.Ordinal))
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
