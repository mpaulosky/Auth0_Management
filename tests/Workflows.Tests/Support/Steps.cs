namespace Workflows.Tests.Support;

/// <summary>Runs a workflow step's run text as the workflow does.</summary>
internal static class Steps
{
	/// <summary>
	/// Runs step. A run that is one Python heredoc, <c>python3 -I - &lt;&lt;'TAG'</c> to <c>TAG</c>, runs as its body on
	/// python3 -I -'s stdin, so it takes no stdin of its own. Any other run is a whole block, run with bash -e -o pipefail -c.
	/// The environment holds PATH and env, nothing else.
	/// </summary>
	public static ProcessResult RunStep(WorkflowStep step, IReadOnlyDictionary<string, string> env, string? stdin = null,
		string? workingDirectory = null, TimeSpan? deadline = null) => throw new NotImplementedException();
}
