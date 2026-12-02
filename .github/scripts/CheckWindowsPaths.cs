// Whether every tracked path can be checked out on Windows: check_windows_paths.cs's logic. The contract is check_windows_paths.cs's
// header. The rules are Architecture.Tests.Rules.WindowsPathRule's, from tests/Architecture.Tests/Rules/WindowsPathRule.cs, which
// check_windows_paths.cs and Scripts.Tests.Unit both compile in; they live only there.
using Architecture.Tests.Rules;

namespace Baseline;

static class CheckWindowsPaths
{
	// The usage line, in argparse's form.
	const string Usage = "[-h] --root ROOT";

	// Where a renamer finds the rules, named in the summary line.
	const string RulesFile = "tests/Architecture.Tests/Rules/WindowsPathRule.cs";

	// Every path git tracks under root, as git ls-files prints it: / separated and relative to the root. Read as bytes and decoded as
	// Python's surrogateescape decodes them, so a name that isn't UTF-8 is printed back as its own bytes.
	public static List<string> TrackedPaths(string root)
	{
		var output = SurrogateEscape.Decode(Script.CheckOutput(["git", "-C", root, "ls-files", "-z"]));
		return [.. output.Split('\0').Where(path => path.Length > 0)];
	}

	// A message as a workflow command's data: the runner reads %25, %0D and %0A back as %, CR and LF, so a line break in a name can't
	// end the command and start another on the next line.
	public static string ForCommand(string message) =>
			message.Replace("%", "%25", StringComparison.Ordinal)
					.Replace("\r", "%0D", StringComparison.Ordinal)
					.Replace("\n", "%0A", StringComparison.Ordinal);

	public static int Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr)
	{
		var parser = new Arguments("check_windows_paths.cs", Usage, "Fail on a tracked path Git for Windows can't check out.")
				.Required("--root", "the repository to check");
		if (parser.Parse(args, stdout, stderr) is int exit)
			return exit;

		var paths = TrackedPaths(parser.Value("--root", ""));
		var violations = WindowsPathRule.FindViolations(paths);
		if (violations.Count == 0)
		{
			Script.Write(stdout, $"All {paths.Count} tracked paths can be checked out on Windows.\n");
			return 0;
		}

		foreach (var violation in violations)
			Script.Write(stdout, $"::error::{ForCommand(violation)}\n");
		Script.Write(stdout,
				$"::error::Windows can't check out this tree: {violations.Count} {(violations.Count == 1 ? "finding" : "findings")} among {paths.Count} tracked paths. {RulesFile} has the rules.\n");
		return 1;
	}
}
