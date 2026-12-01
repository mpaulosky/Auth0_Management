// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     AdrLinkTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

using System.Text.RegularExpressions;

using Architecture.Tests.Rules;

namespace Architecture.Tests;

// Code, tests and docs cite ADRs by file name and by number. A renumbered or renamed record would leave those
// citations pointing at nothing, or at a different decision, so every citation must resolve to a record in docs/adr.
public partial class AdrLinkTests
{
	private static readonly string RepositoryRoot = ProjectReferenceRule.FindRepositoryRoot();

	private static readonly string AdrDirectory = Path.Combine(RepositoryRoot, "docs", "adr");

	// Squad owns .squad/ and rewrites it on upgrade, and .claude/ holds other checkouts, so neither is scanned; the
	// rest are gitignored build, package and IDE folders.
	private static readonly HashSet<string> s_skippedDirectories = new(StringComparer.Ordinal)
	{
		".git", ".claude", ".squad", ".vs", ".idea", "node_modules", "bin", "obj", "TestResults",
	};

	private static readonly HashSet<string> s_scannedExtensions = new(StringComparer.OrdinalIgnoreCase)
	{
		".md", ".cs", ".yml", ".yaml",
	};

	[Fact]
	public void RepositoryFiles_AdrFileLinks_ResolveToARecord()
	{
		// Arrange
		List<string> missing = [];

		// Act
		foreach (string file in EnumerateScannedFiles(RepositoryRoot))
		{
			string text = File.ReadAllText(file);
			bool isAdr = string.Equals(Path.GetDirectoryName(file), AdrDirectory, StringComparison.Ordinal);
			IEnumerable<Match> links = AdrPathPattern().Matches(text)
				.Concat(isAdr ? SiblingAdrLinkPattern().Matches(text) : []);

			foreach (Match link in links)
			{
				string fileName = link.Groups["file"].Value;

				if (!File.Exists(Path.Combine(AdrDirectory, fileName)))
				{
					missing.Add($"{Path.GetRelativePath(RepositoryRoot, file)} -> {fileName}");
				}
			}
		}

		// Assert
		missing.Should().BeEmpty("every docs/adr/NNNN-*.md link must name a record that exists in docs/adr");
	}

	[Fact]
	public void SourceAndTests_AdrNumbersCited_HaveARecord()
	{
		// Arrange
		HashSet<string> recorded = Directory.EnumerateFiles(AdrDirectory, "*.md")
			.Select(path => Path.GetFileName(path))
			.Where(name => AdrFileNamePattern().IsMatch(name))
			.Select(name => name[..4])
			.ToHashSet(StringComparer.Ordinal);
		List<string> missing = [];

		// Act
		foreach (string directory in new[] { "src", "tests" })
		{
			foreach (string file in EnumerateScannedFiles(Path.Combine(RepositoryRoot, directory)))
			{
				foreach (Match citation in AdrNumberPattern().Matches(File.ReadAllText(file)))
				{
					string number = citation.Groups["number"].Value;

					if (!recorded.Contains(number))
					{
						missing.Add($"{Path.GetRelativePath(RepositoryRoot, file)} -> ADR {number}");
					}
				}
			}
		}

		// Assert
		recorded.Should().NotBeEmpty("docs/adr is expected to hold NNNN-*.md records");
		missing.Should().BeEmpty("every ADR number cited in src/ or tests/ must have a record in docs/adr");
	}

	[Theory]
	[InlineData("docs", "[ADR](adr/9999-missing.md)")]
	[InlineData("docs/plans", "[ADR](../adr/9999-missing.md#context)")]
	[InlineData("docs/adr", "[ADR](./9999-missing.md)")]
	// Split so that RepositoryFiles_AdrFileLinks_ResolveToARecord, which scans this file, doesn't see a broken link.
	[InlineData("", "[ADR](docs/" + "adr/9999-missing.md)")]
	public void FindUnresolvedAdrLinks_LinkToAMissingRecord_IsReported(string linkingDirectory, string markdown)
	{
		// Act
		List<string> unresolved =
			FindUnresolvedAdrLinks(Path.Combine(RepositoryRoot, linkingDirectory), markdown);

		// Assert
		unresolved.Should().ContainSingle().Which.Should().EndWith("9999-missing.md");
	}

	[Theory]
	[InlineData("docs", "[ADR](adr/0003-scope-is-viewing-users-and-assigning-roles.md)")]
	[InlineData("docs/plans", "[ADR](../adr/0003-scope-is-viewing-users-and-assigning-roles.md#context)")]
	[InlineData("docs/adr", "[ADR](0003-scope-is-viewing-users-and-assigning-roles.md)")]
	[InlineData("", "[ADR](docs/adr/0003-scope-is-viewing-users-and-assigning-roles.md)")]
	// ADR 0017 supersedes ADR 0016, and the 0014 and 0016 status lines link it, so it must stay where they point.
	[InlineData("docs/adr", "[ADR 0017](0017-fixes-made-here-are-not-ported-to-the-template.md)")]
	public void FindUnresolvedAdrLinks_LinkToARecord_IsNotReported(string linkingDirectory, string markdown)
	{
		// Act
		List<string> unresolved =
			FindUnresolvedAdrLinks(Path.Combine(RepositoryRoot, linkingDirectory), markdown);

		// Assert
		unresolved.Should().BeEmpty();
	}

	[Fact]
	public void MarkdownFiles_RelativeAdrLinks_ResolveFromTheLinkingFile()
	{
		// Arrange
		List<string> missing = [];

		// Act
		foreach (string file in EnumerateScannedFiles(RepositoryRoot)
			.Where(path => string.Equals(Path.GetExtension(path), ".md", StringComparison.OrdinalIgnoreCase)))
		{
			foreach (string target in FindUnresolvedAdrLinks(Path.GetDirectoryName(file)!, File.ReadAllText(file)))
			{
				missing.Add($"{Path.GetRelativePath(RepositoryRoot, file)} -> {target}");
			}
		}

		// Assert
		missing.Should().BeEmpty("every relative Markdown link to an ADR must resolve from the file that holds it");
	}

	// Returns the target of each Markdown link to an NNNN-*.md record in an adr/ folder (or, from docs/adr itself, a
	// bare sibling) that doesn't resolve to a file when read relative to the linking file's directory.
	private static List<string> FindUnresolvedAdrLinks(string linkingDirectory, string markdown)
	{
		bool fromAdrDirectory = string.Equals(Path.GetFullPath(linkingDirectory).TrimEnd(Path.DirectorySeparatorChar),
			AdrDirectory, StringComparison.Ordinal);
		List<string> unresolved = [];

		foreach (Match link in RelativeAdrLinkPattern().Matches(markdown))
		{
			string target = link.Groups["target"].Value;
			bool inAdrFolder = target.StartsWith("adr/", StringComparison.Ordinal) ||
				target.Contains("/adr/", StringComparison.Ordinal);
			string siblingName = target.StartsWith("./", StringComparison.Ordinal) ? target[2..] : target;
			bool isSibling = fromAdrDirectory && !siblingName.Contains('/', StringComparison.Ordinal);

			if ((inAdrFolder || isSibling) && !File.Exists(Path.GetFullPath(Path.Combine(linkingDirectory, target))))
			{
				unresolved.Add(target);
			}
		}

		return unresolved;
	}

	private static IEnumerable<string> EnumerateScannedFiles(string directory)
	{
		foreach (string file in Directory.EnumerateFiles(directory))
		{
			if (s_scannedExtensions.Contains(Path.GetExtension(file)))
			{
				yield return file;
			}
		}

		foreach (string subdirectory in Directory.EnumerateDirectories(directory))
		{
			if (s_skippedDirectories.Contains(Path.GetFileName(subdirectory)))
			{
				continue;
			}

			foreach (string file in EnumerateScannedFiles(subdirectory))
			{
				yield return file;
			}
		}
	}

	[GeneratedRegex(@"docs/adr/(?<file>\d{4}-[A-Za-z0-9.-]+?\.md)")]
	private static partial Regex AdrPathPattern();

	[GeneratedRegex(@"\]\((?:\./)?(?<file>\d{4}-[A-Za-z0-9.-]+?\.md)[)#]")]
	private static partial Regex SiblingAdrLinkPattern();

	// A relative Markdown link target (no scheme) whose file name is an NNNN-*.md record, ending at ')' or a '#' anchor.
	[GeneratedRegex(@"\]\((?<target>(?:[A-Za-z0-9._-]+/)*\d{4}-[A-Za-z0-9.-]+?\.md)[)#]")]
	private static partial Regex RelativeAdrLinkPattern();

	[GeneratedRegex(@"^\d{4}-[a-z0-9-]+\.md$")]
	private static partial Regex AdrFileNamePattern();

	[GeneratedRegex(@"\bADR[- ]?(?<number>\d{4})\b")]
	private static partial Regex AdrNumberPattern();
}
