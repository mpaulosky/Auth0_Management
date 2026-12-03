// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     ExecutableWriteRuleTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

namespace Architecture.Tests.Rules;

public class ExecutableWriteRuleTests
{
	private const string Source ="tests/Workflows.Tests/Support/StepsTests.cs";

	// The hook StepsTests wrote and git then ran before #283.
	private const string WriteThenRun = """
		var hook = System.IO.Path.Combine(repo, ".git", "hooks", "pre-commit");
		File.WriteAllText(hook, "#!/bin/sh\necho HOOK RAN >&2\nexit 1\n");
		File.SetUnixFileMode(hook, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		""";

	private static IReadOnlyList<string> Violations(string text, params ExecutableWriteRule.Exemption[] exemptions) =>
		ExecutableWriteRule.FindViolations([(Source, text)], exemptions);

	[Fact]
	public void FindViolations_AWriteThenRun_IsReportedWithItsLine()
	{
		// Act
		IReadOnlyList<string> violations = Violations(WriteThenRun);

		// Assert
		violations.Should().ContainSingle().Which.Should()
			.StartWith($"{Source}:3: SetUnixFileMode(hook, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute)")
			.And.Contain("Executables.Write");
	}

	[Theory]
	[InlineData("File.SetUnixFileMode(tool, Executable);")]
	[InlineData("File.SetUnixFileMode(tool, mode);")]
	[InlineData("File.SetUnixFileMode(tool, UnixFileMode.GroupExecute);")]
	[InlineData("File.SetUnixFileMode(tool, UnixFileMode.OtherExecute | UnixFileMode.UserRead);")]
	[InlineData("File.SetUnixFileMode(tool, File.GetUnixFileMode(tool) | UnixFileMode.UserExecute);")]
	[InlineData("File.SetUnixFileMode(tool,\n\tUnixFileMode.UserRead\n\t| UnixFileMode.UserExecute);")]
	[InlineData("File.SetUnixFileMode(handle, tool, UnixFileMode.UserRead);")]
	[InlineData("File.SetUnixFileMode(tool, UnixFileMode.UserRead")]
	[InlineData("new FileStreamOptions { Mode = FileMode.Create, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserExecute }")]
	public void FindViolations_AModeThatMayHoldAnExecuteBit_IsReported(string call)
	{
		// Act
		IReadOnlyList<string> violations = Violations($"var x = 1;\n{call}\n");

		// Assert
		violations.Should().ContainSingle().Which.Should().StartWith($"{Source}:2: ");
	}

	[Theory]
	[InlineData("File.SetUnixFileMode(tool, UnixFileMode.None);")]
	[InlineData("File.SetUnixFileMode(tool, UnixFileMode.UserRead | UnixFileMode.UserWrite);")]
	[InlineData("File.SetUnixFileMode(tool, (UnixFileMode.UserRead | UnixFileMode.GroupRead) | UnixFileMode.OtherRead);")]
	[InlineData("// File.SetUnixFileMode(tool, UnixFileMode.UserExecute);")]
	[InlineData("Executables.Write(tool, \"#!/bin/sh\\n\");")]
	public void FindViolations_NoExecuteBit_IsNotReported(string call)
	{
		// Act
		IReadOnlyList<string> violations = Violations($"{call}\n");

		// Assert
		violations.Should().BeEmpty();
	}

	[Fact]
	public void FindViolations_AnExemptCall_IsNotReported_ButTheSameFilesOtherTargetsAre()
	{
		// Arrange
		ExecutableWriteRule.Exemption folder = new(Source,"Path.Combine(root, \"a b\")", "a folder");
		string text = "File.SetUnixFileMode(Path.Combine(root,\n   \"a b\"), UnixFileMode.UserExecute);\n"
			+ "File.SetUnixFileMode(tool, UnixFileMode.UserExecute);\n";

		// Act
		IReadOnlyList<string> violations = Violations(text, folder);

		// Assert
		violations.Should().ContainSingle().Which.Should().StartWith($"{Source}:3: SetUnixFileMode(tool, ");
	}

	[Fact]
	public void FindViolations_AnExemptionForAnotherFile_DoesNotExemptTheCall()
	{
		// Act
		IReadOnlyList<string> violations = Violations(WriteThenRun, new ExecutableWriteRule.Exemption("tests/Other.cs", "hook", "elsewhere"));

		// Assert
		violations.Should().HaveCount(2);
		violations[0].Should().StartWith($"{Source}:3: ");
		violations[1].Should().Be("tests/Other.cs: the exemption for hook matches no call; remove it");
	}

	[Fact]
	public void FindViolations_TheRulesOwnFiles_AreSkipped()
	{
		// Act
		IReadOnlyList<string> violations = ExecutableWriteRule.FindViolations(
			ExecutableWriteRule.Skipped.Select(path => (path, WriteThenRun)), []);

		// Assert
		violations.Should().BeEmpty();
	}
}
