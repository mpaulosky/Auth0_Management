using System.Diagnostics;

namespace Baseline.Tests;

// ReleasePost's two tests that time the scanning: one by nesting depth and length, and one of the code finding.
// They measure wall-clock time, so they run alone, after the parallel tests: beside them, the suite's other tests (and their
// garbage collections, which pause every thread) stretch one run of a pair and not the other, and a linear scan read as quadratic.
// The collection is the suite's one for wall-clock tests: CheckCentralPinsTimingTests and PostClaudeReviewTimingTests join it too.
[CollectionDefinition(nameof(ReleasePostTimingTests), DisableParallelization = true)]
public sealed class ReleasePostTimingCollection;

[Collection(nameof(ReleasePostTimingTests))]
public sealed class ReleasePostTimingTests
{
	// Time the same shape at two sizes; a quadratic scan takes ~16x longer at 4x the size (measured before the fix), a linear one ~4x.
	// The best of five runs keeps scheduling noise out, and the 10x bound leaves plenty of slack.
	static void AssertLinear(Func<int, string> shape, Action<string> scan)
	{
		double Best(int n)
		{
			var text = shape(n);
			List<double> runs = [];
			for (var i = 0; i < 5; i++)
			{
				var start = Stopwatch.GetTimestamp();
				scan(text);
				runs.Add(Stopwatch.GetElapsedTime(start).TotalSeconds);
			}
			return runs.Min();
		}

		double small = Best(2_000), large = Best(8_000);
		Assert.True(large < Math.Max(small, 0.001) * 10, $"{large} >= {Math.Max(small, 0.001) * 10}");
	}

	[Theory]
	[MemberData(nameof(ReleasePostTests.SectionShapeIndexes), MemberType = typeof(ReleasePostTests))]
	public void NestHeadings_DeepNestingAndLength_StaysLinear(int shape) =>
		AssertLinear(ReleasePostTests.Shapes[shape], text => ReleasePost.NestHeadings(text));

	[Theory]
	[MemberData(nameof(ReleasePostTests.CodeFindingShapeIndexes), MemberType = typeof(ReleasePostTests))]
	public void SanitizeAndRebase_FindingCode_StaysLinear(int shape) =>
		AssertLinear(ReleasePostTests.CodeFindingShapes[shape], text =>
		{
			ReleasePost.SanitizeMarkdown(text);
			ReleasePost.RebaseReadmeLinks(text);
		});
}
