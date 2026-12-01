namespace Workflows.Tests.Support;

// StepOutputs reads GITHUB_OUTPUT as the runner does: name=value lines and name<<DELIMITER blocks.
public class StepOutputsTests
{
	[Fact]
	public void Parse_ValuesAndHeredocs_AreReadInOrder()
	{
		var outputs = StepOutputs.Parse("a=1\nb<<EOF_0123\nline one\n\nline=three\nEOF_0123\n\nc=x=y\n");

		Assert.Equal(["a", "b", "c"], outputs.Keys);
		Assert.Equal("1", outputs["a"]);
		Assert.Equal("line one\n\nline=three", outputs["b"]);
		Assert.Equal("x=y", outputs["c"]);
	}

	[Fact]
	public void Parse_AnEmptyHeredoc_IsAnEmptyValue() =>
		Assert.Equal("", StepOutputs.Parse("notes<<EOF_1\nEOF_1\n")["notes"]);

	[Fact]
	public void Parse_AHeredocThatNeverEnds_FailsTheTest() =>
		Assert.ThrowsAny<Exception>(() => StepOutputs.Parse("notes<<EOF_1\nvalue\n"));

	[Fact]
	public void Parse_ALineThatIsNoOutput_FailsTheTest() =>
		Assert.ThrowsAny<Exception>(() => StepOutputs.Parse("just text\n"));
}
