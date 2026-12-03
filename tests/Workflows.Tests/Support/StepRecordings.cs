using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Workflows.Tests.Support;

/// <summary>
/// The recordings of claude-review.yml's Python steps that #7 ports to claude_review_steps.cs: what each run printed, its exit code and
/// the files it wrote, for every run a test makes, so the C# is held to what the Python did, byte for byte, and still is once the Python
/// is gone. Each port records its own steps, in the PR that ports them.
/// <para>
/// <see cref="Steps.RunStep"/> runs a ported step twice, its Python and then the C#, and holds both to the step's recording. With
/// WORKFLOWS_TESTS_RECORD=1 in the test host's environment, the Python's run is recorded, replacing the test's runs in the recording, and
/// the C#'s is held to it; otherwise each must match the recording, and a run with none fails.
/// </para>
/// <para>
/// A step's recordings are under tests/Workflows.Tests/ClaudeReview/Recorded/&lt;step&gt;, one file per test method,
/// &lt;method&gt;.jsonl, so each stays within one of Claude Review's diff pieces however many tests the step gets: one JSON line per run,
/// sorted by test (its display name, without the Workflows.Tests. namespace) and run (the test's runs of the step, from 1), each with the run's code, stdout, stderr and files: each file the run
/// created or changed, by path, as its text, or {"base64": ...} when it isn't UTF-8, and null for each it removed. The files looked at are
/// those under the working directory (work), and each env value that is an absolute path outside the checkout (named for its variable);
/// a .git folder is left out. Two things differ from run to run, so both are written with them replaced, by order of first appearance:
/// a temp folder (&lt;TMP1&gt;, ...), and a random token (the hex of an EOF_, REVIEW-NOTES- or RESOLVED-THREADS- delimiter, or of a ::stop-commands:: token, &lt;R1&gt;,
/// ...) that appears in none of the run's inputs. A Python traceback in stderr keeps its first and last lines (<see cref="WithoutFrames"/>):
/// its frames name the interpreter's files, which change with its version. A part over <see cref="MaxKept"/> bytes is kept as {"sha256": ..., "length": ..., "runs": ...}: the hash and
/// length still pin every byte, and the runs (<see cref="Runs"/>) are its text with each long run of one character as {c*count}, so a
/// reviewer can read it and a run that differs is shown at the first line of the runs that does.
/// </para>
/// </summary>
internal sealed partial class StepRecordings
{
	/// <summary>The ported steps, by id, or name for one with no id, and the name of each one's recording.</summary>
	static readonly Dictionary<string, string> Recorded = new(StringComparer.Ordinal)
	{
		["check"] = "check",
		["resolved"] = "resolved",
		["diff"] = "diff",
		["notes"] = "notes",
		["Warn when Claude didn't review"] = "warn",
		["answer"] = "answer",
	};

	/// <summary>
	/// The build that holds a ported step's port, which its C# run gets in RUNNER_TEMP: post_claude_review.cs's for the answer check
	/// (#7 part D), claude_review_steps.cs's for the others; null for a step that isn't ported.
	/// </summary>
	internal static ScriptBuild? Build(WorkflowStep step) => StepName(step) switch
	{
		null => null,
		"answer" => PostScriptBuild.Build,
		_ => ReviewStepsBuild.Build,
	};

	static readonly ConcurrentDictionary<string, int> RunsByTest = new(StringComparer.Ordinal);

	// Each display name's test, so two tests that share one (whose runs would share recordings) fail instead.
	static readonly ConcurrentDictionary<string, string> TestsByName = new(StringComparer.Ordinal);

	// The recordings as read, by file, then by test and run.
	static readonly ConcurrentDictionary<string, Lazy<Dictionary<(string Test, int Run), string>>> Read = new(StringComparer.Ordinal);

	// The tests whose earlier runs this process has dropped from a recording, by step and test, and the lock for writing one.
	static readonly HashSet<string> Rewritten = new(StringComparer.Ordinal);
	static readonly Lock Writing = new();

	// The most bytes a part of a recording keeps as they are; a bigger one keeps its SHA-256 and length, which hold it to the same bytes.
	internal const int MaxKept = 4 * 1024;

	// The fewest repeats of a character that a hashed part's runs show as {c*count}.
	internal const int MinRun = 8;

	// The most bytes of a hashed part's runs that are kept: their end, where a cut and the closing delimiter are.
	internal const int MaxShown = 1024;

	// Bytes as Latin-1 characters, one each, so a regex can work on any bytes and give them back unchanged.
	static readonly Encoding Bytes = Encoding.Latin1;

	static readonly UTF8Encoding StrictUtf8 = new(false, true);

	static readonly JsonWriterOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

	public static string Folder => Repo.Path("tests", "Workflows.Tests", "ClaudeReview", "Recorded");

	static bool Recording => Environment.GetEnvironmentVariable("WORKFLOWS_TESTS_RECORD") == "1";

	readonly string name;
	readonly string test;
	readonly int run;

	StepRecordings(string name, string test, int run)
	{
		this.name = name;
		this.test = test;
		this.run = run;
	}

	/// <summary>The name of a step's recording, or null for a step that isn't recorded.</summary>
	internal static string? StepName(WorkflowStep step) =>
		step.Workflow == "claude-review.yml" && (step.Id ?? step.Name) is { } key && Recorded.TryGetValue(key, out var name) ? name : null;

	// The namespace every test's display name starts with, which a recording leaves out of each line's test: on every line, it would
	// only add bytes to the recording's diff piece.
	const string Namespace = "Workflows.Tests.";

	/// <summary>A test's name in a recording: its display name, without <see cref="Namespace"/>.</summary>
	internal static string TestName(string displayName) =>
		displayName.StartsWith(Namespace, StringComparison.Ordinal) ? displayName[Namespace.Length..] : displayName;

	/// <summary>The recording of this run of step, or null for a step that isn't recorded.</summary>
	public static StepRecordings? For(WorkflowStep step)
	{
		if (StepName(step) is not { } name)
			return null;
		var test = TestName(TestContext.Current.Test?.TestDisplayName
			?? throw new InvalidOperationException($"a run of claude-review.yml's {name} step is recorded, so it must run in a test"));
		var id = TestContext.Current.Test!.UniqueID;
		if (TestsByName.GetOrAdd(test, id) != id)
			throw new InvalidOperationException($"two tests are named {test}, so their runs can't be told apart in the recordings");
		return new StepRecordings(name, test, RunsByTest.AddOrUpdate($"{name}/{test}", 1, (_, n) => n + 1));
	}

	string File => Path.Combine(Folder, name, FileName(test));

	/// <summary>The name of the recording that holds a test's runs: its method's, from its name, without the class or a theory's data.</summary>
	internal static string FileName(string test)
	{
		ArgumentNullException.ThrowIfNull(test);
		var method = test.IndexOf('(', StringComparison.Ordinal) is var data and >= 0 ? test[..data] : test;
		return method[(method.LastIndexOf('.', StringComparison.Ordinal) + 1)..] + ".jsonl";
	}

	/// <summary>Takes what the files under roots hold before a run, to tell what it changed.</summary>
	public static Before Take(IReadOnlyDictionary<string, string> env, string? stdin, string workingDirectory)
	{
		var roots = Roots(env, workingDirectory);
		var files = Snapshot(roots);
		var inputs = new StringBuilder(stdin ?? "");
		foreach (var value in env.Values)
			inputs.Append('\n').Append(value);
		foreach (var content in files.Values)
			inputs.Append('\n').Append(Bytes.GetString(content));
		return new Before(roots, files, Folders(roots), inputs.ToString());
	}

	/// <summary>What the files under the roots held before a run.</summary>
	internal sealed record Before(List<(string Label, string Path)> Roots, Dictionary<string, byte[]> Files, HashSet<string> Folders, string Inputs)
	{
		/// <summary>Puts the files back as they were: removes each the run made, folders included, and writes back each it changed.</summary>
		public void Restore()
		{
			var after = Snapshot(Roots);
			foreach (var (path, content) in after)
			{
				if (!Files.TryGetValue(path, out var old))
					System.IO.File.Delete(Full(path));
				else if (!old.AsSpan().SequenceEqual(content))
					WriteBack(Full(path), old);
			}
			foreach (var (path, content) in Files.Where(file => !after.ContainsKey(file.Key)))
				System.IO.File.WriteAllBytes(Full(path), content);
			foreach (var folder in StepRecordings.Folders(Roots).Except(Folders).OrderByDescending(path => path.Length))
				Directory.Delete(folder, recursive: true);
		}

		/// <summary>
		/// Writes content back over the file at path. An executable goes back through
		/// <see cref="Executables.Write(string, byte[], UnixFileMode)"/> with the mode it has, so the test host never holds a write handle on a
		/// file the next run may start (#283): a fake that rewrote itself in the Python's run is put back before the C#'s starts it. Any
		/// other file is written over in place as before, and so is a link: its snapshot is the text "-> target", which the write puts
		/// through the link into the file it points at. That doesn't put a retargeted link back, and when the file it now points at is
		/// executable it is a write in the host over an executable, the kind #310 tracks; it is older than #283.
		/// </summary>
		static void WriteBack(string path, byte[] content)
		{
			const UnixFileMode Execute = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
			if (!OperatingSystem.IsWindows() && new FileInfo(path).LinkTarget is null && (System.IO.File.GetUnixFileMode(path) & Execute) != 0)
				Executables.Write(path, content, System.IO.File.GetUnixFileMode(path));
			else
				System.IO.File.WriteAllBytes(path, content);
		}

		string Full(string key)
		{
			var slash = key.IndexOf('/', StringComparison.Ordinal);
			var label = slash < 0 ? key : key[..slash];
			var root = Roots.Single(root => root.Label == label).Path;
			return slash < 0 ? root : Path.Combine(root, key[(slash + 1)..]);
		}
	}

	/// <summary>A run of a ported step that nothing records, whose C# is held to its Python (<see cref="Steps.RunAlike"/>).</summary>
	public static LiveRun Live(WorkflowStep step)
	{
		ArgumentNullException.ThrowIfNull(step);
		// Named apart from the step's recording, so no part is hashed only: a part that differs shows as its runs.
		return new LiveRun(new StepRecordings((StepName(step)
			?? throw new ArgumentException($"{step.Workflow}'s \"{step.Id ?? step.Name}\" isn't a step #7 ports, so it has no C# to run", nameof(step)))
			+ " (live)", "live", 1));
	}

	/// <summary>The Python's run of a step and the C#'s, each as its recording's line would be, the C#'s held to the Python's.</summary>
	internal sealed class LiveRun(StepRecordings lines)
	{
		Before? before;
		string? python;

		/// <summary>What the files held before the run that comes next.</summary>
		public void Taken(Before files) => before = files;

		public void Python(ProcessResult result) => python = lines.Line(before!, result);

		public void CSharp(ProcessResult result)
		{
			var line = lines.Line(before!, result);
			Assert.True(python == line, $"The C#'s run differs from the Python's:\n{Differences(python!, line)}");
		}
	}

	/// <summary>The Python's run: recorded, or held to the recording.</summary>
	public void Python(Before before, ProcessResult result)
	{
		var line = Line(before, result);
		if (Recording)
		{
			Write(line);
			return;
		}
		Check(line, "The Python's run");
	}

	/// <summary>
	/// The C#'s run, held to the recording (the Python's run just written, when recording). With exceptStderr, every part but stderr, and
	/// only for a run whose recorded stderr is a Python traceback and nothing else (<see cref="Steps.RunStepWithATraceback"/>). That's
	/// team decision Q31 a: exit code, stdout and files always match byte for byte, and stderr does too unless the Python's is a traceback.
	/// </summary>
	public void CSharp(Before before, ProcessResult result, bool exceptStderr = false) =>
		Check(Line(before, result), "The C#'s run", exceptStderr);

	void Check(string line, string which, bool exceptStderr = false)
	{
		var recorded = Recording ? Load(File)
			: Read.GetOrAdd(File, file => new(() => Load(file))).Value;
		if (!recorded.TryGetValue((test, run), out var expected))
			Assert.Fail($"No recording of run {run} of {test} in {File}. Record one with WORKFLOWS_TESTS_RECORD=1.");
		if (exceptStderr)
			(expected, line) = ExemptStderr(expected, line);
		Assert.True(expected == line, $"{which} differs from run {run} of its recording in {File}:\n{Differences(expected, line)}");
	}

	/// <summary>
	/// A recorded line and a run's, each with its stderr left out (Q31 a), when the recorded stderr is a traceback and nothing else
	/// (<see cref="IsTraceback"/>); any other recorded stderr fails, so the exemption can't cover a stderr that must match.
	/// </summary>
	internal static (string Expected, string Line) ExemptStderr(string expected, string line)
	{
		using (var document = JsonDocument.Parse(expected))
		{
			var stderr = document.RootElement.GetProperty("stderr").GetString() ?? "";
			Assert.True(IsTraceback(stderr), $"stderr is exempt only when the Python's is a traceback (Q31 a), and this run's isn't:\n{stderr}");
		}
		return (WithoutStderr(expected), WithoutStderr(line));
	}

	/// <summary>Whether stderr, as recorded (<see cref="WithoutFrames"/>), is one Python traceback and nothing before or after it.</summary>
	internal static bool IsTraceback(string stderr) => OnlyATraceback().IsMatch(stderr);

	[GeneratedRegex(@"\ATraceback \(most recent call last\):\n  \(frames left out\)\n[A-Za-z_][\w.]*(?:: [^\n]*)?\n\z")]
	private static partial Regex OnlyATraceback();

	/// <summary>A recording's line with its stderr left out, so the rest can be compared without it.</summary>
	internal static string WithoutStderr(string line)
	{
		using var document = JsonDocument.Parse(line);
		using var buffer = new MemoryStream();
		using (var json = new Utf8JsonWriter(buffer, Compact))
		{
			json.WriteStartObject();
			foreach (var property in document.RootElement.EnumerateObject().Where(property => property.Name != "stderr"))
				property.WriteTo(json);
			json.WriteEndObject();
		}
		return Encoding.UTF8.GetString(buffer.ToArray());
	}

	/// <summary>stderr with each Python traceback's frames left out, so it holds whatever the interpreter's version.</summary>
	internal static string WithoutFrames(string stderr) => Frames().Replace(stderr, "$1  (frames left out)\n");

	[GeneratedRegex(@"^(Traceback \(most recent call last\):\n)(?: .*\n)+", RegexOptions.Multiline)]
	private static partial Regex Frames();

	static Dictionary<(string Test, int Run), string> Load(string file)
	{
		var lines = new Dictionary<(string, int), string>();
		if (!System.IO.File.Exists(file))
			return lines;
		foreach (var line in System.IO.File.ReadAllLines(file, StrictUtf8))
		{
			using var document = JsonDocument.Parse(line);
			lines[(document.RootElement.GetProperty("test").GetString()!, document.RootElement.GetProperty("run").GetInt32())] = line;
		}
		return lines;
	}

	void Write(string line)
	{
		lock (Writing)
		{
			var lines = Load(File);
			if (Rewritten.Add($"{name}/{test}"))
			{
				foreach (var key in lines.Keys.Where(key => key.Test == test).ToList())
					lines.Remove(key);
			}
			lines[(test, run)] = line;
			Directory.CreateDirectory(Path.GetDirectoryName(File)!);
			System.IO.File.WriteAllText(File, string.Concat(lines.OrderBy(pair => pair.Key.Test, StringComparer.Ordinal).ThenBy(pair => pair.Key.Run)
				.Select(pair => pair.Value + "\n")), StrictUtf8);
		}
	}

	/// <summary>The run as its recording's line.</summary>
	string Line(Before before, ProcessResult result)
	{
		var after = Snapshot(before.Roots);
		var changed = after.Where(file => !before.Files.TryGetValue(file.Key, out var old) || !old.AsSpan().SequenceEqual(file.Value))
			.OrderBy(file => file.Key, StringComparer.Ordinal).ToList();
		var removed = before.Files.Keys.Where(key => !after.ContainsKey(key)).Order(StringComparer.Ordinal).ToList();

		// One normalizer across every part, in a fixed order, so a token is numbered where it first appears in the run as a whole.
		var normalizer = new Normalizer(before.Inputs);
		var stdout = normalizer.Apply(Encoding.UTF8.GetBytes(result.Stdout));
		var stderr = normalizer.Apply(Encoding.UTF8.GetBytes(WithoutFrames(result.Stderr)));
		var files = changed.Select(file => (file.Key, normalizer.Apply(Unordered().IsMatch(file.Key) ? Sorted(file.Value) : file.Value))).ToList();

		using var buffer = new MemoryStream();
		using (var json = new Utf8JsonWriter(buffer, Compact))
		{
			json.WriteStartObject();
			json.WriteString("test", test);
			json.WriteNumber("run", run);
			json.WriteNumber("code", result.ExitCode);
			json.WritePropertyName("stdout");
			Part(json, stdout, KeepsRuns);
			json.WritePropertyName("stderr");
			Part(json, stderr, KeepsRuns);
			json.WriteStartObject("files");
			foreach (var (path, content) in files)
			{
				json.WritePropertyName(path);
				Part(json, content, KeepsRuns, hashed: AlwaysHashed().IsMatch(path) && HashOnly.Contains(name));
			}
			foreach (var path in removed)
				json.WriteNull(path);
			json.WriteEndObject();
			json.WriteEndObject();
		}
		return Encoding.UTF8.GetString(buffer.ToArray());
	}

	// A file whose lines are a set, written in an order that changes from run to run: the GitShim's copy of the diff step's git grep -f
	// file, whose stems the Python writes from a set, in its hash order.
	[GeneratedRegex(@"\ASHIM_DIR/stems\.[0-9]+\z")]
	private static partial Regex Unordered();

	/// <summary>
	/// content's lines in ordinal order, so a set's lines read the same whatever order they came in; content as it is when it doesn't end
	/// in a newline, so a missing one still shows.
	/// </summary>
	internal static byte[] Sorted(byte[] content)
	{
		var text = Bytes.GetString(content);
		if (!text.EndsWith('\n', StringComparison.Ordinal))
			return content;
		return Bytes.GetBytes(string.Concat(text[..^1].Split('\n').Order(StringComparer.Ordinal).Select(line => line + "\n")));
	}

	// The steps whose hashed parts keep only their SHA-256 and length, without their runs: the diff step's runs at its real limits write
	// dozens of parts near 40,000 bytes, and their runs would put its recordings past the PR size check's pieces (#7 part C, Mal's ruling).
	static readonly HashSet<string> HashOnly = new(StringComparer.Ordinal) { "diff" };

	bool KeepsRuns => !HashOnly.Contains(name);

	// A file the diff step's own git diff writes, which its pieces show whole: kept as its SHA-256 and length whatever its size, so each
	// run's diff isn't in its recording twice.
	[GeneratedRegex(@"\ARUNNER_TEMP/claude-review/pr\.diff\z")]
	private static partial Regex AlwaysHashed();

	/// <summary>
	/// Writes a part as its text, as {"base64": ...} when it isn't UTF-8, or, when it's over <see cref="MaxKept"/>, as its SHA-256 and
	/// length, with its <see cref="Runs"/> when it is UTF-8 and runs is true; as its SHA-256 and length whatever its size when hashed.
	/// </summary>
	internal static void Part(Utf8JsonWriter json, byte[] content, bool runs = true, bool hashed = false)
	{
		if (content.Length > MaxKept || hashed)
		{
			json.WriteStartObject();
			json.WriteString("sha256", Convert.ToHexStringLower(SHA256.HashData(content)));
			json.WriteNumber("length", content.Length);
			if (runs && Utf8Text(content) is { } big)
				json.WriteString("runs", Runs(big));
			json.WriteEndObject();
			return;
		}
		if (Utf8Text(content) is { } text)
		{
			json.WriteStringValue(text);
			return;
		}
		json.WriteStartObject();
		json.WriteString("base64", Convert.ToBase64String(content));
		json.WriteEndObject();
	}

	static string? Utf8Text(byte[] content)
	{
		try
		{
			return StrictUtf8.GetString(content);
		}
		catch (DecoderFallbackException)
		{
			return null;
		}
	}

	/// <summary>
	/// A hashed part as it reads: each run of one character, <see cref="MinRun"/> or more long, as {c*count}, and only the last
	/// <see cref="MaxShown"/> bytes of that, after a note of how many it leaves out, when it is longer. The hash pins the bytes; this
	/// says where a run that differs does.
	/// </summary>
	internal static string Runs(string text)
	{
		var runs = new StringBuilder();
		var runes = text.EnumerateRunes().ToList();
		Span<char> character = stackalloc char[2];
		for (var i = 0; i < runes.Count;)
		{
			var end = i + 1;
			while (end < runes.Count && runes[end] == runes[i])
				end++;
			var units = runes[i].EncodeToUtf16(character);
			if (end - i >= MinRun)
				runs.Append('{').Append(character[..units]).Append('*').Append((end - i).ToString(CultureInfo.InvariantCulture)).Append('}');
			else
				runs.Insert(runs.Length, character[..units].ToString(), end - i);
			i = end;
		}
		var shown = runs.ToString();
		var bytes = Encoding.UTF8.GetByteCount(shown);
		if (bytes <= MaxShown)
			return shown;
		var start = shown.Length;
		var kept = 0;
		while (start > 0)
		{
			var width = char.IsLowSurrogate(shown[start - 1]) && start > 1 ? 2 : 1;
			var size = Encoding.UTF8.GetByteCount(shown.AsSpan(start - width, width));
			if (kept + size > MaxShown)
				break;
			kept += size;
			start -= width;
		}
		return $"({(bytes - kept).ToString(CultureInfo.InvariantCulture)} bytes of runs left out)" + shown[start..];
	}

	/// <summary>Each field of the two lines that differs, with the first line of it that does.</summary>
	internal static string Differences(string expected, string actual)
	{
		using var want = JsonDocument.Parse(expected);
		using var got = JsonDocument.Parse(actual);
		var problems = new List<string>();
		Compare("", want.RootElement, got.RootElement, problems);
		return string.Join("\n", problems);
	}

	static void Compare(string path, JsonElement want, JsonElement got, List<string> problems)
	{
		if (want.ValueKind == JsonValueKind.Object && got.ValueKind == JsonValueKind.Object && !want.TryGetProperty("base64", out _)
			&& !want.TryGetProperty("sha256", out _))
		{
			var names = want.EnumerateObject().Select(p => p.Name).Union(got.EnumerateObject().Select(p => p.Name)).Order(StringComparer.Ordinal);
			foreach (var name in names)
			{
				var here = path.Length == 0 ? name : $"{path}.{name}";
				if (!want.TryGetProperty(name, out var a))
					problems.Add($"{here}: this run has it, but the recording doesn't");
				else if (!got.TryGetProperty(name, out var b))
					problems.Add($"{here}: recorded, but this run has none");
				else
					Compare(here, a, b, problems);
			}
			return;
		}
		if (want.GetRawText() == got.GetRawText())
			return;
		var hashed = Hashed(want) || Hashed(got);
		if (hashed && ShownRuns(want) is { } wantRuns && ShownRuns(got) is { } gotRuns)
		{
			problems.Add(wantRuns != gotRuns
				? $"{path} differs (shown as its runs):\n{FirstDifference(wantRuns, gotRuns)}"
				: $"{path} differs: recorded {Pinned(want)}, this run {Pinned(got)}, the same runs shown");
			return;
		}
		problems.Add(want.ValueKind == JsonValueKind.String && got.ValueKind == JsonValueKind.String
			? $"{path} differs:\n{FirstDifference(want.GetString()!, got.GetString()!)}"
			: $"{path} differs: recorded {Shown(want.GetRawText())}, this run {Shown(got.GetRawText())}");
	}

	/// <summary>The first line where actual differs from expected, with both.</summary>
	internal static string FirstDifference(string expected, string actual)
	{
		var want = expected.Split('\n');
		var got = actual.Split('\n');
		for (var i = 0; i < Math.Max(want.Length, got.Length); i++)
		{
			var a = i < want.Length ? want[i] : "(no line)";
			var b = i < got.Length ? got[i] : "(no line)";
			if (a != b)
				return $"  line {i + 1}, recorded: {Shown(a)}\n  line {i + 1}, this run: {Shown(b)}";
		}
		return $"  the same lines, {expected.Length} characters recorded and {actual.Length} in this run";
	}

	static bool Hashed(JsonElement part) => part.ValueKind == JsonValueKind.Object && part.TryGetProperty("sha256", out _);

	// A part's runs: a hashed part's as recorded, and text's as they would be; none for base64, or a hashed part that wasn't UTF-8.
	static string? ShownRuns(JsonElement part) =>
		part.ValueKind == JsonValueKind.String ? Runs(part.GetString()!)
		: Hashed(part) && part.TryGetProperty("runs", out var runs) ? runs.GetString()
		: null;

	// A part as its hash and length (text by its length alone), which is what pins it.
	static string Pinned(JsonElement part) => Hashed(part)
		? $"{{\"sha256\":\"{part.GetProperty("sha256").GetString()}\",\"length\":{part.GetProperty("length").GetRawText()}}}"
		: $"{Encoding.UTF8.GetByteCount(part.GetString()!).ToString(CultureInfo.InvariantCulture)} bytes of text";

	static readonly JsonSerializerOptions Readable = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

	static string Shown(string line) => JsonSerializer.Serialize(line.Length > 300 ? line[..300] + "..." : line, Readable);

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
			if (Under(full, checkout) || full == "/" || !(System.IO.File.Exists(full) || Directory.Exists(full) || Directory.Exists(Path.GetDirectoryName(full))))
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
			if (System.IO.File.Exists(path) || new FileInfo(path).LinkTarget is not null)
			{
				files[label] = Content(path);
				continue;
			}
			foreach (var entry in Entries(path))
			{
				if (entry is not DirectoryInfo || entry.LinkTarget is not null)
					files[$"{label}/{Path.GetRelativePath(path, entry.FullName)}"] = Content(entry.FullName);
			}
		}
		return files;
	}

	/// <summary>Every folder under the roots (not a linked one, nor .git), by its full path.</summary>
	static HashSet<string> Folders(List<(string Label, string Path)> roots) =>
		roots.SelectMany(root => Entries(root.Path)).Where(entry => entry is DirectoryInfo && entry.LinkTarget is null)
			.Select(entry => entry.FullName).ToHashSet(StringComparer.Ordinal);

	static IEnumerable<FileSystemInfo> Entries(string path)
	{
		if (!Directory.Exists(path) || new DirectoryInfo(path).LinkTarget is not null)
			yield break;
		var pending = new Stack<string>([path]);
		while (pending.TryPop(out var folder))
		{
			foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos())
			{
				if (entry.Name == ".git")
					continue;
				if (entry is DirectoryInfo && entry.LinkTarget is null)
					pending.Push(entry.FullName);
				yield return entry;
			}
		}
	}

	static byte[] Content(string path)
	{
		var info = new FileInfo(path);
		if (info.LinkTarget is { } target)
			return Encoding.UTF8.GetBytes($"-> {target}");
		try
		{
			return (info.UnixFileMode & UnixFileMode.UserRead) == 0 ? Encoding.UTF8.GetBytes("(unreadable)") : System.IO.File.ReadAllBytes(path);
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

		// A delimiter's random hex, or the answer check's ::stop-commands:: token, at a line's start, as is the line that resumes the
		// commands with it.
		[GeneratedRegex(@"(?:EOF_|REVIEW-NOTES-|RESOLVED-THREADS-)(?<hex>[0-9a-f]{16})(?![0-9a-f])|^::(?:stop-commands::)?(?<hex>[0-9a-f]{32})(?:$|(?=::$))",
			RegexOptions.Multiline)]
		private static partial Regex RandomToken();
	}
}
