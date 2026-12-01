using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

using Baseline.GhRepo;

namespace Baseline.Tests;

// main(): the exit codes, what goes to stdout and stderr, and how a missing or broken shfmt fails the check.
public sealed partial class CheckGhRepoTests
{
	[Fact]
	public void Main_AScriptUnderTheRootThatIsntTold_Fails()
	{
		Write(Path.Join(tmp, "ok.sh"), ToldScript);
		Write(Path.Join(tmp, "tests", "bad.test.sh"), UntoldScript);

		var (code, stdout, _) = Run(tmp);

		Assert.Equal(1, code);
		Assert.Contains("bad.test.sh:1: gh pr view 1", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Main_ARootThatIsntADirectory_Fails()
	{
		var (code, _, stderr) = Run(Path.Join(tmp, "missing"));

		Assert.Equal(2, code);
		Assert.Contains("missing", stderr, StringComparison.Ordinal);
	}

	public static TheoryData<string[]> MainAFileItCantReadExits2Not1Cases => new()
	{
		{ [] },
		{ ["--repo"] },
	};

	[Theory]
	[MemberData(nameof(MainAFileItCantReadExits2Not1Cases))]
	public void Main_AFileItCantRead_Exits2Not1(string[] mode)
	{
		Write(Path.Join(tmp, "scripts", "run.sh"), UntoldScript);
		var checker = new GhRepoChecker
		{
			ReadBytes = path => Path.GetFileName(path) == "run.sh" ? throw new UnauthorizedAccessException("Permission denied") : File.ReadAllBytes(path),
		};

		var (code, _, stderr) = Run(checker, [.. mode, tmp]);

		Assert.Equal(2, code);
		Assert.Contains("check_gh_repo.cs: can't read", stderr, StringComparison.Ordinal);
		Assert.Contains("run.sh", stderr, StringComparison.Ordinal);
		Assert.Contains("Permission denied", stderr, StringComparison.Ordinal);
		Assert.DoesNotContain("   at ", stderr, StringComparison.Ordinal);
	}

	// The directory mode's . root reports a file by its bare name, so main prints no line that would start a workflow command.
	[Fact]
	public void MainDirectoryMode_AFindingThatWouldStartAWorkflowCommand_IsPrintedAsADotPath()
	{
		MakeRepo(tmp, new() { ["x.sh"] = UntoldScript });
		var checker = new GhRepoChecker { UntoldFile = _ => ["::error::x.sh:1: gh pr view 1", " ::warning::y.sh:1: gh pr view 1"] };

		var (code, stdout, _) = Run(checker, tmp);

		Assert.Equal(1, code);
		Assert.Equal("./::error::x.sh:1: gh pr view 1\n./ ::warning::y.sh:1: gh pr view 1\n", stdout);
	}

	[Fact]
	public void Main_ADecodeError_Exits2AndEscapesWhatItPrints()
	{
		Write(Path.Join(tmp, "run.sh"), UntoldScript);
		var checker = new GhRepoChecker { UntoldFile = _ => throw new DecoderFallbackException("invalid start byte\n::error::x") };

		var (code, _, stderr) = Run(checker, tmp);

		Assert.Equal(2, code);
		Assert.Contains("check_gh_repo.cs: failed: ", stderr, StringComparison.Ordinal);
		Assert.DoesNotContain("can't read", stderr, StringComparison.Ordinal);
		Assert.DoesNotContain("\n::error::", stderr, StringComparison.Ordinal);
	}

	[Fact]
	public void MainRepoMode_AnUntoldCommand_PrintsItAndAHintAndFails()
	{
		MakeRepo(tmp, new() { ["scripts/x.sh"] = UntoldScript });

		var (code, stdout, stderr) = Run("--repo", tmp);

		Assert.Equal(1, code);
		Assert.Equal(["scripts/x.sh:1: gh pr view 1"], stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries));
		Assert.StartsWith("check_gh_repo.cs: export GH_REPO", stderr, StringComparison.Ordinal);
		Assert.Contains("--repo", stderr, StringComparison.Ordinal);
		Assert.Contains("gh repo", stderr, StringComparison.Ordinal);
	}

	[Fact]
	public void MainRepoMode_EveryCommandTold_PrintsNothing()
	{
		MakeRepo(tmp, new() { ["scripts/x.sh"] = ToldScript, [".claude/skills/mine/SKILL.md"] = "`gh pr list -R o/r`\n" });

		var (code, stdout, stderr) = Run("--repo", tmp);

		Assert.Equal(0, code);
		Assert.Equal("", stdout);
		Assert.Equal("", stderr);
	}

	[Fact]
	public void MainRepoMode_ARepoWithoutAnyFolderInScope_Passes()
	{
		var (code, _, _) = Run("--repo", tmp);

		Assert.Equal(0, code);
	}

	[Fact]
	public void MainRepoMode_ARootThatIsntADirectory_Fails()
	{
		Write(Path.Join(tmp, "file"), "x\n");

		var missing = Run("--repo", Path.Join(tmp, "missing"));
		var file = Run("--repo", Path.Join(tmp, "file"));

		Assert.Equal([2, 2], new[] { missing.Code, file.Code });
		Assert.Equal(2, CountOf(missing.Err + file.Err, "isn't a directory"));
	}

	public static TheoryData<string[]> MainRepoModeWithoutExactlyOneRootIsAUsageErrorCases => new()
	{
		{ ["--repo"] },
		{ ["--repo", "a", "b"] },
		{ ["--repo", "a", "--repo", "b"] },
	};

	[Theory]
	[MemberData(nameof(MainRepoModeWithoutExactlyOneRootIsAUsageErrorCases))]
	public void MainRepoMode_WithoutExactlyOneRoot_IsAUsageError(string[] argv)
	{
		Directory.CreateDirectory(Path.Join(tmp, "a"));
		Directory.CreateDirectory(Path.Join(tmp, "b"));

		var (code, _, stderr) = Run([.. argv.Select(arg => arg is "a" or "b" ? Path.Join(tmp, arg) : arg)]);

		Assert.Equal(2, code);
		Assert.Contains("usage: check_gh_repo.cs --repo <root> | <dir>...", stderr, StringComparison.Ordinal);
	}

	[Fact]
	public void MainDirectoryMode_EveryFile_IsCheckedAndNoneSkipped()
	{
		MakeRepo(tmp, new() { ["check.sh"] = UntoldScript, ["a.md"] = UntoldScript, ["b.py"] = UntoldScript, ["ok.sh"] = ToldScript });

		var (code, stdout, _) = Run(tmp);

		Assert.Equal(1, code);
		Assert.Equal(["a.md", "b.py", "check.sh"],
			stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split(':')[0].Split('/')[^1]).Order(StringComparer.Ordinal));
	}

	[Fact]
	public void MainDirectoryMode_AnUntoldCommand_PrintsNoHint()
	{
		MakeRepo(tmp, new() { ["x.sh"] = UntoldScript });

		var (_, _, stderr) = Run(tmp);

		Assert.Equal("", stderr);
	}

	[Fact]
	public void MainRepoMode_ASymlinkOutOfTheRepo_FailsAndNamesIt()
	{
		var outside = MakeRepo(Path.Join(tmp, "elsewhere"), new() { ["x.sh"] = UntoldScript });
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/ok.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "link.sh"), Path.Join(outside, "x.sh"));

		var (code, stdout, _) = Run("--repo", repo);

		Assert.Equal(1, code);
		Assert.Contains("scripts/link.sh", stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void Main_ShfmtMissing_FailsWithAMessage()
	{
		MakeRepo(tmp, new() { ["scripts/x.sh"] = ToldScript });

		var (code, _, stderr) = Run(new GhRepoChecker { Shfmt = Path.Join(tmp, "no-shfmt") }, "--repo", tmp);

		Assert.Equal(2, code);
		Assert.Contains("shfmt", stderr, StringComparison.Ordinal);
	}

	public static TheoryData<string> MainShfmtNotAWorkingV3ReleaseFailsCases => new()
	{
		{ "#!/bin/sh\necho v2.6.4\n" },
		{ "#!/bin/sh\nif [ \"$1\" = --version ]; then echo v3.14.1; else echo boom >&2; exit 1; fi\n" },
	};

	[Theory]
	[MemberData(nameof(MainShfmtNotAWorkingV3ReleaseFailsCases))]
	public void Main_ShfmtNotAWorkingV3Release_Fails(string script)
	{
		MakeRepo(tmp, new() { ["scripts/x.sh"] = ToldScript });
		var fake = LinkFakeShfmt(Path.Join(tmp, "shfmt"), script);

		var (code, _, stderr) = Run(new GhRepoChecker { Shfmt = fake }, "--repo", tmp);

		Assert.Equal(2, code);
		Assert.Contains("shfmt", stderr, StringComparison.Ordinal);
	}

	[Fact]
	public void Main_ARepoWithNoShellFileAndNoShfmt_IsStillChecked()
	{
		MakeRepo(tmp, new() { [".claude/skills/mine/SKILL.md"] = "`gh pr list -R o/r`\n" });

		var (code, _, _) = Run(new GhRepoChecker { Shfmt = Path.Join(tmp, "no-shfmt") }, "--repo", tmp);

		Assert.Equal(0, code);
	}

	public static TheoryData<string, string> MainShfmtNotAReleaseItReadsFailsAndSaysWhyCases => new()
	{
		{ "echo v3.13.0\n", "needs shfmt v3.14 or a later v3 release, found 'v3.13.0'" },
		{ "echo v2.6.4\n", "found 'v2.6.4'" },
		{ "echo v4.0.0\n", "found 'v4.0.0'" },
		{ "echo '(devel)'\n", "found '(devel)'" },
		{ "echo v3.14\n", "found 'v3.14'" },
		{ "echo v3.014.0\n", "found 'v3.014.0'" },
		{ "echo broken >&2; exit 3\n", "shfmt --version failed with exit 3 ('broken')" },
		{ "echo broken >&2; exit 3\n", "it runs shfmt with only PATH set, so a version manager's shim (asdf, mise) that needs more fails here: put the release binary on PATH" },
		{ "[ \"$1\" = --version ] && { echo v3.14.1; exit 0; }; echo boom >&2; exit 1\n", "shfmt failed with exit 1: 'boom'" },
		{ "[ \"$1\" = --version ] && { echo v3.14.1; exit 0; }; echo not json\n", "shfmt printed no syntax tree" },
		{ "[ \"$1\" = --version ] && { echo v3.14.1; exit 0; }; echo '[]'\n", "shfmt printed no syntax tree" },
		{ "[ \"$1\" = --version ] && { echo v3.14.1; exit 0; }; echo '{\"Stmts\": [{\"Position\": 1, \"Cmd\": {}}]}'\n", "shfmt's syntax tree isn't the shape check_gh_repo.py reads" },
	};

	[Theory]
	[MemberData(nameof(MainShfmtNotAReleaseItReadsFailsAndSaysWhyCases))]
	public void Main_ShfmtNotAReleaseItReads_FailsAndSaysWhy(string body, string message)
	{
		MakeRepo(tmp, new() { ["scripts/x.sh"] = ToldScript });

		var (code, _, stderr) = Run(new GhRepoChecker { Shfmt = FakeShfmt(body) }, "--repo", tmp);

		Assert.Equal(2, code);
		Assert.Contains(message.Replace("check_gh_repo.py", "check_gh_repo.cs", StringComparison.Ordinal), stderr, StringComparison.Ordinal);
	}

	[Fact]
	public void Main_ShfmtMissing_SaysWhereToGetIt()
	{
		MakeRepo(tmp, new() { ["scripts/x.sh"] = ToldScript });

		var (code, _, stderr) = Run(new GhRepoChecker { Shfmt = Path.Join(tmp, "no-shfmt") }, "--repo", tmp);

		Assert.Equal(2, code);
		Assert.Contains("can't run shfmt", stderr, StringComparison.Ordinal);
		Assert.Contains("https://github.com/mvdan/sh/releases", stderr, StringComparison.Ordinal);
		Assert.DoesNotContain("references/", stderr, StringComparison.Ordinal);
	}

	public static TheoryData<string, string> MainShfmtHangsFailsCases => new()
	{
		{ "version", "shfmt --version didn't answer in 60 s" },
		{ "parse", "shfmt didn't parse a script in 60 s" },
	};

	[Theory]
	[MemberData(nameof(MainShfmtHangsFailsCases))]
	public void Main_ShfmtHangs_Fails(string call, string message)
	{
		MakeRepo(tmp, new() { ["scripts/x.sh"] = ToldScript });
		var checker = new GhRepoChecker
		{
			RunProcess = run => (run.Arguments[0] == "--version") == (call == "version")
				? throw new TimeoutException($"{run.Program} didn't exit in {run.Timeout}")
				: GhRepoChecker.RunProcessDefault(run),
		};

		var (code, _, stderr) = Run(checker, "--repo", tmp);

		Assert.Equal(2, code);
		Assert.Contains(message, stderr, StringComparison.Ordinal);
	}

	[Fact]
	public void Main_ShfmtCantBeStartedToParse_Fails()
	{
		MakeRepo(tmp, new() { ["scripts/x.sh"] = ToldScript });
		var checker = new GhRepoChecker
		{
			RunProcess = run => run.Arguments[0] != "--version" ? throw new UnauthorizedAccessException("Permission denied") : GhRepoChecker.RunProcessDefault(run),
		};

		var (code, _, stderr) = Run(checker, "--repo", tmp);

		Assert.Equal(2, code);
		Assert.Contains("can't run shfmt to parse a script", stderr, StringComparison.Ordinal);
	}
}
