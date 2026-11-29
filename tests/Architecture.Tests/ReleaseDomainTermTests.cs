// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     ReleaseDomainTermTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

using Architecture.Tests.Rules;

namespace Architecture.Tests;

public class ReleaseDomainTermTests
{
	// Refs #348: CONTEXT.md must define "Release" alongside the repo's other domain terms (Theme, Palette, ...).
	[Fact]
	public void ContextMarkdown_ReleaseTerm_IsDefined()
	{
		// Arrange
		string path = Path.Combine(ProjectReferenceRule.FindRepositoryRoot(), "CONTEXT.md");

		string expectedEntry = string.Join('\n',
			"**Release**:",
			"A published, versioned snapshot of the Generated App (`vX.Y.Z`), cut for every PR merged to `main` except `[skip-release]` PRs and Dependabot PRs.",
			"The automated blog PRs carry the `[skip-release]` title marker, and a Dependabot bump goes out in the next Release.",
			"The footer shows the Release the running build is, or the nearest Release before it.",
			"_Avoid_: Version, build, deploy");

		// Act
		// Normalize line endings: a CRLF checkout (Windows with core.autocrlf=true) would otherwise fail the
		// Contain check below even though the term is defined, because expectedEntry is joined with '\n'.
		string markdown = File.ReadAllText(path).ReplaceLineEndings("\n");

		// Assert
		markdown.Should().Contain(expectedEntry);
	}
}
