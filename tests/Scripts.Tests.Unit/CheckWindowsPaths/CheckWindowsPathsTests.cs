using System.Collections;
using System.Diagnostics.CodeAnalysis;

using Workflows.Tests.Support;

// RequiredTools, linked from Workflows.Tests for Processes.Run and Executables.Write, reads a file's Unix mode.
// Workflows.Tests is marked Linux and macOS only, as Processes.Run is (python3's setsid, libc's kill); this assembly
// isn't, so the warning is suppressed on that one type.
[assembly: SuppressMessage("Interoperability", "CA1416:Validate platform compatibility",
	Scope = "type", Target = "~T:Workflows.Tests.Support.RequiredTools",
	Justification = "Linked from Workflows.Tests, which runs on Linux and macOS only.")]

namespace Baseline.Tests;

// Tests of this repo's .github/scripts/CheckWindowsPaths.cs, the Hook tests job's Windows path check (#229), on throwaway git repos.
// The rules are tests/Architecture.Tests/Rules/WindowsPathRule.cs's, compiled in beside the script; these tests check that the script
// reads every tracked path, reports each violation as one workflow error line and fails, not the rules themselves (WindowsPathRuleTests
// does that).
//
// Every git here, the fixture's and the script's, runs under IsolatedGit (#2's rule): no developer config, no hooks, no GIT_DIR. The
// script runs in this process, so the isolation is on the process's environment, and the class runs on its own (IsolatedGit's
// collection doesn't run beside any other).
[Collection(nameof(IsolatedGit))]
public sealed class CheckWindowsPathsTests : IDisposable
{
	readonly IsolatedGit isolated = new();

	public void Dispose() => isolated.Dispose();

	// Runs git in repo and returns its stdout; a failure fails the test with git's stderr. It runs through Workflows.Tests'
	// Processes.Run, in this process's environment (IsolatedGit's), so one deadline (Processes.DefaultDeadline unless one is given)
	// covers its stdin, both its outputs and its exit; past it, git and every process under it are killed and the test fails.
	static string Git(string repo, string[] args, string? stdin = null, TimeSpan? deadline = null)
	{
		var env = Environment.GetEnvironmentVariables().Cast<DictionaryEntry>()
				.ToDictionary(variable => (string)variable.Key, variable => (string?)variable.Value ?? "", StringComparer.Ordinal);
		var run = Processes.Run("git", ["-c", "user.name=Test", "-c", "user.email=test@example.test", .. args], env, stdin, repo, deadline);
		Assert.True(run.ExitCode == 0, $"git {string.Join(" ", args)}: {run.Stderr}");
		return run.Stdout;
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

	// The fixture's git runs under a deadline: one that hangs fails the test when the deadline passes, rather than holding the run.
	[Fact]
	public async Task Git_PastItsDeadline_FailsTheTest()
	{
		using var repo = new Repo();

		var hang = Task.Run(() => Git(repo.Path, ["-c", "alias.hang=!sleep 60", "hang"], deadline: TimeSpan.FromSeconds(1)));

		var failure = await Assert.ThrowsAsync<Xunit.Sdk.FailException>(() => hang.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken));
		Assert.Contains("deadline", failure.Message, StringComparison.Ordinal);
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
	// message is written in the runner's escapes: % as %25, CR as %0D and LF as %0A. The runner ends a line at a CR too, so each break
	// has its own row, and stdout holds neither raw.
	[Theory]
	[InlineData("docs/a\n::warning::b%.md", "docs/a%0A::warning::b%25.md: 'a%0A::warning::b%25.md' holds the control character U+000A, which Windows forbids in a name")]
	[InlineData("docs/a\r::warning::b%.md", "docs/a%0D::warning::b%25.md: 'a%0D::warning::b%25.md' holds the control character U+000D, which Windows forbids in a name")]
	public void Run_ANameWithALineBreak_StaysOneEscapedErrorLine(string path, string error)
	{
		using var repo = new Repo(path);

		var (code, stdout, _) = Run("--root", repo.Path);

		Assert.Equal(1, code);
		Assert.DoesNotContain('\r', stdout);
		var lines = stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries);
		Assert.All(lines, line => Assert.StartsWith("::error::", line, StringComparison.Ordinal));
		Assert.Contains($"::error::{error}\n", stdout, StringComparison.Ordinal);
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

	// #2's rule, proved: each row puts one source of a developer's git settings in the environment, as IsolatedGit finds it. The settings
	// ignore every file (core.excludesFile) and run a command that writes a marker (core.fsmonitor); GIT_DIR names another repository.
	// HOME and XDG_CONFIG_HOME also lead to git's default excludes file, <HOME>/.config/git/ignore or <XDG_CONFIG_HOME>/git/ignore,
	// which git reads with no config at all, so GIT_CONFIG_GLOBAL=/dev/null alone doesn't stop it; each here ignores every file.
	// Under IsolatedGit, the fixture's git and the script's see none of it: the result is a clean run's and the command never runs.
	[Theory]
	[InlineData("GIT_CONFIG_GLOBAL")]
	[InlineData("HOME")]
	[InlineData("XDG_CONFIG_HOME")]
	[InlineData("GIT_CONFIG_SYSTEM")]
	[InlineData("GIT_CONFIG_PARAMETERS")]
	[InlineData("GIT_DIR")]
	public void Run_UnderADevelopersGitSettings_SeesNoneOfThem(string source)
	{
		var hostile = Directory.CreateTempSubdirectory("check-windows-paths-hostile.").FullName;
		var saved = new Dictionary<string, string?>(StringComparer.Ordinal);
		void Set(string name, string? value)
		{
			saved.TryAdd(name, Environment.GetEnvironmentVariable(name));
			Environment.SetEnvironmentVariable(name, value);
		}
		try
		{
			var marker = Path.Combine(hostile, "fsmonitor-ran");
			var monitor = Path.Combine(hostile, "fsmonitor.sh");
			Executables.Write(monitor, $"#!/bin/sh\ntouch '{marker}'\nexit 1\n");
			// A monitor git can't run proves nothing about whether git would run it.
			if (!OperatingSystem.IsWindows())
				Assert.True(File.GetUnixFileMode(monitor).HasFlag(UnixFileMode.UserExecute), $"{monitor} has no execute bit");
			File.WriteAllText(Path.Combine(hostile, "ignore-all"), "*\n");
			var config = $"[core]\n\texcludesFile = {hostile}/ignore-all\n\tfsmonitor = {monitor}\n";
			File.WriteAllText(Path.Combine(hostile, ".gitconfig"), config);
			Directory.CreateDirectory(Path.Combine(hostile, "git"));
			File.WriteAllText(Path.Combine(hostile, "git", "config"), config);
			File.WriteAllText(Path.Combine(hostile, "git", "ignore"), "*\n");
			Directory.CreateDirectory(Path.Combine(hostile, ".config", "git"));
			File.WriteAllText(Path.Combine(hostile, ".config", "git", "ignore"), "*\n");
			var other = Directory.CreateDirectory(Path.Combine(hostile, "other")).FullName;
			Git(other, ["init", "-q", "-b", "main"]);
			File.WriteAllText(Path.Combine(other, "other.md"), "x\n");
			Git(other, ["add", "-A"]);

			switch (source)
			{
				case "GIT_CONFIG_GLOBAL":
					Set("GIT_CONFIG_GLOBAL", Path.Combine(hostile, ".gitconfig"));
					break;
				case "HOME":
					Set("GIT_CONFIG_GLOBAL", null);
					Set("XDG_CONFIG_HOME", null);
					Set("HOME", hostile);
					break;
				case "XDG_CONFIG_HOME":
					Set("GIT_CONFIG_GLOBAL", null);
					Set("XDG_CONFIG_HOME", hostile);
					break;
				case "GIT_CONFIG_SYSTEM":
					Set("GIT_CONFIG_NOSYSTEM", null);
					Set("GIT_CONFIG_SYSTEM", Path.Combine(hostile, ".gitconfig"));
					break;
				case "GIT_CONFIG_PARAMETERS":
					Set("GIT_CONFIG_PARAMETERS", $"'core.excludesfile'='{hostile}/ignore-all' 'core.fsmonitor'='{monitor}'");
					break;
				case "GIT_DIR":
					Set("GIT_DIR", Path.Combine(other, ".git"));
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(source), source, null);
			}

			// Every git from here on, the check of the other repository's index included, runs under the isolation; the marker is checked
			// after the last of them.
			int code;
			string stdout, otherIndex;
			using (new IsolatedGit())
			{
				using var repo = new Repo(".squad/agents/zoe/history.md");
				(code, stdout, _) = Run("--root", repo.Path);
				otherIndex = Git(other, ["ls-files"]);
			}

			Assert.False(File.Exists(marker), "git ran the developer's core.fsmonitor command");
			Assert.Equal(0, code);
			Assert.Equal("All 3 tracked paths can be checked out on Windows.\n", stdout);
			Assert.Equal(["other.md"], otherIndex.Split('\n', StringSplitOptions.RemoveEmptyEntries));
		}
		finally
		{
			foreach (var (name, value) in saved)
				Environment.SetEnvironmentVariable(name, value);
			Directory.Delete(hostile, recursive: true);
		}
	}
}
