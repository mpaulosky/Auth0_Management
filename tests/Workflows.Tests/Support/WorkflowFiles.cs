using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Workflows.Tests.Support;

/// <summary>A workflow step: the file it's in, its id and name (either may be missing), its run text and its env.</summary>
internal sealed record WorkflowStep(string Workflow, string? Id, string? Name, string Run, IReadOnlyDictionary<string, string> Env);

/// <summary>The repo's workflow files, read as YAML.</summary>
internal static partial class WorkflowFiles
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
	public static WorkflowStep Step(string workflow, string idOrName) => Step(workflow, null, idOrName);

	/// <summary>The one step of the job (any job, for null) whose id or name is idOrName. Fails the test when there's none or more than one.</summary>
	public static WorkflowStep Step(string workflow, string? job, string idOrName)
	{
		var jobs = Child(Load(workflow), "jobs") as YamlMappingNode;
		var steps = (jobs?.Children.Where(pair => job is null || (pair.Key as YamlScalarNode)?.Value == job).Select(pair => pair.Value) ?? [])
			.Select(node => Child(node, "steps")).OfType<YamlSequenceNode>()
			.SelectMany(list => list.Children.OfType<YamlMappingNode>())
			.Select(step => new WorkflowStep(workflow, Text(step, "id"), Text(step, "name"), Text(step, "run") ?? "", Env(step)))
			.Where(step => step.Id == idOrName || step.Name == idOrName).ToList();
		Assert.True(steps.Count == 1, $"{workflow}{(job is null ? "" : $"'s {job} job")} has {steps.Count} steps whose id or name is \"{idOrName}\", not one");
		return steps[0];
	}

	/// <summary>.github/workflows/&lt;fileName&gt; as JSON (see <see cref="ToJson"/>). Throws when it's empty or not a map.</summary>
	public static JsonObject Json(string fileName)
	{
		var json = ToJson(Load(fileName));
		return json as JsonObject ?? throw new InvalidDataException($"{fileName} isn't a map: {json?.ToJsonString() ?? "it's empty"}");
	}

	/// <summary>
	/// A YAML node as JSON, for the structure checks, which compare values as a YAML reader types them: a plain scalar is typed by the
	/// YAML 1.2 core schema (null, ~ and nothing are null; true and false in any of their three cases are booleans; an integer or a
	/// decimal number is a number) and any other scalar, quoted or block, is a string. An alias is a copy of the node it names. Null
	/// for an empty document.
	/// </summary>
	public static JsonNode? ToJson(YamlNode? node) => node switch
	{
		null => null,
		YamlScalarNode scalar => Scalar(scalar),
		YamlSequenceNode list => new JsonArray([.. list.Children.Select(ToJson)]),
		YamlMappingNode map => new JsonObject(map.Children.Select(pair =>
			KeyValuePair.Create(pair.Key is YamlScalarNode key ? key.Value ?? "" : throw new InvalidDataException($"a map key that isn't a scalar: {pair.Key}"),
				ToJson(pair.Value)))),
		_ => throw new InvalidDataException($"a YAML node of an unknown kind: {node.NodeType}"),
	};

	/// <summary>
	/// Whether a value is set, as a check of an optional setting reads it: a missing or null value, false, 0, and an empty string, map
	/// or list are not; anything else is, an expression such as <c>${{ inputs.x }}</c> included.
	/// </summary>
	public static bool Truthy(JsonNode? value) => value switch
	{
		null => false,
		JsonObject map => map.Count > 0,
		JsonArray list => list.Count > 0,
		JsonValue scalar => scalar.GetValueKind() switch
		{
			JsonValueKind.False or JsonValueKind.Null => false,
			JsonValueKind.Number => scalar.TryGetValue<long>(out var integer) ? integer != 0 : scalar.GetValue<double>() != 0,
			JsonValueKind.String => scalar.GetValue<string>().Length > 0,
			_ => true,
		},
		_ => true,
	};

	/// <summary>A value as text: a string as it is, a missing or null value as "", anything else as its JSON.</summary>
	public static string Text(JsonNode? value) => value switch
	{
		null => "",
		JsonValue scalar when scalar.GetValueKind() == JsonValueKind.String => scalar.GetValue<string>(),
		_ => value.ToJsonString(),
	};

	static readonly TagName StringTag = new("tag:yaml.org,2002:str");

	static JsonValue? Scalar(YamlScalarNode scalar)
	{
		var text = scalar.Value ?? "";
		// An explicit !!str wins over what the text reads as, as it does in a YAML reader: !!str 5 is "5" and !!str false is "false".
		if (scalar.Tag == StringTag || scalar.Style is not ScalarStyle.Plain and not ScalarStyle.Any)
			return JsonValue.Create(text);
		if (text is "" or "~" or "null" or "Null" or "NULL")
			return null;
		if (text is "true" or "True" or "TRUE")
			return JsonValue.Create(true);
		if (text is "false" or "False" or "FALSE")
			return JsonValue.Create(false);
		if (IntegerScalar().IsMatch(text) && long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer))
			return JsonValue.Create(integer);
		if (DecimalScalar().IsMatch(text) && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
			return JsonValue.Create(number);
		return JsonValue.Create(text);
	}

	[GeneratedRegex(@"\A[-+]?[0-9]+\z")]
	private static partial Regex IntegerScalar();

	[GeneratedRegex(@"\A[-+]?(\.[0-9]+|[0-9]+(\.[0-9]*)?)([eE][-+]?[0-9]+)?\z")]
	private static partial Regex DecimalScalar();

	static YamlNode? Child(YamlNode? node, string key) =>
		node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

	static string? Text(YamlNode node, string key) => Child(node, key) is YamlScalarNode scalar ? scalar.Value : null;

	static Dictionary<string, string> Env(YamlNode step) =>
		Child(step, "env") is YamlMappingNode env
			? env.Children.Where(pair => pair.Value is YamlScalarNode)
				.ToDictionary(pair => ((YamlScalarNode)pair.Key).Value ?? "", pair => ((YamlScalarNode)pair.Value).Value ?? "")
			: [];
}
