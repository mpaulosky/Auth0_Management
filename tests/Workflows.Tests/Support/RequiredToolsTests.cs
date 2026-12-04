namespace Workflows.Tests.Support;

// A tool the tests need is required: when it's missing the test fails, naming it and how to install it, and nothing is skipped.
public class RequiredToolsTests
{
	[Fact]
	public void Require_AToolOnPath_ReturnsItsFullPath()
	{
		var bash = RequiredTools.Require("bash");

		Assert.True(System.IO.Path.IsPathFullyQualified(bash), bash);
		Assert.Equal("bash", System.IO.Path.GetFileName(bash));
		Assert.True(File.Exists(bash), bash);
	}

	// A file named for the tool, earlier on PATH, that can't be executed: the shell passes it by, and so does Require.
	[Theory]
	[InlineData("bash")]
	[InlineData("git")]
	public void Require_ANonExecutableFileEarlierOnPath_IsPassedBy(string tool)
	{
		using var folder = new TempFolder();
		var shadow = folder.File(tool);
		File.WriteAllText(shadow, "#!/bin/sh\nexit 1\n");
		File.SetUnixFileMode(shadow, UnixFileMode.UserRead | UnixFileMode.UserWrite);
		var path = folder.Path + System.IO.Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");

		var found = RequiredTools.Require(tool, path);

		Assert.NotEqual(shadow, found);
		Assert.Equal(RequiredTools.Require(tool), found);
	}

	[Fact]
	public void Require_OnlyNonExecutableFilesOnPath_FailsNamingItAndHowToInstallIt()
	{
		using var folder = new TempFolder();
		var shadow = folder.File("jq");
		File.WriteAllText(shadow, "");
		File.SetUnixFileMode(shadow, UnixFileMode.UserRead | UnixFileMode.UserWrite);

		var failure = Record.Exception(() => RequiredTools.Require("jq", folder.Path));

		Assert.NotNull(failure);
		Assert.Contains("jq ", failure.Message, StringComparison.Ordinal);
		Assert.Contains("install", failure.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Theory]
	[InlineData("python3")]
	[InlineData("jq")]
	[InlineData("shfmt")]
	[InlineData("git")]
	[InlineData("bash")]
	public void Require_AMissingTool_FailsNamingItAndHowToInstallIt(string tool)
	{
		var failure = Record.Exception(() => RequiredTools.Require(tool, "/nonexistent/workflows-tests"));

		Assert.NotNull(failure);
		Assert.IsNotType<NotImplementedException>(failure);
		Assert.Contains($"{tool} ", failure.Message, StringComparison.Ordinal);
		Assert.Contains("install", failure.Message, StringComparison.OrdinalIgnoreCase);
	}

	// The tools only some suites need say how to get them, not just that they're missing: markdownlint-cli2 is the version package.json
	// pins, which pnpm install puts in node_modules/.bin.
	[Theory]
	[InlineData("markdownlint-cli2", "pnpm install")]
	[InlineData("openssl", "apt-get install openssl")]
	[InlineData("perl", "apt-get install perl")]
	[InlineData("install", "apt-get install coreutils")]
	public void Require_AMissingTool_NamesItsOwnInstall(string tool, string install)
	{
		var failure = Record.Exception(() => RequiredTools.Require(tool, "/nonexistent/workflows-tests"));

		Assert.NotNull(failure);
		Assert.Contains($"{tool} is required", failure.Message, StringComparison.Ordinal);
		Assert.Contains(install, failure.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_AMissingTool_FailsTheSameWay()
	{
		var failure = Record.Exception(() => Processes.Run("jq", ["--version"], new Dictionary<string, string> { ["PATH"] = "/nonexistent/workflows-tests" }));

		Assert.NotNull(failure);
		Assert.Contains("jq ", failure.Message, StringComparison.Ordinal);
		Assert.Contains("install", failure.Message, StringComparison.OrdinalIgnoreCase);
	}
}
