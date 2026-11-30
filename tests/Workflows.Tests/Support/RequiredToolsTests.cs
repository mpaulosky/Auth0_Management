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

	[Fact]
	public void Run_AMissingTool_FailsTheSameWay()
	{
		var failure = Record.Exception(() => Processes.Run("jq", ["--version"], new Dictionary<string, string> { ["PATH"] = "/nonexistent/workflows-tests" }));

		Assert.NotNull(failure);
		Assert.Contains("jq ", failure.Message, StringComparison.Ordinal);
		Assert.Contains("install", failure.Message, StringComparison.OrdinalIgnoreCase);
	}
}
