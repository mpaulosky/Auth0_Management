// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     CentralPackageManagementTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

using System.Text.RegularExpressions;
using System.Xml.Linq;

using Architecture.Tests.Rules;

namespace Architecture.Tests;

public partial class CentralPackageManagementTests
{
	[GeneratedRegex("<PackageReference[^>]*\\sVersion\\s*=")]
	private static partial Regex VersionedPackageReferencePattern();

	[GeneratedRegex("<Project\\s+Sdk\\s*=\\s*\"([^\"]+)\"")]
	private static partial Regex ProjectSdkPattern();

	[GeneratedRegex("<PackageVersion\\s+Include\\s*=\\s*\"Aspire\\.Hosting\\.AppHost\"\\s+Version\\s*=\\s*\"([^\"]+)\"")]
	private static partial Regex AspireHostingAppHostVersionPattern();

	[GeneratedRegex("<PackageVersion\\s+Include\\s*=\\s*\"Aspire\\.Hosting\\.Dotnet\"\\s+Version\\s*=\\s*\"([^\"]+)\"")]
	private static partial Regex AspireHostingDotnetVersionPattern();

	[Fact]
	public void SourceProjectFiles_PackageReferences_HaveNoVersionAttribute()
	{
		// Arrange
		string sourceDirectory = Path.Combine(ProjectReferenceRule.FindRepositoryRoot(), "src");
		string[] projectFiles = Directory.GetFiles(sourceDirectory, "*.csproj", SearchOption.AllDirectories);

		// Act
		string[] projectFilesWithVersionedReferences = projectFiles
			.Where(path => VersionedPackageReferencePattern().IsMatch(File.ReadAllText(path)))
			.ToArray();

		// Assert
		projectFilesWithVersionedReferences.Should().BeEmpty(
			"Central Package Management keeps every package version in Directory.Packages.props; a Version attribute on a PackageReference fails restore with NU1008");
	}

	[Fact]
	public void DirectoryPackagesProps_PackageVersions_ExcludeResilienceAndServiceDiscovery()
	{
		// Arrange
		string packagesPropsPath = Path.Combine(ProjectReferenceRule.FindRepositoryRoot(), "Directory.Packages.props");
		string content = File.ReadAllText(packagesPropsPath);

		// Act
		bool referencesResilienceOrServiceDiscovery = content.Contains("Resilience", StringComparison.OrdinalIgnoreCase)
			|| content.Contains("ServiceDiscovery", StringComparison.OrdinalIgnoreCase);

		// Assert
		referencesResilienceOrServiceDiscovery.Should().BeFalse(
			"no service in this template calls another service yet, so HTTP resilience and service discovery packages stay out (issue #246)");
	}

	[Fact]
	public void AppHostCsproj_Sdk_IsMicrosoftNetSdk()
	{
		// Arrange
		string repositoryRoot = ProjectReferenceRule.FindRepositoryRoot();
		string appHostCsprojPath = Path.Combine(repositoryRoot, "src", "AppHost", "AppHost.csproj");

		// Act
		Match sdkMatch = ProjectSdkPattern().Match(File.ReadAllText(appHostCsprojPath));

		// Assert
		sdkMatch.Success.Should().BeTrue("AppHost.csproj names its SDK in the Project element");
		sdkMatch.Groups[1].Value.Should().Be("Microsoft.NET.Sdk",
			"Aspire 13.x's Aspire.AppHost.Sdk is obsolete from Aspire 17; the AppHost is a plain SDK project that references Aspire.Hosting.AppHost and Aspire.Hosting.Dotnet");
	}

	[Fact]
	public void AppHostCsproj_AspireCliInvocationMode_IsDnxPinned()
	{
		// Arrange
		string repositoryRoot = ProjectReferenceRule.FindRepositoryRoot();
		string appHostCsprojPath = Path.Combine(repositoryRoot, "src", "AppHost", "AppHost.csproj");

		// Act
		List<XElement> modes = XDocument.Load(appHostCsprojPath).Descendants("AspireCliInvocationMode").ToList();

		// Assert
		modes.Should().ContainSingle("AppHost.csproj sets AspireCliInvocationMode once");
		modes[0].AncestorsAndSelf().Should().NotContain(e => e.Attribute("Condition") != null,
			"a Condition on AspireCliInvocationMode or its PropertyGroup could turn DnxPinned off for some builds");
		modes[0].Value.Trim().Should().Be("DnxPinned",
			"the build gets the Aspire CLI bundle through `dnx aspire.cli@<Aspire.Hosting.AppHost version>`, the same locally and in CI; Aspire 17's default (Path) uses any aspire CLI on PATH, of any version, so the local build and CI could use different bundles");
	}

	[Fact]
	public void DirectoryPackagesProps_AspireHostingDotnetVersion_MatchesAspireHostingAppHostVersion()
	{
		// Arrange
		string repositoryRoot = ProjectReferenceRule.FindRepositoryRoot();
		string packagesProps = File.ReadAllText(Path.Combine(repositoryRoot, "Directory.Packages.props"));

		// Act
		Match appHostMatch = AspireHostingAppHostVersionPattern().Match(packagesProps);
		Match dotnetMatch = AspireHostingDotnetVersionPattern().Match(packagesProps);

		// Assert
		appHostMatch.Success.Should().BeTrue("Directory.Packages.props pins the Aspire.Hosting.AppHost package version");
		dotnetMatch.Success.Should().BeTrue("Directory.Packages.props pins the Aspire.Hosting.Dotnet package version");
		dotnetMatch.Groups[1].Value.Should().Be(appHostMatch.Groups[1].Value,
			"Aspire.Hosting.Dotnet (AddDotnetProject) is released in step with Aspire.Hosting.AppHost, and a drift between the two is hard to trace as a build or orchestration failure");
	}
}
