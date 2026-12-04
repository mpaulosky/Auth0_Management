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

	private const string HookMode = "UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute";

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
	[InlineData("Action<string, UnixFileMode> set = File.SetUnixFileMode; set(tool, mode);")]
	[InlineData("Apply(File.SetUnixFileMode);")]
	[InlineData("Apply(File.SetUnixFileMode\t);")]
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
		ExecutableWriteRule.Exemption folder = new(Source, "Path.Combine(root, \"a b\")", "UnixFileMode.UserExecute", "a folder");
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
		IReadOnlyList<string> violations =
			Violations(WriteThenRun, new ExecutableWriteRule.Exemption("tests/Other.cs", "hook", HookMode, "elsewhere"));

		// Assert
		violations.Should().HaveCount(2);
		violations[0].Should().StartWith($"{Source}:3: ");
		violations[1].Should().Be($"tests/Other.cs: the exemption for hook with {HookMode} matches no call; remove it");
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

	// A line break is \n, \r\n, a lone \r, or U+0085, U+2028 or U+2029, which end a // comment in C# too: a comment ends at each, and
	// the line a call is reported on counts each once.
	[Theory]
	[InlineData("// a\nb\nFile.SetUnixFileMode(tool, mode);")]
	[InlineData("// a\r\nb\r\nFile.SetUnixFileMode(tool, mode);")]
	[InlineData("// a\rb\rFile.SetUnixFileMode(tool, mode);")]
	[InlineData("// a\u0085b\u0085File.SetUnixFileMode(tool, mode);")]
	[InlineData("// a\u2028b\u2028File.SetUnixFileMode(tool, mode);")]
	[InlineData("// a\u2029b\u2029File.SetUnixFileMode(tool, mode);")]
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
		ExecutableWriteRule.Exemption hook = new(Source, "hook", HookMode, "listed twice");

		// Act
		IReadOnlyList<string> violations = Violations(WriteThenRun, hook, hook);

		// Assert
		violations.Should().ContainSingle().Which.Should().Be($"{Source}: the exemption for hook with {HookMode} is listed more than once; remove one");
	}

	// An exemption is its file and target: the same pair with another reason is still listed twice.
	[Fact]
	public void FindViolations_AnExemptionListedTwiceWithTwoReasons_IsReported()
	{
		// Act
		IReadOnlyList<string> violations = Violations(WriteThenRun, new(Source, "hook", HookMode, "one"),
			new(Source, "hook", HookMode, "two"));

		// Assert
		violations.Should().ContainSingle().Which.Should().Be($"{Source}: the exemption for hook with {HookMode} is listed more than once; remove one");
	}

	[Fact]
	public void FindViolations_AnUnusedExemptionListedTwice_IsReportedOnceAsEach()
	{
		// Arrange
		ExecutableWriteRule.Exemption gone = new(Source, "gone", HookMode, "listed twice");

		// Act
		IReadOnlyList<string> violations = Violations("var x = 1;\n", gone, gone);

		// Assert
		violations.Should().Equal(
			$"{Source}: the exemption for gone with {HookMode} is listed more than once; remove one",
			$"{Source}: the exemption for gone with {HookMode} matches no call; remove it");
	}

	// An exemption is its file, target and mode (R12): a call on an exempt target that gives it another mode, as a write-then-run of a
	// file that shares a folder's name would, is still reported.
	[Fact]
	public void FindViolations_AnExemptTargetGivenAnotherMode_IsReported()
	{
		// Arrange
		ExecutableWriteRule.Exemption locked = new(Source, "locked", "UnixFileMode.UserRead | UnixFileMode.UserExecute", "a folder");
		string text = "File.SetUnixFileMode(locked, UnixFileMode.UserRead |\n   UnixFileMode.UserExecute);\n"
			+ "File.SetUnixFileMode(locked, Executables.Rwx);\n";

		// Act
		IReadOnlyList<string> violations = Violations(text, locked);

		// Assert
		violations.Should().ContainSingle().Which.Should().StartWith($"{Source}:3: SetUnixFileMode(locked, Executables.Rwx)");
	}

	// The same target with two modes takes two exemptions, which aren't the same one listed twice.
	[Fact]
	public void FindViolations_OneTargetWithTwoModes_TakesAnExemptionForEach()
	{
		// Arrange
		string text = "File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserExecute);\n"
			+ $"File.SetUnixFileMode(locked, {HookMode});\n";

		// Act
		IReadOnlyList<string> violations = Violations(text,
			new(Source, "locked", "UnixFileMode.UserRead | UnixFileMode.UserExecute", "a folder the step can't write to"),
			new(Source, "locked", HookMode, "a folder, made writable again"));

		// Assert
		violations.Should().BeEmpty();
	}

	// Each mode's exemption must match a call of its own: another mode's call on the same target doesn't keep it.
	[Fact]
	public void FindViolations_AnExemptionForAModeTheTargetNoLongerGets_IsReported()
	{
		// Act
		IReadOnlyList<string> violations = Violations($"File.SetUnixFileMode(locked, {HookMode});\n",
			new(Source, "locked", "UnixFileMode.UserRead | UnixFileMode.UserExecute", "a folder the step can't write to"),
			new(Source, "locked", HookMode, "a folder, made writable again"));

		// Assert
		violations.Should().ContainSingle().Which.Should()
			.Be($"{Source}: the exemption for locked with UnixFileMode.UserRead | UnixFileMode.UserExecute matches no call; remove it");
	}

	// The same, with the unused mode's exemption listed second, after the one its target's call uses.
	[Fact]
	public void FindViolations_AnExemptionForAModeTheTargetNoLongerGets_ListedSecond_IsReported()
	{
		// Act
		IReadOnlyList<string> violations = Violations($"File.SetUnixFileMode(locked, {HookMode});\n",
			new(Source, "locked", HookMode, "a folder, made writable again"),
			new(Source, "locked", "UnixFileMode.UserRead | UnixFileMode.UserExecute", "a folder the step can't write to"));

		// Assert
		violations.Should().ContainSingle().Which.Should()
			.Be($"{Source}: the exemption for locked with UnixFileMode.UserRead | UnixFileMode.UserExecute matches no call; remove it");
	}

	// Only a File.SetUnixFileMode call with two arguments can be exempted: a UnixCreateMode or a UnixFileMode setter is reported
	// whatever the list holds, and the exemption that names it matches no call.
	[Theory]
	[InlineData("new FileStreamOptions { UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserExecute };", "UnixCreateMode")]
	[InlineData("info.UnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserExecute;", "info")]
	public void FindViolations_AnExemptionForACreateModeOrASetter_ExemptsNothing(string call, string target)
	{
		// Act
		IReadOnlyList<string> violations = Violations($"{call}\n",
			new ExecutableWriteRule.Exemption(Source, target, "UnixFileMode.UserRead | UnixFileMode.UserExecute", "can't be exempted"));

		// Assert
		violations.Should().HaveCount(2);
		violations[0].Should().StartWith($"{Source}:1: ");
		violations[1].Should().Be(
			$"{Source}: the exemption for {target} with UnixFileMode.UserRead | UnixFileMode.UserExecute matches no call; remove it");
	}

	// Skipped is the rule's own three files and nothing else: any other file there would go unread.
	[Fact]
	public void Skipped_IsTheRulesOwnFiles()
	{
		// Assert
		ExecutableWriteRule.Skipped.Should().BeEquivalentTo(
			"tests/Architecture.Tests/Rules/ExecutableWriteRule.cs",
			"tests/Architecture.Tests/Rules/ExecutableWriteRuleTests.cs",
			"tests/Architecture.Tests/ExecutableWriteTests.cs");
	}

	// A method group can't be exempted: the mode it will be called with isn't in the text.
	[Fact]
	public void FindViolations_AMethodGroup_IsShownAsOne_AndNoExemptionCoversIt()
	{
		// Act
		IReadOnlyList<string> violations = Violations("Apply(File.SetUnixFileMode);\n",
			new ExecutableWriteRule.Exemption(Source, "SetUnixFileMode", "SetUnixFileMode", "can't be exempted"));

		// Assert
		violations.Should().HaveCount(2);
		violations[0].Should().StartWith($"{Source}:1: SetUnixFileMode, a method group, may make an executable");
		violations[1].Should().EndWith("matches no call; remove it");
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
