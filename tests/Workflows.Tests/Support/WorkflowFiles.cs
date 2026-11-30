using YamlDotNet.RepresentationModel;

namespace Workflows.Tests.Support;

/// <summary>A workflow step: the file it's in, its id and name (either may be missing), its run text and its env.</summary>
internal sealed record WorkflowStep(string Workflow, string? Id, string? Name, string Run, IReadOnlyDictionary<string, string> Env);

/// <summary>The repo's workflow files, read as YAML.</summary>
internal static class WorkflowFiles
{
	/// <summary>The root node of a YAML document, or null when the document is empty.</summary>
	public static YamlNode? Parse(string yaml) => throw new NotImplementedException();

	/// <summary>The root node of .github/workflows/&lt;fileName&gt;, or null when it's empty.</summary>
	public static YamlNode? Load(string fileName) => throw new NotImplementedException();

	/// <summary>The one step in any job of the workflow whose id or name is idOrName. Fails the test when there's none or more than one.</summary>
	public static WorkflowStep Step(string workflow, string idOrName) => throw new NotImplementedException();
}
