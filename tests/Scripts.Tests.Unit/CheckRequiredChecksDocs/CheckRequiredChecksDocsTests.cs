using Workflows.Tests.Rules;

namespace Baseline.Tests;

// Tests of this repo's .github/scripts/CheckRequiredChecksDocs.cs, the Hook tests job's required-checks docs guard (#239), on throwaway
// folders that hold a docs/PROCESS.md and a .github/workflows/ci.yml. The list and the parsing are
// tests/Workflows.Tests/Rules/RequiredChecksRule.cs's, compiled in beside the script; these tests check that the script reads both files
// under --root, reports each finding as one workflow error line and fails.
public sealed class CheckRequiredChecksDocsTests : IDisposable
{
	readonly string root = Directory.CreateTempSubdirectory("check-required-checks-docs.").FullName;

	public void Dispose() => Directory.Delete(root, recursive: true);

	// docs/PROCESS.md's bullet for these names, wrapped as the real one is, after a line of other text.
	static string Process(params string[] names) =>
		$"# Process\n\n- **Merging:** squash only.\n- **Required checks:** {string.Join(", ", names[..^1])}\n  and {names[^1]}. A docs-only PR skips the build.\n";

	const string CleanCi = "jobs:\n  # A required status check on main-rules.\n  hook-tests:\n    name: Hook tests\n";

	void Write(string process, string ci = CleanCi)
	{
		Directory.CreateDirectory(Path.Combine(root, "docs"));
		Directory.CreateDirectory(Path.Combine(root, ".github", "workflows"));
		File.WriteAllText(Path.Combine(root, "docs", "PROCESS.md"), process);
		File.WriteAllText(Path.Combine(root, ".github", "workflows", "ci.yml"), ci);
	}

	(int Code, string Stdout, string Stderr) Run(params string[] args)
	{
		using StringWriter stdout = new(), stderr = new();
		var code = CheckRequiredChecksDocs.Run(args.Length == 0 ? ["--root", root] : args, stdout, stderr);
		return (code, stdout.ToString(), stderr.ToString());
	}

	[Fact]
	public void Run_TheRulesetsChecks_InAnyOrder_Passes()
	{
		Write(Process([.. RequiredChecksRule.RequiredChecks.Reverse()]));

		var (code, stdout, stderr) = Run();

		Assert.Equal(0, code);
		Assert.Equal($"docs/PROCESS.md names the {RequiredChecksRule.RequiredChecks.Length} checks main-rules requires.\n", stdout);
		Assert.Equal("", stderr);
	}

	[Fact]
	public void Run_ACheckLeftOut_FailsNamingIt()
	{
		Write(Process([.. RequiredChecksRule.RequiredChecks.Where(name => name != "PR size")]));

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Equal(
			"::error::docs/PROCESS.md's Required checks bullet leaves out PR size, which main-rules requires\n"
			+ "::error::docs/PROCESS.md and main-rules disagree: 1 finding. tests/Workflows.Tests/Rules/RequiredChecksRule.cs has the list.\n",
			stdout);
	}

	[Fact]
	public void Run_ACheckMainRulesDoesntRequire_FailsNamingIt()
	{
		Write(Process([.. RequiredChecksRule.RequiredChecks, "CodeQL"]));

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains("::error::docs/PROCESS.md's Required checks bullet names CodeQL, which main-rules doesn't require\n", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_ACheckNamedTwice_FailsNamingIt()
	{
		Write(Process([.. RequiredChecksRule.RequiredChecks, "Hook tests"]));

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains("::error::docs/PROCESS.md's Required checks bullet names Hook tests twice\n", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_NoRequiredChecksBullet_Fails()
	{
		Write("# Process\n\n- **Merging:** squash only.\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains("::error::docs/PROCESS.md has no \"- **Required checks:** ...\" bullet\n", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Run_ACiJobCommentCallingARequiredJobNotRequired_FailsNamingIt()
	{
		Write(Process(RequiredChecksRule.RequiredChecks), "jobs:\n  # Not a required status check.\n  hook-tests:\n    name: Hook tests\n");

		var (code, stdout, _) = Run();

		Assert.Equal(1, code);
		Assert.Contains(
			"::error::.github/workflows/ci.yml's comment above the Hook tests job calls it not a required check, but main-rules requires it\n",
			stdout, StringComparison.Ordinal);
	}

	// Both files are read as text with CRLF folded, so a checkout with Windows line endings reads the same.
	[Fact]
	public void Run_CrlfLineEndings_Passes()
	{
		Write(Process(RequiredChecksRule.RequiredChecks).Replace("\n", "\r\n", StringComparison.Ordinal), CleanCi.Replace("\n", "\r\n", StringComparison.Ordinal));

		Assert.Equal(0, Run().Code);
	}

	[Fact]
	public void Run_NoRoot_IsAUsageError()
	{
		using StringWriter stdout = new(), stderr = new();

		var code = CheckRequiredChecksDocs.Run([], stdout, stderr);

		Assert.Equal(2, code);
		Assert.Contains("--root", stderr.ToString(), StringComparison.Ordinal);
	}

	// A missing file is an error, not a pass: the guard never reads an empty list as the right one.
	[Fact]
	public void Run_NoProcessDoc_Throws()
	{
		Directory.CreateDirectory(Path.Combine(root, ".github", "workflows"));
		File.WriteAllText(Path.Combine(root, ".github", "workflows", "ci.yml"), CleanCi);

		Assert.Throws<FileNotFoundException>(() => Run());
	}

	// This repository's own files pass.
	[Fact]
	public void Run_ThisRepository_Passes()
	{
		var (code, stdout, _) = Run("--root", Repo.Root);

		Assert.Equal(0, code);
		Assert.DoesNotContain("::error::", stdout, StringComparison.Ordinal);
	}
}
