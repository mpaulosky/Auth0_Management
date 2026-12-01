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
}
