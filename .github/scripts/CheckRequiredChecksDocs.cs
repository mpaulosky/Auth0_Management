// Whether docs/PROCESS.md's Required checks list and ci.yml's job comments agree with main-rules: check_required_checks_docs.cs's
// logic. The contract is check_required_checks_docs.cs's header. The list and the parsing are Workflows.Tests.Rules.RequiredChecksRule's,
// from tests/Workflows.Tests/Rules/RequiredChecksRule.cs, which check_required_checks_docs.cs and Scripts.Tests.Unit both compile in;
// they live only there.
using Workflows.Tests.Rules;

namespace Baseline;

static class CheckRequiredChecksDocs
{
	// The usage line, in argparse's form.
	const string Usage = "[-h] --root ROOT";

	// Where a reader finds the list, named in the summary line.
	const string RuleFile = "tests/Workflows.Tests/Rules/RequiredChecksRule.cs";

	// A message as a workflow command's data: the runner reads %25, %0D and %0A back as %, CR and LF. A name in a message is the PR's
	// text, and the bullet's names can span lines, so a line break in one can't end the command and start another.
	public static string ForCommand(string message) =>
			message.Replace("%", "%25", StringComparison.Ordinal)
					.Replace("\r", "%0D", StringComparison.Ordinal)
					.Replace("\n", "%0A", StringComparison.Ordinal);

	public static int Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr)
	{
		var parser = new Arguments("check_required_checks_docs.cs", Usage, "Fail when docs/PROCESS.md's Required checks list isn't main-rules'.")
				.Required("--root", "the repository to check");
		if (parser.Parse(args, stdout, stderr) is int exit)
			return exit;

		var root = parser.Value("--root", "");
		var violations = RequiredChecksRule.FindViolations(
				File.ReadAllText(Path.Combine(root, RequiredChecksRule.ProcessDoc)),
				File.ReadAllText(Path.Combine(root, RequiredChecksRule.CiWorkflow)));
		if (violations.Count == 0)
		{
			Script.Write(stdout, $"{RequiredChecksRule.ProcessDoc} names the {RequiredChecksRule.RequiredChecks.Length} checks main-rules requires.\n");
			return 0;
		}

		foreach (var violation in violations)
			Script.Write(stdout, $"::error::{ForCommand(violation)}\n");
		Script.Write(stdout,
				$"::error::{RequiredChecksRule.ProcessDoc} and main-rules disagree: {violations.Count} {(violations.Count == 1 ? "finding" : "findings")}. {RuleFile} has the list.\n");
		return 1;
	}
}
