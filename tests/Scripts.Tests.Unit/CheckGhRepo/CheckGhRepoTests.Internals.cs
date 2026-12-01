using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

using Baseline.GhRepo;

namespace Baseline.Tests;

// The checker's constants and the pieces the Python tests called directly: kind, parse, is_statement, shfmt_version.
public sealed partial class CheckGhRepoTests
{
	[Fact]
	public void GhRepoChecker_Members_KeepNoListOfFilesToSkip()
	{
		var members = typeof(GhRepoChecker).GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance)
			.Select(member => member.Name).ToList();

		Assert.DoesNotContain(members, name => name.Contains("Owned", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void Scope_Folders_AreScriptsGithubCiAndSkills()
	{
		Assert.Equal([".claude/skills", ".github/ci", "scripts"], GhRepoChecker.Scope.Order(StringComparer.Ordinal));
	}

	public static TheoryData<string, string?> KindAnExtensionTellsMarkdownFromShellCases => new()
	{
		{ "a.md", "markdown" },
		{ "a.sh", "shell" },
		{ "a.bash", "shell" },
		{ "a.py", null },
		{ "a.txt", null },
		{ "a.mts", null },
	};

	[Theory]
	[MemberData(nameof(KindAnExtensionTellsMarkdownFromShellCases))]
	public void Kind_AnExtension_TellsMarkdownFromShell(string name, string? expected)
	{
		var path = Write(Path.Join(tmp, name), "x\n");

		Assert.Equal(expected, GhRepoChecker.Kind(path));
	}

	// Python 3.12's Path.suffix (CI's python3 ran check_gh_repo.py): the name from its last dot, only when that dot is neither its first
	// character nor its last. So a trailing dot is no suffix (3.14 gives "."), and "..sh" ends in .sh (3.14 gives "").
	public static TheoryData<string, bool, string?> KindASuffixIsReadAsPython312DoesCases => new()
	{
		{ "x.", true, "shell" },
		{ "x.", false, null },
		{ "y..", true, "shell" },
		{ "..sh", false, "shell" },
		{ "..md", false, "markdown" },
		{ "..py", true, null },
		{ ".sh", false, null },
		{ ".sh", true, "shell" },
		{ "...", true, "shell" },
	};

	[Theory]
	[MemberData(nameof(KindASuffixIsReadAsPython312DoesCases))]
	public void Kind_ASuffix_IsReadAsPython312Does(string name, bool extensionlessIsShell, string? expected)
	{
		var path = Write(Path.Join(tmp, name), "x\n");

		Assert.Equal(expected, GhRepoChecker.Kind(path, extensionlessIsShell));
	}

	[Fact]
	public void Kind_AnExtensionlessFile_IsToldByItsShebang()
	{
		var shell = Write(Path.Join(tmp, "shell"), "#!/usr/bin/env bash\n");
		var python = Write(Path.Join(tmp, "python"), "#!/usr/bin/env python3\n");
		var plain = Write(Path.Join(tmp, "plain"), "echo\n");

		Assert.Equal(["shell", null, null], new[] { shell, python, plain }.Select(path => GhRepoChecker.Kind(path)));
	}

	[Fact]
	public void CheckGhRepoCs_Source_UsesNothingThatReachesTheNetwork()
	{
		var source = File.ReadAllText(Repo.Path(".github", "scripts", "check_gh_repo.cs"));

		var usings = Regex.Matches(source, @"^\s*using\s+(?:static\s+)?([\w.]+)\s*;", RegexOptions.Multiline).Select(match => match.Groups[1].Value).ToList();

		Assert.NotEmpty(usings);
		Assert.DoesNotContain(usings, name => name.StartsWith("System.Net", StringComparison.Ordinal));
		foreach (var type in (string[])["HttpClient", "WebClient", "Socket", "TcpClient", "System.Net."])
			Assert.DoesNotContain(type, source, StringComparison.Ordinal);
	}

	[Fact]
	public void DefaultCommentPasses_Value_IsTen()
	{
		Assert.Equal(10, GhRepoChecker.DefaultCommentPasses);
		Assert.Equal(10, new GhRepoChecker().CommentPasses);
	}

	[Fact]
	public void Parse_BlanksThatKeepChanging_ReadAsInvalidBash()
	{
		const string text = "a # x \\\nb # y \\\n";
		var second = text.IndexOf('#', text.IndexOf('\n', StringComparison.Ordinal));
		var checker = new GhRepoChecker { ShfmtParser = FakeTrees(([0], null), ([0], null), ([0, second], null)) };

		Assert.Equal(new Parsed(null, 1), checker.Parse(text));
	}

	[Fact]
	public void Parse_BlanksPutBackForBothReasons_ReadAsInvalidBash()
	{
		const string text = "a # x \\\nb\nc # y \\\nd\n";
		int first = text.IndexOf('#', StringComparison.Ordinal), second = text.LastIndexOf('#');
		var checker = new GhRepoChecker { ShfmtParser = FakeTrees(([first, second], null), ([second], null), ([], 4), ([first, second], null)) };

		Assert.Equal(new Parsed(null, 1), checker.Parse(text));
	}

	[Fact]
	public void Parse_ErrorsBlamedOnCommentBlanks_ReadUpToTheFirst()
	{
		const string text = "a # x \\\nb\nc # y \\\nd\n";
		int first = text.IndexOf('#', StringComparison.Ordinal), second = text.LastIndexOf('#');
		var checker = new GhRepoChecker { ShfmtParser = FakeTrees(([first, second], null), ([], 4), ([], 2), ([first, second], null)) };

		Assert.Equal(new Parsed(null, 2), checker.Parse(text));
	}

	public static TheoryData<string> ShfmtVersionV314OrALaterV3IsAcceptedCases => new()
	{
		{ "v3.14.1" },
		{ "v3.14.0" },
		{ "v3.15.0" },
		{ "v3.100.2" },
	};

	[Theory]
	[MemberData(nameof(ShfmtVersionV314OrALaterV3IsAcceptedCases))]
	public void ShfmtVersion_V3_14OrALaterV3_IsAccepted(string version)
	{
		var checker = new GhRepoChecker { Shfmt = FakeShfmt($"echo {version}\n") };

		checker.ShfmtVersion();

		Assert.True(checker.ShfmtChecked);
	}

	[Fact]
	public void IsStatement_AStatementAnElifAnElseAndAnIf_AreToldApart()
	{
		var tree = new GhRepoChecker().Parse("if a; then\n  b\nelif c; then\n  d\nelse\n  e\nfi\n> out\n").Tree!;
		var clause = tree["Stmts"]![0]!["Cmd"];
		var elifBranch = clause!["Else"];

		Assert.True(GhRepoChecker.IsStatement(tree["Stmts"]![0]));
		Assert.True(GhRepoChecker.IsStatement(tree["Stmts"]![1]));
		Assert.False(GhRepoChecker.IsStatement(clause));
		Assert.False(GhRepoChecker.IsStatement(elifBranch));
		Assert.False(GhRepoChecker.IsStatement(elifBranch!["Else"]));
	}

	// H1 on #165: shfmt is looked up in absolute PATH folders only. A relative entry names a folder of the cwd (this one reaches a
	// planted shfmt from the test host's cwd, read and never changed); the cwd itself, and an empty entry, are covered by
	// CheckGhRepoShfmtLookupTests, which runs the checker as a child process with a cwd of its own.
	[Fact]
	public void FindOnPath_ARelativeEntryThatReachesAPlantedShfmt_IsSkipped()
	{
		var planted = FakeShfmt("echo planted\n");
		var real = LinkFakeShfmt(Path.Join(tmp, "real", "shfmt"), "echo real\n");
		var relative = Path.GetRelativePath(Environment.CurrentDirectory, Path.GetDirectoryName(planted)!);
		Assert.False(Path.IsPathRooted(relative));

		var found = GhRepoChecker.FindOnPath("shfmt", $":{relative}:./{relative}:{Path.GetDirectoryName(real)}");

		Assert.Equal(real, found);
	}

	[Fact]
	public void FindOnPath_AFolderAPlainFileAndABrokenLinkNamedShfmt_AreSkipped()
	{
		Directory.CreateDirectory(Path.Join(tmp, "a", "shfmt"));
		Write(Path.Join(tmp, "b", "shfmt"), "#!/bin/sh\necho not executable\n");
		Directory.CreateDirectory(Path.Join(tmp, "c"));
		File.CreateSymbolicLink(Path.Join(tmp, "c", "shfmt"), Path.Join(tmp, "nowhere"));
		var real = LinkFakeShfmt(Path.Join(tmp, "d", "shfmt"), "echo real\n");

		var found = GhRepoChecker.FindOnPath("shfmt", string.Join(':', new[] { "a", "b", "c", "d" }.Select(name => Path.Join(tmp, name))));

		Assert.Equal(real, found);
	}

	[Fact]
	public void FindOnPath_NoShfmtInAnyAbsoluteFolder_IsNull()
	{
		Directory.CreateDirectory(Path.Join(tmp, "empty"));

		Assert.Null(GhRepoChecker.FindOnPath("shfmt", $"::.:{Path.Join(tmp, "empty")}:{Path.Join(tmp, "missing")}"));
	}

	[Fact]
	public void RunProcessDefault_NoShfmtOnTheCallsPath_ThrowsWin32ExceptionAndRunsNothing()
	{
		var planted = FakeShfmt($": > '{Path.Join(tmp, "ran")}'\n");
		var relative = Path.GetRelativePath(Environment.CurrentDirectory, Path.GetDirectoryName(planted)!);
		var call = new ShfmtCall("shfmt", ["--version"], [], TimeSpan.FromSeconds(10), tmp,
			new Dictionary<string, string> { ["PATH"] = $":{relative}:{Path.Join(tmp, "missing")}" });

		var error = Assert.Throws<System.ComponentModel.Win32Exception>(() => GhRepoChecker.RunProcessDefault(call));

		Assert.Equal("no executable shfmt in an absolute PATH folder", error.Message);
		Assert.False(File.Exists(Path.Join(tmp, "ran")));
	}

	[Fact]
	public void RunProcessDefault_ABareShfmt_RunsTheOneOnTheCallsPath()
	{
		var real = LinkFakeShfmt(Path.Join(tmp, "real", "shfmt"), "echo \"$0\"\n");
		var call = new ShfmtCall("shfmt", ["--version"], [], TimeSpan.FromSeconds(10), tmp,
			new Dictionary<string, string> { ["PATH"] = $"{Path.Join(tmp, "missing")}:{Path.GetDirectoryName(real)}" });

		var output = GhRepoChecker.RunProcessDefault(call);

		Assert.Equal(0, output.ExitCode);
		Assert.Equal(real + "\n", Encoding.UTF8.GetString(output.Stdout));
	}
}
