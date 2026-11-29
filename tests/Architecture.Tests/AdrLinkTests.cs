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

	// Squad owns .squad/ and rewrites it on upgrade, and .claude/ holds other checkouts, so neither is scanned.
	private static readonly HashSet<string> s_skippedDirectories = new(StringComparer.Ordinal)
	{
		".git", ".claude", ".squad", "node_modules", "bin", "obj", "TestResults",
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

	[GeneratedRegex(@"^\d{4}-[a-z0-9-]+\.md$")]
	private static partial Regex AdrFileNamePattern();

	[GeneratedRegex(@"\bADR[- ]?(?<number>\d{4})\b")]
	private static partial Regex AdrNumberPattern();
}
