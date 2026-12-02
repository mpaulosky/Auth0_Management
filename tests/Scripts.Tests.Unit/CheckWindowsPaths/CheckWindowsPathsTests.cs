using System.Diagnostics;

namespace Baseline.Tests;

// Tests of this repo's .github/scripts/CheckWindowsPaths.cs, the Hook tests job's Windows path check (#229), on throwaway git repos.
// The rules are tests/Architecture.Tests/Rules/WindowsPathRule.cs's, compiled in beside the script; these tests check that the script
// reads every tracked path, reports each violation as one workflow error line and fails, not the rules themselves (WindowsPathRuleTests
// does that).
public class CheckWindowsPathsTests
{
	static void Git(string repo, params string[] args)
	{
		var start = new ProcessStartInfo("git") { WorkingDirectory = repo, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
		foreach (var arg in new[] { "-c", "user.name=Test", "-c", "user.email=test@example.test" }.Concat(args))
			start.ArgumentList.Add(arg);
		using var run = Process.Start(start)!;
		var err = run.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
		run.StandardOutput.ReadToEnd();
		run.WaitForExit();
		Assert.True(run.ExitCode == 0, $"git {string.Join(" ", args)}: {err.Result}");
	}

	// A repo holding a source file and a doc, with the paths given added to its index. The folder is removed when the test ends.
	sealed class Repo : IDisposable
	{
		public readonly string Path = Directory.CreateTempSubdirectory("check-windows-paths.").FullName;

		public Repo(params string[] paths)
		{
			Git(Path, "init", "-q", "-b", "main");
			foreach (var path in ((string[])["src/App.cs", "docs/guide.md"]).Concat(paths))
			{
				var full = System.IO.Path.Combine(Path, path);
				Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
				File.WriteAllText(full, "x\n");
			}
			Git(Path, "add", "-A");
		}

		public void Dispose() => Directory.Delete(Path, recursive: true);
	}

	static (int Code, string Stdout, string Stderr) Run(params string[] args)
	{
		using StringWriter stdout = new(), stderr = new();
		var code = CheckWindowsPaths.Run(args, stdout, stderr);
		return (code, stdout.ToString(), stderr.ToString());
	}

	[Fact]
	public void Run_EveryPathCanBeCheckedOut_PassesAndCountsThem()
	{
		using var repo = new Repo(".squad/agents/zoe/history.md");

		var (code, stdout, stderr) = Run("--root", repo.Path);

		Assert.Equal(0, code);
		Assert.Equal("All 3 tracked paths can be checked out on Windows.\n", stdout);
		Assert.Equal("", stderr);
	}

	// The issue's own examples: a docs-only PR's name with a colon, and a .squad/ name ending in a dot, each fail on its own line.
	[Theory]
	[InlineData("docs/a:b.md", "docs/a:b.md: 'a:b.md' holds ':', which Windows forbids in a name")]
	[InlineData(".squad/notes.", ".squad/notes.: 'notes.' ends in a dot or a space, which Windows drops")]
	[InlineData("docs/blogs/con.md", "docs/blogs/con.md: 'con.md' is the reserved device name CON")]
	public void Run_ADocsOrSquadPathWindowsCantHold_FailsNamingIt(string path, string error)
	{
		using var repo = new Repo(path);

		var (code, stdout, _) = Run("--root", repo.Path);

		Assert.Equal(1, code);
		Assert.Equal(
			$"::error::{error}\n::error::Windows can't check out this tree: 1 finding among 3 tracked paths. tests/Architecture.Tests/Rules/WindowsPathRule.cs has the rules.\n",
			stdout);
	}

	// Two paths that differ only in case are one finding: the rule's set-wide checks run too, not only the per-name ones.
	[Fact]
	public void Run_TwoPathsDifferingOnlyInCase_Fails()
	{
		using var repo = new Repo("docs/Guide.md");

		var (code, stdout, _) = Run("--root", repo.Path);

		Assert.Equal(1, code);
		Assert.Contains("::error::docs/Guide.md and docs/guide.md: differ only in case\n", stdout, StringComparison.Ordinal);
	}

	// Git allows a line break in a name. Raw, the rest of the name would start a workflow command of its own on the next line, so a
	// message is written in the runner's escapes: % as %25, CR as %0D and LF as %0A.
	[Fact]
	public void Run_ANameWithALineBreak_StaysOneEscapedErrorLine()
	{
		using var repo = new Repo("docs/a\n::warning::b%.md");

		var (code, stdout, _) = Run("--root", repo.Path);

		Assert.Equal(1, code);
		var lines = stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries);
		Assert.All(lines, line => Assert.StartsWith("::error::", line, StringComparison.Ordinal));
		Assert.Contains("::error::docs/a%0A::warning::b%25.md: 'a%0A::warning::b%25.md' holds the control character U+000A", stdout, StringComparison.Ordinal);
	}

	// It reads the index (git ls-files), not the folder: an untracked bad name isn't the PR's, and a tracked one is checked even when
	// the checkout has no file there.
	[Fact]
	public void Run_UntrackedBadName_IsIgnored()
	{
		using var repo = new Repo();
		File.WriteAllText(Path.Combine(repo.Path, "docs", "untracked:file.md"), "x\n");

		var (code, _, _) = Run("--root", repo.Path);

		Assert.Equal(0, code);
	}

	[Fact]
	public void Run_NoRoot_IsAUsageError()
	{
		var (code, _, stderr) = Run();

		Assert.Equal(2, code);
		Assert.Contains("--root", stderr, StringComparison.Ordinal);
	}

	// A root git can't list fails the check rather than passing an empty list.
	[Fact]
	public void Run_NotARepository_Fails()
	{
		var folder = Directory.CreateTempSubdirectory("check-windows-paths-none.").FullName;
		try
		{
			Assert.Equal(1, Script.Run((stdout, stderr) => CheckWindowsPaths.Run(["--root", folder], stdout, stderr), TextWriter.Null, TextWriter.Null));
		}
		finally
		{
			Directory.Delete(folder, recursive: true);
		}
	}
}
