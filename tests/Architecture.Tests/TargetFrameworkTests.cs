// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     TargetFrameworkTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using Architecture.Tests.Rules;

using FluentAssertions.Execution;

namespace Architecture.Tests;

/// <summary>
///   Pins the framework (issue #107): every project targets <c>net11.0</c>, set once in Directory.Build.props, and no
///   build file sets <c>LangVersion</c>, so C# 15, the default for <c>net11.0</c>, is the language. The file-based apps in
///   <c>.github/scripts</c> don't import the root props: they get the SDK's default framework, which the global.json test
///   pins to <c>net11.0</c>, and the build-file and <c>#:property</c> tests stop them overriding it. The scripts include
///   sibling files, so the top-level scan sees every directive they get, or a repository file that holds no directive at
///   all (check_windows_paths.cs takes WindowsPathRule.cs from tests/Architecture.Tests/Rules, #229).
/// </summary>
public class TargetFrameworkTests
{
	private const string ExpectedTargetFramework = "net11.0";

	private static readonly string _scriptsFolder = Path.Combine(".github", "scripts");

	private static readonly string[] _buildFilePatterns = ["*.*proj", "*.props", "*.targets"];

	private static readonly string[] _skippedFolders = ["bin", "obj", "node_modules"];

	[Fact]
	public void DirectoryBuildProps_TargetFramework_IsNet11()
	{
		// Arrange
		string propsPath = Path.Combine(ProjectReferenceRule.FindRepositoryRoot(), "Directory.Build.props");

		// Act
		XDocument props = XDocument.Load(propsPath);
		List<XElement> targetFrameworks = props.Descendants().Where(e => e.Name.LocalName == "TargetFramework").ToList();
		List<XElement> multiTargets = props.Descendants().Where(e => e.Name.LocalName == "TargetFrameworks").ToList();

		// Assert
		multiTargets.Should().BeEmpty(
			"a TargetFrameworks beside TargetFramework makes the build depend on which one the SDK and NuGet restore choose");
		targetFrameworks.Should().ContainSingle("Directory.Build.props sets the one TargetFramework every project builds for");
		targetFrameworks[0].AncestorsAndSelf().Should().NotContain(e => e.Attribute("Condition") != null,
			"a Condition on TargetFramework or its PropertyGroup could leave some projects on another framework");
		targetFrameworks[0].Value.Trim().Should().Be(ExpectedTargetFramework,
			"the repository targets .NET 11 (F3 and decision D8 in docs/plans/2026-11-28-auth0-management-integration-plan.md), the framework of the SDK global.json pins");
	}

	[Fact]
	public void ProjectFiles_TargetFramework_IsNotOverridden()
	{
		// Arrange
		string repositoryRoot = ProjectReferenceRule.FindRepositoryRoot();
		string rootProps = Path.Combine(repositoryRoot, "Directory.Build.props");

		// Act
		string[] overrides = BuildFiles(repositoryRoot)
			.Where(path => !string.Equals(path, rootProps, StringComparison.Ordinal))
			.Where(path => XDocument.Load(path).Descendants()
				.Any(e => e.Name.LocalName is "TargetFramework" or "TargetFrameworks"))
			.Select(path => Path.GetRelativePath(repositoryRoot, path))
			.ToArray();

		// Assert
		overrides.Should().BeEmpty(
			"every project takes net11.0 from Directory.Build.props; a project-level TargetFramework could move one project off it unnoticed");
	}

	[Fact]
	public void BuildFiles_LangVersion_IsNotSet()
	{
		// Arrange
		string repositoryRoot = ProjectReferenceRule.FindRepositoryRoot();

		// Act
		string[] filesSettingLangVersion = BuildFiles(repositoryRoot)
			.Where(path => XDocument.Load(path).Descendants().Any(e => e.Name.LocalName == "LangVersion"))
			.Select(path => Path.GetRelativePath(repositoryRoot, path))
			.ToArray();

		// Assert
		filesSettingLangVersion.Should().BeEmpty(
			"C# 15 is the default language for net11.0, and an explicit LangVersion would hold the language back when the framework moves");
	}

	[Fact]
	public void FileBasedApps_FrameworkAndLangVersion_AreNotSet()
	{
		// Arrange
		string repositoryRoot = ProjectReferenceRule.FindRepositoryRoot();
		string scriptsFolder = Path.Combine(repositoryRoot, _scriptsFolder);
		Regex propertyDirective = new(@"^\s*#:property\s+(TargetFrameworks?|LangVersion)\s*=",
			RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

		Regex includeDirective = new(@"^\s*#:include\s+(.+?)\s*$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

		// Act
		(string Path, int Number, string Line)[] lines = Directory
			.EnumerateFiles(scriptsFolder, "*.cs", SearchOption.TopDirectoryOnly)
			.Order(StringComparer.Ordinal)
			.SelectMany(path => File.ReadLines(path)
				.Select((line, index) => (Path: Path.GetRelativePath(repositoryRoot, path), Number: index + 1, Line: line)))
			.ToArray();

		string[] directives = lines
			.Where(entry => propertyDirective.IsMatch(entry.Line))
			.Select(entry => $"{entry.Path}:{entry.Number}: {entry.Line.Trim()}")
			.ToArray();

		string[] nonSiblingIncludes = lines
			.Select(entry => (entry, match: includeDirective.Match(entry.Line)))
			.Where(item => item.match.Success && !IsSiblingFileName(item.match.Groups[1].Value)
				&& !IsDirectiveFreeRepositoryFile(repositoryRoot, scriptsFolder, item.match.Groups[1].Value))
			.Select(item => $"{item.entry.Path}:{item.entry.Number}: #:include {item.match.Groups[1].Value}")
			.ToArray();

		// Assert
		using (new AssertionScope())
		{
			directives.Should().BeEmpty(
				"a script gets the SDK's default framework (net11.0 for the SDK global.json pins) and its default language, and a #:property directive would move it off them");
			nonSiblingIncludes.Should().BeEmpty(
				"the SDK applies #:property from included files, so every #:include must name a sibling file, which the #:property scan reads as a top-level file, or a file in the repository with no #: directive of its own, which can set nothing and include nothing");
		}
	}

	private static bool IsSiblingFileName(string target) =>
		target is not ("." or "..") && target.IndexOfAny(['/', '\\', '*', '?']) < 0;

	// A non-sibling #:include is safe when it names one file inside the repository whose lines hold no #: directive: it then sets
	// no property and includes nothing more, so the top-level scan still sees every directive a script gets.
	private static bool IsDirectiveFreeRepositoryFile(string repositoryRoot, string scriptsFolder, string target)
	{
		if (target.IndexOfAny(['*', '?']) >= 0)
		{
			return false;
		}

		string full = Path.GetFullPath(Path.Combine(scriptsFolder, target));
		string root = Path.GetFullPath(repositoryRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

		return full.StartsWith(root, StringComparison.Ordinal)
			&& File.Exists(full)
			&& !File.ReadLines(full).Any(line => line.TrimStart().StartsWith("#:", StringComparison.Ordinal));
	}

	[Fact]
	public void GlobalJson_SdkMajor_MatchesTargetFramework()
	{
		// Arrange
		string globalJsonPath = Path.Combine(ProjectReferenceRule.FindRepositoryRoot(), "global.json");
		using JsonDocument globalJson = JsonDocument.Parse(File.ReadAllText(globalJsonPath));

		// Act
		string sdkVersion = globalJson.RootElement.GetProperty("sdk").GetProperty("version").GetString() ?? string.Empty;
		string sdkMajor = sdkVersion.Split('.')[0];

		// Assert
		$"net{sdkMajor}.0".Should().Be(ExpectedTargetFramework,
			"the projects target the framework of the SDK global.json pins, so the build doesn't depend on an older runtime being installed");
	}

	[Fact]
	public void TestAssembly_TargetFrameworkName_IsNet11()
	{
		// Arrange, Act
		string? targetFrameworkName = AppContext.TargetFrameworkName;

		// Assert
		targetFrameworkName.Should().Be(".NETCoreApp,Version=v11.0",
			"this assembly is built from the same Directory.Build.props as every other project, so it shows the evaluated framework, not only the text of the build files");
	}

	private static IEnumerable<string> BuildFiles(string repositoryRoot)
	{
		IEnumerable<string> rootFiles = _buildFilePatterns
			.SelectMany(pattern => Directory.EnumerateFiles(repositoryRoot, pattern, SearchOption.TopDirectoryOnly));

		IEnumerable<string> projectFiles = new[] { "src", "tests" }
			.Select(folder => Path.Combine(repositoryRoot, folder))
			.SelectMany(folder => _buildFilePatterns
				.SelectMany(pattern => Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories)))
			.Where(path => !Path.GetRelativePath(repositoryRoot, path)
				.Split(Path.DirectorySeparatorChar)
				.Any(segment => _skippedFolders.Contains(segment, StringComparer.Ordinal)));

		// Top level only: the parity/** fixture trees under .github/scripts hold build files that are test data.
		IEnumerable<string> scriptFiles = _buildFilePatterns
			.SelectMany(pattern => Directory.EnumerateFiles(Path.Combine(repositoryRoot, _scriptsFolder), pattern,
				SearchOption.TopDirectoryOnly));

		return rootFiles.Concat(projectFiles).Concat(scriptFiles).Order(StringComparer.Ordinal);
	}
}
