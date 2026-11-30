using System.Text.RegularExpressions;

namespace Workflows.Tests.Support;

/// <summary>Runs a workflow step's run text as the workflow does.</summary>
internal static partial class Steps
{
	// A run that is one Python heredoc and nothing else: its opening line, its body and its closing tag.
	[GeneratedRegex(@"\Apython3 -I - <<'(?<tag>[A-Za-z_][A-Za-z0-9_]*)'\n(?<body>.*?)\n?\k<tag>\n*\z", RegexOptions.Singleline)]
	private static partial Regex LonePythonHeredoc();

	/// <summary>
	/// Runs step. A run that is one Python heredoc, <c>python3 -I - &lt;&lt;'TAG'</c> to <c>TAG</c>, runs as its body on
	/// python3 -I -'s stdin, so it takes no stdin of its own. Any other run is a whole block, run with bash -e -o pipefail -c.
	/// The environment holds PATH and env, nothing else.
	/// </summary>
	public static ProcessResult RunStep(WorkflowStep step, IReadOnlyDictionary<string, string> env, string? stdin = null,
		string? workingDirectory = null, TimeSpan? deadline = null)
	{
		ArgumentNullException.ThrowIfNull(step);
		ArgumentNullException.ThrowIfNull(env);
		var environment = new Dictionary<string, string>(StringComparer.Ordinal) { ["PATH"] = Environment.GetEnvironmentVariable("PATH") ?? "" };
		foreach (var (name, value) in env)
			environment[name] = value;

		if (LonePythonHeredoc().Match(step.Run.Trim('\n') + "\n") is { Success: true } heredoc)
		{
			if (stdin is not null)
				throw new ArgumentException($"{step.Workflow}'s \"{step.Id ?? step.Name}\" reads its script on stdin, so it takes no other", nameof(stdin));
			return Processes.Run("python3", ["-I", "-"], environment, heredoc.Groups["body"].Value + "\n", workingDirectory, deadline);
		}
		return Processes.Run("bash", ["-e", "-o", "pipefail", "-c", step.Run], environment, stdin ?? "", workingDirectory, deadline);
	}
}
