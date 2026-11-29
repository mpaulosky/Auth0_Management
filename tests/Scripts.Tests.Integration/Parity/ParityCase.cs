using System.Text;
using System.Text.RegularExpressions;

namespace Scripts.Tests.Integration.Parity;

// One recorded case of a script's command line, a folder under .github/scripts/parity/<script>/ (see Repo.Cases):
//
//   args             the arguments, one per line, taken verbatim (a blank line is an empty argument; an empty or missing file: none)
//   gh/              the fixtures FakeGh/gh answers the script's gh calls from (an empty .gitkeep when there are none)
//   expected.stdout  stdout, byte for byte
//   expected.code    the exit code
//   expected.stderr  one pattern per stderr line (see StderrPatterns)
//   expected.calls   the fake gh's log of the calls made, in order
//
// and, when the script reads more than its arguments and gh, any of:
//
//   stdin            stdin, byte for byte (missing: empty)
//   env              NAME=value lines set for the run (a blank line is ignored)
//   env.d/           a file per variable, named for it, whose bytes are its value, set after env's
//   tree/            files copied into the folder the script runs from (missing: it starts empty)
//   setup.sh         a bash script run in that folder first, to build what a file can't hold (a git repo with a local origin)
//   expected.tree/   the folder afterwards, every file byte for byte and every symlink by its target (a .git anywhere is left out);
//                    missing: the run must leave nothing in it but a .git
//   expected.setup.sh  a bash script run in a copy of expected.tree/ (or an empty folder) before the comparison, to build what a
//                    file there can't hold, as setup.sh does for tree/
//
// A path some checkouts can't hold (a ':', '?', '"', '\' or tab in a name, two names that differ only in case, or one over 260
// characters) is checked in under a plain name and renamed by setup.sh and expected.setup.sh, so the repo checks out everywhere.
//
// A case's files are compared byte for byte, so parity/.gitattributes and parity/.editorconfig keep git and editors from converting them.
sealed partial class ParityCase
{
	public string Script { get; }
	public string Name { get; }
	public string Dir { get; }

	ParityCase(string script, string name)
	{
		Script = script;
		Name = name;
		Dir = Repo.Cases(script, name);
	}

	public string Path(string file) => System.IO.Path.Combine(Dir, file);

	public bool Has(string file) => File.Exists(Path(file)) || Directory.Exists(Path(file));

	// Every case of a script, in order.
	public static IEnumerable<string> Names(string script) =>
		Directory.EnumerateDirectories(Repo.Cases(script)).Select(System.IO.Path.GetFileName).Order(StringComparer.Ordinal)!;

	// A case, its files checked first: a missing or malformed one is a broken case, not a difference in the script.
	public static ParityCase Load(string script, string name)
	{
		var found = new ParityCase(script, name);
		found.Check();
		return found;
	}

	public IReadOnlyList<string> Args => ReadLines("args");

	public int ExpectedCode => int.Parse(File.ReadAllText(Path("expected.code")).Trim(), System.Globalization.CultureInfo.InvariantCulture);

	public IReadOnlyList<string> ExpectedStderr => ReadLines("expected.stderr");

	public byte[] Stdin => File.Exists(Path("stdin")) ? File.ReadAllBytes(Path("stdin")) : [];

	// env's lines, then env.d's files, in that order, so a file overrides a line of the same name.
	public IEnumerable<KeyValuePair<string, string>> Environment()
	{
		foreach (var line in ReadLines("env").Where(line => line.Length > 0))
		{
			var equals = line.IndexOf('=', StringComparison.Ordinal);
			yield return new(line[..equals], line[(equals + 1)..]);
		}
		if (Directory.Exists(Path("env.d")))
		{
			foreach (var file in Directory.EnumerateFiles(Path("env.d")).Order(StringComparer.Ordinal))
				yield return new(System.IO.Path.GetFileName(file), new UTF8Encoding(false, true).GetString(File.ReadAllBytes(file)));
		}
	}

	// A file's lines as bash's mapfile reads them; a missing or empty file has none.
	List<string> ReadLines(string file) =>
		File.Exists(Path(file)) && new FileInfo(Path(file)).Length > 0 ? StderrPatterns.Lines(File.ReadAllText(Path(file))) : [];

	[GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$")]
	private static partial Regex VariableName();

	[GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*=")]
	private static partial Regex Assignment();

	void Check()
	{
		void Fail(string why) => throw new InvalidDataException($"{Script}/{Name}: {why}");

		if (!Directory.Exists(Path("gh")))
			Fail("has no gh/ folder");
		foreach (var file in new[] { "expected.stdout", "expected.code", "expected.calls", "expected.stderr" })
		{
			if (!File.Exists(Path(file)))
				Fail($"has no {file}");
		}
		foreach (var file in new[] { "args", "env" }.Concat(Directory.EnumerateFiles(Dir, "expected.*").Select(System.IO.Path.GetFileName)))
		{
			if (file != "expected.stdout" && File.Exists(Path(file!)) && File.ReadAllBytes(Path(file!)).Contains((byte)'\r'))
				Fail($"{file} holds a carriage return");
		}
		foreach (var folder in new[] { "tree", "expected.tree", "env.d" })
		{
			if (File.Exists(Path(folder)))
				Fail($"{folder} is not a folder");
		}
		if (!int.TryParse(File.ReadAllText(Path("expected.code")).Trim(), out _))
			Fail("expected.code is not an exit code");
		foreach (var line in ReadLines("env").Where(line => line.Length > 0))
		{
			if (!Assignment().IsMatch(line))
				Fail($"env line is not NAME=value: {line}");
		}
		if (Directory.Exists(Path("env.d")))
		{
			foreach (var file in Directory.EnumerateFileSystemEntries(Path("env.d")))
			{
				if (!VariableName().IsMatch(System.IO.Path.GetFileName(file)))
					Fail($"env.d/{System.IO.Path.GetFileName(file)} is not named for a variable");
				if (!File.Exists(file) || new FileInfo(file).LinkTarget is not null)
					Fail($"env.d/{System.IO.Path.GetFileName(file)} is not a file");
				if (File.ReadAllBytes(file).Contains((byte)0))
					Fail($"env.d/{System.IO.Path.GetFileName(file)} holds a NUL byte, which no variable can hold");
			}
		}
		var n = 0;
		foreach (var pattern in ExpectedStderr)
		{
			n++;
			if (pattern.Length == 0)
				Fail($"expected.stderr line {n} is blank (it would match any line)");
			if (pattern == StderrPatterns.AnyLines)
				continue;
			try
			{
				_ = new Regex(pattern, RegexOptions.CultureInvariant);
			}
			catch (ArgumentException error)
			{
				Fail($"expected.stderr line {n} is not a valid pattern: {pattern} ({error.Message})");
			}
		}
	}
}
