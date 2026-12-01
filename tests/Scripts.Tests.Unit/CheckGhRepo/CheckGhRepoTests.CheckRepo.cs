using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

using Baseline.GhRepo;

namespace Baseline.Tests;

// check_repo(): which files of a repository are checked, by what path each is reported, and the symlinks it refuses.
public sealed partial class CheckGhRepoTests
{
	[Fact]
	public void CheckRepo_AnUntoldGhCommandInAScriptByItsRelativePath_Reports()
	{
		var found = RepoCheck(new() { ["scripts/x.sh"] = "echo\n" + UntoldScript });

		Assert.Equal(["scripts/x.sh:2: gh pr view 1"], found);
	}

	[Fact]
	public void CheckRepo_AScriptThatExportsGhRepo_Passes()
	{
		Assert.Empty(RepoCheck(new() { ["scripts/x.sh"] = ToldScript }));
	}

	public static TheoryData<string> CheckRepoShellFilesInScopeIsCheckedCases => new()
	{
		{ "scripts/x.sh" },
		{ "scripts/x.bash" },
		{ ".github/ci/prepare.sh" },
		{ "scripts/tests/y.test.sh" },
		{ ".claude/skills/mine/run.sh" },
	};

	[Theory]
	[MemberData(nameof(CheckRepoShellFilesInScopeIsCheckedCases))]
	public void CheckRepo_ShellFilesInScope_IsChecked(string name)
	{
		Assert.Equal([$"{name}:1: gh pr view 1"], RepoCheck(new() { [name] = UntoldScript }));
	}

	public static TheoryData<string> CheckRepoAnExtensionlessScriptWithAShellShebangIsCheckedCases => new()
	{
		{ "#!/usr/bin/env bash" },
		{ "#!/bin/bash" },
		{ "#!/bin/sh" },
		{ "#!/usr/bin/env sh" },
	};

	[Theory]
	[MemberData(nameof(CheckRepoAnExtensionlessScriptWithAShellShebangIsCheckedCases))]
	public void CheckRepo_AnExtensionlessScriptWithAShellShebang_IsChecked(string shebang)
	{
		var found = RepoCheck(new() { ["scripts/tool"] = $"{shebang}\n{UntoldScript}" });

		Assert.Equal(["scripts/tool:2: gh pr view 1"], found);
	}

	public static TheoryData<string> CheckRepoAnExtensionlessSkillFileThatIsntAShellScriptIsSkippedCases => new()
	{
		{ "#!/usr/bin/env python3\ngh pr view 1\n" },
		{ "#!/usr/bin/env node\ngh pr view 1\n" },
		{ "gh pr view 1\n" },
	};

	[Theory]
	[MemberData(nameof(CheckRepoAnExtensionlessSkillFileThatIsntAShellScriptIsSkippedCases))]
	public void CheckRepo_AnExtensionlessSkillFileThatIsntAShellScript_IsSkipped(string content)
	{
		Assert.Empty(RepoCheck(new() { [".claude/skills/mine/tool"] = content }));
	}

	public static TheoryData<string> CheckRepoFilesThatArentShellOrMarkdownIsSkippedCases => new()
	{
		{ "scripts/x.py" },
		{ "scripts/x.mts" },
		{ ".github/ci/list.txt" },
		{ "scripts/x.json" },
	};

	[Theory]
	[MemberData(nameof(CheckRepoFilesThatArentShellOrMarkdownIsSkippedCases))]
	public void CheckRepo_FilesThatArentShellOrMarkdown_IsSkipped(string name)
	{
		Assert.Empty(RepoCheck(new() { [name] = UntoldScript }));
	}

	[Fact]
	public void CheckRepo_AFileWithANulByteAsBashReadsIt_IsChecked()
	{
		var found = RepoCheck(new() { ["scripts/blob.sh"] = B("\0\u0001gh pr view\n") });

		Assert.Equal(["scripts/blob.sh:1: \\x01gh pr view"], found);
	}

	public static TheoryData<string> CheckRepoScriptsGithubCiAndSkillsOnlyWalksCases => new()
	{
		{ "src/x.sh" },
		{ "docs/x.md" },
		{ ".github/other/x.sh" },
		{ ".github/workflows/x.sh" },
		{ "x.sh" },
		{ ".sandcastle/x.sh" },
	};

	[Theory]
	[MemberData(nameof(CheckRepoScriptsGithubCiAndSkillsOnlyWalksCases))]
	public void CheckRepo_ScriptsGithubCiAndSkills_OnlyWalks(string name)
	{
		Assert.Empty(RepoCheck(new() { [name] = UntoldScript }));
	}

	public static TheoryData<string> CheckRepoNodeModulesOrGitDoesntWalkCases => new()
	{
		{ "scripts/node_modules/p/x.sh" },
		{ ".claude/skills/node_modules/p/SKILL.md" },
		{ ".github/ci/node_modules/x.sh" },
		{ "scripts/.git/x.sh" },
	};

	[Theory]
	[MemberData(nameof(CheckRepoNodeModulesOrGitDoesntWalkCases))]
	public void CheckRepo_NodeModulesOrGit_DoesntWalk(string name)
	{
		Assert.Empty(RepoCheck(new() { [name] = UntoldScript }));
	}

	[Fact]
	public void CheckRepo_ASymlinkOutOfTheRepo_DoesntFollow()
	{
		var outside = MakeRepo(Path.Join(tmp, "outside"), new() { ["x.sh"] = UntoldScript, ["dir/y.sh"] = UntoldScript });
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/ok.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "link.sh"), Path.Join(outside, "x.sh"));
		Link(Path.Join(repo, "scripts", "linked"), Path.Join(outside, "dir"), directory: true);

		var found = Check(repo);

		Assert.Equal(["scripts/link.sh", "scripts/linked"], RefusedNames(found));
		Assert.DoesNotContain(found, entry => entry.Contains("gh pr view", StringComparison.Ordinal));
	}

	[Fact]
	public void CheckRepo_ARepoWithoutAnyFolderInScope_Passes()
	{
		Assert.Empty(RepoCheck(new() { ["README.md"] = UntoldScript }));
	}

	[Fact]
	public void CheckRepo_EachFileWithItsOwnPath_Reports()
	{
		var found = RepoCheck(new()
		{
			["scripts/a.sh"] = UntoldScript,
			["scripts/b.sh"] = ToldScript,
			[".github/ci/prepare.sh"] = "echo\ngh issue list\n",
			[".claude/skills/mine/SKILL.md"] = "Run `gh pr list`.\n",
		});

		Assert.Equal(
			[".claude/skills/mine/SKILL.md:1: Run `gh pr list`.", ".github/ci/prepare.sh:2: gh issue list", "scripts/a.sh:1: gh pr view 1"],
			found.Order(StringComparer.Ordinal));
	}

	public static TheoryData<string> CheckRepoEveryScriptAndSkillInScopeIsCheckedCases => new()
	{
		{ "scripts/check-branch-name.sh" },
		{ "scripts/check-pr-title.sh" },
		{ "scripts/check-git-hooks.sh" },
		{ "scripts/lint-edited-file.sh" },
		{ "scripts/sync-copilot-review.sh" },
		{ "scripts/watch-pr.sh" },
		{ "scripts/cleanup.sh" },
		{ "scripts/work-issue.sh" },
		{ "scripts/tests/check-branch-name.test.sh" },
		{ "scripts/tests/sync-copilot-review.test.sh" },
		{ "scripts/tests/other.test.sh" },
		{ "scripts/other.sh" },
		{ ".claude/skills/README.md" },
		{ ".claude/skills/mine/SKILL.md" },
		{ ".claude/skills/pre-push-review/SKILL.md" },
		{ ".claude/skills/pre-push-review/references/more.md" },
		{ ".claude/skills/hardening-review/SKILL.md" },
	};

	[Theory]
	[MemberData(nameof(CheckRepoEveryScriptAndSkillInScopeIsCheckedCases))]
	public void CheckRepo_EveryScriptAndSkillInScope_IsChecked(string name)
	{
		var found = RepoCheck(new() { [name] = name.EndsWith(".md", StringComparison.Ordinal) ? "`gh pr view 1`\n" : UntoldScript });

		Assert.Equal([name], found.Select(line => line.Split(':')[0]));
	}

	[Fact]
	public void CheckRepo_SkillsLineByLineButScriptsWithTheirExport_IsChecked()
	{
		const string text = "export GH_REPO=o/r\ngh pr view 1\n";

		var found = RepoCheck(new() { ["scripts/x.sh"] = text, ["scripts/x.md"] = $"```bash\n{text}```\n" });

		Assert.Equal(["scripts/x.md:3: gh pr view 1"], found);
	}

	[Fact]
	public void CheckRepo_NoProcessButShfmt_Starts()
	{
		MakeRepo(tmp, new() { ["scripts/x.sh"] = UntoldScript, [".claude/skills/mine/SKILL.md"] = "`gh pr list`\n" });
		var started = new List<string>();
		var checker = new GhRepoChecker
		{
			RunProcess = call =>
			{
				started.Add(string.Join(' ', [call.Program, .. call.Arguments]));
				return GhRepoChecker.RunProcessDefault(call);
			},
		};

		var found = checker.CheckRepo(tmp);

		Assert.Equal(2, found.Count);
		Assert.Equal(["shfmt --version", "shfmt -ln bash --to-json"], started);
	}

	[Fact]
	public void CheckRepo_ARepoOf200SmallFiles_Passes()
	{
		var files = new Dictionary<string, object>();
		for (var i = 0; i < 100; i++)
		{
			files[$"scripts/s{i}.sh"] = ToldScript;
			files[$".claude/skills/s{i}/SKILL.md"] = $"# Skill {i}\n\nUse the gh CLI.\n";
		}

		Assert.Empty(RepoCheck(files));
	}

	public static TheoryData<string> CheckRepoAnExtensionlessSkillFileWithoutAShellShebangThatHoldsAGhLineIsSkippedCases => new()
	{
		{ "\ngh pr view 1\n" },
		{ "# notes\ngh pr view 1\n" },
		{ " #!/bin/bash\ngh pr view 1\n" },
	};

	[Theory]
	[MemberData(nameof(CheckRepoAnExtensionlessSkillFileWithoutAShellShebangThatHoldsAGhLineIsSkippedCases))]
	public void CheckRepo_AnExtensionlessSkillFileWithoutAShellShebangThatHoldsAGhLine_IsSkipped(string content)
	{
		Assert.Empty(RepoCheck(new() { [".claude/skills/mine/tool"] = content }));
	}

	[Fact]
	public void CheckRepo_AnExtensionlessFileWhoseShebangIsShellAndWhoseGhLineFollowsBlankLines_IsChecked()
	{
		var found = RepoCheck(new() { ["scripts/tool"] = "#!/bin/bash\n\n" + UntoldScript });

		Assert.Equal(["scripts/tool:3: gh pr view 1"], found);
	}

	[Fact]
	public void CheckRepo_APlaceholderRepositoryInASkillByItsRelativePath_IsRefused()
	{
		var found = RepoCheck(new() { [".claude/skills/mine/SKILL.md"] = "# Mine\n\n```bash\ngh issue list --repo <owner>/<repo>\n```\n" });

		Assert.Equal([".claude/skills/mine/SKILL.md:4: gh issue list --repo <owner>/<repo>"], found);
	}

	[Fact]
	public void CheckRepo_AnUntoldGhInAScriptWithANulAfter100Bytes_IsRefused()
	{
		var found = RepoCheck(new() { ["scripts/x.sh"] = NulScript(B("gh pr view 1\n")) });

		Assert.Equal(["scripts/x.sh:4: gh pr view 1"], found);
	}

	[Fact]
	public void CheckRepo_AScriptWithANulAfter100BytesWhoseGhLinesAreTold_Passes()
	{
		Assert.Empty(RepoCheck(new() { ["scripts/x.sh"] = NulScript(B("export GH_REPO=o/r\ngh pr view 1\n")) }));
	}

	[Fact]
	public void CheckRepo_AnUntoldGhInASkillWithANulAfter100Bytes_IsRefused()
	{
		var skill = B("# Skill\n" + R("padding ", 14) + "\0\n```bash\ngh pr view 1\n```\n");

		var found = RepoCheck(new() { [".claude/skills/mine/SKILL.md"] = skill });

		Assert.Equal([".claude/skills/mine/SKILL.md:4: gh pr view 1"], found);
	}

	public static TheoryData<string> CheckRepoAShellFileByItsSuffixInLowerCaseAndZshIsCheckedCases => new()
	{
		{ "scripts/up.SH" },
		{ "scripts/up.Sh" },
		{ "scripts/x.BASH" },
		{ "scripts/z.zsh" },
		{ "scripts/z.ZSH" },
		{ ".github/ci/up.SH" },
		{ ".github/ci/z.zsh" },
	};

	[Theory]
	[MemberData(nameof(CheckRepoAShellFileByItsSuffixInLowerCaseAndZshIsCheckedCases))]
	public void CheckRepo_AShellFileByItsSuffixInLowerCaseAndZsh_IsChecked(string name)
	{
		Assert.Equal([$"{name}:1: gh pr view 1"], RepoCheck(new() { [name] = UntoldScript }));
	}

	[Fact]
	public void CheckRepo_AMarkdownFileByItsSuffixInLowerCase_IsChecked()
	{
		var found = RepoCheck(new() { [".claude/skills/mine/SKILL.MD"] = "`gh pr view 1`\n" });

		Assert.Equal([".claude/skills/mine/SKILL.MD:1: `gh pr view 1`"], found);
	}

	public static TheoryData<string, string> CheckRepoEveryExtensionlessFileUnderScriptsAndGithubCiAsShellTreatsCases => new()
	{
		{ "gh pr view 1\n", "scripts/noext" },
		{ "gh pr view 1\n", "scripts/tests/noext" },
		{ "gh pr view 1\n", ".github/ci/noext" },
		{ "\ngh pr view 1\n", "scripts/noext" },
		{ "\ngh pr view 1\n", "scripts/tests/noext" },
		{ "\ngh pr view 1\n", ".github/ci/noext" },
		{ "#!/usr/bin/env python3\ngh pr view 1\n", "scripts/noext" },
		{ "#!/usr/bin/env python3\ngh pr view 1\n", "scripts/tests/noext" },
		{ "#!/usr/bin/env python3\ngh pr view 1\n", ".github/ci/noext" },
		{ "# notes\ngh pr view 1\n", "scripts/noext" },
		{ "# notes\ngh pr view 1\n", "scripts/tests/noext" },
		{ "# notes\ngh pr view 1\n", ".github/ci/noext" },
	};

	[Theory]
	[MemberData(nameof(CheckRepoEveryExtensionlessFileUnderScriptsAndGithubCiAsShellTreatsCases))]
	public void CheckRepo_EveryExtensionlessFileUnderScriptsAndGithubCiAsShell_Treats(string content, string name)
	{
		var found = RepoCheck(new() { [name] = content });

		Assert.Equal([name], found.Select(entry => entry.Split(':')[0]));
	}

	[Fact]
	public void CheckRepo_AnExtensionlessFileUnderScriptsWhoseGhLinesAreTold_Passes()
	{
		Assert.Empty(RepoCheck(new() { ["scripts/noext"] = ToldScript, [".github/ci/noext"] = ToldScript }));
	}

	[Fact]
	public void CheckRepo_TheShebangTestForAnExtensionlessFileUnderSkills_Keeps()
	{
		var found = RepoCheck(new() { [".claude/skills/mine/plain"] = UntoldScript, [".claude/skills/mine/tool"] = "#!/bin/bash\n" + UntoldScript });

		Assert.Equal([".claude/skills/mine/tool:2: gh pr view 1"], found);
	}

	[Fact]
	public void CheckRepo_AScriptsFolderThatIsASymlinkOutOfTheRepo_IsRefused()
	{
		var outside = MakeRepo(Path.Join(tmp, "elsewhere"), new() { ["x.sh"] = UntoldScript });
		var repo = Directory.CreateDirectory(Path.Join(tmp, "repo")).FullName;
		Link(Path.Join(repo, "scripts"), outside, directory: true);

		Assert.Equal(["scripts"], RefusedNames(Check(repo)));
	}

	public static TheoryData<string> CheckRepoAScopeFolderThatIsASymlinkOutOfTheRepoIsRefusedCases => new()
	{
		{ ".github/ci" },
		{ ".claude/skills" },
	};

	[Theory]
	[MemberData(nameof(CheckRepoAScopeFolderThatIsASymlinkOutOfTheRepoIsRefusedCases))]
	public void CheckRepo_AScopeFolderThatIsASymlinkOutOfTheRepo_IsRefused(string folder)
	{
		var outside = MakeRepo(Path.Join(tmp, "elsewhere"), new() { ["x.sh"] = ToldScript });
		var repo = Path.Join(tmp, "repo");
		Directory.CreateDirectory(Path.GetDirectoryName(Path.Join(repo, folder))!);
		Link(Path.Join(repo, folder), outside, directory: true);

		Assert.Equal([folder], RefusedNames(Check(repo)));
	}

	[Fact]
	public void CheckRepo_ASymlinkedFileOutOfTheRepoEvenWhenItsTargetIsTold_IsRefused()
	{
		var outside = MakeRepo(Path.Join(tmp, "elsewhere"), new() { ["x.sh"] = ToldScript });
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/ok.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "link.sh"), Path.Join(outside, "x.sh"));

		Assert.Equal(["scripts/link.sh"], RefusedNames(Check(repo)));
	}

	[Fact]
	public void CheckRepo_ASymlinkedFolderOutOfTheRepoInsideAScopeFolder_IsRefused()
	{
		var outside = MakeRepo(Path.Join(tmp, "elsewhere"), new() { ["y.sh"] = ToldScript });
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/ok.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "linked"), outside, directory: true);

		Assert.Equal(["scripts/linked"], RefusedNames(Check(repo)));
	}

	[Fact]
	public void CheckRepo_ADanglingSymlink_IsRefused()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/ok.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "dangling.sh"), Path.Join(repo, "missing.sh"));

		Assert.Equal(["scripts/dangling.sh"], RefusedNames(Check(repo)));
	}

	[Fact]
	public void CheckRepo_ASymlinkThatPointsAtItself_IsRefused()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/ok.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "a"), "a");

		Assert.Equal(["scripts/a"], RefusedNames(Check(repo)));
	}

	[Fact]
	public void CheckRepo_TwoSymlinksThatPointAtEachOtherAsFilesAndAsFolders_IsRefused()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/ok.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "a"), "b");
		Link(Path.Join(repo, "scripts", "b"), "a");
		Link(Path.Join(repo, "scripts", "c"), "d", directory: true);
		Link(Path.Join(repo, "scripts", "d"), "c", directory: true);

		Assert.Equal(["scripts/a", "scripts/b", "scripts/c", "scripts/d"], RefusedNames(Check(repo)));
	}

	[Fact]
	public void CheckRepo_ASymlinkWhoseResolveRaisesALoopError_IsRefused()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/ok.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "a"), "a");
		var checker = new GhRepoChecker
		{
			Resolve = path => Path.GetFileName(path) == "a" ? throw new IOException($"Symlink loop from {path}") : GhRepoChecker.ResolvePath(path),
		};

		Assert.Equal(["scripts/a"], RefusedNames(checker.CheckRepo(repo)));
	}

	[Fact]
	public void CheckRepo_ADanglingSymlinkedFolder_IsRefused()
	{
		var repo = Directory.CreateDirectory(Path.Join(tmp, "repo")).FullName;
		Link(Path.Join(repo, "scripts"), Path.Join(tmp, "missing"), directory: true);

		Assert.Equal(["scripts"], RefusedNames(Check(repo)));
	}

	[Fact]
	public void CheckRepo_ASymlinkToAFileInsideTheRoot_Passes()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/real.sh"] = ToldScript, ["lib/real.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "link.sh"), Path.Join(repo, "scripts", "real.sh"));
		Link(Path.Join(repo, "scripts", "relative.sh"), "../lib/real.sh");

		Assert.Empty(Check(repo));
	}

	[Fact]
	public void CheckRepo_ASymlinkedFolderInsideTheRoot_Passes()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/real/x.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "linked"), Path.Join(repo, "scripts", "real"), directory: true);

		Assert.Empty(Check(repo));
	}

	[Fact]
	public void CheckRepo_TheTargetOfASymlinkInsideTheRootAsItself_Walks()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/real.sh"] = UntoldScript });
		Link(Path.Join(repo, "scripts", "link.sh"), Path.Join(repo, "scripts", "real.sh"));

		var found = Check(repo);

		Assert.Contains("scripts/real.sh:1: gh pr view 1", found);
		Assert.Contains(string.Join(',', RefusedNames(found)), (string[])["scripts/link.sh,scripts/real.sh", "scripts/real.sh"]);
	}

	[Fact]
	public void CheckRepo_TheRealFolderASymlinkSortingBeforeItPointsAt_IsChecked()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { [".claude/skills/zzz/run.sh"] = UntoldScript });
		Link(Path.Join(repo, ".claude", "skills", "hardening-review"), "zzz", directory: true);

		Assert.Equal([".claude/skills/zzz/run.sh:1: gh pr view 1"], Check(repo));
	}

	[Fact]
	public void CheckRepo_AFolderOutsideTheScopeThatASymlinkInScopePointsAt_IsChecked()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["docs/x/run.sh"] = UntoldScript, ["scripts/ok.sh"] = ToldScript });
		Directory.CreateDirectory(Path.Join(repo, ".claude", "skills"));
		Link(Path.Join(repo, ".claude", "skills", "pre-push-review"), "../../docs/x", directory: true);

		Assert.Equal(["docs/x/run.sh:1: gh pr view 1"], Check(repo));
	}

	[Fact]
	public void CheckRepo_AFileReachedByTwoPathsOnce_Reports()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/real/run.sh"] = UntoldScript });
		Link(Path.Join(repo, "scripts", "alias"), "real", directory: true);
		Link(Path.Join(repo, "scripts", "run2.sh"), "real/run.sh");

		Assert.Equal(["scripts/real/run.sh:1: gh pr view 1"], Check(repo));
	}

	[Fact]
	public void CheckRepo_LineBreaksInAFileName_Escapes()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/a\n::error::b.sh"] = UntoldScript });

		Assert.Equal(["scripts/a\\n::error::b.sh:1: gh pr view 1"], Check(repo));
	}

	[Fact]
	public void CheckRepo_LineBreaksInTheNameOfASymlinkItRefuses_Escapes()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/ok.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "a\r::error::b"), Path.Join(tmp, "nowhere"));

		Assert.Equal(["scripts/a\\r::error::b: a symlink to nothing"], Check(repo));
	}

	// A file is reported by its real path, so a symlink in scope can name a file anywhere in the repo. One whose name, leading blanks
	// aside, starts with :: would start a workflow command (the runner trims the line's start, then looks for ::), so it's printed as
	// ./<name>. The Python printed the name as it is: this is a deliberate change from it (parity case 206).
	public static TheoryData<string> CheckRepoATargetNamedLikeAWorkflowCommandIsPrintedAsADotPathCases => new()
	{
		"::error::spoofed.md",
		"::add-mask::x.md",
		" ::warning::x.md",
		"\t::stop-commands::x.md",
	};

	[Theory]
	[MemberData(nameof(CheckRepoATargetNamedLikeAWorkflowCommandIsPrintedAsADotPathCases))]
	public void CheckRepo_ATargetNamedLikeAWorkflowCommand_IsPrintedAsADotPath(string name)
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { [name] = "```bash\ngh pr view 1\n```\n", ["scripts/ok.sh"] = ToldScript });
		Link(Path.Join(repo, "scripts", "x.md"), Path.Join("..", name));

		var found = Assert.Single(Check(repo));

		Assert.Equal($"./{name}:2: gh pr view 1", found);
		Assert.False(found.TrimStart().StartsWith("::", StringComparison.Ordinal), found);
	}

	// The runner's older command form, ##[name]data, is read anywhere in a line, so a file name or a line that holds ##[ prints it as
	// #\x23[, in the escapes' style.
	[Fact]
	public void CheckRepo_AFileNameOrLineHoldingTheOlderCommandForm_PrintsItEscaped()
	{
		var repo = MakeRepo(Path.Join(tmp, "repo"), new() { ["scripts/##[warning]x.sh"] = "gh pr view 1 # ##[error]spoofed\n" });

		var found = Assert.Single(Check(repo));

		Assert.Equal("scripts/#\\x23[warning]x.sh:1: gh pr view 1 # #\\x23[error]spoofed", found);
	}

	public static TheoryData<string, string> TextNotALogCommandCases => new()
	{
		{ "::error::x.sh:1: gh", "./::error::x.sh:1: gh" },
		{ " \t::error::x", "./ \t::error::x" },
		{ "scripts/::error::x.sh:1: gh", "scripts/::error::x.sh:1: gh" },
		{ ":x.sh:1: gh", ":x.sh:1: gh" },
		{ "./::x", "./::x" },
	};

	// Every line main prints passes through it, the directory mode's too, where a root of . reports a file by its bare name.
	[Theory]
	[MemberData(nameof(TextNotALogCommandCases))]
	public void Text_NotALogCommand_PrefixesALineThatWouldStartOne(string line, string expected)
	{
		Assert.Equal(expected, Text.NotALogCommand(line));
	}

	[Fact]
	public void Text_ForLog_EscapesTheOlderCommandFormAnywhere()
	{
		Assert.Equal("a#\\x23[error]b ##\\x23[x] #\\x23[", Text.ForLog("a##[error]b ###[x] ##["));
	}
}
