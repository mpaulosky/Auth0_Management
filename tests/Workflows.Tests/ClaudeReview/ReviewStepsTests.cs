using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

using YamlDotNet.RepresentationModel;

using static Workflows.Tests.ClaudeReview.AnswerCheck;

namespace Workflows.Tests.ClaudeReview;

// claude-review.yml's Review steps, one for each batch, read as YAML, and the step after each that keeps its transcript apart: the
// action writes every review's to one fixed path (base-action/src/execution-file.ts at the pin), and names it as any later step's
// execution_file while it's there. The keep step runs as the workflow runs it, with bash -e -o pipefail -c.
//
// Ported from .github/scripts/tests/test_claude_review_workflow.py (#4); docs/migration/pytest-map-claude-review.tsv maps each case.
public partial class ReviewStepsTests
{
	/// <summary>A YAML node as JSON, scalars as strings, for comparing whole mappings.</summary>
	internal static JsonNode? AsJson(YamlNode node) => node switch
	{
		YamlScalarNode scalar => scalar.Value,
		YamlSequenceNode sequence => new JsonArray([.. sequence.Children.Select(AsJson)]),
		YamlMappingNode mapping => new JsonObject(mapping.Children.Select(pair => KeyValuePair.Create(((YamlScalarNode)pair.Key).Value!, AsJson(pair.Value)))),
		_ => throw new ArgumentException($"a YAML node of {node.GetType().Name}", nameof(node)),
	};

	internal static YamlMappingNode Job(string job) =>
		(YamlMappingNode)((YamlMappingNode)((YamlMappingNode)WorkflowFiles.Load("claude-review.yml")!)["jobs"])[job];

	internal static List<YamlMappingNode> JobSteps(string job) => [.. ((YamlSequenceNode)Job(job)["steps"]).Children.Cast<YamlMappingNode>()];

	internal static string? Get(YamlMappingNode node, string key) =>
		node.Children.TryGetValue(new YamlScalarNode(key), out var value) && value is YamlScalarNode scalar ? scalar.Value : null;

	internal static YamlMappingNode? Map(YamlMappingNode node, string key) =>
		node.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value as YamlMappingNode : null;

	internal static List<string> Keys(YamlMappingNode node) => [.. node.Children.Keys.Select(key => ((YamlScalarNode)key).Value!)];

	static bool IsReview(YamlMappingNode step) => (Get(step, "uses") ?? "").StartsWith("anthropics/claude-code-action@", StringComparison.Ordinal);

	/// <summary>Each claude-code-action step: its name, id, if, env's REVIEW_PIECES and REVIEW_BATCH, and with.</summary>
	static List<(string? Name, string? Id, string If, string? Pieces, string? Batch, YamlMappingNode With)> ReviewSteps() =>
		[.. JobSteps("review").Where(IsReview).Select(step => (Get(step, "name"), Get(step, "id"), Get(step, "if") ?? "",
			Map(step, "env") is { } env ? Get(env, "REVIEW_PIECES") : null, Map(step, "env") is { } env2 ? Get(env2, "REVIEW_BATCH") : null, Map(step, "with")!))];

	static int Count(string text, string needed) => Regex.Count(text, Regex.Escape(needed));

	[Fact]
	public void ReviewSteps_EachBatch_HasAReviewStepWithTheSameInputsAndItsOwnPieces()
	{
		var steps = ReviewSteps();
		var script = WorkflowText;
		// The diff step's, the answer check's and the warning step's, claude_review_steps.cs's warn, which ports the last (#7), and
		// post_claude_review.cs's answer check, which ports the answer check's (#7 part D).
		var stepsScript = File.ReadAllText(Repo.Path(".github", "scripts", "claude_review_steps.cs"));
		var postScript = File.ReadAllText(Repo.Path(".github", "scripts", "post_claude_review.cs"));
		var limits = MaxBatches().Matches(script).Concat(WarnMaxBatches().Matches(stepsScript)).Concat(WarnMaxBatches().Matches(postScript))
			.Select(match => int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)).ToList();
		Assert.Equal(5, limits.Count);
		Assert.Equal([steps.Count], limits.Distinct());
		for (var number = 1; number <= steps.Count; number++)
		{
			var (name, id, condition, pieces, note, inputs) = steps[number - 1];
			Assert.Equal($"claude_{number}", id);
			Assert.Equal(number == 1 ? "Review" : $"Review batch {number}", name);
			Assert.Equal($"${{{{ steps.diff.outputs.pieces_{number} }}}}", pieces);
			Assert.Equal($"${{{{ steps.diff.outputs.note_{number} }}}}", note);
			Equal(AsJson(steps[0].With), AsJson(inputs));
			Assert.StartsWith("steps.secret.outputs.enabled == 'true' && runner.debug != '1'", condition, StringComparison.Ordinal);
			if (number > 1)
				Assert.EndsWith($"fromJSON(steps.diff.outputs.batches || '0') >= {number}", condition, StringComparison.Ordinal);
		}
		var prompt = Get(steps[0].With, "prompt")!;
		Assert.Contains("${{ env.REVIEW_PIECES }}", prompt, StringComparison.Ordinal);
		Assert.Contains("${{ env.REVIEW_BATCH }}", prompt, StringComparison.Ordinal);
		// Every batch's answer, outcome and file reach the steps that read them.
		for (var number = 1; number <= steps.Count; number++)
		{
			foreach (var needed in (string[])[$"EXECUTION_FILE_{number}: ${{{{ steps.kept_{number}.outputs.execution_file }}}}",
				$"ANSWERED_{number}: ${{{{ steps.claude_{number}.outputs.structured_output != '' }}}}"])
				Assert.True(Count(script, needed) == 2, needed);
			Assert.Contains($"LISTED_{number}: ${{{{ steps.diff.outputs.listed_{number} }}}}", script, StringComparison.Ordinal);
			Assert.Contains($"OUTCOME_{number}: ${{{{ steps.claude_{number}.outcome }}}}", script, StringComparison.Ordinal);
			// The job's reviewed output, the answer check's condition and the two ANSWERED_N.
			Assert.Equal(4, Count(script, $"steps.claude_{number}.outputs.structured_output != ''"));
		}
	}

	[Fact]
	public void ReviewSteps_TheReviewSteps_DifferOnlyInTheirNameIdConditionAndPieces()
	{
		var text = WorkflowText;
		var steps = JobSteps("review").Where(IsReview).ToList();
		var first = steps[0];
		foreach (var step in steps)
		{
			Assert.Equal(["continue-on-error", "env", "id", "if", "name", "timeout-minutes", "uses", "with"], Keys(step).Order(StringComparer.Ordinal));
			foreach (var key in (string[])["timeout-minutes", "continue-on-error", "uses"])
				Assert.Equal(Get(first, key), Get(step, key));
			Assert.Equal("true", Get(step, "continue-on-error"));
			var env = Map(step, "env")!;
			Assert.Equal(["ACTIONS_STEP_DEBUG", "REVIEW_BATCH", "REVIEW_PIECES"], Keys(env).Order(StringComparer.Ordinal));
			// A string, as the Python's yaml.safe_load read it: quoted, not the boolean false.
			var debug = (YamlScalarNode)env[new YamlScalarNode("ACTIONS_STEP_DEBUG")];
			Assert.Equal(("false", true), (debug.Value, debug.Style is YamlDotNet.Core.ScalarStyle.DoubleQuoted or YamlDotNet.Core.ScalarStyle.SingleQuoted));
		}
		// One set of inputs, written once: every later step takes the first's through the alias.
		Assert.Equal(1, Count(text, "with: &review\n"));
		Assert.Equal(steps.Count - 1, Count(text, "with: *review\n"));
	}

	/// <summary>{N: the step right after Review step claude_N}.</summary>
	static Dictionary<int, YamlMappingNode> KeepSteps()
	{
		var steps = JobSteps("review");
		return steps.Select((step, index) => (step, index)).Where(pair => (Get(pair.step, "id") ?? "").StartsWith("claude_", StringComparison.Ordinal))
			.ToDictionary(pair => int.Parse(Get(pair.step, "id")!.Split('_')[^1], System.Globalization.CultureInfo.InvariantCulture), pair => steps[pair.index + 1]);
	}

	[Fact]
	public void KeepSteps_EachBatchsTranscript_IsMovedToAFileOfItsOwnStraightAfterItsReview()
	{
		var kept = KeepSteps();
		var script = WorkflowText;
		Assert.Equal(Enumerable.Range(1, ReviewSteps().Count), kept.Keys.Order());
		foreach (var (number, step) in kept)
		{
			Assert.Equal($"kept_{number}", Get(step, "id"));
			// Whatever the Review step's outcome, even when it named no file, and never failing the job.
			Assert.Equal($"always() && steps.claude_{number}.outcome != 'skipped'", Get(step, "if"));
			Assert.Equal("true", Get(step, "continue-on-error"));
			Equal(Obj(("EXECUTION_FILE", $"${{{{ steps.claude_{number}.outputs.execution_file }}}}"), ("BATCH", number.ToString(System.Globalization.CultureInfo.InvariantCulture))),
				AsJson(Map(step, "env")!));
			Assert.Equal(Get(kept[1], "run"), Get(step, "run"));
			// Nothing else reads the Review step's own execution_file: the answer check and the warning read the kept one.
			Assert.Equal(1, Count(script, $"steps.claude_{number}.outputs.execution_file"));
		}
	}

	/// <summary>
	/// Runs the keep step for batch, the action having written content to its fixed path (none when null) and named it as the step's
	/// execution_file when named. Returns the execution_file output it wrote, or null.
	/// </summary>
	static string? Keep(TempFolder tmp, int batch, string? content = null, bool named = true, int code = 0, string? path = null)
	{
		var temp = tmp.Folder("runner");
		var written = Path.Combine(temp, "claude-execution-output.json");
		if (content is not null)
			File.WriteAllText(written, content);
		var output = Path.Combine(temp, $"output{batch}");
		File.WriteAllText(output, "");
		var step = WorkflowFiles.Step("claude-review.yml", "kept_1");
		var env = new Dictionary<string, string>
		{
			["RUNNER_TEMP"] = temp,
			["GITHUB_OUTPUT"] = output,
			["EXECUTION_FILE"] = named && content is not null ? written : "",
			["BATCH"] = batch.ToString(System.Globalization.CultureInfo.InvariantCulture),
		};
		if (path is not null)
			env["PATH"] = path;

		var done = Steps.RunStep(step, env);

		Assert.True(done.ExitCode == code, done.Stderr);
		var found = Regex.Match(File.ReadAllText(output), @"\Aexecution_file=(.*)\n\z");
		return found.Success ? found.Groups[1].Value : null;
	}

	[Fact]
	public void KeepStep_EachBatchsTranscript_SurvivesTheNextBatch()
	{
		using var tmp = new TempFolder();

		var (first, second) = (Keep(tmp, 1, "batch 1"), Keep(tmp, 2, "batch 2"));

		Assert.NotEqual(first, second);
		Assert.Equal(("batch 1", "batch 2"), (File.ReadAllText(first!), File.ReadAllText(second!)));
		// Moved, not copied: a later Review step that writes nothing finds no file to name as its own.
		Assert.False(File.Exists(Path.Combine(tmp.Path, "runner", "claude-execution-output.json")));
		// Outside the folder the reviews can read.
		Assert.All((string[])[first!, second!], path => Assert.Equal(Path.Combine(tmp.Path, "runner"), Path.GetDirectoryName(path)));
	}

	[Fact]
	public void KeepStep_ATranscriptItsReviewStepDidntName_IsStillKeptAsThatBatchs()
	{
		// The step failed after the action wrote the file but before it named it: the next batch mustn't find it.
		using var tmp = new TempFolder();

		var first = Keep(tmp, 1, "batch 1", named: false);

		Assert.NotNull(first);
		Assert.Equal("batch 1", File.ReadAllText(first));
		Assert.Null(Keep(tmp, 2));
	}

	[Fact]
	public void KeepStep_ATranscriptThatCantBeMoved_IsDeletedSoNoLaterBatchTakesIt()
	{
		// The mv in Fakes/FailingMv always fails.
		using var tmp = new TempFolder();

		var kept = Keep(tmp, 1, "batch 1", code: 1, path: Fakes.OnPath("FailingMv"));

		Assert.Null(kept);
		Assert.False(File.Exists(Path.Combine(tmp.Path, "runner", "claude-execution-output.json")));
		Assert.Null(Keep(tmp, 2));
	}

	[GeneratedRegex(@"^\s+MAX_BATCHES = (\d+)", RegexOptions.Multiline)]
	private static partial Regex MaxBatches();

	[GeneratedRegex(@"^\s+public const int MaxBatches = (\d+);", RegexOptions.Multiline)]
	private static partial Regex WarnMaxBatches();
}
