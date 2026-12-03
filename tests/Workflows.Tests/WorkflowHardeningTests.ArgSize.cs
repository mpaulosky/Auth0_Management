using System.Text;
using System.Text.Json.Nodes;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// No step hands its program an environment string near Linux's MAX_ARG_STRLEN (#223's hotfix).
//
// The runner passes an action's `with:` inputs to it as INPUT_<NAME> environment variables, and a workflow's, job's and step's
// `env:` as NAME. Linux refuses to start a process with any one "NAME=value" string over 32 pages (131,072 bytes) with E2BIG, so the
// step fails before it runs a line: #223 grew PR Auto-Merge's github-script to 153,547 bytes, and every job running it failed with
// "Argument list too long". This bounds every string, with a margin, before a workflow can merge with one.
public partial class WorkflowHardeningTests
{
	// MAX_ARG_STRLEN: 32 pages of 4,096 bytes, the terminating NUL included.
	const int MaxArgStrlen = 32 * 4096;

	// The size below is read from the YAML, but the runner renders the string it starts the step with: its line breaks, a block
	// scalar's chomping, the name it gives an input. 8 KiB keeps a string the runner renders larger than this estimate under
	// MAX_ARG_STRLEN, and it fails a PR that grows a script toward the limit while there's still room to cut comments.
	const int ArgSizeMargin = 8 * 1024;

	// The most bytes, NUL included, any one environment string of a step may take: 122,880.
	const int MaxEnvironmentStringBytes = MaxArgStrlen - ArgSizeMargin;

	// Every environment string a step's program starts with, as NAME=value, from the step's inputs and the env: blocks around it.
	static IEnumerable<string> EnvironmentStrings(JsonObject workflow, JsonNode job, JsonNode step)
	{
		foreach (var block in new[] { workflow["env"], job["env"], step["env"] })
			foreach (var (name, value) in block as JsonObject ?? [])
				yield return $"{name}={WorkflowFiles.Text(value)}";
		foreach (var (name, value) in step["with"] as JsonObject ?? [])
			yield return $"INPUT_{name.Replace(' ', '_').ToUpperInvariant()}={WorkflowFiles.Text(value)}";
	}

	// Each environment string of any step past MaxEnvironmentStringBytes, as (job, NAME, its UTF-8 bytes with the NUL).
	static List<(string Job, string Name, int Bytes)> OversizedEnvironmentStrings(JsonObject workflow) =>
	[
		.. from job in workflow["jobs"]!.AsObject()
			 from step in (job.Value?["steps"] as JsonArray ?? []).OfType<JsonNode>()
			 from text in EnvironmentStrings(workflow, job.Value!, step)
			 let bytes = Encoding.UTF8.GetByteCount(text) + 1
			 where bytes > MaxEnvironmentStringBytes
			 select (job.Key, text[..text.IndexOf('=', StringComparison.Ordinal)], bytes),
	];

	[Theory]
	[MemberData(nameof(All))]
	public void Workflow_NoStepsEnvironmentString_IsPastMaxArgStrlen(string name)
	{
		var oversized = OversizedEnvironmentStrings(Workflow(name));
		Assert.True(oversized.Count == 0, string.Join('\n', oversized.Select(found =>
			$"{name}: a step of {found.Job} starts with {found.Name} of {found.Bytes:N0} bytes, past {MaxEnvironmentStringBytes:N0}"
			+ $" (Linux's {MaxArgStrlen:N0} less a {ArgSizeMargin:N0}-byte margin)")));
	}

	// Where a fixture puts its one big string: the workflow's, the job's or the step's env:, or the step's with:.
	public static TheoryData<string> EnvironmentLevels => ["workflow", "job", "step", "with"];

	// A fixture workflow whose one big string, at level, takes bytes with its NAME= and NUL. The value starts with "é", two UTF-8
	// bytes and one char, so a count of chars rather than bytes comes out one short.
	static JsonObject FixtureWithStringOf(string level, int bytes)
	{
		var name = level == "with" ? "script" : "BIG";
		var head = level == "with" ? "INPUT_SCRIPT=" : "BIG=";
		var value = "é" + new string('a', bytes - head.Length - 1 - Encoding.UTF8.GetByteCount("é"));
		string Block(string here, string indent, string key) => level == here ? $"{indent}{key}:\n{indent}  {name}: {value}\n" : "";
		var yaml = "on: push\n"
			+ Block("workflow", "", "env")
			+ "jobs:\n  big:\n    runs-on: ubuntu-latest\n"
			+ Block("job", "    ", "env")
			+ "    steps:\n      - uses: actions/github-script@v7\n"
			+ Block("step", "        ", "env")
			+ Block("with", "        ", "with");
		var workflow = (JsonObject)WorkflowFiles.ToJson(WorkflowFiles.Parse(yaml))!;
		var big = workflow["jobs"]!["big"]!;
		Assert.Equal(head + value, Assert.Single(EnvironmentStrings(workflow, big, big["steps"]![0]!)));
		return workflow;
	}

	[Fact]
	public void MaxEnvironmentStringBytes_IsMaxArgStrlenLessAnEightKiBMargin() => Assert.Equal(131_072 - 8_192, MaxEnvironmentStringBytes);

	[Theory]
	[MemberData(nameof(EnvironmentLevels))]
	public void OversizedEnvironmentStrings_AStringAtTheLimit_IsNotOversized(string level) =>
		Assert.Empty(OversizedEnvironmentStrings(FixtureWithStringOf(level, MaxEnvironmentStringBytes)));

	[Theory]
	[MemberData(nameof(EnvironmentLevels))]
	public void OversizedEnvironmentStrings_AStringOneBytePastTheLimit_IsOversized(string level) =>
		Assert.Equal(("big", level == "with" ? "INPUT_SCRIPT" : "BIG", MaxEnvironmentStringBytes + 1),
			Assert.Single(OversizedEnvironmentStrings(FixtureWithStringOf(level, MaxEnvironmentStringBytes + 1))));
}
