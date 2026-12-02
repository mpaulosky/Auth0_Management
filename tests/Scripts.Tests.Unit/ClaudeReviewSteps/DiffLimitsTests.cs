using System.Globalization;
using System.Text.RegularExpressions;

using Baseline.ReviewSteps;

using YamlDotNet.RepresentationModel;

namespace Scripts.Tests.Unit.ClaudeReviewSteps;

// The diff step's limits in claude_review_steps.cs (#7 part C2): its defaults are the Python's constants, and --limits, the seam the
// Workflows tests set them through, is never on the workflow's command line.
public class DiffLimitsTests
{
	/// <summary>The run of claude-review.yml's review job's step with id diff.</summary>
	static string DiffRun()
	{
		var yaml = new YamlStream();
		using (var reader = new StringReader(Repo.Workflow("claude-review.yml")))
			yaml.Load(reader);
		var jobs = (YamlMappingNode)((YamlMappingNode)yaml.Documents[0].RootNode).Children[new YamlScalarNode("jobs")];
		var review = (YamlMappingNode)jobs.Children[new YamlScalarNode("review")];
		var step = Assert.Single(((YamlSequenceNode)review.Children[new YamlScalarNode("steps")]).Children.Cast<YamlMappingNode>(),
			step => step.Children.TryGetValue(new YamlScalarNode("id"), out var id) && ((YamlScalarNode)id).Value == "diff");
		return ((YamlScalarNode)step.Children[new YamlScalarNode("run")]).Value!;
	}

	[Fact]
	public void Defaults_AreTheDiffStepsPythonConstants()
	{
		var run = DiffRun();
		var constants = Regex.Matches(run, @"^\s*([A-Z_]+) = ([\d_]+)\b", RegexOptions.Multiline)
			.ToDictionary(match => match.Groups[1].Value, match => int.Parse(match.Groups[2].Value.Replace("_", "", StringComparison.Ordinal), CultureInfo.InvariantCulture), StringComparer.Ordinal);

		Assert.Equal(11, constants.Count);
		Assert.Equal(constants.Keys.Order(StringComparer.Ordinal), DiffLimits.Names.Order(StringComparer.Ordinal));
		Assert.All(constants, constant => Assert.True(constant.Value == DiffLimits.Default[constant.Key],
			$"{constant.Key}: the Python's is {constant.Value}, the C#'s {DiffLimits.Default[constant.Key]}"));
		Assert.Equal(DiffLimits.Default["MAX_PIECE_BYTES"], DiffLimits.Default.RelatedFileBytes);
		Assert.Equal(DiffLimits.Default["MAX_PIECE_BYTES"] / 4, DiffLimits.Default.LongLine);
	}

	[Fact]
	public void TheWorkflow_NeverPassesLimits()
	{
		// --limits is for the tests alone, as --call-timeout is: the workflow runs the step at its defaults.
		Assert.DoesNotContain("--limits", Repo.Workflow("claude-review.yml"), StringComparison.Ordinal);
		Assert.Contains("exec dotnet \"$steps\" diff\n", DiffRun(), StringComparison.Ordinal);
	}

	[Fact]
	public void Parse_SetsTheNamedLimits_AndDerivesTheRest()
	{
		var limits = DiffLimits.Parse("MAX_PIECE_BYTES=600,USERS_TIMEOUT=1");

		Assert.NotNull(limits);
		Assert.Equal(600, limits["MAX_PIECE_BYTES"]);
		Assert.Equal(1, limits["USERS_TIMEOUT"]);
		Assert.Equal(600, limits.RelatedFileBytes);
		Assert.Equal(150, limits.LongLine);
		Assert.All(DiffLimits.Names.Except(["MAX_PIECE_BYTES", "USERS_TIMEOUT"]), name => Assert.Equal(DiffLimits.Default[name], limits[name]));
	}

	[Theory]
	[InlineData("")]
	[InlineData("MAX_PIECE_BYTES")]
	[InlineData("MAX_PIECE_BYTES=")]
	[InlineData("MAX_PIECE_BYTES=-1")]
	[InlineData("MAX_PIECE_BYTES=1x")]
	[InlineData("MAX_PIECE_BYTES=1,")]
	[InlineData("MAX_RELATED_FILE_BYTES=1")]
	[InlineData("max_piece_bytes=1")]
	[InlineData("MAX_PIECE_BYTES=2147483648")]
	[InlineData("MAX_PIECE_BYTES=+5")]
	[InlineData("MAX_PIECE_BYTES= 5")]
	[InlineData("MAX_PIECE_BYTES=5 ")]
	[InlineData(" MAX_PIECE_BYTES=5")]
	[InlineData("MAX_PIECE_BYTES=1,NOPE=1")]
	[InlineData("NOPE=1,MAX_PIECE_BYTES=1")]
	[InlineData("MAX_PIECE_BYTES=1,MAX_PIECE_BYTES=2")]
	public void Parse_RefusesWhatIsntNameEqualsANumber(string spec) => Assert.Null(DiffLimits.Parse(spec));

	[Fact]
	public void Parse_EveryName_IsSetToItsOwnValue()
	{
		var spec = string.Join(',', DiffLimits.Names.Select((name, i) => $"{name}={(i + 1).ToString(CultureInfo.InvariantCulture)}"));

		var limits = DiffLimits.Parse(spec);

		Assert.NotNull(limits);
		Assert.Equal(Enumerable.Range(1, DiffLimits.Names.Length), DiffLimits.Names.Select(name => limits[name]));
	}

	// Each named limit the step reads is its own name's value: a property that read another name, or added to its value, fails here.
	[Fact]
	public void EachProperty_IsItsOwnNamesValue()
	{
		var spec = string.Join(',', DiffLimits.Names.Select((name, i) => $"{name}={((i + 1) * 100).ToString(CultureInfo.InvariantCulture)}"));
		var limits = DiffLimits.Parse(spec)!;
		int Of(string name) => limits[name];

		Assert.Equal(
			[Of("MAX_PIECE_BYTES"), Of("MAX_PIECE_LINES"), Of("MAX_READ_PIECES"), Of("MAX_READ_BYTES"), Of("MAX_BATCHES"),
				Of("MAX_CONTEXT_PIECES"), Of("MAX_CONTEXT_BYTES"), Of("MAX_TOTAL_BYTES"), Of("MAX_CHANGED_FILE_BYTES"),
				Of("MAX_CONTEXT_USERS"), Of("USERS_TIMEOUT"), Of("MAX_PIECE_BYTES"), Of("MAX_PIECE_BYTES") / 4],
			[limits.PieceBytes, limits.PieceLines, limits.ReadPieces, limits.ReadBytes, limits.Batches,
				limits.ContextPieces, limits.ContextBytes, limits.TotalBytes, limits.ChangedFileBytes,
				limits.ContextUsers, limits.UsersTimeout, limits.RelatedFileBytes, limits.LongLine]);
	}

	[Fact]
	public void Parse_TheLargestInt_IsALimit() =>
		Assert.Equal(int.MaxValue, DiffLimits.Parse("MAX_TOTAL_BYTES=2147483647")?["MAX_TOTAL_BYTES"]);

	[Fact]
	public void TheDiffStep_WithLimitsItCantRead_IsAUsageError()
	{
		using var stdout = new StringWriter();
		using var stderr = new StringWriter();

		var code = Steps.Run(["diff", "--limits", "NOPE=1"], _ => null, stdout, stderr);

		Assert.Equal((2, ""), (code, stdout.ToString()));
		Assert.StartsWith("usage: claude_review_steps.dll {", stderr.ToString(), StringComparison.Ordinal);
		Assert.Contains("diff [--limits NAME=VALUE,...]", stderr.ToString(), StringComparison.Ordinal);
	}
}
