// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     WindowsPathTests.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

using System.Diagnostics;

using Architecture.Tests.Rules;

namespace Architecture.Tests;

// Git for Windows, and a checkout on any case-insensitive filesystem (macOS by default), must be able to hold every
// tracked path. A path that can't exist there fails the clone, so every path git tracks is checked, .squad/ and
// fixtures included, with no exemptions. A case needs a path no checkout can hold? Track it under a plain name and let
// the case's setup.sh rename it in the run's folder.
public class WindowsPathTests
{
	private static readonly string RepositoryRoot = ProjectReferenceRule.FindRepositoryRoot();

	[Fact]
	public void TrackedPaths_EveryPath_CanBeCheckedOutOnWindows()
	{
		// Arrange
		string[] tracked = TrackedPaths();

		// Act
		IReadOnlyList<string> violations = WindowsPathRule.FindViolations(tracked);

		// Assert
		tracked.Should().NotBeEmpty("git ls-files must list the repository's files");
		violations.Should().BeEmpty("Git for Windows and a case-insensitive filesystem must be able to check out every tracked path");
	}

	private static string[] TrackedPaths()
	{
		ProcessStartInfo start = new("git", ["-C", RepositoryRoot, "ls-files", "-z"])
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			StandardOutputEncoding = System.Text.Encoding.UTF8,
		};
		using Process git = Process.Start(start) ?? throw new InvalidOperationException("git did not start");
		Task<string> error = git.StandardError.ReadToEndAsync();
		string output = git.StandardOutput.ReadToEnd();
		git.WaitForExit();
		git.ExitCode.Should().Be(0, $"git ls-files must succeed: {error.Result}");

		return output.Split('\0', StringSplitOptions.RemoveEmptyEntries);
	}
}
