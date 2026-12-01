using System.Text.Json;

namespace Baseline.Tests;

// Tests of this repo's .github/scripts/DiscoverTests.cs, one method each (named Method_Scenario_Expected), on throwaway folders.
// In the scripts' namespace, Baseline, beside their Script and Arguments.
public sealed class DiscoverTestsTests : IDisposable
{
	const string True = "<IsTestProject>true</IsTestProject>";

	const string ImportParent = "<Import Project=\"$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))\" />";

	// A folder of the test's own, removed when it ends.
	readonly string tmp = Directory.CreateTempSubdirectory("discover-tests.").FullName;

	public void Dispose() => Directory.Delete(tmp, true);

	static void WriteFile(string path, string text)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, text);
	}

	// Writes tests/<folder>/<folder>.csproj under root, holding body; returns its path.
	static string Project(string root, string folder, string body = "")
	{
		var path = Path.Join(root, "tests", folder, $"{folder}.csproj");
		WriteFile(path, $"<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>{body}</PropertyGroup>\n</Project>\n");
		return path;
	}

	static void Props(string directory, string body) =>
			WriteFile(Path.Join(directory, "Directory.Build.props"), $"<Project>\n  <PropertyGroup>{body}</PropertyGroup>\n</Project>\n");

	static void PropsFile(string directory, string body, string outside = "") =>
			WriteFile(Path.Join(directory, "Directory.Build.props"), $"<Project>\n  {outside}\n  <PropertyGroup>{body}</PropertyGroup>\n</Project>\n");

	static string When(string condition, string body) => $"<PropertyGroup Condition=\"{condition}\">{body}</PropertyGroup>";

	static List<string> Names(string root, TextWriter? log = null) =>
			[.. DiscoverTests.Discover(root, log ?? new StringWriter()).Entries.Select(entry => entry.TestName)];

	// main(argv): (exit code, stdout, stderr).
	static (int Code, string Stdout, string Stderr) RunMain(params string[] args)
	{
		StringWriter stdout = new(), stderr = new();
		var code = DiscoverTests.Run(args, stdout, stderr);
		return (code, stdout.ToString(), stderr.ToString());
	}

	// main(["--root", root, "--output", <a file in tmp>]): (exit code, the output's text, or "" when none was written, stdout).
	(int Code, string Output, string Stdout) Run(string root)
	{
		var output = Path.Join(tmp, "github_output");
		var (code, stdout, _) = RunMain("--root", root, "--output", output);
		return (code, File.Exists(output) ? File.ReadAllText(output) : "", stdout);
	}

	[Fact]
	public void IsTestProject_CsprojSetsIsTestProject_ReturnsTrue()
	{
		Project(tmp, "App.Tests", True);

		Assert.Equal(["App.Tests"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_ProjectSettingNothing_ReturnsFalse()
	{
		Project(tmp, "App.Tests", True);
		Project(tmp, "TestingSupport.Library");

		Assert.Equal(["App.Tests"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_SetInTestsDirectoryBuildProps_ReturnsTrue()
	{
		// A repo can set it once, in tests/Directory.Build.props, for every test project.
		Props(Path.Join(tmp, "tests"), True);
		Project(tmp, "Web.Tests.Unit");
		Project(tmp, "Web.Tests.Bunit");

		Assert.Equal(["Web.Tests.Bunit", "Web.Tests.Unit"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_CsprojOverridesDirectoryBuildProps_UsesTheCsprojValue()
	{
		Props(Path.Join(tmp, "tests"), True);
		Project(tmp, "Web.Tests.Unit");
		Project(tmp, "TestingSupport.Library", "<IsTestProject>false</IsTestProject>");

		Assert.Equal(["Web.Tests.Unit"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_SeveralDirectoryBuildProps_ReadsOnlyTheNearest()
	{
		// MSBuild imports just the nearest one, so it hides tests/Directory.Build.props.
		Props(Path.Join(tmp, "tests"), True);
		Props(Path.Join(tmp, "tests", "Web.Tests.Unit"), "<Nullable>enable</Nullable>");
		Project(tmp, "Web.Tests.Unit");
		Project(tmp, "Web.Tests.Bunit");

		Assert.Equal(["Web.Tests.Bunit"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_NearerPropsImportingItsParent_InheritsIt()
	{
		Props(Path.Join(tmp, "tests"), True);
		PropsFile(Path.Join(tmp, "tests", "Web.Tests.Unit"), "<Nullable>enable</Nullable>", ImportParent);
		Project(tmp, "Web.Tests.Unit");

		Assert.Equal(["Web.Tests.Unit"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_NearerPropsAndParentDisagree_UsesTheNearer()
	{
		Props(Path.Join(tmp, "tests"), True);
		PropsFile(Path.Join(tmp, "tests", "Helpers"), "<IsTestProject>false</IsTestProject>", ImportParent);
		Project(tmp, "Helpers");
		Project(tmp, "Web.Tests.Unit");

		Assert.Equal(["Web.Tests.Unit"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_RootDirectoryBuildProps_CountsIt()
	{
		Props(tmp, True);
		Project(tmp, "Web.Tests.Unit");

		Assert.Equal(["Web.Tests.Unit"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_ConditionalSetting_AppliesOnlyWhereTheConditionHolds()
	{
		// A root Directory.Build.props that sets IsTestProject only for projects whose names contain .Tests.
		PropsFile(tmp, "", When("$(MSBuildProjectName.Contains('.Tests'))", True));
		Project(tmp, "Domain.Tests.Unit");
		Project(tmp, "TestingSupport.Library");

		Assert.Equal(["Domain.Tests.Unit"], Names(tmp));
	}

	[Theory]
	[InlineData("$(MSBuildProjectName.Contains('.Tests'))", "Web.Tests.Unit")]
	[InlineData("$(MSBuildProjectName.StartsWith('Web.'))", "Web.Tests.Unit")]
	[InlineData("$(MSBuildProjectName.EndsWith('.Unit'))", "Web.Tests.Unit")]
	// MSBuild compares with == and != case-insensitively.
	[InlineData("'$(MSBuildProjectName)' == 'web.tests.unit'", "Web.Tests.Unit")]
	[InlineData("'$(MSBuildProjectName)' != 'TestingSupport.Library'", "Web.Tests.Unit")]
	[InlineData("!$(MSBuildProjectName.Contains('Support'))", "Web.Tests.Unit")]
	public void IsTestProject_EachConditionShape_EvaluatesIt(string condition, string expected)
	{
		PropsFile(Path.Join(tmp, "tests"), "", When(condition, True));
		Project(tmp, "Web.Tests.Unit");
		Project(tmp, "TestingSupport.Library");

		Assert.Equal([expected], Names(tmp));
	}

	[Fact]
	public void IsTestProject_ConditionOnThePropertyItself_EvaluatesIt()
	{
		Props(Path.Join(tmp, "tests"), "<IsTestProject Condition=\"$(MSBuildProjectName.Contains('.Tests'))\">true</IsTestProject>");
		Project(tmp, "App.Tests");
		Project(tmp, "TestingSupport.Library");

		Assert.Equal(["App.Tests"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_ConditionThatDoesNotHold_KeepsTheEarlierValue()
	{
		PropsFile(Path.Join(tmp, "tests"),
				$"{True}</PropertyGroup>\n  {When("'$(MSBuildProjectName)' == 'Helpers'", "<IsTestProject>false</IsTestProject>")}\n  <PropertyGroup>");
		Project(tmp, "Helpers");
		Project(tmp, "Web.Tests.Unit");

		Assert.Equal(["Web.Tests.Unit"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_UnknownCondition_CountsAsHoldingAndLogsIt()
	{
		PropsFile(tmp, "", When("'$(Configuration)' == 'Debug'", True));
		Project(tmp, "App.Tests");
		var log = new StringWriter();

		Assert.Equal(["App.Tests"], Names(tmp, log));
		var output = log.ToString();
		Assert.Contains("::notice::", output);
		Assert.Contains("'$(Configuration)' == 'Debug'", output);
	}

	[Fact]
	public void IsTestProject_ProjectWithTheMsbuildNamespace_ReadsIt()
	{
		WriteFile(Path.Join(tmp, "tests", "App.Tests", "App.Tests.csproj"),
				"﻿<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Project xmlns=\"http://schemas.microsoft.com/developer/msbuild/2003\">" +
				"<PropertyGroup><IsTestProject>true</IsTestProject></PropertyGroup></Project>\n");

		Assert.Equal(["App.Tests"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_PropertyNameInAnyCase_ReadsIt()
	{
		Project(tmp, "App.Tests", "<isTestProject>true</isTestProject>");

		Assert.Equal(["App.Tests"], Names(tmp));
	}

	[Fact]
	public void IsTestProject_ValueWithOtherCaseAndWhitespace_MatchesIt()
	{
		Project(tmp, "App.Tests", "<IsTestProject> True </IsTestProject>");

		Assert.Equal(["App.Tests"], Names(tmp));
	}

	[Fact]
	public void Matrix_TestProject_CarriesItsSettings()
	{
		Project(tmp, "Web.Tests.E2E", $"{True}<X Include=\"Microsoft.Playwright\" />");

		var entry = Assert.Single(DiscoverTests.Discover(tmp, new StringWriter()).Entries);

		Assert.Equal(new MatrixEntry("tests/Web.Tests.E2E/Web.Tests.E2E.csproj", "Web.Tests.E2E", "web-tests-e2e", true, true, true, "normal", false), entry);
		Assert.Equal("{\"include\": [{\"project_path\": \"tests/Web.Tests.E2E/Web.Tests.E2E.csproj\", \"test_name\": \"Web.Tests.E2E\", \"test_id\": \"web-tests-e2e\", " +
				"\"build_before_test\": true, \"no_build\": true, \"requires_playwright\": true, \"verbosity\": \"normal\", \"uses_test_env\": false}]}", DiscoverTests.Matrix([entry]));
	}

	// Issue #118: ci.yml loads the TEST_ENV secret only for a matrix entry whose uses_test_env is true. A project opts in with
	// <UsesTestEnv>true</UsesTestEnv>, resolved as IsTestProject is; one that sets nothing gets no secret.
	const string UsesTestEnv = "<UsesTestEnv>true</UsesTestEnv>";

	static Dictionary<string, bool> UsesTestEnvByName(string root) =>
			DiscoverTests.Discover(root, new StringWriter()).Entries.ToDictionary(entry => entry.TestName, entry => entry.UsesTestEnv);

	[Fact]
	public void UsesTestEnv_ProjectSettingNothing_IsFalse()
	{
		Project(tmp, "App.Tests", True);

		Assert.Equal(new Dictionary<string, bool> { ["App.Tests"] = false }, UsesTestEnvByName(tmp));
	}

	[Fact]
	public void UsesTestEnv_CsprojOptsIn_IsTrueForItOnly()
	{
		Project(tmp, "App.Tests", True + UsesTestEnv);
		Project(tmp, "Other.Tests", True);

		Assert.Equal(new Dictionary<string, bool> { ["App.Tests"] = true, ["Other.Tests"] = false }, UsesTestEnvByName(tmp));
	}

	[Fact]
	public void UsesTestEnv_SetInDirectoryBuildPropsAndOverriddenInACsproj_ResolvesAsIsTestProjectDoes()
	{
		PropsFile(Path.Join(tmp, "tests"), True, When("$(MSBuildProjectName.EndsWith('.Tests'))", UsesTestEnv));
		Project(tmp, "App.Tests");
		Project(tmp, "Opted.Out.Tests", "<UsesTestEnv>false</UsesTestEnv>");
		Project(tmp, "App.Smoke");

		Assert.Equal(new Dictionary<string, bool> { ["App.Smoke"] = false, ["App.Tests"] = true, ["Opted.Out.Tests"] = false }, UsesTestEnvByName(tmp));
	}

	// MSBuild reads an empty value, or a property reference this can't resolve ($(NoSecret) is empty when unset), as an empty UsesTestEnv:
	// an opt-out, where skipping the declaration would leave the inherited true in effect. It keeps the whitespace around a value, so
	// ' true ' is neither true nor false to it. Any declaration that may apply whose value isn't exactly true or false, in any case, makes
	// UsesTestEnv false, even where a later one sets true, with a warning naming its file (#132, River's review).
	[Theory]
	[InlineData("<UsesTestEnv></UsesTestEnv>", "tests/App.Tests/App.Tests.csproj")]
	[InlineData("<UsesTestEnv />", "tests/App.Tests/App.Tests.csproj")]
	[InlineData("<UsesTestEnv>$(NoSecret)</UsesTestEnv>", "tests/App.Tests/App.Tests.csproj")]
	[InlineData("<UsesTestEnv>yes</UsesTestEnv>", "tests/App.Tests/App.Tests.csproj")]
	[InlineData("<UsesTestEnv> true </UsesTestEnv>", "tests/App.Tests/App.Tests.csproj")]
	[InlineData("<UsesTestEnv>\n    true\n  </UsesTestEnv>", "tests/App.Tests/App.Tests.csproj")]
	[InlineData("<UsesTestEnv> false </UsesTestEnv>", "tests/App.Tests/App.Tests.csproj")]
	[InlineData("<UsesTestEnv>true</UsesTestEnv><UsesTestEnv>$(NoSecret)</UsesTestEnv><UsesTestEnv>true</UsesTestEnv>", "tests/App.Tests/App.Tests.csproj")]
	[InlineData("", "tests/Directory.Build.props")]
	public void UsesTestEnv_DeclarationThatMayApplyWithAValueOtherThanTrueOrFalse_IsFalseAndWarns(string csproj, string declaredIn)
	{
		var tests = Path.Join(tmp, "tests");
		PropsFile(tests, True + UsesTestEnv + (csproj == "" ? "<UsesTestEnv>$(NoSecret)</UsesTestEnv>" : ""));
		Project(tmp, "App.Tests", csproj);
		var log = new StringWriter();

		var entry = Assert.Single(DiscoverTests.Discover(tmp, log).Entries);

		Assert.False(entry.UsesTestEnv);
		var file = Path.Join(PyPath.Resolve(tmp), declaredIn);
		Assert.Equal($"::warning::App.Tests: can't read the value of UsesTestEnv in {file} as true or false; counting UsesTestEnv as false\n",
				log.ToString());
	}

	// MSBuild compares true and false case-insensitively ('$(UsesTestEnv)' == 'true' holds for True), so either in any case counts, with no
	// warning.
	[Theory]
	[InlineData("True", true)]
	[InlineData("TRUE", true)]
	[InlineData("False", false)]
	[InlineData("FALSE", false)]
	public void UsesTestEnv_TrueOrFalseInAnyCase_IsReadAsMSBuildReadsIt(string value, bool expected)
	{
		PropsFile(Path.Join(tmp, "tests"), True + (expected ? "" : UsesTestEnv));
		Project(tmp, "App.Tests", $"<UsesTestEnv>{value}</UsesTestEnv>");
		var log = new StringWriter();

		Assert.Equal(expected, Assert.Single(DiscoverTests.Discover(tmp, log).Entries).UsesTestEnv);
		Assert.Equal("", log.ToString());
	}

	// A declaration that exactly can't apply counts for nothing, whatever its value.
	[Fact]
	public void UsesTestEnv_ValueOtherThanTrueOrFalseUnderAConditionThatDoesntHold_LeavesTheOptIn()
	{
		PropsFile(Path.Join(tmp, "tests"), True + UsesTestEnv, When("'$(MSBuildProjectName)' == 'Other.Tests'", "<UsesTestEnv></UsesTestEnv>"));
		Project(tmp, "App.Tests");
		var log = new StringWriter();

		Assert.True(Assert.Single(DiscoverTests.Discover(tmp, log).Entries).UsesTestEnv);
		Assert.Equal("", log.ToString());
	}

	// IsTestProject fails open on a Condition this can't evaluate, but UsesTestEnv loads a secret, so it fails closed: the 'Or' below opts in
	// neither project, and a warning names each project, the Condition and the file (#127, W1).
	[Fact]
	public void UsesTestEnv_ConditionItCannotEvaluate_CountsAsNotHoldingAndWarns()
	{
		const string Or = "'$(MSBuildProjectName)' == 'A.Tests' Or '$(MSBuildProjectName)' == 'Z.Tests'";
		var tests = Path.Join(tmp, "tests");
		PropsFile(tests, "", When("$(MSBuildProjectName.Contains('.Tests'))", True) + "\n  " + When(Or, UsesTestEnv));
		Project(tmp, "A.Tests");
		Project(tmp, "B.Tests");
		var log = new StringWriter();

		var uses = DiscoverTests.Discover(tmp, log).Entries.ToDictionary(entry => entry.TestName, entry => entry.UsesTestEnv);

		Assert.Equal(new Dictionary<string, bool> { ["A.Tests"] = false, ["B.Tests"] = false }, uses);
		var props = Path.Join(PyPath.Resolve(tests), "Directory.Build.props");
		foreach (var name in new[] { "A.Tests", "B.Tests" })
			Assert.Contains($"::warning::{name}: can't evaluate Condition \"{Or}\" on UsesTestEnv in {props}; counting UsesTestEnv as false\n", log.ToString());
		Assert.DoesNotContain("::notice::", log.ToString());
	}

	// A property reference other than $(MSBuildProjectName) in a Condition's operand is one discovery can't resolve. Read as literal
	// text, '$(MSBuildProjectName)' != '$(ExcludedProject)' holds for every project, the excluded one too, so on UsesTestEnv it counts as
	// unevaluable, which makes UsesTestEnv false, with a warning (#127, Copilot's thread on DiscoverTests.cs).
	[Theory]
	[InlineData("'$(MSBuildProjectName)' != '$(ExcludedProject)'")]
	[InlineData("'$(MSBuildProjectName)' == '$(IncludedProject)'")]
	[InlineData("!$(MSBuildProjectName.StartsWith('$(ExcludedPrefix)'))")]
	[InlineData("$(MSBuildProjectName.Contains('$(IncludedPart)'))")]
	public void UsesTestEnv_ConditionWithAnUnresolvedPropertyReference_CountsAsNotHoldingAndWarns(string condition)
	{
		var tests = Path.Join(tmp, "tests");
		PropsFile(tests, True, When(condition, UsesTestEnv));
		Project(tmp, "App.Tests");
		var log = new StringWriter();

		var entry = Assert.Single(DiscoverTests.Discover(tmp, log).Entries);

		Assert.False(entry.UsesTestEnv);
		var props = Path.Join(PyPath.Resolve(tests), "Directory.Build.props");
		Assert.Equal($"::warning::App.Tests: can't evaluate Condition \"{condition}\" on UsesTestEnv in {props}; counting UsesTestEnv as false\n",
				log.ToString());
	}

	// MSBuild reads more than $(...) in an operand: it decodes a %XX escape ('Excl%75ded' is 'Excluded'), and an @(Item) or %(Meta) there
	// is an error (MSB4099, MSB4191). Discovery reads all of them as literal text, so on UsesTestEnv an operand holding any '$', '@' or '%'
	// counts as unevaluable, which makes UsesTestEnv false, with a warning (#127, River's review). A bare '$' counts too.
	[Theory]
	[InlineData("'$(MSBuildProjectName)' != 'Excl%75ded'")]
	[InlineData("!$(MSBuildProjectName.StartsWith('Excl%75'))")]
	[InlineData("'$(MSBuildProjectName)' != '@(Excluded)'")]
	[InlineData("!$(MSBuildProjectName.EndsWith('@(Excluded)'))")]
	[InlineData("'$(MSBuildProjectName)' != '%(Excluded.Identity)'")]
	[InlineData("$(MSBuildProjectName.Contains('%(Included.Identity)'))")]
	[InlineData("'$(MSBuildProjectName)' != 'Excl$ded'")]
	public void UsesTestEnv_ConditionWithAnEscapeOrItemOrMetadataReference_CountsAsNotHoldingAndWarns(string condition)
	{
		var tests = Path.Join(tmp, "tests");
		PropsFile(tests, True, When(condition, UsesTestEnv));
		Project(tmp, "App.Tests");
		var log = new StringWriter();

		var entry = Assert.Single(DiscoverTests.Discover(tmp, log).Entries);

		Assert.False(entry.UsesTestEnv);
		var props = Path.Join(PyPath.Resolve(tests), "Directory.Build.props");
		Assert.Equal($"::warning::App.Tests: can't evaluate Condition \"{condition}\" on UsesTestEnv in {props}; counting UsesTestEnv as false\n",
				log.ToString());
	}

	// Discovery compares ordinally, MSBuild doesn't always: StartsWith and EndsWith compare by the current culture, which skips a soft hyphen
	// (U+00AD) or a zero-width joiner and weighs a combining accent, and == folds case ordinally, where discovery lowercases the way Python
	// does (the Kelvin sign U+212A lowercases to 'k'). So on UsesTestEnv a Condition whose operand or project name holds any character
	// outside printable ASCII counts as unevaluable, which makes UsesTestEnv false, with a warning (#132, River's review).
	[Theory]
	[InlineData("!$(MSBuildProjectName.StartsWith('Excl­uded'))", "Excluded.Tests")]
	[InlineData("!$(MSBuildProjectName.EndsWith('clu‍ded.Tests'))", "Excluded.Tests")]
	[InlineData("$(MSBuildProjectName.Contains('é'))", "App.Tests")]
	[InlineData("'$(MSBuildProjectName)' == 'Kelvin.Tests'", "Kelvin.Tests")]
	[InlineData("'$(MSBuildProjectName)' != 'Excl­uded.Tests'", "Excluded.Tests")]
	[InlineData("'$(MSBuildProjectName)' != 'Excluded.Tests\u007F'", "Excluded.Tests")]
	[InlineData("'$(MSBuildProjectName)' == 'kelvin.tests'", "Kelvin.Tests")]
	[InlineData("!$(MSBuildProjectName.StartsWith('Excluded'))", "Excl­uded.Tests")]
	[InlineData("$(MSBuildProjectName.StartsWith('Excluded'))", "Excluded́.Tests")]
	[InlineData("$(MSBuildProjectName.Contains('.Tests'))", "Excl­uded.Tests")]
	public void UsesTestEnv_ConditionWithANonAsciiOperandOrName_CountsAsNotHoldingAndWarns(string condition, string project)
	{
		var tests = Path.Join(tmp, "tests");
		PropsFile(tests, True, When(condition, UsesTestEnv));
		Project(tmp, project);
		var log = new StringWriter();

		var entry = Assert.Single(DiscoverTests.Discover(tmp, log).Entries);

		Assert.False(entry.UsesTestEnv);
		var props = Path.Join(PyPath.Resolve(tests), "Directory.Build.props");
		Assert.Equal($"::warning::{project}: can't evaluate Condition \"{condition}\" on UsesTestEnv in {props}; counting UsesTestEnv as false\n",
				log.ToString());
	}

	// MSBuild's == and != compare two numbers as numbers ('1.0' == '1', '0x10' == '16', and NaN equals nothing) and two booleans as booleans
	// ('On' == 'yes', 'true' == '!false'), where discovery compares text. So on UsesTestEnv a name comparison whose operand reads as a number
	// or a boolean counts as unevaluable, which makes UsesTestEnv false, with a warning (#132).
	[Theory]
	[InlineData("'$(MSBuildProjectName)' != '1'", "1.0")]
	[InlineData("'$(MSBuildProjectName)' != '16'", "0x10")]
	[InlineData("'$(MSBuildProjectName)' != '0x10'", "16")]
	[InlineData("'$(MSBuildProjectName)' == 'NaN'", "NaN")]
	[InlineData("'$(MSBuildProjectName)' != 'yes'", "On")]
	[InlineData("'$(MSBuildProjectName)' != '!false'", "true")]
	public void UsesTestEnv_NameComparisonWithANumberOrBooleanOperand_CountsAsNotHoldingAndWarns(string condition, string project)
	{
		var tests = Path.Join(tmp, "tests");
		PropsFile(tests, True, When(condition, UsesTestEnv));
		Project(tmp, project);
		var log = new StringWriter();

		var entry = Assert.Single(DiscoverTests.Discover(tmp, log).Entries);

		Assert.False(entry.UsesTestEnv);
		var props = Path.Join(PyPath.Resolve(tests), "Directory.Build.props");
		Assert.Equal($"::warning::{project}: can't evaluate Condition \"{condition}\" on UsesTestEnv in {props}; counting UsesTestEnv as false\n",
				log.ToString());
	}

	// StartsWith and EndsWith compare by the culture MSBuild runs under, and some cultures read printable ASCII differently: Danish reads
	// 'Aa' as one letter, so 'Aardvark.Tests' doesn't start with 'A' there, and Czech reads 'Ch' as one. On UsesTestEnv such a method counts
	// as unevaluable when any culture's answer differs from the ordinal one (#132).
	[Theory]
	[InlineData("$(MSBuildProjectName.StartsWith('A'))", "Aardvark.Tests")]
	[InlineData("$(MSBuildProjectName.StartsWith('C'))", "Chat.Tests")]
	[InlineData("$(MSBuildProjectName.EndsWith('l'))", "Tests.Wall")]
	public void UsesTestEnv_NameMethodSomeCultureReadsOtherwise_CountsAsNotHoldingAndWarns(string condition, string project)
	{
		var tests = Path.Join(tmp, "tests");
		PropsFile(tests, True, When(condition, UsesTestEnv));
		Project(tmp, project);
		var log = new StringWriter();

		var entry = Assert.Single(DiscoverTests.Discover(tmp, log).Entries);

		Assert.False(entry.UsesTestEnv);
		var props = Path.Join(PyPath.Resolve(tests), "Directory.Build.props");
		Assert.Equal($"::warning::{project}: can't evaluate Condition \"{condition}\" on UsesTestEnv in {props}; counting UsesTestEnv as false\n",
				log.ToString());
	}

	// An opt-out whose Condition discovery can't evaluate exactly may apply for MSBuild, so skipping it would leave an earlier or inherited
	// true in effect and hand the secret to a project MSBuild opts out. Any UsesTestEnv declaration that may apply with such a Condition, in
	// the project or anything it inherits, makes UsesTestEnv false, whatever it sets and wherever it sits, with a warning naming its file
	// (#132, Copilot's thread on DiscoverTests.cs). '1' reads as a number to MSBuild, so the name comparison with it can't be evaluated.
	const string NumberCondition = "'$(MSBuildProjectName)' == '1'";

	const string OrCondition = "'$(MSBuildProjectName)' == 'A.Tests' Or '$(MSBuildProjectName)' == 'Z.Tests'";

	static string Group(string body) => $"<PropertyGroup>{body}</PropertyGroup>";

	static void Xml(string path, string groups) => WriteFile(path, $"<Project>\n  {groups}\n</Project>\n");

	[Theory]
	[InlineData("", $"<PropertyGroup>{True}{UsesTestEnv}</PropertyGroup><PropertyGroup Condition=\"{NumberCondition}\"><UsesTestEnv>false</UsesTestEnv></PropertyGroup>",
			"", "1", "tests/Directory.Build.props", NumberCondition)]
	[InlineData("", $"<PropertyGroup>{True}{UsesTestEnv}<UsesTestEnv Condition=\"{NumberCondition}\">false</UsesTestEnv></PropertyGroup>",
			"", "1", "tests/Directory.Build.props", NumberCondition)]
	[InlineData("", $"<PropertyGroup>{True}{UsesTestEnv}</PropertyGroup>",
			$"<UsesTestEnv Condition=\"{NumberCondition}\">false</UsesTestEnv>", "1", "tests/1/1.csproj", NumberCondition)]
	[InlineData($"<PropertyGroup>{True}{UsesTestEnv}</PropertyGroup>", $"{ImportParent}<PropertyGroup Condition=\"{NumberCondition}\"><UsesTestEnv>false</UsesTestEnv></PropertyGroup>",
			"", "1", "tests/Directory.Build.props", NumberCondition)]
	[InlineData("", $"<PropertyGroup>{True}</PropertyGroup><PropertyGroup Condition=\"{NumberCondition}\"><UsesTestEnv>false</UsesTestEnv></PropertyGroup>",
			UsesTestEnv, "1", "tests/Directory.Build.props", NumberCondition)]
	[InlineData("", $"<PropertyGroup>{True}</PropertyGroup><PropertyGroup Condition=\"{NumberCondition}\">{UsesTestEnv}</PropertyGroup><PropertyGroup><UsesTestEnv>false</UsesTestEnv></PropertyGroup>",
			"", "1", "tests/Directory.Build.props", NumberCondition)]
	[InlineData("", $"<PropertyGroup>{True}{UsesTestEnv}</PropertyGroup><PropertyGroup Condition=\"{OrCondition}\"><UsesTestEnv>false</UsesTestEnv></PropertyGroup>",
			"", "A.Tests", "tests/Directory.Build.props", OrCondition)]
	public void UsesTestEnv_DeclarationThatMayApplyWithAConditionItCannotEvaluate_IsFalseAndWarns(
			string parentProps, string props, string csproj, string project, string declaredIn, string condition)
	{
		if (parentProps != "")
			Xml(Path.Join(tmp, "Directory.Build.props"), parentProps);
		Xml(Path.Join(tmp, "tests", "Directory.Build.props"), props);
		Project(tmp, project, csproj);
		var log = new StringWriter();

		var entry = Assert.Single(DiscoverTests.Discover(tmp, log).Entries);

		Assert.False(entry.UsesTestEnv);
		var file = Path.Join(PyPath.Resolve(tmp), declaredIn);
		Assert.Equal($"::warning::{project}: can't evaluate Condition \"{condition}\" on UsesTestEnv in {file}; counting UsesTestEnv as false\n",
				log.ToString());
	}

	// A declaration that can't apply, because its group's or its own Condition exactly doesn't hold, can't block the opt-in, whatever else
	// it holds, and logs nothing.
	[Theory]
	[InlineData($"<PropertyGroup Condition=\"'$(MSBuildProjectName)' == 'Other.Tests'\"><UsesTestEnv Condition=\"{NumberCondition}\">false</UsesTestEnv></PropertyGroup>")]
	[InlineData($"<PropertyGroup Condition=\"{NumberCondition}\"><UsesTestEnv Condition=\"$(MSBuildProjectName.EndsWith('.Unit'))\">false</UsesTestEnv></PropertyGroup>")]
	public void UsesTestEnv_DeclarationThatCannotApply_LeavesTheOptIn(string optOut)
	{
		Xml(Path.Join(tmp, "tests", "Directory.Build.props"), Group(True + UsesTestEnv) + optOut);
		Project(tmp, "App.Tests");
		var log = new StringWriter();

		Assert.True(Assert.Single(DiscoverTests.Discover(tmp, log).Entries).UsesTestEnv);
		Assert.Equal("", log.ToString());
	}

	// What every culture reads as the ordinal comparison does is still evaluated, with no warning, and so is an ASCII name compared with an
	// ASCII operand that is neither a number nor a boolean, whatever its case.
	[Theory]
	[InlineData("$(MSBuildProjectName.StartsWith('A'))", "Bee.Tests", false)]
	[InlineData("$(MSBuildProjectName.StartsWith('App'))", "App.Tests", true)]
	[InlineData("$(MSBuildProjectName.EndsWith('.Tests'))", "App.Tests", true)]
	[InlineData("'$(MSBuildProjectName)' == 'APP.tests'", "App.Tests", true)]
	[InlineData("'$(MSBuildProjectName)' != 'App 1.Tests'", "App.Tests", true)]
	public void UsesTestEnv_AsciiConditionEveryCultureAgreesOn_IsEvaluated(string condition, string project, bool expected)
	{
		PropsFile(Path.Join(tmp, "tests"), True, When(condition, UsesTestEnv));
		Project(tmp, project);
		var log = new StringWriter();

		Assert.Equal(expected, Assert.Single(DiscoverTests.Discover(tmp, log).Entries).UsesTestEnv);
		Assert.Equal("", log.ToString());
	}

	// With no culture but the ordinal one to ask (.NET's invariant globalization mode), whether a culture reads StartsWith or EndsWith otherwise
	// is unknown, so it counts as one that might.
	[Fact]
	public void CultureMayDiffer_NoCulturesToAsk_IsTrue()
	{
		Assert.True(DiscoverTests.CultureMayDiffer("App.Tests", ".Tests", prefix: false, []));
		Assert.True(DiscoverTests.CultureMayDiffer("App.Tests", "App", prefix: true, []));
	}

	// IsTestProject keeps reading a non-ASCII operand or name ordinally, as it did before.
	[Theory]
	[InlineData("!$(MSBuildProjectName.StartsWith('Excl­uded'))", "Excluded.Tests")]
	[InlineData("'$(MSBuildProjectName)' != '1'", "1.0")]
	[InlineData("$(MSBuildProjectName.StartsWith('A'))", "Aardvark.Tests")]
	public void IsTestProject_ConditionCultureOrNumberSensitive_IsStillReadOrdinally(string condition, string project)
	{
		PropsFile(Path.Join(tmp, "tests"), "", When(condition, True));
		Project(tmp, project);
		var log = new StringWriter();

		Assert.Equal(project, Assert.Single(DiscoverTests.Discover(tmp, log).Entries).TestName);
		Assert.Equal("", log.ToString());
	}

	// IsTestProject keeps reading an escape or an item or metadata reference literally too: no project name equals that text.
	[Theory]
	[InlineData("'$(MSBuildProjectName)' != 'Excl%75ded'")]
	[InlineData("'$(MSBuildProjectName)' != '@(Excluded)'")]
	[InlineData("'$(MSBuildProjectName)' != '%(Excluded.Identity)'")]
	public void IsTestProject_ConditionWithAnEscapeOrItemOrMetadataReference_IsStillReadLiterally(string condition)
	{
		PropsFile(Path.Join(tmp, "tests"), "", When(condition, True));
		Project(tmp, "App.Tests");
		var log = new StringWriter();

		Assert.Equal("App.Tests", Assert.Single(DiscoverTests.Discover(tmp, log).Entries).TestName);
		Assert.Equal("", log.ToString());
	}

	// IsTestProject keeps reading such a Condition literally, as it did before: '$(ExcludedProject)' is text no project name equals.
	[Fact]
	public void IsTestProject_ConditionWithAPropertyReference_IsStillReadLiterally()
	{
		PropsFile(Path.Join(tmp, "tests"), "", When("'$(MSBuildProjectName)' != '$(ExcludedProject)'", True));
		Project(tmp, "App.Tests");
		var log = new StringWriter();

		Assert.Equal("App.Tests", Assert.Single(DiscoverTests.Discover(tmp, log).Entries).TestName);
		Assert.Equal("", log.ToString());
	}

	// The owner's rule for #118: TEST_ENV goes only to the tests whose subject is the UI, and no other project gets it.
	// Those are UI.Tests.Integration, which hosts the UI's Program, and UI.Tests.E2E, which starts the UI through the AppHost. Adding
	// UsesTestEnv to any other project, or dropping it from one of these, fails here. Judged by project and variable names, never values.
	// AppHost.Tests.Integration starts the AppHost and requests "/", but it tests the AppHost's wiring, so it doesn't opt in (owner
	// decision 4bbec7f9). A follow-up moves that UI-facing test into UI.Tests.E2E.
	[Fact]
	public void Repo_TestProjectsUsingTestEnv_AreTheOnesWhoseSubjectIsTheUi()
	{
		var uses = UsesTestEnvByName(Repo.Root);

		Assert.Equal(["UI.Tests.E2E", "UI.Tests.Integration"],
				uses.Where(entry => entry.Value).Select(entry => entry.Key).Order(StringComparer.Ordinal));
	}

	// tests/Workflows.Tests (#3, PR #115) runs workflow steps, which can read the test host's environment through /proc/$PPID/environ, so
	// it must never get TEST_ENV. Read with the repo's own Directory.Build.props files, and its csproj if it exists or one like #115's if not.
	[Fact]
	public void Repo_WorkflowsTests_DoesNotUseTestEnv()
	{
		File.Copy(Repo.Path("Directory.Build.props"), Path.Join(tmp, "Directory.Build.props"));
		foreach (var props in Directory.GetFiles(Repo.Path("tests"), "Directory.Build.props", SearchOption.AllDirectories))
			WriteFile(Path.Join(tmp, Path.GetRelativePath(Repo.Root, props)), File.ReadAllText(props));
		var csproj = Repo.Path("tests", "Workflows.Tests", "Workflows.Tests.csproj");
		WriteFile(Path.Join(tmp, "tests", "Workflows.Tests", "Workflows.Tests.csproj"),
				File.Exists(csproj) ? File.ReadAllText(csproj) : "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <ItemGroup>\n    <PackageReference Include=\"xunit.v3.mtp-v2\" />\n  </ItemGroup>\n</Project>\n");

		Assert.Equal(new Dictionary<string, bool> { ["Workflows.Tests"] = false }, UsesTestEnvByName(tmp));
	}

	[Fact]
	public void Run_TestProjects_WritesTheMatrixAndHasTests()
	{
		var root = Path.Join(tmp, "repo");
		Project(root, "App.Tests", True);

		var (code, output, _) = Run(root);

		Assert.Equal(0, code);
		var lines = output.Split('\n')[..^1];
		Assert.Equal("matrix<<EOF", lines[0]);
		var include = JsonDocument.Parse(lines[1]).RootElement.GetProperty("include");
		Assert.Equal(["App.Tests"], include.EnumerateArray().Select(entry => entry.GetProperty("test_name").GetString()));
		Assert.Equal(["EOF", "has_tests=true"], lines[2..]);
	}

	[Fact]
	public void Run_NoProjects_SkipsTests()
	{
		var root = Path.Join(tmp, "repo");
		Directory.CreateDirectory(root);

		var (code, output, _) = Run(root);

		Assert.Equal(0, code);
		Assert.Equal("has_tests=false", output.Split('\n')[^2]);
	}

	[Fact]
	public void Run_ProjectsButNoTestProject_Fails()
	{
		// A skipped matrix passes "Test Suite", so this must not look like a repo without tests.
		var root = Path.Join(tmp, "repo");
		Project(root, "Web.Tests.Unit");

		var (code, output, stdout) = Run(root);

		Assert.Equal(1, code);
		Assert.Equal("", output);
		Assert.Contains("::error::", stdout);
	}

	[Fact]
	public void RunList_TestProjects_PrintsEachPath()
	{
		// The pre-push hook (.github/hooks/pre-push.d/50-test.sh) reads these, so it tests what CI tests, at any depth under tests/.
		var root = Path.Join(tmp, "repo");
		Project(root, "App.Tests", True);
		Project(root, "TestingSupport.Library");
		WriteFile(Path.Join(root, "tests", "Integration", "Api.Tests", "Api.Tests.csproj"), $"<Project><PropertyGroup>{True}</PropertyGroup></Project>\n");

		var (code, stdout, _) = RunMain("--root", root, "--list");

		Assert.Equal(0, code);
		Assert.Equal("tests/App.Tests/App.Tests.csproj\ntests/Integration/Api.Tests/Api.Tests.csproj\n", stdout);
	}

	[Fact]
	public void RunList_Messages_KeepsThemOffStdout()
	{
		var root = Path.Join(tmp, "repo");
		PropsFile(root, "", When("'$(Configuration)' == 'Debug'", True));
		Project(root, "App.Tests");

		var (code, stdout, stderr) = RunMain("--root", root, "--list");

		Assert.Equal(0, code);
		Assert.Equal("tests/App.Tests/App.Tests.csproj\n", stdout);
		Assert.Contains("can't evaluate Condition", stderr);
	}

	[Fact]
	public void RunList_NoProjects_PrintsNothing()
	{
		var root = Path.Join(tmp, "repo");
		Directory.CreateDirectory(root);

		var (code, stdout, _) = RunMain("--root", root, "--list");

		Assert.Equal(0, code);
		Assert.Equal("", stdout);
	}

	[Fact]
	public void RunList_ProjectsButNoTestProject_Fails()
	{
		var root = Path.Join(tmp, "repo");
		Project(root, "Web.Tests.Unit");

		var (code, stdout, stderr) = RunMain("--root", root, "--list");

		Assert.Equal(1, code);
		Assert.Equal("", stdout);
		Assert.Contains("resolves IsTestProject to true", stderr);
	}

	// The port's own: what the parity suite can't reach through the command line.

	[Fact]
	public void Run_OutputAndListTogetherOrNeither_FailsWithAUsageError()
	{
		var neither = RunMain("--root", tmp);
		var both = RunMain("--output", Path.Join(tmp, "out"), "--list");

		Assert.Equal((2, ""), (neither.Code, neither.Stdout));
		Assert.EndsWith("discover_tests.cs: error: one of the arguments --output --list is required\n", neither.Stderr);
		Assert.Equal(2, both.Code);
		Assert.EndsWith("discover_tests.cs: error: argument --list: not allowed with argument --output\n", both.Stderr);
		Assert.False(File.Exists(Path.Join(tmp, "out")));
	}

	[Fact]
	public void Matrix_SpecialCharacters_EscapesWhatJsonDumpsEscapes()
	{
		// A name with a line break, which the parity suite can't hold (its line-ending check reads git's file list a line at a time).
		var entry = new MatrixEntry("tests/a\nb\r\"\\\t\b\f\x01\x7f~é😀/x.csproj", "", "", false, false, false, "minimal", true);

		Assert.Equal("{\"include\": [{\"project_path\": \"tests/a\\nb\\r\\\"\\\\\\t\\b\\f\\u0001\\u007f~\\u00e9\\ud83d\\ude00/x.csproj\", \"test_name\": \"\", \"test_id\": \"\", " +
				"\"build_before_test\": false, \"no_build\": false, \"requires_playwright\": false, \"verbosity\": \"minimal\", \"uses_test_env\": true}]}", DiscoverTests.Matrix([entry]));
		Assert.Equal("{\"include\": []}", DiscoverTests.Matrix([]));
	}

	[Theory]
	[InlineData("/", "/")]
	[InlineData("/a/./b/", "/a/b")]
	[InlineData("/a/../b", "/b")]
	[InlineData("/..", "/")]
	public void Resolve_PathWithoutSymlinks_ReadsItAsPathlibDoes(string path, string resolved) =>
			Assert.Equal(resolved, PyPath.Resolve(path));

	[Fact]
	public void Resolve_PathWithSymlinks_FollowsEachBeforeThePartsAfterIt()
	{
		Directory.CreateDirectory(Path.Join(tmp, "real", "sub"));
		File.CreateSymbolicLink(Path.Join(tmp, "link"), "real/sub");
		File.CreateSymbolicLink(Path.Join(tmp, "absolute"), Path.Join(tmp, "real"));

		Assert.Equal(Path.Join(PyPath.Resolve(tmp), "real", "x"), PyPath.Resolve(Path.Join(tmp, "link", "..", "x")));
		Assert.Equal(Path.Join(PyPath.Resolve(tmp), "real", "sub"), PyPath.Resolve(Path.Join(tmp, "absolute", "sub")));
	}

	[Fact]
	public void Resolve_SymlinkLoop_StopsAtIt()
	{
		File.CreateSymbolicLink(Path.Join(tmp, "loop"), "loop");

		Assert.Throws<IOException>(() => PyPath.Resolve(Path.Join(tmp, "loop")));
	}

	[Theory]
	[InlineData("  $(MSBuildProjectName.Contains('.Tests'))\t", "App.Tests", true)]
	[InlineData("$(MSBuildProjectName.Contains(''))", "App", true)]
	[InlineData("!$(MSBuildProjectName.EndsWith('.Tests'))", "App.Tests", false)]
	[InlineData("'$(MSBuildProjectName)'!='APP'", "app", false)]
	[InlineData("$(MSBuildProjectName.contains('.Tests'))", "App.Tests", null)]
	[InlineData("$(MSBuildProjectName.Contains('.Tests')) and true", "App.Tests", null)]
	public void ConditionHolds_ConditionShapes_ReadsOnlyTheShapesItKnows(string condition, string name, bool? holds) =>
			Assert.Equal(holds, DiscoverTests.ConditionHolds(condition, name));
}
