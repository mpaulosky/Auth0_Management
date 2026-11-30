using YamlDotNet.RepresentationModel;

namespace Workflows.Tests.Support;

/// <summary>A workflow step: the file it's in, its id and name (either may be missing), its run text and its env.</summary>
internal sealed record WorkflowStep(string Workflow, string? Id, string? Name, string Run, IReadOnlyDictionary<string, string> Env);

/// <summary>The repo's workflow files, read as YAML.</summary>
internal static class WorkflowFiles
{
	/// <summary>The root node of a YAML document, or null when the document is empty.</summary>
	public static YamlNode? Parse(string yaml)
	{
		var stream = new YamlStream();
		stream.Load(new StringReader(yaml));
		return stream.Documents.Count == 0 ? null : stream.Documents[0].RootNode;
	}

	/// <summary>The root node of .github/workflows/&lt;fileName&gt;, or null when it's empty.</summary>
	public static YamlNode? Load(string fileName) => Parse(File.ReadAllText(Repo.Path(".github", "workflows", fileName)));

	/// <summary>The one step in any job of the workflow whose id or name is idOrName. Fails the test when there's none or more than one.</summary>
	public static WorkflowStep Step(string workflow, string idOrName)
	{
		var jobs = Child(Load(workflow), "jobs") as YamlMappingNode;
		var steps = (jobs?.Children.Values ?? []).Select(job => Child(job, "steps")).OfType<YamlSequenceNode>()
			.SelectMany(list => list.Children.OfType<YamlMappingNode>())
			.Select(step => new WorkflowStep(workflow, Text(step, "id"), Text(step, "name"), Text(step, "run") ?? "", Env(step)))
			.Where(step => step.Id == idOrName || step.Name == idOrName).ToList();
		Assert.True(steps.Count == 1, $"{workflow} has {steps.Count} steps whose id or name is \"{idOrName}\", not one");
		return steps[0];
	}

	static YamlNode? Child(YamlNode? node, string key) =>
		node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

	static string? Text(YamlNode node, string key) => Child(node, key) is YamlScalarNode scalar ? scalar.Value : null;

	static Dictionary<string, string> Env(YamlNode step) =>
		Child(step, "env") is YamlMappingNode env
			? env.Children.Where(pair => pair.Value is YamlScalarNode)
				.ToDictionary(pair => ((YamlScalarNode)pair.Key).Value ?? "", pair => ((YamlScalarNode)pair.Value).Value ?? "")
			: [];
}
