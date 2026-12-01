// The test projects under tests/ as the CI test matrix: discover_tests.cs's logic. The contract is discover_tests.cs's header.
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Baseline;

// One test project's matrix entry, its fields in the order the matrix's JSON gives them.
sealed record MatrixEntry(string ProjectPath, string TestName, string TestId, bool BuildBeforeTest, bool NoBuild, bool RequiresPlaywright, string Verbosity,
		bool UsesTestEnv = false);

static class DiscoverTests
{
	// The usage line, in argparse's form, the options in its order.
	const string Usage = "[-h] [--root ROOT] (--output OUTPUT | --list)";

	// An Import of the next Directory.Build.props up, such as
	// $([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../')).
	static readonly Regex ImportsParentProps = new(@"<Import\b[^>]*Directory\.Build\.props", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	static readonly Regex NameMethod = new(@"\A(!?)\$\(MSBuildProjectName\.(Contains|StartsWith|EndsWith)\('([^']*)'\)\)\z", RegexOptions.CultureInvariant);
	static readonly Regex NameComparison = new(@"\A'\$\(MSBuildProjectName\)'\s*(==|!=)\s*'([^']*)'\z", RegexOptions.CultureInvariant);

	// Whether an MSBuild Condition holds for project name, or null for a shape this doesn't evaluate.
	public static bool? ConditionHolds(string condition, string name)
	{
		condition = Py.Strip(condition);
		if (NameMethod.Match(condition) is { Success: true } method)
		{
			var text = method.Groups[3].Value;
			var holds = method.Groups[2].Value switch
			{
				"Contains" => name.Contains(text, StringComparison.Ordinal),
				"StartsWith" => name.StartsWith(text, StringComparison.Ordinal),
				_ => name.EndsWith(text, StringComparison.Ordinal),
			};
			return holds != (method.Groups[1].Value == "!");
		}
		// MSBuild's == and != compare strings case-insensitively.
		if (NameComparison.Match(condition) is { Success: true } comparison)
			return (Py.Lower(name) == Py.Lower(comparison.Groups[2].Value)) == (comparison.Groups[1].Value == "==");
		return null;
	}

	// The element's tag without its namespace, lowercased: MSBuild property names ignore case.
	static string LocalName(XElement element) => Py.Lower(element.Name.LocalName);

	// ElementTree's element.text: the character data before the element's first child, the comments and processing instructions in it
	// dropped, as its parser drops them.
	static string Text(XElement element) =>
			string.Concat(element.Nodes().TakeWhile(node => node is not XElement).OfType<XText>().Select(text => text.Value));

	// The property that opts a project in to the TEST_ENV secret (#118). Unlike IsTestProject, it fails closed on a Condition this can't
	// evaluate, since counting one as holding would hand the secret to every project under it.
	const string UsesTestEnvProperty = "UsesTestEnv";

	// Whether a Condition of a shape ConditionHolds reads may hold for MSBuild where ConditionHolds says it doesn't, or the other way round.
	// For UsesTestEnv such a Condition counts as one this can't evaluate. ConditionHolds compares text ordinally, and MSBuild doesn't always:
	// - An operand holding any '$', '@' or '%' isn't literal text to MSBuild: a property reference ('$(ExcludedProject)'), an item or
	//   metadata reference ('@(Excluded)', '%(Excluded.Identity)', which MSBuild rejects there) or a %XX escape ('Excl%75ded', which MSBuild
	//   reads as 'Excluded'), so '$(MSBuildProjectName)' != 'Excl%75ded' would hold for every project, the excluded one too (#127).
	// - An operand or project name holding a character outside printable ASCII: StartsWith and EndsWith compare by culture, which skips a
	//   soft hyphen (U+00AD) or a zero-width joiner and weighs a combining accent, and == folds case ordinally, where ConditionHolds
	//   lowercases as Python does (the Kelvin sign U+212A lowercases to 'k') (#132).
	// - A StartsWith or EndsWith that some culture answers otherwise, even in ASCII: Danish reads 'Aa' as one letter, so 'Aardvark.Tests'
	//   doesn't start with 'A' there. MSBuild uses the culture it runs under, so every culture this knows must agree with the ordinal answer.
	//   Contains is ordinal in MSBuild too.
	// - An == or != whose operand reads as a number or a boolean: MSBuild compares two numbers as numbers ('1.0' == '1') and two booleans
	//   as booleans ('On' == 'yes').
	static bool CannotEvaluateExactly(string condition, string name)
	{
		condition = Py.Strip(condition);
		if (NameMethod.Match(condition) is { Success: true } method)
		{
			var (function, text) = (method.Groups[2].Value, method.Groups[3].Value);
			return !Literal(text) || !PrintableAscii(name)
					|| function != "Contains" && CultureMayDiffer(name, text, function == "StartsWith", Collations.Value);
		}
		if (NameComparison.Match(condition) is { Success: true } comparison)
		{
			var text = comparison.Groups[2].Value;
			return !Literal(text) || !PrintableAscii(name) || ReadsAsNumberOrBoolean(text);
		}
		return false;
	}

	static bool PrintableAscii(string text) => !text.AsSpan().ContainsAnyExceptInRange(' ', '~');

	// Text MSBuild reads literally and compares as ConditionHolds does: printable ASCII with no '$', '@' or '%'.
	static bool Literal(string text) => PrintableAscii(text) && text.AsSpan().IndexOfAny('$', '@', '%') < 0;

	// Every culture .NET knows but the invariant one. In .NET's invariant globalization mode that is none.
	static readonly Lazy<CompareInfo[]> Collations = new(() =>
			[.. CultureInfo.GetCultures(CultureTypes.AllCultures).Where(culture => culture.Name != "").Select(culture => culture.CompareInfo)]);

	// Whether some culture in collations answers name.StartsWith(text) (prefix) or name.EndsWith(text) otherwise than the ordinal
	// comparison does. With no cultures to ask, that's unknown, so true.
	internal static bool CultureMayDiffer(string name, string text, bool prefix, IReadOnlyCollection<CompareInfo> collations)
	{
		if (collations.Count == 0)
			return true;
		var ordinal = prefix ? name.StartsWith(text, StringComparison.Ordinal) : name.EndsWith(text, StringComparison.Ordinal);
		return collations.Any(collation =>
				(prefix ? collation.IsPrefix(name, text, CompareOptions.None) : collation.IsSuffix(name, text, CompareOptions.None)) != ordinal);
	}

	static readonly string[] Booleans = ["true", "false", "on", "off", "yes", "no"];

	// Whether MSBuild might read text as a number (decimal, or hex with 0x) or a boolean (true, on, yes, false, off, no, each optionally
	// negated with !, in any case). Broader than MSBuild's own test, so a near miss counts too.
	static bool ReadsAsNumberOrBoolean(string text)
	{
		var trimmed = text.Trim();
		var unsigned = trimmed.TrimStart('+', '-');
		return double.TryParse(trimmed, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _)
				|| unsigned.Length > 2 && unsigned[0] == '0' && unsigned[1] is 'x' or 'X' && !unsigned.AsSpan(2).ContainsAnyExcept("0123456789abcdefABCDEF")
				|| Booleans.Contains(trimmed.TrimStart('!'), StringComparer.OrdinalIgnoreCase);
	}

	// Whether element's Condition, if any, holds for project name on IsTestProject. One this can't evaluate counts as holding, logged as a
	// notice.
	static bool Applies(XElement element, string name, string property, string path, TextWriter log)
	{
		if (element.Attribute("Condition")?.Value is not { } condition)
			return true;
		if (ConditionHolds(condition, name) is { } holds)
			return holds;
		Script.Write(log, $"::notice::{name}: can't evaluate Condition \"{condition}\" on {property} in {path}; counting it as holding\n");
		return true;
	}

	// Whether element's Condition, if any, holds for project name on UsesTestEnv: null when this can't evaluate it exactly, as when
	// ConditionHolds can't read it or MSBuild might read it otherwise (CannotEvaluateExactly).
	static bool? HoldsExactly(XElement element, string name) =>
			element.Attribute("Condition")?.Value is not { } condition ? true
			: CannotEvaluateExactly(condition, name) ? null
			: ConditionHolds(condition, name);

	// The value text holds as MSBuild reads a boolean: true or false in any ASCII case, compared as OrdinalIgnoreCase does, or null for any
	// other text. MSBuild keeps the whitespace around a property's value, so ' true ' is neither.
	static bool? ExactBoolean(string text) =>
			!PrintableAscii(text) ? null
			: string.Equals(text, "true", StringComparison.OrdinalIgnoreCase) ? true
			: string.Equals(text, "false", StringComparison.OrdinalIgnoreCase) ? false
			: null;

	// A file's text as UTF-8, a byte that isn't UTF-8 read as U+FFFD, and with sig a leading byte order mark dropped (Python's utf-8-sig).
	static string ReadText(string path, bool sig = false)
	{
		var bytes = File.ReadAllBytes(path).AsSpan();
		if (sig && bytes.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]))
			bytes = bytes[3..];
		return new UTF8Encoding(false, false).GetString(bytes);
	}

	// The IsTestProject value a file sets for project name (its last one that applies), or null if it sets none.
	public static bool? DeclaredIsTestProject(string path, string name, TextWriter log) => Declared(path, name, "IsTestProject", log).Value;

	// The true or false value a file sets for project name in the boolean property (its last one that applies), or null if it sets none,
	// and, for UsesTestEnv, whether a declaration of it may apply under a Condition this can't evaluate exactly, or sets a value that isn't
	// exactly true or false (Unevaluable). MSBuild may apply the first, and reads the second as something other than true, such as an empty
	// opt-out (<UsesTestEnv></UsesTestEnv>, $(NoSecret)), so either makes UsesTestEnv false wherever it sits, logged as a warning: skipping
	// it would leave an earlier or inherited true in effect (#132). One whose group's or own Condition exactly doesn't hold can't apply.
	// IsTestProject reads only a true or false value, trimmed, in any case, and skips any other.
	static (bool? Value, bool Unevaluable) Declared(string path, string name, string property, TextWriter log)
	{
		var tag = Py.Lower(property);
		var project = XElement.Parse(ReadText(path, sig: true), LoadOptions.PreserveWhitespace);
		bool? value = null;
		var unevaluable = false;
		foreach (var group in project.Elements())
		{
			if (LocalName(group) != "propertygroup")
				continue;
			foreach (var element in group.Elements())
			{
				if (LocalName(element) != tag)
					continue;
				if (property != UsesTestEnvProperty)
				{
					var text = Py.Lower(Py.Strip(Text(element)));
					if (text is ("true" or "false") && Applies(group, name, property, path, log) && Applies(element, name, property, path, log))
						value = text == "true";
					continue;
				}
				var (groupHolds, holds) = (HoldsExactly(group, name), HoldsExactly(element, name));
				if (groupHolds == false || holds == false)
					continue;
				if (groupHolds is null || holds is null)
				{
					unevaluable = true;
					foreach (var (conditioned, held) in new[] { (group, groupHolds), (element, holds) })
						if (held is null)
							Script.Write(log, $"::warning::{name}: can't evaluate Condition \"{conditioned.Attribute("Condition")!.Value}\" on {property} "
									+ $"in {path}; counting {property} as false\n");
					continue;
				}
				if (ExactBoolean(Text(element)) is not { } exact)
				{
					unevaluable = true;
					Script.Write(log, $"::warning::{name}: can't read the value of {property} in {path} as true or false; counting {property} as false\n");
					continue;
				}
				value = exact;
			}
		}
		return (value, unevaluable);
	}

	// The nearest Directory.Build.props in folder or above it, up to root, or null.
	static string? NearestProps(string folder, string root)
	{
		while (true)
		{
			var props = Path.Join(folder, "Directory.Build.props");
			if (File.Exists(props))
				return props;
			if (folder == root || Path.GetDirectoryName(folder) is not { } parent)
				return null;
			folder = parent;
		}
	}

	// pathlib's .stem of a name ending in .csproj: the name without it, or the whole name when that is all it is.
	static string Stem(string name) => name == ".csproj" ? name : name[..^".csproj".Length];

	// Whether IsTestProject resolves to true for this project, as discover_tests.cs's header describes.
	public static bool IsTestProject(string csproj, string root, TextWriter log) => Resolves(csproj, root, "IsTestProject", log);

	// Whether the boolean property resolves to true for this project: the .csproj's own value, then the nearest Directory.Build.props and
	// the ones it imports, as discover_tests.cs's header describes for IsTestProject. Unset anywhere, it's false. UsesTestEnv reads every
	// file the project inherits, past the one whose value wins, and is false when any holds a declaration it can't evaluate exactly.
	static bool Resolves(string csproj, string root, string property, TextWriter log)
	{
		var name = Stem(Path.GetFileName(csproj));
		bool? value = null;
		var unevaluable = false;
		foreach (var file in Inherited(csproj, root))
		{
			var declared = Declared(file, name, property, log);
			value ??= declared.Value;
			unevaluable |= declared.Unevaluable;
			if (value is not null && property != UsesTestEnvProperty)
				break;
		}
		return value == true && !unevaluable;
	}

	// The .csproj, then the nearest Directory.Build.props above it and each one it imports in turn, up to root.
	static IEnumerable<string> Inherited(string csproj, string root)
	{
		yield return csproj;
		var props = NearestProps(Path.GetDirectoryName(csproj)!, root);
		while (props is not null)
		{
			yield return props;
			var folder = Path.GetDirectoryName(props)!;
			if (folder == root || !ImportsParentProps.IsMatch(ReadText(props)))
				yield break;
			props = NearestProps(Path.GetDirectoryName(folder) ?? folder, root);
		}
	}

	// The matrix entry for one test project. UsesTestEnv is the project's opt-in to the TEST_ENV secret (#118).
	public static MatrixEntry Entry(string csproj, string root, TextWriter log)
	{
		var folder = Path.GetFileName(Path.GetDirectoryName(csproj)!);
		var lowered = Py.Lower(folder);
		var isE2e = lowered.Contains("e2e", StringComparison.Ordinal);
		var usesPlaywright = ReadText(csproj).Contains("Microsoft.Playwright", StringComparison.Ordinal);
		// Playwright projects must be built before browsers can be installed.
		var prebuild = isE2e || usesPlaywright;
		return new MatrixEntry(csproj[(root.EndsWith('/') ? root.Length : root.Length + 1)..], folder,
				lowered.Replace('.', '-').Replace('_', '-'), prebuild, prebuild, usesPlaywright, isE2e ? "normal" : "minimal",
				Resolves(csproj, root, UsesTestEnvProperty, log));
	}

	// pathlib's folder.glob("**/*.csproj"): every entry whose name ends in .csproj in folder and each folder under it, a symlink to a
	// folder searched in as a name but never descended into, and a folder that can't be listed skipped.
	static IEnumerable<string> Csprojs(string folder)
	{
		FileSystemInfo[] entries;
		try
		{
			entries = new DirectoryInfo(folder).GetFileSystemInfos();
		}
		catch (Exception error) when (error is IOException or UnauthorizedAccessException)
		{
			yield break;
		}
		foreach (var entry in entries)
		{
			if (entry.Name.EndsWith(".csproj", StringComparison.Ordinal))
				yield return Path.Join(folder, entry.Name);
		}
		foreach (var entry in entries)
		{
			if (entry is DirectoryInfo && entry.LinkTarget is null)
			{
				foreach (var csproj in Csprojs(Path.Join(folder, entry.Name)))
					yield return csproj;
			}
		}
	}

	// (every .csproj under tests/, the matrix entries of the test projects among them), the projects in pathlib's sorted order.
	public static (List<string> Projects, List<MatrixEntry> Entries) Discover(string root, TextWriter log)
	{
		root = PyPath.Resolve(root);
		var tests = Path.Join(root, "tests");
		List<string> projects = Directory.Exists(tests) ? [.. Csprojs(tests).Order(PyPath.Order)] : [];
		return (projects, [.. projects.Where(csproj => IsTestProject(csproj, root, log)).Select(csproj => Entry(csproj, root, log))]);
	}

	// json.dumps({"include": entries}): its ", " and ": " separators, and every character outside printable ASCII escaped as \uXXXX.
	public static string Matrix(IEnumerable<MatrixEntry> entries)
	{
		static string Str(string text)
		{
			var json = new StringBuilder("\"");
			foreach (var c in text)
			{
				json.Append(c switch
				{
					'"' => "\\\"",
					'\\' => @"\\",
					'\n' => @"\n",
					'\r' => @"\r",
					'\t' => @"\t",
					'\b' => @"\b",
					'\f' => @"\f",
					>= ' ' and <= '~' => c.ToString(),
					_ => $@"\u{((int)c).ToString("x4", CultureInfo.InvariantCulture)}",
				});
			}
			return json.Append('"').ToString();
		}
		static string Bool(bool value) => value ? "true" : "false";
		var items = entries.Select(entry => $"{{\"project_path\": {Str(entry.ProjectPath)}, \"test_name\": {Str(entry.TestName)}, \"test_id\": {Str(entry.TestId)}, " +
				$"\"build_before_test\": {Bool(entry.BuildBeforeTest)}, \"no_build\": {Bool(entry.NoBuild)}, \"requires_playwright\": {Bool(entry.RequiresPlaywright)}, " +
				$"\"verbosity\": {Str(entry.Verbosity)}, \"uses_test_env\": {Bool(entry.UsesTestEnv)}}}");
		return $"{{\"include\": [{string.Join(", ", items)}]}}";
	}

	// The script.
	public static int Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr)
	{
		var parser = new Arguments("discover_tests.cs", Usage, "List the test projects under tests/ as the CI test matrix.")
				.Option("--root", "the repo root")
				.Option("--output", "the file to append matrix and has_tests to")
				.Flag("--list", "print each test project's path, one per line")
				.OneOf("--output", "--list");
		if (parser.Parse(args, stdout, stderr) is int exit)
			return exit;
		// pathlib reads an empty path as the current folder.
		var root = parser.Value("--root", ".") is { Length: > 0 } given ? given : ".";
		const string NoneMarked = "projects under tests/ resolves IsTestProject to true. Set it in each test .csproj or in a Directory.Build.props above them.";

		if (parser.Has("--list"))
		{
			// Only the paths go to stdout, so the gate can read them; messages go to stderr.
			var (all, found) = Discover(root, stderr);
			if (all.Count > 0 && found.Count == 0)
			{
				Script.Write(stderr, $"None of the {all.Count} {NoneMarked}\n");
				return 1;
			}
			foreach (var entry in found)
				Script.Write(stdout, $"{entry.ProjectPath}\n");
			return 0;
		}

		var (projects, entries) = Discover(root, stdout);
		if (projects.Count > 0 && entries.Count == 0)
		{
			Script.Write(stdout, $"::error::None of the {projects.Count} {NoneMarked}\n");
			return 1;
		}
		// No entries is expected while the repo is being bootstrapped.
		Script.Write(stdout, entries.Count > 0 ? $"::notice::Discovered {entries.Count} test projects under tests/\n" : "::warning::No test projects found under tests/ — skipping tests.\n");

		// The matrix is one line, so it can't end the heredoc early.
		File.AppendAllText(parser.Value("--output", ""), $"matrix<<EOF\n{Matrix(entries)}\nEOF\nhas_tests={(entries.Count > 0 ? "true" : "false")}\n");
		return 0;
	}
}
