using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

using Baseline.GhRepo;

namespace Baseline.Tests;

// untold(): a script's gh commands, each told its repository or refused, line by line as bash reads them.
public sealed partial class CheckGhRepoTests
{
	public static TheoryData<string, int> UntoldAGhCommandNotToldItsRepositoryIsRefusedCases => new()
	{
		{ "#!/usr/bin/env bash\ngh pr view 1\n", 2 },
		{ "gh issue list\n", 1 },
		{ "gh api repos/{owner}/{repo}/pulls\n", 1 },
		{ "echo \"$(gh pr view --json number)\"\n", 1 },
		{ "gh pr view 1 --repo o/r\n", 1 },
		{ "gh pr view 1\nexport GH_REPO=o/r\n", 1 },
		{ "export GH_REPO=\nexport GH_REPO=''\ngh pr view 1\n", 3 },
		{ "GH_REPO= gh pr view 1\n", 1 },
		{ "GH_REPO=o/r echo; gh pr view 1\n", 1 },
		{ "export GH_REPO=o/r && gh pr view 1\n", 1 },
		{ "gh \\\n  pr view 1\n", 1 },
		{ "if command -v gh\n", 1 },
		{ "gh \"$@\"\n", 1 },
		{ "gh $sub view 1\n", 1 },
		{ "gh \"${args[@]}\"\n", 1 },
		{ "gh_() { (cd \"$primary\" && gh \"$@\"); }\ngh_ pr view 1\n", 1 },
		{ "export GH_REPO=\"$GITHUB_REPOSITORY\"\ngh pr view 1\n", 2 },
		{ "export GH_REPO=$repo\ngh pr view 1\n", 2 },
		{ "GH_REPO=\"$repo\" gh api repos/{owner}/{repo}/pulls\n", 1 },
		{ "export GH_REPO=o/r\ngh_() { gh \"$@\"; }\ngh_ repo view --json name\n", 2 },
		{ "export GH_REPO=o/r\ngh $sub view\n", 2 },
		{ "echo x\u2028export GH_REPO=o/r\ngh pr view 1\n", 2 },
		{ "echo x\u000cexport GH_REPO=o/r\ngh pr view 1\n", 2 },
		{ "export GH_REPO=o/r\ngh 2>/dev/null repo view --json name\n", 2 },
		{ "export GH_REPO=o/r\ngh >\"$log\" repo edit o\n", 2 },
		{ "export GH_REPO=o/r\ngh {repo,} view\n", 2 },
		{ "export GH_REPO=o/r\nGH_REPO= gh pr view 1\n", 2 },
		{ "export GH_REPO=o/r\nunset GH_REPO\ngh pr view 1\n", 3 },
		{ "export GH_REPO=o/r\nGH_REPO=\"$repo\"\ngh pr view 1\n", 3 },
		{ "export GH_REPO=o/r\nsubprocess.run([\"gh\", \"pr\", \"view\"])\n", 2 },
		{ "if [[ -n \"${CI:-}\" ]]; then\n  export GH_REPO=o/r\nfi\ngh pr view 1\n", 4 },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhCommandNotToldItsRepositoryIsRefusedCases))]
	public void Untold_AGhCommandNotToldItsRepository_IsRefused(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	public static TheoryData<string> UntoldAGhCommandToldItsRepositoryIsAcceptedCases => new()
	{
		{ "export GH_REPO=\"${GITHUB_REPOSITORY:?}\"\ngh pr view 1\n" },
		{ "export GH_REPO=${GITHUB_REPOSITORY:?set it}\ngh pr view 1\n" },
		{ "export GH_REPO=o/r  # the repository\ngh issue list\n" },
		{ "GH_REPO=o/r gh pr view 1\n" },
		{ "GH_REPO=\"${repo:?}\" gh api repos/{owner}/{repo}/pulls\n" },
		{ "export GH_REPO=o/r\nif command -v gh\n" },
		{ "echo \"needs gh.\"\n" },
		{ "export GH_REPO=o/r\ncat > \"$work/bin/gh\" <<EOF\n" },
		{ "export GH_REPO=o/r\nchmod +x \"$work/bin/gh\"\n" },
		{ "export GH_REPO=o/r\necho \"check.sh: needs gh\"\n" },
		{ "export GH_REPO=o/r\nfor t in \"gh\" jq; do\n" },
		{ "export GH_REPO=o/r\ncommand -v gh >/dev/null || exit 1\n" },
		{ "export GH_REPO=o/r\ncommand -v gh &>/dev/null\n" },
		{ "export GH_REPO=o/r\nGH_REPO=o/s gh pr view 1\ngh pr view 2\n" },
		{ "# gh pr view 1 is how you'd look\n" },
		{ "echo hi\n" },
		{ "neigh pr\nhigh api\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhCommandToldItsRepositoryIsAcceptedCases))]
	public void Untold_AGhCommandToldItsRepository_IsAccepted(string text)
	{
		Assert.Empty(Untold(text));
	}

	public static TheoryData<string> UntoldGhRepoNamingItsRepositoryIsAcceptedCases => new()
	{
		{ "gh repo view o/r\n" },
		{ "gh repo view \"${repo:?}\"\n" },
		{ "gh repo edit o/r --enable-auto-merge\n" },
		{ "gh repo list mpaulosky\n" },
		{ "gh repo gitignore list\n" },
		{ "gh repo license view mit\n" },
		{ "export GH_REPO=o/r\ngh repo rename new-name\n" },
		{ "GH_REPO=o/r gh repo deploy-key list\n" },
		{ "gh repo create o/r --private\n" },
		{ "gh repo clone o/r\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldGhRepoNamingItsRepositoryIsAcceptedCases))]
	public void Untold_GhRepoNamingItsRepository_IsAccepted(string text)
	{
		Assert.Empty(Untold(text));
	}

	public static TheoryData<string, int> UntoldGhRepoWithoutItsRepositoryIsRefusedCases => new()
	{
		{ "gh repo view\n", 1 },
		{ "gh repo view --json name\n", 1 },
		{ "gh repo\n", 1 },
		{ "export GH_REPO=o/r\ngh repo view\n", 2 },
		{ "GH_REPO=o/r gh repo view --json name\n", 1 },
		{ "gh repo edit -R o/r --enable-auto-merge\n", 1 },
		{ "gh repo view --repo=o/r\n", 1 },
		{ "gh repo view \"$repo\"\n", 1 },
		{ "gh repo rename new-name\n", 1 },
	};

	[Theory]
	[MemberData(nameof(UntoldGhRepoWithoutItsRepositoryIsRefusedCases))]
	public void Untold_GhRepoWithoutItsRepository_IsRefused(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	[Fact]
	public void Untold_TheFileAndLine_Names()
	{
		var found = Untold("echo\ngh pr view 1\n", "check.sh");

		Assert.Equal([$"{Path.Join(tmp, "check.sh")}:2: gh pr view 1"], found);
	}

	public static TheoryData<string> UntoldLinesAsBashDoesCountsCases => new()
	{
		{ "\u000c" },
		{ "\u000b" },
		{ "\u001c" },
		{ "\u0085" },
		{ "\u2028" },
	};

	[Theory]
	[MemberData(nameof(UntoldLinesAsBashDoesCountsCases))]
	public void Untold_LinesAsBashDoes_Counts(string separator)
	{
		var found = Untold($"echo a{separator}b\ngh pr view 1\n", "check.sh");

		Assert.Equal([$"{Path.Join(tmp, "check.sh")}:2: gh pr view 1"], found);
	}

	[Fact]
	public void Untold_CrlfLineEndings_Reads()
	{
		var found = Untold("export GH_REPO=o/r\r\ngh pr view 1\r\ngh repo view\r\n", "check.sh");

		Assert.Equal([$"{Path.Join(tmp, "check.sh")}:3: gh repo view"], found);
	}

	[Fact]
	public void Untold_AScriptThatIsntUtf8_Reads()
	{
		var path = WriteBytes("check.sh", B("# caf\u00e9\ngh pr view 1\n"));

		var found = new GhRepoChecker().Untold(path);

		Assert.Equal([$"{path}:2: gh pr view 1"], found);
	}

	[Fact]
	public void Untold_AFileWithANulByteAsBashDoesWithTheNulRemoved_Reads()
	{
		var path = WriteBytes("blob", B("\0\u0001gh pr view\n"));

		var found = new GhRepoChecker().Untold(path);

		Assert.Equal([$"{path}:1: \\x01gh pr view"], found);
	}

	public static TheoryData<string> UntoldALineMarkedGhRepoOkAndAFolderNamedGhIsSkippedCases => new()
	{
		{ "command -v gh >/dev/null || exit 1 # gh-repo: ok\n" },
		{ "echo \"needs gh\" #gh-repo: ok\n" },
		{ "cat ~/.config/gh/hosts.yml\n" },
		{ "ls /root/.config/gh/\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldALineMarkedGhRepoOkAndAFolderNamedGhIsSkippedCases))]
	public void Untold_ALineMarkedGhRepoOkAndAFolderNamedGh_IsSkipped(string text)
	{
		Assert.Empty(Untold(text));
	}

	public static TheoryData<string, int> UntoldAGhCommandWithoutTheMarkerOnItsOwnLineIsRefusedCases => new()
	{
		{ "command -v gh >/dev/null\n", 1 },
		{ "echo gh-repo: ok; gh pr view 1\n", 1 },
		{ "gh pr view 1 # gh-repo: okay\n", 1 },
		{ "# gh-repo: ok\ngh pr view 1\n", 2 },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhCommandWithoutTheMarkerOnItsOwnLineIsRefusedCases))]
	public void Untold_AGhCommandWithoutTheMarkerOnItsOwnLine_IsRefused(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	public static TheoryData<string> UntoldALookupLineEndingInOrOrAndBeforeTheExportIsAcceptedCases => new()
	{
		{ "command -v gh >/dev/null 2>&1 ||\n  exit 1\nexport GH_REPO=o/r\ngh pr view 1\n" },
		{ "command -v gh >/dev/null 2>&1 &&\n  echo found\nexport GH_REPO=o/r\ngh pr view 1\n" },
		{ "command -v gh ||\n  exit 1\nexport GH_REPO=o/r\ngh pr view 1\n" },
		{ "command -v gh &>/dev/null &&\n  echo found\nexport GH_REPO=o/r\ngh pr view 1\n" },
		{ "command -v gh >/dev/null 2>&1 ||   \n  exit 1\nexport GH_REPO=o/r\ngh pr view 1\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldALookupLineEndingInOrOrAndBeforeTheExportIsAcceptedCases))]
	public void Untold_ALookupLineEndingInOrOrAndBeforeTheExport_IsAccepted(string text)
	{
		Assert.Empty(Untold(text));
	}

	public static TheoryData<string, int> UntoldAGhLineThatGoesOnByPipeOrBackslashOrHasASubcommandIsRefusedCases => new()
	{
		{ "command -v gh |\n  cat\nexport GH_REPO=o/r\ngh pr view 1\n", 1 },
		{ "command -v gh >/dev/null 2>&1 |\n  cat\nexport GH_REPO=o/r\ngh pr view 1\n", 1 },
		{ "command -v gh \\\n  >/dev/null\nexport GH_REPO=o/r\ngh pr view 1\n", 1 },
		{ "command -v gh >/dev/null 2>&1 \\\n  || exit 1\nexport GH_REPO=o/r\ngh pr view 1\n", 1 },
		{ "gh pr view 1 ||\n  exit 1\nexport GH_REPO=o/r\n", 1 },
		{ "gh pr view 1 &&\n  echo\nexport GH_REPO=o/r\n", 1 },
		{ "command -v gh ||\n  exit 1\ngh pr view 1\n", 3 },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhLineThatGoesOnByPipeOrBackslashOrHasASubcommandIsRefusedCases))]
	public void Untold_AGhLineThatGoesOnByPipeOrBackslashOrHasASubcommand_IsRefused(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	public static TheoryData<string> UntoldAGhPrefixedByAssignmentsAndAToldGhRepoIsAcceptedCases => new()
	{
		{ "GH_REPO=o/r GH_TOKEN=x gh pr view 1\n" },
		{ "GH_TOKEN=x GH_REPO=o/r gh pr view 1\n" },
		{ "GH_REPO=o/r GH_TOKEN=x GH_HOST=github.com gh pr list\n" },
		{ "GH_TOKEN=x GH_REPO=o/r GH_HOST=github.com gh api repos/{owner}/{repo}/pulls\n" },
		{ "GH_REPO=\"${repo:?}\" GH_TOKEN=\"$token\" gh pr view 1\n" },
		{ "GH_REPO= GH_REPO=o/r gh pr view 1\n" },
		{ "GH_REPO=o/r GH_TOKEN=x gh repo view o/r\n" },
		{ "GH_REPO=o/r GH_TOKEN=x GH_REPO=o/s gh pr view 1\n" },
		{ "export GH_REPO=o/r\nGH_REPO=o/s GH_TOKEN=x gh pr view 1\ngh pr view 2\n" },
		{ "export GH_REPO=o/r\nGH_TOKEN=x gh pr view 1\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhPrefixedByAssignmentsAndAToldGhRepoIsAcceptedCases))]
	public void Untold_AGhPrefixedByAssignmentsAndAToldGhRepo_IsAccepted(string text)
	{
		Assert.Empty(Untold(text));
	}

	public static TheoryData<string, int> UntoldAGhWhoseAssignmentsDontNameARepositoryOrEndAtAWrapperIsRefusedCases => new()
	{
		{ "GH_REPO=o/r GH_REPO= gh pr view 1\n", 1 },
		{ "GH_REPO=o/r GH_REPO=\"$repo\" gh pr view 1\n", 1 },
		{ "GH_REPO=\"$repo\" GH_TOKEN=x gh pr view 1\n", 1 },
		{ "GH_REPO= GH_TOKEN=x gh pr view 1\n", 1 },
		{ "GH_TOKEN=x GH_REPO= gh pr view 1\n", 1 },
		{ "export GH_REPO=o/r\nGH_REPO= GH_TOKEN=x gh pr view 1\n", 2 },
		{ "GH_REPO=o/r GH_TOKEN=x gh repo view\n", 1 },
		{ "GH_REPO=o/r GH_TOKEN=x env gh pr view 1\n", 1 },
		{ "GH_REPO=o/r env gh pr view 1\n", 1 },
		{ "GH_REPO=o/r GH_TOKEN=x sudo gh pr view 1\n", 1 },
		{ "GH_REPO=o/r GH_TOKEN=x echo; gh pr view 1\n", 1 },
		{ "GH_REPO=o/r GH_TOKEN=x echo && gh pr view 1\n", 1 },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhWhoseAssignmentsDontNameARepositoryOrEndAtAWrapperIsRefusedCases))]
	public void Untold_AGhWhoseAssignmentsDontNameARepositoryOrEndAtAWrapper_IsRefused(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	[Fact]
	public void Untold_TheExportWhenAnAssignmentBeforeAWrapperEmptiesIt_Ends()
	{
		const string text = "export GH_REPO=o/r\nGH_REPO= GH_TOKEN=x env true\ngh pr view 1\n";

		AssertRefusedAt(Untold(text), text, 3);
	}

	public static TheoryData<string> UntoldTheBodyOfADataOnlyHeredocIsSkippedCases => new()
	{
		{ "cat <<EOF\nusage: needs gh pr view <n>\nEOF\nexport GH_REPO=o/r\ngh pr list\n" },
		{ "cat <<'EOF'\nusage: gh pr view <n>\nEOF\nexport GH_REPO=o/r\ngh pr list\n" },
		{ "cat <<\"EOF\"\nusage: gh pr view <n>\nEOF\nexport GH_REPO=o/r\ngh pr list\n" },
		{ "cat <<-EOF\n\tusage: gh pr view <n>\n\tEOF\nexport GH_REPO=o/r\ngh pr list\n" },
		{ "cat > usage.txt <<END\nRun gh pr view 1 to see it.\nEND\nexport GH_REPO=o/r\ngh pr list\n" },
		{ "cat <<EOF >&2\nneeds gh\nEOF\nexport GH_REPO=o/r\ngh pr list\n" },
		{ "usage() {\n  cat <<EOF\nneeds gh\nEOF\n}\nexport GH_REPO=o/r\ngh pr list\n" },
		{ "cat <<EOF\nline one\n\ngh pr view 1\ngh repo view\nEOF\nexport GH_REPO=o/r\ngh pr list\n" },
		{ "#!/usr/bin/env bash\ncat <<'EOF'\ngh pr view 1\nEOF\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldTheBodyOfADataOnlyHeredocIsSkippedCases))]
	public void Untold_TheBodyOfADataOnlyHeredoc_IsSkipped(string text)
	{
		Assert.Empty(Untold(text));
	}

	public static TheoryData<string, int> UntoldTheBodyOfAHeredocFedToAShellStillReadsCases => new()
	{
		{ "bash <<EOF\ngh pr view 1\nEOF\n", 2 },
		{ "sh <<EOF\ngh pr view 1\nEOF\n", 2 },
		{ "bash <<'EOF'\ngh pr view 1\nEOF\n", 2 },
		{ "bash -e <<EOF\ngh pr view 1\nEOF\n", 2 },
		{ "bash -s -- arg <<-EOF\n\tgh pr view 1\n\tEOF\n", 2 },
		{ "/bin/bash <<EOF\ngh pr view 1\nEOF\n", 2 },
		{ "export GH_REPO=o/r\nbash <<EOF\ngh repo view\nEOF\n", 3 },
		{ "export GH_REPO=o/r\nsh <<EOF\ngh \"$@\"\nEOF\n", 3 },
	};

	[Theory]
	[MemberData(nameof(UntoldTheBodyOfAHeredocFedToAShellStillReadsCases))]
	public void Untold_TheBodyOfAHeredocFedToAShell_StillReads(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	public static TheoryData<string, int> UntoldWhatAnUnquotedHeredocRunsReadsCases => new()
	{
		{ "body=$(cat <<EOF\nOpen PRs: $(gh pr list --state open)\nEOF\n)\n", 2 },
		{ "cat <<EOF\nOpen PRs: `gh pr list`\nEOF\n", 2 },
		{ "cat <<-EOF\n\tOpen: $(gh pr list)\n\tEOF\n", 2 },
		{ "cat <<EOF\nNow: $(echo $(gh pr list))\nEOF\n", 2 },
		{ "eval \"$(cat <<EOF\ngh pr view 1\nEOF\n)\"\n", 2 },
		{ "source /dev/stdin <<EOF\ngh pr view 1\nEOF\n", 2 },
		{ ". /dev/stdin <<EOF\ngh pr view 1\nEOF\n", 2 },
	};

	[Theory]
	[MemberData(nameof(UntoldWhatAnUnquotedHeredocRunsReadsCases))]
	public void Untold_WhatAnUnquotedHeredocRuns_Reads(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	public static TheoryData<string> UntoldAHeredocWhoseSubstitutionsAreToldOrNeverRunIsAcceptedCases => new()
	{
		{ "cat <<'EOF'\nOpen PRs: $(gh pr list)\nEOF\n" },
		{ "cat <<\"EOF\"\nOpen PRs: `gh pr list`\nEOF\n" },
		{ "cat <<\\EOF\nOpen PRs: $(gh pr list)\nEOF\n" },
		{ "cat <<EOF\nOpen PRs: \\$(gh pr list)\nEOF\n" },
		{ "export GH_REPO=o/r\ncat <<EOF\nOpen PRs: $(gh pr list)\nEOF\n" },
		{ "cat <<EOF\nOpen PRs: $(GH_REPO=o/r gh pr list)\nEOF\n" },
		{ "cat <<EOF\nOpen PRs: $(gh pr list) # gh-repo: ok\nEOF\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldAHeredocWhoseSubstitutionsAreToldOrNeverRunIsAcceptedCases))]
	public void Untold_AHeredocWhoseSubstitutionsAreToldOrNeverRun_IsAccepted(string text)
	{
		Assert.Empty(Untold(text));
	}

	[Fact]
	public void Untold_TheLineAfterAHeredocWithASubstitution_Judges()
	{
		const string text = "cat <<EOF\n$(date)\nEOF\ngh pr view 1\n";

		AssertRefusedAt(Untold(text), text, 4);
	}

	[Fact]
	public void Untold_TheLineAfterADataHeredocsTerminator_Judges()
	{
		const string text = "export GH_REPO=o/r\ncat <<EOF\ngh pr view 1\nEOF\ngh repo view\n";

		AssertRefusedAt(Untold(text), text, 5);
	}

	[Fact]
	public void Untold_NoExportFromTheBodyOfADataHeredoc_Takes()
	{
		const string text = "cat <<EOF\nexport GH_REPO=o/r\nEOF\ngh pr view 1\n";

		AssertRefusedAt(Untold(text), text, 4);
	}

	[Fact]
	public void Untold_NoUnsetFromTheBodyOfADataHeredoc_Takes()
	{
		Assert.Empty(Untold("export GH_REPO=o/r\ncat <<EOF\nunset GH_REPO\nEOF\ngh pr view 1\n"));
	}

	public static TheoryData<string, int> UntoldTheBodyOfAHeredocFedToAnythingButADataCommandReadsCases => new()
	{
		{ "python3 - <<'EOF'\nsubprocess.run([\"gh\", \"pr\", \"list\"])\nEOF\n", 2 },
		{ "node - <<'EOF'\nexecSync(\"gh pr list\")\nEOF\n", 2 },
		{ "ssh host <<EOF\ngh pr view 1\nEOF\n", 2 },
		{ "cat > \"$work/run.sh\" <<'EOF'\ngh pr view 1\nEOF\nbash \"$work/run.sh\"\n", 2 },
		{ "cat > run.sh <<'EOF'\ngh pr view 1\nEOF\n", 2 },
		{ "tee run.sh <<'EOF'\ngh pr view 1\nEOF\n", 2 },
		{ "cat <<'EOF' > \"$out\"\ngh pr view 1\nEOF\n", 2 },
		{ "some-tool <<EOF\ngh pr view 1\nEOF\n", 2 },
		{ "echo ok; python3 <<'PY'\nimport subprocess\nsubprocess.run(['gh', 'pr', 'view', '1'])\nPY\n", 3 },
	};

	[Theory]
	[MemberData(nameof(UntoldTheBodyOfAHeredocFedToAnythingButADataCommandReadsCases))]
	public void Untold_TheBodyOfAHeredocFedToAnythingButADataCommand_Reads(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	public static TheoryData<string, int> UntoldTheBodyOfAHeredocThatReachesAShellByAPipeOrAnAssignmentReadsCases => new()
	{
		{ "GH_TOKEN=x . /dev/stdin <<'EOF'\ngh pr view 1\nEOF\n", 2 },
		{ "GH_TOKEN=x source /dev/stdin <<'EOF'\ngh pr view 1\nEOF\n", 2 },
		{ "A=1 B=2 bash <<'EOF'\ngh pr view 1\nEOF\n", 2 },
		{ "cat <<'EOF' | \\\nbash\ngh pr list\nEOF\n", 3 },
		{ "cat <<'EOF' \\\n  | sh\ngh pr list\nEOF\n", 3 },
		{ "cat <<'EOF' |\ngh pr list\nEOF\nbash\n", 2 },
		{ "cat <<'EOF' | tee log.txt | bash\ngh pr list\nEOF\n", 2 },
	};

	[Theory]
	[MemberData(nameof(UntoldTheBodyOfAHeredocThatReachesAShellByAPipeOrAnAssignmentReadsCases))]
	public void Untold_TheBodyOfAHeredocThatReachesAShellByAPipeOrAnAssignment_Reads(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	public static TheoryData<string> UntoldTheBodyOfAHeredocFedToADataCommandIsSkippedCases => new()
	{
		{ "cat <<EOF # usage for bash\nRun gh pr list to inspect PRs.\nEOF\nexport GH_REPO=o/r\ngh pr list\n" },
		{ "cat <<EOF # sh\nneeds gh\nEOF\n" },
		{ "tee usage.txt <<EOF\nneeds gh\nEOF\n" },
		{ "tee -a /dev/stderr <<EOF\nneeds gh\nEOF\n" },
		{ ": <<'EOF'\nneeds gh\nEOF\n" },
		{ "printf '%s\\n' <<EOF\nneeds gh\nEOF\n" },
		{ "read -r -d '' usage <<'EOF'\nneeds gh\nEOF\n" },
		{ "USAGE=1 cat <<'EOF'\nneeds gh\nEOF\n" },
		{ "cat \\\n  <<'EOF'\nneeds gh\nEOF\n" },
		{ "cat <<'EOF' > usage.md\nneeds gh\nEOF\n" },
		{ "cat <<'EOF' 2>/dev/null\nneeds gh\nEOF\n" },
		{ "echo \"$(cat <<'EOF'\nneeds gh\nEOF\n)\"\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldTheBodyOfAHeredocFedToADataCommandIsSkippedCases))]
	public void Untold_TheBodyOfAHeredocFedToADataCommand_IsSkipped(string text)
	{
		Assert.Empty(Untold(text));
	}

	public static TheoryData<string, int> UntoldNoHeredocFromAQuotedOrCommentedOrArithmeticDoubleAngleTakesCases => new()
	{
		{ "printf '%s\\n' 'Example: cat <<true'\ngh pr list\ntrue\n", 2 },
		{ "echo \"cat <<true\"\ngh pr list\ntrue\n", 2 },
		{ "echo cat \\<<true\ngh pr list\ntrue\n", 2 },
		{ "# cat <<true\ngh pr list\ntrue\n", 2 },
		{ "echo ok # cat <<true\ngh pr list\ntrue\n", 2 },
		{ "echo $((1 << 2))\ngh pr list\n2\n", 2 },
		{ "(( x <<true ))\ngh pr list\ntrue\n", 2 },
	};

	[Theory]
	[MemberData(nameof(UntoldNoHeredocFromAQuotedOrCommentedOrArithmeticDoubleAngleTakesCases))]
	public void Untold_NoHeredocFromAQuotedOrCommentedOrArithmeticDoubleAngle_Takes(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	public static TheoryData<string, int?> UntoldTheLinesOfASubstitutionAHeredocBodySpansJudgesCases => new()
	{
		{ "cat <<EOF\n$(\n  gh pr list --state open\n)\nEOF\n", 3 },
		{ "cat <<EOF\n`\n  gh pr list\n`\nEOF\n", 3 },
		{ "cat <<EOF\nOpen: $(echo hi;\ngh pr list)\nEOF\n", 3 },
		{ "cat <<EOF\n$(\n  echo $(\n    gh pr list\n  )\n)\nEOF\n", 4 },
		{ "cat <<EOF\n$(\n  date\n)\n  gh pr list\nEOF\n", null },
	};

	[Theory]
	[MemberData(nameof(UntoldTheLinesOfASubstitutionAHeredocBodySpansJudgesCases))]
	public void Untold_TheLinesOfASubstitutionAHeredocBodySpans_Judges(string text, int? line)
	{
		var found = Untold(text);

		if (line is null)
			Assert.Empty(found);
		else
			AssertRefusedAt(found, text, line.Value);
	}

	public static TheoryData<string> UntoldAMultiLineSubstitutionThatIsToldOrNeverRunIsAcceptedCases => new()
	{
		{ "cat <<EOF\n$(\n  GH_REPO=o/r gh pr list\n)\nEOF\n" },
		{ "export GH_REPO=o/r\ncat <<EOF\n$(\n  gh pr list\n)\nEOF\n" },
		{ "cat <<'EOF'\n$(\n  gh pr list\n)\nEOF\n" },
		{ "cat <<EOF\n$(\n  gh pr list # gh-repo: ok\n)\nEOF\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldAMultiLineSubstitutionThatIsToldOrNeverRunIsAcceptedCases))]
	public void Untold_AMultiLineSubstitutionThatIsToldOrNeverRun_IsAccepted(string text)
	{
		Assert.Empty(Untold(text));
	}

	[Fact]
	public void Untold_TheLinesAfterASubstitutionThatNeverClosesAsCode_Reads()
	{
		const string text = "cat <<A\n$(\nA\ncat <<B\nneeds gh pr list\nB\n";

		AssertRefusedAt(Untold(text), text, 5);
	}

	public static TheoryData<string> UntoldAGuardedExpansionWithSpacesBeforeGhIsAcceptedCases => new()
	{
		{ "GH_REPO=${repo:?set repo} gh pr view 1\n" },
		{ "GH_REPO=${repo:?set repo} GH_TOKEN=x gh pr view 1\n" },
		{ "GH_TOKEN=x GH_REPO=${repo:?set repo} gh pr view 1\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldAGuardedExpansionWithSpacesBeforeGhIsAcceptedCases))]
	public void Untold_AGuardedExpansionWithSpacesBeforeGh_IsAccepted(string text)
	{
		Assert.Empty(Untold(text));
	}

	[Fact]
	public void Untold_TheHeredocOfAShellAfterADataOne_Reads()
	{
		const string text = "cat <<EOF\ngh pr view 1\nEOF\nbash <<EOF\ngh pr view 2\nEOF\n";

		AssertRefusedAt(Untold(text), text, 5);
	}

	public static TheoryData<string, int> UntoldAGhExeCommandNotToldItsRepositoryIsRefusedCases => new()
	{
		{ "gh.exe pr view 1\n", 1 },
		{ "gh.exe issue list\n", 1 },
		{ "gh.exe repo view\n", 1 },
		{ "export GH_REPO=o/r\ngh.exe repo view\n", 2 },
		{ "gh.exe \"$@\"\n", 1 },
		{ "gh.exe $sub view 1\n", 1 },
		{ "export GH_REPO=o/r\nGH_REPO= gh.exe pr view 1\n", 2 },
		{ "gh.exe pr view 1\nexport GH_REPO=o/r\n", 1 },
		{ "echo \"$(gh.exe pr view 1)\"\n", 1 },
		{ "command -v gh.exe >/dev/null\n", 1 },
		{ "if command -v gh.exe\n", 1 },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhExeCommandNotToldItsRepositoryIsRefusedCases))]
	public void Untold_AGhExeCommandNotToldItsRepository_IsRefused(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	public static TheoryData<string> UntoldAGhExeCommandToldItsRepositoryIsAcceptedCases => new()
	{
		{ "export GH_REPO=o/r\ngh.exe pr view 1\n" },
		{ "GH_REPO=o/r gh.exe pr view 1\n" },
		{ "GH_REPO=o/r GH_TOKEN=x gh.exe pr view 1\n" },
		{ "gh.exe repo view o/r\n" },
		{ "export GH_REPO=o/r\ncommand -v gh.exe >/dev/null || exit 1\n" },
		{ "command -v gh.exe >/dev/null # gh-repo: ok\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhExeCommandToldItsRepositoryIsAcceptedCases))]
	public void Untold_AGhExeCommandToldItsRepository_IsAccepted(string text)
	{
		Assert.Empty(Untold(text));
	}

	public static TheoryData<string> UntoldALongerWordThatContainsGhExeAsGhDoesntReadCases => new()
	{
		{ "agh.exe pr view 1\n" },
		{ "neigh.exe pr view 1\n" },
		{ "gh.executable pr view 1\n" },
		{ "gh.exe2 pr view 1\n" },
		{ "gh_.exe pr view 1\n" },
		{ "mygh.exe pr view 1\n" },
		{ "cat ~/.config/gh.exe/hosts.yml\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldALongerWordThatContainsGhExeAsGhDoesntReadCases))]
	public void Untold_ALongerWordThatContainsGhExeAsGh_DoesntRead(string text)
	{
		Assert.Empty(Untold(text));
	}

	// #336: gh followed by a bracket expression of letters, digits and _ is a longer word that can't glob to gh or gh.exe.
	public static TheoryData<string> UntoldGhFollowedByABracketDoesntReadCases => new()
	{
		{ "TOKEN_RE='(?:gh[pousr]_[A-Za-z0-9]{36}|github_pat_[A-Za-z0-9_]{22,})'\n" },
		{ "ls gh[abc]\n" },
		{ "gh[_1] pr view 1\n" },
		{ "gh.exe[1] pr view 1\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldGhFollowedByABracketDoesntReadCases))]
	public void Untold_GhFollowedByABracket_DoesntRead(string text)
	{
		Assert.Empty(Untold(text));
	}

	// #336's second shape, gh then an expansion in a double-quoted word ("gh${p}_"), stays refused: Mal and River's review showed bash runs
	// gh from it whenever the string is parsed again (eval, a pipe into sh, a variable run unquoted, perl -e, an alias) or the expansion gives
	// several words ("${a[@]}"), and no rule that reads one line can tell those apart. A fixture line takes # gh-repo: ok instead.
	public static TheoryData<string, int> UntoldGhThenAnExpansionIsRefusedCases => new()
	{
		{ "for p in p o u s r; do scan_case \"gh${p}_ with 36 characters\" refuse \"gh${p}\"\"_$(rep a 36)\"; done\n", 1 },
		{ "echo \"gh$p\"x\n", 1 },
		{ "\"gh${a[@]}_x\" pr view 1\n", 1 },
		{ "eval \"gh${p}_\"\n", 1 },
		{ "echo \"gh${p}_x pr view 1\" | sh\n", 1 },
		{ "cmd=\"gh${p}_x pr view 1\"; $cmd\n", 1 },
		{ "perl -e \"system 'gh${p}_x pr view 1'\"\n", 1 },
		{ "gh${p}_ pr view 1\n", 1 },
		{ "gh$x y\n", 1 },
	};

	// River's round 3: any other [ after gh can glob to gh.exe when the working folder holds a file of that name (gh[.]exe), so it stays a gh.
	public static TheoryData<string, int> UntoldGhFollowedByABracketThatCanGlobToGhExeIsRefusedCases => new()
	{
		{ "gh[.]exe pr view 1\n", 1 },
		{ "gh[[:punct:]]exe pr view 1\n", 1 },
		{ "gh[.-]exe pr view 1\n", 1 },
		{ "gh[!a]exe pr view 1\n", 1 },
		{ "gh[^a]exe pr view 1\n", 1 },
		{ "gh[+-0]exe pr view 1\n", 1 },
		{ "gh[[.]exe pr view 1\n", 1 },
		{ "gh[ pr view 1\n", 1 },
		{ "gh[] pr view 1\n", 1 },
	};

	[Theory]
	[MemberData(nameof(UntoldGhFollowedByABracketThatCanGlobToGhExeIsRefusedCases))]
	public void Untold_GhFollowedByABracketThatCanGlobToGhExe_IsRefused(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	[Theory]
	[MemberData(nameof(UntoldGhThenAnExpansionIsRefusedCases))]
	public void Untold_GhThenAnExpansion_IsRefused(string text, int line)
	{
		AssertRefusedAt(Untold(text), text, line);
	}

	[Fact]
	public void Untold_GhThenAnExpansionWithTheOptOut_IsAccepted()
	{
		Assert.Empty(Untold("for p in p o u s r; do scan_case \"gh${p}_ with 36 characters\" refuse \"gh${p}\"\"_$(rep a 36)\"; done # gh-repo: ok\n"));
	}

	public static TheoryData<string> UntoldAGhBehindAWrapperThatDropsGhRepoEvenAfterAnExportIsRefusedCases => new()
	{
		{ "sudo gh pr view 1" },
		{ "su -c 'gh pr view 1' bob" },
		{ "ssh host gh pr view 1" },
		{ "env -i gh pr view 1" },
		{ "env -u GH_REPO gh pr view 1" },
		{ "env -S 'gh pr view 1'" },
		{ "doas gh pr view 1" },
		{ "runuser -l bob -c 'gh pr view 1'" },
		{ "pkexec gh pr view 1" },
		{ "env --ignore-environment gh pr view 1" },
		{ "env --unset=GH_REPO gh pr view 1" },
		{ "true && sudo gh pr view 1" },
		{ "sudo -u bob gh pr view 1" },
		{ "ssh -o BatchMode=yes host 'gh pr view 1'" },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhBehindAWrapperThatDropsGhRepoEvenAfterAnExportIsRefusedCases))]
	public void Untold_AGhBehindAWrapperThatDropsGhRepoEvenAfterAnExport_IsRefused(string command)
	{
		var text = $"export GH_REPO=o/r\n{command}\n";

		AssertRefusedAt(Untold(text), text, 2);
	}

	public static TheoryData<string> UntoldAGhThatInheritsTheExportOrIsToldByItsOwnPrefixIsAcceptedCases => new()
	{
		{ "bash -c 'gh pr view 1'" },
		{ "eval 'gh pr view 1'" },
		{ "echo 'gh pr view 1' | sh" },
		{ "xargs gh pr view 1" },
		{ "env -u GH_TOKEN gh pr view 1" },
		{ "env GH_TOKEN=x gh pr view 1" },
		{ "sudo GH_REPO=o/r gh pr view 1" },
		{ "sudo -u bob GH_REPO=o/r gh pr view 1" },
		{ "sudo true\ngh pr view 1" },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhThatInheritsTheExportOrIsToldByItsOwnPrefixIsAcceptedCases))]
	public void Untold_AGhThatInheritsTheExportOrIsToldByItsOwnPrefix_IsAccepted(string command)
	{
		Assert.Empty(Untold($"export GH_REPO=o/r\n{command}\n"));
	}

	public static TheoryData<string> UntoldAWrappedGhToldByItsOwnGhRepoPrefixWithoutAnExportIsAcceptedCases => new()
	{
		{ "sudo GH_REPO=o/r gh pr view 1" },
		{ "su -c 'GH_REPO=o/r gh pr view 1' bob" },
	};

	[Theory]
	[MemberData(nameof(UntoldAWrappedGhToldByItsOwnGhRepoPrefixWithoutAnExportIsAcceptedCases))]
	public void Untold_AWrappedGhToldByItsOwnGhRepoPrefixWithoutAnExport_IsAccepted(string command)
	{
		Assert.Empty(Untold($"{command}\n"));
	}

	public static TheoryData<string> UntoldAWrappedGhWhoseOwnGhRepoPrefixMayBeEmptyEvenAfterAnExportIsRefusedCases => new()
	{
		{ "sudo GH_REPO= gh pr view 1" },
		{ "sudo GH_REPO=\"$repo\" gh pr view 1" },
	};

	[Theory]
	[MemberData(nameof(UntoldAWrappedGhWhoseOwnGhRepoPrefixMayBeEmptyEvenAfterAnExportIsRefusedCases))]
	public void Untold_AWrappedGhWhoseOwnGhRepoPrefixMayBeEmptyEvenAfterAnExport_IsRefused(string command)
	{
		var text = $"export GH_REPO=o/r\n{command}\n";

		AssertRefusedAt(Untold(text), text, 2);
	}

	[Fact]
	public void Untold_AnUntoldGhInAFileWithANulAfter100Bytes_IsRefused()
	{
		var path = WriteBytes("script.sh", NulScript(B("gh pr view 1\n")));
		Assert.True(Array.IndexOf(File.ReadAllBytes(path), (byte)0) > 100);

		var found = new GhRepoChecker().Untold(path);

		Assert.Equal([$"{path}:4: gh pr view 1"], found);
	}

	[Fact]
	public void Untold_AFileWithANulAfter100BytesWhoseGhLinesAreTold_IsAccepted()
	{
		Assert.Empty(UntoldBytes(NulScript(B("export GH_REPO=o/r\ngh pr view 1\n"))));
	}

	[Fact]
	public void Untold_AnExportANulSplitsAsBashReadsIt_Takes()
	{
		var path = WriteBytes("script.sh", B("exp\0ort GH_REPO=\ngh pr view 1\n"));

		var found = new GhRepoChecker().Untold(path);

		Assert.Equal([$"{path}:2: gh pr view 1"], found);
	}

	[Fact]
	public void Untold_AGhWhoseLettersANulSplits_Finds()
	{
		var path = WriteBytes("script.sh", B("echo start\ng\0h pr view 1\n"));

		var found = new GhRepoChecker().Untold(path);

		Assert.Equal([$"{path}:2: g\\x00h pr view 1"], found);
	}

	public static TheoryData<string> UntoldAGhOnTheContinuationOfAWrapperLineEvenAfterAnExportIsRefusedCases => new()
	{
		{ "sudo -u bob \\\n  gh pr view 1" },
		{ "env -i \\\n  gh pr view 1" },
		{ "ssh host \\\n  gh pr view 1" },
		{ "su -c \\\n  'gh pr view 1' bob" },
		{ "sudo \\\n  -u bob \\\n  gh pr view 1" },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhOnTheContinuationOfAWrapperLineEvenAfterAnExportIsRefusedCases))]
	public void Untold_AGhOnTheContinuationOfAWrapperLineEvenAfterAnExport_IsRefused(string command)
	{
		var text = $"export GH_REPO=o/r\n{command}\n";

		AssertRefusedAt(Untold(text), text, CountOf(text, "\n"));
	}

	public static TheoryData<string> UntoldAContinuedGhThatInheritsTheExportOrFollowsNoWrapperIsAcceptedCases => new()
	{
		{ "bash -c \\\n  'gh pr view 1'" },
		{ "xargs \\\n  gh pr view 1" },
		{ "sudo GH_REPO=o/r \\\n  gh pr view 1" },
		{ "echo sudo \\\n  ; gh pr view 1" },
		{ "sudo true\ngh pr view 1" },
	};

	[Theory]
	[MemberData(nameof(UntoldAContinuedGhThatInheritsTheExportOrFollowsNoWrapperIsAcceptedCases))]
	public void Untold_AContinuedGhThatInheritsTheExportOrFollowsNoWrapper_IsAccepted(string command)
	{
		Assert.Empty(Untold($"export GH_REPO=o/r\n{command}\n"));
	}

	[Fact]
	public void Untold_ACarriageReturnInsideALine_Escapes()
	{
		var found = Untold("gh pr view 1\r::error::x\n");

		var entry = Assert.Single(found);
		Assert.DoesNotContain("\r", entry, StringComparison.Ordinal);
		Assert.EndsWith(": gh pr view 1\\r::error::x", entry, StringComparison.Ordinal);
	}

	public static TheoryData<string, string> UntoldOtherControlCharactersEscapesCases => new()
	{
		{ "\u000b", "\\x0b" },
		{ "\u000c", "\\x0c" },
		{ "\u001b", "\\x1b" },
		{ "\u2028", "\\u2028" },
		{ "\u0085", "\\x85" },
	};

	[Theory]
	[MemberData(nameof(UntoldOtherControlCharactersEscapesCases))]
	public void Untold_OtherControlCharacters_Escapes(string character, string escaped)
	{
		var found = Untold($"gh pr view 1{character}x\n");

		Assert.EndsWith($"gh pr view 1{escaped}x", found[0], StringComparison.Ordinal);
	}

	[Fact]
	public void Untold_ATabAndNonAsciiText_Keeps()
	{
		var found = Untold("gh pr view 1\t\u00e9\n");

		Assert.EndsWith("gh pr view 1\t\u00e9", found[0], StringComparison.Ordinal);
	}

	public static TheoryData<string, int[]> UntoldAnExportOnlyFromABranchThatCanRunTakesCases => new()
	{
		{ "if false; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [4] },
		{ "if false\nthen\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if true; then\n  :\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if [ -n \"$x\" ]; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if true; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\n  :\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if ! true; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [4] },
		{ "if [ 0 -ne 0 ]; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [4] },
		{ "if [ 1 -eq 0 ]; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [4] },
		{ "if :; then\n:\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then # note\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [4] },
		{ "if falsey; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false && x; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if ! false; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\n:\nelif x; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\nif true; then\nexport GH_REPO=o/r\nfi\nfi\ngh pr view 1\n", [6] },
		{ "if true; then\nif false; then\n:\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\nif x; then\n:\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "if false; then\nif x; then y; fi # note\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if x; then y; fi && z\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then :; fi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "(if x; then y; fi)\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if x; then y; fi; if z; then w; fi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if grep -q fi f; then\n:\nfi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if x; then echo fi; fi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then\necho fi\nfi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then\n:\nelse\nif y; then\nexport GH_REPO=o/r\nfi\nfi\ngh pr view 1\n", [] },
		{ "if false; then\nif x; then y; fi # note\nfi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then\nif grep -q fi; then\n:\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "  if false; then\nexport GH_REPO=o/r\n  fi\ngh pr view 1\n", [4] },
		{ "if false; then\nwhile x; do if y; then z; fi; done\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\nx; { if y; then z; fi; }\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\nif y; then z; else if w; then v; fi; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho \"\nfi\"\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then\nprintf '%s\\n' '; fi'\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho \"; fi\"\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho x # ; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho x \\; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "echo '; if false; then'\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "echo x # ; if false; then\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then\n:\nfi; if true; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\n:\nfi; if x; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if true; then\nif false; then\n:\nfi; if false; then\n:\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\nif\n  x\nthen\n  :\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [9] },
		{ "if false; then\nif(true); then :; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho x > fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\ncat < fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\ncase $x in\n a) if y; then z; fi ;;\nesac\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "if false; then\necho \"a\\\" ; fi \"\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho 'a\\'; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\necho $'\\' ; fi '\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n'a\\' ; fi $\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho ${x:-a; fi}\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho ${x; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho ${x} fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n{fi}\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho then if x\nfi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then\nif x; then if y; then z; fi; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n! if x; then y; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\nwhile if x; then y; fi; do :; done\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\ntime if x; then y; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho x \\\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then\necho $(true) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho $((1+2)) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\na=(x y) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\ncat <(true) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n(true) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\necho $(if x; then y; fi)\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n> fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n{if x; then y; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n{\tif y; then z; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho ${x}; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\n:; \\\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\nif x; then \\\nif y; then z; fi; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if true; then \\\nif false; then\nexport GH_REPO=o/r\nfi\nfi\ngh pr view 1\n", [6] },
		{ "foo && \\\nif false; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "# note \\\nif false; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ " \\\nif false; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho x \\\\\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\n:\necho x \\\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "if false; then\n:\necho x \\\nelif y; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "if false; then\necho x # c \\\nif y; then\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "if false; then\necho x # note \\\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\n:\necho x # c \\\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\necho x \\\n# note\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\n(( fi ))\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho $(( fi ))\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\nx=$(( if ))\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\na=(fi)\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n((if x; then y; fi))\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho $((true) fi)\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\ncat >(true) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho $(a $(b) fi)\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\nx=$(if a; then b; fi) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n(echo $(a)) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\n(true) fi $\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\nx=$(( (fi) ))\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n(( (if) ))\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\na=( (if) )\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho $(( (1+2) * 3 )) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n(( (a) * 2 )) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\nx=(a (b)) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho $(( (1) )) fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n((x)); fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\na=(x); fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\na=(x; fi)\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n(if x; then y; fi)\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\narr=( \"a)\" ); if true; then\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then\narr=( \"(\" ); if true; then\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then\narr=( ')' ); if true; then\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then\narr=( \\) ); if true; then\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then\narr=( ${x:-)} ); if true; then\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then\narr=( \"a\\\"b)\" ); if true; then\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then\narr=( \\) ; fi )\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\na=( \\\nfi )\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then\nx=( $(fi) )\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho \\$'a\\' ; if x; then\n:\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "if false; then\necho $$'a\\' ; if x; then\n:\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "if false; then\n$'\\' ; fi '\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho \"$(echo \"; fi \")\"\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if true; then :; else\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [4] },
		{ "if false; then :; else\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if x; then :; elif y; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\n[[ $x == +(fi) ]]\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\ncase $x in @(if|fi)) :;; esac\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n( (fi) )\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n$( (fi) )\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\na=( $( (fi) ) )\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\ncase x in (a) if y; then z; fi;; esac\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\narr=( ${x:-)} ; fi )\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\narr=( ${x ) ; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n(if x; then\n:\nfi)\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "if false; then\nx=$(if y; then\n:\nfi)\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "export GH_REPO=o/r\nif false; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\necho x|if y; then z; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho x&if y; then z; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho \\$$'a\\' ; fi '\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho \"$$(\" ; if y; then\n:\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "if false; then\necho '$(' ; fi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then\necho $'$(' ; fi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then\necho \"$(echo \\\")\" ; fi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then\necho \"$(echo \")\")\" ; fi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then\necho \"$(echo '\"')\" ; fi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then\necho \"$(echo (x) \")\")\" ; fi\nexport GH_REPO=o/r\ngh pr view 1\n", [4] },
		{ "if false; then\n[[ $x == ?(fi) ]]\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n[[ $x == *(fi) ]]\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n[[ $x == !(fi) ]]\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then :; fi; if y; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if true; then :; fi; if y; then :; else\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then :; elif y; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if true; then\n:\nelif x; then\n:\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [8] },
		{ "if true; then\n:\nelif x; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if :; then\n:\nelif x; then\n:\nelif y; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [8] },
		{ "if x; then\n:\nelif true; then\n:\nelif y; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [8] },
		{ "if x; then\n:\nelif y; then\n:\nelif z; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "false &&\nexport GH_REPO=o/r\ngh pr view 1\n", [3] },
		{ "true ||\nexport GH_REPO=o/r\ngh pr view 1\n", [3] },
		{ ": ||\nexport GH_REPO=o/r\ngh pr view 1\n", [3] },
		{ "true &&\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "false ||\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "x &&\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "false && y ||\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "true || y &&\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "fi\nexport GH_REPO=o/r\ngh pr view 1\n", [3] },
		{ "elif x; then\nexport GH_REPO=o/r\ngh pr view 1\n", [3] },
		{ "if false; then\necho { fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho x | if y; then z; fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n:; \\\\\\\nfi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then\n:\nelif x; then\n:\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if true; then\nelsewhere\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false; then\neliffy\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "else\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if ! true; then\n:\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if grep -q :; then\n:\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
	};

	[Theory]
	[MemberData(nameof(UntoldAnExportOnlyFromABranchThatCanRunTakesCases))]
	public void Untold_AnExportOnlyFromABranchThatCanRun_Takes(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	[Fact]
	public void Untold_AnIfFollowedByALongRunOfBlanksWithoutHanging_Reads()
	{
		Assert.Empty(Untold("if x" + R(" ", 5000) + "y\nfi\n"));
	}

	public static TheoryData<int> UntoldTheExportForAGhAfterAContinuedChainOfAnyLengthTrustsCases => new()
	{
		{ 99 },
		{ 100 },
		{ 101 },
		{ 1000 },
	};

	[Theory]
	[MemberData(nameof(UntoldTheExportForAGhAfterAContinuedChainOfAnyLengthTrustsCases))]
	public void Untold_TheExportForAGhAfterAContinuedChainOfAnyLength_Trusts(int chain)
	{
		Assert.Empty(LinesOf(Untold("export GH_REPO=o/r\n" + R("\\\n", chain) + "gh pr view 1\n")));
	}

	public static TheoryData<int> UntoldAGhBehindASudoAtTheStartOfALongChainIsRefusedCases => new()
	{
		{ 99 },
		{ 101 },
		{ 1000 },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhBehindASudoAtTheStartOfALongChainIsRefusedCases))]
	public void Untold_AGhBehindASudoAtTheStartOfALongChain_IsRefused(int chain)
	{
		var found = Untold("export GH_REPO=o/r\nsudo \\\n" + R("-E \\\n", chain) + "gh pr view 1\n");

		Assert.Equal([chain + 3], LinesOf(found));
	}

	[Fact]
	public void Untold_AGhCommandToldByItsOwnAssignmentAfterALongChain_IsAccepted()
	{
		Assert.Empty(Untold(R("\\\n", LongChain + 5) + "GH_REPO=o/r gh pr view 1\n"));
	}

	public static TheoryData<string, int[]> UntoldAChainAsBashDoesReadsCases => new()
	{
		{ "export GH_REPO=o/r\n# env -i \\\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r\n# unset GH_REPO \\\ngh pr view 1\n", [] },
		{ "# GH_REPO=o/r \\\ngh pr view 1\n", [2] },
		{ "echo # GH_REPO=o/r \\\ngh pr view 1\n", [2] },
		{ "export GH_REPO=o/r\n# sudo \\\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r\nsudo env \"FOO=a \\\n; " + R("\\\n", 102) + "\" gh pr view 1\n", [105] },
		{ "export GH_REPO=o/r" + R("\nx \\", 100) + "\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r" + R("\nx \\", 101) + "\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r" + R("\necho hi; \\", 100) + "\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r" + R("\necho hi; \\", 101) + "\ngh pr view 1\n", [] },
	};

	[Theory]
	[MemberData(nameof(UntoldAChainAsBashDoesReadsCases))]
	public void Untold_AChainAsBashDoes_Reads(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<string, int[]> UntoldAHeredocNextToACommentThatEndsInABackslashAsDataReadsCases => new()
	{
		{ "echo hi # c \\\ncat <<EOF\nexport GH_REPO=o/r\nEOF\ngh pr view 1\n", [5] },
		{ "cat <<EOF # c \\\nexport GH_REPO=o/r\nEOF\ngh pr view 1\n", [4] },
	};

	[Theory]
	[MemberData(nameof(UntoldAHeredocNextToACommentThatEndsInABackslashAsDataReadsCases))]
	public void Untold_AHeredocNextToACommentThatEndsInABackslashAsData_Reads(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<string, int[]> UntoldALineThroughAHashInsideAStringThatSpansLinesJoinsCases => new()
	{
		{ "echo \"a \\\n # b \\\nc\" ; cat <<EOF\nexport GH_REPO=o/r\nEOF\ngh pr view 1\n", [6] },
		{ "echo \"a \\\r\n # b \\\r\nc\" ; cat <<EOF\r\nexport GH_REPO=o/r\r\nEOF\r\ngh pr view 1\r\n", [6] },
	};

	[Theory]
	[MemberData(nameof(UntoldALineThroughAHashInsideAStringThatSpansLinesJoinsCases))]
	public void Untold_ALineThroughAHashInsideAStringThatSpansLines_Joins(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(UntoldBytes(Encoding.UTF8.GetBytes(text))));
	}

	public static TheoryData<string, int[]> UntoldAChainByTheStringAnEarlierLineOpenedJudgesCases => new()
	{
		{ "echo \"x \\\ny\" # GH_REPO=o/r \\\ngh pr view 1\n", [3] },
		{ "echo \"x \\\r\ny\" # GH_REPO=o/r \\\r\ngh pr view 1\r\n", [3] },
		{ "echo \"x \\\ny \\\nz\" # GH_REPO=o/r \\\ngh pr view 1\n", [4] },
		{ "echo \"x\" # GH_REPO=o/r \\\ngh pr view 1\n", [2] },
		{ "echo \"x \\\ny\" # c \\\nif false; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "echo \"x \\\ny\" ; GH_REPO=o/r \\\ngh pr view 1\n", [] },
	};

	[Theory]
	[MemberData(nameof(UntoldAChainByTheStringAnEarlierLineOpenedJudgesCases))]
	public void Untold_AChainByTheStringAnEarlierLineOpened_Judges(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(UntoldBytes(Encoding.UTF8.GetBytes(text))));
	}

	public static TheoryData<int> UntoldAGhAfterACommentWithAGhRepoAtAnyPlaceInALongChainIsRefusedCases => new()
	{
		{ 98 },
		{ 99 },
		{ 100 },
		{ 101 },
		{ 102 },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhAfterACommentWithAGhRepoAtAnyPlaceInALongChainIsRefusedCases))]
	public void Untold_AGhAfterACommentWithAGhRepoAtAnyPlaceInALongChain_IsRefused(int hashLine)
	{
		string[] lines = ["echo a \\", .. Enumerable.Repeat("x \\", hashLine - 1), "# GH_REPO=o/r \\", "gh pr view 1"];

		Assert.Equal([lines.Length], LinesOf(Untold(string.Join('\n', lines) + "\n")));
	}

	public static TheoryData<string[]> UntoldAGhAfterALongChainLineWithAHashInAStringOrACommentIsRefusedCases => new()
	{
		{ ["echo \"a \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "y\" # GH_REPO=o/r \\", "gh pr view 1"] },
		{ ["export GH_REPO=o/r", "sudo env \"a \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", " # b \\", "\" gh pr view 1"] },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhAfterALongChainLineWithAHashInAStringOrACommentIsRefusedCases))]
	public void Untold_AGhAfterALongChainLineWithAHashInAStringOrAComment_IsRefused(string[] lines)
	{
		Assert.Equal([lines.Length], LinesOf(Untold(string.Join('\n', lines) + "\n")));
	}

	public static TheoryData<string[], bool> UntoldAnExportAfterALongChainAsBashDoesReadsCases => new()
	{
		{ ["echo a \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "# c \\", "cat <<EOF", "export GH_REPO=o/r", "EOF", "gh pr view 1"], true },
		{ ["echo \"a \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "y '#' \\", "z\"", "export GH_REPO=o/r", "gh pr view 1"], false },
		{ ["export GH_REPO=o/r", "echo a \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "# c \\", "echo b", "gh pr view 1"], false },
		{ ["echo a \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "x \\", "echo b", "export GH_REPO=o/r", "gh pr view 1"], false },
	};

	[Theory]
	[MemberData(nameof(UntoldAnExportAfterALongChainAsBashDoesReadsCases))]
	public void Untold_AnExportAfterALongChainAsBashDoes_Reads(string[] lines, bool refusedLast)
	{
		var found = Untold(string.Join('\n', lines) + "\n");

		Assert.Equal(refusedLast ? [lines.Length] : [], LinesOf(found));
	}

	public static TheoryData<string, int[]> UntoldAnExportOnlyWhenItsLineStartsACommandCountsCases => new()
	{
		{ "echo a \\\nexport GH_REPO=o/r\ngh pr view 1\n", [3] },
		{ "echo a \\\n  \\\nexport GH_REPO=o/r\ngh pr view 1\n", [4] },
		{ "export GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "echo a\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "echo a \\\n  b\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "# note \\\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "echo a\n\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if true; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if true; then\n  :\nfi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "echo a && \\\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "echo a; \\\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "echo a | \\\nexport GH_REPO=o/r\ngh pr view 1\n", [3] },
		{ "if true; then \\\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "cat <<EOF\nx\nEOF\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "case $x in\na)\nexport GH_REPO=o/r\n;;\nesac\ngh pr view 1\n", [] },
		{ "for i in 1; do\n:\ndone\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "{\n:\n}\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "export GH_REPO=a/b\necho a \\\nexport GH_REPO=o/r\ngh pr view 1\n", [4] },
	};

	[Theory]
	[MemberData(nameof(UntoldAnExportOnlyWhenItsLineStartsACommandCountsCases))]
	public void Untold_AnExportOnlyWhenItsLineStartsACommand_Counts(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	[Fact]
	public void Untold_TheLineAfterAHeredocDelimiterThatEndsInABackslash_DoesNotJoin()
	{
		string[] lines = ["cat <<'GH_REPO=o/r \\'", "x", "GH_REPO=o/r \\", "gh pr view 1"];

		Assert.Equal([4], LinesOf(Untold(string.Join('\n', lines) + "\n")));
	}

	[Fact]
	public void Untold_ALineOfAStringInALongChainAsACommand_DoesNotRead()
	{
		string[] lines = ["if false; then", "echo \"a \\", .. Enumerable.Repeat("x \\", LongChain), "y '#' \\", "fi ok\"", "export GH_REPO=o/r", "fi", "gh pr view 1"];

		Assert.Equal([lines.Length], LinesOf(Untold(string.Join('\n', lines) + "\n")));
	}

	public static TheoryData<int> UntoldAGhAfterALongChainWithAStringAndAHashIsRefusedCases => new()
	{
		{ -1 },
		{ 0 },
		{ 1 },
		{ 100 },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhAfterALongChainWithAStringAndAHashIsRefusedCases))]
	public void Untold_AGhAfterALongChainWithAStringAndAHash_IsRefused(int extra)
	{
		string[] lines = ["echo \"a \\", .. Enumerable.Repeat("x \\", LongChain + extra), " # b \\", "c\" ; cat <<EOF", "export GH_REPO=o/r", "EOF", "gh pr view 1"];

		Assert.Equal([lines.Length], LinesOf(Untold(string.Join('\n', lines) + "\n")));
	}

	public static TheoryData<string, int[]> UntoldConditionsTestsAndCommentsAsBashDoesReadsCases => new()
	{
		{ "if false; then\n[[ value == other || fi == value ]]\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n[[ value =~ (fi) ]]\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n[[ a == b && fi ]]\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n[[ a == b ; fi ]]\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n[[ x ]]; fi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if false; then\necho [[; fi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r\nsudo -p foo\\ # \\\ngh pr view 1\n", [3] },
		{ "if true then && false; then\n:\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false\ntrue\nthen\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false\n# note\nthen\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
	};

	[Theory]
	[MemberData(nameof(UntoldConditionsTestsAndCommentsAsBashDoesReadsCases))]
	public void Untold_ConditionsTestsAndCommentsAsBashDoes_Reads(string text, int[] lines)
	{
		Assert.Equal(lines, LinesOf(Untold(text)));
	}

	public static TheoryData<string, int[]> UntoldAnIfAtItsRealThenJudgesCases => new()
	{
		{ "if x\nfi\nexport GH_REPO=o/r\ngh pr view 1\n", [4] },
		{ "if false\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if\nfalse # note\nthen\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if true &&\ntrue &&\nfalse\nthen\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if false \\\n; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if true\nthen :; else\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "x; if foo ||\nfalse\nthen\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "{ if false\nthen\nexport GH_REPO=o/r\n}\nfi\ngh pr view 1\n", [6] },
		{ "echo x \\\nif false; if x; then\n:\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if\tfalse; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [4] },
		{ "if false # note\nthen\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if(false)\nthen\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if(false); then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
		{ "if<f false; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [] },
	};

	[Theory]
	[MemberData(nameof(UntoldAnIfAtItsRealThenJudgesCases))]
	public void Untold_AnIfAtItsRealThen_Judges(string text, int[] lines)
	{
		Assert.Equal(lines, LinesOf(Untold(text)));
	}

	public static TheoryData<string, int[]> UntoldWhatTheLineScannerMisreadReadsCases => new()
	{
		{ "if false; then\ncase $x in fi) :;; esac\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\na=(\nfi\n)\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "if false; then\nx=$(echo\nfi)\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if false; then\necho `echo\nfi`\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "export GH_REPO=o/r\necho `sudo gh pr view 1`\n", [2] },
		{ "if false; then\necho ${x:-'}'} ; echo fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho \"${x:-)}\" ; echo fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho ${x:-\"a}b\"} fi\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\n" + R("echo \"$(echo ", 60) + "\"; fi" + R("\")", 60) + "\"\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
		{ "if false; then\necho \"\n  fi\n\"\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "if false; then\npython3 <<EOF\nfi\nEOF\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [7] },
		{ "echo \"\nexport GH_REPO=o/r\n\"\ngh pr view 1\n", [4] },
		{ "bash <<EOF\nexport GH_REPO=o/r\nEOF\ngh pr view 1\n", [4] },
		{ "x=$(\nexport GH_REPO=o/r\n)\ngh pr view 1\n", [4] },
		{ "(\nexport GH_REPO=o/r\n)\ngh pr view 1\n", [4] },
		{ "if false; then\n[[ a == b &&\n fi == c ]]\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if x; then\n:\nelif false; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [6] },
		{ "if x; then\n:\nelif true; then\n:\nelse\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [8] },
		{ "if false \\\n  ; then\nexport GH_REPO=o/r\nfi\ngh pr view 1\n", [5] },
	};

	[Theory]
	[MemberData(nameof(UntoldWhatTheLineScannerMisreadReadsCases))]
	public void Untold_WhatTheLineScannerMisread_Reads(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<string, int[]> UntoldACommentAtItsLineEvenWhenItEndsInABackslashEndsCases => new()
	{
		{ "echo # GH_REPO=o/r \\\ngh pr view 1\n", [2] },
		{ "echo # c \\\\\\\ngh pr view 1\n", [2] },
		{ "x=1 # GH_REPO=o/r \\\nGH_TOKEN=t gh pr view 1\n", [2] },
		{ "export GH_REPO=o/r # \\\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r\nsudo -E # \\\ngh pr view 1\n", [] },
	};

	[Theory]
	[MemberData(nameof(UntoldACommentAtItsLineEvenWhenItEndsInABackslashEndsCases))]
	public void Untold_ACommentAtItsLineEvenWhenItEndsInABackslash_Ends(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<string, int[]> UntoldAScriptThatIsntValidBashAsCodeFromItsSyntaxErrorOnReadsCases => new()
	{
		{ "export GH_REPO=o/r\nif command -v gh\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r\nfor x in a; do\ngh repo view\n", [3] },
		{ "if x\nexport GH_REPO=o/r\ngh pr view 1\n", [3] },
		{ "echo a\n(\nexport GH_REPO=o/r\ngh pr view 1\n", [4] },
		{ "export GH_REPO=o/r\n(\nunset GH_REPO\ngh pr view 1\n", [4] },
		{ "(\n# gh pr view 1\n", [] },
		{ "cat <<EOF\ngh pr view 1\n", [2] },
	};

	[Theory]
	[MemberData(nameof(UntoldAScriptThatIsntValidBashAsCodeFromItsSyntaxErrorOnReadsCases))]
	public void Untold_AScriptThatIsntValidBashAsCodeFromItsSyntaxErrorOn_Reads(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	[Fact]
	public void Untold_ABoundedNumberOfPrefixesOfAScriptThatIsntValidBash_Parses()
	{
		var calls = 0;
		var real = new GhRepoChecker();
		var checker = new GhRepoChecker
		{
			ShfmtParser = data =>
			{
				calls++;
				return real.RunShfmt(data);
			},
		};

		var found = Untold(R("{\n", 2000) + "gh pr view 1\n", checker: checker);

		Assert.Equal([2001], LinesOf(found));
		Assert.True(calls <= GhRepoChecker.PrefixTries, $"{calls} parses");
	}

	public static TheoryData<byte[], int[]> UntoldTheCommandOfAGhAfterCharactersOfAnyWidthFindsCases => new()
	{
		{ B("echo \u00e9; GH_REPO=o/r gh pr view 1\n"), [] },
		{ B("echo \u00e9; gh pr view 1\n"), [1] },
		{ B("echo \u00c3\u00a9\u00e2\u0082\u00ac; GH_REPO=o/r gh pr view 1\n"), [] },
		{ B("echo \u00c3\u00a9\u00e2\u0082\u00ac; sudo gh pr view 1\nexport GH_REPO=o/r\n"), [1] },
		{ B("# \u00c3\u00a9\nexport GH_REPO=o/r\necho \"\u00e2\u0082\u00ac\" # gh pr view 1\ngh pr view 2\n"), [] },
	};

	[Theory]
	[MemberData(nameof(UntoldTheCommandOfAGhAfterCharactersOfAnyWidthFindsCases))]
	public void Untold_TheCommandOfAGhAfterCharactersOfAnyWidth_Finds(byte[] data, int[] refused)
	{
		Assert.Equal(refused, LinesOf(UntoldBytes(data)));
	}

	[Fact]
	public void Untold_ASliceExpansion_Reads()
	{
		Assert.Equal([2], LinesOf(Untold("echo ${x:1:2}\ngh pr view 1\n")));
	}

	public static TheoryData<string, int[]> UntoldAHeredocsOutputToWhatReadsItFollowsCases => new()
	{
		{ "cat <<'EOF' | tee log.txt\ngh pr view 1\nEOF\n", [] },
		{ "{ cat <<'EOF'; } | bash\ngh pr view 1\nEOF\n", [2] },
		{ "cat <<'EOF' > run.txt | bash\ngh pr view 1\nEOF\n", [2] },
		{ "x=$(cat <<'EOF'\ngh pr view 1\nEOF\n)\n", [] },
		{ "local x=$(cat <<'EOF'\ngh pr view 1\nEOF\n)\n", [] },
		{ "eval $(cat <<'EOF'\ngh pr view 1\nEOF\n)\n", [2] },
		{ "source <(cat <<'EOF'\ngh pr view 1\nEOF\n)\n", [2] },
		{ "echo \"$(cat <<'EOF'\ngh pr view 1\nEOF\n)\" | sh\n", [2] },
		{ "bash <<'gh'\necho\ngh\n", [] },
	};

	[Theory]
	[MemberData(nameof(UntoldAHeredocsOutputToWhatReadsItFollowsCases))]
	public void Untold_AHeredocsOutputToWhatReadsIt_Follows(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	[Fact]
	public void Untold_AScriptWhoseCommentsNeedTooManyPassesAsOneThatIsntValidBash_Reads()
	{
		var checker = new GhRepoChecker { CommentPasses = 1 };

		Assert.Equal([2], LinesOf(Untold("export GH_REPO=o/r # c \\\ngh pr view 1\n", checker: checker)));
		Assert.Empty(LinesOf(Untold("export GH_REPO=o/r\ngh pr view 1\n", checker: checker)));
	}

	public static TheoryData<string, int[]> UntoldACommentThatEndsInABackslashWhereverShfmtMisreadsItReadsCases => new()
	{
		{ "if x; then\n  echo a # note \\\nfi\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "if x; then\n  echo a # note \\\nfi\ngh pr view 1\n", [4] },
		{ "export GH_REPO=o/r # c \\\nsudo echo \"#\" \\\ngh pr view 1\n", [3] },
		{ "export GH_REPO=o/r # c \\\necho \"#\" \\\n  x\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r # c \\\ngh pr view 1\n(\ngh pr view 2\n", [] },
		{ "# c \\\nexport GH_REPO=o/r\n(\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r\n# see \\\nfi\ngh pr view 1\n", [] },
		{ "# see \\\nfi\ngh pr view 1\n", [3] },
		{ "export GH_REPO=o/r\necho a # see \\\nfi\ngh pr view 1\n", [] },
		{ "echo a # see \\\nfi\ngh pr view 1\n", [3] },
	};

	[Theory]
	[MemberData(nameof(UntoldACommentThatEndsInABackslashWhereverShfmtMisreadsItReadsCases))]
	public void Untold_ACommentThatEndsInABackslashWhereverShfmtMisreadsIt_Reads(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<int, string, int[]> UntoldAScriptAtMostCommentPassesTimesForItsCommentsParsesCases => new()
	{
		{ 1, "export GH_REPO=o/r # c \\\ngh pr view 1\n", [2] },
		{ 2, "export GH_REPO=o/r # c \\\ngh pr view 1\n", [] },
		{ 2, "export GH_REPO=o/r # c \\\necho \"#\" \\\n  x\ngh pr view 1\n", [4] },
		{ 3, "export GH_REPO=o/r # c \\\necho \"#\" \\\n  x\ngh pr view 1\n", [] },
		{ 1, "export GH_REPO=o/r\ngh pr view 1\n", [] },
	};

	[Theory]
	[MemberData(nameof(UntoldAScriptAtMostCommentPassesTimesForItsCommentsParsesCases))]
	public void Untold_AScriptAtMostCommentPassesTimesForItsComments_Parses(int passes, string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text, checker: new GhRepoChecker { CommentPasses = passes })));
	}

	public static TheoryData<string, int[]> UntoldBackABlankThatBreaksTheLineAfterItPutsCases => new()
	{
		{ "# note \\\ngrep -v '^#' f \\\n  | sort\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "# note \\\ngrep -v '^#' f \\\n  && true\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "# note \\\ngrep -v '^#' f \\\n  | sort\ngh pr view 1\n", [4] },
	};

	[Theory]
	[MemberData(nameof(UntoldBackABlankThatBreaksTheLineAfterItPutsCases))]
	public void Untold_BackABlankThatBreaksTheLineAfterIt_Puts(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<int, int[]> UntoldBackOneBrokenContinuationPerParsePutsCases => new()
	{
		{ 8, [] },
		{ 9, [20] },
	};

	[Theory]
	[MemberData(nameof(UntoldBackOneBrokenContinuationPerParsePutsCases))]
	public void Untold_BackOneBrokenContinuationPerParse_Puts(int pairs, int[] refused)
	{
		Assert.Equal(10, GhRepoChecker.DefaultCommentPasses);
		var text = "export GH_REPO=o/r # c \\\n" + R("grep -v '^#' f \\\n  | sort\n", pairs) + "gh pr view 1\n";

		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<int, int[]> UntoldAtMostJoinedLinesContinuedLinesBeforeAGhAfterASyntaxErrorReadsCases => new()
	{
		{ 99, [] },
		{ 100, [] },
		{ 101, [104] },
	};

	[Theory]
	[MemberData(nameof(UntoldAtMostJoinedLinesContinuedLinesBeforeAGhAfterASyntaxErrorReadsCases))]
	public void Untold_AtMostJoinedLinesContinuedLinesBeforeAGhAfterASyntaxError_Reads(int joined, int[] refused)
	{
		Assert.Equal(100, GhRepoChecker.JoinedLines);

		Assert.Equal(refused, LinesOf(Untold("export GH_REPO=o/r\n(\n" + R("echo \\\n", joined) + "gh pr view 1\n")));
	}

	public static TheoryData<int, int[]> UntoldAGhAfterMoreThanJoinedLinesContinuedLinesWhateverTellsItIsRefusedCases => new()
	{
		{ 100, [] },
		{ 101, [103] },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhAfterMoreThanJoinedLinesContinuedLinesWhateverTellsItIsRefusedCases))]
	public void Untold_AGhAfterMoreThanJoinedLinesContinuedLinesWhateverTellsIt_IsRefused(int joined, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold("(\n" + R("echo \\\n", joined) + "GH_REPO=o/r gh pr view 1\n")));
	}

	public static TheoryData<int, bool[]> UntoldAtMostBeforeCharsOfAGhSOwnCommandBeforeItReadsCases => new()
	{
		{ 4095, [false, false, false] },
		{ 4096, [false, false, false] },
		{ 4097, [true, true, true] },
	};

	[Theory]
	[MemberData(nameof(UntoldAtMostBeforeCharsOfAGhSOwnCommandBeforeItReadsCases))]
	public void Untold_AtMostBeforeCharsOfAGhSOwnCommandBeforeIt_Reads(int length, bool[] refused)
	{
		Assert.Equal(4096, GhRepoChecker.BeforeChars);
		string[] texts =
		[
			"export GH_REPO=o/r\n(\n" + R("x", length) + "\\\ngh pr view 1\n",
			"export GH_REPO=o/r\n(\n" + R("x", length - 2) + "; gh pr view 1\n",
			"export GH_REPO=o/r\nFOO=" + R("x", length - 5) + " gh pr view 1\n",
		];

		Assert.Equal(refused, texts.Select(text => Untold(text).Count > 0));
	}

	public static TheoryData<string, int[]> UntoldALongLineOfGhWordsAgainstTheCapsJudgesCases => new()
	{
		{ "export GH_REPO=o/r\n(\n" + R("gh pr view 1; ", 20000) + "\n", [3] },
		{ "export GH_REPO=o/r\necho" + R(" gh", 20000) + " \n", [2] },
		{ "export GH_REPO=o/r\n" + R("gh pr view 1; ", 20000) + "\n", [] },
	};

	[Theory]
	[MemberData(nameof(UntoldALongLineOfGhWordsAgainstTheCapsJudgesCases))]
	public void Untold_ALongLineOfGhWordsAgainstTheCaps_Judges(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	[Fact]
	public void Untold_AGhAfterContinuedLinesLongerThanBeforeChars_IsRefused()
	{
		var text = "export GH_REPO=o/r\n(\n" + R(R("y", 10000) + "\\\n", 100) + "GH_REPO=o/r gh pr view 1\n";

		Assert.Equal([103], LinesOf(Untold(text)));
	}

	[Fact]
	public void Untold_AndTellsEveryGhOnALineJustShortOfTheCaps_Judges()
	{
		var calls = 0;
		var checker = new GhRepoChecker
		{
			TellsRepo = (before, after, exported) =>
			{
				calls++;
				return GhRepoChecker.Told(before, after, exported);
			},
		};
		var toldLines = "export GH_REPO=o/r\n" + R("gh pr view 1; ", 290) + "\n(\n" + R("gh pr view 1; ", 290) + "\n";

		Assert.Empty(LinesOf(Untold(toldLines, checker: checker)));
		Assert.Equal(580, calls);
	}

	public static TheoryData<int, int[]> UntoldAGhWithMoreThanAfterCharsAfterItOnItsLineIsRefusedCases => new()
	{
		{ 4095, [] },
		{ 4096, [] },
		{ 4097, [1] },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhWithMoreThanAfterCharsAfterItOnItsLineIsRefusedCases))]
	public void Untold_AGhWithMoreThanAfterCharsAfterItOnItsLine_IsRefused(int length, int[] refused)
	{
		Assert.Equal(4096, GhRepoChecker.AfterChars);

		Assert.Equal(refused, LinesOf(Untold("command -v gh ||" + R(" ", length - 3) + "\n")));
	}

	public static TheoryData<string> UntoldAToldGhWhoseOwnCommandGoesOnPastAfterCharsIsAcceptedCases => new()
	{
		{ "export GH_REPO=o/r\ngh api repos/o/r/pulls --jq '" + R(".[] | select(.name == \"x\") | .id, ", 150) + ".id'\n" },
		{ "GH_REPO=o/r gh api repos/o/r/pulls --jq '" + R(".[] | select(.name == \"x\") | .id, ", 150) + ".id'\n" },
		{ "gh repo view o/r --json name --jq '" + R(".[] | select(.name == \"x\") | .id, ", 150) + ".id'\n" },
		{ "export GH_REPO=o/r\n(\ngh api repos/o/r/pulls --jq '" + R(".[] | select(.name == \"x\") | .id, ", 150) + ".id'\n" },
		{ "(\nGH_REPO=o/r gh pr list --json number --jq '" + R(".[] | select(.name == \"x\") | .id, ", 150) + ".id'\n" },
		{ "export GH_REPO=o/r\ngh\tapi\trepos/o/r/pulls\t--jq\t'" + R(".id,", 1300) + ".id'\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldAToldGhWhoseOwnCommandGoesOnPastAfterCharsIsAcceptedCases))]
	public void Untold_AToldGhWhoseOwnCommandGoesOnPastAfterChars_IsAccepted(string text)
	{
		Assert.True(Jq.Length > GhRepoChecker.AfterChars);

		Assert.Empty(Untold(text));
	}

	public static TheoryData<string, int[]> UntoldAGhWhoseJudgedWordsArePastAfterCharsIsRefusedCases => new()
	{
		{ "export GH_REPO=o/r\ngh" + R(" ", 4094) + "repo view " + R("y", 5000) + "\n", [2] },
		{ "export GH_REPO=o/r\ngh" + R(" ", 5000) + "\"api\"\n", [2] },
		{ "export GH_REPO=o/r\ngh >" + R(" ", 5000) + "f \"api\"\n", [2] },
		{ "export GH_REPO=o/r\n(\ngh" + R(" ", 4094) + "repo view " + R("y", 5000) + "\n", [3] },
		{ "gh repo view" + R(" ", 5000) + "o/r\n", [1] },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhWhoseJudgedWordsArePastAfterCharsIsRefusedCases))]
	public void Untold_AGhWhoseJudgedWordsArePastAfterChars_IsRefused(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<string, int[]> UntoldAGhWhoseRestHasNoBlankInItsFirstAfterCharsIsRefusedCases => new()
	{
		{ ";" + R("x", 4094), [] },
		{ ";" + R("x", 4095), [] },
		{ ";" + R("x", 4096), [2] },
		{ ">" + R("x", 4094), [] },
		{ ">" + R("x", 4095), [] },
		{ ">" + R("x", 4096), [2] },
		{ ";" + R("x", 5000), [2] },
		{ ">" + R("x", 5000), [2] },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhWhoseRestHasNoBlankInItsFirstAfterCharsIsRefusedCases))]
	public void Untold_AGhWhoseRestHasNoBlankInItsFirstAfterChars_IsRefused(string rest, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold("export GH_REPO=o/r\ngh" + rest + "\n")));
	}

	public static TheoryData<string, int[]> UntoldAGhWhoseRedirectionTargetGoesOnPastAfterCharsIsRefusedCases => new()
	{
		{ "export GH_REPO=o/r\ngh >" + R("x", 5000) + " repo view 1\n", [2] },
		{ "export GH_REPO=o/r\n(\ngh >" + R("x", 5000) + " repo view 1\n", [3] },
	};

	[Theory]
	[MemberData(nameof(UntoldAGhWhoseRedirectionTargetGoesOnPastAfterCharsIsRefusedCases))]
	public void Untold_AGhWhoseRedirectionTargetGoesOnPastAfterChars_IsRefused(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<int, int[]> UntoldBeforeCharsOnAContinuedCommandWithoutItsContinuationsCountsCases => new()
	{
		{ 4088, [] },
		{ 4089, [] },
		{ 4090, [3] },
	};

	[Theory]
	[MemberData(nameof(UntoldBeforeCharsOnAContinuedCommandWithoutItsContinuationsCountsCases))]
	public void Untold_BeforeCharsOnAContinuedCommandWithoutItsContinuations_Counts(int length, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold("export GH_REPO=o/r\nFOO=" + R("x", length) + " \\\n  gh pr view 1\n")));
	}

	public static TheoryData<string, int, int[]> UntoldACommandMoreThanTwiceBeforeCharsLongWithItsContinuationsIsRefusedCases => new()
	{
		{ "FOO=xy", 4091, [] },
		{ "FOO=x", 4092, [] },
		{ "FOO=xy", 4092, [4095] },
	};

	[Theory]
	[MemberData(nameof(UntoldACommandMoreThanTwiceBeforeCharsLongWithItsContinuationsIsRefusedCases))]
	public void Untold_ACommandMoreThanTwiceBeforeCharsLongWithItsContinuations_IsRefused(string assignment, int continuations, int[] refused)
	{
		var text = "export GH_REPO=o/r\n" + assignment + " \\\n" + R("\\\n", continuations) + "gh pr view 1\n";

		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<int, int[]> UntoldTheStatementsBeforeASyntaxErrorInAtMostPrefixTriesParsesFindsCases => new()
	{
		{ 3, [] },
		{ 4, [] },
		{ 5, [7] },
	};

	[Theory]
	[MemberData(nameof(UntoldTheStatementsBeforeASyntaxErrorInAtMostPrefixTriesParsesFindsCases))]
	public void Untold_TheStatementsBeforeASyntaxErrorInAtMostPrefixTriesParses_Finds(int braces, int[] refused)
	{
		Assert.Equal(5, GhRepoChecker.PrefixTries);

		Assert.Equal(refused, LinesOf(Untold("export GH_REPO=o/r\n" + R("{\n", braces) + "gh pr view 1\n")));
	}

	[Fact]
	public void Untold_ASliceExpansionAfterACharacterOfSeveralBytes_Reads()
	{
		var found = UntoldBytes(Encoding.UTF8.GetBytes("echo \u00e9 ${x:1:2}\nexport GH_REPO=o/r\necho ${y:2}; sudo gh pr view 1\ngh pr view 2\n"));

		Assert.Equal([3], LinesOf(found));
	}

	public static TheoryData<string, int[]> UntoldNoExportFromAChildShellTakesCases => new()
	{
		{ "{\nexport GH_REPO=o/r\n} &\ngh pr view 1\n", [4] },
		{ "coproc {\nexport GH_REPO=o/r\n}\ngh pr view 1\n", [4] },
		{ "coproc name {\nexport GH_REPO=o/r\n}\ngh pr view 1\n", [4] },
		{ "cat <(\nexport GH_REPO=o/r\n)\ngh pr view 1\n", [4] },
		{ "cat >(\nexport GH_REPO=o/r\n)\ngh pr view 1\n", [4] },
		{ "! {\nexport GH_REPO=o/r\n}\ngh pr view 1\n", [] },
		{ "{\nexport GH_REPO=o/r\n}\ngh pr view 1\n", [] },
	};

	[Theory]
	[MemberData(nameof(UntoldNoExportFromAChildShellTakesCases))]
	public void Untold_NoExportFromAChildShell_Takes(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<string, int[]> UntoldTheContinuedLinesAfterASyntaxErrorToFindAWrapperJoinsCases => new()
	{
		{ "export GH_REPO=o/r\n(\nsudo \\\ngh pr view 1\n", [4] },
		{ "export GH_REPO=o/r\n(\nenv -i \\\n  A=1 \\\ngh pr view 1\n", [5] },
		{ "export GH_REPO=o/r\n(\nsudo \\\\\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r\n(\nsudo\ngh pr view 1\n", [] },
		{ "export GH_REPO=o/r\n(\necho \\\ngh pr view 1\n", [] },
		{ "(\nGH_REPO=o/r \\\ngh pr view 1\n", [3] },
	};

	[Theory]
	[MemberData(nameof(UntoldTheContinuedLinesAfterASyntaxErrorToFindAWrapperJoinsCases))]
	public void Untold_TheContinuedLinesAfterASyntaxErrorToFindAWrapper_Joins(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<string, int[]> UntoldHeredocsAndFilesAtTheirEdgesReadsCases => new()
	{
		{ "cat <<gh\ngh\ngh pr view 1\n", [3] },
		{ "cat <<'gh'\ngh\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "cat <<-gh\n\tgh\n", [] },
		{ "cat <<a <<gh\nx\na\ngh\n", [] },
		{ "<<EOF\ngh pr view 1\nEOF\n", [2] },
		{ "<<'EOF'\ngh pr view 1\nEOF\nexport GH_REPO=o/r\ngh pr view 2\n", [2] },
		{ "> out <<EOF\ngh pr view 1\nEOF\n", [2] },
		{ "2>/dev/null <<'EOF'\nexport GH_REPO=o/r\nEOF\ngh pr view 1\n", [4] },
		{ ": > f\nexport GH_REPO=o/r\ngh pr view 1\n", [] },
		{ "cat <<'EOF'\ngh pr view 1\nEOF", [] },
		{ "export GH_REPO=o/r\ngh pr view 1", [] },
		{ "gh pr view 1", [1] },
		{ "", [] },
		{ "#!/usr/bin/env bash\n", [] },
		{ "#!/usr/bin/env bash", [] },
		{ "\n\n  \n\t\n", [] },
		{ "# gh pr view 1\n# \\\n", [] },
	};

	[Theory]
	[MemberData(nameof(UntoldHeredocsAndFilesAtTheirEdgesReadsCases))]
	public void Untold_HeredocsAndFilesAtTheirEdges_Reads(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	public static TheoryData<string> UntoldAChainTooDeepToWalkAsAScriptThatIsntValidBashReadsCases => new()
	{
		{ "&&" },
		{ "||" },
		{ "|" },
	};

	[Theory]
	[MemberData(nameof(UntoldAChainTooDeepToWalkAsAScriptThatIsntValidBashReadsCases))]
	public void Untold_AChainTooDeepToWalkAsAScriptThatIsntValidBash_Reads(string separator)
	{
		var chain = R($"true {separator} ", 1500) + "true\n";

		Assert.Equal([3], LinesOf(Untold("export GH_REPO=o/r\n" + chain + "gh pr view 1\n")));
		Assert.Empty(LinesOf(Untold("export GH_REPO=o/r\n" + R($"true {separator} ", LongChain) + "true\ngh pr view 1\n")));
	}

	public static TheoryData<string, int[]> UntoldTheGhRepoOkMarkerOnlyInACommentHonoursCases => new()
	{
		{ "gh pr merge 1 --body \"# gh-repo: ok\"\n", [1] },
		{ "echo '# gh-repo: ok'; gh pr merge 1\n", [1] },
		{ "gh pr merge 1 '<!-- gh-repo: ok -->'\n", [1] },
		{ "cat <<'EOF'\n# gh-repo: ok\nEOF\ngh pr view 1\n", [4] },
		{ "command -v gh # gh-repo: ok\n", [] },
		{ "command -v gh >/dev/null # gh-repo: ok\n", [] },
		{ "echo \"#\" gh # gh-repo: ok\n", [] },
		{ "bash <<EOF\ncommand -v gh # gh-repo: ok\nEOF\n", [] },
		{ "gh pr merge 1 <<'# gh-repo: ok'\n# gh-repo: ok\n", [1] },
		{ "(\ncommand -v gh # gh-repo: ok\n", [] },
	};

	[Theory]
	[MemberData(nameof(UntoldTheGhRepoOkMarkerOnlyInACommentHonoursCases))]
	public void Untold_TheGhRepoOkMarkerOnlyInAComment_Honours(string text, int[] refused)
	{
		Assert.Equal(refused, LinesOf(Untold(text)));
	}

	// #336: GH_REPO=o/r before gh[abc] is no longer an assignment before a gh command, since gh[abc] isn't gh. It is a plain assignment
	// on a line of its own word, which ends the export above it as any other does, so the gh on the next line is untold. Before #336 the
	// line read as a told gh command and the export stood. The change fails closed.
	[Fact]
	public void Untold_AnAssignmentBeforeGhFollowedByABracket_EndsTheExportAboveIt()
	{
		var text = "export GH_REPO=o/r\nGH_REPO=o/r gh[abc]\ngh pr view 1\n";

		AssertRefusedAt(Untold(text), text, 3);
		Assert.Empty(Untold("export GH_REPO=o/r\nGH_REPO=o/r gh pr list\ngh pr view 1\n"));
	}
}
