// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     WindowsPathRuleTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

namespace Architecture.Tests.Rules;

public class WindowsPathRuleTests
{
	[Theory]
	[InlineData("a/b<c.json")]
	[InlineData("a/b>c.json")]
	[InlineData("a/b:c.json")]
	[InlineData("a/b\"c.json")]
	[InlineData("a/b|c.json")]
	[InlineData("gh/rest.repos_o_app_pulls_2_files?per_page=100.json")]
	[InlineData("a/b*c.json")]
	[InlineData("a/b\\c.json")]
	[InlineData("a/b\tc.json")]
	[InlineData("a/b\u0001c.json")]
	[InlineData("a/b\u001fc.json")]
	[InlineData("dir?/file.json")]
	public void FindViolations_ForbiddenCharacter_IsReported(string path)
	{
		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations([path]);

		// Assert
		violations.Should().ContainSingle().Which.Should().StartWith($"{path}: ").And.Contain("Windows forbids");
	}

	[Theory]
	[InlineData("a/name.")]
	[InlineData("a/name ")]
	[InlineData("dir./file.json")]
	[InlineData("dir /file.json")]
	public void FindViolations_NameEndingInDotOrSpace_IsReported(string path)
	{
		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations([path]);

		// Assert
		violations.Should().ContainSingle().Which.Should().StartWith($"{path}: ").And.Contain("ends in a dot or a space");
	}

	[Theory]
	[InlineData("CON")]
	[InlineData("con.txt")]
	[InlineData("Nul.json")]
	[InlineData("a/PRN")]
	[InlineData("AUX.tar.gz")]
	[InlineData("COM1")]
	[InlineData("com9.log")]
	[InlineData("LPT1")]
	[InlineData("lpt9.md")]
	[InlineData("COM¹")]
	[InlineData("LPT³.txt")]
	[InlineData("CONIN$")]
	[InlineData("conout$.txt")]
	[InlineData("NUL /x.txt")]
	[InlineData("aux/file.json")]
	public void FindViolations_ReservedDeviceName_IsReported(string path)
	{
		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations([path]);

		// Assert
		violations.Should().Contain(violation => violation.StartsWith($"{path}: ") && violation.Contains("reserved device name"));
	}

	[Theory]
	[InlineData("CONSOLE.md")]
	[InlineData("nullable.json")]
	[InlineData("COM10")]
	[InlineData("LPT0")]
	[InlineData("COM")]
	[InlineData("a.con")]
	[InlineData("auxiliary/x.json")]
	[InlineData("gh/rest.repos_o_app_pulls_2_files%3Fper_page=100.json")]
	[InlineData("docs/a%2520b.md%3Fref=abc123.json")]
	[InlineData("tests/Été.E2E/E.csproj")]
	[InlineData("tests/del\u007f/D.csproj")]
	[InlineData(".github/scripts/parity/x/.gitkeep")]
	[InlineData("a/.hidden")]
	public void FindViolations_NameWindowsAllows_IsNotReported(string path)
	{
		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations([path]);

		// Assert
		violations.Should().BeEmpty();
	}

	[Fact]
	public void FindViolations_PathAtTrackedPathLimit_IsNotReported()
	{
		// Arrange: 200 characters, which with a 60-character clone root still fits in MAX_PATH's 260
		string path = "a/" + new string('b', 198);

		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations([path]);

		// Assert
		path.Length.Should().Be(200);
		violations.Should().BeEmpty();
	}

	[Fact]
	public void FindViolations_PathOverTrackedPathLimit_IsReported()
	{
		// Arrange: 201 characters is short of 260 on its own, but not once the clone's root is in front of it
		string path = "a/" + new string('b', 199);

		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations([path]);

		// Assert
		violations.Should().ContainSingle().Which.Should().Be(
			$"{path}: is 201 characters, over 200 (MAX_PATH's 260 less 60 for the clone's root)");
	}

	[Fact]
	public void FindViolations_FolderAtTrackedDirectoryLimit_IsNotReported()
	{
		// Arrange: a 188-character folder, which with a 60-character clone root still fits in CreateDirectoryW's 248
		string directory = "a/" + new string('b', 186);
		string path = directory + "/x";

		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations([path]);

		// Assert
		directory.Length.Should().Be(188);
		violations.Should().BeEmpty();
	}

	[Fact]
	public void FindViolations_FolderOverTrackedDirectoryLimit_IsReported()
	{
		// Arrange: a 189-character folder in a path short enough for the 200-character file limit
		string directory = "a/" + new string('b', 187);
		string path = directory + "/x";

		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations([path]);

		// Assert
		directory.Length.Should().Be(189);
		path.Length.Should().BeLessThanOrEqualTo(WindowsPathRule.MaxTrackedPathLength);
		violations.Should().ContainSingle().Which.Should().Be(
			$"{directory}: is a folder of 189 characters, over 188 (CreateDirectoryW's 248 less 60 for the clone's root)");
	}

	[Fact]
	public void FindViolations_FolderOverTrackedDirectoryLimitHoldingSeveralFiles_IsReportedOnce()
	{
		// Arrange
		string directory = "a/" + new string('b', 187);

		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations(
			[directory + "/x", directory + "/y", directory + "/z"]);

		// Assert
		violations.Should().ContainSingle().Which.Should().StartWith($"{directory}: is a folder of 189 characters");
	}

	[Fact]
	public void FindViolations_FilesDifferingOnlyInCase_AreReported()
	{
		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations(["docs/b.md", "docs/README.md", "docs/readme.md"]);

		// Assert
		violations.Should().Equal("docs/README.md and docs/readme.md: differ only in case");
	}

	[Fact]
	public void FindViolations_FoldersDifferingOnlyInCase_AreReported()
	{
		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations(["Docs/a.md", "docs/b.md"]);

		// Assert
		violations.Should().Equal("Docs and docs: differ only in case");
	}

	[Fact]
	public void FindViolations_FileAndFolderDifferingOnlyInCase_AreReported()
	{
		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations(["src/Tool", "src/tool/x.cs"]);

		// Assert
		violations.Should().Equal("src/Tool and src/tool: differ only in case");
	}

	[Fact]
	public void FindViolations_NonAsciiNamesDifferingOnlyInCase_AreReported()
	{
		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations(["tests/Été/E.csproj", "tests/été/E.csproj"]);

		// Assert
		violations.Should().Contain("tests/Été and tests/été: differ only in case");
	}

	[Fact]
	public void FindViolations_DistinctPaths_AreNotReported()
	{
		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations(
			["src/Tool/a.cs", "src/Tool/b.cs", "src/Tools/a.cs", "README.md", "docs/README.md"]);

		// Assert
		violations.Should().BeEmpty();
	}
}
