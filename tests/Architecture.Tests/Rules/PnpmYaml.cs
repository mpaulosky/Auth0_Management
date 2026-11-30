// ============================================
// Copyright (c) 2026. All rights reserved.
// File Name :     PnpmYaml.cs
// Company :       mpaulosky
// Author :        Teqslamer
// Solution Name : Blazor-Server
// Project Name :  Architecture.Tests
// =============================================

namespace Architecture.Tests.Rules;

// Reads the small YAML subset pnpm writes in pnpm-workspace.yaml and pnpm-lock.yaml: block mappings, block
// sequences and one-line flow collections of scalars. The test projects reference no YAML library, and this keeps
// the workspace tests independent of key order, quoting style and comments.
internal sealed class PnpmYaml
{
	private readonly IReadOnlyList<YamlLine> _lines;

	private PnpmYaml(IReadOnlyList<YamlLine> lines)
	{
		_lines = lines;
	}

	public static PnpmYaml Parse(string? content)
	{
		List<YamlLine> lines = [];

		foreach (string rawLine in (content ?? string.Empty).Split('\n'))
		{
			string line = StripComment(rawLine.TrimEnd('\r'));
			string trimmed = line.Trim();

			if ((trimmed.Length == 0) || (trimmed == "---"))
			{
				continue;
			}

			lines.Add(new YamlLine(line.Length - line.TrimStart(' ').Length, trimmed));
		}

		return new PnpmYaml(lines);
	}

	// The scalar value of the key at the end of the path, or null when any key on the path is missing.
	public string? FindScalar(params string[] path)
	{
		YamlNode? node = FindNode(path);

		return node is null ? null : Unquote(node.Value.InlineValue);
	}

	// The scalar items of the sequence at the end of the path, in either block or flow style.
	public IReadOnlyList<string> FindSequence(params string[] path)
	{
		YamlNode? node = FindNode(path);

		if (node is null)
		{
			return [];
		}

		string inline = node.Value.InlineValue;

		if (inline.StartsWith('[', StringComparison.Ordinal) && inline.EndsWith(']', StringComparison.Ordinal))
		{
			return SplitFlow(inline[1..^1]).Select(Unquote).ToArray();
		}

		return node.Value.Body
			.Where(line => line.Text.StartsWith('-', StringComparison.Ordinal))
			.Select(line => Unquote(line.Text[1..].Trim()))
			.ToArray();
	}

	// The key/value pairs of the mapping at the end of the path, in either block or flow style.
	public IReadOnlyDictionary<string, string> FindMapping(params string[] path)
	{
		YamlNode? node = FindNode(path);
		Dictionary<string, string> mapping = new(StringComparer.Ordinal);

		if (node is null)
		{
			return mapping;
		}

		string inline = node.Value.InlineValue;
		IEnumerable<string> entries = inline.StartsWith('{', StringComparison.Ordinal) && inline.EndsWith('}', StringComparison.Ordinal)
			? SplitFlow(inline[1..^1])
			: ChildLines(node.Value.Body).Select(line => line.Text);

		foreach (string entry in entries)
		{
			(string key, string value) = SplitKey(entry);
			mapping[Unquote(key)] = Unquote(value);
		}

		return mapping;
	}

	private YamlNode? FindNode(string[] path)
	{
		IReadOnlyList<YamlLine> scope = _lines;
		YamlNode? node = null;

		foreach (string key in path)
		{
			node = FindChild(scope, key);

			if (node is null)
			{
				return null;
			}

			scope = node.Value.Body;
		}

		return node;
	}

	private static YamlNode? FindChild(IReadOnlyList<YamlLine> scope, string key)
	{
		List<YamlLine> children = ChildLines(scope);

		foreach (YamlLine child in children)
		{
			if (child.Text.StartsWith('-', StringComparison.Ordinal) || !child.Text.Contains(':', StringComparison.Ordinal))
			{
				continue;
			}

			(string childKey, string value) = SplitKey(child.Text);

			if (Unquote(childKey) != key)
			{
				continue;
			}

			int start = IndexOf(scope, child) + 1;
			List<YamlLine> body = [];

			for (int index = start; index < scope.Count; index++)
			{
				YamlLine line = scope[index];
				bool deeper = line.Indent > child.Indent;
				// YAML lets a block sequence sit at its parent key's indentation ("packages:\n- src/UI").
				bool sameIndentSequenceItem = (line.Indent == child.Indent) && line.Text.StartsWith('-', StringComparison.Ordinal);

				if (!deeper && !sameIndentSequenceItem)
				{
					break;
				}

				body.Add(line);
			}

			return new YamlNode(value, body);
		}

		return null;
	}

	private static List<YamlLine> ChildLines(IReadOnlyList<YamlLine> scope)
	{
		if (scope.Count == 0)
		{
			return [];
		}

		int childIndent = scope.Min(line => line.Indent);

		return scope.Where(line => line.Indent == childIndent).ToList();
	}

	private static int IndexOf(IReadOnlyList<YamlLine> scope, YamlLine target)
	{
		for (int index = 0; index < scope.Count; index++)
		{
			if (ReferenceEquals(scope[index], target))
			{
				return index;
			}
		}

		throw new InvalidOperationException("The line is not in this scope.");
	}

	// Splits "key: value" on the first colon outside quotes that ends the key (followed by a space or the line end).
	private static (string Key, string Value) SplitKey(string text)
	{
		char? quote = null;

		for (int index = 0; index < text.Length; index++)
		{
			char current = text[index];

			if (quote is not null)
			{
				if (current == quote)
				{
					quote = null;
				}

				continue;
			}

			if (current is '\'' or '"')
			{
				quote = current;
				continue;
			}

			if ((current == ':') && ((index == text.Length - 1) || (text[index + 1] == ' ')))
			{
				return (text[..index].Trim(), text[(index + 1)..].Trim());
			}
		}

		return (text.Trim(), string.Empty);
	}

	private static string[] SplitFlow(string content)
	{
		return content
			.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
	}

	private static string StripComment(string line)
	{
		char? quote = null;

		for (int index = 0; index < line.Length; index++)
		{
			char current = line[index];

			if (quote is not null)
			{
				if (current == quote)
				{
					quote = null;
				}

				continue;
			}

			if (current is '\'' or '"')
			{
				quote = current;
			}
			else if ((current == '#') && ((index == 0) || char.IsWhiteSpace(line[index - 1])))
			{
				return line[..index];
			}
		}

		return line;
	}

	private static string Unquote(string value)
	{
		string trimmed = value.Trim();

		if ((trimmed.Length >= 2)
			&& (((trimmed[0] == '\'') && (trimmed[^1] == '\'')) || ((trimmed[0] == '"') && (trimmed[^1] == '"'))))
		{
			return trimmed[1..^1];
		}

		return trimmed;
	}

	private sealed record YamlLine(int Indent, string Text);

	private readonly record struct YamlNode(string InlineValue, IReadOnlyList<YamlLine> Body);
}
