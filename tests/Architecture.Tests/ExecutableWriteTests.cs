// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     ExecutableWriteTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

using Architecture.Tests.Rules;

namespace Architecture.Tests;

// No test makes an executable in the test host and then runs it, or has git or a script run it (#283): a process the host forks for a
// parallel test holds the write handle until its exec, and the start fails with ETXTBSY (#280). ExecutableWriteRule says which calls
// may make one; each test file under tests/ is read from disk, so a new file is checked before it is staged.
public class ExecutableWriteTests
{
	private static readonly string RepositoryRoot = ProjectReferenceRule.FindRepositoryRoot();

	[Fact]
	public void TestFiles_NoTestHost_WritesAnExecutable()
	{
		// Arrange
		List<(string Path, string Text)> files = TestFiles();

		// Act
		IReadOnlyList<string> violations = ExecutableWriteRule.FindViolations(files, ExecutableWriteRule.Exemptions);

		// Assert
		files.Should().Contain(file => file.Path == "tests/Workflows.Tests/Support/StepsTests.cs", "tests/ must be read");
		violations.Should().BeEmpty("a test makes an executable through Executables.Write or links a checked-in file");
	}

	[Fact]
	public void TestFiles_AWriteThenRunPutBack_IsReported()
	{
		// Arrange: StepsTests' hook as it was before #283.
		List<(string Path, string Text)> files = TestFiles();
		int steps = files.FindIndex(file => file.Path == "tests/Workflows.Tests/Support/StepsTests.cs");
		files[steps] = (files[steps].Path, files[steps].Text
			+ "\nFile.SetUnixFileMode(hook, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);\n");

		// Act
		IReadOnlyList<string> violations = ExecutableWriteRule.FindViolations(files, ExecutableWriteRule.Exemptions);

		// Assert
		violations.Should().ContainSingle().Which.Should().StartWith("tests/Workflows.Tests/Support/StepsTests.cs:");
	}

	// The scan reaches every test project: each folder under tests/ with a project file gives it at least one file.
	[Fact]
	public void TestFiles_ReachEveryTestProject()
	{
		// Arrange
		string tests = Path.Combine(RepositoryRoot, "tests");
		List<string> projects = Directory.EnumerateFiles(tests, "*.csproj", SearchOption.AllDirectories)
			.Select(file => Path.GetRelativePath(RepositoryRoot, Path.GetDirectoryName(file)!).Replace('\\', '/') + "/")
			.Where(folder => !folder.Split('/').Any(part => part is "bin" or "obj" or "node_modules"))
			.ToList();

		// Act
		List<(string Path, string Text)> files = TestFiles();

		// Assert
		projects.Should().NotBeEmpty();
		projects.Should().OnlyContain(folder => files.Any(file => file.Path.StartsWith(folder, StringComparison.Ordinal)),
			"the rule must read every test project's files");
	}

	// Every .cs file under tests/ but build output, by its path from the root with / between folders.
	private static List<(string Path, string Text)> TestFiles()
	{
		string tests = Path.Combine(RepositoryRoot, "tests");
		return Directory.EnumerateFiles(tests, "*.cs", SearchOption.AllDirectories)
			.Select(file => Path.GetRelativePath(RepositoryRoot, file).Replace('\\', '/'))
			.Where(path => !path.Split('/').Any(part => part is "bin" or "obj" or "node_modules"))
			.Order(StringComparer.Ordinal)
			.Select(path => (path, File.ReadAllText(Path.Combine(RepositoryRoot, path))))
			.ToList();
	}
}
