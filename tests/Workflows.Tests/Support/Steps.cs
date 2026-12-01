using System.Text.RegularExpressions;

namespace Workflows.Tests.Support;

/// <summary>Runs a workflow step's run text as the workflow does, outside the checkout and off the network.</summary>
internal static partial class Steps
{
	// A run that is one Python heredoc and nothing else: its opening line, its body line by line up to the first line that is the tag
	// alone, and that tag as the run's last line. The body it captures ends with its newline.
	[GeneratedRegex(@"\Apython3 -I - <<'(?<tag>[A-Za-z_][A-Za-z0-9_]*)'\n(?<body>(?:(?!\k<tag>\n).*\n)*?)\k<tag>\n*\z")]
	private static partial Regex LonePythonHeredoc();

	// A port that nothing listens on: every proxied request is refused at once.
	const string ClosedPort = "http://127.0.0.1:9";

	// Names a test's env can't set: each would undo the isolation. GIT_CONFIG_COUNT and its keys replace the hooks setting,
	// GIT_CONFIG_PARAMETERS adds -c settings, and GIT_CONFIG_GLOBAL, GIT_CONFIG_SYSTEM and GIT_CONFIG_NOSYSTEM bring config back;
	// GIT_DIR, GIT_WORK_TREE, GIT_COMMON_DIR, GIT_OBJECT_DIRECTORY and GIT_INDEX_FILE point git (or its writes) at another
	// repository (the checkout's, say), GIT_CEILING_DIRECTORIES lets it find one above the working directory, GIT_EXEC_PATH swaps
	// its subcommands and GIT_ALLOW_PROTOCOL reopens the network transports;
	// NO_PROXY would let a host past the closed proxy. A test that needs a repository of its own passes workingDirectory.
	static bool UndoesTheIsolation(string name) =>
		name is "GIT_CONFIG_COUNT" or "GIT_CONFIG_PARAMETERS" or "GIT_CONFIG_GLOBAL" or "GIT_CONFIG_SYSTEM" or "GIT_CONFIG_NOSYSTEM"
			or "GIT_DIR" or "GIT_WORK_TREE" or "GIT_COMMON_DIR" or "GIT_OBJECT_DIRECTORY" or "GIT_INDEX_FILE"
			or "GIT_CEILING_DIRECTORIES" or "GIT_EXEC_PATH" or "GIT_ALLOW_PROTOCOL"
			or "NO_PROXY" or "no_proxy"
		|| name.StartsWith("GIT_CONFIG_KEY_", StringComparison.Ordinal) || name.StartsWith("GIT_CONFIG_VALUE_", StringComparison.Ordinal);

	/// <summary>
	/// Runs step. A run that is one Python heredoc, <c>python3 -I - &lt;&lt;'TAG'</c> to <c>TAG</c>, runs as its body on
	/// python3 -I -'s stdin, so it takes no stdin of its own. Any other run is a whole block, run with bash -e -o pipefail -c.
	/// <para>
	/// Each run has a temp folder of its own, removed after, with home/ and work/ in it. The environment is
	/// <see cref="GitEnvironment.Isolated"/> with home/ as HOME, every proxy variable set to a closed local port, and
	/// GIT_CEILING_DIRECTORIES set to the working directory's parent (where it leads, every link followed, as git sees it), with the test's env on top. The test host's environment isn't
	/// inherited. The working directory is work/ unless the test names one; Processes.Run refuses one in the checkout.
	/// </para>
	/// </summary>
	public static ProcessResult RunStep(WorkflowStep step, IReadOnlyDictionary<string, string> env, string? stdin = null,
		string? workingDirectory = null, TimeSpan? deadline = null)
	{
		ArgumentNullException.ThrowIfNull(step);
		ArgumentNullException.ThrowIfNull(env);
		if (env.Keys.FirstOrDefault(UndoesTheIsolation) is { } undoes)
			throw new ArgumentException($"a step's env can't set {undoes}: it would undo the steps' isolation", nameof(env));
		var heredoc = LonePythonHeredoc().Match(step.Run.Trim('\n') + "\n");
		if (heredoc.Success && stdin is not null)
			throw new ArgumentException($"{step.Workflow}'s \"{step.Id ?? step.Name}\" reads its script on stdin, so it takes no other", nameof(stdin));

		using var scratch = new TempFolder();
		var folder = workingDirectory ?? scratch.Folder("work");
		var environment = GitEnvironment.Isolated(scratch.Folder("home"));
		foreach (var proxy in (string[])["HTTPS_PROXY", "HTTP_PROXY", "https_proxy", "http_proxy", "ALL_PROXY"])
			environment[proxy] = ClosedPort;
		environment["GIT_CEILING_DIRECTORIES"] = Directory.GetParent(Processes.Resolved(folder))?.FullName ?? "/";
		foreach (var (name, value) in env)
			environment[name] = value;

		return heredoc.Success
			? Processes.Run("python3", ["-I", "-"], environment, heredoc.Groups["body"].Value, folder, deadline)
			: Processes.Run("bash", ["-e", "-o", "pipefail", "-c", step.Run], environment, stdin ?? "", folder, deadline);
	}
}
