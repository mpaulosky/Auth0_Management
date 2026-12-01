namespace Workflows.Tests.Support;

/// <summary>What a step wrote to GITHUB_OUTPUT.</summary>
internal static class StepOutputs
{
	/// <summary>
	/// text, a GITHUB_OUTPUT file's content, as its outputs in the order written: a <c>name=value</c> line, or a
	/// <c>name&lt;&lt;DELIMITER</c> line, the value's lines, and the delimiter alone on a line. Blank lines between outputs are
	/// skipped. A later output of the same name replaces the earlier one, as the runner does. Fails the test on a heredoc
	/// whose delimiter never comes, or a line that is neither.
	/// </summary>
	public static OrderedDictionary<string, string> Parse(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		var outputs = new OrderedDictionary<string, string>(StringComparer.Ordinal);
		var lines = text.Split('\n');
		// A file that ends with its newline splits into one empty line more.
		var count = lines.Length > 0 && lines[^1].Length == 0 ? lines.Length - 1 : lines.Length;
		for (var at = 0; at < count; at++)
		{
			var line = lines[at];
			if (line.Length == 0)
				continue;
			var heredoc = line.IndexOf("<<", StringComparison.Ordinal);
			var equals = line.IndexOf('=', StringComparison.Ordinal);
			if (heredoc > 0 && (equals < 0 || heredoc < equals))
			{
				var delimiter = line[(heredoc + 2)..];
				var end = Array.IndexOf(lines, delimiter, at + 1);
				Assert.True(end > at && end < count, $"GITHUB_OUTPUT's {line[..heredoc]} never ends with {delimiter}:\n{text}");
				outputs[line[..heredoc]] = string.Join('\n', lines[(at + 1)..end]);
				at = end;
			}
			else
			{
				Assert.True(equals > 0, $"GITHUB_OUTPUT has a line that is no output: {line}");
				outputs[line[..equals]] = line[(equals + 1)..];
			}
		}
		return outputs;
	}

	/// <summary>The outputs a step wrote to the GITHUB_OUTPUT file at path.</summary>
	public static OrderedDictionary<string, string> Read(string path) => Parse(File.ReadAllText(path));
}
