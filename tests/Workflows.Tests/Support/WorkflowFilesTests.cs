namespace Workflows.Tests.Support;

// Tests find a step by its id: or name:, in whichever job holds it, and take its run: text and env:.
public class WorkflowFilesTests
{
	[Fact]
	public void Step_ByName_ReturnsItsRunAndEnv()
	{
		var step = WorkflowFiles.Step("release.yml", "Open or update the blog PR");

		Assert.Equal("release.yml", step.Workflow);
		Assert.Equal("Open or update the blog PR", step.Name);
		Assert.Contains("gh pr create", step.Run, StringComparison.Ordinal);
		Assert.Equal("${{ secrets.GITHUB_TOKEN }}", step.Env["JOB_TOKEN"]);
	}

	[Fact]
	public void Step_ById_ReturnsTheStepWithThatId()
	{
		var step = WorkflowFiles.Step("claude-review.yml", "diff");

		Assert.Equal("diff", step.Id);
		Assert.Contains("claude-review/pr.diff", step.Run, StringComparison.Ordinal);
	}

	[Fact]
	public void Step_NoneByThatIdOrName_FailsNamingIt()
	{
		var failure = Record.Exception(() => WorkflowFiles.Step("release.yml", "No such step"));

		Assert.NotNull(failure);
		Assert.IsNotType<NotImplementedException>(failure);
		Assert.Contains("No such step", failure.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void Parse_AnEmptyDocument_IsNull() => Assert.Null(WorkflowFiles.Parse(""));
}
