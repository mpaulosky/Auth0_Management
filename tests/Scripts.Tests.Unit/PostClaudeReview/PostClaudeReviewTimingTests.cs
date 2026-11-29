using System.Diagnostics;

using static Baseline.PostReview.Tests.PostClaudeReviewTests;

namespace Baseline.PostReview.Tests;

// PostClaudeReviewTests' three tests that hold the script to a wall-clock limit: vetting and defusing long suggestion bodies, redacting
// long text, and redacting a path past the limit. They run alone, in ReleasePostTimingTests' collection, after the parallel tests: beside
// them, the suite's other tests (and their garbage collections, which pause every thread) can stretch one run past its limit on a loaded
// machine.
[Collection(nameof(Baseline.Tests.ReleasePostTimingTests))]
public sealed class PostClaudeReviewTimingTests
{
	public static TheoryData<string> LongSuggestionBodies => new(
			"```suggestion\n" + new string('a', 200_000),
			new string('`', 200_000),
			new string('~', 200_000),
			new string('`', 100_000) + new string(' ', 100_000),
			new string('~', 100_000) + new string('\t', 100_000),
			"```" + new string(' ', 200_000));

	[Theory]
	[MemberData(nameof(LongSuggestionBodies))]
	public void VetAndDefuseSuggestions_LongInput_TakesLinearTime(string body)
	{
		var clock = Stopwatch.StartNew();
		PostClaudeReview.VetSuggestions(body);
		PostClaudeReview.DefuseSuggestions(body);

		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(2), $"took {clock.Elapsed}");
	}

	public static TheoryData<string> LongRedactionInput => new(
			Repeat("eyJ", 70_000),
			Repeat("ghp_1_eyJ", 25_000),
			Repeat("eyJ", 40_000) + "." + Repeat("eyJ", 40_000),
			Repeat("x-", 100_000) + "eyJ",
			Repeat(Repeat("eyJ", 42) + "a" + ".", 1_500), // many runs just under MaxTokenRun, each full of eyJ
			Repeat(Repeat("ghp_1_eyJ", 14) + ".", 1_500),
			Repeat("a.", 100_000));

	[Theory]
	[MemberData(nameof(LongRedactionInput))]
	public void RedactCredentials_LongInput_TakesLinearTime(string text)
	{
		var clock = Stopwatch.StartNew();
		PostClaudeReview.RedactCredentials(text);

		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(3), $"took {clock.Elapsed}");
	}

	[Fact]
	public void Redact_PathPastTheLimit_GetsTheFullRule()
	{
		var clock = Stopwatch.StartNew();
		var (_, findings, _) = PostClaudeReview.Redact(new Report(Summary: "s"), [new Finding("x/" + Repeat("eyJ", 70_000), 3, "b", null)]);

		Assert.Equal("x/[redacted]", findings[0].Path);
		Assert.True(clock.Elapsed < TimeSpan.FromSeconds(3), $"took {clock.Elapsed}");
	}
}
