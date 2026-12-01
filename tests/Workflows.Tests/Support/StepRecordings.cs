using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Workflows.Tests.Support;

/// <summary>
/// The recordings of claude-review.yml's six Python steps (#7): what each run of one of them printed, its exit code and the files it
/// wrote, for every run a test makes, so the C# that replaces a step is held to what the Python did, byte for byte.
/// <para>
/// <see cref="Steps.RunStep"/> starts one for each run of a recorded step. With WORKFLOWS_TESTS_RECORD=1 in the test host's environment,
/// the run is written to Recorded/&lt;step&gt;/&lt;test&gt;-&lt;n&gt;/ under tests/Workflows.Tests/ClaudeReview, replacing what was there;
/// otherwise the run must match that recording, and a run with none fails. &lt;test&gt; is a hash of the test's display name, and n counts
/// the test's runs of the step from 1.
/// </para>
/// <para>
/// A recording holds test (the display name), code, stdout, stderr and files: one line for each file the run created or changed
/// ("M &lt;n&gt; &lt;path&gt;", its bytes in files/&lt;n&gt;) or removed ("D &lt;path&gt;"), path a JSON string. The files looked at are those
/// under the working directory (work), and each env value that is an absolute path outside the checkout (named for its variable); a
/// .git folder is left out. Two things differ from run to run, so both sides are written with them replaced, by order of first
/// appearance: a temp folder (&lt;TMP1&gt;, ...), and a random token (the hex of an EOF_, REVIEW-NOTES- or RESOLVED-THREADS- delimiter
/// and of a ::stop-commands:: token, &lt;R1&gt;, ...) that appears in none of the run's inputs. A part over <see cref="MaxKept"/> bytes
/// (a diff piece, say) is kept as &lt;name&gt;.sha256, its SHA-256 and length, so the recordings stay small and still pin every byte. The
/// GitShim's copy of git grep's -f file is kept with its lines sorted: the Python writes them from a set, in an order that changes. A
/// Python traceback in stderr keeps its first and last lines: its frames name the interpreter's files, which change with its version.
/// </para>
/// </summary>
internal sealed partial class StepRecordings
{
	/// <summary>The recorded steps, by id, or name for the one with no id, and the folder each records into.</summary>
	static readonly Dictionary<string, string> Recorded = new(StringComparer.Ordinal)
	{
		["check"] = "check",
		["diff"] = "diff",
		["resolved"] = "resolved",
		["notes"] = "notes",
		["answer"] = "answer",
		["Warn when Claude didn't review"] = "warn",
	};

	static readonly ConcurrentDictionary<string, int> RunsByTest = new(StringComparer.Ordinal);

	// Each display name's test, so two tests that share one (whose runs would share recordings) fail instead.
	static readonly ConcurrentDictionary<string, string> TestsByName = new(StringComparer.Ordinal);

	// The most bytes a part of a recording keeps as they are; a bigger one keeps its SHA-256 and length, which hold it to the same bytes.
	internal const int MaxKept = 16 * 1024;

	// Bytes as Latin-1 characters, one each, so a regex can work on any bytes and give them back unchanged.
	static readonly Encoding Bytes = Encoding.Latin1;

	public static string Folder => Repo.Path("tests", "Workflows.Tests", "ClaudeReview", "Recorded");

	static bool Recording => Environment.GetEnvironmentVariable("WORKFLOWS_TESTS_RECORD") == "1";

	readonly string folder;
	readonly string test;
	readonly List<(string Label, string Path)> roots;
	readonly Dictionary<string, byte[]> before;
	readonly string inputs;

	StepRecordings(string folder, string test, List<(string, string)> roots, Dictionary<string, byte[]> before, string inputs)
	{
		this.folder = folder;
		this.test = test;
		this.roots = roots;
		this.before = before;
		this.inputs = inputs;
	}

	/// <summary>The folder a step's runs are recorded in, or null for a step that isn't recorded.</summary>
	internal static string? StepFolder(WorkflowStep step) =>
		step.Workflow == "claude-review.yml" && (step.Id ?? step.Name) is { } key && Recorded.TryGetValue(key, out var name) ? name : null;

	/// <summary>A recording of this run of step, taken before it runs, or null for a step that isn't recorded.</summary>
	public static StepRecordings? Start(WorkflowStep step, IReadOnlyDictionary<string, string> env, string? stdin, string workingDirectory)
	{
		if (StepFolder(step) is not { } name)
			return null;
		var test = TestContext.Current.Test?.TestDisplayName
			?? throw new InvalidOperationException($"a run of claude-review.yml's {name} step is recorded, so it must run in a test");
		var id = TestContext.Current.Test!.UniqueID;
		if (TestsByName.GetOrAdd(test, id) != id)
			throw new InvalidOperationException($"two tests are named {test}, so their runs can't be told apart in the recordings");
		var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(test)))[..16];
		var run = RunsByTest.AddOrUpdate($"{name}/{test}", 1, (_, n) => n + 1);
		var folder = Path.Combine(Folder, name, $"{hash}-{run.ToString(CultureInfo.InvariantCulture)}");

		var roots = Roots(env, workingDirectory);
		var before = Snapshot(roots);
		var inputs = new StringBuilder(stdin ?? "");
		foreach (var value in env.Values)
			inputs.Append('\n').Append(value);
		foreach (var content in before.Values)
			inputs.Append('\n').Append(Bytes.GetString(content));
		return new StepRecordings(folder, test, roots, before, inputs.ToString());
	}

	/// <summary>Writes the run's recording, or checks it against the one written before.</summary>
	public void Finish(ProcessResult result)
	{
		var after = Snapshot(roots);
		var made = Made(result, after);
		if (Recording)
		{
			Write(made);
			return;
		}
		if (!Directory.Exists(folder))
			Assert.Fail($"No recording of this run at {folder} ({test}). Record one with WORKFLOWS_TESTS_RECORD=1 while the step is still Python.");
		var problems = Compare(made);
		Assert.True(problems.Count == 0, $"The run differs from its recording at {folder}:\n{string.Join("\n", problems)}");
	}

	/// <summary>The run as its recording's files (relative path: bytes).</summary>
	SortedDictionary<string, byte[]> Made(ProcessResult result, Dictionary<string, byte[]> after)
	{
		var changed = after.Where(file => !before.TryGetValue(file.Key, out var old) || !old.AsSpan().SequenceEqual(file.Value))
			.OrderBy(file => file.Key, StringComparer.Ordinal).ToList();
		var removed = before.Keys.Where(key => !after.ContainsKey(key)).Order(StringComparer.Ordinal).ToList();

		// One normalizer across every part, in a fixed order, so a token is numbered where it first appears in the run as a whole.
		var normalizer = new Normalizer(inputs);
		var files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal)
		{
			["test"] = Encoding.UTF8.GetBytes(test + "\n"),
			["code"] = Encoding.UTF8.GetBytes(result.ExitCode.ToString(CultureInfo.InvariantCulture) + "\n"),
			["stdout"] = normalizer.Apply(Encoding.UTF8.GetBytes(result.Stdout)),
			["stderr"] = normalizer.Apply(Encoding.UTF8.GetBytes(WithoutFrames(result.Stderr))),
		};
		var manifest = new StringBuilder();
		var n = 0;
		foreach (var (path, content) in changed)
		{
			n++;
			var number = n.ToString("D4", CultureInfo.InvariantCulture);
			manifest.Append(CultureInfo.InvariantCulture, $"M {number} {JsonSerializer.Serialize(path)}\n");
			files[$"files/{number}"] = normalizer.Apply(Unordered().IsMatch(path) ? SortedLines(content) : content);
		}
		foreach (var path in removed)
			manifest.Append(CultureInfo.InvariantCulture, $"D {JsonSerializer.Serialize(path)}\n");
		files["files.txt"] = Encoding.UTF8.GetBytes(manifest.ToString());
		Condense(files);
		return files;
	}

	/// <summary>content's lines, sorted by their bytes, each ending with a newline.</summary>
	internal static byte[] SortedLines(byte[] content)
	{
		var text = Bytes.GetString(content);
		var lines = text.Split('\n').ToList();
		if (lines[^1].Length == 0)
			lines.RemoveAt(lines.Count - 1);
		lines.Sort(StringComparer.Ordinal);
		return Bytes.GetBytes(string.Concat(lines.Select(line => line + "\n")));
	}

	// A Python traceback's frames, which name the interpreter's own files and lines, so they change with its version; the exception
	// line after them is kept.
	internal static string WithoutFrames(string stderr) => Frames().Replace(stderr, "$1  (frames left out)\n");

	[GeneratedRegex(@"^(Traceback \(most recent call last\):\n)(?: .*\n)+", RegexOptions.Multiline)]
	private static partial Regex Frames();

	// A file whose lines are a set, written in an order that changes from run to run: the GitShim's copy of the diff step's git grep -f
	// file, whose stems Python writes from a set, in its hash order.
	[GeneratedRegex(@"\ASHIM_DIR/stems\.[0-9]+\z")]
	private static partial Regex Unordered();

	/// <summary>Replaces each part over <see cref="MaxKept"/> bytes with &lt;name&gt;.sha256: its SHA-256 and its length.</summary>
	internal static void Condense(SortedDictionary<string, byte[]> files)
	{
		foreach (var (name, content) in files.Where(part => part.Value.Length > MaxKept).ToList())
		{
			files.Remove(name);
			files[name + ".sha256"] = Encoding.UTF8.GetBytes($"{Convert.ToHexStringLower(SHA256.HashData(content))} {content.Length.ToString(CultureInfo.InvariantCulture)}\n");
		}
	}

	void Write(SortedDictionary<string, byte[]> files)
	{
		if (Directory.Exists(folder))
			Directory.Delete(folder, recursive: true);
		foreach (var (name, content) in files)
		{
			var path = Path.Combine(folder, name);
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, content);
		}
	}

	List<string> Compare(SortedDictionary<string, byte[]> made)
	{
		var problems = new List<string>();
		var recorded = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
			.ToDictionary(path => Path.GetRelativePath(folder, path).Replace('\\', '/'), File.ReadAllBytes, StringComparer.Ordinal);
		foreach (var name in recorded.Keys.Union(made.Keys).Order(StringComparer.Ordinal))
		{
			if (!made.TryGetValue(name, out var actual))
				problems.Add($"{name}: recorded, but this run has none");
			else if (!recorded.TryGetValue(name, out var expected))
				problems.Add($"{name}: this run has it, but the recording doesn't:\n{Encoding.UTF8.GetString(actual)}");
			else if (!expected.AsSpan().SequenceEqual(actual))
				problems.Add($"{name} differs:\n{FirstDifference(expected, actual)}");
		}
		return problems;
	}

	/// <summary>The first line where actual differs from expected, with both.</summary>
	internal static string FirstDifference(byte[] expected, byte[] actual)
	{
		var want = Encoding.UTF8.GetString(expected).Split('\n');
		var got = Encoding.UTF8.GetString(actual).Split('\n');
		for (var i = 0; i < Math.Max(want.Length, got.Length); i++)
		{
			var a = i < want.Length ? want[i] : "(no line)";
			var b = i < got.Length ? got[i] : "(no line)";
			if (a != b)
				return $"  line {i + 1}, recorded: {Shown(a)}\n  line {i + 1}, this run: {Shown(b)}";
		}
		return $"  the same lines, {expected.Length} bytes recorded and {actual.Length} in this run";
	}

	static string Shown(string line) => JsonSerializer.Serialize(line.Length > 300 ? line[..300] + "..." : line);

	/// <summary>
	/// The folders and files whose changes are the run's: the working directory as work, then each env value that is an absolute path
	/// outside the checkout, named for its variable, and none inside another.
	/// </summary>
	internal static List<(string Label, string Path)> Roots(IReadOnlyDictionary<string, string> env, string workingDirectory)
	{
		var found = new List<(string Label, string Path)> { ("work", Processes.Resolved(workingDirectory)) };
		var checkout = Processes.Resolved(Repo.Root);
		foreach (var (name, value) in env.OrderBy(pair => pair.Key, StringComparer.Ordinal))
		{
			if (name == "PATH" || !Path.IsPathRooted(value) || value.Contains('\n', StringComparison.Ordinal))
				continue;
			var full = Processes.Resolved(value);
			if (Under(full, checkout) || full == "/" || !(File.Exists(full) || Directory.Exists(full) || Directory.Exists(Path.GetDirectoryName(full))))
				continue;
			found.Add((name, full));
		}
		return found.Where(root => !found.Any(other => other.Path != root.Path && Under(root.Path, other.Path))).ToList();
	}

	static bool Under(string path, string folder) =>
		path == folder || path.StartsWith(folder.TrimEnd('/') + "/", StringComparison.Ordinal);

	/// <summary>Every regular file under the roots, keyed label/relative path, .git folders left out; a symlink by its target.</summary>
	internal static Dictionary<string, byte[]> Snapshot(List<(string Label, string Path)> roots)
	{
		var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
		foreach (var (label, path) in roots)
		{
			if (File.Exists(path) || new FileInfo(path).LinkTarget is not null)
			{
				files[label] = Content(path);
				continue;
			}
			if (!Directory.Exists(path))
				continue;
			var pending = new Stack<string>([path]);
			while (pending.TryPop(out var folder))
			{
				foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos())
				{
					if (entry.Name == ".git")
						continue;
					if (entry is DirectoryInfo && entry.LinkTarget is null)
						pending.Push(entry.FullName);
					else
						files[$"{label}/{Path.GetRelativePath(path, entry.FullName)}"] = Content(entry.FullName);
				}
			}
		}
		return files;
	}

	static byte[] Content(string path)
	{
		var info = new FileInfo(path);
		if (info.LinkTarget is { } target)
			return Encoding.UTF8.GetBytes($"-> {target}");
		try
		{
			return (info.UnixFileMode & UnixFileMode.UserRead) == 0 ? Encoding.UTF8.GetBytes("(unreadable)") : File.ReadAllBytes(path);
		}
		catch (IOException)
		{
			// A FIFO or a socket a test laid out: its kind is all that is compared.
			return Encoding.UTF8.GetBytes("(not a regular file)");
		}
	}

	/// <summary>Replaces what differs from run to run with numbered placeholders, by order of first appearance.</summary>
	internal sealed partial class Normalizer(string inputs)
	{
		readonly Dictionary<string, string> folders = new(StringComparer.Ordinal);
		readonly Dictionary<string, string> tokens = new(StringComparer.Ordinal);

		// A folder directly under the system's temp folder, as its path names it or with every link followed (/private/tmp on macOS).
		static readonly Regex TempFolder = new(
			"(?:" + string.Join('|', new[] { Path.GetTempPath(), Processes.Resolved(Path.GetTempPath()) }
				.Select(path => Regex.Escape(path.TrimEnd('/'))).Distinct(StringComparer.Ordinal).OrderByDescending(path => path.Length))
			+ @")/[^/\s""'\\:]+", RegexOptions.CultureInvariant);

		public byte[] Apply(byte[] content)
		{
			var text = Bytes.GetString(content);
			text = TempFolder.Replace(text, match => Number(folders, match.Value, "TMP"));
			text = RandomToken().Replace(text, match =>
			{
				var token = match.Groups["hex"].Value;
				return inputs.Contains(token, StringComparison.Ordinal)
					? match.Value
					: match.Value[..(match.Groups["hex"].Index - match.Index)] + Number(tokens, token, "R");
			});
			return Bytes.GetBytes(text);
		}

		static string Number(Dictionary<string, string> seen, string value, string kind)
		{
			if (!seen.TryGetValue(value, out var placeholder))
				seen[value] = placeholder = $"<{kind}{(seen.Count + 1).ToString(CultureInfo.InvariantCulture)}>";
			return placeholder;
		}

		// A delimiter's or a stop-commands token's random hex.
		[GeneratedRegex(@"(?:EOF_|REVIEW-NOTES-|RESOLVED-THREADS-)(?<hex>[0-9a-f]{16})(?![0-9a-f])|(?<![0-9a-f])(?<hex>[0-9a-f]{32})(?![0-9a-f])")]
		private static partial Regex RandomToken();
	}
}
