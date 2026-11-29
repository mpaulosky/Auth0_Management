namespace Scripts.Tests.Integration.Parity;

// The stderr matcher the cases rely on, held to what the Factory's bash runner (tests/parity/stderr.sh) accepts and refuses.
public class StderrPatternsTests
{
	[Theory]
	[InlineData("", 0)]
	[InlineData("a", 1)]
	[InlineData("a\n", 1)]
	[InlineData("a\n\nb", 3)]
	[InlineData("\n", 1)]
	public void Lines_Text_SplitsItAsMapfileDoes(string text, int count) =>
		Assert.Equal(count, StderrPatterns.Lines(text).Count);

	[Fact]
	public void Problems_EachLineMatchesItsPattern_ReturnsNone() =>
		Assert.Empty(StderrPatterns.Problems(["^usage: ", "error: .*--base"], "usage: x [-h]\nx: error: the following arguments are required: --base\n"));

	[Fact]
	public void Problems_ExtraLine_ReportsTheLineCount() =>
		Assert.StartsWith("2 stderr line(s), expected 1", Assert.Single(StderrPatterns.Problems(["^a$"], "a\nb\n")));

	[Fact]
	public void Problems_LineThatDoesNotMatch_NamesTheLineAndItsPattern() =>
		Assert.Equal("stderr line 1 'b' doesn't match '^a$'", Assert.Single(StderrPatterns.Problems(["^a$"], "b\n")));

	[Theory]
	[InlineData("usage: x\n")]
	[InlineData("usage: x\n  more\n  and more\n")]
	public void Problems_EllipsisLine_MatchesAnyNumberOfLines(string stderr) =>
		Assert.Empty(StderrPatterns.Problems(["^usage: ", StderrPatterns.AnyLines], stderr));

	[Fact]
	public void Problems_EllipsisBeforeALastPattern_BacktracksToFindIt() =>
		Assert.Empty(StderrPatterns.Problems(["^Traceback", StderrPatterns.AnyLines, "Error: boom$"], "Traceback\n  at a\n  Error: boom\n  at b\nError: boom\n"));

	[Fact]
	public void Problems_EllipsisWithAMissingLastPattern_ReportsTheMismatch() =>
		Assert.Single(StderrPatterns.Problems(["^Traceback", StderrPatterns.AnyLines, "Error: boom$"], "Traceback\n  at a\n"));
}
