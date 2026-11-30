// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     PnpmWorkspaceTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

using System.Globalization;
using System.Text.Json;

using Architecture.Tests.Rules;

namespace Architecture.Tests;

// UI.csproj runs the Tailwind CLI from src/UI/node_modules, which only a pnpm workspace that includes src/UI
// installs. A fresh checkout fails to build when the workspace, or the lockfile it installs from, leaves src/UI out.
public class PnpmWorkspaceTests
{
	private const string UiImporter = "src/UI";

	private const string TailwindCli = "@tailwindcss/cli";

	private static readonly string RepositoryRoot = ProjectReferenceRule.FindRepositoryRoot();

	[Fact]
	public void PnpmWorkspaceYaml_Packages_IncludesUiProject()
	{
		// Arrange
		PnpmYaml workspace = ReadYaml("pnpm-workspace.yaml");

		// Act
		IReadOnlyList<string> packages = workspace.FindSequence("packages");

		// Assert
		packages.Select(NormalizePath).Should().Contain(UiImporter,
			"pnpm install only installs src/UI's devDependencies (the Tailwind CLI that UI.csproj runs) when the workspace lists src/UI");
	}

	[Fact]
	public void PnpmWorkspaceYaml_AllowBuilds_DecidesParcelWatcher()
	{
		// Arrange
		PnpmYaml workspace = ReadYaml("pnpm-workspace.yaml");

		// Act
		IReadOnlyDictionary<string, string> allowBuilds = workspace.FindMapping("allowBuilds");

		// Assert
		allowBuilds.Should().ContainKey("@parcel/watcher",
			"pnpm 12 fails the install with ERR_PNPM_IGNORED_BUILDS when a dependency's build script (here @parcel/watcher, from the Tailwind CLI) has no explicit allowBuilds decision");
		allowBuilds["@parcel/watcher"].Should().BeOneOf(["true", "false"],
			"an allowBuilds entry is a yes-or-no decision; anything else leaves the build undecided");
	}

	[Fact]
	public void PnpmWorkspaceYaml_VerifyDepsBeforeRun_IsError()
	{
		// Arrange
		PnpmYaml workspace = ReadYaml("pnpm-workspace.yaml");

		// Act
		string? verifyDepsBeforeRun = workspace.FindScalar("verifyDepsBeforeRun");

		// Assert
		verifyDepsBeforeRun.Should().Be("error",
			"UI.csproj runs 'pnpm exec tailwindcss' before these tests read pnpm-lock.yaml; unless pnpm fails on stale dependencies, it silently reinstalls and rewrites a stale lockfile, so the lockfile tests below can never fail in a normal 'dotnet test'");
	}

	[Fact]
	public void PnpmLockYaml_UiImporterTailwindCli_SpecifierMatchesPackageJson()
	{
		// Arrange
		PnpmYaml lockfile = ReadYaml("pnpm-lock.yaml");
		string expectedRange = ReadUiTailwindCliRange();

		// Act
		string? specifier = lockfile.FindScalar("importers", UiImporter, "devDependencies", TailwindCli, "specifier");

		// Assert
		specifier.Should().Be(expectedRange,
			"pnpm install --frozen-lockfile (run by UI.csproj and CI) fails unless the src/UI importer locks the range src/UI/package.json asks for");
	}

	[Fact]
	public void PnpmLockYaml_UiImporterTailwindCli_VersionSatisfiesPackageJsonRange()
	{
		// Arrange
		PnpmYaml lockfile = ReadYaml("pnpm-lock.yaml");
		string expectedRange = ReadUiTailwindCliRange();

		// Act
		string? lockedVersion = lockfile.FindScalar("importers", UiImporter, "devDependencies", TailwindCli, "version");

		// Assert
		lockedVersion.Should().NotBeNullOrEmpty(
			"the lockfile needs a src/UI importer that resolves @tailwindcss/cli, or a fresh install never puts the CLI in src/UI/node_modules");
		Satisfies(lockedVersion!, expectedRange).Should().BeTrue(
			$"the locked @tailwindcss/cli {lockedVersion} must satisfy src/UI/package.json's {expectedRange}");
	}

	private static PnpmYaml ReadYaml(string fileName)
	{
		return PnpmYaml.Parse(File.ReadAllText(Path.Combine(RepositoryRoot, fileName)));
	}

	private static string ReadUiTailwindCliRange()
	{
		using JsonDocument packageJson = JsonDocument.Parse(
			File.ReadAllText(Path.Combine(RepositoryRoot, "src", "UI", "package.json")));

		return packageJson.RootElement.GetProperty("devDependencies").GetProperty(TailwindCli).GetString()
			?? throw new InvalidOperationException($"src/UI/package.json has no {TailwindCli} devDependency.");
	}

	private static string NormalizePath(string path)
	{
		return path.Replace('\\', '/').TrimStart('.', '/').TrimEnd('/');
	}

	// Supports the exact and caret (^) ranges this repo uses; anything else fails loudly rather than passing by accident.
	private static bool Satisfies(string lockedVersion, string range)
	{
		// pnpm appends peer-dependency suffixes, as in "4.3.5(typescript@5.0.0)".
		int peerSuffix = lockedVersion.IndexOf('(', StringComparison.Ordinal);
		Version version = ParseVersion(peerSuffix >= 0 ? lockedVersion[..peerSuffix] : lockedVersion);

		if (range.StartsWith('^', StringComparison.Ordinal))
		{
			Version minimum = ParseVersion(range[1..]);

			if (minimum.Major == 0)
			{
				throw new NotSupportedException($"Caret ranges below 1.0.0 are not supported: '{range}'.");
			}

			return (version.Major == minimum.Major) && (version >= minimum);
		}

		return version == ParseVersion(range);
	}

	private static Version ParseVersion(string text)
	{
		string[] parts = text.Trim().Split('.');

		return (parts.Length == 3)
			? new Version(
				int.Parse(parts[0], CultureInfo.InvariantCulture),
				int.Parse(parts[1], CultureInfo.InvariantCulture),
				int.Parse(parts[2], CultureInfo.InvariantCulture))
			: throw new NotSupportedException($"Only plain major.minor.patch versions are supported: '{text}'.");
	}
}
