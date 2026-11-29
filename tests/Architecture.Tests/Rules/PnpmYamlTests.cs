// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     PnpmYamlTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

namespace Architecture.Tests.Rules;

public class PnpmYamlTests
{
	[Theory]
	[InlineData("packages:\n  - src/UI\n  - 'docs'\n")]
	[InlineData("packages:\n- \"src/UI\"\n- docs\n")]
	[InlineData("packages: [src/UI, 'docs']\n")]
	public void FindSequence_BlockOrFlowStyle_ReturnsUnquotedItems(string yaml)
	{
		// Arrange
		PnpmYaml document = PnpmYaml.Parse(yaml);

		// Act
		IReadOnlyList<string> packages = document.FindSequence("packages");

		// Assert
		packages.Should().Equal("src/UI", "docs");
	}

	[Theory]
	[InlineData("allowBuilds:\n  '@parcel/watcher': false\n  esbuild: true\n")]
	[InlineData("allowBuilds: {'@parcel/watcher': false, esbuild: true}\n")]
	public void FindMapping_BlockOrFlowStyle_ReturnsUnquotedPairs(string yaml)
	{
		// Arrange
		PnpmYaml document = PnpmYaml.Parse(yaml);

		// Act
		IReadOnlyDictionary<string, string> allowBuilds = document.FindMapping("allowBuilds");

		// Assert
		allowBuilds.Should().HaveCount(2);
		allowBuilds.Should().Contain("@parcel/watcher", "false");
		allowBuilds.Should().Contain("esbuild", "true");
	}

	[Fact]
	public void FindScalar_NestedLockfileImporter_ReturnsOnlyThatImportersValue()
	{
		// Arrange
		const string lockfile = """
			---
			lockfileVersion: '9.0'

			importers:

			  .:
			    devDependencies:
			      '@tailwindcss/cli':
			        specifier: ^1.0.0
			        version: 1.0.0

			  src/UI:
			    devDependencies:
			      '@tailwindcss/cli':
			        specifier: ^4.3.5 # the range from package.json
			        version: 4.3.5

			packages:

			  '@tailwindcss/cli@4.3.5':
			    version: 9.9.9
			""";
		PnpmYaml document = PnpmYaml.Parse(lockfile);

		// Act
		string? specifier = document.FindScalar("importers", "src/UI", "devDependencies", "@tailwindcss/cli", "specifier");
		string? version = document.FindScalar("importers", "src/UI", "devDependencies", "@tailwindcss/cli", "version");

		// Assert
		specifier.Should().Be("^4.3.5");
		version.Should().Be("4.3.5");
	}

	[Theory]
	[InlineData("importers:\n  .:\n    devDependencies: {}\n")]
	[InlineData("pmOnFail: ignore\n")]
	[InlineData("")]
	public void FindNodes_MissingPath_ReturnNothing(string yaml)
	{
		// Arrange
		PnpmYaml document = PnpmYaml.Parse(yaml);

		// Act
		string? scalar = document.FindScalar("importers", "src/UI", "devDependencies");
		IReadOnlyList<string> sequence = document.FindSequence("packages");
		IReadOnlyDictionary<string, string> mapping = document.FindMapping("allowBuilds");

		// Assert
		scalar.Should().BeNull();
		sequence.Should().BeEmpty();
		mapping.Should().BeEmpty();
	}
}
