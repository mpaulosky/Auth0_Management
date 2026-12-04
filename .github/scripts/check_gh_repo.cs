#:property PublishAot=false
// Checks that every gh command in the repo's scripts and skills is told its repository.
//
// No #! line, like post_claude_review.cs: tests/Scripts.Tests.Unit compiles this file beside the other scripts, and dotnet format misreads a
// #! line there. Nothing runs it as an executable.
//
// ci.yml's gh-repo job judges a PR with the base branch's copy of this file, never the PR's: the file alone, taken from the base with git
// show into a mktemp -d folder with the base's global.json, built there with that folder as the cwd, so no SDK command reads the PR's tree,
// and run as a dll, which reads no global.json and runs no MSBuild:
//
//     ( cd "$tmp" && dotnet build check_gh_repo.cs -o "$tmp/out" )
//     dotnet "$tmp/out/check_gh_repo.dll" --repo "$GITHUB_WORKSPACE"
//
// So it is one file that includes nothing and uses the base class library only. A test project that defines BASELINE_TESTS leaves out the
// top-level statement below, as it has an entry point of its own.
//
// It scans scripts/, .github/ci/ and .claude/skills/ (Scope):
// - A script must export GH_REPO before its first gh call.
// - A skill needs a GH_REPO= prefix or --repo/-R on each gh call.
// It reads shell through shfmt's syntax tree, so it needs shfmt v3.14 or a later v3 release on PATH. It has two modes, --repo <root> or
// <dir>..., and exits 0 (pass), 1 (an untold gh command, printed) or 2 (a usage or tool error, or a file it can't read).
//
// It is a port of check_gh_repo.py (#5), and prints what the Python printed, byte for byte, with check_gh_repo.cs for check_gh_repo.py:
// .github/scripts/parity/check_gh_repo/ holds the cases recorded from the Python. Python's strings were code points; this file's are
// UTF-16, so the character caps (BeforeChars, AfterChars) count a character outside the BMP as two. A byte that isn't UTF-8 is read as
// Python's surrogateescape read it, U+DC80 + the byte, so offsets and the lines printed are the Python's.
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

#if !BASELINE_TESTS
var utf8 = new UTF8Encoding(false);
using var stdout = new StreamWriter(Console.OpenStandardOutput(), utf8) { NewLine = "\n" };
using var stderr = new StreamWriter(Console.OpenStandardError(), utf8) { NewLine = "\n", AutoFlush = true };
var code = new Baseline.GhRepo.GhRepoChecker().Main(args, stdout, stderr);
stdout.Flush();
return code;
#endif

namespace Baseline.GhRepo
{
	// shfmt is missing, isn't a release the checker reads, failed in a way that isn't a syntax error, or printed a tree of another shape.
	public sealed class ShfmtException : Exception
	{
		public ShfmtException() : this("shfmt failed") { }

		public ShfmtException(string message) : this(message, null) { }

		public ShfmtException(string message, Exception? innerException) : base(message, innerException) { }
	}

	// One process start (subprocess.run in the Python): the program, its arguments, the bytes for its stdin, its timeout, its cwd and its
	// whole environment (nothing else is inherited).
	public sealed record ShfmtCall(string Program, IReadOnlyList<string> Arguments, byte[] Input, TimeSpan Timeout, string WorkingDirectory,
		IReadOnlyDictionary<string, string> Environment);

	// What the process left: its exit code and both outputs, as bytes.
	public sealed record ShfmtOutput(int ExitCode, byte[] Stdout, byte[] Stderr);

	// shfmt's syntax tree (null when the text isn't valid bash) and the 1-based line of the syntax error (null when it parsed).
	public sealed record Parsed(JsonObject? Tree, int? ErrorLine);

	public sealed class GhRepoChecker
	{
		public const int DefaultCommentPasses = 10;

		// How many times a script that isn't valid bash is parsed, the whole script first, looking for the statements before its syntax error.
		public const int PrefixTries = 5;

		// How many characters of a gh's own command before it are read (joined lines included, without the backslash and newline that join
		// them), and how many continued lines before it after a syntax error, and, in a command the tree reads, twice BeforeChars of its command
		// before it with the continuations: past any of them, the gh is refused. After the gh, at most AfterChars of the rest of its line are
		// read (see AfterOf), so the text read for one gh stays bounded however long the line or the command is.
		public const int JoinedLines = 100;
		public const int BeforeChars = 4096;
		public const int AfterChars = 4096;

		// How long shfmt has, for --version and for each parse.
		public static readonly TimeSpan ShfmtTimeout = TimeSpan.FromSeconds(60);

		// The folders --repo walks.
		public static IReadOnlyList<string> Scope { get; } = ["scripts", ".github/ci", ".claude/skills"];

		public static string Hint { get; } = "check_gh_repo.cs: export GH_REPO before the first gh command in a script; in a skill write "
			+ "GH_REPO=owner/repo (or \"${repo:?}\") before each gh command, or give --repo; gh repo's subcommands take the repository first.";

		public static string Usage { get; } = "usage: check_gh_repo.cs --repo <root> | <dir>...";

		// The shfmt that parses a script: a v3 release from v3.14 on, since this checker reads shfmt's syntax tree, not the script's text.
		const string ShfmtWanted = "shfmt v3.14 or a later v3 release";
		const int ShfmtOldestMinor = 14;
		// Where shfmt comes from, for the message when it's missing: the release binaries, or the developer's package manager.
		const string ShfmtInstall = "https://github.com/mvdan/sh/releases, or your package manager";
		static readonly string[] SkippedParts = ["node_modules", ".git"];

		// The seams: each defaults to the real thing. Each instance is one run, with its own shfmt --version answer and its own empty folder
		// for shfmt.
		public string Shfmt { get; init; } = "shfmt";
		public int CommentPasses { get; init; } = DefaultCommentPasses;
		public Func<string, byte[]> ReadBytes { get; init; } = File.ReadAllBytes;
		public Func<string, string> Resolve { get; init; } = ResolvePath;
		public Func<ShfmtCall, ShfmtOutput> RunProcess { get; init; } = RunProcessDefault;
		public Func<byte[], Parsed>? ShfmtParser { get; init; }
		public Func<string, string, bool, bool>? TellsRepo { get; init; }
		public Func<string, IReadOnlyList<string>>? UntoldFile { get; init; }

		// Whether ShfmtVersion passed in this instance.
		public bool ShfmtChecked { get; private set; }

		// The empty folder shfmt runs in, made once per instance: shfmt starts in no folder of the PR's, so no file the PR holds (an
		// .editorconfig) reaches it. Each one is removed when Main ends, or else when the process exits.
		string? shfmtFolder;
		static readonly ConcurrentDictionary<string, bool> ShfmtFolders = new(StringComparer.Ordinal);
		static int cleanupRegistered;

		Func<byte[], Parsed> Parser => ShfmtParser ?? RunShfmt;

		bool CallTold(string before, string after, bool exported) => (TellsRepo ?? Told)(before, after, exported);

		IReadOnlyList<string> CallUntold(string path) => (UntoldFile ?? Untold)(path);

		// ---- Main ----------------------------------------------------------------------------------------------------------------------

		// 0 when every gh command is told its repository, 1 when one isn't (and prints it), 2 when the check can't run: a bad usage, no usable
		// shfmt, or a file or folder it can't read or decode, which must never read as 1.
		public int Main(IReadOnlyList<string> args, TextWriter stdout, TextWriter stderr)
		{
			ArgumentNullException.ThrowIfNull(args);
			ArgumentNullException.ThrowIfNull(stdout);
			ArgumentNullException.ThrowIfNull(stderr);
			try
			{
				return Run(args, stdout, stderr);
			}
			catch (ShfmtException error)
			{
				stderr.Write($"check_gh_repo.cs: {error.Message}\n");
				return 2;
			}
			catch (UnreadableFileException error)
			{
				// Only an error that names its file says which one it couldn't read; any other says what failed.
				stderr.Write($"check_gh_repo.cs: can't read {Text.ForLog(error.FilePath)}: {Text.ForLog(error.InnerException?.Message ?? "")}\n");
				return 2;
			}
			catch (Exception error) when (error is IOException or UnauthorizedAccessException or DecoderFallbackException
				or EncoderFallbackException or PathOutsideRootException)
			{
				stderr.Write($"check_gh_repo.cs: failed: {Text.ForLog(error.Message)}\n");
				return 2;
			}
			finally
			{
				RemoveShfmtFolder();
			}
		}

		int Run(IReadOnlyList<string> args, TextWriter stdout, TextWriter stderr)
		{
			if (args.Count > 0 && args[0] == "--repo")
			{
				if (args.Count != 2 || args[1] == "--repo")
				{
					stderr.Write(Usage + "\n");
					return 2;
				}
				if (!Files.IsDir(Files.Normalize(args[1])))
				{
					stderr.Write($"check_gh_repo.cs: {args[1]} isn't a directory\n");
					return 2;
				}
				var inRepo = CheckRepo(args[1]);
				if (inRepo.Count > 0)
				{
					stdout.Write(string.Join("\n", inRepo.Select(Text.NotALogCommand)) + "\n");
					stderr.Write(Hint + "\n");
				}
				return inRepo.Count > 0 ? 1 : 0;
			}
			var found = new List<string>();
			foreach (var root in args)
			{
				var top = Files.Normalize(root);
				if (!Files.IsDir(top))
				{
					stderr.Write($"check_gh_repo.cs: {root} isn't a directory\n");
					return 2;
				}
				foreach (var path in Files.Descendants(top).Where(Files.IsFile).Order(Files.PathOrder))
					found.AddRange(CallUntold(path));
			}
			if (found.Count > 0)
				stdout.Write(string.Join("\n", found.Select(Text.NotALogCommand)) + "\n");
			return found.Count > 0 ? 1 : 0;
		}

		// ---- The repo walk -------------------------------------------------------------------------------------------------------------

		// Each untold gh command in the repo at root, as relative-path:line: text, and each symlink it can't read.
		public IReadOnlyList<string> CheckRepo(string root)
		{
			root = Files.Normalize(root);
			var baseFolder = Resolve(root);
			var found = new List<string>();
			var done = new HashSet<(string, string)>();
			foreach (var folder in Scope)
			{
				var top = Files.Join(root, folder);
				if (Files.IsSymlink(top) && !Files.Exists(top))
				{
					found.Add($"{folder}: a symlink to nothing");
					continue;
				}
				if (Files.IsSymlink(top) && !Files.IsRelativeTo(Resolve(top), baseFolder))
				{
					found.Add($"{folder}: a symlink to a target outside the repo");
					continue;
				}
				if (!Files.IsDir(top))
					continue;
				foreach (var (path, relative, refusal) in Walk(top, folder, baseFolder, new HashSet<string>(StringComparer.Ordinal)))
				{
					if (refusal is not null)
					{
						found.Add($"{Text.ForLog(relative)}: {refusal}");
						continue;
					}
					// A file is judged by where it really is: a symlink reaching it first (or a folder walked once, through a link) doesn't
					// hide it.
					var real = Files.RelativeTo(Resolve(path), baseFolder);
					var checkedKind = Kind(path, folder != ".claude/skills");
					if (checkedKind is null || !done.Add((real, checkedKind)))
						continue;
					var lines = checkedKind == "markdown" ? UntoldMarkdown(path) : CallUntold(path);
					var shownPath = Text.ForLog(path);
					found.AddRange(lines.Select(line => Text.NotALogCommand(Text.ForLog(real) + (line.Length > shownPath.Length ? line[shownPath.Length..] : ""))));
				}
			}
			return found;
		}

		// The files under directory as (path, its path from the root, refusal): a symlink out of root or dangling is refused, not read. A
		// symlink whose target is inside root is walked as what it points at. seen holds the folders already walked.
		IEnumerable<(string Path, string Relative, string? Refusal)> Walk(string directory, string relative, string root, HashSet<string> seen)
		{
			if (!seen.Add(Resolve(directory)))
				yield break;
			foreach (var name in Files.Names(directory).Order(Files.NameOrder))
			{
				if (SkippedParts.Contains(name, StringComparer.Ordinal))
					continue;
				var entry = Files.Join(directory, name);
				var entryRelative = relative + "/" + name;
				if (Files.IsSymlink(entry))
				{
					string? target;
					try
					{
						target = Resolve(entry);
					}
					catch (IOException)
					{
						target = null;
					}
					if (target is null || !Files.Exists(target))
					{
						yield return (entry, entryRelative, "a symlink to nothing");
						continue;
					}
					if (!Files.IsRelativeTo(target, root))
					{
						yield return (entry, entryRelative, "a symlink to a target outside the repo");
						continue;
					}
				}
				if (Files.IsDir(entry))
				{
					foreach (var item in Walk(entry, entryRelative, root, seen))
						yield return item;
				}
				else if (Files.IsFile(entry))
				{
					yield return (entry, entryRelative, null);
				}
			}
		}

		// "markdown", "shell" or null for a file --repo doesn't check. An extensionless file is shell when it has a shell shebang, or always
		// when extensionlessIsShell (under scripts/ and .github/ci/, where `bash name` runs it whatever its first line says).
		public static string? Kind(string path, bool extensionlessIsShell = false)
		{
			ArgumentNullException.ThrowIfNull(path);
			var suffix = Files.Suffix(path).ToLowerInvariant();
			if (suffix == ".md")
				return "markdown";
			if (suffix is ".sh" or ".bash" or ".zsh")
				return "shell";
			if (suffix.Length > 0)
				return null;
			if (extensionlessIsShell)
				return "shell";
			byte[] first;
			try
			{
				first = Files.FirstLine(path, 256);
			}
			catch (Exception error) when (error is IOException or UnauthorizedAccessException)
			{
				throw new UnreadableFileException(path, error);
			}
			return Patterns.Shebang.IsMatch(Encoding.Latin1.GetString(first)) ? "shell" : null;
		}

		// ---- Scripts -------------------------------------------------------------------------------------------------------------------

		// Each line of path with a gh command not told its repository, as file:line: text.
		//
		// The lines shfmt parses (all of them, for a script that is valid bash) are judged on the syntax tree. The lines from a syntax error
		// on are judged as text, each one as code: bash stops at the error, but which lines would run is unknown, so a gh there is still
		// judged, with the export the parsed lines left and no export of their own.
		public IReadOnlyList<string> Untold(string path)
		{
			ArgumentNullException.ThrowIfNull(path);
			var lines = ReadLines(path);
			var (shape, count) = ReadShape(lines);
			var text = shape.Text;
			var starts = new int[lines.Count];
			for (var number = 1; number < lines.Count; number++)
				starts[number] = starts[number - 1] + lines[number - 1].Text.Length + 1;
			// The positions asked about: the first character of each line, each gh, and each gh-repo: ok marker.
			var firsts = new int[lines.Count];
			var markers = new List<int>[lines.Count];
			var positions = new List<int>();
			for (var number = 0; number < lines.Count; number++)
			{
				var line = lines[number].Text;
				firsts[number] = starts[number] + line.Length - line.TrimStart(' ', '\t').Length;
				markers[number] = [.. Patterns.OptOut.Matches(line).Select(match => match.Index)];
				positions.Add(firsts[number]);
			}
			for (var number = 0; number < lines.Count; number++)
			{
				foreach (Match match in Patterns.Gh.Matches(lines[number].Text))
					positions.Add(starts[number] + match.Index);
			}
			var numberOf = new Dictionary<int, int>();
			for (var number = 0; number < lines.Count; number++)
			{
				foreach (var column in markers[number])
					numberOf[starts[number] + column] = number;
			}
			positions.AddRange(numberOf.Keys);
			var comments = new SpanIndex(shape.Comments, positions);
			var commands = new SpanIndex(shape.Commands, positions);
			var statements = new SpanIndex(shape.Statements, positions);
			var heredocIndex = new SpanIndex([.. shape.Heredocs.Select(heredoc => (heredoc.Start, heredoc.End))], positions);
			var bySpan = new Dictionary<(int, int), Heredoc>();
			foreach (var heredoc in shape.Heredocs)
				bySpan[(heredoc.Start, heredoc.End)] = heredoc;

			// "comment", "data" (never runs), "text" (a heredoc body some program reads, or a line after a syntax error), or "code".
			string Where(int number, int position)
			{
				if (number >= count)
					return Patterns.CommentLine.IsMatch(lines[number].Text) ? "comment" : "text";
				if (comments.Around(position) is not null)
					return "comment";
				var body = heredocIndex.Around(position);
				if (body is null)
					// Outside every statement and every comment is only the line that closes a heredoc whose body is empty.
					return statements.Around(position) is not null ? "code" : "data";
				var heredoc = bySpan[body.Value];
				if (heredoc.Data)
					return heredoc.Quoted || Innermost(heredoc.Substitutions, position) is null ? "data" : "code";
				return "text";
			}

			// The export state each line is judged with: an export alone on its line that runs in the script's own shell, in a branch that
			// can run, tells the lines after it; an unset or another GH_REPO= in code ends it.
			var exportedLines = new bool[lines.Count];
			var exported = false;
			for (var number = 0; number < lines.Count; number++)
			{
				var line = lines[number].Text;
				var place = line.Trim(' ', '\t').Length > 0 ? Where(number, firsts[number]) : "comment";
				if (place is "comment" or "data")
				{
					exportedLines[number] = exported;
					continue;
				}
				if (number < count && shape.ExportStatements.Contains(number) && Patterns.Exports.IsMatch(line))
					// An export in a branch that never runs, or in a subshell, leaves GH_REPO as it was.
					exported = exported || shape.ExportLines.Contains(number);
				else if (Clears(line))
					exported = false;
				exportedLines[number] = exported;
			}

			// The lines a backslash joins to each line after the syntax error, which bash reads as one: a wrapper there drops the export.
			var joinedFrom = Enumerable.Range(0, lines.Count).ToArray();
			for (var number = Math.Max(count, 1); number < lines.Count; number++)
			{
				if (EndsInContinuation(lines[number - 1].Text) && number - 1 >= count)
					joinedFrom[number] = joinedFrom[number - 1];
			}
			// The joined text of the line being judged, made once for all its gh words.
			var joinedIndex = -1;
			string? joinedText = null;

			// The text of the lines a backslash joins to line index, or null when there are more than JoinedLines of them or it is longer
			// than BeforeChars (each joined line without the backslash that joins it). Judge checks BeforeChars again with the gh's own line;
			// this check only keeps the joined text it builds small.
			string? EarlierOf(int index)
			{
				if (joinedIndex != index)
				{
					var first = joinedFrom[index];
					string? textOf = null;
					if (index - first <= JoinedLines)
					{
						long length = 0;
						for (var other = first; other < index; other++)
							length += lines[other].Text.Length - 1;
						if (length <= BeforeChars)
						{
							var joined = new StringBuilder();
							for (var other = first; other < index; other++)
								joined.Append(Text.Slice(lines[other].Text, 0, -1));
							textOf = joined.ToString();
						}
					}
					joinedIndex = index;
					joinedText = textOf;
				}
				return joinedText;
			}

			bool? Judge(int number, Match match, bool exportedHere)
			{
				var position = starts[number - 1] + match.Index;
				var line = lines[number - 1].Text;
				var place = Where(number - 1, position);
				if (place is "comment" or "data")
					return null;
				var after = AfterOf(line, match.Index + match.Length);
				if (place == "text")
				{
					var earlier = EarlierOf(number - 1);
					if (earlier is null || earlier.Length + match.Index > BeforeChars)
						return false;
					return CallTold(line[..match.Index], after, exportedHere && !Wrapped(earlier + line[..match.Index]));
				}
				var around = commands.Around(position) ?? statements.Around(position);
				var start = around?.Start ?? starts[number - 1];
				// Counted, as on a line after a syntax error, without the backslash and newline of each continuation. A command more than
				// twice BeforeChars long before the gh, continuations included, is refused before it is joined, so the work stays bounded
				// (one that is mostly bare continuations too, which fails closed).
				if (position - start > 2 * BeforeChars)
					return false;
				var before = Text.Slice(text, start, position).Replace("\\\n", "", StringComparison.Ordinal);
				if (before.Length > BeforeChars)
					return false;
				// A gh in a double-quoted word that an expansion and then a literal follow ("gh${p}_"): the expansion can't split a quoted
				// word, so the word is never gh (#336). Not where a word before it can run a string as code (eval "gh${p}_", bash -c,
				// trap), since that string is parsed again.
				if (Patterns.GluedExpansion.Anchored.IsMatch(line, match.Index + match.Length) && InDoubleQuotes(before) &&
						!Patterns.RunsAString.IsMatch(before))
					return null;
				return CallTold(before, after, exportedHere);
			}

			// Whether a gh-repo: ok marker is no code: in code, one the syntax tree reads as a comment, and never a heredoc's delimiter.
			bool Marks(int position)
			{
				var body = heredocIndex.Around(position);
				return Where(numberOf[position], position) != "code" && !(body is not null && bySpan[body.Value].Delimiter);
			}

			var found = new List<string>();
			for (var number = 1; number <= lines.Count; number++)
			{
				var line = lines[number - 1];
				if (markers[number - 1].Any(column => Marks(starts[number - 1] + column)))
					continue;
				var exportedHere = exportedLines[number - 1];
				if (Patterns.Gh.Matches(line.Text).Any(match => Judge(number, match, exportedHere) == false))
					found.Add($"{Text.ForLog(path)}:{number}: {Shown(line)}");
			}
			return found;
		}

		// Whether the end of before, a command's text up to a gh, is inside a double-quoted string. It follows plain double and single
		// quotes and backslash escapes. What it can't follow (a backtick, $( or $(( , $'...', a ${...} that holds a quote, or an
		// unclosed single quote) gives false, so the gh stays a command to judge (#336).
		static bool InDoubleQuotes(string before)
		{
			var quoted = false;
			for (var index = 0; index < before.Length; index++)
			{
				var character = before[index];
				var next = index + 1 < before.Length ? before[index + 1] : '\0';
				if (character == '`')
					return false;
				if (character == '\\')
				{
					index++;
					continue;
				}
				if (character == '$' && (next == '(' || (next == '\'' && !quoted)))
					return false;
				if (character == '$' && next == '{')
				{
					var close = before.IndexOf('}', index + 2);
					if (close < 0 || before.AsSpan(index + 2, close - index - 2).IndexOfAny("\"'") >= 0)
						return false;
					index = close;
					continue;
				}
				if (character == '\'' && !quoted)
				{
					var close = before.IndexOf('\'', index + 1);
					if (close < 0)
						return false;
					index = close;
					continue;
				}
				if (character == '"')
					quoted = !quoted;
			}
			return quoted;
		}

		// Whether a line ends in an odd run of backslashes: a continuation, not an escaped backslash.
		static bool EndsInContinuation(string line)
		{
			var run = 0;
			while (run < line.Length && line[line.Length - 1 - run] == '\\')
				run++;
			return run % 2 == 1;
		}

		// The rest of line after a gh that ends at end, as Told reads it: whole when it is at most AfterChars long.
		//
		// Told decides from the first words of the gh's own command (a redirection, the subcommand, repo and its repository) and, for a bare
		// gh, the operator that ends it, so a longer rest (a long --jq filter) is cut back to the last blank in its first AfterChars
		// characters and ended with "(". Each word left is whole, and "(" is nothing Told reads as the end of the command, a redirection's
		// target, a subcommand or a repository: what Told needs past the cut makes it refuse the gh.
		static string AfterOf(string line, int end)
		{
			var after = Text.Slice(line, end, end + AfterChars + 1);
			if (after.Length <= AfterChars)
				return after;
			after = after[..AfterChars];
			return after[..(Math.Max(after.LastIndexOf(' '), after.LastIndexOf('\t')) + 1)] + "(";
		}

		// Whether a line ends an export: an unset of GH_REPO, or a GH_REPO= that is no told prefix of a gh command.
		static bool Clears(string line) =>
			Patterns.Unset.IsMatch(line) || Patterns.Assignment.Matches(line).Any(assignment => !Patterns.PrefixOfGh.Anchored.IsMatch(line, assignment.Index));

		// The Shape of the longest run of lines from the top that is valid bash, and how many lines it has (0 when none is).
		//
		// A script nested deeper than the Python's recursion limit let it walk (a chain of a few hundred && or | links) is read as one that
		// isn't valid bash from its first line: no export in it is trusted. A tree of a shape the checker doesn't read (a shfmt whose JSON
		// changed) is a ShfmtException.
		(Shape Shape, int Count) ReadShape(List<Line> lines)
		{
			try
			{
				var depth = new Frames(PythonFramesAtReadShape);
				var (tree, count) = ParsePrefix(lines, depth);
				var text = string.Join("\n", lines.Take(count).Select(line => line.Text));
				return (new Shape(text, tree ?? [], depth), count);
			}
			catch (RecursionLimitException)
			{
				return (new Shape("", [], new Frames(PythonFramesAtReadShape)), 0);
			}
			catch (Exception error) when (TreeError.NameOf(error) is { } name)
			{
				throw new ShfmtException($"shfmt's syntax tree isn't the shape check_gh_repo.cs reads ({name}: {Text.ForLog(TreeError.MessageOf(error))}); "
					+ $"it needs {ShfmtWanted}", error);
			}
		}

		// How deep the Python's stack was in read_shape (<module>, main, run, check_repo, untold, read_shape): its frames count against
		// Python's recursion limit of 1000, which this checker keeps.
		const int PythonFramesAtReadShape = 6;

		// The syntax tree of the longest run of lines from the top that is valid bash, and how many lines it has.
		//
		// bash runs a script one complete statement at a time and stops at a syntax error, so the statements before the error are what runs.
		// shfmt names the line of the error; the lines before it are parsed in turn (an if or a heredoc that the error is in starts earlier),
		// PrefixTries parses in all, and the run is empty when none parses.
		(JsonObject? Tree, int Count) ParsePrefix(List<Line> lines, Frames frames)
		{
			var count = lines.Count;
			for (var tries = 0; tries < PrefixTries; tries++)
			{
				var (tree, error) = Parse(string.Join("\n", lines.Take(count).Select(line => line.Text)), frames.Child(2));
				if (tree is not null)
					return (tree, count);
				count = Math.Min(count - 1, (error ?? 0) - 1);
				if (count <= 0)
					break;
			}
			return (null, 0);
		}

		// ---- Parsing -------------------------------------------------------------------------------------------------------------------

		// shfmt's syntax tree of text as bash, with every offset in it counted in characters of text; or the line of the syntax error when
		// text isn't valid bash.
		//
		// A byte that isn't UTF-8 (read as U+DC80 + the byte) is given to shfmt as a ?, one byte for one, so the offsets still line up.
		// shfmt v3.14 joins the line after a comment that ends in a backslash onto the comment's line, where bash ends the comment at the
		// newline and runs the next line, so a valid script can even fail to parse. When the tree holds such a comment, or the script doesn't
		// parse, the backslashes that end each line with a # on it are given to shfmt as blanks, which bash reads the same inside a comment,
		// and the script is parsed again. A blank that the new tree puts in no comment (a # in a string, then a real continuation) is put
		// back, and so is a blank on the line right before a syntax error the blanks brought (a real continuation, whose next line then
		// starts with | or &&); the script is parsed again each time, at most CommentPasses times in all.
		public Parsed Parse(string text)
		{
			ArgumentNullException.ThrowIfNull(text);
			return Parse(text, new Frames(0));
		}

		Parsed Parse(string text, Frames frames)
		{
			ShfmtVersion();
			var bytes = new List<byte>(text.Length);
			// The character (a UTF-16 index of text) each byte offset starts.
			var character = new Dictionary<int, int>();
			Span<byte> encoded = stackalloc byte[4];
			for (var index = 0; index < text.Length; index++)
			{
				character[bytes.Count] = index;
				var unit = text[index];
				if (char.IsHighSurrogate(unit) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]))
				{
					var length = new Rune(unit, text[index + 1]).EncodeToUtf8(encoded);
					for (var at = 0; at < length; at++)
						bytes.Add(encoded[at]);
					index++;
				}
				else if (unit is >= '\udc80' and <= '\udcff')
				{
					bytes.Add((byte)'?');
				}
				else if (char.IsSurrogate(unit))
				{
					throw new EncoderFallbackException($"'utf-8' codec can't encode character '\\u{(int)unit:x4}': surrogates not allowed");
				}
				else
				{
					var length = new Rune(unit).EncodeToUtf8(encoded);
					for (var at = 0; at < length; at++)
						bytes.Add(encoded[at]);
				}
			}
			character[bytes.Count] = text.Length;
			var original = bytes.ToArray();
			var data = bytes.ToArray();
			var runs = BackslashRunList(original);
			var lineOf = runs.ToDictionary(run => run.Span, run => run.Line);
			var blanked = new HashSet<(int Start, int End)>();
			var restored = new HashSet<(int Start, int End)>();
			// For each blank put back because it seemed to break the line after it, the syntax error it was blamed for. If a later tree puts
			// that blank in a comment again, the blame was wrong: the error is a real one, and the statements before it count.
			var broke = new Dictionary<(int Start, int End), int>();
			JsonObject? tree = null;
			var finished = false;
			for (var pass = 0; pass < CommentPasses; pass++)
			{
				int? error;
				(tree, error) = Parser([.. data]);
				List<(int Start, int End)> fresh;
				if (tree is null)
				{
					// A blank that was a real continuation breaks the line after it: put that one back, and parse again.
					var breaking = blanked.Where(run => lineOf[run] == (error ?? 0) - 1).ToList();
					if (breaking.Count > 0)
					{
						foreach (var run in breaking)
						{
							Array.Copy(original, run.Start, data, run.Start, run.End - run.Start);
							blanked.Remove(run);
							restored.Add(run);
							broke[run] = error ?? 0;
						}
						continue;
					}
					fresh = [.. runs.Select(run => run.Span).Where(run => !blanked.Contains(run) && !restored.Contains(run))];
					if (fresh.Count == 0)
						return new Parsed(null, error);
				}
				else
				{
					// The line each comment starts on ends in it: a blanked run there is a comment's.
					var commented = new HashSet<int>();
					foreach (var comment in CommentsOf(tree, [], frames.Child(1)))
						commented.Add(Text.RFindNewline(original, Tree.Int(Tree.Item(Tree.Item(comment, "Hash"), "Offset"))));
					var wrong = blanked.Where(run => !commented.Contains(Text.RFindNewline(original, run.Start))).ToList();
					if (wrong.Count > 0)
					{
						foreach (var run in wrong)
						{
							Array.Copy(original, run.Start, data, run.Start, run.End - run.Start);
							blanked.Remove(run);
							restored.Add(run);
						}
						continue;
					}
					var pending = runs.Select(run => run.Span)
						.Where(run => !blanked.Contains(run) && commented.Contains(Text.RFindNewline(original, run.Start))).ToHashSet();
					if (pending.Count == 0)
					{
						finished = true;
						break;
					}
					var again = pending.Where(restored.Contains).ToList();
					if (again.Count > 0)
					{
						if (again.All(broke.ContainsKey))
							// A comment's blank that only seemed to break the next line: that line holds a real syntax error.
							return new Parsed(null, again.Min(run => broke[run]));
						// A comment's backslashes that an earlier tree put in no comment: which tree is bash's is unknown.
						return new Parsed(null, 1);
					}
					fresh = [.. runs.Select(run => run.Span).Where(run => !blanked.Contains(run) && !restored.Contains(run))];
				}
				foreach (var (start, end) in fresh)
				{
					Array.Fill(data, (byte)' ', start, end - start);
					blanked.Add((start, end));
				}
			}
			if (!finished)
				// Comments that end in a backslash keep turning up: read the whole file as one that isn't valid bash, line by line.
				return new Parsed(null, 1);
			if (data.Length != text.Length)
				Convert(tree, character, frames.Child(1));
			return new Parsed(tree, null);
		}

		static void Convert(JsonNode? node, Dictionary<int, int> character, Frames frames)
		{
			frames.Enter();
			if (node is JsonObject dict)
			{
				if (IsPosition(dict))
				{
					var offset = Tree.Int(dict["Offset"]);
					dict["Offset"] = character.TryGetValue(offset, out var index) ? index : offset;
				}
				foreach (var value in Tree.Values(dict))
					Convert(value, character, frames.Child(1));
			}
			else if (node is JsonArray list)
			{
				foreach (var value in list.ToList())
					Convert(value, character, frames.Child(1));
			}
		}

		// The comments of the tree (shfmt's Comment nodes: a Hash and a Text).
		static List<JsonNode> CommentsOf(JsonNode? node, List<JsonNode> found, Frames frames)
		{
			frames.Enter();
			if (node is JsonArray list)
			{
				foreach (var item in list)
					CommentsOf(item, found, frames.Child(1));
			}
			else if (node is JsonObject dict)
			{
				if (dict.ContainsKey("Hash") && dict.ContainsKey("Text"))
					found.Add(dict);
				foreach (var value in Tree.Values(dict))
				{
					if (value is JsonObject or JsonArray)
						CommentsOf(value, found, frames.Child(1));
				}
			}
			return found;
		}

		// {(start, end): line} of the backslashes that end each line with a # on it (lines counted from 1): the lines a comment may end in a
		// backslash on. One pass over the lines, so a long line costs its length.
		public static IReadOnlyDictionary<(int Start, int End), int> BackslashRuns(byte[] data) =>
			BackslashRunList(data).ToDictionary(run => run.Span, run => run.Line);

		static List<((int Start, int End) Span, int Line)> BackslashRunList(byte[] data)
		{
			ArgumentNullException.ThrowIfNull(data);
			var runs = new List<((int, int), int)>();
			var offset = 0;
			var number = 1;
			while (true)
			{
				var newline = Array.IndexOf(data, (byte)'\n', offset);
				var end = newline < 0 ? data.Length : newline;
				var stripped = end;
				while (stripped > offset && data[stripped - 1] == (byte)'\\')
					stripped--;
				if (stripped < end && Array.IndexOf(data, (byte)'#', offset, stripped - offset) >= 0)
					runs.Add(((stripped, end), number));
				if (newline < 0)
					break;
				offset = newline + 1;
				number++;
			}
			return runs;
		}

		// ---- shfmt ---------------------------------------------------------------------------------------------------------------------

		// The cwd and environment shfmt runs with: an empty folder of its own, and only the PATH that finds it.
		(string Folder, IReadOnlyDictionary<string, string> Environment) ShfmtOptions()
		{
			if (shfmtFolder is null)
			{
				shfmtFolder = Directory.CreateTempSubdirectory("check_gh_repo-").FullName;
				ShfmtFolders[shfmtFolder] = true;
				if (Interlocked.Exchange(ref cleanupRegistered, 1) == 0)
					AppDomain.CurrentDomain.ProcessExit += (_, _) =>
					{
						foreach (var folder in ShfmtFolders.Keys)
							RemoveFolder(folder);
					};
			}
			var path = Environment.GetEnvironmentVariable("PATH");
			return (shfmtFolder, new Dictionary<string, string>(StringComparer.Ordinal) { ["PATH"] = path ?? DefaultPath });
		}

		void RemoveShfmtFolder()
		{
			if (shfmtFolder is null)
				return;
			RemoveFolder(shfmtFolder);
			ShfmtFolders.TryRemove(shfmtFolder, out _);
			shfmtFolder = null;
		}

		static void RemoveFolder(string folder)
		{
			try
			{
				Directory.Delete(folder, true);
			}
			catch (Exception error) when (error is IOException or UnauthorizedAccessException)
			{
				// A folder that can't be removed is left in the temp folder, as a crashed run leaves it.
			}
		}

		static bool StartFailed(Exception error) =>
			error is Win32Exception or IOException or UnauthorizedAccessException or InvalidOperationException;

		// Throws ShfmtException unless shfmt is on PATH and is v3.14 or a later v3 release; asked once per instance.
		public void ShfmtVersion()
		{
			if (ShfmtChecked)
				return;
			var (folder, environment) = ShfmtOptions();
			ShfmtOutput result;
			try
			{
				result = RunProcess(new ShfmtCall(Shfmt, ["--version"], [], ShfmtTimeout, folder, environment));
			}
			catch (TimeoutException error)
			{
				throw new ShfmtException($"shfmt --version didn't answer in {Text.Seconds(ShfmtTimeout)} s; check_gh_repo.cs needs {ShfmtWanted}", error);
			}
			catch (Exception error) when (StartFailed(error))
			{
				throw new ShfmtException($"can't run shfmt ({Text.ForLog(error.Message)}): check_gh_repo.cs needs {ShfmtWanted} on PATH ({ShfmtInstall})", error);
			}
			var stdout = Text.UniversalNewlines(Text.StrictUtf8(result.Stdout));
			var stderr = Text.UniversalNewlines(Text.StrictUtf8(result.Stderr));
			var shownOutput = Text.Strip(stdout);
			var printed = Text.ForLog(shownOutput.Length > 0 ? shownOutput : Text.Strip(stderr));
			if (result.ExitCode != 0)
				throw new ShfmtException($"shfmt --version failed with exit {result.ExitCode} ({Text.Repr(printed)}); check_gh_repo.cs needs {ShfmtWanted}; "
					+ "it runs shfmt with only PATH set, so a version manager's shim (asdf, mise) that needs more fails here: put the release binary on PATH");
			var release = Patterns.ShfmtRelease.Full.Match(shownOutput);
			if (!release.Success || MinorBelowOldest(release.Groups[1].Value))
				throw new ShfmtException($"check_gh_repo.cs needs {ShfmtWanted}, found {Text.Repr(printed)} ({ShfmtInstall})");
			ShfmtChecked = true;
		}

		static bool MinorBelowOldest(string minor) =>
			minor.Length <= 2 && int.Parse(minor, CultureInfo.InvariantCulture) < ShfmtOldestMinor;

		// shfmt's syntax tree of data as JSON, or the line of a syntax error.
		public Parsed RunShfmt(byte[] data)
		{
			ArgumentNullException.ThrowIfNull(data);
			var (folder, environment) = ShfmtOptions();
			ShfmtOutput result;
			try
			{
				result = RunProcess(new ShfmtCall(Shfmt, ["-ln", "bash", "--to-json"], data, ShfmtTimeout, folder, environment));
			}
			catch (TimeoutException error)
			{
				throw new ShfmtException($"shfmt didn't parse a script in {Text.Seconds(ShfmtTimeout)} s", error);
			}
			catch (Exception error) when (StartFailed(error))
			{
				throw new ShfmtException($"can't run shfmt to parse a script ({Text.ForLog(error.Message)})", error);
			}
			if (result.ExitCode != 0)
			{
				// shfmt says <line>:<col>: <message> for a syntax error; anything else is shfmt failing.
				var syntax = Patterns.SyntaxError.Anchored.Match(Encoding.Latin1.GetString(result.Stderr));
				if (syntax.Success)
					return new Parsed(null, Text.SaturatingInt(syntax.Groups[1].Value));
				throw new ShfmtException($"shfmt failed with exit {result.ExitCode}: {Text.Repr(Text.ForLog(Text.Strip(Encoding.UTF8.GetString(result.Stderr))))}");
			}
			JsonNode? tree;
			try
			{
				tree = JsonNode.Parse(result.Stdout, documentOptions: new JsonDocumentOptions { MaxDepth = int.MaxValue });
			}
			catch (Exception error) when (error is JsonException or ArgumentException or InvalidOperationException)
			{
				throw new ShfmtException($"shfmt printed no syntax tree ({Text.ForLog(error.Message)})", error);
			}
			return tree is JsonObject dict ? new Parsed(dict, null) : throw new ShfmtException("shfmt printed no syntax tree (not a JSON object)");
		}

		// Runs call.Program with call.Arguments, call.Input on stdin, in call.WorkingDirectory, with exactly call.Environment. Past
		// call.Timeout it kills the process and throws TimeoutException; a process that can't start throws Win32Exception. A bare
		// call.Program is looked up with FindOnPath in call.Environment's PATH, never in the cwd (see there).
		public static ShfmtOutput RunProcessDefault(ShfmtCall call)
		{
			ArgumentNullException.ThrowIfNull(call);
			var program = call.Program.Contains('/', StringComparison.Ordinal)
				? call.Program
				: FindOnPath(call.Program, call.Environment.TryGetValue("PATH", out var searched) ? searched : DefaultPath)
					?? throw new Win32Exception(2, $"no executable {call.Program} in an absolute PATH folder");
			var start = new ProcessStartInfo(program)
			{
				UseShellExecute = false,
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				WorkingDirectory = call.WorkingDirectory,
			};
			foreach (var argument in call.Arguments)
				start.ArgumentList.Add(argument);
			start.Environment.Clear();
			foreach (var (name, value) in call.Environment)
				start.Environment[name] = value;
			using var process = Process.Start(start) ?? throw new InvalidOperationException($"{call.Program} didn't start");
			var stdout = new MemoryStream();
			var stderr = new MemoryStream();
			var reading = Task.WhenAll(process.StandardOutput.BaseStream.CopyToAsync(stdout), process.StandardError.BaseStream.CopyToAsync(stderr));
			var writing = Task.Run(() =>
			{
				try
				{
					process.StandardInput.BaseStream.Write(call.Input);
					process.StandardInput.Close();
				}
				catch (IOException)
				{
					// The process closed its stdin before reading it all, as subprocess.run allows.
				}
			});
			var clock = Stopwatch.StartNew();
			if (!process.WaitForExit(call.Timeout))
			{
				Kill(process);
				throw new TimeoutException($"{call.Program} didn't exit in {call.Timeout}");
			}
			var left = call.Timeout - clock.Elapsed;
			if (!Task.WhenAll(reading, writing).Wait(left > TimeSpan.Zero ? left : TimeSpan.Zero))
			{
				Kill(process);
				throw new TimeoutException($"{call.Program}'s output didn't close in {call.Timeout}");
			}
			return new ShfmtOutput(process.ExitCode, stdout.ToArray(), stderr.ToArray());
		}

		static void Kill(Process process)
		{
			try
			{
				process.Kill(entireProcessTree: true);
			}
			catch (InvalidOperationException)
			{
				// It exited already.
			}
		}

		// The PATH shfmt is looked up in and runs with when the checker's own environment has none.
		const string DefaultPath = "/bin:/usr/bin";

		// The absolute path of the first regular, executable file named program in a folder of path (a PATH value), or null. An empty or
		// relative entry is skipped: it names a folder of the cwd, and the gh-repo job's cwd can be the PR's checkout, where a PR could
		// plant its own shfmt. For the same reason the lookup isn't left to Process.Start, which on Unix tries the host's folder and then
		// the cwd before PATH; Python's subprocess.run, which this replaces, searched PATH only.
		public static string? FindOnPath(string program, string path)
		{
			ArgumentNullException.ThrowIfNull(program);
			ArgumentNullException.ThrowIfNull(path);
			foreach (var folder in path.Split(':'))
			{
				if (!folder.StartsWith('/'))
					continue;
				var candidate = Path.Join(folder, program);
				if (IsExecutableFile(candidate))
					return candidate;
			}
			return null;
		}

		// Whether path is, or links to, a regular file with an execute bit set.
		static bool IsExecutableFile(string path)
		{
			const UnixFileMode Execute = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
			try
			{
				FileSystemInfo file = new FileInfo(path);
				if (file.LinkTarget is not null)
					file = file.ResolveLinkTarget(returnFinalTarget: true) ?? file;
				return file is FileInfo { Exists: true } found && (found.Attributes & FileAttributes.Directory) == 0
					&& (found.UnixFileMode & Execute) != 0;
			}
			catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
			{
				return false;
			}
		}

		// Path(path).resolve(): the absolute path with every symlink followed, as os.path.realpath reads it; IOException on a loop.
		public static string ResolvePath(string path)
		{
			ArgumentNullException.ThrowIfNull(path);
			var rest = new Stack<string?>(path.Split('/').Reverse());
			var parts = rest.Count;
			var resolved = path.StartsWith('/') ? "/" : Environment.CurrentDirectory;
			var seen = new Dictionary<string, string?>(StringComparer.Ordinal);
			while (parts > 0)
			{
				var name = rest.Pop();
				if (name is null)
				{
					// A symlink's target, resolved.
					seen[rest.Pop()!] = resolved;
					continue;
				}
				parts--;
				if (name.Length == 0 || name == ".")
					continue;
				if (name == "..")
				{
					var cut = resolved[..resolved.LastIndexOf('/')];
					resolved = cut.Length > 0 ? cut : "/";
					continue;
				}
				var next = resolved == "/" ? "/" + name : resolved + "/" + name;
				string? target;
				try
				{
					target = new FileInfo(next).LinkTarget;
				}
				catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
				{
					target = null;
				}
				if (target is null)
				{
					resolved = next;
					continue;
				}
				if (seen.TryGetValue(next, out var known))
				{
					if (known is null)
						throw new IOException($"Symlink loop from '{next}'");
					resolved = known;
					continue;
				}
				if (target.StartsWith('/'))
					resolved = "/";
				seen[next] = null;
				rest.Push(next);
				rest.Push(null);
				var targetParts = target.Split('/');
				for (var index = targetParts.Length - 1; index >= 0; index--)
					rest.Push(targetParts[index]);
				parts += targetParts.Length;
			}
			return resolved;
		}

		// ---- Told ----------------------------------------------------------------------------------------------------------------------

		// The value of the last GH_REPO= among the NAME=value words right before gh, or null when there is none.
		static string? PrefixRepository(string before)
		{
			var prefix = Patterns.Prefix.Search.Match(before);
			if (!prefix.Success)
				return null;
			var repositories = Patterns.AssignmentWord.Search.Matches(prefix.Value).Select(word => word.Value)
				.Where(word => word.StartsWith("GH_REPO=", StringComparison.Ordinal))
				.Select(word => word[(word.IndexOf('=', StringComparison.Ordinal) + 1)..].TrimEnd(' ', '\t')).ToList();
			return repositories.Count > 0 ? repositories[^1] : null;
		}

		// The part of before that belongs to gh's own command: what follows the last ; & or | outside quotes.
		static string CommandWords(string before)
		{
			var start = 0;
			var quote = '\0';
			for (var index = 0; index < before.Length; index++)
			{
				var character = before[index];
				if (character == '\\' && quote != '\'')
					index++;
				else if (quote != '\0')
					quote = character == quote ? '\0' : quote;
				else if (character is '\'' or '"')
					quote = character;
				else if (character is ';' or '&' or '|' or '\n')
					start = index + 1;
			}
			return before[Math.Min(start, before.Length)..];
		}

		// Whether the options of the env command whose words follow (env -i, -u GH_REPO, -S) lose GH_REPO.
		static bool EnvDropsGhRepo(string text)
		{
			var words = Text.SplitWhitespace(text);
			var index = 0;
			while (index < words.Count)
			{
				var word = words[index];
				index++;
				if (word == "--")
					return false;
				if (word is "-" or "--ignore-environment" || word.StartsWith("--split-string", StringComparison.Ordinal)
					|| word.StartsWith("--unset=GH_REPO", StringComparison.Ordinal))
					return true;
				if (word == "--unset")
				{
					if (index < words.Count && words[index] == "GH_REPO")
						return true;
					index++;
				}
				else if (word.StartsWith("--", StringComparison.Ordinal))
				{
					// A long option; --chdir takes the next word as its argument.
					if (word == "--chdir")
						index++;
				}
				else if (word.StartsWith('-'))
				{
					for (var position = 1; position < word.Length; position++)
					{
						var flag = word[position];
						if (flag is 'i' or 'S')
							return true;
						if (flag is 'u' or 'C')
						{
							var attached = word[(position + 1)..];
							var argument = attached.Length > 0 ? attached : index < words.Count ? words[index] : "";
							if (flag == 'u' && argument.Trim('\'', '"') == "GH_REPO")
								return true;
							if (attached.Length == 0)
								index++;
							break;
						}
					}
				}
				else if (!Patterns.EnvAssignment.Anchored.IsMatch(word))
				{
					return false;
				}
			}
			return false;
		}

		// Whether gh, after before on its line, runs behind a wrapper that drops the GH_REPO an earlier export set.
		static bool Wrapped(string before)
		{
			var words = CommandWords(before);
			return Patterns.Wrapper.IsMatch(words) || Patterns.Env.Matches(words).Any(env => EnvDropsGhRepo(words[(env.Index + env.Length)..]));
		}

		// Whether the gh between before and after is told its repository.
		//
		// before is the text of gh's own command up to it (from the syntax tree, with its backslash continuations joined), where a wrapper or
		// an assignment before gh is. after is, in a script, the rest of gh's line, cut by AfterOf when it is longer than AfterChars; in a
		// skill's snippet (UntoldInCode), gh's own words up to the next gh or the end of its command, uncut.
		public static bool Told(string before, string after, bool exported)
		{
			ArgumentNullException.ThrowIfNull(before);
			ArgumentNullException.ThrowIfNull(after);
			exported = exported && !Wrapped(before);
			// gh closing a quoted word: judge what follows the quote.
			if (after.StartsWith('"') || after.StartsWith('\''))
				after = after[1..];
			if (Patterns.Hidden.Anchored.IsMatch(after))
				return false;
			while (Patterns.Redirection.Anchored.Match(after) is { Success: true } redirection)
				after = after[redirection.Length..];
			var subcommand = Patterns.Subcommand.Anchored.Match(after);
			if (!subcommand.Success)
				return Patterns.LookupList.Full.IsMatch(after) || (exported && Patterns.Ends.Anchored.IsMatch(after));
			var rest = after[subcommand.Length..];
			if (Patterns.Repo.Anchored.IsMatch(rest) && !Patterns.ReadsGhRepo.Anchored.IsMatch(rest))
			{
				var named = Patterns.Named.Anchored.Match(rest);
				var repository = named.Success ? named.Groups[1].Value : "";
				return Patterns.NamesItsOwn.Anchored.IsMatch(rest) || repository.Contains('/', StringComparison.Ordinal)
					|| repository.Contains("${", StringComparison.Ordinal);
			}
			var prefixed = PrefixRepository(before);
			return prefixed is null ? exported : Patterns.Value.Full.IsMatch(prefixed);
		}

		// ---- Skills --------------------------------------------------------------------------------------------------------------------

		// Each line of the Markdown file path with a gh command in code not told its repository.
		//
		// Code is a fenced block, an indented block (after a blank line, outside a list item), a <pre> block, an inline span and a <code>
		// element on one line.
		public IReadOnlyList<string> UntoldMarkdown(string path)
		{
			ArgumentNullException.ThrowIfNull(path);
			var lines = ReadLines(path);
			var found = new List<string>();
			string? fence = null;
			bool pre = false, indented = false, inList = false, previousBlank = true;
			for (var number = 1; number <= lines.Count; number++)
			{
				var line = lines[number - 1].Text;
				// A fence in a blockquote or a list item: judge it, and its lines, without the markers.
				var container = Patterns.Container.Anchored.Match(line);
				var inside = container.Success ? line[container.Length..] : line;
				var opening = Patterns.Fence.Anchored.Match(inside);
				var blank = Text.Strip(line).Length == 0;
				var afterBlank = previousBlank;
				previousBlank = blank;
				List<string> code;
				if (fence is not null)
				{
					if (opening.Success && opening.Groups[1].Value[0] == fence[0] && opening.Groups[1].Length >= fence.Length
						&& Text.Strip(opening.Groups[2].Value).Length == 0)
					{
						fence = null;
						continue;
					}
					code = [inside];
				}
				else if (pre)
				{
					var end = Patterns.PreClose.Match(line);
					pre = !end.Success;
					code = [Patterns.HtmlTag.Replace(end.Success ? line[..end.Index] : line, "")];
				}
				else if (indented && (blank || Patterns.Indented.Anchored.IsMatch(line)))
				{
					code = [line];
				}
				else if (!blank && Patterns.Indented.Anchored.IsMatch(line) && afterBlank && !inList)
				{
					indented = true;
					code = [line];
				}
				else
				{
					indented = false;
					if (!blank && Patterns.ListItem.Anchored.IsMatch(line))
						inList = true;
					else if (!blank && !(line.Length > 0 && Text.IsSpace(Text.FirstCodePoint(line))))
						inList = false;
					if (opening.Success && !(opening.Groups[1].Value[0] == '`' && opening.Groups[2].Value.Contains('`', StringComparison.Ordinal)))
					{
						fence = opening.Groups[1].Value;
						continue;
					}
					if (Patterns.PreOpen.Anchored.IsMatch(inside))
					{
						var end = Patterns.PreClose.Match(inside);
						pre = !end.Success;
						code = [Patterns.HtmlTag.Replace(end.Success ? inside[..end.Index] : inside, "")];
					}
					else
					{
						code = CodeIn(line);
					}
				}
				if (!Patterns.OptOut.IsMatch(line) && code.Any(UntoldInCode))
					found.Add($"{Text.ForLog(path)}:{number}: {Shown(lines[number - 1])}");
			}
			return found;
		}

		// The inline code spans of line: text between backtick runs of the same length.
		static IEnumerable<string> CodeSpans(string line)
		{
			var position = 0;
			while (position < line.Length)
			{
				if (line[position] != '`')
				{
					position++;
					continue;
				}
				var opening = position;
				while (position < line.Length && line[position] == '`')
					position++;
				var length = position - opening;
				var search = position;
				while (search < line.Length)
				{
					if (line[search] != '`')
					{
						search++;
						continue;
					}
					var closing = search;
					while (search < line.Length && line[search] == '`')
						search++;
					if (search - closing == length)
					{
						yield return line[position..closing];
						position = search;
						break;
					}
				}
			}
		}

		// The code of a line that holds some inside prose: its inline code spans and <code> elements, bare gh named out.
		static List<string> CodeIn(string line)
		{
			var spans = CodeSpans(line).Concat(Patterns.CodeElement.Matches(line).Select(match => match.Groups[1].Value));
			// A span that is only gh names the tool in prose.
			return [.. spans.Where(span => Text.Strip(span) is not ("gh" or "gh.exe"))];
		}

		// Whether a piece of code has a gh command not told its repository.
		bool UntoldInCode(string code)
		{
			foreach (Match match in Patterns.Gh.Matches(code))
			{
				var after = code[(match.Index + match.Length)..];
				// Only this command's own words: up to the next gh or the end of its command.
				var ends = new[] { Patterns.Gh.Match(after), Patterns.CommandEnd.Match(after) }.Where(end => end.Success).Select(end => end.Index);
				var own = after[..ends.DefaultIfEmpty(after.Length).Min()];
				if (CallTold(code[..match.Index], own, false))
					continue;
				var subcommand = Patterns.Subcommand.Anchored.Match(own);
				if (subcommand.Success && !Patterns.HasNoFlag.Anchored.IsMatch(own[subcommand.Length..]) && Patterns.Flag.IsMatch(own))
					continue;
				return true;
			}
			return false;
		}

		// ---- Lines ---------------------------------------------------------------------------------------------------------------------

		// The lines of path as bash sees them: bash drops a NUL byte, so each line's Text has its NULs removed; Original is the line as written.
		List<Line> ReadLines(string path)
		{
			byte[] data;
			try
			{
				data = ReadBytes(path);
			}
			catch (Exception error) when (error is IOException or UnauthorizedAccessException)
			{
				throw new UnreadableFileException(path, error);
			}
			// Not a split at every line break .NET knows, which also breaks at characters bash doesn't.
			return [.. Text.SurrogateEscapeDecode(data).Split('\n').Select(written =>
			{
				var original = written.EndsWith('\r') ? written[..^1] : written;
				var text = written.Replace("\0", "", StringComparison.Ordinal);
				return new Line(text.EndsWith('\r') ? text[..^1] : text, original);
			})];
		}

		// A line as printed: the line as written (a NUL at its ends is no use to the reader), with a byte that isn't UTF-8 printed as the
		// replacement character and control characters escaped, so the line can't start a log command.
		static string Shown(Line line) =>
			Text.ForLog(Encoding.UTF8.GetString(Text.SurrogateEscapeEncode(line.Original.Trim('\0'))));

		// ---- The syntax tree -----------------------------------------------------------------------------------------------------------

		// Whether a dict of the tree is a position ({Offset, Line, Col}), not a node: a ${x:1} slice has an Offset that is a word.
		static bool IsPosition(JsonObject node) => Tree.IsInt(Tree.Get(node, "Offset")) && node.ContainsKey("Line");

		// Whether a dict of the tree is a statement (shfmt's Stmt), with a command or only redirections (> out, <<EOF). An elif or an else
		// has a Position too, but no Type and a FiPos; an if, a function has a Type.
		public static bool IsStatement(JsonNode? node) =>
			Tree.Get(node, "Type") is null && Tree.Has(node, "Position") && !Tree.Has(node, "FiPos");

		static (int Start, int End) SpanOf(JsonNode? node) =>
			(Tree.Int(Tree.Item(Tree.Item(node, "Pos"), "Offset")), Tree.Int(Tree.Item(Tree.Item(node, "End"), "Offset")));

		// The smallest [start, end) of spans that holds position, or null (for the few substitutions of one heredoc).
		static (int Start, int End)? Innermost(List<(int Start, int End)> spans, int position)
		{
			(int Start, int End)? best = null;
			foreach (var (start, end) in spans)
			{
				if (start <= position && position < end && (best is null || end - start < best.Value.End - best.Value.Start))
					best = (start, end);
			}
			return best;
		}

		// The commands whose heredoc is data, never code: they print it, store it, or ignore it.
		static readonly string[] DataCommands = ["cat", "tee", "echo", "printf", "read", "mail", "mailx", ":", "true"];
		// The files a data command may write to: text, not something a later command runs.
		static readonly string[] DataSuffixes = ["txt", "md", "json", "yml", "yaml", "log", "out", "csv", "tsv", "toml", "ini", "conf", "cfg",
			"html", "xml", "env", "patch", "diff"];
		// The redirections that write to their target.
		static readonly string[] Writes = ["<>", ">>", ">&", ">|", ">", "&>>", "&>"];

		// The text of a word that is only literal text and quotes (a quoted delimiter, a command name), or null when it holds an expansion.
		static string? Literal(JsonNode? word, Frames frames)
		{
			frames.Enter();
			var text = new StringBuilder();
			foreach (var part in Tree.Iterate(Tree.OrEmptyList(Tree.Get(word, "Parts"))))
			{
				var kind = Tree.Get(part, "Type");
				if (Tree.Is(kind, "Lit"))
				{
					text.Append(Tree.String(Tree.Item(part, "Value")).Replace("\\", "", StringComparison.Ordinal));
				}
				else if (Tree.Is(kind, "SglQuoted"))
				{
					text.Append(Tree.String(Tree.Item(part, "Value")));
				}
				else if (Tree.Is(kind, "DblQuoted"))
				{
					var inner = Literal(part, frames.Child(1));
					if (inner is null)
						return null;
					text.Append(inner);
				}
				else
				{
					return null;
				}
			}
			return text.ToString();
		}

		// Whether a file a data command writes is text, not something a later command runs.
		static bool TextFile(string target)
		{
			if (Text.IsDigits(target) || target == "-" || target.StartsWith("/dev/", StringComparison.Ordinal))
				return true;
			var name = target[(target.LastIndexOf('/') + 1)..];
			var suffix = name[(name.LastIndexOf('.') + 1)..];
			return DataSuffixes.Contains(Text.Lower(suffix), StringComparer.Ordinal);
		}

		// Whether every file the statement's own redirections write to is text.
		static bool WritesTextOnly(JsonNode? statement, Frames frames)
		{
			frames.Enter();
			foreach (var redirect in Tree.Iterate(Tree.OrEmptyList(Tree.Get(statement, "Redirs"))))
			{
				if (Tree.IsOneOf(Tree.Get(redirect, "Op"), Writes))
				{
					var target = Literal(Tree.Item(redirect, "Word"), frames.Child(1));
					if (target is null || !TextFile(target))
						return false;
				}
			}
			return true;
		}

		// The name of the command a CallExpr runs, without its folder, or null when it's no literal word.
		static string? CommandName(JsonNode? call, Frames frames)
		{
			frames.Enter();
			var args = Tree.OrEmptyList(Tree.Get(call, "Args"));
			var name = Tree.Truthy(args) ? Literal(Tree.At(args, 0), frames.Child(1)) : null;
			return name?[(name.LastIndexOf('/') + 1)..];
		}

		// Whether a statement is one data command (cat, tee, echo, printf, read, mail, :, true) that writes only text.
		static bool DataStatement(JsonNode? statement, Frames frames)
		{
			frames.Enter();
			var call = Tree.OrEmptyDict(Tree.Get(statement, "Cmd"));
			if (!Tree.Is(Tree.Get(call, "Type"), "CallExpr") || !WritesTextOnly(statement, frames.Child(1)))
				return false;
			var name = CommandName(call, frames.Child(1));
			if (name is null || !DataCommands.Contains(name, StringComparer.Ordinal))
				return false;
			if (name == "tee")
			{
				foreach (var word in Tree.IterateFrom(Tree.Item(call, "Args"), 1))
				{
					var target = Literal(word, frames.Child(1));
					if (target is null || !(target.StartsWith('-') || TextFile(target)))
						return false;
				}
			}
			return true;
		}

		static readonly string[] Pipes = ["|", "|&"];

		// The statements of a pipeline that starts at statement (itself, when it is no pipe).
		static List<JsonNode?> PipelineStatements(JsonNode? statement, Frames frames)
		{
			frames.Enter();
			var call = Tree.OrEmptyDict(Tree.Get(statement, "Cmd"));
			if (Tree.Is(Tree.Get(call, "Type"), "BinaryCmd") && Tree.IsOneOf(Tree.Get(call, "Op"), Pipes))
				return [.. PipelineStatements(Tree.Item(call, "X"), frames.Child(1)), .. PipelineStatements(Tree.Item(call, "Y"), frames.Child(1))];
			return [statement];
		}

		// Whether what the statement at the end of chain (a list of (node, key) from the root down) prints ends up as data.
		//
		// It does when nothing that may run it reads it: each pipe it goes into ends in data commands, each file a statement around it writes
		// is text, and a $(...) or <(...) it is in goes to a data command or into a variable. A compound command passes its output on; a
		// function's output is the script's.
		static bool OutputIsData(IReadOnlyList<(JsonNode Node, string? Key)> chain, Frames frames)
		{
			frames.Enter();
			for (var index = chain.Count - 1; index > 0; index--)
			{
				var (node, key) = chain[index];
				var parent = chain[index - 1].Node;
				if (IsStatement(node) && !WritesTextOnly(node, frames.Child(1)))
					return false;
				var kind = Tree.Get(parent, "Type");
				if (Tree.Is(kind, "BinaryCmd") && Tree.IsOneOf(Tree.Get(parent, "Op"), Pipes) && key == "X")
				{
					if (!PipelineStatements(Tree.Item(parent, "Y"), frames.Child(1)).All(statement => DataStatement(statement, frames.Child(2))))
						return false;
				}
				else if (Tree.Is(kind, "CmdSubst") || Tree.Is(kind, "ProcSubst"))
				{
					// What reads the substitution's text: the word it is in belongs to an Assign (stored) or a CallExpr's Args.
					for (var above = index - 2; above >= 0; above--)
					{
						var owner = chain[above].Node;
						var childKey = chain[above + 1].Key;
						if (Tree.Has(owner, "Name") && Tree.Get(owner, "Type") is null && childKey == "Value")
							// NAME=$(...): stored in a variable.
							return true;
						if (Tree.Is(Tree.Get(owner, "Type"), "CallExpr"))
							// An argument of a command: data only when that command is a data command whose own output is data.
							return childKey == "Args" && DataStatement(chain[above - 1 >= 0 ? above - 1 : chain.Count - 1].Node, frames.Child(1))
								&& OutputIsData([.. chain.Take(above)], frames.Child(1));
						if (IsStatement(owner) || Tree.Truthy(Tree.Get(owner, "Type")))
						{
							if (Tree.Is(Tree.Get(owner, "Type"), "DblQuoted"))
								continue;
							return false;
						}
					}
					return false;
				}
			}
			return true;
		}

		// The source of an if's condition, without the ; or blanks after it.
		static string ConditionText(string text, JsonNode? statements)
		{
			if (!Tree.Truthy(statements))
				return "";
			return ConditionText(text, Tree.At(statements, 0), Tree.At(statements, -1));
		}

		// The source from the first statement of a condition to its last.
		static string ConditionText(string text, JsonNode? first, JsonNode? last)
		{
			var (start, _) = SpanOf(first);
			var (_, end) = SpanOf(last);
			var condition = Text.Slice(text, start, end).Replace("\\\n", "", StringComparison.Ordinal).Trim(' ', '\t', '\n');
			return (condition.EndsWith(';') ? condition[..^1] : condition).Trim(' ', '\t', '\n');
		}

		sealed record Line(string Text, string Original);

		sealed record Heredoc(int Start, int End, bool Data, bool Quoted, List<(int Start, int End)> Substitutions, bool Delimiter);

		// A chain of (node, key) from the root down, shared by the nodes below it.
		sealed record Chain(JsonNode Node, string? Key, Chain? Parent)
		{
			public List<(JsonNode Node, string? Key)> ToList()
			{
				var list = new List<(JsonNode, string?)>();
				for (var link = this; link is not null; link = link.Parent)
					list.Add((link.Node, link.Key));
				list.Reverse();
				return list;
			}
		}

		// What the syntax tree says about a script: its comments, its heredocs, its commands and the lines that export GH_REPO.
		sealed class Shape
		{
			public string Text { get; }
			public List<(int Start, int End)> Comments { get; } = [];
			// end is the start of the delimiter's line.
			public List<Heredoc> Heredocs { get; } = [];
			// [start, end) of each simple command and statement, to find the one a gh is in.
			public List<(int Start, int End)> Commands { get; } = [];
			public List<(int Start, int End)> Statements { get; } = [];
			// The 0-based index of each line that starts an export of GH_REPO, and of each whose export runs in the script's own shell, in a
			// branch that can run.
			public HashSet<int> ExportStatements { get; } = [];
			public HashSet<int> ExportLines { get; } = [];

			static readonly string[] ElsewhereKinds = ["Subshell", "CmdSubst", "ProcSubst", "TestClause", "ArithmCmd", "CoprocClause"];
			static readonly string[] HeredocOps = ["<<", "<<-"];

			public Shape(string text, JsonObject tree, Frames frames)
			{
				Text = text;
				WalkNode(tree, new Chain(tree, null, null), dead: false, here: true, frames.Child(1));
			}

			void WalkNode(JsonNode? node, Chain chain, bool dead, bool here, Frames frames)
			{
				frames.Enter();
				if (node is JsonArray list)
				{
					foreach (var item in list.ToList())
						WalkNode(item, chain, dead, here, frames.Child(1));
					return;
				}
				if (node is not JsonObject dict || IsPosition(dict))
					return;
				var kind = Tree.Get(dict, "Type");
				if (dict.ContainsKey("Hash") && dict.ContainsKey("Text"))
				{
					Comments.Add(SpanOf(dict));
					return;
				}
				if (IsStatement(dict))
				{
					WalkStatement(dict, chain, dead, here, frames.Child(1));
					return;
				}
				if (Tree.Is(kind, "CallExpr") || Tree.Is(kind, "DeclClause"))
					Commands.Add(SpanOf(dict));
				if (Tree.IsOneOf(Tree.Get(dict, "Op"), HeredocOps) && dict.ContainsKey("Word"))
					WalkHeredoc(dict, chain, frames.Child(1));
				if (Tree.Is(kind, "IfClause"))
				{
					WalkIf(dict, chain, dead, here, frames.Child(1));
					return;
				}
				// A subshell, a substitution, a pipe's command, a coprocess and a condition don't run in the script's own shell.
				var innerHere = here && !Tree.IsOneOf(kind, ElsewhereKinds) && !(Tree.Is(kind, "BinaryCmd") && Tree.IsOneOf(Tree.Get(dict, "Op"), Pipes));
				// The right side of false && ... or true || ... never runs.
				var deadRight = Tree.Is(kind, "BinaryCmd")
					&& ((Tree.Is(Tree.Get(dict, "Op"), "&&") && Patterns.Never.Anchored.IsMatch(LeftCondition(dict)))
						|| (Tree.Is(Tree.Get(dict, "Op"), "||") && Patterns.Always.Anchored.IsMatch(LeftCondition(dict))));
				foreach (var (key, value) in Tree.Entries(dict))
				{
					if (key is "Pos" or "End" || value is not (JsonObject or JsonArray))
						continue;
					WalkChild(value, chain, key, dead || (deadRight && key == "Y"), innerHere && key != "Cond", frames.Child(1));
				}
			}

			string LeftCondition(JsonObject binary)
			{
				var left = Tree.Item(binary, "X");
				return ConditionText(Text, left, left);
			}

			void WalkChild(JsonNode value, Chain chain, string key, bool dead, bool here, Frames frames)
			{
				frames.Enter();
				if (value is JsonArray list)
				{
					foreach (var item in list.ToList())
					{
						if (item is not null)
							WalkChild(item, chain, key, dead, here, frames.Child(1));
					}
				}
				else if (value is JsonObject)
				{
					WalkNode(value, new Chain(value, key, chain), dead, here, frames.Child(1));
				}
			}

			void WalkStatement(JsonObject statement, Chain chain, bool dead, bool here, Frames frames)
			{
				frames.Enter();
				Statements.Add(SpanOf(statement));
				var call = Tree.OrEmptyDict(Tree.Get(statement, "Cmd"));
				// A command run in the background runs in a child shell. (A line Exports matches is one export alone, never sent to the
				// background or given an empty value itself: what can stop its export is around it.)
				here = here && !Tree.Truthy(Tree.Get(statement, "Background")) && !Tree.Truthy(Tree.Get(statement, "Coprocess"));
				if (Tree.Is(Tree.Get(call, "Type"), "DeclClause") && Tree.Is(Tree.Get(Tree.OrEmptyDict(Tree.Get(call, "Variant")), "Value"), "export"))
				{
					var args = Tree.OrEmptyList(Tree.Get(call, "Args"));
					if (Tree.Len(args) == 1 && Tree.Is(Tree.Get(Tree.OrEmptyDict(Tree.Get(Tree.At(args, 0), "Name")), "Value"), "GH_REPO"))
					{
						var line = Tree.Int(Tree.Item(Tree.Item(statement, "Pos"), "Line")) - 1;
						ExportStatements.Add(line);
						if (here && !dead)
							ExportLines.Add(line);
					}
				}
				foreach (var (key, value) in Tree.Entries(statement))
				{
					if (key is "Pos" or "End" || value is not (JsonObject or JsonArray))
						continue;
					WalkChild(value, chain, key, dead, here, frames.Child(1));
				}
			}

			// An if or an elif: its then branch is dead when its condition never holds; a plain else when that condition always does.
			void WalkIf(JsonObject clause, Chain chain, bool dead, bool here, Frames frames)
			{
				frames.Enter();
				var condition = ConditionText(Text, Tree.OrEmptyList(Tree.Get(clause, "Cond")));
				foreach (var (key, value) in Tree.Entries(clause))
				{
					if (key is "Pos" or "End" or "Else" || value is not (JsonObject or JsonArray))
						continue;
					if (key == "Cond")
						WalkChild(value, chain, key, dead, false, frames.Child(1));
					else if (key == "Then")
						WalkChild(value, chain, key, dead || Patterns.Never.Anchored.IsMatch(condition), here, frames.Child(1));
					else
						WalkChild(value, chain, key, dead, here, frames.Child(1));
				}
				var branch = Tree.Get(clause, "Else");
				if (!Tree.Truthy(branch))
					return;
				var inner = new Chain(branch!, "Else", chain);
				if (Tree.Truthy(Tree.Get(branch, "Cond")))
				{
					// An elif after a condition that always holds never runs, nor does anything after it.
					WalkIf((JsonObject)branch!, inner, dead || Patterns.Always.Anchored.IsMatch(condition), here, frames.Child(1));
					return;
				}
				foreach (var (key, value) in Tree.Entries(branch))
				{
					if (key is "Pos" or "End" || value is not (JsonObject or JsonArray))
						continue;
					WalkChild(value, inner, key, dead || (key == "Then" && Patterns.Always.Anchored.IsMatch(condition)), here, frames.Child(1));
				}
			}

			void WalkHeredoc(JsonObject redirect, Chain chain, Frames frames)
			{
				frames.Enter();
				// The delimiter word after << runs nothing, and is no comment either: a gh-repo: ok in it marks nothing. (The line that closes
				// an empty body is in no statement: Untold reads it as one that runs nothing.)
				var (wordStart, wordEnd) = SpanOf(Tree.Item(redirect, "Word"));
				Heredocs.Add(new Heredoc(wordStart, wordEnd, Data: true, Quoted: true, [], Delimiter: true));
				var body = Tree.Get(redirect, "Hdoc");
				if (!Tree.Truthy(body))
					return;
				var (start, last) = SpanOf(body);
				// The body ends where the delimiter's line starts; that line closes it and runs nothing.
				var end = last > start ? Math.Max(start, RFind(Text, '\n', start, last) + 1) : start;
				if (last > end)
					Heredocs.Add(new Heredoc(end, last, Data: true, Quoted: true, [], Delimiter: false));
				var delimiter = GhRepo.Text.Slice(Text, wordStart, wordEnd);
				var quoted = delimiter.AsSpan().IndexOfAny("'\"\\") >= 0;
				// The statement the redirection belongs to is the last statement in the chain: every redirection is a statement's, even one
				// with no command (<<EOF alone), which is no data command, so its body is read as text some program may run.
				var list = chain.ToList();
				var statementIndex = -1;
				for (var index = 0; index < list.Count; index++)
				{
					if (IsStatement(list[index].Node))
						statementIndex = index;
				}
				if (statementIndex < 0)
					throw new TreeError("ValueError", "max() iterable argument is empty");
				var data = DataStatement(list[statementIndex].Node, frames.Child(1)) && OutputIsData([.. list.Take(statementIndex + 1)], frames.Child(1));
				var substitutions = new List<(int Start, int End)>();
				if (!quoted)
					FindSubstitutions(body, substitutions, frames.Child(1));
				Heredocs.Add(new Heredoc(start, end, data, quoted, substitutions, Delimiter: false));
			}

			static int RFind(string text, char value, int start, int end)
			{
				var (from, to) = GhRepo.Text.SliceBounds(text.Length, start, end);
				return to > from ? text.LastIndexOf(value, to - 1, to - from) : -1;
			}

			static void FindSubstitutions(JsonNode? node, List<(int Start, int End)> found, Frames frames)
			{
				frames.Enter();
				if (node is JsonArray list)
				{
					foreach (var item in list)
						FindSubstitutions(item, found, frames.Child(1));
				}
				else if (node is JsonObject dict && !IsPosition(dict))
				{
					var kind = Tree.Get(dict, "Type");
					if (Tree.Is(kind, "CmdSubst") || Tree.Is(kind, "ProcSubst"))
						found.Add(SpanOf(dict));
					foreach (var value in Tree.Values(dict))
					{
						if (value is JsonObject or JsonArray)
							FindSubstitutions(value, found, frames.Child(1));
					}
				}
			}
		}

		// The innermost span around each of the given positions, found in one pass over both, sorted: the syntax tree's spans nest.
		sealed class SpanIndex
		{
			readonly Dictionary<int, (int Start, int End)?> found = [];

			public SpanIndex(IEnumerable<(int Start, int End)> spans, IEnumerable<int> positions)
			{
				var sorted = spans.OrderBy(span => span.Start).ThenByDescending(span => span.End).ToList();
				var stack = new List<(int Start, int End)>();
				var index = 0;
				foreach (var position in positions.Distinct().Order())
				{
					while (index < sorted.Count && sorted[index].Start <= position)
					{
						while (stack.Count > 0 && stack[^1].End <= sorted[index].Start)
							stack.RemoveAt(stack.Count - 1);
						stack.Add(sorted[index]);
						index++;
					}
					while (stack.Count > 0 && stack[^1].End <= position)
						stack.RemoveAt(stack.Count - 1);
					found[position] = stack.Count > 0 ? stack[^1] : null;
				}
			}

			public (int Start, int End)? Around(int position) => found[position];
		}
	}

	// A file Main couldn't read: Python's OSError with its filename.
	sealed class UnreadableFileException(string filePath, Exception inner) : IOException(inner.Message, inner)
	{
		public string FilePath { get; } = filePath;
	}

	// A path the walk reached outside the repo it walks (Python's relative_to raising ValueError).
	sealed class PathOutsideRootException(string message) : Exception(message);

	// The Python's RecursionError: a tree nested deeper than its recursion limit let it walk.
	sealed class RecursionLimitException() : Exception("maximum recursion depth exceeded");

	// How deep the Python's stack would be: each recursive walk of the tree counts its frames against the Python's recursion limit, so a
	// tree too deep for the Python is one for this checker too, and none overflows .NET's stack.
	readonly struct Frames(int depth)
	{
		const int PythonRecursionLimit = 1000;

		public Frames Child(int frames) => new(depth + frames);

		public void Enter()
		{
			if (depth >= PythonRecursionLimit)
				throw new RecursionLimitException();
		}
	}

	// A syntax tree of a shape the checker doesn't read: Python's KeyError, TypeError, AttributeError, IndexError or ValueError.
	sealed class TreeError(string name, string message) : Exception(message)
	{
		public string Name { get; } = name;

		// The Python exception name for an error reading the tree, or null for one that isn't about its shape.
		public static string? NameOf(Exception error) => error switch
		{
			TreeError tree => tree.Name,
			KeyNotFoundException => "KeyError",
			InvalidCastException or InvalidOperationException => "TypeError",
			IndexOutOfRangeException or ArgumentOutOfRangeException => "IndexError",
			FormatException or OverflowException => "ValueError",
			_ => null,
		};

		public static string MessageOf(Exception error) => error.Message;
	}

	// The tree as the Python read it: dicts, lists, strings, ints and None, with its errors for a node of the wrong type.
	static class Tree
	{
		static string TypeName(JsonNode? node) => node switch
		{
			null => "NoneType",
			JsonObject => "dict",
			JsonArray => "list",
			JsonValue value => value.GetValueKind() switch
			{
				JsonValueKind.String => "str",
				JsonValueKind.True or JsonValueKind.False => "bool",
				JsonValueKind.Number => IsInt(value) ? "int" : "float",
				_ => "object",
			},
			_ => "object",
		};

		// node.get(key): None when the key is missing.
		public static JsonNode? Get(JsonNode? node, string key) => node is JsonObject dict
			? dict.TryGetPropertyValue(key, out var value) ? value : null
			: throw new TreeError("AttributeError", $"'{TypeName(node)}' object has no attribute 'get'");

		// node[key]: a KeyError when the key is missing.
		public static JsonNode? Item(JsonNode? node, string key) => node switch
		{
			JsonObject dict => dict.TryGetPropertyValue(key, out var value) ? value : throw new TreeError("KeyError", $"'{key}'"),
			JsonArray => throw new TreeError("TypeError", "list indices must be integers or slices, not str"),
			JsonValue value when value.GetValueKind() == JsonValueKind.String => throw new TreeError("TypeError", "string indices must be integers, not 'str'"),
			_ => throw new TreeError("TypeError", $"'{TypeName(node)}' object is not subscriptable"),
		};

		// key in node.
		public static bool Has(JsonNode? node, string key) => node switch
		{
			JsonObject dict => dict.ContainsKey(key),
			JsonArray list => list.Any(item => Is(item, key)),
			JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>().Contains(key, StringComparison.Ordinal),
			_ => throw new TreeError("TypeError", $"argument of type '{TypeName(node)}' is not a container or iterable"),
		};

		public static bool Is(JsonNode? node, string text) =>
			node is JsonValue value && value.GetValueKind() == JsonValueKind.String && value.GetValue<string>() == text;

		public static bool IsOneOf(JsonNode? node, string[] texts) => texts.Any(text => Is(node, text));

		public static bool IsInt(JsonNode? node)
		{
			if (node is not JsonValue value)
				return false;
			var kind = value.GetValueKind();
			return kind is JsonValueKind.True or JsonValueKind.False
				|| (kind == JsonValueKind.Number && (value.TryGetValue<int>(out _) || value.TryGetValue<long>(out _)
					|| (value.TryGetValue<JsonElement>(out var element) && element.TryGetInt64(out _))));
		}

		public static int Int(JsonNode? node)
		{
			if (node is JsonValue value)
			{
				var kind = value.GetValueKind();
				if (kind is JsonValueKind.True or JsonValueKind.False)
					return kind == JsonValueKind.True ? 1 : 0;
				if (kind == JsonValueKind.Number)
				{
					if (value.TryGetValue<int>(out var small))
						return small;
					if (value.TryGetValue<long>(out var big) || (value.TryGetValue<JsonElement>(out var element) && element.TryGetInt64(out big)))
						return (int)Math.Clamp(big, int.MinValue, int.MaxValue);
				}
			}
			throw new TreeError("TypeError", $"an int is required, not '{TypeName(node)}'");
		}

		public static string String(JsonNode? node) =>
			node is JsonValue value && value.GetValueKind() == JsonValueKind.String
				? value.GetValue<string>()
				: throw new TreeError("TypeError", $"expected str instance, {TypeName(node)} found");

		// Python's truth of a value: false for None, false, 0, "", [] and {}.
		public static bool Truthy(JsonNode? node) => node switch
		{
			null => false,
			JsonObject dict => dict.Count > 0,
			JsonArray list => list.Count > 0,
			JsonValue value => value.GetValueKind() switch
			{
				JsonValueKind.False or JsonValueKind.Null => false,
				JsonValueKind.True => true,
				JsonValueKind.String => value.GetValue<string>().Length > 0,
				JsonValueKind.Number => !(value.TryGetValue<double>(out var number) ? number == 0
					: value.TryGetValue<JsonElement>(out var element) && element.GetDouble() == 0),
				_ => true,
			},
			_ => true,
		};

		// node or {} / node or [].
		public static JsonNode OrEmptyDict(JsonNode? node) => Truthy(node) ? node! : new JsonObject();

		public static JsonNode OrEmptyList(JsonNode? node) => Truthy(node) ? node! : new JsonArray();

		public static int Len(JsonNode? node) => node switch
		{
			JsonObject dict => dict.Count,
			JsonArray list => list.Count,
			JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>().Length,
			_ => throw new TreeError("TypeError", $"object of type '{TypeName(node)}' has no len()"),
		};

		// node[index], counting from the end when index is negative.
		public static JsonNode? At(JsonNode? node, int index) => node switch
		{
			JsonArray list when index >= -list.Count && index < list.Count => list[index < 0 ? index + list.Count : index],
			JsonArray => throw new TreeError("IndexError", "list index out of range"),
			JsonObject => throw new TreeError("KeyError", index.ToString(CultureInfo.InvariantCulture)),
			_ => throw new TreeError("TypeError", $"'{TypeName(node)}' object is not subscriptable"),
		};

		// node[start:] of a list, item by item.
		public static IEnumerable<JsonNode?> IterateFrom(JsonNode? node, int start) => node is JsonArray list
			? list.Skip(start).ToList()
			: throw new TreeError("TypeError", $"'{TypeName(node)}' object is not subscriptable");

		// for item in node: a list's items, a dict's keys.
		public static IEnumerable<JsonNode?> Iterate(JsonNode node) => node switch
		{
			JsonArray list => list.ToList(),
			JsonObject dict => [.. dict.Select(entry => (JsonNode?)JsonValue.Create(entry.Key))],
			JsonValue value when value.GetValueKind() == JsonValueKind.String => [.. value.GetValue<string>().Select(character => (JsonNode?)JsonValue.Create(character.ToString()))],
			_ => throw new TreeError("TypeError", $"'{TypeName(node)}' object is not iterable"),
		};

		public static List<KeyValuePair<string, JsonNode?>> Entries(JsonNode? node) => node is JsonObject dict
			? [.. dict]
			: throw new TreeError("AttributeError", $"'{TypeName(node)}' object has no attribute 'items'");

		public static List<JsonNode?> Values(JsonObject dict) => [.. dict.Select(entry => entry.Value)];
	}

	// Python's string operations the checker relies on, where .NET's differ.
	static class Text
	{
		// The text with its control characters escaped (\r, \n, \x1b...), tab kept, and each ##[ written #\x23[.
		//
		// A line or a file name comes from the PR. A raw \r or \n in it printed to the Actions log would let the rest of it start a workflow
		// command (::error::, ::stop-commands::). The runner also reads the older form, ##[name]data, anywhere in a line
		// (ActionCommand.TryParse), so that is escaped wherever it is. Here the port departs from the Python, which printed both as they are.
		public static string ForLog(string text)
		{
			var shown = new StringBuilder(text.Length);
			for (var index = 0; index < text.Length; index++)
			{
				var (codePoint, units) = CodePointAt(text, index);
				if (codePoint == '\t' || IsPrintable(codePoint))
					shown.Append(text, index, units);
				else
					shown.Append(UnicodeEscape(codePoint));
				index += units - 1;
			}
			return shown.Replace("##[", "#\\x23[").ToString();
		}

		// The line, or ./ and the line when it would start a workflow command: the runner trims a line's leading blanks, then reads one that
		// starts with :: as a command (ActionCommand.TryParseV2). Every reported line starts with a path, which ./ leaves naming the same
		// file. A file is reported by its real path, which a symlink in scope can point anywhere in the repo, and the directory mode's . root
		// gives bare names. The Python printed such a line as it is.
		public static string NotALogCommand(string line) =>
			line.TrimStart().StartsWith("::", StringComparison.Ordinal) ? "./" + line : line;

		// What Python's unicode_escape codec writes for a character that isn't printable.
		static string UnicodeEscape(int codePoint) => codePoint switch
		{
			'\t' => "\\t",
			'\n' => "\\n",
			'\r' => "\\r",
			'\\' => "\\\\",
			< 0x100 => $"\\x{codePoint:x2}",
			< 0x10000 => $"\\u{codePoint:x4}",
			_ => $"\\U{codePoint:x8}",
		};

		// Python's repr() of a string.
		public static string Repr(string text)
		{
			var quote = text.Contains('\'', StringComparison.Ordinal) && !text.Contains('"', StringComparison.Ordinal) ? '"' : '\'';
			var shown = new StringBuilder(text.Length + 2).Append(quote);
			for (var index = 0; index < text.Length; index++)
			{
				var (codePoint, units) = CodePointAt(text, index);
				if (codePoint == quote || codePoint == '\\')
					shown.Append('\\').Append((char)codePoint);
				else if (codePoint is '\t' or '\n' or '\r' || !IsPrintable(codePoint))
					shown.Append(UnicodeEscape(codePoint));
				else
					shown.Append(text, index, units);
				index += units - 1;
			}
			return shown.Append(quote).ToString();
		}

		// The code point at index (a lone surrogate is one, as in Python's surrogateescape), and how many UTF-16 units it takes.
		static (int CodePoint, int Units) CodePointAt(string text, int index) =>
			char.IsHighSurrogate(text[index]) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1])
				? (char.ConvertToUtf32(text[index], text[index + 1]), 2)
				: (text[index], 1);

		public static int FirstCodePoint(string text) => CodePointAt(text, 0).CodePoint;

		// Python's str.isprintable(): every character but the separators (other than the space), the control and format characters, the
		// surrogates, the private use characters and the unassigned ones.
		static bool IsPrintable(int codePoint)
		{
			if (codePoint == ' ')
				return true;
			if (codePoint is >= 0xD800 and <= 0xDFFF)
				return false;
			return CharUnicodeInfo.GetUnicodeCategory(codePoint) is not (UnicodeCategory.Control or UnicodeCategory.Format
				or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator
				or UnicodeCategory.ParagraphSeparator or UnicodeCategory.SpaceSeparator);
		}

		// Python's str.isspace() of one character.
		public static bool IsSpace(int codePoint) => codePoint is (>= 0x09 and <= 0x0D) or (>= 0x1C and <= 0x20) or 0x85 or 0xA0 or 0x1680
			or (>= 0x2000 and <= 0x200A) or 0x2028 or 0x2029 or 0x202F or 0x205F or 0x3000;

		// Python's str.strip(): whitespace off both ends.
		public static string Strip(string text)
		{
			int start = 0, end = text.Length;
			while (start < end && IsSpace(text[start]))
				start++;
			while (end > start && IsSpace(text[end - 1]))
				end--;
			return text[start..end];
		}

		// Python's str.split(): the words between runs of whitespace.
		public static List<string> SplitWhitespace(string text)
		{
			var words = new List<string>();
			var index = 0;
			while (index < text.Length)
			{
				while (index < text.Length && IsSpace(text[index]))
					index++;
				var start = index;
				while (index < text.Length && !IsSpace(text[index]))
					index++;
				if (index > start)
					words.Add(text[start..index]);
			}
			return words;
		}

		// Python's str.isdigit(): not empty, and every character a digit (0-9 in any script, and the superscripts).
		public static bool IsDigits(string text)
		{
			if (text.Length == 0)
				return false;
			for (var index = 0; index < text.Length; index++)
			{
				var (codePoint, units) = CodePointAt(text, index);
				if (codePoint is >= 0xD800 and <= 0xDFFF || CharUnicodeInfo.GetDigitValue(text, index) < 0)
					return false;
				index += units - 1;
			}
			return true;
		}

		public static string Lower(string text) => text.ToLowerInvariant();

		// The [start, end) a Python slice text[start:end] takes.
		public static (int Start, int End) SliceBounds(int length, int start, int end)
		{
			static int Bound(int length, int at) => at < 0 ? Math.Max(0, at + length) : Math.Min(at, length);
			var from = Bound(length, start);
			var to = Bound(length, end);
			return (from, Math.Max(from, to));
		}

		public static string Slice(string text, int start, int end)
		{
			var (from, to) = SliceBounds(text.Length, start, end);
			return text[from..to];
		}

		// bytes.rfind(b"\n", 0, end).
		public static int RFindNewline(byte[] data, int end)
		{
			var (_, to) = SliceBounds(data.Length, 0, end);
			return to > 0 ? Array.LastIndexOf(data, (byte)'\n', to - 1, to) : -1;
		}

		// The seconds of a timeout as Python's {:g} prints them.
		public static string Seconds(TimeSpan timeout) => timeout.TotalSeconds.ToString("G6", CultureInfo.InvariantCulture).ToLowerInvariant();

		public static int SaturatingInt(string digits) =>
			int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : int.MaxValue;

		// Bytes as Python's text=True read them: UTF-8, strict.
		public static string StrictUtf8(byte[] data) => new UTF8Encoding(false, true).GetString(data);

		public static string UniversalNewlines(string text) =>
			text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

		// Python's bytes.decode("utf-8", "surrogateescape"): each byte that isn't part of a UTF-8 character becomes U+DC80 + the byte.
		public static string SurrogateEscapeDecode(byte[] data)
		{
			var text = new StringBuilder(data.Length);
			var rest = data.AsSpan();
			while (!rest.IsEmpty)
			{
				if (Rune.DecodeFromUtf8(rest, out var rune, out var consumed) == System.Buffers.OperationStatus.Done)
				{
					text.Append(rune.ToString());
				}
				else
				{
					consumed = Math.Max(consumed, 1);
					for (var at = 0; at < consumed; at++)
						text.Append((char)(0xDC00 + rest[at]));
				}
				rest = rest[consumed..];
			}
			return text.ToString();
		}

		// Python's str.encode("utf-8", "surrogateescape").
		public static byte[] SurrogateEscapeEncode(string text)
		{
			var bytes = new List<byte>(text.Length);
			Span<byte> encoded = stackalloc byte[4];
			for (var index = 0; index < text.Length; index++)
			{
				var (codePoint, units) = CodePointAt(text, index);
				if (codePoint is >= 0xDC80 and <= 0xDCFF)
				{
					bytes.Add((byte)(codePoint - 0xDC00));
				}
				else if (codePoint is >= 0xD800 and <= 0xDFFF)
				{
					throw new EncoderFallbackException($"'utf-8' codec can't encode character '\\u{codePoint:x4}': surrogates not allowed");
				}
				else
				{
					var length = new Rune(codePoint).EncodeToUtf8(encoded);
					for (var at = 0; at < length; at++)
						bytes.Add(encoded[at]);
				}
				index += units - 1;
			}
			return [.. bytes];
		}
	}

	// The file system as Python's pathlib reads it.
	static class Files
	{
		// str(Path(path)): no empty or . parts, no trailing /.
		public static string Normalize(string path)
		{
			var parts = path.Split('/').Where(part => part.Length > 0 && part != ".").ToList();
			var root = path.StartsWith("//", StringComparison.Ordinal) && !path.StartsWith("///", StringComparison.Ordinal) ? "//"
				: path.StartsWith('/') ? "/" : "";
			var joined = root + string.Join("/", parts);
			return joined.Length > 0 ? joined : ".";
		}

		public static string Join(string folder, string name) => Normalize(folder + "/" + name);

		// Path.suffix as Python 3.12 reads it (the python3 CI ran check_gh_repo.py with): the last part from its last dot, but only when
		// that dot is neither the part's first character nor its last. So "x." and ".sh" have no suffix and "..sh" has .sh; 3.14 differs
		// on both ("." and "").
		public static string Suffix(string path)
		{
			var name = Normalize(path);
			name = name[(name.LastIndexOf('/') + 1)..];
			var dot = name.LastIndexOf('.');
			return dot > 0 && dot < name.Length - 1 ? name[dot..] : "";
		}

		public static bool IsSymlink(string path)
		{
			try
			{
				return new FileInfo(path).LinkTarget is not null;
			}
			catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
			{
				return false;
			}
		}

		// The path with every link followed, or null when that fails; .NET's File.Exists counts a dangling link as a file.
		static string? Real(string path)
		{
			try
			{
				return GhRepoChecker.ResolvePath(path);
			}
			catch (IOException)
			{
				return null;
			}
		}

		public static bool Exists(string path) => Real(path) is { } real && (File.Exists(real) || Directory.Exists(real));

		public static bool IsDir(string path) => Directory.Exists(path);

		public static bool IsFile(string path) => Real(path) is { } real && File.Exists(real) && !Directory.Exists(real);

		// Path.is_relative_to(root), for two resolved paths.
		public static bool IsRelativeTo(string path, string root) =>
			path == root || path.StartsWith(root.EndsWith('/') ? root : root + "/", StringComparison.Ordinal);

		public static string RelativeTo(string path, string root)
		{
			if (path == root)
				return ".";
			var prefix = root.EndsWith('/') ? root : root + "/";
			return path.StartsWith(prefix, StringComparison.Ordinal)
				? path[prefix.Length..]
				: throw new PathOutsideRootException($"'{path}' is not in the subpath of '{root}'");
		}

		// The names in a folder.
		public static List<string> Names(string folder)
		{
			try
			{
				return [.. Directory.EnumerateFileSystemEntries(folder, "*", new EnumerationOptions
				{
					AttributesToSkip = 0,
					IgnoreInaccessible = false,
					RecurseSubdirectories = false,
					ReturnSpecialDirectories = false,
					MatchType = MatchType.Simple,
					MatchCasing = MatchCasing.CaseSensitive,
				}).Select(entry => Path.GetFileName(entry))];
			}
			catch (Exception error) when (error is IOException or UnauthorizedAccessException)
			{
				throw new UnreadableFileException(folder, error);
			}
		}

		// Path(root).rglob("*"): every path under root, not through a symlinked folder, unreadable folders skipped.
		public static IEnumerable<string> Descendants(string root)
		{
			var folders = new Stack<string>();
			folders.Push(root);
			while (folders.Count > 0)
			{
				var folder = folders.Pop();
				List<string> names;
				try
				{
					names = Names(folder);
				}
				catch (UnreadableFileException)
				{
					continue;
				}
				foreach (var name in names)
				{
					var path = Join(folder, name);
					yield return path;
					if (!IsSymlink(path) && Directory.Exists(path))
						folders.Push(path);
				}
			}
		}

		// The first line of a file, up to max bytes: readline(max).
		public static byte[] FirstLine(string path, int max)
		{
			using var file = File.OpenRead(path);
			var line = new List<byte>(max);
			while (line.Count < max)
			{
				var next = file.ReadByte();
				if (next < 0)
					break;
				line.Add((byte)next);
				if (next == '\n')
					break;
			}
			return [.. line];
		}

		// Two names compared by code point, as Python compares strings.
		public static readonly IComparer<string> NameOrder = Comparer<string>.Create(CompareCodePoints);

		// Paths compared part by part, as Python sorts paths.
		public static readonly IComparer<string> PathOrder = Comparer<string>.Create((left, right) =>
		{
			var leftParts = left.Split('/');
			var rightParts = right.Split('/');
			for (var index = 0; index < Math.Min(leftParts.Length, rightParts.Length); index++)
			{
				var order = CompareCodePoints(leftParts[index], rightParts[index]);
				if (order != 0)
					return order;
			}
			return leftParts.Length.CompareTo(rightParts.Length);
		});

		static int CompareCodePoints(string? left, string? right)
		{
			if (left is null || right is null)
				return (left is null ? 0 : 1) - (right is null ? 0 : 1);
			var leftRunes = left.EnumerateRunes().GetEnumerator();
			var rightRunes = right.EnumerateRunes().GetEnumerator();
			while (true)
			{
				var leftMore = leftRunes.MoveNext();
				var rightMore = rightRunes.MoveNext();
				if (!leftMore || !rightMore)
					return (leftMore ? 1 : 0) - (rightMore ? 1 : 0);
				var order = leftRunes.Current.Value.CompareTo(rightRunes.Current.Value);
				if (order != 0)
					return order;
			}
		}
	}

	// The patterns, as the Python's: Search is re.search, Anchored re.match (at a position), Full re.fullmatch.
	sealed class Pattern(string pattern, RegexOptions options = RegexOptions.None)
	{
		public Regex Search { get; } = new(pattern, options | RegexOptions.CultureInvariant);
		public Regex Anchored { get; } = new(@"\G(?:" + pattern + ")", options | RegexOptions.CultureInvariant);
		public Regex Full { get; } = new(@"\G(?:" + pattern + @")\z", options | RegexOptions.CultureInvariant);
	}

	static class Patterns
	{
		// A value that's never empty: literal (quoted or bare, with no expansion), or ${NAME:?...}, which stops the script when NAME is empty.
		const string ValueText = """("[^"$` \t]+"|'[^' \t]+'|[^ \t`"'$;&|,()<>]+|"?\$\{[A-Za-z_][A-Za-z0-9_]*:\?[^}"'`]*\}"?)""";
		// gh or gh.exe as a word: not part of gh_, neigh or gh.executable, nor a folder in a path (~/.config/gh/hosts.yml), nor gh[ (#336):
		// a bracket expression stands for one more character, and a [ with no closing ] is literal, so the word is longer than gh either way.
		const string GhWord = @"gh(?:\.exe)?(?![A-Za-z0-9_.\[-]|/)";
		// A NAME=value word before a command, with the whitespace after it.
		const string AssignmentWordText = """[A-Za-z_][A-Za-z0-9_]*=(?:"[^"]*"|'[^']*'|\$\{[A-Za-z_][A-Za-z0-9_]*:\?[^}"'`]*\}|[^ \t"';&|()]*)[ \t]+""";
		// Python's \s in a str pattern.
		const string PythonSpace = @"[\t\n\x0b\x0c\r\x1c-\x20\x85\xa0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000]";

		public static readonly Pattern Value = new(ValueText);
		public static readonly Regex Exports = new("^export GH_REPO=" + ValueText + @"[ \t]*(;[ \t]*)?(#.*)?$", RegexOptions.CultureInvariant);
		public static readonly Regex Gh = new(@"(?<![A-Za-z0-9_.-])" + GhWord, RegexOptions.CultureInvariant);
		// A line that says its gh isn't a command to run (command -v gh, echo "needs gh"): # gh-repo: ok in a script, <!-- gh-repo: ok -->
		// in a skill.
		public static readonly Regex OptOut = new(@"(#|<!--)[ \t]*gh-repo:[ \t]*ok(?![A-Za-z0-9_-])", RegexOptions.CultureInvariant);
		// Its subcommand, written out.
		public static readonly Pattern Subcommand = new(@"[ \t]+(?=[a-z-])");
		// A backslash continuation, or a word gh's subcommand could come from.
		public static readonly Pattern Hidden = new("""[ \t]*(\\$|["'`$])""");
		// A redirection, with its target: 2>/dev/null, >"$log", &>/dev/null, <<EOF.
		public static readonly Pattern Redirection = new(@"[ \t]*[0-9]*(&>>?|>>|>&|>\||<<<|<<-?|<&|<>|>|<)[ \t]*[^ \t;&|()]*");
		// What ends a command after a bare gh.
		public static readonly Pattern Ends = new(@"[ \t]*([;&|)`]|$)");
		// A bare gh whose line ends in || or &&: a lookup (command -v gh ||) that goes on to its own next command.
		public static readonly Pattern LookupList = new(@"[ \t]*(\|\||&&)[ \t]*");
		public static readonly Pattern AssignmentWord = new(AssignmentWordText);
		// Right after a gh (#336): one expansion ($name, or ${...} with no quote, brace, backtick, $, backslash or @ inside it: "${a[@]}",
		// "${@}" and "${!p@}" give several words even in quotes, so an empty first one leaves gh), then a literal
		// character of a longer word, straight after it or after the double quote closes and a quote opens again ("gh${p}_", "gh$p"x,
		// "gh${p}""_"). The group is atomic, so $p_ is never read as $p and _. InDoubleQuotes decides whether the gh is in a double-quoted word.
		public static readonly Pattern GluedExpansion = new("""(?>\$[A-Za-z_][A-Za-z0-9_]*|\$\{[^{}"'`$\\@]*\})"?["']?[A-Za-z0-9_.-]""");
		// A word in a command's text before a gh that runs a string as code (eval, a shell, a wrapper that starts one, trap, source or
		// ., an -c option), so a gh inside a quoted argument there is parsed again and can be a command (#336). Read anywhere in the
		// text, quoted or not, which only refuses more.
		public static readonly Regex RunsAString = new(
				@"(?<![A-Za-z0-9_.-])(?:eval|trap|source|exec|command|builtin|xargs|parallel|watch|env|sudo|doas|su|runuser|pkexec|ssh|nohup|timeout|nice|time|script|busybox|bash|sh|dash|zsh|ksh|mksh|fish)(?![A-Za-z0-9_.-])" +
				@"|(?:^|[ \t;&|(])\.[ \t]|(?:^|[ \t])-[A-Za-z]*c[A-Za-z]*(?=[ \t])",
				RegexOptions.CultureInvariant);
		// The run of such words right before gh.
		public static readonly Pattern Prefix = new(@"(?<![A-Za-z0-9_])(?:" + AssignmentWordText + @")+$");
		public static readonly Regex Assignment = new(@"(?<![A-Za-z0-9_])GH_REPO=", RegexOptions.CultureInvariant);
		public static readonly Pattern PrefixOfGh = new("GH_REPO=" + ValueText + @"[ \t]+(?:" + AssignmentWordText + ")*" + GhWord);
		public static readonly Regex Unset = new(@"(?<![A-Za-z0-9_])unset[ \t][^;&|]*(?<![A-Za-z0-9_])GH_REPO(?![A-Za-z0-9_])", RegexOptions.CultureInvariant);
		public static readonly Pattern Repo = new(@"repo([^A-Za-z0-9_-]|$)");
		public static readonly Pattern NamesItsOwn = new(@"repo[ \t]+(list|create|clone|gitignore|license)\b");
		public static readonly Pattern ReadsGhRepo = new(@"repo[ \t]+(rename|deploy-key|autolink)\b");
		// gh repo <subcommand>, then a value that isn't a flag: its repository when it's owner/repo or ${NAME:?}.
		public static readonly Pattern Named = new(@"repo[ \t]+[a-z-]+[ \t]+(?!-)" + ValueText);
		// A program that runs a command without the caller's GH_REPO (sudo resets the environment, ssh and su start a new one).
		public static readonly Regex Wrapper = new(@"(?<![A-Za-z0-9_.-])(sudo|doas|su|runuser|pkexec|ssh)(?![A-Za-z0-9_.-])", RegexOptions.CultureInvariant);
		public static readonly Regex Env = new(@"(?<![A-Za-z0-9_.-])env(?![A-Za-z0-9_.-])", RegexOptions.CultureInvariant);
		public static readonly Pattern EnvAssignment = new("[A-Za-z_][A-Za-z0-9_]*=");
		// An if condition that never holds, and one that always does.
		public static readonly Pattern Never = new(@"(false|! *true|\[ +0 +-ne +0 +\]|\[ +1 +-eq +0 +\])$");
		public static readonly Pattern Always = new(@"(true|:)$");
		public static readonly Pattern ShfmtRelease = new(@"v3\.(0|[1-9][0-9]*)\.[0-9]+");
		// shfmt's <line>:<col>: <message> for a syntax error.
		public static readonly Pattern SyntaxError = new("(?:<standard input>:)?([0-9]+):[0-9]+: ");
		public static readonly Regex CommentLine = new(@"\G[ \t]*#", RegexOptions.CultureInvariant);

		// A Markdown fence: three or more backticks or tildes (a backtick fence's info string has no backtick, or it's an inline span), then
		// the rest of the line.
		public static readonly Pattern Fence = new(@"[ \t]*(`{3,}|~{3,})(.*)$");
		// What can come before a fence on its line: blockquote markers and list markers, in any order.
		public static readonly Pattern Container = new(@"(?:[ \t]*(?:>|(?:[-*+]|[0-9]{1,9}[.)])(?=[ \t])))+");
		// What a fence's first line says when it's the shell: #!/bin/sh, #!/usr/bin/env bash. Read from bytes, one char per byte.
		public static readonly Regex Shebang = new(@"\G#![ \t]*([^ \t\n\r\x0b\x0c]*/)?(env[ \t]+(-[^ \t\n\r\x0b\x0c]+[ \t]+)*)?(ba)?sh([ \t]|$)", RegexOptions.CultureInvariant);
		// A skill's gh command is told by a flag on its own line, unless it's gh api or gh repo.
		public static readonly Regex Flag = new(@"(^|[ \t])(--repo[ \t]+|--repo=|-R[ \t]+)" + ValueText, RegexOptions.CultureInvariant);
		// What ends the words that belong to one gh command on a line.
		public static readonly Regex CommandEnd = new(@";|&&|\|\|", RegexOptions.CultureInvariant);
		public static readonly Pattern HasNoFlag = new(@"(api|repo)([^A-Za-z0-9_-]|$)");
		// An indented code block's line: four spaces or a tab. A list item's marker line, which its indented lines belong to.
		public static readonly Pattern Indented = new(@" {4}|\t");
		public static readonly Pattern ListItem = new(@"[ \t]{0,3}(?:[-*+]|[0-9]{1,9}[.)])(?:[ \t]|$)");
		// A <pre> block opens at the start of a line (not <prefix>) and ends at the line with </pre>; <code> is one line's span.
		public static readonly Pattern PreOpen = new(@"[ \t]*<pre(?=[ \t>/]|$)", RegexOptions.IgnoreCase);
		public static readonly Regex PreClose = new(@"</pre" + PythonSpace + "*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		public static readonly Regex CodeElement = new(@"<code(?:[ \t][^>]*)?>(.*?)</code" + PythonSpace + "*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		public static readonly Regex HtmlTag = new(@"</?[A-Za-z][^>]*>", RegexOptions.CultureInvariant);
	}
}
