using System.Text;
using System.Text.Json.Nodes;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// No step hands its program an environment string past Linux's MAX_ARG_STRLEN (#223's hotfix).
//
// The runner passes an action's `with:` inputs to it as INPUT_<NAME> environment variables, and a workflow's, job's and step's
// `env:` as NAME. Linux refuses to start a process with any one "NAME=value" string over 32 pages (131,072 bytes) with E2BIG, so the
// step fails before it runs a line: #223 grew PR Auto-Merge's github-script to 153,533 bytes, and every job running it failed with
// "Argument list too long". This bounds every string before a workflow can merge with one.
public partial class WorkflowHardeningTests
{
	// MAX_ARG_STRLEN: 32 pages of 4,096 bytes, the terminating NUL included.
	const int MaxArgStrlen = 32 * 4096;

	// Every environment string a step's program starts with, as NAME=value, from the step's inputs and the env: blocks around it.
	static IEnumerable<string> EnvironmentStrings(JsonObject workflow, JsonNode job, JsonNode step)
	{
		foreach (var block in new[] { workflow["env"], job["env"], step["env"] })
			foreach (var (name, value) in block as JsonObject ?? [])
				yield return $"{name}={WorkflowFiles.Text(value)}";
		foreach (var (name, value) in step["with"] as JsonObject ?? [])
			yield return $"INPUT_{name.Replace(' ', '_').ToUpperInvariant()}={WorkflowFiles.Text(value)}";
	}

	[Theory]
	[MemberData(nameof(All))]
	public void Workflow_NoStepsEnvironmentString_IsPastMaxArgStrlen(string name)
	{
		var workflow = Workflow(name);
		foreach (var (job, step) in StepsOf(name))
		{
			foreach (var text in EnvironmentStrings(workflow, workflow["jobs"]![job]!, step))
			{
				var bytes = Encoding.UTF8.GetByteCount(text) + 1;
				Assert.True(bytes <= MaxArgStrlen,
					$"{name}: a step of {job} starts with {text[..text.IndexOf('=', StringComparison.Ordinal)]} of {bytes:N0} bytes, past Linux's {MaxArgStrlen:N0}");
			}
		}
	}
}
