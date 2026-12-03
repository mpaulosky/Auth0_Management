#:property PublishAot=false
// Post Claude Review's findings as one PR review on the head commit.
//
// No #! line, unlike the other entry scripts: this is the one a test project compiles, and dotnet format misreads a #! line there.
// Nothing runs it as an executable: claude-review.yml builds it with dotnet build and runs the dll.
//
// Called by .github/workflows/claude-review.yml's post job, once Claude has reviewed the PR (and, as `answer`, by the review job's check of
// Claude's answer: see AnswerCheck). The job holds a token that can post a review
// under the marker, so it runs the base's copy of this file, never the PR's: the file alone, taken from the base with git show into a
// mktemp -d folder with the base's global.json, built there with that folder as the cwd, so no SDK command reads the PR's tree, and run
// as a dll, which reads no global.json and runs no MSBuild:
//
//     ( cd "$tmp" && dotnet build post_claude_review.cs -o "$tmp/out" )
//     FINDINGS='{"summary": ..., "findings": [...]}' dotnet "$tmp/out/post_claude_review.dll" --repo owner/name --pr 42 --head <sha>
//
// So it is one file that includes nothing and uses the base class library only, and it carries its own copies of what it needs from
// Gh.cs (Arguments, CalledProcessError, TimeoutExpired, Ran, Script, SurrogateEscape and Py, kept equal to Gh.cs's), in a namespace of its own so a test
// project can compile them beside Gh.cs's. A test project that defines BASELINE_TESTS leaves out the top-level statement below, as it has
// an entry point of its own.
//
// FINDINGS is the review step's structured output: a summary, plus a path, line and body for each finding. It may instead, or as well,
// describe the PR in parts, each optional: an overview, changes (strings), files ({path, description}), advisory (strings) and
// not_reviewed, and give each finding a severity (high, medium or low). --effort, optional, is free text for the body's footer.
//
// The body reads like Copilot's review: a headline (Changes recommended or No changes recommended), the title of the most severe finding,
// the open issues (a severity badge and a link to each thread, High first), What changed in this PR folded (the summary as it is, then the
// parts), the advisory and unreviewed notes, the findings outside the diff, and a <sub> footer. The thread links exist only once the review
// is posted, so the body is then edited to add them; if reading the threads or the edit fails, the step warns and the first body, with the
// titles unlinked, stays. Claude never holds a write token; this script, in its own job, is what posts. It posts one COMMENT review pinned
// to the head commit, each finding an inline comment on the new side of the diff, so the PR records it the same way it records Copilot's.
//
// GitHub rejects a whole review if one comment sits on a line outside the diff, so a finding whose line isn't in the diff goes into the
// review body instead. A finding on a changed file whose line isn't a line of that file at all (past its end) is Claude citing the wrong
// number, not a finding about unchanged code: it goes on the file's nearest line in the diff, as a thread, with a note. A body finding opens
// no review thread to hold the merge, so the body's second line is OffDiffMarker, which PR Auto-Merge holds on while that review is the
// latest of the head, past the review cap too. The step passes with a warning: a failed check would leave the PR UNSTABLE, which PR
// Auto-Merge never merges, and a later run with its jobs skipped would replace it anyway. Only malformed findings, a failed API call or
// empty findings fail the step (exit 1): the post job runs only once Claude has answered, so empty findings mean the answer quoted a secret
// of the review job and was withheld. A usage error exits 2, as argparse's did.
//
// The review job's check (AnswerCheck, run from the base's build of this file) is what withholds it, and it redacts anything shaped like a
// credential before the answer becomes the FINDINGS the post job's log prints. This script redacts again with the same rules, the one
// copy of them, and warns: those matches are public text from the PR far more often than leaks. The body always starts with Marker: the
// review is posted as github-actions[bot], and the marker is how PR Auto-Merge and the skill's landing decision tell it apart from anything
// else posted under that login.
//
// A comment may carry one GitHub suggestion, a fenced block the reader applies to the commented line with one click, and only a single
// line (VetSuggestions): any other is turned into a plain text fence. So is every suggestion in a comment moved to the nearest diff line,
// which would replace the wrong line, and in a body finding, where none can be applied. A body finding is indented under its bullet so its
// paragraphs stay with it.
//
// Text is read as Python read it: a length or a cut counts code points, \s is str.isspace()'s, \w and int() take any Unicode letter or
// digit, and re.IGNORECASE matches "s" to U+017F and "i" to U+0130 and U+0131.
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

using Dict = System.Collections.Generic.OrderedDictionary<string, object?>;

#if !BASELINE_TESTS
return Baseline.PostReview.Script.Run((stdout, stderr) =>
		Baseline.PostReview.PostClaudeReview.Run(args, Environment.GetEnvironmentVariable, stdout, stderr));
#endif

namespace Baseline.PostReview
{
	// A finding as parse_findings takes it: Severity is null when the finding gives none.
	sealed record Finding(string Path, BigInteger Line, string Body, string? Severity);

	sealed record FileRow(string Path, string Description);

	// The fields that describe the PR, each null when the answer left it out.
	sealed record Report(string? Summary = null, string? Overview = null, List<string>? Changes = null, List<FileRow>? Files = null,
			List<string>? Advisory = null, string? NotReviewed = null);

	// An inline comment of the review, always on the new side of the diff.
	sealed record Comment(string Path, BigInteger Line, string Body);

	sealed class Review(string commitId, string body, List<Comment> comments)
	{
		public string CommitId { get; } = commitId;
		public string Body { get; set; } = body;
		public List<Comment> Comments { get; } = comments;

		// The review as the API takes it: {"commit_id", "event": "COMMENT", "body", "comments": [{path, line, side, body}]}.
		public string ToJson()
		{
			var json = new StringBuilder("{\"commit_id\": ").Append(Quote(CommitId)).Append(", \"event\": \"COMMENT\", \"body\": ").Append(Quote(Body))
					.Append(", \"comments\": [");
			for (var i = 0; i < Comments.Count; i++)
			{
				var c = Comments[i];
				json.Append(i == 0 ? "" : ", ").Append("{\"path\": ").Append(Quote(c.Path)).Append(", \"line\": ").Append(c.Line.ToString(CultureInfo.InvariantCulture))
						.Append(", \"side\": \"RIGHT\", \"body\": ").Append(Quote(c.Body)).Append('}');
			}
			return json.Append("]}").ToString();
		}

		public static string Quote(string text) => JsonSerializer.Serialize(text);
	}

	// An error Python raised, by its name (KeyError, TypeError, ValueError, AttributeError, JSONDecodeError, UnicodeDecodeError). The linking
	// step catches one raised there (a page of the review's comments that isn't JSON or UTF-8 among them) and warns with the name; one raised
	// anywhere else (DiffLines, HunkStart, REDACTED, a page of the PR's files or the posted review's answer that isn't JSON or UTF-8) ends
	// the step at exit 1 through Script.Run.
	sealed class PyError(string name, string message) : Exception(message)
	{
		public string Name { get; } = name;
	}

	sealed class MalformedFindings(string message) : Exception(message);

	// What Python's json module gives a script: an object's keys in order, the last of a repeated key winning, an integer of up to the
	// 4,300 digits int() reads, and iteration as Python iterates a value (a list's items, a dict's keys, a str's characters).
	static class PyJson
	{
		// .NET reads 64 levels by default, far fewer than Python's json; 1,000 is Python's default recursion limit, and how deep json reads
		// past it depends on Python's version.
		static readonly JsonDocumentOptions Options = new() { MaxDepth = 1000 };

		public static JsonElement Parse(string text)
		{
			try
			{
				using var document = JsonDocument.Parse(text, Options);
				var root = document.RootElement.Clone();
				RefuseLongIntegers(root);
				return root;
			}
			catch (JsonException error)
			{
				// Where it failed, in its own words (the line, and the byte in it, as System.Text.Json counts them; Python's message gives a
				// line and a column in characters), and no more: .NET's message quotes a character of the text, which is the answer's (or
				// GitHub's), and Python's never did. A position the reader didn't give is 0.
				throw new PyError("JSONDecodeError", string.Create(CultureInfo.InvariantCulture,
						$"invalid JSON: line {(error.LineNumber ?? -1) + 1} byte {(error.BytePositionInLine ?? -1) + 1}"));
			}
		}

		// json.loads reads every integer with int(), which refuses one of more than 4,300 digits (a ValueError, not a JSONDecodeError)
		// wherever it sits in the document; a float of any length is read.
		static void RefuseLongIntegers(JsonElement value)
		{
			switch (value.ValueKind)
			{
				case JsonValueKind.Array:
					foreach (var item in value.EnumerateArray())
						RefuseLongIntegers(item);
					break;
				case JsonValueKind.Object:
					foreach (var property in value.EnumerateObject())
						RefuseLongIntegers(property.Value);
					break;
				case JsonValueKind.Number:
					var raw = value.GetRawText();
					if (IsIntegerText(raw) && raw.TrimStart('-').Length > 4300)
						throw new PyError("ValueError", "Exceeds the limit (4300 digits) for integer string conversion");
					break;
			}
		}

		// The value of the key, the last one where the object repeats it, as json.loads keeps it.
		public static bool TryGet(JsonElement value, string key, out JsonElement found)
		{
			found = default;
			var any = false;
			if (value.ValueKind != JsonValueKind.Object)
				return false;
			foreach (var property in value.EnumerateObject())
			{
				if (property.Name == key)
				{
					found = property.Value;
					any = true;
				}
			}
			return any;
		}

		public static string? String(JsonElement value, string key) =>
				TryGet(value, key, out var found) && found.ValueKind == JsonValueKind.String ? found.GetString() : null;

		// A JSON number json.loads reads as an int: one with no fraction and no exponent (e or E).
		static bool IsIntegerText(string raw) => raw.IndexOfAny(['.', 'e', 'E']) < 0;

		// An integer as json.loads reads one: a number with no fraction and no exponent, of any size up to the 4,300 digits Parse lets
		// through; null for anything else (a float, a bool).
		public static BigInteger? Integer(JsonElement value)
		{
			if (value.ValueKind != JsonValueKind.Number)
				return null;
			var raw = value.GetRawText();
			if (!IsIntegerText(raw))
				return null;
			return BigInteger.Parse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
		}

		// for item in value: a list's items, a dict's keys and a str's characters as strings; anything else is a TypeError.
		public static IEnumerable<JsonElement> Iterate(JsonElement value)
		{
			switch (value.ValueKind)
			{
				case JsonValueKind.Array:
					return value.EnumerateArray().ToList();
				case JsonValueKind.Object:
					return Keys(value).Select(AsJson).ToList();
				case JsonValueKind.String:
					return value.GetString()!.EnumerateRunes().Select(rune => AsJson(rune.ToString())).ToList();
				default:
					throw new PyError("TypeError", $"'{TypeName(value)}' object is not iterable");
			}
		}

		static IEnumerable<string> Keys(JsonElement value)
		{
			List<string> keys = [];
			foreach (var property in value.EnumerateObject())
			{
				if (!keys.Contains(property.Name))
					keys.Add(property.Name);
			}
			return keys;
		}

		static JsonElement AsJson(string text)
		{
			using var document = JsonDocument.Parse(Review.Quote(text));
			return document.RootElement.Clone();
		}

		public static string TypeName(JsonElement value) => value.ValueKind switch
		{
			JsonValueKind.Object => "dict",
			JsonValueKind.Array => "list",
			JsonValueKind.String => "str",
			JsonValueKind.True or JsonValueKind.False => "bool",
			JsonValueKind.Null => "NoneType",
			_ => Integer(value) is null ? "float" : "int",
		};

		// str(value) of what json.loads gave, as an f-string writes it: a str as it is, None, True and False, an int's digits, a float as
		// repr() writes it, and a list or dict as repr() writes them.
		public static string Str(JsonElement value) => value.ValueKind == JsonValueKind.String ? value.GetString()! : Repr(value);

		static string Repr(JsonElement value) => value.ValueKind switch
		{
			JsonValueKind.String => Py.Repr(value.GetString()!),
			JsonValueKind.Null => "None",
			JsonValueKind.True => "True",
			JsonValueKind.False => "False",
			JsonValueKind.Array => "[" + string.Join(", ", value.EnumerateArray().Select(Repr)) + "]",
			JsonValueKind.Object => "{" + string.Join(", ", Keys(value).Select(key =>
			{
				TryGet(value, key, out var item);
				return $"{Py.Repr(key)}: {Repr(item)}";
			})) + "}",
			_ => Integer(value) is { } integer ? integer.ToString(CultureInfo.InvariantCulture) : FloatRepr(value.GetDouble()),
		};

		// repr(float): the shortest digits that read back as the number (the digits "R" gives), written fixed when the decimal exponent is
		// from -4 to 15 and in e-notation, with a sign and two digits at least, otherwise; "R" itself switches to E-notation at 15.
		static string FloatRepr(double number)
		{
			if (double.IsInfinity(number))
				return number > 0 ? "inf" : "-inf";
			if (number == 0)
				return double.IsNegative(number) ? "-0.0" : "0.0";
			var sign = number < 0 ? "-" : "";
			var shortest = Math.Abs(number).ToString("R", CultureInfo.InvariantCulture);
			// "R" is d.dddE+xx or a fixed form with or without a point: its digits, and the exponent of the first nonzero one.
			var e = shortest.IndexOf('E', StringComparison.Ordinal);
			var mantissa = e < 0 ? shortest : shortest[..e];
			var exponent = e < 0 ? 0 : int.Parse(shortest[(e + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
			var point = mantissa.IndexOf('.', StringComparison.Ordinal);
			var digits = point < 0 ? mantissa : mantissa[..point] + mantissa[(point + 1)..];
			exponent += (point < 0 ? mantissa.Length : point) - 1;
			exponent -= digits.Length - digits.TrimStart('0').Length;
			digits = digits.Trim('0');
			if (exponent is >= -4 and < 16)
			{
				if (exponent < 0)
					return $"{sign}0.{new string('0', -exponent - 1)}{digits}";
				var whole = digits.Length > exponent + 1 ? digits[..(exponent + 1)] : digits.PadRight(exponent + 1, '0');
				var fraction = digits.Length > exponent + 1 ? digits[(exponent + 1)..] : "0";
				return $"{sign}{whole}.{fraction}";
			}
			var rest = digits.Length > 1 ? "." + digits[1..] : "";
			var power = Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);
			return $"{sign}{digits[0]}{rest}e{(exponent < 0 ? '-' : '+')}{power}";
		}
	}

	// The calls this script makes, through the gh CLI. Each method is virtual, so a test answers them without gh.
	// locateGh finds the gh to run: Script.Which's search of PATH, unless a test gives another.
	class GitHub(string repository, Func<string>? locateGh = null)
	{
		public string Repository { get; } = repository;

		// How many lines the file has at ref, or null when it can't be read.
		public virtual int? LineCount(string path, string reference)
		{
			byte[] data;
			try
			{
				data = Gh(["api", "-H", "Accept: application/vnd.github.raw", $"repos/{Repository}/contents/{PostClaudeReview.Quote(path)}?ref={reference}"]);
			}
			catch (Exception error) when (error is CalledProcessError or IOException or Win32Exception)
			{
				return null;
			}
			return CountLines(data);
		}

		// Line numbers count newlines only, as in DiffLines(); a last line without one still counts. Counted in bytes, so a file that
		// isn't UTF-8 can't fail the step, and a lone \r isn't read as a newline.
		public static int CountLines(byte[] data)
		{
			var newlines = data.Count(b => b == (byte)'\n');
			return newlines + (data.Length == 0 || data[^1] == (byte)'\n' ? 0 : 1);
		}

		public virtual List<JsonElement> PullFiles(BigInteger number) =>
				Pages(Text(Gh(["api", "--paginate", "--slurp", string.Create(CultureInfo.InvariantCulture, $"repos/{Repository}/pulls/{number}/files?per_page=100")])));

		// Posts the review and returns it as GitHub answered (its id among it).
		public virtual JsonElement CreateReview(BigInteger number, Review review)
		{
			var output = Text(Gh(["api", "--method", "POST", string.Create(CultureInfo.InvariantCulture, $"repos/{Repository}/pulls/{number}/reviews"), "--input", "-"], review.ToJson()));
			return PyJson.Parse(output.Length > 0 ? output : "{}");
		}

		public virtual List<JsonElement> ReviewComments(BigInteger number, string reviewId) =>
				Pages(Text(Gh(["api", "--paginate", "--slurp", string.Create(CultureInfo.InvariantCulture, $"repos/{Repository}/pulls/{number}/reviews/{reviewId}/comments?per_page=100")])));

		public virtual void UpdateReview(BigInteger number, string reviewId, string body) =>
				Gh(["api", "--method", "PUT", string.Create(CultureInfo.InvariantCulture, $"repos/{Repository}/pulls/{number}/reviews/{reviewId}"), "--input", "-"], $"{{\"body\": {Review.Quote(body)}}}");

		// [item for page in pages for item in page], as the Python read a --slurp answer.
		static List<JsonElement> Pages(string text) => PyJson.Iterate(PyJson.Parse(text)).SelectMany(PyJson.Iterate).ToList();

		// gh's stdout as text=True read it: strict UTF-8, with \r\n and a lone \r read as \n.
		static string Text(byte[] output)
		{
			try
			{
				return new UTF8Encoding(false, true).GetString(output).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
			}
			catch (DecoderFallbackException error)
			{
				throw new PyError("UnicodeDecodeError", error.Message);
			}
		}

		// Runs gh with argv, input on its stdin, and returns its stdout; a failure is a CalledProcessError without what gh said, which stays
		// out of the log: GitHub's error text can echo the request, which holds the answer's text, and the runner
		// would read a line of it that starts with :: as a workflow command.
		byte[] Gh(IReadOnlyList<string> argv, string input = "")
		{
			var start = new ProcessStartInfo(locateGh?.Invoke() ?? Script.Which("gh", Environment.GetEnvironmentVariable("PATH")))
			{
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
			};
			foreach (var arg in argv)
				start.ArgumentList.Add(arg);
			using var run = Process.Start(start)!;
			using MemoryStream output = new();
			// gh's stderr is read to its end, so gh never blocks on a full pipe, and dropped.
			var reads = Task.WhenAll(run.StandardOutput.BaseStream.CopyToAsync(output), run.StandardError.BaseStream.CopyToAsync(Stream.Null));
			try
			{
				run.StandardInput.BaseStream.Write(new UTF8Encoding(false).GetBytes(input));
				run.StandardInput.Close();
			}
			catch (IOException)
			{
				// gh exited without reading its input; its exit code says why.
			}
			run.WaitForExit();
			// GetResult throws a failed read's IOException itself, which the linking step catches; Wait would wrap it.
			reads.GetAwaiter().GetResult();
			if (run.ExitCode != 0)
				throw new CalledProcessError(["gh", .. argv], run.ExitCode, "");
			return output.ToArray();
		}
	}

	static class PostClaudeReview
	{
		// Accepted limit: the marker proves the login, not that
		// Claude wrote the review; see claude-review.yml.
		public const string Marker = "<!-- claude-review -->";
		// The second line of a review with findings outside the diff.
		public const string OffDiffMarker = "<!-- claude-review:off-diff -->";

		// Text shaped like a credential, in the formats the tokens are issued in, so a long snake_case name such as
		// ghs_installation_token_value isn't one: Anthropic keys and OAuth tokens, GitHub tokens (classic, fine-grained and today's
		// ghs_<digits>_<JWT> installation tokens), and JWTs. No boundary on the left, so text run up against a token (token_ghp_...,
		// x-eyJ...) can't hide it; a match only warns, so redacting a little too much costs little. Every class in it is ASCII,
		// which .NET and Python read alike, so the answer check's Python fallback (CREDENTIAL) matches what this matches.
		public const string CredentialPattern =
				@"sk-ant-[A-Za-z0-9_-]{20,}"
				+ @"|gh[pousr]_[0-9]+_eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+"
				+ @"|gh[pousr]_[A-Za-z0-9]{36,}"
				+ @"|github_pat_[A-Za-z0-9]{22}_[A-Za-z0-9]{59}"
				+ @"|eyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}";
		public static readonly Regex Credential = new(CredentialPattern, RegexOptions.CultureInvariant);
		public const string Redacted = "[redacted]";

		// Credential scans from every `eyJ`, and a long run of token characters (the first segment of a JWT holds the letters e, y and J) is
		// rescanned from each one: quadratic on text a diff can steer. So a token, with the dots joining its segments, that holds a run longer
		// than MaxTokenRun and one of the strings every Credential alternative starts with (CredentialStart) is replaced whole before
		// Credential looks at the text: it leaves nothing of a long JWT (its signature included) behind. A long token without one can't
		// match Credential, and legitimate review text has them (a generated test's file name, a long identifier, a digest), so it is left
		// alone. What is left has no run holding a start longer than MaxTokenRun characters, which Credential scans in time linear in the text.
		public const int MaxTokenRun = 128;
		public const string TokenChainPattern = @"[A-Za-z0-9_-]+(?:\.[A-Za-z0-9_-]+)*";
		public static readonly Regex TokenChain = new(TokenChainPattern, RegexOptions.CultureInvariant);
		public const string CredentialStartPattern = @"eyJ|gh[pousr]_|sk-ant-|github_pat_";
		public static readonly Regex CredentialStart = new(CredentialStartPattern, RegexOptions.CultureInvariant);

		public const int MaxPath = 1024;

		// Python's \s in a str pattern (str.isspace()): .NET's \s and the four separators \x1c to \x1f.
		const string Space = @"\s\x1c-\x1f";

		// A fence whose info string starts with `suggestion`, anywhere in a body (after a list or quote marker, or a lone CR, too): GitHub
		// shows its content as a change the reader can apply with one click to the line the comment sits on, and the legacy
		// `suggestion:-1+1` form changes more. Any whitespace but a line break may sit between the fence and the info string. A match
		// starts only at the start of a run of fence characters, so a long run costs a linear scan. It reads as Python's
		// (?i)((?<!`)`{3,}|(?<!~)~{3,})[^\S\r\n]*suggestion\b: here its whitespace is Python's, its case-insensitive letters are the ones
		// Python's re matches (s to U+017F, i to U+0130 and U+0131), and its \b is Python's \w ending.
		public static readonly Regex SuggestionFence = new(
				@"((?<!`)`{3,}|(?<!~)~{3,})[" + Space + @"-[\r\n]]*[sSſ][uU][gG][gG][eE][sSſ][tT][iIİı][oO][nN](?![\p{L}\p{N}_])",
				RegexOptions.CultureInvariant);
		// The one form a comment may keep: a fence on its own lines whose info string is exactly `suggestion`, holding one non-empty line.
		// The leading class and \S are disjoint, so matching is linear.
		public static readonly Regex OneLineSuggestion = new(
				@"^(`{3,}|~{3,})suggestion[ \t]*\n([" + Space + @"-[\n\r]]*[^" + Space + @"][^\n\r]*)\n\1[ \t]*$",
				RegexOptions.Multiline | RegexOptions.CultureInvariant);

		public static readonly string[] Severities = ["high", "medium", "low"];

		public const string ChangesRecommended = "### 🟡 Changes recommended";
		public const string NoChangesRecommended = "### 🟢 No changes recommended";
		public const string OffDiffHeader = "Findings outside the diff (no thread to resolve, so they hold the merge until the next push gets a fresh review):";
		// A shields.io badge for each severity, in Copilot's pill colours (red, amber, blue). GitHub serves the image through its camo
		// proxy, so a reader's browser never contacts shields.io, and the URL carries only the level; the alt text is the level, so the list
		// reads without the image.
		static readonly Dictionary<string, string> BadgeColours = new() { ["high"] = "d1242f", ["medium"] = "bf8700", ["low"] = "0969da" };
		public const int MaxTitle = 200;
		// GitHub refuses a review body over 65,536 characters (code points, as Python counts them). The markers and the findings outside
		// the diff are never cut: What changed goes first, then Advisory and Not reviewed, then the open issues past what fits. The effort
		// in the footer is capped at MaxEffort.
		public const int MaxBody = 65_536;
		public const int MaxEffort = 200;
		public const string WhatChangedCut = "_What changed in this PR was left out to fit GitHub's limit on a review's length._";
		public const string ExtrasCut = "_Advisory and Not reviewed were left out to fit GitHub's limit on a review's length._";

		// Characters that render blank but are letters or symbols (Hangul fillers, the blank Braille cell, Khmer inherent vowels), which
		// \s does not match.
		const string BlankFillers = "ᅟᅠ឴឵⠀ㅤﾠ";

		// The text with credential-shaped text replaced, and how many were replaced.
		public static (string Text, int Count) RedactCredentials(string text)
		{
			var count = 0;
			text = TokenChain.Replace(text, match =>
			{
				var chain = match.Value;
				if (chain.Split('.').Any(run => run.Length > MaxTokenRun) && CredentialStart.IsMatch(chain))
				{
					count++;
					return Redacted;
				}
				return chain;
			});
			var found = 0;
			text = Credential.Replace(text, _ =>
			{
				found++;
				return Redacted;
			});
			return (text, count + found);
		}

		// A finding's path with credential-shaped text replaced, and how many were replaced. Not the long-run rule: a long name that holds
		// one of CredentialStart's strings without being a credential (a generated test's name with `eyJ` in it) would be replaced whole by
		// it, and a path that no longer matches the diff leaves its finding outside it. A long name with none of them is left alone by
		// RedactCredentials already. A path past MaxPath is no real path and gets the full rule.
		public static (string Text, int Count) RedactPath(string path)
		{
			if (Py.Len(path) > MaxPath)
				return RedactCredentials(path);
			var found = 0;
			var text = Credential.Replace(path, _ =>
			{
				found++;
				return Redacted;
			});
			return (text, found);
		}

		// The report and findings from the review step's JSON, or MalformedFindings. The report is the fields that describe the PR, each
		// optional: today's summary (Markdown, posted as it is), or the structured overview, changes, files, advisory and not_reviewed. An
		// answer needs a summary or an overview. A finding may carry a severity.
		public static (Report Report, List<Finding> Findings) ParseFindings(string text)
		{
			JsonElement data;
			try
			{
				data = PyJson.Parse(text);
			}
			catch (PyError error) when (error.Name == "JSONDecodeError")
			{
				throw new MalformedFindings($"not JSON ({error.Message})");
			}
			if (data.ValueKind != JsonValueKind.Object || (PyJson.String(data, "summary") is null && PyJson.String(data, "overview") is null))
				throw new MalformedFindings("no summary string");
			foreach (var key in new[] { "summary", "overview", "not_reviewed" })
			{
				if (PyJson.TryGet(data, key, out var value) && value.ValueKind != JsonValueKind.String)
					throw new MalformedFindings($"{key} is not a string");
			}
			foreach (var key in new[] { "changes", "advisory" })
			{
				if (PyJson.TryGet(data, key, out var value) && !IsStrings(value))
					throw new MalformedFindings($"{key} is not a list of strings");
			}
			if (PyJson.TryGet(data, "files", out var files) && !(files.ValueKind == JsonValueKind.Array
					&& files.EnumerateArray().All(file => PyJson.String(file, "path") is not null && PyJson.String(file, "description") is not null)))
				throw new MalformedFindings("files is not a list of {path, description} strings");
			if (!PyJson.TryGet(data, "findings", out var list) || list.ValueKind != JsonValueKind.Array)
				throw new MalformedFindings("findings is not a list");
			List<Finding> findings = [];
			var index = 0;
			foreach (var finding in list.EnumerateArray())
			{
				var line = PyJson.TryGet(finding, "line", out var number) ? PyJson.Integer(number) : null;
				if (PyJson.String(finding, "path") is not { } path || line is null || PyJson.String(finding, "body") is not { } body)
					throw new MalformedFindings($"finding {index} needs a string path, an integer line and a string body");
				string? severity = null;
				if (PyJson.TryGet(finding, "severity", out var level))
				{
					severity = level.ValueKind == JsonValueKind.String ? level.GetString() : null;
					if (severity is null || !Severities.Contains(severity))
						throw new MalformedFindings($"finding {index} has a severity other than high, medium or low");
				}
				findings.Add(new Finding(path, line.Value, body, severity));
				index++;
			}
			// Only the validated fields: an extra one of another type would break the redaction.
			var report = new Report(
					PyJson.String(data, "summary"),
					PyJson.String(data, "overview"),
					PyJson.TryGet(data, "changes", out var changes) ? Strings(changes) : null,
					PyJson.TryGet(data, "files", out _) ? files.EnumerateArray().Select(file => new FileRow(PyJson.String(file, "path")!, PyJson.String(file, "description")!)).ToList() : null,
					PyJson.TryGet(data, "advisory", out var advisory) ? Strings(advisory) : null,
					PyJson.String(data, "not_reviewed"));
			return (report, findings);
		}

		static bool IsStrings(JsonElement value) => value.ValueKind == JsonValueKind.Array && value.EnumerateArray().All(item => item.ValueKind == JsonValueKind.String);

		static List<string> Strings(JsonElement value) => value.EnumerateArray().Select(item => item.GetString()!).ToList();

		// Each file's new-side line numbers in the diff: the lines a review comment can sit on. files are the PR's files as GitHub lists
		// them: a file that isn't an object with a filename fails, as the Python's file["filename"] did.
		public static Dictionary<string, HashSet<BigInteger>> DiffLines(IEnumerable<JsonElement> files)
		{
			Dictionary<string, HashSet<BigInteger>> lines = [];
			foreach (var file in files)
			{
				if (file.ValueKind != JsonValueKind.Object)
					throw new PyError("TypeError", $"{PyJson.TypeName(file)} indices must be integers or slices, not str");
				if (!PyJson.TryGet(file, "filename", out var name))
					throw new PyError("KeyError", "'filename'");
				// A filename that isn't a string is no path a finding can name; a list or dict can't be a key at all.
				if (name.ValueKind is JsonValueKind.Array or JsonValueKind.Object)
					throw new PyError("TypeError", $"unhashable type: '{PyJson.TypeName(name)}'");
				HashSet<BigInteger> commentable = name.ValueKind == JsonValueKind.String
						? lines.TryGetValue(name.GetString()!, out var known) ? known : lines[name.GetString()!] = []
						: [];
				var patch = PyJson.TryGet(file, "patch", out var value) ? value : default;
				if (patch.ValueKind != JsonValueKind.String)
				{
					// file.get("patch") or "": a falsy value is no patch, anything else has no split().
					if (Truthy(patch))
						throw new PyError("AttributeError", $"'{PyJson.TypeName(patch)}' object has no attribute 'split'");
					continue;
				}
				BigInteger? line = null;
				// GitHub's patches are newline-delimited; a split on other line breaks would also split on form feeds and other line
				// breaks inside a line's content.
				foreach (var row in patch.GetString()!.Split('\n'))
				{
					if (HunkStart(row) is { } start)
						line = start;
					else if (line is not null && !row.StartsWith('-') && !row.StartsWith('\\'))
					{
						commentable.Add(line.Value);
						line++;
					}
				}
			}
			return lines;
		}

		static bool Truthy(JsonElement value) => value.ValueKind switch
		{
			JsonValueKind.Undefined or JsonValueKind.Null or JsonValueKind.False => false,
			JsonValueKind.String => value.GetString()!.Length > 0,
			JsonValueKind.Array => value.GetArrayLength() > 0,
			JsonValueKind.Object => value.EnumerateObject().Any(),
			// By its value, as Python's bool() reads the int or float json.loads made: 0e5 and 1e-400 are 0.0, and 1e400 is inf. A double
			// gives an int's answer too: a non-zero one is never 0.0 (a long one is inf), and -0 is -0.0, which is 0.
			JsonValueKind.Number => double.Parse(value.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture) != 0,
			_ => true,
		};

		// The new-side start of a hunk, "@@ -a,b +c,d @@" (",b" and ",d" optional), as Python's ^@@ -\d+(?:,\d+)? \+(\d+)(?:,\d+)? @@ reads
		// it: \d is any Unicode decimal digit, an astral one too, and c is read by its value; null for a row that isn't one.
		static BigInteger? HunkStart(string row)
		{
			var at = 0;
			bool Literal(string text)
			{
				if (!row.AsSpan(at).StartsWith(text, StringComparison.Ordinal))
					return false;
				at += text.Length;
				return true;
			}
			string? Digits()
			{
				var start = at;
				while (at < row.Length && Rune.TryGetRuneAt(row, at, out var rune) && Rune.GetUnicodeCategory(rune) == UnicodeCategory.DecimalDigitNumber)
					at += rune.Utf16SequenceLength;
				return at > start ? row[start..at] : null;
			}
			bool Range()
			{
				if (Digits() is null)
					return false;
				var mark = at;
				if (Literal(",") && Digits() is null)
					at = mark;
				return true;
			}
			if (!Literal("@@ -") || !Range() || !Literal(" +"))
				return null;
			var number = Digits();
			if (number is null)
				return null;
			var mark = at;
			if (Literal(",") && Digits() is null)
				at = mark;
			if (!Literal(" @@"))
				return null;
			return Py.Int(number) ?? throw new PyError("ValueError", "Exceeds the limit (4300 digits) for integer string conversion");
		}

		// The summary and findings with credential-shaped text replaced, and how many were replaced: every string of the report is cleaned,
		// a file's path as a path.
		public static (Report Report, List<Finding> Findings, int Count) Redact(Report report, List<Finding> findings)
		{
			var count = 0;
			string Clean(string text, Func<string, (string, int)>? scan = null)
			{
				var (cleaned, n) = (scan ?? RedactCredentials)(text);
				count += n;
				return cleaned;
			}
			string? CleanOrNull(string? text) => text is null ? null : Clean(text);
			List<string>? CleanAll(List<string>? texts) => texts?.Select(text => Clean(text)).ToList();
			var cleaned = new Report(CleanOrNull(report.Summary), CleanOrNull(report.Overview), CleanAll(report.Changes),
					report.Files?.Select(file => new FileRow(Clean(file.Path, RedactPath), Clean(file.Description))).ToList(),
					CleanAll(report.Advisory), CleanOrNull(report.NotReviewed));
			var redacted = findings.Select(f => f with { Path = Clean(f.Path, RedactPath), Body = Clean(f.Body) }).ToList();
			return (cleaned, redacted, count);
		}

		// The body with each suggestion fence turned into a plain text fence, so no one-click suggestion applies.
		public static string DefuseSuggestions(string body) => SuggestionFence.Replace(body, "$1text");

		// Whether `line` can be the one line of a suggestion that `fence` opened. Not when it would close the block (a suggestion with no
		// content deletes the line), nor when it holds a character the reader can't see in the diff: a control or format character
		// (zero-width, bidirectional) or a Unicode line or paragraph separator, or when nothing in it is visible (spaces, combining marks and
		// the blank fillers only).
		public static bool SuggestionLineIsSafe(string fence, string line)
		{
			var closes = Regex.IsMatch(line, @"\A {0,3}" + Regex.Escape(fence[0].ToString()) + "{" + fence.Length.ToString(CultureInfo.InvariantCulture) + @",}[ \t]*\z",
					RegexOptions.CultureInvariant);
			var categories = CodePoints(line).Select(point => (point.Text, Category: point.Category)).ToList();
			var hidden = categories.Any(c => c.Category is UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator
					|| (c.Category == UnicodeCategory.Control && c.Text != "\t"));
			var blank = categories.All(c => BlankFillers.Contains(c.Text, StringComparison.Ordinal)
					|| c.Category is UnicodeCategory.SpaceSeparator or UnicodeCategory.Control or UnicodeCategory.NonSpacingMark);
			return !closes && !hidden && !blank;
		}

		// Each code point of text with its category, as Python iterates a str: a lone surrogate is a code point of its own.
		static IEnumerable<(string Text, UnicodeCategory Category)> CodePoints(string text)
		{
			for (var i = 0; i < text.Length; i++)
			{
				if (char.IsSurrogatePair(text, i))
				{
					yield return (text.Substring(i, 2), CharUnicodeInfo.GetUnicodeCategory(text, i));
					i++;
				}
				else
					yield return (text[i].ToString(), char.GetUnicodeCategory(text[i]));
			}
		}

		// The body as it is when it holds no suggestion, or exactly one well-formed single-line suggestion. Any other suggestion (several,
		// several lines, the multi-line form, an empty or hidden one, text redacted from a credential) is defused: the prompt asks for one
		// line only, but a suggestion is applied with one click and what the model writes comes from a PR it read, so the script holds the rule.
		public static string VetSuggestions(string body)
		{
			var fences = SuggestionFence.Matches(body).Count;
			if (fences == 0)
				return body;
			var block = OneLineSuggestion.Match(body);
			if (fences == 1 && block.Success && !block.Groups[2].Value.Contains(Redacted, StringComparison.Ordinal)
					&& SuggestionLineIsSafe(block.Groups[1].Value, block.Groups[2].Value))
				return body;
			return DefuseSuggestions(body);
		}

		// The severity's badge and a space, or nothing for a finding without one.
		public static string Badge(string? severity)
		{
			if (severity is null || !BadgeColours.TryGetValue(severity, out var colour))
				return "";
			var level = char.ToUpperInvariant(severity[0]) + severity[1..];
			return $"![{level}](https://img.shields.io/badge/{level}-{colour}?style=flat-square) ";
		}

		static readonly Regex BoldTitle = new(@"\A[" + Space + @"]*\*\*(.+?)\*\*", RegexOptions.CultureInvariant);

		// A finding's title: the bold first line Claude starts it with, without the **, else its first line. On one line, and at most
		// MaxTitle characters.
		public static string TitleOf(string body)
		{
			var first = Py.Strip(body).Split('\n', 2)[0];
			var bold = BoldTitle.Match(first);
			var title = string.Join(" ", Split(bold.Success ? bold.Groups[1].Value : first));
			return Py.Len(title) <= MaxTitle ? title : RStrip(Py.Head(title, MaxTitle - 1)) + "…";
		}

		// str.split() with no separator: the runs of text between Python's whitespace.
		public static List<string> Split(string text)
		{
			List<string> words = [];
			var start = -1;
			for (var i = 0; i <= text.Length; i++)
			{
				var space = i == text.Length || Py.IsSpace(text[i]);
				if (!space && start < 0)
					start = i;
				else if (space && start >= 0)
				{
					words.Add(text[start..i]);
					start = -1;
				}
			}
			return words;
		}

		static string RStrip(string text)
		{
			var end = text.Length;
			while (end > 0 && Py.IsSpace(text[end - 1]))
				end--;
			return text[..end];
		}

		// The items sorted High, Medium, Low, then unrated, keeping their order within each.
		static List<T> BySeverity<T>(IEnumerable<T> items, Func<T, string?> severity) =>
				items.OrderBy(item => severity(item) is { } level && Array.IndexOf(Severities, level) is var rank and >= 0 ? rank : Severities.Length).ToList();

		static string EscapeLinkText(string text) => Regex.Replace(text, @"([\\\[\]])", @"\$1");

		// Text that stays in one cell of a Markdown table.
		static string Cell(string text) => string.Join(" ", Split(text)).Replace("|", "\\|", StringComparison.Ordinal);

		// A Markdown list, each item's later lines indented under its bullet.
		static string Bullets(IEnumerable<string> items) => string.Join("\n", items.Select(item => "- " + Py.Strip(item).Replace("\n", "\n  ", StringComparison.Ordinal)));

		// The What changed part: today's summary as it is, then the structured overview, changes and files.
		static string WhatChanged(Report report)
		{
			List<string> parts = [Py.Strip(report.Summary ?? ""), Py.Strip(report.Overview ?? "")];
			if (report.Changes is { Count: > 0 })
				parts.Add("**Changes:**\n\n" + Bullets(report.Changes));
			if (report.Files is { Count: > 0 })
				parts.Add(string.Join("\n", new[] { "| File | Description |", "| --- | --- |" }.Concat(report.Files.Select(file => $"| `{Cell(file.Path)}` | {Cell(file.Description)} |"))));
			return string.Join("\n\n", parts.Where(part => part.Length > 0));
		}

		// The inline comments (with the finding each is for) and the off-diff bullets. lineCount(path) is the file's length at the head, or
		// null if unknown.
		public static (List<(Finding Finding, Comment Comment)> Threads, List<string> OffDiff) PlaceFindings(
				IEnumerable<Finding> findings, Dictionary<string, HashSet<BigInteger>> commentable, Func<string, int?>? lineCount = null)
		{
			lineCount ??= _ => null;
			List<(Finding, Comment)> threads = [];
			List<string> offDiff = [];
			foreach (var finding in findings)
			{
				var (path, line, body) = (finding.Path, finding.Line, finding.Body);
				var lines = commentable.TryGetValue(path, out var known) ? known : [];
				if (lines.Contains(line))
					threads.Add((finding, new Comment(path, line, VetSuggestions(body))));
				else if (lines.Count > 0 && (line < 1 || (lineCount(path) is { } length && line > length)))
				{
					// Not a line of the file: Claude got the number wrong.
					var nearest = lines.OrderBy(n => BigInteger.Abs(n - line)).ThenBy(n => n).First();
					var note = string.Create(CultureInfo.InvariantCulture, $"_Claude cited line {line}, which isn't a line of this file, so this is on the nearest line in the diff._");
					// A suggestion would replace the nearest line, not the one Claude meant.
					threads.Add((finding, new Comment(path, nearest, $"{note}\n\n{DefuseSuggestions(body)}")));
				}
				else
				{
					// In the review body a suggestion can't be applied, and a body of several paragraphs stays under its bullet when indented.
					var indented = DefuseSuggestions(body).Replace("\n", "\n  ", StringComparison.Ordinal);
					offDiff.Add(string.Create(CultureInfo.InvariantCulture, $"- `{path}:{line}`: {indented}"));
				}
			}
			return (threads, offDiff);
		}

		// The review's body in Copilot's layout, within MaxBody when the markers and off-diff findings allow. links[i] is the URL of
		// threads[i]'s thread, or null; without links the titles aren't linked.
		public static string RenderBody(Report report, List<Finding> findings, List<(Finding Finding, Comment Comment)> threads, List<string> offDiff,
				string? effort = null, IReadOnlyList<string>? notes = null, IReadOnlyList<string?>? links = null)
		{
			notes ??= [];
			links ??= threads.Select(_ => (string?)null).ToList();
			if (links.Count != threads.Count)
				throw new ArgumentException("one link for each thread");
			var issues = BySeverity(threads.Zip(links), pair => pair.First.Finding.Severity)
					.Select(pair => Badge(pair.First.Finding.Severity) + (pair.Second is { } url
							? $"[{EscapeLinkText(TitleOf(pair.First.Finding.Body))}]({url})"
							: TitleOf(pair.First.Finding.Body)))
					.ToList();
			var changed = WhatChanged(report);
			effort = effort is { Length: > 0 } ? string.Join(" ", Split(effort)) : "";
			if (Py.Len(effort) > MaxEffort)
				effort = Py.Head(effort, MaxEffort - 1) + "…";
			var footer = effort.Length > 0 ? $"Claude Review · Review effort: {effort}" : "Claude Review";
			footer = footer.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal);
			var hasExtras = report.Advisory is { Count: > 0 } || Py.Strip(report.NotReviewed ?? "").Length > 0;

			string Compose(string changed, int shown, bool extras = true)
			{
				List<string> parts = [findings.Count > 0 ? ChangesRecommended : NoChangesRecommended];
				if (findings.Count > 0)
					parts.Add(TitleOf(BySeverity(findings, finding => finding.Severity)[0].Body));
				if (issues.Count > 0)
				{
					var count = $"{issues.Count} open issue" + (issues.Count == 1 ? "" : "s");
					var listed = string.Join("\n", issues.Take(shown).Select(issue => $"- {issue}"));
					if (shown < issues.Count)
						listed += $"\n\n_{issues.Count - shown} more in the threads below, left out to fit GitHub's limit._";
					parts.Add($"<details open><summary><b>{count}</b></summary>\n\n{listed}\n\n</details>");
				}
				if (changed.Length > 0)
					parts.Add($"<details><summary><b>What changed in this PR</b></summary>\n\n{changed}\n\n</details>");
				if (!extras)
					parts.Add(ExtrasCut);
				else
				{
					if (report.Advisory is { Count: > 0 })
						parts.Add("**Advisory (not blocking)**\n\n" + Bullets(report.Advisory));
					if (Py.Strip(report.NotReviewed ?? "").Length > 0)
						parts.Add("**Not reviewed**\n\n" + Py.Strip(report.NotReviewed!));
				}
				parts.AddRange(notes);
				// The last section with bullets: PR Auto-Merge reads every "- " line after its header as a finding.
				if (offDiff.Count > 0)
					parts.Add(OffDiffHeader + "\n\n" + string.Join("\n", offDiff));
				parts.Add($"<sub>{footer}</sub>");
				var markers = offDiff.Count > 0 ? $"{Marker}\n{OffDiffMarker}" : Marker;
				return $"{markers}\n" + string.Join("\n\n", parts);
			}

			var body = Compose(changed, issues.Count);
			if (Py.Len(body) > MaxBody && changed.Length > 0)
			{
				changed = WhatChangedCut;
				body = Compose(changed, issues.Count);
			}
			var extras = true;
			if (Py.Len(body) > MaxBody && hasExtras)
			{
				extras = false;
				body = Compose(changed, issues.Count, extras);
			}
			var shown = issues.Count;
			while (Py.Len(body) > MaxBody && shown > 0)
			{
				shown--;
				body = Compose(changed, shown, extras);
			}
			return body;
		}

		// The review to post, and how to render its body with the threads' links: inline comments for findings on the diff, the rest in the
		// body. lineCount(path) is the file's length at the head, or null if unknown; notes are paragraphs for the body, before the findings
		// outside the diff.
		public static (Review Review, Func<IReadOnlyList<string?>, string> Linked) BuildReview(Report report, List<Finding> findings,
				Dictionary<string, HashSet<BigInteger>> commentable, string head, Func<string, int?>? lineCount = null, string? effort = null,
				IReadOnlyList<string>? notes = null)
		{
			var (threads, offDiff) = PlaceFindings(findings, commentable, lineCount);
			var body = RenderBody(report, findings, threads, offDiff, effort, notes);
			var review = new Review(head, body, threads.Select(thread => thread.Comment).ToList());
			return (review, links => RenderBody(report, findings, threads, offDiff, effort, notes, links));
		}

		// The URL of each comment's thread, from the review's comments as GitHub lists them, or null. A comment is matched by its path and
		// body; one left unmatched takes the URL at its place when GitHub lists as many comments as were posted (it lists them in the order
		// they were made). Only a string starting with https:// is a URL.
		public static List<string?> ThreadLinks(IReadOnlyList<Comment> comments, IReadOnlyList<JsonElement> posted)
		{
			var urls = posted.Select(c => PyJson.String(c, "html_url") is { } url && url.StartsWith("https://", StringComparison.Ordinal) ? url : null).ToList();
			Dictionary<(string, string), Queue<string>> byKey = [];
			for (var i = 0; i < posted.Count; i++)
			{
				if (urls[i] is null)
					continue;
				// A path or body that is a list or a dict can't key the lookup (a TypeError, so the step warns); one that is another kind of
				// value never equals a comment's.
				foreach (var key in new[] { "path", "body" })
				{
					if (PyJson.TryGet(posted[i], key, out var part) && part.ValueKind is JsonValueKind.Array or JsonValueKind.Object)
						throw new PyError("TypeError", $"unhashable type: '{PyJson.TypeName(part)}'");
				}
				if (urls[i] is { } url && PyJson.String(posted[i], "path") is { } path && PyJson.String(posted[i], "body") is { } body)
				{
					if (!byKey.TryGetValue((path, body), out var queue))
						byKey[(path, body)] = queue = new Queue<string>();
					queue.Enqueue(url);
				}
			}
			List<string?> links = [];
			for (var index = 0; index < comments.Count; index++)
			{
				if (byKey.TryGetValue((comments[index].Path, comments[index].Body), out var matched) && matched.Count > 0)
					links.Add(matched.Dequeue());
				else if (posted.Count == comments.Count)
					links.Add(urls[index]);
				else
					links.Add(null);
			}
			return links;
		}

		// urllib.parse.quote(path): every byte of its UTF-8 percent-encoded but ASCII letters, digits and _.-~/. A lone surrogate can't be
		// encoded, as it couldn't be in Python.
		public static string Quote(string path)
		{
			var quoted = new StringBuilder();
			foreach (var b in new UTF8Encoding(false, true).GetBytes(path))
			{
				var c = (char)b;
				if (c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_' or '.' or '-' or '~' or '/')
					quoted.Append(c);
				else
					quoted.Append('%').Append(b.ToString("X2", CultureInfo.InvariantCulture));
			}
			return quoted.ToString();
		}

		const string Prog = "post_claude_review.cs";

		// The script: parse the arguments and FINDINGS (from env), post the review through github(repo), or a GitHub on gh, and print what
		// was posted. The exit code; a gh call that fails throws, which Script.Run makes exit 1.
		public static int Run(IReadOnlyList<string> args, Func<string, string?> env, TextWriter stdout, TextWriter stderr, Func<string, GitHub>? github = null)
		{
			// The review job's answer check (#7 part D), and has <step>, which tells the step whether this build holds it.
			if (args is ["answer"])
				return AnswerCheck.Run(env, stdout);
			if (args is ["has", var step])
				return step == "answer" ? 0 : 1;
			var parser = new Arguments(Prog, "[-h] [--repo REPO] [--pr PR] [--head HEAD] [--effort EFFORT]",
							"Post Claude Review's findings as one PR review on the head commit.")
					.Option("--repo", "owner/name")
					.IntOption("--pr", "the PR to review")
					.Option("--head", "the head commit Claude reviewed")
					.Option("--effort", "the review effort for the body's footer, such as 'high (claude-sonnet-5-5), 2 batches'");
			if (parser.Parse(args, stdout, stderr) is { } code)
				return code;
			var repo = parser.Value("--repo", "");
			var pr = parser.IntValue("--pr", 0);
			var head = parser.Value("--head", "");
			var effort = parser.Has("--effort") ? parser.Value("--effort", "") : null;
			if (repo.Length == 0 || pr.IsZero || head.Length == 0)
				return parser.Error("--repo, --pr and --head are required to post", stderr);

			var text = env("FINDINGS") ?? "";
			if (Py.Strip(text).Length == 0)
			{
				stderr.Write("post_claude_review.cs: Claude Review's findings are empty, though Claude answered: the answer quoted a secret of the review job and was withheld.\n");
				stdout.Write("::error::Claude's review reached the post job empty: it quoted a secret of the review job, so the review job's check (or GitHub's masking) "
						+ "withheld it. A prompt-injected diff may have got Claude to quote CLAUDE_CODE_OAUTH_TOKEN, the only long-lived secret in that job (its "
						+ "GITHUB_TOKEN expires with the job): check the PR and the review job's log, and rotate CLAUDE_CODE_OAUTH_TOKEN.\n");
				return 1;
			}
			Report report;
			List<Finding> parsed;
			try
			{
				(report, parsed) = ParseFindings(text);
			}
			catch (MalformedFindings error)
			{
				stderr.Write($"post_claude_review.cs: Claude Review's findings are malformed: {error.Message}\n");
				return 1;
			}

			(report, parsed, var redactedHere) = Redact(report, parsed);
			// The review job's check redacts first; this counts what it did too.
			// A BigInteger, as Python's int is of any size.
			BigInteger redacted = redactedHere;
			if (env("REDACTED") is { Length: > 0 } counted)
				redacted += Py.Int(counted) ?? throw new PyError("ValueError", $"invalid literal for int() with base 10: {Py.Repr(counted)}");
			List<string> notes = redacted != 0 ? [string.Create(CultureInfo.InvariantCulture, $"{redacted} credential-shaped string(s) were redacted from this review.")] : [];

			var gh = (github ?? (name => new GitHub(name)))(repo);
			var (review, linked) = BuildReview(report, parsed, DiffLines(gh.PullFiles(pr)), head, path => gh.LineCount(path, head), effort, notes);
			var posted = gh.CreateReview(pr, review);
			if (review.Comments.Count > 0)
			{
				// The threads' URLs exist only once the review is posted, so the body is edited to link them. The edit fires
				// pull_request_review "edited", which PR Review Submitted ignores, and the markers and off-diff findings are the same in both bodies.
				try
				{
					if (posted.ValueKind != JsonValueKind.Object)
						throw new PyError("TypeError", $"'{PyJson.TypeName(posted)}' object is not subscriptable");
					if (!PyJson.TryGet(posted, "id", out var id))
						throw new PyError("KeyError", "'id'");
					var links = ThreadLinks(review.Comments, gh.ReviewComments(pr, PyJson.Str(id)));
					var body = linked(links);
					if (links.Any(link => link is not null) && body != review.Body)
					{
						gh.UpdateReview(pr, PyJson.Str(id), body);
						review.Body = body;
					}
				}
				catch (Exception error) when (error is PyError or CalledProcessError or IOException or Win32Exception)
				{
					var name = error switch
					{
						PyError py => py.Name,
						CalledProcessError => "CalledProcessError",
						FileNotFoundException => "FileNotFoundError",
						_ => "OSError",
					};
					stdout.Write($"::warning::Couldn't link the review's threads from its body ({name}), so it lists their titles without links.\n");
				}
			}
			var inBody = parsed.Count - review.Comments.Count;
			stdout.Write(string.Create(CultureInfo.InvariantCulture, $"Posted Claude's review of {head} on PR #{pr}: {review.Comments.Count} inline, {inBody} in the body.\n"));
			if (inBody > 0)
				stdout.Write($"::warning::{inBody} finding(s) outside the diff are in the review body; its off-diff marker holds the merge until the next push gets a fresh review.\n");
			if (redacted != 0)
				stdout.Write(string.Create(CultureInfo.InvariantCulture, $"::warning::Redacted {redacted} credential-shaped string(s) from Claude's review. They aren't this job's secrets (an answer quoting those is ")
						+ "withheld), so they are most likely sample or placeholder tokens from the PR.\n");
			return 0;
		}
	}

	// claude-review.yml's "Check Claude's answer for secrets" (#7 part D), the review job's check of each batch's answer before it
	// becomes the job output the post job's log prints: run as dotnet post_claude_review.dll answer, from the base's build. It holds the
	// one copy of the credential rules (Credential, MaxTokenRun, CredentialStart, RedactCredentials and RedactPath, above), which the
	// post job redacts with too. The step's Python heredoc is the fallback for a base whose build lacks it, held to the same recordings,
	// until #7's last part removes it.
	//
	// The answer goes out unless it quotes 16 characters in a row of the secret part of CLAUDE_CODE_OAUTH_TOKEN or the job's token (a
	// token's body after its public prefix, or a JWT's signature), compared as ASCII letters and digits after NFKC and after NFKD; then
	// only the schema's fields are passed on, a batch's past its share of the review body cut, with credential-shaped text redacted. Pieces
	// no review read whole, and files nobody read, add a finding that holds the merge, and the log lists their files.
	//
	// Values are Python's as json gives them: None (null), bool, int (BigInteger), float (double), str (string), list (List<object?>) and
	// dict (Dict). Accepted divergences from the Python: json reads a document nested deeper than its recursion limit, which depends on
	// Python's version, and its walks of the answer stop past theirs, where this stops at MaxDepth; ICU's Unicode version may be newer
	// than Python's unicodedata; and an environment variable that isn't UTF-8 reads with U+FFFD where Python escaped its bytes.
	static class AnswerCheck
	{
		// The Review steps; a test keeps it the diff step's.
		public const int MaxBatches = 4;

		const int LeakWindow = 16;
		static readonly Regex SecretPart = new(
				@"sk-ant-(?:[a-z]+[0-9]+-)?([A-Za-z0-9_-]{20,})"
				+ @"|eyJ[A-Za-z0-9_-]+\.eyJ[A-Za-z0-9_-]+\.([A-Za-z0-9_-]+)"
				+ @"|gh[pousr]_([A-Za-z0-9]{36,})"
				+ @"|github_pat_([A-Za-z0-9_]{82})",
				RegexOptions.CultureInvariant);

		// The fields that describe the PR: today's overview, changes, files, advisory and not_reviewed, or the summary of an answer from
		// before them.
		static readonly string[] ReportFields = ["summary", "overview", "changes", "advisory", "not_reviewed"];

		// A batch's share of the review body, and what a cut adds; see Joined.
		const int MaxSummaryChars = 10_000;
		const string CutNote = "\n\n_This batch's text was cut here to fit GitHub's limit on a review's length; its findings are whole._";
		const string RowsCutNote = "\n\n_This batch's later Changes, File and Advisory rows were left out to fit GitHub's limit on a review's "
				+ "length; its findings are whole._";
		const string CloseComment = " -->";
		const string NoAnswer = "This batch's review ended without an answer, so its pieces weren't reviewed.";

		public static int Run(Func<string, string?> env, TextWriter stdout)
		{
			var given = env("BATCHES") ?? "";
			var count = IsDigit(given) ? (int)BigInteger.Min(BigInteger.Max(Int(given), 1), MaxBatches) : 1;
			// Each batch's execution file and answer; null for a batch whose review didn't answer.
			List<(int Number, string Path, object? Answer)> batches = [];
			for (var number = 1; number <= count; number++)
			{
				var path = env($"EXECUTION_FILE_{N(number)}") ?? "";
				var answered = env($"ANSWERED_{N(number)}") == "true";
				var answer = path.Length > 0 && answered ? AnswerIn(path) : null;
				if (answered && answer is null)
				{
					// The step says Claude answered, so the file is unreadable or laid out differently, not a leak: fail here, so the post
					// job, whose error is about a quoted secret, doesn't run.
					WriteOutputs(env, ("findings", ""), ("redacted", "0"));
					stdout.Write($"::error::Claude answered batch {N(number)}, but its answer isn't in the action's execution file "
							+ $"({(path.Length > 0 ? path : "not set")}), so there's nothing to post. A later action pin may have changed the "
							+ "file's layout.\n");
					return 1;
				}
				batches.Add((number, path, answer));
			}
			var answers = batches.Where(batch => batch.Answer is not null).Select(batch => batch.Answer).ToList();
			if (answers.Count == 0)
			{
				// This step runs only when a Review step answered, so its batch is past BATCHES: the outputs disagree.
				WriteOutputs(env, ("findings", ""), ("redacted", "0"));
				stdout.Write($"::error::No answer of the {N(count)} batch(es) the diff step made could be read, so there's nothing to post.\n");
				return 1;
			}
			List<string> secrets = [.. new[] { env("OAUTH_TOKEN") ?? "", env("JOB_TOKEN") ?? "" }.Where(secret => secret.Length > 0)];
			if (answers.Any(answer => QuotesASecret(answer, secrets)))
			{
				WriteOutputs(env, ("findings", ""), ("redacted", "0"));
				stdout.Write("::error::Claude's answer quotes CLAUDE_CODE_OAUTH_TOKEN or the job's GITHUB_TOKEN, so it is withheld and the post "
						+ "job fails. A prompt-injected diff may have tried to leak it: check the PR, and rotate CLAUDE_CODE_OAUTH_TOKEN (the "
						+ "job's token expires with the job).\n");
				return 0;
			}
			// One review from the batches' answers: a malformed one withholds them all, as it would alone.
			var fields = new SortedDictionary<int, Dict>();
			foreach (var (number, _, answer) in batches)
			{
				if (answer is not null)
					fields[number] = SchemaFields(answer, stdout);
			}
			var malformed = fields.Values.FirstOrDefault(value => value.ContainsKey("malformed"));
			var joined = malformed ?? (count == 1 ? fields[1] : Joined(fields, count));
			var (redactedAnswer, redacted) = Redact(joined, null);
			var result = (Dict)redactedAnswer!;
			// Pieces past the last batch, and listed ones Claude didn't read whole (a Read that failed, came back cut at the token cap or in
			// part, or never happened, or a batch whose review didn't answer), so a review can't count for more than it read.
			var folder = PosixPath.NormPath(env("PIECES_DIR") is { Length: > 0 } pieces ? pieces : ".");
			var unread = new HashSet<string>(Split(env("SKIPPED") ?? ""), StringComparer.Ordinal);
			foreach (var (number, path, answer) in batches)
			{
				var listed = Split(env($"LISTED_{N(number)}") ?? "");
				var whole = listed.Count > 0 && answer is not null ? ReadWhole(path, folder) : [];
				unread.UnionWith(listed.Where(name => !whole.Contains(name)));
			}
			var sorted = unread.Order(Py.Order).ToList();
			if (sorted.Count > 0 && result.TryGetValue("findings", out var findings))
			{
				// Not on a line of the diff, so the post script puts it in the body under the off-diff marker, and PR Auto-Merge holds the
				// merge.
				var names = string.Join(", ", sorted);
				Append(findings, Held($"Claude Review didn't read all of diff pieces {names}: they're past what {N(MaxBatches)} reviews read, "
						+ "their batch's review ended without an answer, or a Read of them failed or came back in part. The log of the review "
						+ "job's \"Check Claude's answer for secrets\" step lists their files. Review those files yourself, then merge by hand."));
				stdout.Write($"::warning::Claude Review didn't read all of diff pieces {names}, so the review holds the merge. Their files:\n");
				// A path is the PR author's: no workflow command in it may run.
				ListFiles(stdout, sorted.ToHashSet(StringComparer.Ordinal), folder);
			}
			// Excluded code, binaries, submodule bumps, symlinks and LFS pointers, which nobody read.
			var held = env("HELD") ?? "";
			if (IsDigit(held) && !Int(held).IsZero && result.TryGetValue("findings", out var all))
			{
				Append(all, Held($"Claude Review didn't read {held} changed file(s): files Copilot code review excludes (such as dist, bin, "
						+ "vendor or generated files, build configs or lockfiles), files the diff shows only as binary, submodule bumps, symlinks "
						+ "or Git LFS pointers. The log of the review job's \"Check Claude's answer for secrets\" step lists them. Review them "
						+ "yourself, then merge by hand."));
				stdout.Write($"::warning::Claude Review didn't read {held} changed file(s), so the review holds the merge. The files:\n");
				ListFiles(stdout, new HashSet<string>(StringComparer.Ordinal) { "held" }, folder);
			}
			WriteOutputs(env, ("findings", PyValue.Dumps(result)), ("redacted", N(redacted)));
			if (redacted != 0)
				stdout.Write($"Redacted {N(redacted)} credential-shaped string(s) from Claude's answer.\n");
			return 0;
		}

		static string N(int number) => number.ToString(CultureInfo.InvariantCulture);

		// int() of a str.isdigit() string: a digit int() doesn't read (a superscript) raises ValueError there, uncaught.
		static BigInteger Int(string text) =>
				Py.Int(text) ?? throw new PyError("ValueError", $"invalid literal for int() with base 10: {Py.Repr(text)}");

		// str.isdigit(): not empty, and each code point a digit (Unicode's decimal and digit numerics, superscripts among them).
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

		// str.split(): text split at each run of whitespace (str.isspace()), none of the parts empty.
		public static List<string> Split(string text)
		{
			var parts = new List<string>();
			var start = -1;
			for (var i = 0; i <= text.Length; i++)
			{
				var space = i == text.Length || Py.IsSpace(text[i]);
				if (space && start >= 0)
				{
					parts.Add(text[start..i]);
					start = -1;
				}
				else if (!space && start < 0)
					start = i;
			}
			return parts;
		}

		static Dict Held(string body) => PyValue.Of(("path", "diff"), ("line", BigInteger.Zero), ("severity", "high"), ("body", body));

		// answer["findings"].append(finding): findings is the list schema_fields made, or the joined one.
		static void Append(object? findings, Dict finding) => ((List<object?>)findings!).Add(finding);

		// The rows INDEX gives for the named pieces, each as the log shows it, between stop-commands markers.
		static void ListFiles(TextWriter stdout, HashSet<string> names, string folder)
		{
			var token = Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
			stdout.Write($"::stop-commands::{token}\n");
			foreach (var row in FilesOf(names, folder))
				stdout.Write("  " + row.Replace("\t", "  ", StringComparison.Ordinal) + "\n");
			stdout.Write($"::{token}::\n");
		}

		// Appends each output to GITHUB_OUTPUT: an empty one as name=, any other between delimiters no value can hold.
		static void WriteOutputs(Func<string, string?> env, params (string Name, string Value)[] outputs)
		{
			var path = env("GITHUB_OUTPUT") ?? throw new PyError("KeyError", "'GITHUB_OUTPUT'");
			var text = new StringBuilder();
			foreach (var (name, value) in outputs)
			{
				if (value.Length == 0)
				{
					text.Append(name).Append("=\n");
					continue;
				}
				var delimiter = "EOF_" + Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(8));
				text.Append(name).Append("<<").Append(delimiter).Append('\n').Append(value).Append('\n').Append(delimiter).Append('\n');
			}
			File.AppendAllText(path, text.ToString(), new UTF8Encoding(false));
		}

		// The execution file's messages, or null where Python's open and json.load raised OSError or ValueError (a file that isn't UTF-8,
		// isn't JSON, or holds an integer past int()'s limit). A document nested past MaxDepth is a RecursionError, uncaught.
		static object? Messages(string path)
		{
			try
			{
				return PyValue.Loads(new UTF8Encoding(false, true).GetString(File.ReadAllBytes(path)));
			}
			catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException
					or DecoderFallbackException or PyError { Name: "JSONDecodeError" or "ValueError" })
			{
				return null;
			}
		}

		// Claude's answer from the execution file: the last result message's structured_output, when it has one; else null.
		public static object? AnswerIn(string path)
		{
			if (Messages(path) is not List<object?> messages)
				return null;
			for (var i = messages.Count - 1; i >= 0; i--)
			{
				if (messages[i] is Dict message && PyValue.Is(message.GetValueOrDefault("type"), "result")
						&& PyValue.Truthy(message.GetValueOrDefault("structured_output")))
					return message["structured_output"];
			}
			return null;
		}

		// The names of the pieces in folder that Claude read whole, from the execution file. A piece counts when a Read of it came back
		// with no error and the tool's own account of the result (tool_use_result.file) starts at line 1, covers totalLines and wasn't cut
		// at the token cap (truncatedByTokenCap; the text then carries no banner). A result message holding more than one result, or none
		// of that account, doesn't count, so a later layout can only hold the merge. A tool use's id is a dict key, so it matches as
		// Python's hash and == match (1, 1.0 and true alike), and one that can't be hashed (a list or object) is a TypeError, uncaught.
		public static HashSet<string> ReadWhole(string path, string folder)
		{
			HashSet<string> done = new(StringComparer.Ordinal);
			if (Messages(path) is not List<object?> messages)
				return done;
			Dictionary<PyValue.Key, string> calls = [];
			foreach (var item in messages)
			{
				if (item is not Dict message)
					continue;
				var content = PyValue.GetOrEmpty(message.GetValueOrDefault("message")).GetValueOrDefault("content");
				var blocks = content is List<object?> list ? list.OfType<Dict>().ToList() : [];
				var type = message.GetValueOrDefault("type");
				if (PyValue.Is(type, "assistant"))
				{
					foreach (var block in blocks)
					{
						var filePath = PyValue.Is(block.GetValueOrDefault("type"), "tool_use")
								? PyValue.GetOrEmpty(block.GetValueOrDefault("input")).GetValueOrDefault("file_path") : null;
						if (PyValue.Is(block.GetValueOrDefault("name"), "Read") && filePath is string file
								&& PosixPath.DirName(PosixPath.NormPath(file)) == folder)
							calls[PyValue.Hash(block.GetValueOrDefault("id"))] = PosixPath.BaseName(file);
					}
				}
				else if (PyValue.Is(type, "user"))
				{
					var results = blocks.Where(block => PyValue.Is(block.GetValueOrDefault("type"), "tool_result")).ToList();
					var file = message.GetValueOrDefault("tool_use_result") is Dict account ? account.GetValueOrDefault("file") : null;
					if (results.Count != 1 || !calls.TryGetValue(PyValue.Hash(results[0].GetValueOrDefault("tool_use_id")), out var name)
							|| file is not Dict account2)
						continue;
					var (lines, total) = (account2.GetValueOrDefault("numLines"), account2.GetValueOrDefault("totalLines"));
					if (!PyValue.Truthy(results[0].GetValueOrDefault("is_error")) && !PyValue.Truthy(account2.GetValueOrDefault("truncatedByTokenCap"))
							&& PyValue.EqualsOne(account2.GetValueOrDefault("startLine")) && lines is BigInteger read && total is BigInteger all
							&& read >= all)
						// results[0]["tool_use_id"]: a result with none matched a call with none, as None, and has no such key.
						done.Add(results[0].ContainsKey("tool_use_id") ? name : throw new PyError("KeyError", "'tool_use_id'"));
				}
			}
			return done;
		}

		// INDEX's lines for the named pieces: each piece's line, then its files' lines (a tab first). A missing INDEX gives none; one that
		// isn't UTF-8 is a UnicodeDecodeError, uncaught.
		public static List<string> FilesOf(HashSet<string> names, string folder)
		{
			string text;
			try
			{
				var bytes = File.ReadAllBytes(PosixPath.Join(folder, "INDEX"));
				try
				{
					text = new UTF8Encoding(false, true).GetString(bytes);
				}
				catch (DecoderFallbackException error)
				{
					throw new PyError("UnicodeDecodeError", error.Message);
				}
			}
			catch (Exception error) when (error is IOException or UnauthorizedAccessException)
			{
				return [];
			}
			// Read as text: \r\n and a lone \r are \n.
			var rows = Py.SplitLines(text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n')).Skip(1);
			List<string> shown = [];
			var keep = false;
			foreach (var row in rows)
			{
				if (!row.StartsWith('\t'))
					keep = names.Contains(row.Split('\t', 2)[0]);
				if (keep)
					shown.Add(row);
			}
			return shown;
		}

		// Every str in the answer, a dict's keys among them, in order.
		static IEnumerable<string> StringsIn(object? value)
		{
			switch (value)
			{
				case string text:
					yield return text;
					break;
				case List<object?> list:
					foreach (var item in list)
					{
						foreach (var text in StringsIn(item))
							yield return text;
					}
					break;
				case Dict dict:
					foreach (var (key, item) in dict)
					{
						yield return key;
						foreach (var text in StringsIn(item))
							yield return text;
					}
					break;
			}
		}

		// Each finding's line read as a character code (a bool is 1 or 0), a channel StringsIn doesn't see.
		static IEnumerable<int> LinesAsCharacters(object? answer)
		{
			if (answer is not Dict dict || dict.GetValueOrDefault("findings") is not List<object?> findings)
				yield break;
			foreach (var finding in findings)
			{
				if (finding is Dict found && PyValue.AsInt(found.GetValueOrDefault("line")) is { } line && line >= 0 && line <= 0x10FFFF)
					yield return (int)line;
			}
		}

		// Text's code points, a surrogate pair being one and a lone surrogate one too.
		static void AddCodePoints(List<int> points, string text)
		{
			for (var i = 0; i < text.Length; i++)
			{
				if (char.IsSurrogatePair(text, i))
				{
					points.Add(char.ConvertToUtf32(text[i], text[i + 1]));
					i++;
				}
				else
					points.Add(text[i]);
			}
		}

		// The ASCII letters and digits of the code points after the form maps look-alikes (fullwidth, mathematical) to them. A surrogate,
		// which Python's str may hold alone (a chr() of a finding's line, a \ud800 escape), is neither, and no character composes with one,
		// so the text is normalized between them: .NET's Normalize refuses a lone surrogate.
		public static string LettersAndDigits(IReadOnlyList<int> points, NormalizationForm form)
		{
			var letters = new StringBuilder();
			var run = new StringBuilder();
			void Flush()
			{
				foreach (var c in run.ToString().Normalize(form))
				{
					if (char.IsAsciiLetterOrDigit(c))
						letters.Append(c);
				}
				run.Clear();
			}
			foreach (var point in points)
			{
				if (point is >= 0xD800 and <= 0xDFFF)
					Flush();
				else
					run.Append(char.ConvertFromUtf32(point));
			}
			Flush();
			return letters.ToString();
		}

		static List<int> CodePoints(string text)
		{
			List<int> points = [];
			AddCodePoints(points, text);
			return points;
		}

		// Whether the answer quotes LeakWindow characters in a row of a secret's secret part (or of the secret, stripped, when it has no
		// token's shape), compared as ASCII letters and digits under both NFKC and NFKD: NFKC composes a letter and a combining mark after
		// it into one non-ASCII letter, so a mark on each letter strips the letters; NFKD splits an accented letter into its base letter
		// and a mark, so pieces joined by accented letters keep a letter between them. Each form catches the other's gap.
		public static bool QuotesASecret(object? answer, IReadOnlyList<string> secrets)
		{
			// "\n".join([*strings_in(answer), lines_as_characters(answer)])
			List<int> joined = [];
			foreach (var text in StringsIn(answer))
			{
				AddCodePoints(joined, text);
				joined.Add('\n');
			}
			joined.AddRange(LinesAsCharacters(answer));
			string[] texts = [LettersAndDigits(joined, NormalizationForm.FormKC), LettersAndDigits(joined, NormalizationForm.FormKD)];
			foreach (var secret in secrets)
			{
				List<string> parts = [.. SecretPart.Matches(secret).SelectMany(match => Enumerable.Range(1, match.Groups.Count - 1).Select(i => match.Groups[i]))
						.Where(group => group.Success && group.Length > 0).Select(group => group.Value)];
				foreach (var part in (parts.Count > 0 ? parts : [Py.Strip(secret)]).Select(part => LettersAndDigits(CodePoints(part), NormalizationForm.FormKD)))
				{
					for (var start = 0; start + LeakWindow <= part.Length; start++)
					{
						var window = part.Substring(start, LeakWindow);
						if (texts.Any(text => text.Contains(window, StringComparison.Ordinal)))
							return true;
					}
				}
			}
			return false;
		}

		// Why the answer doesn't fit the schema, as ParseFindings judges it, or null. Each reason is fixed text with at most an index, so it
		// holds nothing from the answer.
		public static string? Malformed(object? answer)
		{
			if (answer is not Dict dict || !(dict.GetValueOrDefault("summary") is string || dict.GetValueOrDefault("overview") is string))
				return "no summary or overview string";
			foreach (var key in (string[])["summary", "overview", "not_reviewed"])
			{
				if (dict.TryGetValue(key, out var value) && value is not string)
					return $"{key} is not a string";
			}
			foreach (var key in (string[])["changes", "advisory"])
			{
				if (dict.TryGetValue(key, out var value) && !(value is List<object?> items && items.All(item => item is string)))
					return $"{key} is not a list of strings";
			}
			if (dict.TryGetValue("files", out var files) && !(files is List<object?> rows && rows.All(file =>
					file is Dict row && row.GetValueOrDefault("path") is string && row.GetValueOrDefault("description") is string)))
				return "files is not a list of path and description strings";
			if (dict.GetValueOrDefault("findings") is not List<object?> findings)
				return "findings is not a list";
			for (var index = 0; index < findings.Count; index++)
			{
				// Bounded, so no single line can carry a token as one big number.
				if (!(findings[index] is Dict finding && finding.GetValueOrDefault("path") is string
						&& finding.GetValueOrDefault("line") is BigInteger line && line >= 0 && line <= 1_000_000
						&& finding.GetValueOrDefault("body") is string))
					return $"finding {N(index)} needs a string path, an integer line up to 1000000 and a string body";
				if (finding.TryGetValue("severity", out var severity) && !(severity is string level && PostClaudeReview.Severities.Contains(level)))
					return $"finding {N(index)} has a severity other than high, medium or low";
			}
			return null;
		}

		// Only what gets posted: the fields that describe the PR, and each finding's path, line, severity and body. A malformed answer
		// becomes a fixed placeholder holding none of it, so nothing the check didn't compare reaches the post job's log, and the post
		// script still rejects it rather than posting "No findings". The reason is printed here, since the post job's error can't name it.
		static Dict SchemaFields(object? answer, TextWriter stdout)
		{
			if (Malformed(answer) is { } reason)
			{
				stdout.Write($"::error::Claude's answer doesn't fit the schema ({reason}), so it is withheld and the post job fails.\n");
				return PyValue.Of(("malformed", $"Claude's answer was withheld: {reason}"));
			}
			var dict = (Dict)answer!;
			var fields = new Dict(StringComparer.Ordinal);
			foreach (var key in ReportFields)
			{
				if (dict.TryGetValue(key, out var value))
					fields[key] = value;
			}
			if (dict.TryGetValue("files", out var files))
				fields["files"] = ((List<object?>)files!).Cast<Dict>().Select(file => (object?)PyValue.Of(("path", file["path"]), ("description", file["description"]))).ToList();
			fields["findings"] = ((List<object?>)dict["findings"]!).Cast<Dict>().Select(finding =>
			{
				var kept = new Dict(StringComparer.Ordinal);
				foreach (var key in (string[])["path", "line", "severity", "body"])
				{
					if (finding.TryGetValue(key, out var value))
						kept[key] = value;
				}
				return (object?)kept;
			}).ToList();
			return fields;
		}

		// One review from several batches' fields. GitHub refuses a review body over 65,536 characters, and the findings outside the diff go
		// in it after the fields that describe the PR, whole. So each batch's fields keep at most its quarter of 40,000 characters: past
		// that, its not_reviewed is cut to a quarter of the share first, then its files rows go, last first, then its changes, then its
		// advisory, saying so, and only then is its overview cut, saying so (QuotedWithin). Each batch's overview and not_reviewed go under
		// its own heading, its rows concatenated (a path in two batches keeps both rows), and a batch that didn't answer in not_reviewed.
		// A finding an earlier batch already reported (the same path, line and body, whatever its severity) is posted once, the first's;
		// one batch's own findings are kept as it answered.
		static Dict Joined(SortedDictionary<int, Dict> fields, int count)
		{
			var shares = fields.ToDictionary(field => field.Key, field => WithinShare(field.Value));
			string Heading(int number, string text) => $"**Batch {N(number)} of {N(count)}**\n\n{text}";
			var overview = string.Join("\n\n", new[] { $"Claude Review read this PR's diff in {N(count)} batches, a review each." }.Concat(
					fields.Keys.Where(number => shares[number].Overview.Length > 0).Select(number => Heading(number, shares[number].Overview))));
			var notReviewed = string.Join("\n\n", Enumerable.Range(1, count)
					.Where(number => !shares.ContainsKey(number) || shares[number].NotReviewed is not null)
					.Select(number => Heading(number, shares.TryGetValue(number, out var share) ? share.NotReviewed! : NoAnswer)));
			var answer = PyValue.Of(("overview", overview));
			foreach (var key in (string[])["changes", "files", "advisory"])
			{
				var rows = fields.Keys.SelectMany(number => shares[number].Rows.GetValueOrDefault(key) ?? []).ToList();
				if (rows.Count > 0)
					answer[key] = rows;
			}
			if (notReviewed.Length > 0)
				answer["not_reviewed"] = notReviewed;
			List<object?> joined = [];
			HashSet<string> seen = new(StringComparer.Ordinal);
			foreach (var (_, batch) in fields)
			{
				var findings = ((List<object?>)batch["findings"]!).Cast<Dict>().ToList();
				var keys = findings.Select(finding => PyValue.Dumps(new List<object?> { finding["path"], finding["line"], finding["body"] })).ToList();
				joined.AddRange(findings.Where((_, i) => !seen.Contains(keys[i])));
				seen.UnionWith(keys);
			}
			answer["findings"] = joined;
			return answer;
		}

		sealed class Share
		{
			public string Overview = "";
			public string? NotReviewed;
			// changes, files and advisory, in that order, each only when the batch gave a row of it.
			public readonly Dictionary<string, List<object?>> Rows = new(StringComparer.Ordinal);

			public int Size => Py.Len(Overview) + Py.Len(NotReviewed ?? "") + Rows.Sum(rows => rows.Value.Sum(row => row is Dict file
					? Py.Len((string)file["path"]!) + Py.Len((string)file["description"]!) : Py.Len((string)row!)));
		}

		// A batch's fields, its summary and overview as one overview, cut to MaxSummaryChars.
		static Share WithinShare(Dict fields)
		{
			var batch = new Share
			{
				Overview = string.Join("\n\n", new[] { "summary", "overview" }.Select(key => fields.GetValueOrDefault(key)).Where(PyValue.Truthy).Cast<string>()),
			};
			foreach (var key in (string[])["changes", "files", "advisory"])
			{
				if (PyValue.Truthy(fields.GetValueOrDefault(key)))
					batch.Rows[key] = [.. (List<object?>)fields[key]!];
			}
			if (PyValue.Truthy(fields.GetValueOrDefault("not_reviewed")))
				batch.NotReviewed = (string)fields["not_reviewed"]!;
			if (batch.Size <= MaxSummaryChars)
				return batch;
			// Too long: not_reviewed keeps at most a quarter of the share, then rows go, then the overview is cut.
			if (batch.NotReviewed is not null)
			{
				batch.NotReviewed = QuotedWithin(batch.NotReviewed, MaxSummaryChars / 4);
				if (batch.Size <= MaxSummaryChars)
					return batch;
			}
			var rowsCut = 0;
			foreach (var key in (string[])["files", "changes", "advisory"])
			{
				while (batch.Rows.TryGetValue(key, out var rows) && rows.Count > 0 && batch.Size + RowsCutNote.Length > MaxSummaryChars)
				{
					rows.RemoveAt(rows.Count - 1);
					rowsCut = RowsCutNote.Length;
				}
			}
			// No rows are left: the overview gets what not_reviewed and the note leave.
			if (batch.Size + rowsCut > MaxSummaryChars)
				batch.Overview = QuotedWithin(batch.Overview, MaxSummaryChars - rowsCut - Py.Len(batch.NotReviewed ?? ""));
			if (rowsCut > 0)
				batch.Overview += RowsCutNote;
			return batch;
		}

		// Text cut to share characters, as a quote. A cut can leave a code fence, a <details> or an HTML comment open, which would turn the
		// note and the later sections into code or hide them. So the part kept is posted as a quote: Markdown ends a fence (however
		// indented, in a list or not) with the quote that holds it, and the HTML parser ends a <details> at the quote's end tag. A comment
		// hides everything up to its end, so one the part leaves open is closed. The cut is at a line's end, except in a first line too
		// long to fit the share quoted. Markdown also ends a line at "\r\n" and at a lone "\r", so a cut text's lines end in "\n" alone
		// first: a line Markdown sees without its "> " would end the quote early.
		public static string QuotedWithin(string text, int share)
		{
			if (Py.Len(text) <= share)
				return text;
			text = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
			if (Py.Len(text) <= share)
				return text;
			var budget = share - CutNote.Length - CloseComment.Length;
			List<string> quoted = [];
			var size = 0;
			// Quoting only adds characters, so the text's lines run past the budget before they end.
			foreach (var part in text.Split('\n'))
			{
				var line = part.Length > 0 ? $"> {part}" : ">";
				var join = quoted.Count > 0 ? 1 : 0;
				if (size + Py.Len(line) + join > budget)
				{
					if (quoted.Count == 0)
						quoted.Add(Slice(line, budget));
					break;
				}
				size += Py.Len(line) + join;
				quoted.Add(line);
			}
			var kept = string.Join("\n", quoted);
			if (kept.LastIndexOf("<!--", StringComparison.Ordinal) > kept.LastIndexOf("-->", StringComparison.Ordinal))
				kept += CloseComment;
			return kept + CutNote;
		}

		// text[:end], a negative end counting from the end, in code points.
		static string Slice(string text, int end) => Py.Head(text, end >= 0 ? end : Math.Max(Py.Len(text) + end, 0));

		// The value with credential-shaped text redacted in each str (a finding's path by RedactPath, which a key of "path" picks, down
		// through lists), and how many were redacted.
		static (object? Value, int Count) Redact(object? value, string? key)
		{
			switch (value)
			{
				case string text:
					return key == "path" ? PostClaudeReview.RedactPath(text) : PostClaudeReview.RedactCredentials(text);
				case List<object?> list:
					var items = list.Select(item => Redact(item, key)).ToList();
					return (items.Select(item => item.Value).ToList(), items.Sum(item => item.Count));
				case Dict dict:
					var redacted = new Dict(StringComparer.Ordinal);
					var count = 0;
					foreach (var (name, item) in dict)
					{
						var (kept, found) = Redact(item, name);
						redacted[name] = kept;
						count += found;
					}
					return (redacted, count);
				default:
					return (value, 0);
			}
		}
	}

	// posixpath's normpath, dirname, basename and join, as the answer check matches a Read's path to the pieces' folder.
	static class PosixPath
	{
		public static string NormPath(string path)
		{
			if (path.Length == 0)
				return ".";
			var initial = !path.StartsWith('/') ? 0 : path.StartsWith("//", StringComparison.Ordinal) && !path.StartsWith("///", StringComparison.Ordinal) ? 2 : 1;
			List<string> parts = [];
			foreach (var part in path.Split('/'))
			{
				if (part is "" or ".")
					continue;
				if (part != ".." || (initial == 0 && parts.Count == 0) || (parts.Count > 0 && parts[^1] == ".."))
					parts.Add(part);
				else if (parts.Count > 0)
					parts.RemoveAt(parts.Count - 1);
			}
			var normal = new string('/', initial) + string.Join('/', parts);
			return normal.Length > 0 ? normal : ".";
		}

		public static string DirName(string path)
		{
			var head = path[..(path.LastIndexOf('/') + 1)];
			return head.Length > 0 && head.Any(c => c != '/') ? head.TrimEnd('/') : head;
		}

		public static string BaseName(string path) => path[(path.LastIndexOf('/') + 1)..];

		public static string Join(string folder, string name) =>
				name.StartsWith('/') ? name : folder.Length == 0 || folder.EndsWith('/') ? folder + name : folder + "/" + name;
	}

	// Values as Python's json module gives them (see AnswerCheck): json.loads, json.dumps, and the truth and equality the check reads them
	// with.
	static class PyValue
	{
		// How deep json.loads reads here: Python's limit depends on its version, and its walks of the answer stop at about 1,000 levels.
		public const int MaxDepth = 1000;

		// A dict from key: value pairs, in order.
		public static Dict Of(params (string Key, object? Value)[] pairs)
		{
			var dict = new Dict(StringComparer.Ordinal);
			foreach (var (key, value) in pairs)
				dict[key] = value;
			return dict;
		}

		// value == text: only a str can equal one.
		public static bool Is(object? value, string text) => value is string found && found == text;

		// value == 1: an int of 1, True, or a float of 1.0.
		public static bool EqualsOne(object? value) => value switch
		{
			BigInteger number => number.IsOne,
			bool flag => flag,
			double number => number == 1,
			_ => false,
		};

		// isinstance(value, int): an int, or a bool as 1 or 0.
		public static BigInteger? AsInt(object? value) => value switch
		{
			BigInteger number => number,
			bool flag => flag ? BigInteger.One : BigInteger.Zero,
			_ => null,
		};

		// bool(value).
		public static bool Truthy(object? value) => value switch
		{
			null => false,
			bool flag => flag,
			BigInteger number => !number.IsZero,
			double number => number != 0, // NaN is true
			string text => text.Length > 0,
			List<object?> list => list.Count > 0,
			Dict dict => dict.Count > 0,
			_ => true,
		};

		static readonly Dict Empty = new(StringComparer.Ordinal);

		// (value or {}), on which Python calls .get: a true value that isn't a dict has no .get, an AttributeError, uncaught.
		public static Dict GetOrEmpty(object? value) => !Truthy(value) ? Empty
				: value as Dict ?? throw new PyError("AttributeError", $"'{TypeName(value)}' object has no attribute 'get'");

		static string TypeName(object? value) => value switch
		{
			null => "NoneType",
			bool => "bool",
			BigInteger => "int",
			double => "float",
			string => "str",
			List<object?> => "list",
			_ => "dict",
		};

		// A value as a dict key: equal keys are the ones Python's hash and == make equal. A number is its value (1, 1.0 and True alike;
		// json gives one NaN object, so NaN is a key too); a list or dict is unhashable, a TypeError, uncaught.
		public readonly record struct Key(string Kind, string Value);

		public static Key Hash(object? value) => value switch
		{
			null => new("None", ""),
			bool flag => new("number", flag ? "1" : "0"),
			BigInteger number => new("number", number.ToString(CultureInfo.InvariantCulture)),
			double number when double.IsNaN(number) => new("nan", ""),
			double number when double.IsFinite(number) && Math.Floor(number) == number =>
					new("number", new BigInteger(number).ToString(CultureInfo.InvariantCulture)),
			double number => new("number", number.ToString("R", CultureInfo.InvariantCulture)),
			string text => new("str", text),
			_ => throw new PyError("TypeError", $"unhashable type: '{TypeName(value)}'"),
		};

		// json.loads: what Python's C scanner reads. Only " ", \t, \n and \r are whitespace, and a leading BOM is an error. NaN, Infinity and
		// -Infinity are floats. A number with a fraction or an exponent is a float (inf past its range), any other an int, which int()
		// refuses past 4,300 digits (a ValueError, not a JSONDecodeError). A string holds no raw control character and only JSON's escapes;
		// a \u escape is that UTF-16 code unit, so a pair is one character and an unpaired one stays a surrogate. A repeated key keeps its
		// first place and takes its last value. A document nested past MaxDepth is a RecursionError.
		public static object? Loads(string text)
		{
			if (text.StartsWith('\uFEFF'))
				throw Error("Unexpected UTF-8 BOM (decode using utf-8-sig)");
			var reader = new Reader(text);
			reader.Skip();
			var value = reader.Value(0);
			reader.Skip();
			return reader.AtEnd ? value : throw Error("Extra data");
		}

		static PyError Error(string message) => new("JSONDecodeError", message);

		sealed class Reader(string text)
		{
			int at;

			public bool AtEnd => at == text.Length;

			public void Skip()
			{
				while (at < text.Length && text[at] is ' ' or '\t' or '\n' or '\r')
					at++;
			}

			bool Take(string word)
			{
				if (!text.AsSpan(at).StartsWith(word, StringComparison.Ordinal))
					return false;
				at += word.Length;
				return true;
			}

			public object? Value(int depth)
			{
				if (at >= text.Length)
					throw Error("Expecting value");
				switch (text[at])
				{
					case '"':
						at++;
						return String();
					case '{':
						return Object(depth + 1);
					case '[':
						return Array(depth + 1);
				}
				if (Take("null"))
					return null;
				if (Take("true"))
					return true;
				if (Take("false"))
					return false;
				if (Take("NaN"))
					return double.NaN;
				if (Take("Infinity"))
					return double.PositiveInfinity;
				if (Take("-Infinity"))
					return double.NegativeInfinity;
				return Number();
			}

			static void Deeper(int depth)
			{
				if (depth > MaxDepth)
					throw new PyError("RecursionError", "maximum recursion depth exceeded while decoding a JSON document");
			}

			Dict Object(int depth)
			{
				Deeper(depth);
				at++;
				var dict = new Dict(StringComparer.Ordinal);
				Skip();
				if (at < text.Length && text[at] == '}')
				{
					at++;
					return dict;
				}
				while (true)
				{
					if (at >= text.Length || text[at] != '"')
						throw Error("Expecting property name enclosed in double quotes");
					at++;
					var key = String();
					Skip();
					if (at >= text.Length || text[at] != ':')
						throw Error("Expecting ':' delimiter");
					at++;
					Skip();
					dict[key] = Value(depth);
					Skip();
					if (at < text.Length && text[at] == '}')
					{
						at++;
						return dict;
					}
					if (at >= text.Length || text[at] != ',')
						throw Error("Expecting ',' delimiter");
					at++;
					Skip();
				}
			}

			List<object?> Array(int depth)
			{
				Deeper(depth);
				at++;
				List<object?> list = [];
				Skip();
				if (at < text.Length && text[at] == ']')
				{
					at++;
					return list;
				}
				while (true)
				{
					list.Add(Value(depth));
					Skip();
					if (at < text.Length && text[at] == ']')
					{
						at++;
						return list;
					}
					if (at >= text.Length || text[at] != ',')
						throw Error("Expecting ',' delimiter");
					at++;
					Skip();
				}
			}

			// After the opening quote.
			string String()
			{
				var value = new StringBuilder();
				while (true)
				{
					if (at >= text.Length)
						throw Error("Unterminated string starting at");
					var c = text[at++];
					if (c == '"')
						return value.ToString();
					if (c < ' ')
						throw Error("Invalid control character at");
					if (c != '\\')
					{
						value.Append(c);
						continue;
					}
					if (at >= text.Length)
						throw Error("Unterminated string starting at");
					var escape = text[at++];
					switch (escape)
					{
						case '"' or '\\' or '/':
							value.Append(escape);
							break;
						case 'b':
							value.Append('\b');
							break;
						case 'f':
							value.Append('\f');
							break;
						case 'n':
							value.Append('\n');
							break;
						case 'r':
							value.Append('\r');
							break;
						case 't':
							value.Append('\t');
							break;
						case 'u':
							value.Append(Hex());
							break;
						default:
							throw Error("Invalid \\escape");
					}
				}
			}

			// The four hex digits after \u, as the code unit they name.
			char Hex()
			{
				if (at + 4 > text.Length || !IsHex(text.AsSpan(at, 4)))
					throw Error("Invalid \\uXXXX escape");
				var unit = (char)ushort.Parse(text.AsSpan(at, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
				at += 4;
				return unit;
			}

			static bool IsHex(ReadOnlySpan<char> digits)
			{
				foreach (var c in digits)
				{
					if (!char.IsAsciiHexDigit(c))
						return false;
				}
				return true;
			}

			// -?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][-+]?[0-9]+)?, the digits ASCII.
			object Number()
			{
				var start = at;
				var end = at;
				if (end < text.Length && text[end] == '-')
					end++;
				if (end < text.Length && text[end] == '0')
					end++;
				else if (end < text.Length && text[end] is >= '1' and <= '9')
				{
					while (end < text.Length && char.IsAsciiDigit(text[end]))
						end++;
				}
				else
					throw Error("Expecting value");
				var integer = true;
				if (end + 1 < text.Length && text[end] == '.' && char.IsAsciiDigit(text[end + 1]))
				{
					integer = false;
					end += 2;
					while (end < text.Length && char.IsAsciiDigit(text[end]))
						end++;
				}
				if (end < text.Length && text[end] is 'e' or 'E')
				{
					var exponent = end + 1;
					if (exponent < text.Length && text[exponent] is '-' or '+')
						exponent++;
					if (exponent < text.Length && char.IsAsciiDigit(text[exponent]))
					{
						integer = false;
						end = exponent;
						while (end < text.Length && char.IsAsciiDigit(text[end]))
							end++;
					}
				}
				at = end;
				var raw = text[start..end];
				if (!integer)
					return double.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture);
				if (raw.TrimStart('-').Length > 4300)
					throw new PyError("ValueError", "Exceeds the limit (4300 digits) for integer string conversion");
				return BigInteger.Parse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
			}
		}

		// json.dumps(value): ASCII only (every other character, and each control character, as an escape), ", " and ": " between items.
		// The answer check gives it only None, bools, ints, strs, lists and dicts.
		public static string Dumps(object? value)
		{
			var json = new StringBuilder();
			Dump(value, json);
			return json.ToString();
		}

		static void Dump(object? value, StringBuilder json)
		{
			switch (value)
			{
				case null:
					json.Append("null");
					break;
				case bool flag:
					json.Append(flag ? "true" : "false");
					break;
				case BigInteger number:
					json.Append(number.ToString(CultureInfo.InvariantCulture));
					break;
				case string text:
					Quote(text, json);
					break;
				case List<object?> list:
					json.Append('[');
					for (var i = 0; i < list.Count; i++)
					{
						if (i > 0)
							json.Append(", ");
						Dump(list[i], json);
					}
					json.Append(']');
					break;
				case Dict dict:
					json.Append('{');
					var first = true;
					foreach (var (key, item) in dict)
					{
						if (!first)
							json.Append(", ");
						first = false;
						Quote(key, json);
						json.Append(": ");
						Dump(item, json);
					}
					json.Append('}');
					break;
				default:
					throw new PyError("TypeError", $"Object of type {TypeName(value)} isn't dumped here");
			}
		}

		static void Quote(string text, StringBuilder json)
		{
			json.Append('"');
			foreach (var c in text)
			{
				json.Append(c switch
				{
					'"' => "\\\"",
					'\\' => "\\\\",
					'\b' => "\\b",
					'\f' => "\\f",
					'\n' => "\\n",
					'\r' => "\\r",
					'\t' => "\\t",
					>= ' ' and <= '~' => c.ToString(),
					_ => $"\\u{((int)c).ToString("x4", CultureInfo.InvariantCulture)}",
				});
			}
			json.Append('"');
		}
	}

	// Gh.cs's copies start here: Arguments, CalledProcessError, TimeoutExpired, Ran, Script, SurrogateEscape and Py, kept equal to Gh.cs's line for line
	// (indented one tab more).
	// argparse's part the scripts use: options with one value (--name value or --name=value), required ones among them, flags, a long option
	// given by any unique prefix of its name (--help's too), -h and --help, and -- ending the options. An argument that matches no option is a
	// value when it looks like a negative number (argparse's -\.?\d) or holds a space. A script with no positional arguments refuses one as
	// argparse does. OneOf is a required mutually exclusive group, and IntOption argparse's type=int. A usage error exits 2 with the usage and the error on stderr, as argparse does.
	sealed class Arguments(string prog, string usage, string description, bool positionals = false)
	{
		const string HelpName = "--help";
		readonly List<(string Name, bool TakesValue, string Help)> options = [];
		readonly List<string> required = [];
		readonly List<string[]> groups = [];
		readonly HashSet<string> ints = [];
		public readonly Dictionary<string, string?> Values = [];
		public readonly List<string> Positional = [];

		public Arguments Flag(string name, string help)
		{
			options.Add((name, false, help));
			return this;
		}

		public Arguments Option(string name, string help)
		{
			options.Add((name, true, help));
			return this;
		}

		// An option the arguments must give, as argparse's required=True: one left out is a usage error naming every one left out.
		public Arguments Required(string name, string help)
		{
			required.Add(name);
			return Option(name, help);
		}

		// An option whose value must be one Python's int() reads, as argparse's type=int: one that isn't is a usage error as soon as it is
		// read, before an unknown or missing option is reported. Required, as Required is, when required is set.
		public Arguments IntOption(string name, string help, bool required = false)
		{
			ints.Add(name);
			return required ? Required(name, help) : Option(name, help);
		}

		// Options already added of which exactly one must be given, as argparse's add_mutually_exclusive_group(required=True): giving a second
		// is a usage error naming it and the first, and giving none is one naming them all.
		public Arguments OneOf(params string[] names)
		{
			groups.Add(names);
			return this;
		}

		public string Usage => $"usage: {prog} {usage}\n";

		// The exit code a usage error or --help ends with, after writing what it says; null when the arguments parsed.
		public int? Parse(IEnumerable<string> args, TextWriter output, TextWriter err)
		{
			var rest = args.ToList();
			List<string> unknown = [];
			// positional: past a --, where nothing is an option; taken: the positional arguments were read in one run, and an option followed
			// them, so any later one is refused, as argparse refuses a second run of a nargs="*" positional.
			bool positional = false, taken = false;
			for (var i = 0; i < rest.Count; i++)
			{
				var arg = rest[i];
				if (positional || !LooksLikeOption(arg))
				{
					(taken || !positionals ? unknown : Positional).Add(arg);
					continue;
				}
				if (arg == "--")
				{
					positional = true;
					// A parser with no positional arguments has nothing to give the -- to, so argparse reports it with what follows it.
					if (taken || !positionals)
						unknown.Add(arg);
					continue;
				}
				taken |= Positional.Count > 0;
				var (name, value) = arg.IndexOf('=') is var eq and > 0 ? (arg[..eq], arg[(eq + 1)..]) : (arg, null);
				// -h with more after it, as argparse reads it in 3.11 to 3.14: -h=x is -h given x, -h-x is -h given -x, and anything else
				// (-hx, -hx=1) is -h and further short flags, -h first, so it is help.
				if (!arg.StartsWith("--", StringComparison.Ordinal) && arg.StartsWith("-h", StringComparison.Ordinal))
					(name, value) = ("-h", arg.Length > 2 && arg[2] is '=' or '-' ? arg[2] == '=' ? arg[3..] : arg[2..] : null);
				var matches = Matches(name);
				if (matches.Count > 1)
					return Error($"ambiguous option: {name} could match {string.Join(", ", matches.Select(o => o.Name))}", err);
				// LooksLikeOption read an argument with a space or a negative number that matches nothing as a value, so this is an unknown option.
				if (matches.Count == 0)
				{
					unknown.Add(arg);
					continue;
				}
				var option = matches[0];
				if (option.Name == HelpName)
				{
					if (value is not null)
						return Error($"argument -h/--help: ignored explicit argument '{value}'", err);
					output.Write(Help());
					return 0;
				}
				if (!option.TakesValue)
				{
					if (value is not null)
						return Error($"argument {option.Name}: ignored explicit argument '{value}'", err);
					if (Conflict(option.Name) is { } flagConflict)
						return Error($"argument {option.Name}: not allowed with argument {flagConflict}", err);
					Values[option.Name] = null;
					continue;
				}
				if (value is null)
				{
					if (i + 1 >= rest.Count || LooksLikeOption(rest[i + 1]))
						return Error($"argument {option.Name}: expected one argument", err);
					value = rest[++i];
				}
				if (ints.Contains(option.Name) && Py.Int(value) is null)
					return Error($"argument {option.Name}: invalid int value: {Py.Repr(value)}", err);
				if (Conflict(option.Name) is { } conflict)
					return Error($"argument {option.Name}: not allowed with argument {conflict}", err);
				Values[option.Name] = value;
			}
			// argparse names the required options left out before the arguments it didn't recognize.
			if (required.Where(name => !Values.ContainsKey(name)).ToList() is { Count: > 0 } missing)
				return Error($"the following arguments are required: {string.Join(", ", missing)}", err);
			if (groups.Find(group => !group.Any(Values.ContainsKey)) is { } none)
				return Error($"one of the arguments {string.Join(" ", none)} is required", err);
			if (unknown.Count > 0)
				return Error($"unrecognized arguments: {string.Join(" ", unknown)}", err);
			return null;
		}

		public bool Has(string name) => Values.ContainsKey(name);

		// The option given before this one that shares a OneOf group with it, or null.
		string? Conflict(string name) =>
				groups.Where(group => group.Contains(name)).SelectMany(group => group).FirstOrDefault(other => other != name && Values.ContainsKey(other));

		// An option's value, else its default.
		public string Value(string name, string fallback) => Values.TryGetValue(name, out var value) && value is not null ? value : fallback;

		// An IntOption's value as int() reads it, else its default.
		public BigInteger IntValue(string name, BigInteger fallback) => Values.TryGetValue(name, out var value) && value is not null ? Py.Int(value)!.Value : fallback;

		// A usage error: the usage and the error on stderr, exit 2.
		public int Error(string message, TextWriter err)
		{
			err.Write($"{Usage}{prog}: error: {message}\n");
			return 2;
		}

		string Help()
		{
			var text = new StringBuilder($"{Usage}\n{description}\n\noptions:\n  -h, --help            show this help message and exit\n");
			foreach (var (name, takesValue, help) in options)
			{
				var metavar = name.TrimStart('-').ToUpperInvariant().Replace('-', '_');
				text.Append($"  {(takesValue ? $"{name} {metavar}" : name),-22}{help}\n");
			}
			return text.ToString();
		}

		// The options a name (before any =) names: itself, else every one it is a prefix of, --help among them; a name that doesn't start
		// with -- names only itself (-h is --help).
		List<(string Name, bool TakesValue, string Help)> Matches(string name)
		{
			List<(string Name, bool TakesValue, string Help)> all = [(HelpName, false, ""), .. options];
			if (name == "-h")
				return [all[0]];
			if (all.Find(o => o.Name == name) is { Name: not null } exact)
				return [exact];
			return name.StartsWith("--", StringComparison.Ordinal) && name.Length > 2 ? all.Where(o => o.Name.StartsWith(name, StringComparison.Ordinal)).ToList() : [];
		}

		// Whether argparse reads arg as an option (O) rather than a value (A): a - and more, unless it names no option and looks like a
		// negative number or holds a space.
		bool LooksLikeOption(string arg)
		{
			if (arg.Length < 2 || arg[0] != '-')
				return false;
			if (arg == "--")
				return true;
			var name = arg.IndexOf('=') is var eq and > 0 ? arg[..eq] : arg;
			if (!arg.StartsWith("--", StringComparison.Ordinal) && arg.StartsWith("-h", StringComparison.Ordinal))
				return true;
			if (Matches(name).Count > 0)
				return true;
			return !(NegativeNumber.IsMatch(AsciiDigits(arg)) || arg.Contains(' '));
		}

		// text with every Unicode decimal digit made its ASCII one, astral ones too, as Python's \d reads them (-٥ is -5).
		static string AsciiDigits(string text)
		{
			var ascii = new StringBuilder(text.Length);
			foreach (var rune in text.EnumerateRunes())
				ascii.Append(Rune.GetUnicodeCategory(rune) == UnicodeCategory.DecimalDigitNumber ? (char)('0' + (int)Rune.GetNumericValue(rune)) : rune.ToString());
			return ascii.ToString();
		}

		// argparse's _negative_number_matcher as Python 3.14 has it, on AsciiDigits' text: a - then a digit, or a . and a digit, with anything
		// after (-5x and -1e3 are values).
		static readonly Regex NegativeNumber = new(@"\A-\.?\d", RegexOptions.CultureInvariant);
	}

	// A program the script ran that failed, as Python's CalledProcessError: its argv and exit status, and what it wrote to stderr.
	sealed class CalledProcessError(IReadOnlyList<string> argv, int code, string stderr)
			: Exception($"Command '{string.Join(" ", argv)}' returned non-zero exit status {code}.{(stderr.Trim() is { Length: > 0 } said ? $" It said: {said}" : "")}")
	{
		public int Code { get; } = code;
	}

	// A program the script ran that was still running at its deadline, as Python's TimeoutExpired: its argv and the deadline in seconds.
	sealed class TimeoutExpired(IReadOnlyList<string> argv, TimeSpan deadline)
			: Exception($"Command '{string.Join(" ", argv)}' timed out after {deadline.TotalSeconds.ToString(CultureInfo.InvariantCulture)} seconds");

	// One finished program: its exit code, and its stdout and stderr as bytes.
	readonly record struct Ran(int Code, byte[] Stdout, byte[] Stderr);

	static class Script
	{
		// The script's exit code; an uncaught exception is a message on stderr and exit 1, as a Python traceback was.
		public static int Run(Func<TextWriter, TextWriter, int> main) =>
				Run(main, new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true },
						new StreamWriter(Console.OpenStandardError(), new UTF8Encoding(false)) { AutoFlush = true });

		// The same, on the writers given (UTF-8 stdout and stderr above).
		public static int Run(Func<TextWriter, TextWriter, int> main, TextWriter stdout, TextWriter stderr)
		{
			try
			{
				return main(stdout, stderr);
			}
			catch (Exception error)
			{
				stderr.Write($"{error.GetType().Name}: {error.Message}\n{error.StackTrace}\n");
				return 1;
			}
			finally
			{
				stdout.Flush();
			}
		}

		// Writes text as Python's print() writes it under surrogateescape: a byte SurrogateEscape.Decode kept as a lone surrogate goes out as
		// that byte. A StreamWriter (the script's stdout) gets the bytes on its stream, after what it holds; any other writer (a test's) gets
		// the text, as SurrogateEscape.Decode reads those bytes back.
		public static void Write(TextWriter writer, string text)
		{
			if (writer is StreamWriter stream)
			{
				stream.Flush();
				stream.BaseStream.Write(SurrogateEscape.Encode(text));
				stream.BaseStream.Flush();
			}
			else
				writer.Write(SurrogateEscape.Decode(SurrogateEscape.Encode(text)));
		}

		// The first executable file called name in a folder of path (PATH's form), as execvp finds it but for the folders that aren't
		// absolute, which are skipped: .NET's own lookup tries the program's folder and the current one before PATH, and a script runs from
		// the pull request's checkout, where a file of that name is the PR's. None found throws FileNotFoundException, as starting a missing
		// program did.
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

		// How long Capture lets a program run when its caller names no deadline. A git or gh call, or one of the bash checks the scripts run,
		// that stalls then fails within minutes with its command named, not at its job's timeout (up to 6 hours where the job sets none).
		public static readonly TimeSpan Deadline = TimeSpan.FromMinutes(2);

		// Deadline's stand-in for the code that sets it and the tasks it starts, unset by default. A test sets it so that a call naming no deadline
		// times out in seconds, not minutes, without changing Deadline for the tests running beside it.
		public static readonly AsyncLocal<TimeSpan?> DefaultDeadline = new();

		// The deadline Capture waits on: the caller's, or DefaultDeadline's, or Deadline when neither is set. One of zero or less (Task.Wait
		// would read -1 ms as no deadline at all), or past int.MaxValue milliseconds by even a tick (Task.Wait's limit is int.MaxValue whole
		// milliseconds, so this is a tick stricter), throws ArgumentOutOfRangeException, whichever of the three it came from.
		public static TimeSpan DeadlineOf(TimeSpan? deadline)
		{
			var limit = deadline ?? DefaultDeadline.Value ?? Deadline;
			if (limit <= TimeSpan.Zero || limit > TimeSpan.FromMilliseconds(int.MaxValue))
				throw new ArgumentOutOfRangeException(nameof(deadline), limit, "a deadline runs from one tick to int.MaxValue milliseconds");
			return limit;
		}

		// Runs argv (the program first, found by Which) in cwd, or the current folder, with an empty stdin and both outputs read whole,
		// as subprocess.run(capture_output=True, timeout=) does. One deadline, DeadlineOf's (checked before the program starts), covers the
		// program's exit and both its outputs closing (its stdin is closed before anything waits). Past it, the program and every process still
		// under it are killed, and it throws TimeoutExpired, naming the command. That holds when the program has exited but a process it left
		// behind holds its output open; that process is no longer under it, so it is left to its own end, with nothing waiting on it.
		public static Ran Capture(IReadOnlyList<string> argv, string? cwd = null, TimeSpan? deadline = null)
		{
			var limit = DeadlineOf(deadline);
			var start = new ProcessStartInfo(Which(argv[0], Environment.GetEnvironmentVariable("PATH")))
			{
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
				WorkingDirectory = cwd ?? "",
			};
			foreach (var arg in argv.Skip(1))
				start.ArgumentList.Add(arg);
			using var run = Process.Start(start)!;
			run.StandardInput.Close();
			// Not disposed: past the deadline the reads may still be writing to them.
			MemoryStream output = new(), err = new();
			var done = Task.WhenAll(run.WaitForExitAsync(), run.StandardOutput.BaseStream.CopyToAsync(output), run.StandardError.BaseStream.CopyToAsync(err));
			if (!done.Wait(limit))
			{
				if (!run.HasExited)
				{
					run.Kill(entireProcessTree: true);
					run.WaitForExit(TimeSpan.FromSeconds(5));
				}
				throw new TimeoutExpired(argv, limit);
			}
			return new Ran(run.ExitCode, output.ToArray(), err.ToArray());
		}

		// Capture, at DeadlineOf's deadline (it names none), and a CalledProcessError when the program fails, as subprocess.run(check=True)
		// raises. A program still running at the deadline is Capture's TimeoutExpired.
		public static byte[] CheckOutput(IReadOnlyList<string> argv, string? cwd = null)
		{
			var ran = Capture(argv, cwd);
			if (ran.Code != 0)
				throw new CalledProcessError(argv, ran.Code, SurrogateEscape.Decode(ran.Stderr));
			return ran.Stdout;
		}
	}

	// Python's "surrogateescape" error handler for UTF-8: a byte that isn't part of a valid UTF-8 sequence reads as the lone surrogate
	// U+DC80 to U+DCFF, and is written back as that byte, so a name that isn't UTF-8 goes out as it came in. A valid sequence is one
	// Python's strict decoder takes: no overlong form, no encoded surrogate, nothing past U+10FFFF (Rune's rules are the same).
	static class SurrogateEscape
	{
		public static string Decode(ReadOnlySpan<byte> bytes)
		{
			var text = new StringBuilder(bytes.Length);
			while (!bytes.IsEmpty)
			{
				if (Rune.DecodeFromUtf8(bytes, out var rune, out var used) == System.Buffers.OperationStatus.Done)
				{
					text.Append(rune.ToString());
					bytes = bytes[used..];
					continue;
				}
				// Each byte of an invalid sequence is escaped on its own, as Python escapes each byte of the range it can't decode: none of the
				// bytes after the first can start a valid sequence.
				text.Append((char)(0xDC00 + bytes[0]));
				bytes = bytes[1..];
			}
			return text.ToString();
		}

		public static byte[] Encode(string text)
		{
			var bytes = new List<byte>(text.Length);
			Span<byte> buffer = stackalloc byte[4];
			for (var i = 0; i < text.Length; i++)
			{
				var c = text[i];
				if (c is >= '\uDC80' and <= '\uDCFF')
				{
					bytes.Add((byte)(c - 0xDC00));
					continue;
				}
				var rune = char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]) ? new Rune(c, text[++i])
						: Rune.IsValid(c) ? new Rune(c) : Rune.ReplacementChar;
				bytes.AddRange(buffer[..rune.EncodeToUtf8(buffer)]);
			}
			return [.. bytes];
		}
	}

	// Python's str methods the scripts read text with: str.strip(), str.splitlines() and str.lower(), and int() and repr() of a str.
	static class Py
	{
		// The characters str.isspace() counts, and Python's \s in a str pattern: char.IsWhiteSpace's, and the four separators \x1c to \x1f.
		public static bool IsSpace(char c) => char.IsWhiteSpace(c) || c is >= '\x1c' and <= '\x1f';

		// len(): the code points, a surrogate pair being one and a lone surrogate one too.
		public static int Len(string text)
		{
			var length = text.Length;
			for (var i = 0; i + 1 < text.Length; i++)
			{
				if (char.IsSurrogatePair(text[i], text[i + 1]))
				{
					length--;
					i++;
				}
			}
			return length;
		}

		// text[:count]: the first count code points.
		public static string Head(string text, int count)
		{
			var end = 0;
			for (var taken = 0; taken < count && end < text.Length; taken++)
				end += end + 1 < text.Length && char.IsSurrogatePair(text[end], text[end + 1]) ? 2 : 1;
			return text[..end];
		}

		// Two strings in Python's order: by code point, so an astral character sorts after U+FFFF (an ordinal sort compares UTF-16 units).
		public static int CompareCodePoints(string a, string b)
		{
			var (x, y) = (a.EnumerateRunes().GetEnumerator(), b.EnumerateRunes().GetEnumerator());
			while (true)
			{
				bool more = x.MoveNext(), other = y.MoveNext();
				if (!more || !other)
					return more == other ? 0 : more ? 1 : -1;
				if (x.Current != y.Current)
					return x.Current.Value.CompareTo(y.Current.Value);
			}
		}

		// sorted() of strings: Python's order above.
		public static readonly Comparer<string> Order = Comparer<string>.Create((a, b) => CompareCodePoints(a!, b!));

		public static string Strip(string text)
		{
			int start = 0, end = text.Length;
			while (end > 0 && IsSpace(text[end - 1]))
				end--;
			while (start < end && IsSpace(text[start]))
				start++;
			return text[start..end];
		}

		// The line breaks str.splitlines() splits on, "\r\n" being one.
		public static List<string> SplitLines(string text)
		{
			List<string> lines = [];
			var start = 0;
			for (var i = 0; i < text.Length; i++)
			{
				if (text[i] is not ('\n' or '\r' or '\v' or '\f' or '\x1c' or '\x1d' or '\x1e' or '\x85' or '\u2028' or '\u2029'))
					continue;
				lines.Add(text[start..i]);
				if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
					i++;
				start = i + 1;
			}
			if (start < text.Length)
				lines.Add(text[start..]);
			return lines;
		}

		// str.lower(): .NET's invariant lowering, one code point at a time.
		public static string Lower(string text) => text.ToLowerInvariant();

		// int(text), or null where it raises ValueError: blanks around (str.isspace()'s, but only \t, \n, \v, \f, \r and the space below
		// U+0080, so not \x1c to \x1f), a sign, then decimal digits, any Unicode decimal
		// digit among them (an astral one too), with a single underscore only between two. A number of any size, as Python's, up to its
		// default limit of 4,300 digits (sys.get_int_max_str_digits()), past which int() refuses one.
		public static BigInteger? Int(string text)
		{
			const int MaxDigits = 4300;
			static bool Blank(char c) => c < '\x80' ? c is ' ' or (>= '\t' and <= '\r') : IsSpace(c);
			var start = 0;
			var end = text.Length;
			while (end > 0 && Blank(text[end - 1]))
				end--;
			while (start < end && Blank(text[start]))
				start++;
			var digits = text[start..end];
			var negative = digits.StartsWith('-');
			if (negative || digits.StartsWith('+'))
				digits = digits[1..];
			BigInteger value = 0;
			bool any = false, underscore = false;
			var count = 0;
			foreach (var rune in digits.EnumerateRunes())
			{
				if (rune.Value == '_' && any && !underscore)
				{
					underscore = true;
					continue;
				}
				if (Rune.GetUnicodeCategory(rune) != UnicodeCategory.DecimalDigitNumber || ++count > MaxDigits)
					return null;
				value = value * 10 + (int)Rune.GetNumericValue(rune);
				(any, underscore) = (true, false);
			}
			return any && !underscore ? negative ? -value : value : null;
		}

		// repr() of a str: in single quotes, or double ones when it holds a ' and no ", with a backslash, that quote, \t, \n and \r escaped,
		// and each character str.isprintable() refuses (a control, format, private use, unassigned or surrogate code point, or a separator
		// but the space) written as \xhh, \uhhhh or \Uhhhhhhhh.
		public static string Repr(string text)
		{
			var quote = text.Contains('\'') && !text.Contains('"') ? '"' : '\'';
			var repr = new StringBuilder().Append(quote);
			for (var i = 0; i < text.Length; i++)
			{
				// A lone surrogate is a code point of its own, as Python reads it.
				var rune = char.IsSurrogatePair(text, i) ? new Rune(text[i], text[++i]) : (Rune?)null;
				int code = rune?.Value ?? text[i];
				var category = rune is { } pair ? Rune.GetUnicodeCategory(pair) : char.GetUnicodeCategory(text[i]);
				repr.Append(code switch
				{
					'\\' => @"\\",
					'\t' => @"\t",
					'\n' => @"\n",
					'\r' => @"\r",
					_ when code == quote => $"\\{quote}",
					_ when category is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned
							or UnicodeCategory.Surrogate or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator
							|| (category == UnicodeCategory.SpaceSeparator && code != ' ') =>
							code <= 0xff ? $"\\x{code:x2}" : code <= 0xffff ? $"\\u{code:x4}" : $"\\U{code:x8}",
					_ => rune?.ToString() ?? text[i].ToString(),
				});
			}
			return repr.Append(quote).ToString();
		}
	}
	// Gh.cs's copies end here.
}
