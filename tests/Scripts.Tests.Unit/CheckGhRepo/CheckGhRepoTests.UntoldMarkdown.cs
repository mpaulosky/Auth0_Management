using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

using Baseline.GhRepo;

namespace Baseline.Tests;

// untold_markdown(): the gh commands in a skill's code (fences, indented blocks, <pre>, code spans and elements).
public sealed partial class CheckGhRepoTests
{
	public static TheoryData<string, int> UntoldMarkdownAGhCommandInCodeNotToldItsRepositoryIsRefusedCases => new()
	{
		{ "```bash\ngh pr view 1\n```\n", 2 },
		{ "```\ngh pr view 1\n```\n", 2 },
		{ "~~~\ngh pr view 1\n~~~\n", 2 },
		{ "   ```bash\ngh pr view 1\n   ```\n", 2 },
		{ "Run `gh pr view 1` to see it.\n", 1 },
		{ "- Run `gh pr list`\n", 1 },
		{ "1. Then ``gh pr list`` shows them.\n", 1 },
		{ "Use `gh pr view 1` or `gh pr view 2 --repo o/r`.\n", 1 },
		{ "```bash\nGH_REPO=\"$repo\" gh pr view 1\n```\n", 2 },
		{ "```bash\ngh pr view 1 --repo \"$repo\"\n```\n", 2 },
		{ "```bash\nexport GH_REPO=o/r\ngh pr view 1\n```\n", 3 },
		{ "```bash\nGH_REPO=o/r echo; gh pr view 1\n```\n", 2 },
		{ "```bash\nGH_REPO= gh pr view 1\n```\n", 2 },
		{ "```bash\ngh api repos/o/r/pulls --repo o/r\n```\n", 2 },
		{ "```bash\ngh api repos/{owner}/{repo}/pulls\n```\n", 2 },
		{ "```bash\ngh repo view\n```\n", 2 },
		{ "```bash\ngh repo view --json name\n```\n", 2 },
		{ "```bash\ngh repo view --repo o/r\n```\n", 2 },
		{ "```bash\nGH_REPO=o/r gh repo view\n```\n", 2 },
		{ "Run `gh repo edit --enable-auto-merge`.\n", 1 },
		{ "```bash\ngh \\\n  pr view 1 --repo o/r\n```\n", 2 },
		{ "```bash\ngh pr view 1 \\\n  --repo o/r\n```\n", 2 },
		{ "```bash\ngh \"$@\"\n```\n", 2 },
		{ "```bash\ngh $sub view 1\n```\n", 2 },
		{ "```bash\ngh\n```\n", 2 },
		{ "```bash\necho\ngh pr view 1\n", 3 },
		{ "````\n```\ngh pr view 1\n```\n````\n", 3 },
		{ "~~~\n```\ngh pr view 1\n```\n~~~\n", 3 },
		{ "```bash\necho\n```\n```bash\ngh pr view 1\n```\n", 5 },
		{ "Text\n\n```bash\necho\n```\n\nMore `gh issue list`\n", 7 },
		{ "> ```bash\n> gh pr view 1\n> ```\n", 2 },
		{ "> [!NOTE]\n> ```bash\n> gh pr view 1\n> ```\n", 3 },
		{ ">> ```bash\n>> gh pr view 1\n>> ```\n", 2 },
		{ "- ```bash\n  gh pr view 1\n  ```\n", 2 },
		{ "1. ```bash\n   gh pr view 1\n   ```\n", 2 },
		{ "* Step:\n  > ```bash\n  > gh pr view 1\n  > ```\n", 3 },
		{ "> ~~~\n> gh pr view 1\n> ~~~\n", 2 },
		{ "- ```bash\n  gh pr view 1\n", 2 },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownAGhCommandInCodeNotToldItsRepositoryIsRefusedCases))]
	public void UntoldMarkdown_AGhCommandInCodeNotToldItsRepository_IsRefused(string text, int line)
	{
		AssertRefusedAt(UntoldMd(text), text, line);
	}

	public static TheoryData<string> UntoldMarkdownWhatIsToldOrNotACommandIsAcceptedCases => new()
	{
		{ "```bash\nGH_REPO=o/r gh pr view 1\n```\n" },
		{ "```bash\nGH_REPO=\"${repo:?}\" gh pr view 1\n```\n" },
		{ "```bash\nGH_REPO=\"${GITHUB_REPOSITORY:?}\" gh issue list\n```\n" },
		{ "```bash\nGH_REPO=o/r gh api repos/{owner}/{repo}/pulls\n```\n" },
		{ "```bash\ngh pr view 1 --repo o/r\n```\n" },
		{ "```bash\ngh pr view 1 --repo=o/r\n```\n" },
		{ "```bash\ngh pr view 1 -R o/r\n```\n" },
		{ "```bash\ngh pr list --state open --repo \"${repo:?}\"\n```\n" },
		{ "```bash\ngh pr list --json number -R o/r --limit 5\n```\n" },
		{ "```bash\ngh repo view o/r\n```\n" },
		{ "```bash\ngh repo view \"${repo:?}\" --json name\n```\n" },
		{ "```bash\ngh repo edit o/r --enable-auto-merge\n```\n" },
		{ "```bash\ngh repo list mpaulosky\n```\n" },
		{ "```bash\ngh repo list\n```\n" },
		{ "```bash\nGH_REPO=o/r gh repo rename new-name\n```\n" },
		{ "Run `GH_REPO=o/r gh pr view 1`.\n" },
		{ "Run `gh pr view 1 --repo o/r`.\n" },
		{ "Run `gh pr view 1 -R o/r` or `GH_REPO=o/r gh pr list`.\n" },
		{ "~~~\nGH_REPO=o/r gh pr view 1\n~~~\n" },
		{ "> ```bash\n> gh pr view 1 --repo o/r\n> ```\n" },
		{ "- ```bash\n  GH_REPO=o/r gh pr view 1\n  ```\n" },
		{ "> ```bash\n> echo hi\n> ```\n> gh pr view 1\n" },
		{ "- ```bash\n  echo hi\n  ```\n  gh pr view 1\n" },
		{ "- Run `gh repo view o/r`\n" },
		{ "Needs the gh CLI.\n" },
		{ "The gh command reaches the default repository.\n" },
		{ "Install gh first; `gh` is a program.\n" },
		{ "Call `gh` to talk to GitHub.\n" },
		{ "```bash\nneigh pr view 1\ngh_ pr view 1\n```\n" },
		{ "Plain gh pr view 1 outside code.\n" },
		{ "# gh pr view 1\n\n- gh issue list\n" },
		{ "```bash\necho hi\n```\ngh pr view 1\n" },
		{ "```bash\necho hi\n```\n\nRun gh pr view 1 yourself.\n" },
		{ "~~~\necho hi\n~~~\ngh pr list\n" },
		{ "````\n```\necho\n```\n````\ngh pr list\n" },
		{ "Use `gh pr view 1 for it.\n" },
		{ "```bash\necho hi\n```\n" },
		{ "" },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownWhatIsToldOrNotACommandIsAcceptedCases))]
	public void UntoldMarkdown_WhatIsToldOrNotACommand_IsAccepted(string text)
	{
		Assert.Empty(UntoldMd(text));
	}

	[Fact]
	public void UntoldMarkdown_TheFileAndLineOfTheWholeLine_Names()
	{
		var found = UntoldMd("# Title\n\n```bash\ngh repo view o/r\ngh pr view 1\n```\n\nTry `gh pr list` now.\n");

		var path = Path.Join(tmp, "SKILL.md");
		Assert.Equal([$"{path}:5: gh pr view 1", $"{path}:8: Try `gh pr list` now."], found);
	}

	[Fact]
	public void UntoldMarkdown_EachCommandOnItsOwn_Judges()
	{
		var found = UntoldMd("```bash\nexport GH_REPO=o/r\nGH_REPO=o/r gh pr view 1\ngh pr list\n```\n");

		Assert.Equal([$"{Path.Join(tmp, "SKILL.md")}:4: gh pr list"], found);
	}

	[Fact]
	public void UntoldMarkdown_CrlfLineEndings_Reads()
	{
		var found = UntoldMd("```bash\r\ngh pr view 1 --repo o/r\r\ngh pr list\r\n```\r\n");

		Assert.Equal([$"{Path.Join(tmp, "SKILL.md")}:3: gh pr list"], found);
	}

	[Fact]
	public void UntoldMarkdown_AFileThatIsntUtf8_Reads()
	{
		var path = WriteBytes("SKILL.md", B("caf\u00e9\n```bash\ngh pr view 1\n```\n"));

		var found = new GhRepoChecker().UntoldMarkdown(path);

		Assert.Equal([$"{path}:3: gh pr view 1"], found);
	}

	[Fact]
	public void UntoldMarkdown_AFileWithANulByteWithTheNulRemoved_Reads()
	{
		var path = WriteBytes("SKILL.md", B("\0```\ngh pr view 1\n```\n"));

		var found = new GhRepoChecker().UntoldMarkdown(path);

		Assert.Equal([$"{path}:2: gh pr view 1"], found);
	}

	public static TheoryData<string> UntoldMarkdownALineMarkedGhRepoOkAndAFolderNamedGhIsSkippedCases => new()
	{
		{ "Needs `gh` <!-- gh-repo: ok -->, as in `gh auth status`.\n" },
		{ "```bash\ncommand -v gh # gh-repo: ok\n```\n" },
		{ "Keep the token in `~/.config/gh/hosts.yml`.\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownALineMarkedGhRepoOkAndAFolderNamedGhIsSkippedCases))]
	public void UntoldMarkdown_ALineMarkedGhRepoOkAndAFolderNamedGh_IsSkipped(string text)
	{
		Assert.Empty(UntoldMd(text));
	}

	[Fact]
	public void UntoldMarkdown_TheNextLineAfterAMarkedOne_StillRefuses()
	{
		var found = UntoldMd("`gh auth status` <!-- gh-repo: ok -->\n`gh pr view 1`\n");

		Assert.Equal([2], LinesOf(found));
	}

	public static TheoryData<string, int> UntoldMarkdownAGhExeCommandInCodeNotToldItsRepositoryIsRefusedCases => new()
	{
		{ "```bash\ngh.exe pr view 1\n```\n", 2 },
		{ "Run `gh.exe pr list`.\n", 1 },
		{ "```bash\ngh.exe repo view\n```\n", 2 },
		{ "```bash\ngh.exe pr view 1 --repo o/r\ngh.exe pr list\n```\n", 3 },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownAGhExeCommandInCodeNotToldItsRepositoryIsRefusedCases))]
	public void UntoldMarkdown_AGhExeCommandInCodeNotToldItsRepository_IsRefused(string text, int line)
	{
		AssertRefusedAt(UntoldMd(text), text, line);
	}

	public static TheoryData<string> UntoldMarkdownAGhExeCommandToldItsRepositoryOrNamedInProseIsAcceptedCases => new()
	{
		{ "```bash\ngh.exe pr view 1 --repo o/r\n```\n" },
		{ "```bash\nGH_REPO=o/r gh.exe pr view 1\n```\n" },
		{ "Run `gh.exe pr view 1 -R o/r`.\n" },
		{ "Needs the gh.exe CLI.\n" },
		{ "Install `gh.exe` first.\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownAGhExeCommandToldItsRepositoryOrNamedInProseIsAcceptedCases))]
	public void UntoldMarkdown_AGhExeCommandToldItsRepositoryOrNamedInProse_IsAccepted(string text)
	{
		Assert.Empty(UntoldMd(text));
	}

	public static TheoryData<string, int> UntoldMarkdownAPlaceholderRepositoryAfterRepoIsRefusedCases => new()
	{
		{ "```bash\ngh pr view 1 --repo <owner>/<repo>\n```\n", 2 },
		{ "```bash\ngh pr view 1 --repo=<owner>/<repo>\n```\n", 2 },
		{ "```bash\ngh pr view 1 -R <owner>/<repo>\n```\n", 2 },
		{ "```bash\nGH_REPO=<owner>/<repo> gh pr view 1\n```\n", 2 },
		{ "```bash\ngh repo view <owner>/<repo>\n```\n", 2 },
		{ "Run `gh pr list --repo <owner>/<repo>`.\n", 1 },
		{ "Run `gh pr list -R OWNER/REPO` or `gh pr list --repo <owner>/<repo>`.\n", 1 },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownAPlaceholderRepositoryAfterRepoIsRefusedCases))]
	public void UntoldMarkdown_APlaceholderRepositoryAfterRepo_IsRefused(string text, int line)
	{
		AssertRefusedAt(UntoldMd(text), text, line);
	}

	public static TheoryData<string, int> UntoldMarkdownAGhCommandInAnIndentedCodeBlockIsRefusedCases => new()
	{
		{ "Intro.\n\n    gh pr view 1\n", 3 },
		{ "Intro.\n\n\tgh pr view 1\n", 3 },
		{ "Intro.\n\n        gh pr view 1\n", 3 },
		{ "Intro.\n\n    echo hi\n    gh pr view 1\n", 4 },
		{ "Intro.\n\n    echo hi\n\n    gh pr view 1\n", 5 },
		{ "Intro.\n\n    gh pr view 1 --repo o/r\n    gh pr list\n", 4 },
		{ "# Title\n\n    GH_REPO=\"$repo\" gh pr view 1\n", 3 },
		{ "> Intro.\n\nText.\n\n    gh issue list\n", 5 },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownAGhCommandInAnIndentedCodeBlockIsRefusedCases))]
	public void UntoldMarkdown_AGhCommandInAnIndentedCodeBlock_IsRefused(string text, int line)
	{
		AssertRefusedAt(UntoldMd(text), text, line);
	}

	public static TheoryData<string> UntoldMarkdownAnIndentedBlockThatIsToldAndWhatIsNoSuchBlockIsAcceptedCases => new()
	{
		{ "Intro.\n\n    gh pr view 1 --repo o/r\n" },
		{ "Intro.\n\n\tgh pr view 1 --repo o/r\n" },
		{ "Intro.\n\n    GH_REPO=o/r gh pr view 1\n" },
		{ "Intro.\n\n    echo hi\n" },
		{ "Intro.\n\n   gh pr view 1\n" },
		{ "Intro.\n    gh pr view 1\n" },
		{ "- Run it:\n    gh pr view 1\n" },
		{ "- Run it\n\n    gh pr view 1 by hand\n" },
		{ "1. Run it\n\n    gh pr view 1 by hand\n" },
		{ "* Item\n  gh pr view 1\n" },
		{ "Intro.\n\n    echo hi\n\nThen gh pr view 1 by hand.\n" },
		{ "Intro.\n\n    gh pr view 1 <!-- gh-repo: ok -->\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownAnIndentedBlockThatIsToldAndWhatIsNoSuchBlockIsAcceptedCases))]
	public void UntoldMarkdown_AnIndentedBlockThatIsToldAndWhatIsNoSuchBlock_IsAccepted(string text)
	{
		Assert.Empty(UntoldMd(text));
	}

	public static TheoryData<string, int> UntoldMarkdownAGhCommandInAPreBlockIsRefusedCases => new()
	{
		{ "<pre>\ngh pr view 1\n</pre>\n", 2 },
		{ "<pre>\necho hi\ngh pr view 1\n</pre>\n", 3 },
		{ "<pre class=\"sh\">\ngh pr view 1\n</pre>\n", 2 },
		{ "<pre><code>gh pr view 1\n</code></pre>\n", 1 },
		{ "<pre><code class=\"language-bash\">\ngh pr view 1\n</code></pre>\n", 2 },
		{ "<pre>gh pr view 1</pre>\n", 1 },
		{ "Text\n\n<pre>\n\ngh pr view 1\n\n</pre>\n", 5 },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownAGhCommandInAPreBlockIsRefusedCases))]
	public void UntoldMarkdown_AGhCommandInAPreBlock_IsRefused(string text, int line)
	{
		AssertRefusedAt(UntoldMd(text), text, line);
	}

	public static TheoryData<string> UntoldMarkdownAPreBlockThatIsToldOrEndedOrOptedOutIsAcceptedCases => new()
	{
		{ "<pre>\ngh pr view 1 --repo o/r\n</pre>\n" },
		{ "<pre><code>GH_REPO=o/r gh pr view 1\n</code></pre>\n" },
		{ "<pre>gh pr view 1 --repo o/r</pre>\n" },
		{ "<pre>\necho hi\n</pre>\nRun gh pr view 1 yourself.\n" },
		{ "<pre>echo hi</pre>\ngh pr view 1\n" },
		{ "<prefix>\ngh pr view 1\n</prefix>\n" },
		{ "<pre>\ngh pr view 1 <!-- gh-repo: ok -->\n</pre>\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownAPreBlockThatIsToldOrEndedOrOptedOutIsAcceptedCases))]
	public void UntoldMarkdown_APreBlockThatIsToldOrEndedOrOptedOut_IsAccepted(string text)
	{
		Assert.Empty(UntoldMd(text));
	}

	public static TheoryData<string, int> UntoldMarkdownAGhCommandInACodeElementIsRefusedCases => new()
	{
		{ "Run <code>gh pr view 1</code> now.\n", 1 },
		{ "Text\n<code>gh issue list</code>\n", 2 },
		{ "Use <code>gh pr view 1 --repo o/r</code> or <code>gh pr list</code>.\n", 1 },
		{ "<code class=\"sh\">gh pr view 1</code>\n", 1 },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownAGhCommandInACodeElementIsRefusedCases))]
	public void UntoldMarkdown_AGhCommandInACodeElement_IsRefused(string text, int line)
	{
		AssertRefusedAt(UntoldMd(text), text, line);
	}

	public static TheoryData<string> UntoldMarkdownACodeElementThatIsToldOrNamesTheToolOrIsOptedOutIsAcceptedCases => new()
	{
		{ "Run <code>gh pr view 1 --repo o/r</code> now.\n" },
		{ "Run <code>GH_REPO=o/r gh pr view 1</code>.\n" },
		{ "Needs <code>gh</code> installed.\n" },
		{ "Needs <code>gh.exe</code> installed.\n" },
		{ "Run <code>gh pr view 1</code> now <!-- gh-repo: ok -->\n" },
		{ "Run <code>gh pr view 1\nnow</code>.\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownACodeElementThatIsToldOrNamesTheToolOrIsOptedOutIsAcceptedCases))]
	public void UntoldMarkdown_ACodeElementThatIsToldOrNamesTheToolOrIsOptedOut_IsAccepted(string text)
	{
		Assert.Empty(UntoldMd(text));
	}

	public static TheoryData<string> UntoldMarkdownHtmlCommentsScriptsOrStylesDoesntReadCases => new()
	{
		{ "<!-- gh pr view 1 -->\n" },
		{ "<!--\ngh pr view 1\n-->\n" },
		{ "<script>\ngh pr view 1\n</script>\n" },
		{ "<script>gh pr view 1</script>\n" },
		{ "<style>\ngh pr view 1\n</style>\n" },
		{ "<style>gh pr view 1</style>\n" },
	};

	[Theory]
	[MemberData(nameof(UntoldMarkdownHtmlCommentsScriptsOrStylesDoesntReadCases))]
	public void UntoldMarkdown_HtmlCommentsScriptsOrStyles_DoesntRead(string text)
	{
		Assert.Empty(UntoldMd(text));
	}

	[Fact]
	public void UntoldMarkdown_ACarriageReturnInsideALine_Escapes()
	{
		var found = UntoldMd("`gh pr view 1`\r::error::x\n");

		var entry = Assert.Single(found);
		Assert.DoesNotContain("\r", entry, StringComparison.Ordinal);
		Assert.EndsWith("\\r::error::x", entry, StringComparison.Ordinal);
	}

	// #336 in a skill's code: gh followed by a bracket expression of letters, digits and _ is a longer word there too.
	[Theory]
	[InlineData("A token is `gh[pousr]_` and 36 letters or digits.\n")]
	[InlineData("Run `ls gh[abc]`.\n")]
	[InlineData("```bash\nTOKEN_RE='(?:gh[pousr]_[A-Za-z0-9]{36}|github_pat_[A-Za-z0-9_]{22,})'\n```\n")]
	[InlineData("```bash\ngh.exe[1] pr view 1\n```\n")]
	public void UntoldMarkdown_GhFollowedByABracketInCode_DoesntRead(string text)
	{
		Assert.Empty(UntoldMd(text));
	}

	// Any other bracket after gh may glob to gh or gh.exe, so it stays refused in a skill's code.
	[Theory]
	[InlineData("Run `gh[.]exe pr view 1`.\n", 1)]
	[InlineData("```bash\ngh[.]exe pr view 1\n```\n", 2)]
	[InlineData("```bash\ngh[[:punct:]]exe pr view 1\n```\n", 2)]
	public void UntoldMarkdown_GhFollowedByABracketThatMayGlobToGhInCode_IsRefused(string text, int line)
	{
		AssertRefusedAt(UntoldMd(text), text, line);
	}
}
