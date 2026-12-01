// The test projects under tests/ as the CI test matrix: discover_tests.cs's logic. The contract is discover_tests.cs's header.
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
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

	// Whether element's Condition, if any, holds for project name on IsTestProject. One this can't evaluate counts as holding, logged as a
	// notice.
	static bool Applies(XElement element, string name, string path, TextWriter log)
	{
		if (element.Attribute("Condition")?.Value is not { } condition)
			return true;
		if (ConditionHolds(condition, name) is { } holds)
			return holds;
		Script.Write(log, $"::notice::{name}: can't evaluate Condition \"{condition}\" on IsTestProject in {path}; counting it as holding\n");
		return true;
	}

	// A file's text as UTF-8, a byte that isn't UTF-8 read as U+FFFD, and with sig a leading byte order mark dropped (Python's utf-8-sig).
	static string ReadText(string path, bool sig = false)
	{
		var bytes = File.ReadAllBytes(path).AsSpan();
		if (sig && bytes.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]))
			bytes = bytes[3..];
		return new UTF8Encoding(false, false).GetString(bytes);
	}

	// A project file's root element.
	static XElement Load(string path) => XElement.Parse(ReadText(path, sig: true), LoadOptions.PreserveWhitespace);

	// The IsTestProject value a file sets for project name (its last one that applies), or null if it sets none. A value is read trimmed,
	// in any case, and one other than true or false is skipped.
	public static bool? DeclaredIsTestProject(string path, string name, TextWriter log)
	{
		bool? value = null;
		foreach (var group in Load(path).Elements())
		{
			if (LocalName(group) != "propertygroup")
				continue;
			foreach (var element in group.Elements())
			{
				var text = Py.Lower(Py.Strip(Text(element)));
				if (LocalName(element) != "istestproject" || text is not ("true" or "false"))
					continue;
				if (Applies(group, name, path, log) && Applies(element, name, path, log))
					value = text == "true";
			}
		}
		return value;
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

	// Whether IsTestProject resolves to true for this project, as discover_tests.cs's header describes: the .csproj's own value, then the
	// nearest Directory.Build.props and the ones it imports. Unset anywhere, it's false.
	public static bool IsTestProject(string csproj, string root, TextWriter log)
	{
		var name = Stem(Path.GetFileName(csproj));
		if (DeclaredIsTestProject(csproj, name, log) is { } own)
			return own;
		var props = NearestProps(Path.GetDirectoryName(csproj)!, root);
		while (props is not null)
		{
			if (DeclaredIsTestProject(props, name, log) is { } value)
				return value;
			var folder = Path.GetDirectoryName(props)!;
			if (folder == root || !ImportsParentProps.IsMatch(ReadText(props)))
				return false;
			props = NearestProps(Path.GetDirectoryName(folder) ?? folder, root);
		}
		return false;
	}

	// The property that opts a project in to the TEST_ENV secret (#118), as LocalName gives it.
	const string UsesTestEnvTag = "usestestenv";

	// The files beside a project's .csproj that MSBuild may read UsesTestEnv from: these in its folder and each one above it, up to root.
	static readonly string[] BuildFiles = ["Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props"];

	// An Import of the next Directory.Build.props or .targets up, which UsesTestEnv's check reads anyway, as each one up to root.
	static readonly Regex ImportsNextFileUp =
			new(@"\A\s*\$\(\[MSBuild\]::GetPathOfFileAbove\('Directory\.Build\.(props|targets)',\s*'\$\(MSBuildThisFileDirectory\)\.\./'\)\)\s*\z", RegexOptions.CultureInvariant);

	// Whether element has an attribute named name, in any case.
	static bool Has(XElement element, string name) => element.Attributes().Any(attribute => Py.Lower(attribute.Name.LocalName) == name);

	// The SDKs the .NET SDK ships for a project's Sdk attribute, resolved from its own folder. Any other name, or one with a version, may be
	// resolved from a NuGet feed the repo names.
	static readonly HashSet<string> DotNetSdks = new(["Microsoft.NET.Sdk", "Microsoft.NET.Sdk.Web", "Microsoft.NET.Sdk.Razor", "Microsoft.NET.Sdk.Worker",
			"Microsoft.NET.Sdk.BlazorWebAssembly", "Microsoft.NET.Sdk.WindowsDesktop"], StringComparer.Ordinal);

	// Whether the project opts in to the TEST_ENV secret: only when its own .csproj holds one plain <UsesTestEnv>true</UsesTestEnv> (true in
	// any ASCII case) in an unconditioned top-level PropertyGroup, as discover_tests.cs's header describes. Any other UsesTestEnv in the files
	// this reads, any Import in the .csproj, any Sdk element or an Sdk attribute other than one of DotNetSdks in the files this reads, a
	// Directory.Build.rsp and a file git tracks in obj/ make it false, each logged as a warning naming the file and the reason.
	public static bool UsesTestEnv(string csproj, string root, TextWriter log)
	{
		var name = Stem(Path.GetFileName(csproj));
		var project = Load(csproj);
		List<(string Path, string Reason)> problems = [];
		if (project.Descendants().Any(element => LocalName(element) == "import"))
			problems.Add((csproj, "there's an Import"));
		SdkProblems(project, csproj, problems);
		var declarations = project.Descendants().Where(element => LocalName(element) == UsesTestEnvTag).ToList();
		var reasons = declarations.Select(declaration => NotPlain(declaration, project)).OfType<string>().Distinct().ToList();
		problems.AddRange(reasons.Select(reason => (csproj, reason)));
		if (reasons.Count == 0 && declarations.Count > 1)
			problems.Add((csproj, "UsesTestEnv is set more than once"));
		foreach (var file in FilesAround(csproj, root, problems))
		{
			if (Load(file).Descendants().Any(element => LocalName(element) == UsesTestEnvTag))
				problems.Add((file, "UsesTestEnv is set outside the project's .csproj"));
		}
		TrackedInObj(csproj, problems);
		foreach (var (path, reason) in problems)
			Script.Write(log, $"::warning::{name}: {reason} in {path}; counting UsesTestEnv as false\n");
		return problems.Count == 0 && declarations is [var only] && PlainBoolean(only) == true;
	}

	// Why a UsesTestEnv declaration isn't one the rule honours, or null when it is: a plain true or false in an unconditioned PropertyGroup
	// that is a child of the project's root. One in a Choose, a Target or an item, or one whose value MSBuild may read otherwise, isn't.
	static string? NotPlain(XElement declaration, XElement project) =>
			declaration.Parent is not { } group || LocalName(group) != "propertygroup" || group.Parent != project ? "UsesTestEnv isn't in a top-level PropertyGroup"
			: Has(group, "condition") ? "UsesTestEnv's PropertyGroup has a Condition"
			: Has(declaration, "condition") ? "UsesTestEnv has a Condition"
			: PlainBoolean(declaration) is null ? "UsesTestEnv's value isn't plain true or false"
			: null;

	// The value of a declaration that holds only the text true or false, in any ASCII case as MSBuild compares them, or null for any other:
	// one with whitespace around the value, a property reference, an element, a comment or a CDATA section in it, or no value at all.
	static bool? PlainBoolean(XElement declaration) =>
			declaration.Nodes().ToList() is [XText { NodeType: XmlNodeType.Text } text] && Ascii.IsValid(text.Value)
					? string.Equals(text.Value, "true", StringComparison.OrdinalIgnoreCase) ? true
					: string.Equals(text.Value, "false", StringComparison.OrdinalIgnoreCase) ? false
					: null
			: null;

	// The files other than the .csproj that MSBuild may read the project's properties from: its .csproj.user, the BuildFiles in its folder and
	// each one up to root, and each file one of those imports by a plain path, in turn. An Import of anything else, which this can't follow,
	// is added to problems; the one of the next Directory.Build.props or .targets up is skipped, as that file is read anyway. A
	// Directory.Build.rsp in the folders it walks is added to problems too.
	static List<string> FilesAround(string csproj, string root, List<(string Path, string Reason)> problems)
	{
		List<string> files = [];
		HashSet<string> seen = [];
		void Add(string file)
		{
			if (!File.Exists(file) || !seen.Add(file))
				return;
			files.Add(file);
			var xml = Load(file);
			SdkProblems(xml, file, problems);
			foreach (var import in xml.Descendants().Where(element => LocalName(element) == "import"))
			{
				var project = import.Attribute("Project")?.Value ?? "";
				if (ImportsNextFileUp.IsMatch(project))
					continue;
				if (project == "" || Has(import, "sdk") || project.AsSpan().IndexOfAny("$@%*?;") >= 0)
					problems.Add((file, $"can't follow the Import of \"{project}\""));
				else
					Add(Path.GetFullPath(project.Trim().Replace('\\', '/'), Path.GetDirectoryName(file)!));
			}
		}
		Add(csproj + ".user");
		var folder = Path.GetDirectoryName(csproj)!;
		while (true)
		{
			foreach (var name in BuildFiles)
				Add(Path.Join(folder, name));
			// MSBuild reads the switches in each Directory.Build.rsp from the project's folder up as part of its command line. One sets
			// UsesTestEnv without naming it (-p:Uses"Test"Env=false, or @ another file), so any one counts, whatever it holds.
			var responseFile = Path.Join(folder, "Directory.Build.rsp");
			if (File.Exists(responseFile))
				problems.Add((responseFile, "there's a Directory.Build.rsp, whose switches MSBuild reads"));
			if (folder == root || Path.GetDirectoryName(folder) is not { } parent)
				return files;
			folder = parent;
		}
	}

	// Adds to problems the SDKs a project file brings in that discovery doesn't trust: any Sdk element, and a Project Sdk attribute (in any
	// case) naming anything but DotNetSdks, each item trimmed of the whole value's surrounding whitespace and split on ';'.
	static void SdkProblems(XElement project, string path, List<(string Path, string Reason)> problems)
	{
		foreach (var sdk in project.Attributes().Where(attribute => Py.Lower(attribute.Name.LocalName) == "sdk").Select(attribute => attribute.Value)
				.Where(sdk => !Py.Strip(sdk).Split(';').All(DotNetSdks.Contains)))
			problems.Add((path, $"the Sdk \"{sdk}\" isn't one the .NET SDK ships"));
		if (project.Descendants().Any(element => LocalName(element) == "sdk"))
			problems.Add((path, "there's an Sdk element"));
	}

	// Adds to problems each file git tracks in the project's obj/, at any depth, in git's order. The SDK imports props and targets from
	// there (MSBuildProjectExtensionsPath, at its default), and a restore writes them untracked, so a tracked one was put there by hand:
	// it counts whatever it holds. An obj/ git can't be asked about (git missing, failing, or no repo) counts too; no obj/ needs no git.
	static void TrackedInObj(string csproj, List<(string Path, string Reason)> problems)
	{
		var obj = Path.Join(Path.GetDirectoryName(csproj)!, "obj");
		if (!Directory.Exists(obj))
			return;
		var listed = GitLsFiles(obj);
		if (listed is null)
		{
			problems.Add((obj, "git can't list the files it tracks in the project's obj/"));
			return;
		}
		foreach (var file in listed)
			problems.Add((Path.Join(obj, file), "git tracks this file in the project's obj/"));
	}

	// git ls-files -z in folder: the paths git tracks under it, relative to it, or null when git can't be run or fails. git runs with no GIT_
	// variable from discovery's environment, so a hook's GIT_DIR or GIT_INDEX_FILE can't point it at another repo or index.
	static List<string>? GitLsFiles(string folder)
	{
		try
		{
			var start = new System.Diagnostics.ProcessStartInfo(Script.Which("git", Environment.GetEnvironmentVariable("PATH")))
			{
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
				WorkingDirectory = folder,
			};
			foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("GIT_", StringComparison.Ordinal)).ToList())
				start.Environment.Remove(key);
			foreach (var arg in new[] { "ls-files", "-z", "--", "." })
				start.ArgumentList.Add(arg);
			using var git = System.Diagnostics.Process.Start(start)!;
			git.StandardInput.Close();
			var err = git.StandardError.ReadToEndAsync();
			var output = git.StandardOutput.ReadToEnd();
			git.WaitForExit();
			err.Wait();
			return git.ExitCode == 0 ? [.. output.Split('\0', StringSplitOptions.RemoveEmptyEntries)] : null;
		}
		catch (Exception error) when (error is IOException or System.ComponentModel.Win32Exception or InvalidOperationException)
		{
			return null;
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
				UsesTestEnv(csproj, root, log));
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
