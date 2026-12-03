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
	private const string Source = "tests/Workflows.Tests/Support/StepsTests.cs";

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
	[InlineData("var u = \"https://x\"; File.SetUnixFileMode(tool, UnixFileMode.UserExecute);")]
	[InlineData("File.SetUnixFileMode(tool, mode); // set it")]
	[InlineData("/* note */ File.SetUnixFileMode(tool, UnixFileMode.UserExecute);")]
	[InlineData("File.SetUnixFileMode(tool);")]
	[InlineData("File.SetUnixFileMode(path: tool, mode: UnixFileMode.UserRead);")]
	[InlineData("File.SetUnixFileMode(\"a)b\", UnixFileMode.UserExecute);")]
	[InlineData("new FileInfo(tool).UnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserExecute;")]
	[InlineData("info.UnixFileMode=mode;")]
	[InlineData("var info = new FileInfo(tool) { UnixFileMode = UnixFileMode.UserExecute };")]
	[InlineData("var x = new X { A = 1, UnixFileMode = UnixFileMode.UserExecute };")]
	[InlineData("info.UnixFileMode = (UnixFileMode.UserRead) | UnixFileMode.UserExecute;")]
	[InlineData("info.UnixFileMode |= UnixFileMode.UserExecute;")]
	[InlineData("info.UnixFileMode ^= UnixFileMode.GroupExecute;")]
	[InlineData("info.UnixFileMode|=mode;")]
	[InlineData("info.UnixFileMode += 64;")]
	[InlineData("info.UnixFileMode -= 1;")]
	[InlineData("info.UnixFileMode ??= mode;")]
	[InlineData("info.UnixFileMode <<= 6;")]
	[InlineData("info.UnixFileMode >>>= 1;")]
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
	[InlineData("File.SetUnixFileMode(tool, UnixFileMode.GroupWrite | UnixFileMode.OtherWrite);")]
	[InlineData("// File.SetUnixFileMode(tool, UnixFileMode.UserExecute);")]
	[InlineData("\t\t/// File.SetUnixFileMode(tool, UnixFileMode.UserExecute);")]
	[InlineData("var mode = File.GetUnixFileMode(tool);")]
	[InlineData("new FileInfo(tool).UnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;")]
	[InlineData("if (info.UnixFileMode == UnixFileMode.None) return;")]
	[InlineData("UnixFileMode Mode(X x) => x.UnixFileMode => UnixFileMode.UserExecute;")]
	[InlineData("info.UnixFileMode &= UnixFileMode.UserExecute;")]
	[InlineData("if (info.UnixFileMode != UnixFileMode.UserExecute) return;")]
	[InlineData("if (info.UnixFileMode >= UnixFileMode.UserExecute) return;")]
	[InlineData("if (info.UnixFileMode <= UnixFileMode.UserExecute) return;")]
	[InlineData("info.UnixFileMode |= UnixFileMode.UserRead;")]
	[InlineData("var info = new FileInfo(tool) { UnixFileMode = UnixFileMode.UserRead } ?? Fallback(UnixFileMode.UserExecute);")]
	[InlineData("var x = new X { UnixFileMode = UnixFileMode.UserRead, Other = (UnixFileMode.UserExecute) };")]
	[InlineData("Set((info.UnixFileMode = UnixFileMode.UserRead)) ?? Fallback(UnixFileMode.UserExecute);")]
	[InlineData("var y = x[0, UnixFileMode = UnixFileMode.UserRead] | UnixFileMode.UserExecute;")]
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
		ExecutableWriteRule.Exemption folder = new(Source, "Path.Combine(root, \"a b\")", "a folder");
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

	// A line break is \n, \r\n or a lone \r: a comment ends at each, and the line a call is reported on counts each once.
	[Theory]
	[InlineData("// a\nb\nFile.SetUnixFileMode(tool, mode);")]
	[InlineData("// a\r\nb\r\nFile.SetUnixFileMode(tool, mode);")]
	[InlineData("// a\rb\rFile.SetUnixFileMode(tool, mode);")]
	public void FindViolations_EachLineBreak_EndsAComment_AndCountsAsALine(string text)
	{
		// Act
		IReadOnlyList<string> violations = Violations(text);

		// Assert
		violations.Should().ContainSingle().Which.Should().StartWith($"{Source}:3: ");
	}

	[Fact]
	public void FindViolations_AnExemptionListedTwice_IsReported()
	{
		// Arrange
		ExecutableWriteRule.Exemption hook = new(Source, "hook", "listed twice");

		// Act
		IReadOnlyList<string> violations = Violations(WriteThenRun, hook, hook);

		// Assert
		violations.Should().ContainSingle().Which.Should().Be($"{Source}: the exemption for hook is listed more than once; remove one");
	}

	// An exemption is its file and target: the same pair with another reason is still listed twice.
	[Fact]
	public void FindViolations_AnExemptionListedTwiceWithTwoReasons_IsReported()
	{
		// Act
		IReadOnlyList<string> violations = Violations(WriteThenRun, new(Source, "hook", "one"), new(Source, "hook", "two"));

		// Assert
		violations.Should().ContainSingle().Which.Should().Be($"{Source}: the exemption for hook is listed more than once; remove one");
	}

	[Fact]
	public void FindViolations_AnUnusedExemptionListedTwice_IsReportedOnceAsEach()
	{
		// Arrange
		ExecutableWriteRule.Exemption gone = new(Source, "gone", "listed twice");

		// Act
		IReadOnlyList<string> violations = Violations("var x = 1;\n", gone, gone);

		// Assert
		violations.Should().Equal(
			$"{Source}: the exemption for gone is listed more than once; remove one",
			$"{Source}: the exemption for gone matches no call; remove it");
	}

	[Fact]
	public void FindViolations_ASetter_IsShownWithItsOperatorAndValue()
	{
		// Act
		IReadOnlyList<string> violations = Violations("info.UnixFileMode |=\n\tUnixFileMode.UserExecute;\n");

		// Assert
		violations.Should().ContainSingle().Which.Should()
			.StartWith($"{Source}:1: UnixFileMode |= UnixFileMode.UserExecute may make an executable in the test host");
	}
}
