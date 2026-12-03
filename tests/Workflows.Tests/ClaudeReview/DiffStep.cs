using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

/// <summary>A piece's INDEX row: its line count, whether a batch reads it, and its files' (kind, path) rows.</summary>
internal sealed record Piece(string Lines, string Read, List<(string Kind, string Path)> Files);

/// <summary>What a run of the diff step left: its outputs, the diff and its pieces, and what it printed.</summary>
internal sealed record DiffSplit(OrderedDictionary<string, string> Outputs, string Folder, byte[] Diff, string ContextFolder, string Log)
{
	/// <summary>Batch 1's list of pieces, as the prompt gets it.</summary>
	public string Pieces => Outputs["pieces_1"];

	public int Batches => int.Parse(Outputs["batches"], CultureInfo.InvariantCulture);

	public string Skipped => Outputs["skipped"];

	public int Held => int.Parse(Outputs["held"], CultureInfo.InvariantCulture);

	public string Context => Outputs["context"];

	/// <summary>Every batch's pieces, in order.</summary>
	public string Listed => string.Join(' ', Enumerable.Range(1, DiffStep.MaxBatches)
		.Select(n => Outputs[$"listed_{n}"]).Where(listed => listed.Length > 0));

	/// <summary>Each batch's pieces, batch 1 first.</summary>
	public List<string[]> ListedByBatch => [.. Enumerable.Range(1, Batches)
		.Select(n => Outputs[$"listed_{n}"].Split(' ', StringSplitOptions.RemoveEmptyEntries))];
}

/// <summary>
/// claude-review.yml's "Write the PR's diff" step (id: diff), run whole with bash -e -o pipefail -c as the workflow runs it, against a
/// real git repo, and the readers of what it writes: INDEX, the pieces and the context pieces.
/// </summary>
internal static partial class DiffStep
{
	public static WorkflowStep Step => WorkflowFiles.Step("claude-review.yml", "diff");

	/// <summary>The step's constant name, as its script sets it.</summary>
	public static int Constant(string name) => Constant(name, Step.Run);

	/// <summary>The constant name, as the script in run sets it.</summary>
	static int Constant(string name, string run)
	{
		var found = Regex.Match(run, $@"^\s*{name} = ([\d_]+)", RegexOptions.Multiline);
		Assert.True(found.Success, name);
		return int.Parse(found.Groups[1].Value.Replace("_", "", StringComparison.Ordinal), CultureInfo.InvariantCulture);
	}

	/// <summary>The Python's constants that the C# takes as --limits, each a limit of its own (not one derived from another).</summary>
	public static readonly string[] Limits = [
		"MAX_PIECE_BYTES", "MAX_PIECE_LINES", "MAX_READ_PIECES", "MAX_READ_BYTES", "MAX_BATCHES", "MAX_CONTEXT_PIECES", "MAX_CONTEXT_BYTES",
		"MAX_TOTAL_BYTES", "MAX_CHANGED_FILE_BYTES", "MAX_CONTEXT_USERS", "USERS_TIMEOUT",
	];

	// The line that runs the C#, which the limits seam adds --limits to.
	[GeneratedRegex(@"^([ \t]*exec dotnet ""\$steps"" diff)$", RegexOptions.Multiline)]
	private static partial Regex RunsTheCSharp();

	/// <summary>
	/// The limits seam: step with each constant its Python sets to other than the workflow's (WithConstant, Small, a one-second
	/// USERS_TIMEOUT) passed to the C# too, as --limits NAME=VALUE,... on the line that runs it, so the C# runs at the Python's limits.
	/// The workflow's own step never passes --limits (DiffLimitsTests).
	/// </summary>
	public static WorkflowStep WithLimits(WorkflowStep step)
	{
		ArgumentNullException.ThrowIfNull(step);
		// The workflow's step, read once: each Step reads and parses the workflow again.
		var workflow = Step.Run;
		var changed = Limits.Select(name => (Name: name, Value: Constant(name, step.Run)))
			.Where(limit => limit.Value != Constant(limit.Name, workflow)).ToList();
		if (changed.Count == 0)
			return step;
		Assert.Single(RunsTheCSharp().Matches(step.Run));
		var limits = string.Join(',', changed.Select(limit => $"{limit.Name}={limit.Value.ToString(CultureInfo.InvariantCulture)}"));
		return step with { Run = RunsTheCSharp().Replace(step.Run, "${1} --limits " + limits) };
	}

	public static readonly int MaxPieceBytes = Constant("MAX_PIECE_BYTES");
	public static readonly int MaxPieceLines = Constant("MAX_PIECE_LINES");
	public static readonly int MaxReadPieces = Constant("MAX_READ_PIECES");
	public static readonly int MaxReadBytes = Constant("MAX_READ_BYTES");
	public static readonly int MaxBatches = Constant("MAX_BATCHES");

	/// <summary>The step with its constant name set to value.</summary>
	public static WorkflowStep WithConstant(string name, int value, WorkflowStep? step = null)
	{
		step ??= Step;
		var pattern = new Regex($@"^(\s*{name} = )[\d_]+", RegexOptions.Multiline);
		Assert.Single(pattern.Matches(step.Run));
		return step with { Run = pattern.Replace(step.Run, "${1}" + value.ToString(CultureInfo.InvariantCulture)) };
	}

	public const string ExcludedHeading = "excluded (Copilot doesn't review these)";
	public const string HeldHeading = "held\t(nobody reads these here, so they hold the merge for a person)";

	static string IndexText(string folder) => File.ReadAllText(Path.Combine(folder, "INDEX"), Encoding.UTF8);

	/// <summary>INDEX's pieces, in order.</summary>
	public static OrderedDictionary<string, Piece> Index(string folder)
	{
		var pieces = new OrderedDictionary<string, Piece>(StringComparer.Ordinal);
		// A file row (it starts with a tab) belongs to the piece row above it, which always comes first.
		string? name = null;
		foreach (var row in IndexText(folder).Split('\n')[1..^1])
		{
			if (row is ExcludedHeading or HeldHeading)
				break;
			if (row.StartsWith('\t', StringComparison.Ordinal))
			{
				var parts = row.Split('\t', 3);
				pieces[name!].Files.Add((parts[1], parts[2]));
			}
			else
			{
				var parts = row.Split('\t');
				Assert.Equal(3, parts.Length);
				name = parts[0];
				pieces[name] = new Piece(parts[1], parts[2], []);
			}
		}
		return pieces;
	}

	/// <summary>The rows of INDEX's section under heading, as (kind or reason, path).</summary>
	static List<(string, string)> Section(string folder, string heading)
	{
		var rows = IndexText(folder).Split('\n')[..^1];
		var at = Array.IndexOf(rows, heading);
		if (at < 0)
			return [];
		return [.. rows[(at + 1)..].TakeWhile(row => row.StartsWith('\t', StringComparison.Ordinal)).Select(row => row.Split('\t', 3)).Select(parts => (parts[1], parts[2]))];
	}

	/// <summary>The paths INDEX lists as excluded, in no piece.</summary>
	public static List<string> ExcludedOf(string folder) => [.. Section(folder, ExcludedHeading).Select(row => row.Item2)];

	/// <summary>path: reason, for the files INDEX lists as holding the merge.</summary>
	public static Dictionary<string, string> HeldOf(string folder) =>
		Section(folder, HeldHeading).ToDictionary(row => row.Item2, row => row.Item1, StringComparer.Ordinal);

	/// <summary>path: (kind, read) for every file's diff in INDEX, a split file's parts under one path.</summary>
	public static Dictionary<string, (string Kind, string Read)> FilesOf(string folder)
	{
		var files = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
		foreach (var piece in Index(folder).Values)
			foreach (var (kind, path) in piece.Files)
				files[path.Split(" (part ")[0]] = (kind, piece.Read);
		return files;
	}

	/// <summary>The piece's bytes as a string of one char per byte (Latin-1), so string operations are byte operations.</summary>
	public static string Bytes(string path) => Encoding.Latin1.GetString(File.ReadAllBytes(path));

	/// <summary>Python's bytes.splitlines(keepends=True): a line ends at \n, \r or \r\n.</summary>
	static List<string> LinesKeepingEnds(string content)
	{
		var lines = new List<string>();
		var start = 0;
		for (var i = 0; i < content.Length; i++)
		{
			if (content[i] is not ('\n' or '\r'))
				continue;
			if (content[i] == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
				i++;
			lines.Add(content[start..(i + 1)]);
			start = i + 1;
		}
		if (start < content.Length)
			lines.Add(content[start..]);
		return lines;
	}

	/// <summary>Each file's diff in content: its diff --git line, and its body without "(continued)" hunk headers.</summary>
	public static List<(string Key, List<string> Body)> Segments(string content)
	{
		var found = new List<(string Key, List<string> Body, bool[] InHeader)>();
		foreach (var line in LinesKeepingEnds(content))
		{
			if (line.StartsWith("diff --git ", StringComparison.Ordinal))
				found.Add((line, [], [true]));
			else if (line.StartsWith("@@", StringComparison.Ordinal))
			{
				found[^1].InHeader[0] = false;
				if (!line.EndsWith("@@ (continued)\n", StringComparison.Ordinal))
					found[^1].Body.Add(line);
			}
			else if (!found[^1].InHeader[0])
				found[^1].Body.Add(line);
		}
		return [.. found.Select(segment => (segment.Key, segment.Body))];
	}

	/// <summary>body with each long line's later chunks, which may be in the next piece, joined back onto it.</summary>
	static List<string> Joined(List<string> body)
	{
		var lines = new List<string>();
		foreach (var line in body)
		{
			if (line.StartsWith("\\~ ", StringComparison.Ordinal))
				lines[^1] = lines[^1][..^1] + line[3..];
			else
				lines.Add(line);
		}
		return lines;
	}

	/// <summary>
	/// Every piece is within the limits, and together they hold every line of every reviewed file's diff, in order. A file INDEX lists as
	/// excluded is in no piece.
	/// </summary>
	public static void CheckPieces(string folder, byte[] diff)
	{
		var names = Directory.GetFiles(folder).Select(Path.GetFileName).Where(name => name != "INDEX").Order(StringComparer.Ordinal).ToList();
		Assert.Equal(Index(folder).Keys, names);
		Assert.All(names, name => Assert.Matches(@"^\d{3}\.diff$", name));
		var found = new Dictionary<string, List<string>>(StringComparer.Ordinal);
		foreach (var name in names)
		{
			var content = Bytes(Path.Combine(folder, name!));
			Assert.True(content.Length <= MaxPieceBytes && content.Count(c => c == '\n') <= MaxPieceLines, name);
			Assert.StartsWith("diff --git ", content, StringComparison.Ordinal);
			foreach (var (key, body) in Segments(content))
			{
				if (!found.TryGetValue(key, out var lines))
					found[key] = lines = [];
				lines.AddRange(body);
			}
		}
		var excluded = ExcludedOf(folder).Select(path => Encoding.Latin1.GetString(Encoding.UTF8.GetBytes($"diff --git a/{path} b/{path}\n"))).ToHashSet();
		var expected = new Dictionary<string, List<string>>(StringComparer.Ordinal);
		foreach (var (key, body) in Segments(Encoding.Latin1.GetString(diff)))
		{
			if (!excluded.Contains(key))
				expected[key] = body;
		}
		Assert.Equal(expected.Keys.Order(StringComparer.Ordinal), found.Keys.Order(StringComparer.Ordinal));
		foreach (var (key, body) in expected)
			Assert.True(body.SequenceEqual(Joined(found[key])), key);
	}

	/// <summary>Every context and added line sits where its hunk headers say, in the head's file.</summary>
	public static void CheckLineNumbers(string folder, DiffRepo repo, string head)
	{
		foreach (var name in Index(folder).Keys)
		{
			var content = Bytes(Path.Combine(folder, name));
			foreach (var (key, _) in Segments(content))
			{
				var lines = content[content.IndexOf(key, StringComparison.Ordinal)..].Split('\n');
				// git ends a path with a space in it with a tab.
				var path = Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(lines.First(line => line.StartsWith("+++ b/", StringComparison.Ordinal))[6..])).TrimEnd('\t');
				var file = Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(repo.Git("show", $"{head}:{path}"))).Split('\n');
				int? next = null;
				for (var at = 1; at < lines.Length; at++)
				{
					var line = lines[at];
					if (line.StartsWith("diff --git ", StringComparison.Ordinal))
						break;
					if (line.StartsWith("@@", StringComparison.Ordinal))
						next = int.Parse(HunkStart().Match(line).Groups[1].Value, CultureInfo.InvariantCulture);
					else if (next is { } number && line.Length > 0 && line[0] is ' ' or '+')
					{
						// A long line's first chunk is only the start of it; its later chunks take no number.
						var cut = at + 1 < lines.Length && lines[at + 1].StartsWith("\\~ ", StringComparison.Ordinal);
						var expected = file[number - 1];
						Assert.True(cut ? expected.StartsWith(line[1..], StringComparison.Ordinal) : expected == line[1..], $"{name} {path} {number}");
						next = number + 1;
					}
				}
			}
		}
	}

	/// <summary>Each context piece's text, by name.</summary>
	public static OrderedDictionary<string, string> ContextOf(DiffSplit split)
	{
		var pieces = new OrderedDictionary<string, string>(StringComparer.Ordinal);
		if (!Directory.Exists(split.ContextFolder))
			return pieces;
		foreach (var path in Directory.GetFiles(split.ContextFolder).Order(StringComparer.Ordinal))
			pieces[Path.GetFileName(path)] = File.ReadAllText(path, Encoding.UTF8);
		return pieces;
	}

	/// <summary>The "==> path (why) &lt;==" lines of every context piece, in order.</summary>
	public static List<string> Headers(DiffSplit split) =>
		[.. ContextHeader().Matches(string.Concat(ContextOf(split).Values)).Select(match => match.Groups[1].Value)];

	[GeneratedRegex(@"^@@ -\d+(?:,\d+)? \+(\d+)")]
	private static partial Regex HunkStart();

	[GeneratedRegex("^==> (.*) <==$", RegexOptions.Multiline)]
	private static partial Regex ContextHeader();
}

/// <summary>
/// A git repo in a temp folder for the diff step, with a base commit holding README.md. Its temp folder also holds each run's
/// RUNNER_TEMP and, when a test lays them out, a runner's work folder and _actions.
/// </summary>
internal sealed class DiffRepo : IDisposable
{
	readonly TempFolder scratch = new();
	readonly Dictionary<string, string> env;
	int runs;

	public DiffRepo()
	{
		Path = scratch.Folder("repo");
		env = GitEnvironment.Isolated(scratch.Folder("home"));
		// One date for every commit, so each commit's hash, which a GitShim log holds, is the same on every run (its recording, #7).
		env["GIT_AUTHOR_DATE"] = env["GIT_COMMITTER_DATE"] = "2026-01-01T00:00:00Z";
		Git("init", "-q", "-b", "main");
		// Every run of the step runs the C# too: built here, once per test run, so no timed run waits for the build.
		_ = ReviewStepsBuild.Folder;
		Base = Commit(new() { ["README.md"] = "readme\n" });
	}

	public string Path { get; }

	public string Base { get; set; }

	/// <summary>The runner's GITHUB_WORKSPACE, when a test lays one out.</summary>
	public string? Workspace { get; set; }

	/// <summary>A folder of this repo's temp folder, created.</summary>
	public string Folder(string name) => scratch.Folder(name);

	public string Git(params string[] args)
	{
		var result = Processes.Run("git", args, env, workingDirectory: Path);
		Assert.True(result.ExitCode == 0, $"git {string.Join(' ', args)}: {result.Stderr}");
		return result.Stdout;
	}

	public string Head => Git("rev-parse", "HEAD").Trim();

	/// <summary>Runs a bash script in the repo, with its git environment: for what an argument string can't hold, such as a path that isn't UTF-8.</summary>
	public void Bash(string script)
	{
		var result = Processes.Run("bash", ["-e", "-c", script], env, workingDirectory: Path);
		Assert.True(result.ExitCode == 0, $"bash: {result.Stderr}");
	}

	/// <summary>Writes files (a string as UTF-8, bytes as they are, null deletes one) and commits everything.</summary>
	public string Commit(Dictionary<string, object?> files)
	{
		foreach (var (name, content) in files)
		{
			var path = System.IO.Path.Combine(Path, name);
			Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
			switch (content)
			{
				case null:
					File.Delete(path);
					break;
				case byte[] bytes:
					File.WriteAllBytes(path, bytes);
					break;
				case string text:
					File.WriteAllText(path, text);
					break;
				default:
					throw new ArgumentException($"{name}: a file is a string, bytes or null", nameof(files));
			}
		}
		Git("add", "-A");
		Git("commit", "-q", "--allow-empty", "-m", "change");
		return Head;
	}

	/// <summary>Makes path (in the repo) a symbolic link to target.</summary>
	public void Link(string path, string target)
	{
		var at = System.IO.Path.Combine(Path, path);
		Directory.CreateDirectory(System.IO.Path.GetDirectoryName(at)!);
		File.CreateSymbolicLink(at, target);
	}

	/// <summary>The runner's work folder: GITHUB_WORKSPACE is work/repo/repo in it, and the actions it downloads are in work/_actions.</summary>
	public string Work => System.IO.Path.Combine(scratch.Path, "work");

	/// <summary>A runner's _actions holding one action, anthropics/act@v1, laid out as the runner downloads it; its folder.</summary>
	public string RunnerActions(Dictionary<string, string> files)
	{
		Workspace = Directory.CreateDirectory(System.IO.Path.Combine(Work, "repo", "repo")).FullName;
		var root = System.IO.Path.Combine(Work, "_actions", "anthropics", "act", "v1");
		foreach (var (name, content) in files)
		{
			var path = System.IO.Path.Combine(root, name);
			Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
			File.WriteAllText(path, content);
		}
		return root;
	}

	/// <summary>
	/// Runs the step for base...head, its Python and then the C# (Steps.RunStep), the C# at the Python's limits (DiffStep.WithLimits).
	/// extra adds to its environment (a PATH, say); step replaces the workflow's own. A recorded run (DiffParityTests) holds both to the
	/// diff step's recordings; any other holds the C#'s run to the Python's, byte for byte (Steps.RunAlike), until #7's last part
	/// removes the Python.
	/// </summary>
	public DiffSplit Split(string @base, string head, IReadOnlyDictionary<string, string>? extra = null, WorkflowStep? step = null,
		bool recorded = false)
	{
		step = DiffStep.WithLimits(step ?? DiffStep.Step);
		var runnerTemp = scratch.Folder($"run{++runs}");
		var output = System.IO.Path.Combine(runnerTemp, "output");
		File.WriteAllText(output, "");
		var stepEnv = new Dictionary<string, string>
		{
			["RUNNER_TEMP"] = runnerTemp,
			["GITHUB_OUTPUT"] = output,
			["BASE_SHA"] = @base,
			["HEAD_SHA"] = head,
		};
		if (Workspace is not null)
			stepEnv["GITHUB_WORKSPACE"] = Workspace;
		foreach (var (name, value) in extra ?? new Dictionary<string, string>())
			stepEnv[name] = value;

		var result = recorded ? Steps.RunStep(step, stepEnv, workingDirectory: Path) : Steps.RunAlike(step, stepEnv, workingDirectory: Path);

		Assert.True(result.ExitCode == 0, result.Stdout + result.Stderr);
		var outputs = StepOutputs.Read(output);
		string[] expected = [
			.. Enumerable.Range(1, DiffStep.MaxBatches).SelectMany(n => (string[])[$"pieces_{n}", $"listed_{n}", $"note_{n}"]),
			"batches", "skipped", "held", "context",
		];
		Assert.Equal(expected, outputs.Keys);
		var review = System.IO.Path.Combine(runnerTemp, "claude-review");
		return new DiffSplit(outputs, System.IO.Path.Combine(review, "diff"), File.ReadAllBytes(System.IO.Path.Combine(review, "pr.diff")),
			System.IO.Path.Combine(review, "context"), result.Stdout);
	}

	public void Dispose() => scratch.Dispose();
}

/// <summary>The checked-in git in Fakes/GitShim, in front of PATH: it records the greps the step runs and can make them fail or hang.</summary>
internal sealed class GitShim : IDisposable
{
	readonly TempFolder records = new();

	public GitShim(string mode = "pass") => Env = new Dictionary<string, string>
	{
		["PATH"] = Fakes.OnPath("GitShim"),
		["SHIM_DIR"] = records.Path,
		["SHIM_MODE"] = mode,
		["REAL_GIT"] = RequiredTools.Require("git"),
	};

	public IReadOnlyDictionary<string, string> Env { get; }

	IEnumerable<string> Recorded(string prefix) =>
		Directory.GetFiles(records.Path, prefix + ".*").OrderBy(path => int.Parse(Path.GetExtension(path)[1..], CultureInfo.InvariantCulture));

	/// <summary>Each grep's arguments, in the order they were run.</summary>
	public List<string[]> Greps() => [.. Recorded("grep").Select(path => File.ReadAllText(path, Encoding.UTF8).Split('\n')[..^1])];

	/// <summary>The stems each grep's -f file held, in the order the greps ran.</summary>
	public List<HashSet<string>> Stems() =>
		[.. Recorded("stems").Select(path => File.ReadAllText(path, Encoding.UTF8).Split('\n').Where(stem => stem.Length > 0).ToHashSet(StringComparer.Ordinal))];

	public void Dispose() => records.Dispose();
}
