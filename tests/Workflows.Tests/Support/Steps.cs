using System.Text.RegularExpressions;

namespace Workflows.Tests.Support;

/// <summary>Runs a workflow step's run text as the workflow does, outside the checkout and off the network.</summary>
internal static partial class Steps
{
	// A run that is one Python heredoc and nothing else: its opening line, its body line by line up to the first line that is the tag
	// alone, and that tag as the run's last line. The body it captures ends with its newline.
	[GeneratedRegex(@"\Apython3 -I - <<'(?<tag>[A-Za-z_][A-Za-z0-9_]*)'\n(?<body>(?:(?!\k<tag>\n).*\n)*?)\k<tag>\n*\z")]
	private static partial Regex LonePythonHeredoc();

	// A Python heredoc anywhere in a run: its opening line, its body, and the line that is its tag alone.
	[GeneratedRegex(@"^python3 -I - <<'(?<tag>[A-Za-z_][A-Za-z0-9_]*)'\n(?<body>(?:(?!\k<tag>\n).*\n)*?)\k<tag>\n", RegexOptions.Multiline)]
	private static partial Regex PythonHeredoc();

	// A heredoc's opening line, closed or not.
	[GeneratedRegex(@"^python3 -I - <<'", RegexOptions.Multiline)]
	private static partial Regex PythonHeredocStart();

	// A line, not a comment, that runs jq: the word jq ending at a space, a line's end, ) ; | or &, not --jq, jq.json or a longer name.
	[GeneratedRegex(@"^(?![ \t]*#).*(?<![\w.-])jq(?=[ \t);|&]|$)", RegexOptions.Multiline)]
	private static partial Regex JqCall();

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
	/// The step with its run cut down to the one Python heredoc in it, opening line to tag line, so RunStep runs that body with
	/// python3 -I - as the workflow does, without the bash around it: for a step whose shell prepares the files its heredoc reads,
	/// when the test prepares them instead. Throws when the run holds no heredoc, more than one, or one that never closes.
	/// </summary>
	public static WorkflowStep Heredoc(WorkflowStep step)
	{
		ArgumentNullException.ThrowIfNull(step);
		var run = step.Run.EndsWith('\n', StringComparison.Ordinal) ? step.Run : step.Run + "\n";
		var found = PythonHeredoc().Matches(run);
		var opened = PythonHeredocStart().Count(run);
		if (found.Count != 1 || opened != 1)
			throw new ArgumentException($"{step.Workflow}'s \"{step.Id ?? step.Name}\" has {opened} Python heredoc(s), {found.Count} closed, not one", nameof(step));
		return step with { Run = found[0].Value };
	}

	/// <summary>A step whose run is body alone as a Python heredoc, for a fragment of a step's script that a test runs on its own.</summary>
	public static WorkflowStep Python(string body, string workflow = "claude-review.yml")
	{
		ArgumentNullException.ThrowIfNull(body);
		var text = body.EndsWith('\n', StringComparison.Ordinal) ? body : body + "\n";
		if (text.Split('\n').Contains("PY"))
			throw new ArgumentException("the body has a line that is PY alone, which would end its heredoc", nameof(body));
		return new WorkflowStep(workflow, null, null, $"python3 -I - <<'PY'\n{text}PY\n", new Dictionary<string, string>());
	}

	/// <summary>
	/// Runs step. A run that is one Python heredoc, <c>python3 -I - &lt;&lt;'TAG'</c> to <c>TAG</c>, runs as its body on
	/// python3 -I -'s stdin, so it takes no stdin of its own. Any other run is a whole block, run with bash -e -o pipefail -c.
	/// <para>
	/// Each run has a temp folder of its own, removed after, with home/ and work/ in it. The environment is
	/// <see cref="GitEnvironment.Isolated"/> with home/ as HOME, every proxy variable set to a closed local port, and
	/// GIT_CEILING_DIRECTORIES set to the working directory's parent (where it leads, every link followed, as git sees it), with the test's env on top. The test host's environment isn't
	/// inherited. The working directory is work/ unless the test names one; Processes.Run refuses one in the checkout.
	/// </para>
	/// <para>
	/// A step #7 ports to claude_review_steps.cs runs twice, its Python and then the C# (the checkout's build, linked into RUNNER_TEMP as
	/// the base's build would be, and a temp folder of the run's own when the test sets no RUNNER_TEMP), from the same files, and each is
	/// held to the step's recording (<see cref="StepRecordings"/>). The C#'s run is the one returned, and the one whose files are left.
	/// </para>
	/// </summary>
	public static ProcessResult RunStep(WorkflowStep step, IReadOnlyDictionary<string, string> env, string? stdin = null,
		string? workingDirectory = null, TimeSpan? deadline = null) =>
		Execute(step, env, stdin, workingDirectory, deadline, check: null, exceptStderr: false).CSharp;

	/// <summary>
	/// Runs a step #7 ports as <see cref="RunStep"/> does, for a run whose Python fails with a traceback: the Python's run is held to the
	/// whole recording (its traceback as its first and last lines), and the C#'s to every part but stderr. Both runs are returned, so the
	/// test checks the C#'s stderr itself. Whether the C# must print the traceback too is the owner's open question on #7; until it is
	/// answered, this is the one place that leaves stderr out, and RunStep in its place holds stderr as well.
	/// </summary>
	public static (ProcessResult Python, ProcessResult CSharp) RunStepExceptStderr(WorkflowStep step, IReadOnlyDictionary<string, string> env,
		string? stdin = null, string? workingDirectory = null, TimeSpan? deadline = null)
	{
		if (StepRecordings.StepName(step) is null)
			throw new ArgumentException($"{step?.Workflow}'s \"{step?.Id ?? step?.Name}\" isn't a step #7 ports, so it has no C# to run", nameof(step));
		var (python, csharp) = Execute(step, env, stdin, workingDirectory, deadline, check: null, exceptStderr: true);
		return (python!, csharp);
	}

	/// <summary>
	/// The separate check of a <see cref="RunStepExceptStderr"/> run's stderr: the C#'s first line names the error the Python's traceback
	/// ends with (CalledProcessError for subprocess.CalledProcessError, say). Drop it, or hold stderr byte for byte, by the owner's answer.
	/// </summary>
	public static void AssertTheSameError(ProcessResult python, ProcessResult csharp)
	{
		ArgumentNullException.ThrowIfNull(python);
		ArgumentNullException.ThrowIfNull(csharp);
		var lines = python.Stderr.TrimEnd('\n').Split('\n');
		Assert.True(lines[0] == "Traceback (most recent call last):", $"the Python's stderr isn't a traceback:\n{python.Stderr}");
		var last = lines[^1];
		var type = last[..last.IndexOf(':', StringComparison.Ordinal)];
		var name = type[(type.LastIndexOf('.', StringComparison.Ordinal) + 1)..];
		Assert.True(csharp.Stderr.StartsWith(name + ": ", StringComparison.Ordinal), $"the C#'s stderr doesn't start with {name}:\n{csharp.Stderr}");
	}

	/// <summary>
	/// Runs a step #7 ports, its Python and then the C#, as <see cref="RunStep"/> does, but holds neither to the recording: check sees
	/// each run ("Python", then "C#") before the next, with its files as the run left them. For a run the recordings can't hold, such as one
	/// whose stderr is a Python traceback, so a test holds both to the rest (exit code, stdout and files) itself.
	/// </summary>
	public static void RunEach(WorkflowStep step, IReadOnlyDictionary<string, string> env, Action<string, ProcessResult> check,
		string? stdin = null, string? workingDirectory = null, TimeSpan? deadline = null)
	{
		ArgumentNullException.ThrowIfNull(check);
		Execute(step, env, stdin, workingDirectory, deadline, check, exceptStderr: false);
	}

	// The C#'s run (the only run, for a step that isn't ported), and the Python's for a ported step.
	static (ProcessResult? Python, ProcessResult CSharp) Execute(WorkflowStep step, IReadOnlyDictionary<string, string> env, string? stdin,
		string? workingDirectory, TimeSpan? deadline, Action<string, ProcessResult>? check, bool exceptStderr)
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
		RequireJq(step, environment.GetValueOrDefault("PATH", ""));

		ProcessResult Run() => heredoc.Success
			? Processes.Run("python3", ["-I", "-"], environment, heredoc.Groups["body"].Value, folder, deadline)
			: Processes.Run("bash", ["-e", "-o", "pipefail", "-c", step.Run], environment, stdin ?? "", folder, deadline);

		if (check is not null && StepRecordings.StepName(step) is null)
			throw new ArgumentException($"{step.Workflow}'s \"{step.Id ?? step.Name}\" isn't a step #7 ports, so it has no C# to run", nameof(step));
		var recording = check is null ? StepRecordings.For(step) : null;
		if (check is null && recording is null)
			return (null, Run());

		// A ported step: its Python, with no build in RUNNER_TEMP, then the C#, with the checkout's build where the base's would be,
		// each from the same files and each held to the step's recording, or handed to check.
		var recorded = new Dictionary<string, string>(env);
		if (!recorded.TryGetValue("RUNNER_TEMP", out var runnerTemp))
			recorded["RUNNER_TEMP"] = environment["RUNNER_TEMP"] = runnerTemp = scratch.Folder("runner-temp");
		var build = Path.Combine(runnerTemp, "claude-review-steps");
		if (Path.Exists(build))
			throw new ArgumentException($"RUNNER_TEMP already has claude-review-steps: a ported step's test leaves the build to RunStep", nameof(env));

		var before = StepRecordings.Take(recorded, stdin, folder);
		var python = Run();
		if (recording is not null)
			recording.Python(before, python);
		else
			check!("Python", python);
		before.Restore();
		ReviewStepsBuild.Into(runnerTemp);
		try
		{
			before = StepRecordings.Take(recorded, stdin, folder);
			var result = Run();
			if (recording is not null)
				recording.CSharp(before, result, exceptStderr);
			else
				check!("C#", result);
			return (python, result);
		}
		finally
		{
			File.Delete(build);
		}
	}

	/// <summary>
	/// Fails the test, naming jq, when the step's run or a fake on its PATH calls jq and path holds none: without it the step would
	/// fail later with a message that doesn't say why, or not at all.
	/// </summary>
	static void RequireJq(WorkflowStep step, string path)
	{
		if (CallsJq(step.Run, path, Fakes.Folder("")))
			RequiredTools.Require("jq", path);
	}

	/// <summary>
	/// Whether run, or a script in a folder on path under fakes (the folder holding the fakes), calls jq: a line that isn't a comment
	/// with jq as a command word, not --jq or a longer name.
	/// </summary>
	internal static bool CallsJq(string run, string path, string fakes)
	{
		var under = Path.TrimEndingDirectorySeparator(fakes) + Path.DirectorySeparatorChar;
		var callers = path.Split(Path.PathSeparator).Where(folder => folder.StartsWith(under, StringComparison.Ordinal) && Directory.Exists(folder))
			.SelectMany(Directory.EnumerateFiles).Select(File.ReadAllText).Prepend(run);
		return callers.Any(text => JqCall().IsMatch(text));
	}
}
