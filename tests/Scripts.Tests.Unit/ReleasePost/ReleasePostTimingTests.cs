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

	// RepoLinks reads the Commits section too, and a commit subject has no length bound. Each link's "]" has to find the "[" it pairs with,
	// to tell an image: with no "[" before it ("](x " repeated), or many, nested or not, that has to stay one pass over the paragraph.
	public static readonly TheoryData<int> LinkShapeIndexes = [0, 1, 2, 3];
	static readonly Func<int, string>[] LinkShapes =
	[
		n => string.Concat(Enumerable.Repeat("](x ", n)),
		n => new string('[', n) + string.Concat(Enumerable.Repeat("](x)", n)),
		n => string.Concat(Enumerable.Repeat("![a](x) ", n)),
		n => string.Concat(Enumerable.Repeat("\\[", n)) + string.Concat(Enumerable.Repeat("](x ", n)),
	];

	[Theory]
	[MemberData(nameof(LinkShapeIndexes))]
	public void RepoLinks_ManyLinkClosersInOneParagraph_StaysLinear(int shape) =>
		AssertLinear(LinkShapes[shape], text => ReleasePost.RepoLinks(text, Path.GetTempPath(), "https://github.com/o/r"));
}
