#:property PublishAot=false
// Claude Review's steps that read what the pull request or Claude wrote, in C#: each was a Python heredoc in claude-review.yml (#7), and
// does what it did, byte for byte (tests/Workflows.Tests/Support/StepRecordings.cs holds each to the Python's recorded runs).
//
// No #! line, like post_claude_review.cs: a test project compiles this file, and dotnet format misreads a #! line there.
//
// Called by claude-review.yml's review job, which holds the Claude OAuth token, so it runs the base's copy of this file, never the PR's:
// the job's "Build the base's review steps" step takes it from the base with git show, into a folder of its own under RUNNER_TEMP with
// the base's global.json, builds it there with that folder as the cwd, so no SDK command reads the PR's tree, and each step runs the dll,
// which reads no global.json and runs no MSBuild:
//
//     ( cd "$RUNNER_TEMP/claude-review-steps" && dotnet build claude_review_steps.cs -o out )
//     dotnet "$RUNNER_TEMP/claude-review-steps/out/claude_review_steps.dll" <step>
//
// So it is one file that includes nothing and uses the base class library only, in a namespace of its own so a test project can compile
// it beside the other scripts. A test project that defines BASELINE_TESTS leaves out the top-level statement below.
//
// The steps:
//
//   notes [--call-timeout SECONDS]   "Read the author's accepted findings": the PR description's Review notes section, for the prompt.
//   warn                             "Warn when Claude didn't review": a warning for each batch whose Review step didn't answer.
//   has STEP                         Exits 0 when this build has STEP, 1 when it doesn't. Until #7's last part, each step keeps its Python
//                                    and runs it when the base's build hasn't the step yet, so the PR that ports a step still reviews.
//
// A usage error exits 2. An uncaught exception is a message on stderr and exit 1, as a Python traceback was.
//
// Text is read as Python read it: a string's lines are str.splitlines()'s, a strip is str.strip()'s (str.isspace()), lower() is
// str.lower()'s, and a regex's \d and \b are Python's (any Unicode decimal digit; a word character is any Unicode letter or number, or
// _), counted in code points. JSON is read as Python's json module reads it, an unpaired surrogate escape as that surrogate, but for
// NaN and Infinity, which it takes and this refuses (JSONDecodeError): neither GitHub's API nor Claude Code writes them.
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

#if !BASELINE_TESTS
return Baseline.ReviewSteps.Script.Run((stdout, stderr) =>
		Baseline.ReviewSteps.Steps.Run(args, Environment.GetEnvironmentVariable, stdout, stderr));
#endif

namespace Baseline.ReviewSteps
{
	static class Steps
	{
		const string Usage = "usage: claude_review_steps.dll {notes [--call-timeout SECONDS] | warn | has STEP}";

		/// <summary>The steps this build has, for has.</summary>
		public static readonly string[] Names = ["notes", "warn"];

		public static int Run(string[] args, Func<string, string?> env, TextWriter stdout, TextWriter stderr)
		{
			switch (args)
			{
				case ["notes"]:
					return Notes.Run(env, stdout, Notes.CallTimeout);
				case ["notes", "--call-timeout", var seconds] when int.TryParse(seconds, NumberStyles.None, CultureInfo.InvariantCulture, out var timeout) && timeout > 0:
					return Notes.Run(env, stdout, timeout);
				case ["warn"]:
					return Warn.Run(env, stdout);
				case ["has", var step]:
					return Names.Contains(step, StringComparer.Ordinal) ? 0 : 1;
				default:
					stderr.Write(Usage + "\n");
					return 2;
			}
		}
	}

	// "Read the author's accepted findings" (id: notes). The PR's description, read live from the API (not the event, which a later edit
	// would leave stale), and its Review notes section, between START and END, for the prompt: the findings the author accepted, as
	// decisions. Only a same-repository PR by the repository's owner is honoured. The section goes between nonce lines, each of its lines
	// indented, so no line of it can close the block, and the step's output has a random delimiter of its own.
	static class Notes
	{
		const string Start = "<!-- review-notes -->";
		const string End = "<!-- /review-notes -->";
		public const int MaxBytes = 8_000; // about 2,000 tokens
		public const int CallTimeout = 15; // seconds, so the read fits in the step's minute

		// A fence opens on a line of three or more backticks or tildes. Before them may come indentation, quote marks and list markers: a
		// fence in a quote or a list item counts, and so does one indented four or more spaces, because hiding markers wrongly only drops
		// the notes. A backtick fence's info string has no backtick: ```x``` is inline code, not a fence. It closes on a line of only the
		// same character, at least as many; a fence closes only with at most three spaces of indentation, except one opened inside a quote
		// or list item, or indented four or more spaces, which closes with any. A marker is a line of its own with at most three spaces of
		// indentation. This is for the owner's convenience in showing the markers in an example, not a security boundary: whoever can
		// write the description as the owner can write a real section. Each is matched against Py.View(line), so \d and a length are
		// Python's.
		static readonly Regex Opening = new(@"\A([ \t>]*(?:(?:[-+*]|\d{1,9}[.)])[ \t]+)*)(`{3,}|~{3,})(.*)\z", RegexOptions.CultureInvariant);
		static readonly Regex ClosingTop = new(@"\A {0,3}(`{3,}|~{3,})[ \t]*\z", RegexOptions.CultureInvariant);
		static readonly Regex ClosingNested = new(@"\A[ \t>]*(`{3,}|~{3,})[ \t]*\z", RegexOptions.CultureInvariant);
		static readonly Regex StartLine = new(@"\A {0,3}" + Regex.Escape(Start) + @"[ \t]*\z", RegexOptions.CultureInvariant);
		static readonly Regex EndLine = new(@"\A {0,3}" + Regex.Escape(End) + @"[ \t]*\z", RegexOptions.CultureInvariant);

		public static int Run(Func<string, string?> env, TextWriter stdout, int callTimeout)
		{
			var repository = Py.Environ(env, "REPOSITORY");
			JsonElement body;
			bool honoured;
			try
			{
				var read = Gh.Run(["api", $"repos/{repository}/pulls/{Py.Environ(env, "PR_NUMBER")}"], TimeSpan.FromSeconds(callTimeout));
				var pull = PyJson.Dict(PyJson.Parse(read));
				body = PyJson.Get(pull, "body") is { } given && PyJson.Truthy(given) ? given : PyJson.EmptyString;
				var head = PyJson.Get(pull, "head") is { } h && PyJson.Truthy(h) ? PyJson.Dict(h) : (JsonElement?)null;
				var repo = head is { } found && PyJson.Get(found, "repo") is { } r && PyJson.Truthy(r) ? PyJson.Dict(r) : (JsonElement?)null;
				var headRepository = repo is { } named ? PyJson.Get(named, "full_name") : null;
				honoured = PyJson.Get(pull, "author_association") is { ValueKind: JsonValueKind.String } association && PyJson.Text(association) == "OWNER"
					&& headRepository is { ValueKind: JsonValueKind.String } full && PyJson.Text(full) == repository;
			}
			catch (PyError error)
			{
				stdout.Write($"::warning::Couldn't read the PR's description ({error.Name}), so Claude reviews without the author's accepted findings.\n");
				return 1;
			}

			// A body that is neither a string nor empty fails here, as Python's body.splitlines() raised AttributeError.
			if (body.ValueKind != JsonValueKind.String)
				throw new InvalidOperationException($"the PR's body is a JSON {body.ValueKind}, not a string");
			var text = PyJson.Text(body);
			var lines = Py.SplitLines(text);
			var (starts, ends) = Markers(lines);
			var bounded = starts.Count == 1 && ends.Count == 1 && starts[0] < ends[0];
			var section = bounded ? Py.Strip(string.Join("\n", lines[(starts[0] + 1)..ends[0]])) : "";
			string notes;
			if (!honoured)
			{
				notes = "None: the PR's description isn't taken as decisions (not from this repository's owner, or the PR comes from a fork).";
				stdout.Write("The PR's Review notes aren't honoured: not a same-repo PR from the repository's owner.\n");
			}
			else if ((starts.Count > 0 || ends.Count > 0) && !bounded)
			{
				notes = "None: the Review notes markers in the PR's description are doubled, missing one half or out of order, so no accepted findings could be read.";
				stdout.Write("The PR's Review notes markers are doubled, unpaired or out of order: the section is ignored.\n");
			}
			else if (section.Length == 0)
			{
				notes = "None: the PR's description records no accepted findings.";
				stdout.Write("The PR's description has no Review notes section.\n");
			}
			else
			{
				// A section with an unpaired surrogate can't be UTF-8: this throws, and the step fails, as Python's section.encode() did.
				var bytes = Py.Utf8.GetBytes(section);
				if (bytes.Length > MaxBytes)
					section = Py.Utf8.GetString(bytes, 0, Py.CharBoundary(bytes, MaxBytes)) + "\n(cut for length)";
				var nonce = $"REVIEW-NOTES-{Py.RandomHex(8)}";
				var indented = string.Join("\n", Py.SplitLines(section).Select(line => $"  {line}"));
				notes = $"{nonce}\n{indented}\n{nonce}";
				stdout.Write($"The PR's Review notes go to the prompt ({Py.Utf8.GetByteCount(section).ToString(CultureInfo.InvariantCulture)} bytes).\n");
			}
			var delimiter = $"EOF_{Py.RandomHex(8)}";
			Py.Append(Py.Environ(env, "GITHUB_OUTPUT"), $"notes<<{delimiter}\n{notes}\n{delimiter}\n");
			return 0;
		}

		/// <summary>Lines that are exactly a marker, outside fenced code blocks: (starts, ends) as line indexes.</summary>
		static (List<int> Starts, List<int> Ends) Markers(List<string> lines)
		{
			List<int> starts = [], ends = [];
			string? fence = null;
			var closing = ClosingTop;
			for (var index = 0; index < lines.Count; index++)
			{
				var line = lines[index];
				var view = Py.View(line);
				if (fence is null)
				{
					var opening = Opening.Match(view);
					if (opening.Success && !(opening.Groups[2].Value[0] == '`' && opening.Groups[3].Value.Contains('`', StringComparison.Ordinal)))
					{
						fence = opening.Groups[2].Value;
						var nested = opening.Groups[1].Value.Length > 3 || Py.Strip(opening.Groups[1].Value).Length != 0;
						closing = nested ? ClosingNested : ClosingTop;
					}
					else if (StartLine.IsMatch(line))
						starts.Add(index);
					else if (EndLine.IsMatch(line))
						ends.Add(index);
				}
				else
				{
					var found = closing.Match(view);
					if (found.Success && found.Groups[1].Value[0] == fence[0] && found.Groups[1].Value.Length >= fence.Length)
						fence = null;
				}
			}
			return (starts, ends);
		}
	}

	// "Warn when Claude didn't review". An error result that cost nothing, used no model and names a sign-in failure never reached the
	// model, which a rerun won't fix. A usage or API limit costs nothing too, so the result's text must say sign-in, with status codes as
	// whole words, and mustn't name a limit. A review that hit --max-budget-usd or --max-turns did reach the model, and a rerun would most
	// likely spend as much and stop there again, so it gets its own advice. When some batches answered and others didn't, each batch that
	// didn't gets a warning of its own; when none answered, one warning names the likeliest cause: a sign-in failure (every batch shares
	// the token), then a cap, then anything else.
	static class Warn
	{
		public const int MaxBatches = 4; // the Review steps; a test keeps it the diff step's

		// The two searches of the result's text, on Py.View of it, with \b as Python's: a word character is a letter, a number or _.
		const string Word = @"[\p{L}\p{N}_]";
		static readonly Regex Limited = new($@"limit|overload|(?<!{Word})(?:429|5\d\d)(?!{Word})", RegexOptions.CultureInvariant);
		static readonly Regex SignIn = new($@"(?<!{Word})(?:401|403)(?!{Word})|authenticat|oauth|invalid (?:api|x-api)[ -]key|/login", RegexOptions.CultureInvariant);

		/// <summary>capped, unreached or null, from the review's execution file.</summary>
		static string? Ended(string path, Func<string, string?> env)
		{
			JsonElement messages;
			try
			{
				messages = PyJson.Parse(Py.Utf8.GetString(File.ReadAllBytes(path)));
			}
			catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException
				or PyError or DecoderFallbackException)
			{
				return null;
			}
			if (messages.ValueKind != JsonValueKind.Array)
				return null;
			foreach (var message in messages.EnumerateArray().Reverse())
			{
				if (message.ValueKind != JsonValueKind.Object || PyJson.Get(message, "type") is not { ValueKind: JsonValueKind.String } type
					|| PyJson.Text(type) != "result")
					continue;
				var subtype = PyJson.Get(message, "subtype");
				var turns = PyJson.Get(message, "num_turns");
				if (subtype is { ValueKind: JsonValueKind.String } named && PyJson.Text(named) is "error_max_budget_usd" or "error_max_turns"
					|| turns is { } count && PyJson.Int(count) is { } number && number > Py.Int(env("MAX_TURNS") ?? "30"))
					return "capped";
				var text = Py.View(Py.Lower(PyJson.Get(message, "result") is { } result ? PyJson.Str(result) : ""));
				var limited = Limited.IsMatch(text);
				var signIn = SignIn.IsMatch(text);
				if (PyJson.Truthy(PyJson.Get(message, "is_error")) && !PyJson.Truthy(PyJson.Get(message, "total_cost_usd"))
					&& !PyJson.Truthy(PyJson.Get(message, "modelUsage")) && signIn && !limited)
					return "unreached";
				return null;
			}
			return null;
		}

		public static int Run(Func<string, string?> env, TextWriter stdout)
		{
			var given = env("BATCHES") ?? "";
			var count = Py.IsDigit(given) ? (int)BigInteger.Min(BigInteger.Max(Py.Int(given), 1), MaxBatches) : 1;
			var missing = Enumerable.Range(1, count).Where(number => env($"ANSWERED_{number}") != "true")
				.Select(number => (Number: number, Outcome: env($"OUTCOME_{number}") ?? "", Why: Ended(env($"EXECUTION_FILE_{number}") ?? "", env)))
				.ToList();
			if (missing.Count > 0 && missing.Count < count)
			{
				foreach (var (number, outcome, why) in missing)
				{
					var advice = why switch
					{
						"capped" => "It hit its spending or turn cap, and a rerun would most likely stop there again.",
						"unreached" => "It never reached the model: check CLAUDE_CODE_OAUTH_TOKEN.",
						_ => "Rerun this workflow once a usage limit has reset to review them.",
					};
					stdout.Write($"::warning::Claude Review's batch {number.ToString(CultureInfo.InvariantCulture)} of {count.ToString(CultureInfo.InvariantCulture)} "
						+ $"ended without a review (Review step: {outcome}), so its pieces hold the merge for a person to review them. {advice}\n");
				}
			}
			else if (missing.Count > 0)
			{
				var causes = missing.Select(entry => entry.Why).ToHashSet();
				var outcome = missing[0].Outcome;
				if (causes.Contains("unreached"))
					stdout.Write($"::warning::Claude never reached the model (Review step: {outcome}), so nothing is posted. "
						+ "Check CLAUDE_CODE_OAUTH_TOKEN: set it again from claude setup-token, with no trailing newline, "
						+ "then rerun this workflow.\n");
				else if (causes.Contains("capped"))
					stdout.Write($"::warning::Claude Review hit its spending or turn cap before answering (Review step: {outcome}), "
						+ "so nothing is posted. A rerun would most likely stop at the same cap: remove review:claude, "
						+ "review the PR yourself and merge by hand.\n");
				else
					stdout.Write($"::warning::Claude Review ended without a review (Review step: {outcome}), so nothing is posted "
						+ "and the PR waits for a review of its head. Rerun this workflow once a usage limit has reset, "
						+ "or remove review:claude and merge by hand.\n");
			}
			return 0;
		}
	}

	// An error a Python step caught by its type's name (CalledProcessError, TimeoutExpired, UnicodeDecodeError, JSONDecodeError,
	// AttributeError), which its warning names.
	sealed class PyError(string name, string message) : Exception(message)
	{
		public string Name { get; } = name;
	}

	// gh, as subprocess.run(["gh", ...], capture_output=True, text=True, encoding="utf-8", timeout=..., check=True) ran it.
	static class Gh
	{
		/// <summary>
		/// gh's stdout. Past timeout, gh and every process under it are killed: TimeoutExpired. Then either output that isn't UTF-8:
		/// UnicodeDecodeError; then a failed gh: CalledProcessError. A gh that isn't on PATH throws FileNotFoundException, uncaught.
		/// </summary>
		public static string Run(IReadOnlyList<string> args, TimeSpan timeout)
		{
			var start = new ProcessStartInfo(Script.Which("gh", Environment.GetEnvironmentVariable("PATH")))
			{
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
			};
			foreach (var arg in args)
				start.ArgumentList.Add(arg);
			using var run = Process.Start(start)!;
			using MemoryStream output = new(), err = new();
			var reads = Task.WhenAll(run.StandardOutput.BaseStream.CopyToAsync(output), run.StandardError.BaseStream.CopyToAsync(err));
			if (!run.WaitForExit(timeout))
			{
				run.Kill(entireProcessTree: true);
				run.WaitForExit();
				throw new PyError("TimeoutExpired", $"gh {string.Join(' ', args)} timed out after {timeout.TotalSeconds} seconds");
			}
			reads.Wait();
			string stdout;
			try
			{
				stdout = Py.Utf8.GetString(output.ToArray());
				_ = Py.Utf8.GetString(err.ToArray());
			}
			catch (DecoderFallbackException error)
			{
				throw new PyError("UnicodeDecodeError", error.Message);
			}
			if (run.ExitCode != 0)
				throw new PyError("CalledProcessError", $"gh {string.Join(' ', args)} exited {run.ExitCode}");
			return stdout;
		}
	}

	// What Python's json module gives a step: an object's keys in order, the last of a repeated key winning, an integer of any length, and
	// str() and truthiness as Python has them.
	static class PyJson
	{
		// .NET reads 64 levels by default, far fewer than Python's json; 1,000 is Python's default recursion limit.
		static readonly JsonDocumentOptions Options = new() { MaxDepth = 1000 };

		public static readonly JsonElement EmptyString = JsonDocument.Parse("\"\"").RootElement.Clone();

		public static JsonElement Parse(string text)
		{
			// json.loads refuses a leading BOM ("Unexpected UTF-8 BOM"); .NET's reader may skip one.
			if (text.StartsWith('\uFEFF'))
				throw new PyError("JSONDecodeError", "Unexpected UTF-8 BOM");
			try
			{
				using var document = JsonDocument.Parse(text, Options);
				return document.RootElement.Clone();
			}
			catch (JsonException error)
			{
				throw new PyError("JSONDecodeError", $"invalid JSON: line {(error.LineNumber ?? -1) + 1} byte {(error.BytePositionInLine ?? -1) + 1}");
			}
		}

		/// <summary>value, which must be an object: any other has no .get, an AttributeError.</summary>
		public static JsonElement Dict(JsonElement value) =>
			value.ValueKind == JsonValueKind.Object ? value : throw new PyError("AttributeError", $"a JSON {value.ValueKind} has no attribute 'get'");

		/// <summary>dict.get(name): the last value of the key, or null when it has none.</summary>
		public static JsonElement? Get(JsonElement dict, string name)
		{
			JsonElement? found = null;
			foreach (var property in dict.EnumerateObject())
			{
				if (Name(property) == name)
					found = property.Value;
			}
			return found;
		}

		/// <summary>Whether Python takes value as true: not null, false, a zero, an empty string, list or object. A missing value is None.</summary>
		public static bool Truthy(JsonElement? value) => value switch
		{
			null => false,
			{ ValueKind: JsonValueKind.Null or JsonValueKind.False } => false,
			{ ValueKind: JsonValueKind.True } => true,
			{ ValueKind: JsonValueKind.String } text => Text(text).Length > 0,
			{ ValueKind: JsonValueKind.Array } list => list.GetArrayLength() > 0,
			{ ValueKind: JsonValueKind.Object } dict => dict.EnumerateObject().Any(),
			{ ValueKind: JsonValueKind.Number } number => Int(number) is { } whole ? !whole.IsZero : Float(number) != 0,
			_ => false,
		};

		/// <summary>The integer a JSON number with no fraction or exponent is to Python (an int, not a float), or null for any other value.</summary>
		public static BigInteger? Int(JsonElement value)
		{
			if (value.ValueKind != JsonValueKind.Number)
				return null;
			var raw = value.GetRawText();
			return raw.AsSpan().IndexOfAny('.', 'e', 'E') >= 0 ? null : BigInteger.Parse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
		}

		static double Float(JsonElement value) => double.Parse(value.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture);

		/// <summary>
		/// The str json gives for a JSON string. An unpaired surrogate escape such as \ud800, which Node's JSON.stringify writes for a
		/// message cut in the middle of an emoji, is that surrogate, as Python's json has it, where GetString throws.
		/// </summary>
		public static string Text(JsonElement value)
		{
			try
			{
				return value.GetString()!;
			}
			catch (InvalidOperationException)
			{
				return Unescape(value.GetRawText());
			}
		}

		/// <summary>A property's name, as <see cref="Text"/> reads a string: Name and NameEquals throw on an unpaired surrogate escape.</summary>
		static string Name(JsonProperty property)
		{
			try
			{
				return property.Name;
			}
			catch (InvalidOperationException)
			{
				return Unescape(property.ToString()); // the property's text as given, from its name's opening quote
			}
		}

		// The JSON string that token starts with, which the parser has checked, decoded: each \u escape is the UTF-16 code unit it names,
		// so a pair of them is one character and an unpaired one stays a surrogate, as in Python's json.
		static string Unescape(string token)
		{
			var text = new StringBuilder();
			for (var i = 1; token[i] != '"'; i++)
			{
				if (token[i] != '\\')
				{
					text.Append(token[i]);
					continue;
				}
				switch (token[++i])
				{
					case 'b':
						text.Append('\b');
						break;
					case 'f':
						text.Append('\f');
						break;
					case 'n':
						text.Append('\n');
						break;
					case 'r':
						text.Append('\r');
						break;
					case 't':
						text.Append('\t');
						break;
					case 'u':
						text.Append((char)ushort.Parse(token.AsSpan(i + 1, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
						i += 4;
						break;
					default: // ", \ or /
						text.Append(token[i]);
						break;
				}
			}
			return text.ToString();
		}

		/// <summary>str(value), as Python writes the value json gave it.</summary>
		public static string Str(JsonElement value) => value.ValueKind == JsonValueKind.String ? Text(value) : Repr(value);

		/// <summary>repr(value), as Python writes the value json gave it.</summary>
		public static string Repr(JsonElement value)
		{
			switch (value.ValueKind)
			{
				case JsonValueKind.String:
					return Py.Repr(Text(value));
				case JsonValueKind.Number:
					return Int(value) is { } whole ? whole.ToString(CultureInfo.InvariantCulture) : Py.Repr(Float(value));
				case JsonValueKind.True:
					return "True";
				case JsonValueKind.False:
					return "False";
				case JsonValueKind.Array:
					return "[" + string.Join(", ", value.EnumerateArray().Select(Repr)) + "]";
				case JsonValueKind.Object:
					// A dict keeps a key where it first appears, with the last value given for it.
					var keys = new List<string>();
					var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
					foreach (var property in value.EnumerateObject())
					{
						var key = Name(property);
						if (!values.ContainsKey(key))
							keys.Add(key);
						values[key] = property.Value;
					}
					return "{" + string.Join(", ", keys.Select(key => $"{Py.Repr(key)}: {Repr(values[key])}")) + "}";
				default:
					return "None";
			}
		}
	}

	// Python's own behaviour, where .NET's differs.
	static class Py
	{
		/// <summary>UTF-8 that throws on bytes, or text, it can't take, as Python's strict codec does.</summary>
		public static readonly UTF8Encoding Utf8 = new(false, true);

		/// <summary>os.environ[name]: a missing one fails the step, as Python's KeyError did.</summary>
		public static string Environ(Func<string, string?> env, string name) =>
			env(name) ?? throw new KeyNotFoundException($"{name} isn't set");

		/// <summary>Appends text to the file, as UTF-8.</summary>
		public static void Append(string path, string text)
		{
			using var file = new FileStream(path, FileMode.Append, FileAccess.Write);
			file.Write(Utf8.GetBytes(text));
		}

		/// <summary>count random bytes as lowercase hex, as os.urandom(count).hex().</summary>
		public static string RandomHex(int count) => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(count));

		/// <summary>The end of the longest run of whole UTF-8 characters in bytes[..limit], as bytes[:limit].decode(errors="ignore") keeps.</summary>
		public static int CharBoundary(byte[] bytes, int limit)
		{
			var end = Math.Min(limit, bytes.Length);
			// A continuation byte at the cut means the character it belongs to started before it: drop that character's bytes.
			while (end > 0 && end < bytes.Length && (bytes[end] & 0xC0) == 0x80)
				end--;
			return end;
		}

		/// <summary>str.splitlines(): every line break Python knows ends a line, \r\n as one, and a final break starts no empty line.</summary>
		public static List<string> SplitLines(string text)
		{
			var lines = new List<string>();
			var start = 0;
			for (var i = 0; i < text.Length; i++)
			{
				var c = text[i];
				if (c is not ('\n' or '\r' or '\v' or '\f' or '\x1c' or '\x1d' or '\x1e' or '\x85' or '\u2028' or '\u2029'))
					continue;
				lines.Add(text[start..i]);
				if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
					i++;
				start = i + 1;
			}
			if (start < text.Length)
				lines.Add(text[start..]);
			return lines;
		}

		/// <summary>str.isspace() for one character: .NET's whitespace and the four separators U+001C to U+001F.</summary>
		public static bool IsSpace(char c) => char.IsWhiteSpace(c) || c is >= '\x1c' and <= '\x1f';

		/// <summary>str.strip(): text without the whitespace str.isspace() finds at either end.</summary>
		public static string Strip(string text)
		{
			int start = 0, end = text.Length;
			while (start < end && IsSpace(text[start]))
				start++;
			while (end > start && IsSpace(text[end - 1]))
				end--;
			return text[start..end];
		}

		/// <summary>str.lower(): U+0130 becomes i and a combining dot above, as Python's full case mapping has it.</summary>
		public static string Lower(string text) => text.Replace("\u0130", "i\u0307", StringComparison.Ordinal).ToLowerInvariant();

		/// <summary>
		/// text with each character outside the Basic Multilingual Plane as one stand-in that a .NET regex classes as Python's re classes
		/// the character: a decimal digit as U+0660, any other letter or number as U+00AA, anything else as U+E000. A .NET regex sees
		/// such a character as two surrogates, which match neither \d nor a letter, and count as two. None of the stand-ins is in a
		/// pattern here, so none can complete a match the character couldn't.
		/// </summary>
		public static string View(string text)
		{
			if (!text.Any(char.IsSurrogate))
				return text;
			var view = new StringBuilder(text.Length);
			for (var i = 0; i < text.Length; i++)
			{
				if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
				{
					view.Append(CharUnicodeInfo.GetUnicodeCategory(text, i) switch
					{
						UnicodeCategory.DecimalDigitNumber => '\u0660',
						UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter or UnicodeCategory.ModifierLetter
							or UnicodeCategory.OtherLetter or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber => '\u00AA',
						_ => '\uE000',
					});
					i++;
				}
				else
					view.Append(char.IsSurrogate(text[i]) ? '\uE000' : text[i]);
			}
			return view.ToString();
		}

		/// <summary>str.isdigit(): not empty, and every character a digit (a decimal digit, or one such as superscript two that has a digit value).</summary>
		public static bool IsDigit(string text)
		{
			if (text.Length == 0)
				return false;
			for (var i = 0; i < text.Length; i += char.IsSurrogatePair(text, i) ? 2 : 1)
			{
				if (CharUnicodeInfo.GetDigitValue(text, i) < 0)
					return false;
			}
			return true;
		}

		/// <summary>
		/// int(text): whitespace around it, a sign, then decimal digits of any script with single underscores between them. Anything else
		/// fails the step, as Python's ValueError did.
		/// </summary>
		public static BigInteger Int(string text)
		{
			var body = Strip(text);
			var negative = body.StartsWith('-');
			if (negative || body.StartsWith('+'))
				body = body[1..];
			var value = BigInteger.Zero;
			var digits = 0;
			var afterUnderscore = false;
			for (var i = 0; i < body.Length; i += char.IsSurrogatePair(body, i) ? 2 : 1)
			{
				if (body[i] == '_' && digits > 0 && !afterUnderscore)
				{
					afterUnderscore = true;
					continue;
				}
				var digit = CharUnicodeInfo.GetDecimalDigitValue(body, i);
				if (digit < 0)
					throw new FormatException($"invalid literal for int() with base 10: {Repr(text)}");
				value = value * 10 + digit;
				digits++;
				afterUnderscore = false;
			}
			if (digits == 0 || afterUnderscore)
				throw new FormatException($"invalid literal for int() with base 10: {Repr(text)}");
			return negative ? -value : value;
		}

		/// <summary>repr(text): in single quotes, or double when it holds a single quote and no double, with Python's escapes.</summary>
		public static string Repr(string text)
		{
			var quote = text.Contains('\'', StringComparison.Ordinal) && !text.Contains('"', StringComparison.Ordinal) ? '"' : '\'';
			var repr = new StringBuilder().Append(quote);
			for (var i = 0; i < text.Length; i++)
			{
				var c = text[i];
				if (c == quote || c == '\\')
				{
					repr.Append('\\').Append(c);
					continue;
				}
				switch (c)
				{
					case '\t':
						repr.Append("\\t");
						continue;
					case '\n':
						repr.Append("\\n");
						continue;
					case '\r':
						repr.Append("\\r");
						continue;
				}
				var pair = char.IsSurrogatePair(text, i);
				var codePoint = pair ? char.ConvertToUtf32(text, i) : c;
				if (c < ' ' || c == '\x7f')
					repr.Append(CultureInfo.InvariantCulture, $"\\x{(int)c:x2}");
				else if (c < '\x7f')
					repr.Append(c);
				else if (Printable(text, i))
					repr.Append(pair ? text.Substring(i, 2) : c.ToString());
				else if (codePoint <= 0xff)
					repr.Append(CultureInfo.InvariantCulture, $"\\x{codePoint:x2}");
				else if (codePoint <= 0xffff)
					repr.Append(CultureInfo.InvariantCulture, $"\\u{codePoint:x4}");
				else
					repr.Append(CultureInfo.InvariantCulture, $"\\U{codePoint:x8}");
				if (pair)
					i++;
			}
			return repr.Append(quote).ToString();
		}

		// str.isprintable() for the character at index: not a control, format, surrogate, private-use, unassigned or separator character,
		// but for the space.
		static bool Printable(string text, int index) =>
			text[index] == ' ' || CharUnicodeInfo.GetUnicodeCategory(text, index) is not (UnicodeCategory.Control or UnicodeCategory.Format
				or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned or UnicodeCategory.SpaceSeparator
				or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator);

		/// <summary>repr(value) of a float: the shortest digits that read back as it, fixed from 1e-4 up to 1e16 and an exponent outside.</summary>
		public static string Repr(double value)
		{
			if (double.IsNaN(value))
				return "nan";
			if (double.IsInfinity(value))
				return value > 0 ? "inf" : "-inf";
			var shortest = value.ToString("E16", CultureInfo.InvariantCulture);
			for (var precision = 0; precision <= 16; precision++)
			{
				var candidate = value.ToString("E" + precision.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
				if (double.Parse(candidate, CultureInfo.InvariantCulture).Equals(value))
				{
					shortest = candidate;
					break;
				}
			}
			// d.dddE+xxx: its digits without the point, and the exponent of the first.
			var negative = shortest.StartsWith('-');
			var mantissa = shortest[(negative ? 1 : 0)..shortest.IndexOf('E', StringComparison.Ordinal)].Replace(".", "", StringComparison.Ordinal).TrimEnd('0');
			var exponent = int.Parse(shortest[(shortest.IndexOf('E', StringComparison.Ordinal) + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
			if (mantissa.Length == 0)
				mantissa = "0";
			string text;
			if (exponent < -4 || exponent >= 16)
			{
				var digits = mantissa.Length == 1 ? mantissa : $"{mantissa[0]}.{mantissa[1..]}";
				text = $"{digits}e{(exponent < 0 ? "-" : "+")}{Math.Abs(exponent).ToString("D2", CultureInfo.InvariantCulture)}";
			}
			else if (exponent < 0)
				text = "0." + new string('0', -exponent - 1) + mantissa;
			else if (mantissa.Length <= exponent + 1)
				text = mantissa + new string('0', exponent + 1 - mantissa.Length) + ".0";
			else
				text = $"{mantissa[..(exponent + 1)]}.{mantissa[(exponent + 1)..]}";
			return (negative ? "-" : "") + text;
		}
	}

	static class Script
	{
		// The step's exit code; an uncaught exception is a message on stderr and exit 1, as a Python traceback was.
		public static int Run(Func<TextWriter, TextWriter, int> main)
		{
			var stdout = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { NewLine = "\n" };
			var stderr = new StreamWriter(Console.OpenStandardError(), new UTF8Encoding(false)) { NewLine = "\n", AutoFlush = true };
			try
			{
				return main(stdout, stderr);
			}
			catch (Exception error) when (error is not OutOfMemoryException)
			{
				stderr.Write($"{error.GetType().Name}: {error.Message}\n{error.StackTrace}\n");
				return 1;
			}
			finally
			{
				stdout.Flush();
			}
		}

		// The first executable file called name in a folder of path (PATH's form), as execvp finds it but for the folders that aren't
		// absolute, which are skipped: .NET's own lookup tries the program's folder and the current one before PATH, and a step runs from
		// the pull request's checkout, where a file of that name is the PR's. None found throws FileNotFoundException, as starting a missing
		// program did. Kept equal to post_claude_review.cs's Script.Which.
		public static string Which(string name, string? path)
		{
			foreach (var folder in (path ?? "").Split(':'))
			{
				if (!Path.IsPathRooted(folder))
					continue;
				var candidate = Path.Combine(folder, name);
				if (File.Exists(candidate) && (OperatingSystem.IsWindows() || (File.GetUnixFileMode(candidate) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0))
					return candidate;
			}
			throw new FileNotFoundException($"{name} isn't on PATH (only its absolute folders are searched)", name);
		}
	}
}
