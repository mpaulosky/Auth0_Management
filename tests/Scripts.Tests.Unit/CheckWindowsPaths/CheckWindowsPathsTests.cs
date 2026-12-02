using System.Diagnostics;

namespace Baseline.Tests;

// Tests of this repo's .github/scripts/CheckWindowsPaths.cs, the Hook tests job's Windows path check (#229), on throwaway git repos.
// The rules are tests/Architecture.Tests/Rules/WindowsPathRule.cs's, compiled in beside the script; these tests check that the script
// reads every tracked path, reports each violation as one workflow error line and fails, not the rules themselves (WindowsPathRuleTests
// does that).
public class CheckWindowsPathsTests
{
	// Runs git in repo and returns its stdout; a failure fails the test with git's stderr.
	static string Git(string repo, string[] args, string? stdin = null)
	{
		var start = new ProcessStartInfo("git")
		{
			WorkingDirectory = repo,
			RedirectStandardInput = stdin is not null,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
		};
		foreach (var arg in new[] { "-c", "user.name=Test", "-c", "user.email=test@example.test" }.Concat(args))
			start.ArgumentList.Add(arg);
		using var run = Process.Start(start)!;
		if (stdin is not null)
		{
			run.StandardInput.Write(stdin);
			run.StandardInput.Close();
		}
		var err = run.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
		var output = run.StandardOutput.ReadToEnd();
		run.WaitForExit();
		Assert.True(run.ExitCode == 0, $"git {string.Join(" ", args)}: {err.Result}");
		return output;
	}

	// A repo holding a source file and a doc, with the paths given added to its index only. The paths never touch the disk: on a
	// case-insensitive volume docs/Guide.md would overwrite the baseline docs/guide.md, and Windows can't hold a:b.md or notes. at all, so
	// a test there would check a different name from the one it asked for. Each goes in as an index entry for a blob, with
	// core.protectNTFS off (Git for Windows refuses such a name with it on) and core.ignoreCase off (so a case twin stays its own entry).
	// The folder is removed when the test ends.
	sealed class Repo : IDisposable
	{
		public readonly string Path = Directory.CreateTempSubdirectory("check-windows-paths.").FullName;

		public Repo(params string[] paths)
		{
			Git(Path, ["init", "-q", "-b", "main"]);
			foreach (var path in (string[])["src/App.cs", "docs/guide.md"])
			{
				var full = System.IO.Path.Combine(Path, path);
				Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
				File.WriteAllText(full, "x\n");
			}
			Git(Path, ["add", "-A"]);
			var blob = Git(Path, ["hash-object", "-w", "--stdin"], "x\n").Trim();
			foreach (var path in paths)
				Git(Path, ["-c", "core.protectNTFS=false", "-c", "core.ignoreCase=false", "update-index", "--add", "--cacheinfo", $"100644,{blob},{path}"]);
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

		Assert.False(File.Exists(Path.Combine(repo.Path, path)), "the name is only in the index, as a Windows checkout can't hold it");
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

		Assert.Equal(["guide.md"], Directory.GetFiles(Path.Combine(repo.Path, "docs")).Select(Path.GetFileName));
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
			using var stderr = new StringWriter();

			var code = Script.Run((stdout, err) => CheckWindowsPaths.Run(["--root", folder], stdout, err), TextWriter.Null, stderr);

			Assert.Equal(1, code);
			Assert.StartsWith(
				$"CalledProcessError: Command 'git -C {folder} ls-files -z' returned non-zero exit status 128. It said: fatal: not a git repository",
				stderr.ToString(), StringComparison.Ordinal);
		}
		finally
		{
			Directory.Delete(folder, recursive: true);
		}
	}
}
