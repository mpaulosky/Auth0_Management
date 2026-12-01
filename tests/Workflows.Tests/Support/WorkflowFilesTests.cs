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

	// The structure checks compare values as a YAML reader types them (the YAML 1.2 core schema), so 5 isn't "5", false isn't
	// "false" and ~ is nothing. A quoted or block scalar is always a string, and so is one tagged !!str, whatever it reads as.
	[Theory]
	[InlineData("a: 5", "{\"a\":5}")]
	[InlineData("a: -12", "{\"a\":-12}")]
	[InlineData("a: \"5\"", "{\"a\":\"5\"}")]
	[InlineData("a: '5'", "{\"a\":\"5\"}")]
	[InlineData("a: false", "{\"a\":false}")]
	[InlineData("a: True", "{\"a\":true}")]
	[InlineData("a: \"false\"", "{\"a\":\"false\"}")]
	[InlineData("a: ~", "{\"a\":null}")]
	[InlineData("a: null", "{\"a\":null}")]
	[InlineData("a:", "{\"a\":null}")]
	[InlineData("a: ''", "{\"a\":\"\"}")]
	[InlineData("a: 1.5", "{\"a\":1.5}")]
	[InlineData("a: !!str 5", "{\"a\":\"5\"}")]
	[InlineData("a: !!str false", "{\"a\":\"false\"}")]
	[InlineData("a: !!str ~", "{\"a\":\"~\"}")]
	[InlineData("a: !!str", "{\"a\":\"\"}")]
	[InlineData("a: !!str \"5\"", "{\"a\":\"5\"}")]
	[InlineData("a: v1.5", "{\"a\":\"v1.5\"}")]
	[InlineData("a: [x, 2]", "{\"a\":[\"x\",2]}")]
	[InlineData("a: {}", "{\"a\":{}}")]
	[InlineData("on: push", "{\"on\":\"push\"}")]
	[InlineData("a: |\n  x\n  y\n", "{\"a\":\"x\\ny\\n\"}")]
	public void ToJson_AScalar_IsTypedAsAYamlReaderTypesIt(string yaml, string json) =>
		Assert.Equal(json, WorkflowFiles.ToJson(WorkflowFiles.Parse(yaml))!.ToJsonString());

	[Fact]
	public void ToJson_AnEmptyDocument_IsNull() => Assert.Null(WorkflowFiles.ToJson(WorkflowFiles.Parse("")));

	[Fact]
	public void ToJson_AnAlias_IsACopyOfWhatItNames()
	{
		var json = WorkflowFiles.ToJson(WorkflowFiles.Parse("a: &x {b: 1}\nc: *x\n"))!;

		Assert.Equal("{\"a\":{\"b\":1},\"c\":{\"b\":1}}", json.ToJsonString());
	}

	[Fact]
	public void Json_AWorkflow_HoldsItsJobsAndSteps()
	{
		var workflow = WorkflowFiles.Json("lint-actions.yml");

		Assert.NotEmpty(workflow["jobs"]!["actionlint"]!["steps"]!.AsArray());
	}

	// What `not step.get(key)` reads as unset in the pytest suites: missing, null, false, 0, an empty string, map or list.
	[Theory]
	[InlineData("false", false)]
	[InlineData("0", false)]
	[InlineData("''", false)]
	[InlineData("{}", false)]
	[InlineData("[]", false)]
	[InlineData("~", false)]
	[InlineData("true", true)]
	[InlineData("1", true)]
	[InlineData("'false'", true)]
	[InlineData("'${{ inputs.x }}'", true)]
	[InlineData("[x]", true)]
	public void Truthy_AValue_IsSetUnlessItIsEmptyFalseOrZero(string yaml, bool expected) =>
		Assert.Equal(expected, WorkflowFiles.Truthy(WorkflowFiles.ToJson(WorkflowFiles.Parse($"a: {yaml}"))!["a"]));

	[Fact]
	public void Truthy_AMissingValue_IsUnset() => Assert.False(WorkflowFiles.Truthy(null));

	// What the pytest suites' str(step.get(key, "")) searched: a string as it is, a missing or null value as nothing, anything else
	// as its JSON, so a run: or uses: that isn't text can't match by accident.
	[Theory]
	[InlineData("'bash x.sh'", "bash x.sh")]
	[InlineData("~", "")]
	[InlineData("5", "5")]
	[InlineData("false", "false")]
	[InlineData("[a]", "[\"a\"]")]
	public void Text_AValue_IsItsStringOrItsJson(string yaml, string expected) =>
		Assert.Equal(expected, WorkflowFiles.Text(WorkflowFiles.ToJson(WorkflowFiles.Parse($"a: {yaml}"))!["a"]));

	[Fact]
	public void Text_AMissingValue_IsEmpty() => Assert.Equal("", WorkflowFiles.Text(null));
}
