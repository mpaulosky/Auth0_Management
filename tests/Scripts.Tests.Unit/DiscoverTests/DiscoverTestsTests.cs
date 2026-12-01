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

	// Issue #118: ci.yml loads the TEST_ENV secret only for a matrix entry whose uses_test_env is true. The rule (#132, owner decision
	// d1607253): a project opts in only with one plain <UsesTestEnv>true</UsesTestEnv> in an unconditioned top-level PropertyGroup of its
	// own .csproj. Each other form discover_tests.cs's header lists, in the files it lists, makes it false with a warning naming the file.
	// One that sets nothing gets no secret.
	const string UsesTestEnv = "<UsesTestEnv>true</UsesTestEnv>";

	static Dictionary<string, bool> UsesTestEnvByName(string root, TextWriter? log = null) =>
			DiscoverTests.Discover(root, log ?? new StringWriter()).Entries.ToDictionary(entry => entry.TestName, entry => entry.UsesTestEnv);

	// Writes tests/App.Tests/App.Tests.csproj under root: a PropertyGroup setting IsTestProject, then inner as the rest of the Project.
	static string AppCsproj(string root, string inner)
	{
		var path = Path.Join(root, "tests", "App.Tests", "App.Tests.csproj");
		WriteFile(path, $"<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>{True}</PropertyGroup>\n  {inner}\n</Project>\n");
		return path;
	}

	// App.Tests's uses_test_env, and what discovery logged.
	static (bool Uses, string Log) AppUsesTestEnv(string root)
	{
		var log = new StringWriter();
		var entry = Assert.Single(DiscoverTests.Discover(root, log).Entries);
		return (entry.UsesTestEnv, log.ToString());
	}

	static string Warning(string root, string file, string reason) =>
			$"::warning::App.Tests: {reason} in {Path.GetFullPath(Path.Join(PyPath.Resolve(root), file))}; counting UsesTestEnv as false\n";

	const string OutsideTheCsproj = "UsesTestEnv is set outside the project's .csproj";

	const string NotPlain = "UsesTestEnv's value isn't plain true or false";

	const string NotTopLevel = "UsesTestEnv isn't in a top-level PropertyGroup";

	const string OptOut = "<Project>\n  <PropertyGroup><UsesTestEnv>false</UsesTestEnv></PropertyGroup>\n</Project>\n";

	const string ResponseFile = "there's a Directory.Build.rsp, whose switches MSBuild reads";

	const string OptOutSdkProject = "<Project Sdk=\"OptOut.Sdk/1.0.0\">\n  <PropertyGroup><X>1</X></PropertyGroup>\n</Project>\n";

	const string OptOutSdk = "the Sdk \"OptOut.Sdk/1.0.0\" isn't one the .NET SDK ships";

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
		var log = new StringWriter();

		Assert.Equal(new Dictionary<string, bool> { ["App.Tests"] = true, ["Other.Tests"] = false }, UsesTestEnvByName(tmp, log));
		Assert.Equal("", log.ToString());
	}

	// MSBuild compares true and false case-insensitively ('$(UsesTestEnv)' == 'true' holds for True), so a plain declaration of either in any
	// case is read as MSBuild reads it, with no warning. A plain false is an opt-out, not a problem.
	[Theory]
	[InlineData("true", true)]
	[InlineData("True", true)]
	[InlineData("TRUE", true)]
	[InlineData("false", false)]
	[InlineData("FALSE", false)]
	public void UsesTestEnv_PlainDeclarationInTheCsproj_IsReadWithNoWarning(string value, bool expected)
	{
		AppCsproj(tmp, $"<PropertyGroup><UsesTestEnv>{value}</UsesTestEnv></PropertyGroup>");

		Assert.Equal((expected, ""), AppUsesTestEnv(tmp));
	}

	// Any other form, in the .csproj or a file its build reads, makes UsesTestEnv false with a warning naming the file and the reason, even
	// beside a plain true. The first four are River's fail-open forms at ea31c40 (decision ba324a3b), which discovery missed by reading only
	// top-level PropertyGroups of the .csproj and the Directory.Build.props chain: a Choose, an Import, a Directory.Build.targets and a
	// value holding an element. The rest are the earlier ones: a Condition, a property reference, an empty or padded value.
	[Theory]
	// River's four.
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup><Choose><When Condition=\"'$(Configuration)' != ''\"><PropertyGroup><UsesTestEnv>false</UsesTestEnv></PropertyGroup></When></Choose>",
			"", "", "tests/App.Tests/App.Tests.csproj", NotTopLevel)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup><Import Project=\"OptOut.props\" />",
			"tests/App.Tests/OptOut.props", OptOut, "tests/App.Tests/App.Tests.csproj", "there's an Import")]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>",
			"tests/Directory.Build.targets", OptOut, "tests/Directory.Build.targets", OutsideTheCsproj)]
	[InlineData("<PropertyGroup><UsesTestEnv>true<Value /></UsesTestEnv></PropertyGroup>", "", "", "tests/App.Tests/App.Tests.csproj", NotPlain)]
	// The earlier ones.
	[InlineData("<PropertyGroup><UsesTestEnv Condition=\"'$(MSBuildProjectName)' == 'App.Tests'\">true</UsesTestEnv></PropertyGroup>",
			"", "", "tests/App.Tests/App.Tests.csproj", "UsesTestEnv has a Condition")]
	[InlineData($"<PropertyGroup Condition=\"$(MSBuildProjectName.EndsWith('.Tests'))\">{UsesTestEnv}</PropertyGroup>",
			"", "", "tests/App.Tests/App.Tests.csproj", "UsesTestEnv's PropertyGroup has a Condition")]
	[InlineData("<PropertyGroup><UsesTestEnv>$(WantsSecret)</UsesTestEnv></PropertyGroup>", "", "", "tests/App.Tests/App.Tests.csproj", NotPlain)]
	[InlineData("<PropertyGroup><UsesTestEnv></UsesTestEnv></PropertyGroup>", "", "", "tests/App.Tests/App.Tests.csproj", NotPlain)]
	[InlineData("<PropertyGroup><UsesTestEnv /></PropertyGroup>", "", "", "tests/App.Tests/App.Tests.csproj", NotPlain)]
	[InlineData("<PropertyGroup><UsesTestEnv> true </UsesTestEnv></PropertyGroup>", "", "", "tests/App.Tests/App.Tests.csproj", NotPlain)]
	[InlineData("<PropertyGroup><UsesTestEnv>\n    true\n  </UsesTestEnv></PropertyGroup>", "", "", "tests/App.Tests/App.Tests.csproj", NotPlain)]
	// More of each kind.
	[InlineData("<PropertyGroup><UsesTestEnv>yes</UsesTestEnv></PropertyGroup>", "", "", "tests/App.Tests/App.Tests.csproj", NotPlain)]
	[InlineData("<PropertyGroup><UsesTestEnv>tr<!-- -->ue</UsesTestEnv></PropertyGroup>", "", "", "tests/App.Tests/App.Tests.csproj", NotPlain)]
	[InlineData("<PropertyGroup><UsesTestEnv><![CDATA[true]]></UsesTestEnv></PropertyGroup>", "", "", "tests/App.Tests/App.Tests.csproj", NotPlain)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}{UsesTestEnv}</PropertyGroup>", "", "", "tests/App.Tests/App.Tests.csproj", "UsesTestEnv is set more than once")]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup><PropertyGroup><UsesTestEnv>false</UsesTestEnv></PropertyGroup>",
			"", "", "tests/App.Tests/App.Tests.csproj", "UsesTestEnv is set more than once")]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup><Target Name=\"Opt\"><PropertyGroup><UsesTestEnv>false</UsesTestEnv></PropertyGroup></Target>",
			"", "", "tests/App.Tests/App.Tests.csproj", NotTopLevel)]
	[InlineData($"<ItemGroup><Setting Include=\"x\">{UsesTestEnv}</Setting></ItemGroup>", "", "", "tests/App.Tests/App.Tests.csproj", NotTopLevel)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup><ImportGroup><Import Project=\"OptOut.props\" /></ImportGroup>",
			"tests/App.Tests/OptOut.props", OptOut, "tests/App.Tests/App.Tests.csproj", "there's an Import")]
	[InlineData("", "tests/Directory.Build.props", $"<Project>\n  <PropertyGroup>{UsesTestEnv}</PropertyGroup>\n</Project>\n", "tests/Directory.Build.props", OutsideTheCsproj)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "tests/Directory.Build.props", OptOut, "tests/Directory.Build.props", OutsideTheCsproj)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "tests/App.Tests/Directory.Build.props", OptOut, "tests/App.Tests/Directory.Build.props", OutsideTheCsproj)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "Directory.Build.targets", OptOut, "Directory.Build.targets", OutsideTheCsproj)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "Directory.Packages.props", OptOut, "Directory.Packages.props", OutsideTheCsproj)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "tests/App.Tests/App.Tests.csproj.user", OptOut, "tests/App.Tests/App.Tests.csproj.user", OutsideTheCsproj)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "tests/Directory.Build.props",
			"<Project>\n  <Import Project=\"$(SharedProps)\" />\n</Project>\n", "tests/Directory.Build.props", "can't follow the Import of \"$(SharedProps)\"")]
	// River's Directory.Build.rsp at ca6e753 (cb7b93e7), and the Sdk element. MSBuild reads a Directory.Build.rsp's switches with the command line,
	// whatever they say: -p:Uses"Test"Env=false and an @-included file set UsesTestEnv without naming it, so any one counts.
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "tests/App.Tests/Directory.Build.rsp", "-p:UsesTestEnv=false\n",
			"tests/App.Tests/Directory.Build.rsp", ResponseFile)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "Directory.Build.rsp", "-p:Uses\"Test\"Env=false\n", "Directory.Build.rsp", ResponseFile)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "tests/Directory.Build.rsp", "@more.rsp\n", "tests/Directory.Build.rsp", ResponseFile)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup><Sdk Name=\"OptOut.Sdk\" Version=\"1.0.0\" />", "", "",
			"tests/App.Tests/App.Tests.csproj", "there's an Sdk element")]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "tests/Directory.Build.props",
			"<Project>\n  <Sdk Name=\"OptOut.Sdk\" Version=\"1.0.0\" />\n</Project>\n", "tests/Directory.Build.props", "there's an Sdk element")]
	// Mal's at 845a374 (449d1ef6): a Project Sdk attribute outside the .NET SDK's own, in any file discovery reads, not only the .csproj.
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "tests/Directory.Build.props", OptOutSdkProject, "tests/Directory.Build.props", OptOutSdk)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "Directory.Build.targets", OptOutSdkProject, "Directory.Build.targets", OptOutSdk)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "Directory.Packages.props", OptOutSdkProject, "Directory.Packages.props", OptOutSdk)]
	[InlineData($"<PropertyGroup>{UsesTestEnv}</PropertyGroup>", "tests/App.Tests/App.Tests.csproj.user", OptOutSdkProject,
			"tests/App.Tests/App.Tests.csproj.user", OptOutSdk)]
	public void UsesTestEnv_AnyOtherForm_IsFalseAndWarns(string inner, string otherFile, string otherText, string warnedFile, string reason)
	{
		AppCsproj(tmp, inner);
		if (otherFile != "")
			WriteFile(Path.Join(tmp, otherFile), otherText);

		var (uses, log) = AppUsesTestEnv(tmp);

		Assert.False(uses);
		Assert.Equal(Warning(tmp, warnedFile, reason), log);
	}

	// A file that a Directory.Build.props, .targets or Directory.Packages.props imports by a plain path is read too, and so is one it imports.
	[Fact]
	public void UsesTestEnv_SetInAFileAPropsImports_IsFalseAndWarns()
	{
		AppCsproj(tmp, $"<PropertyGroup>{UsesTestEnv}</PropertyGroup>");
		WriteFile(Path.Join(tmp, "tests", "Directory.Build.props"), "<Project>\n  <Import Project=\"../build/Shared.props\" />\n</Project>\n");
		WriteFile(Path.Join(tmp, "build", "Shared.props"), "<Project>\n  <Import Project=\"Secrets.props\" />\n</Project>\n");
		WriteFile(Path.Join(tmp, "build", "Secrets.props"), OptOut);

		var (uses, log) = AppUsesTestEnv(tmp);

		Assert.False(uses);
		Assert.Equal(Warning(tmp, "build/Secrets.props", OutsideTheCsproj), log);
	}

	// Controls: a plain true beside what the rule doesn't count stays true, with no warning. A props or targets that sets other properties
	// or reads UsesTestEnv in a Condition, one importing the next Directory.Build.props up (each one up to the root is read anyway), an
	// import cycle, a Choose that doesn't set UsesTestEnv, and a .user file that doesn't.
	[Fact]
	public void UsesTestEnv_PlainTrueBesideFilesThatDontSetIt_IsTrueWithNoWarning()
	{
		AppCsproj(tmp, $"<PropertyGroup>{UsesTestEnv}</PropertyGroup><Choose><When Condition=\"'$(Configuration)' == 'Debug'\"><PropertyGroup><Optimize>false</Optimize></PropertyGroup></When></Choose>");
		WriteFile(Path.Join(tmp, "Directory.Build.props"), "<Project>\n  <Import Project=\"Directory.Build.props\" />\n  <PropertyGroup><Nullable>enable</Nullable></PropertyGroup>\n</Project>\n");
		WriteFile(Path.Join(tmp, "tests", "Directory.Build.props"), $"<Project>\n  {ImportParent}\n  <PropertyGroup>{True}</PropertyGroup>\n</Project>\n");
		WriteFile(Path.Join(tmp, "tests", "Directory.Build.targets"),
				$"<Project>\n  <Import Project=\"$([MSBuild]::GetPathOfFileAbove('Directory.Build.targets', '$(MSBuildThisFileDirectory)../'))\" />\n"
				+ "  <PropertyGroup Condition=\"'$(UsesTestEnv)' == 'true'\"><Live>yes</Live></PropertyGroup>\n</Project>\n");
		WriteFile(Path.Join(tmp, "tests", "App.Tests", "App.Tests.csproj.user"), "<Project>\n  <PropertyGroup><X>1</X></PropertyGroup>\n</Project>\n");
		// Discovery never reads obj/ (owner decision b57ea343): what a restore writes there, and even a file that would set UsesTestEnv, is
		// left out with no warning.
		var obj = Path.Join(tmp, "tests", "App.Tests", "obj");
		WriteFile(Path.Join(obj, "App.Tests.csproj.nuget.g.props"),
				"<?xml version=\"1.0\" encoding=\"utf-8\" standalone=\"no\"?>\n<Project ToolsVersion=\"14.0\" xmlns=\"http://schemas.microsoft.com/developer/msbuild/2003\">\n"
				+ "  <PropertyGroup Condition=\" '$(ExcludeRestorePackageImports)' != 'true' \"><NuGetPackageRoot Condition=\" '$(NuGetPackageRoot)' == '' \">/home/u/.nuget/packages/</NuGetPackageRoot></PropertyGroup>\n"
				+ "  <ImportGroup Condition=\" '$(ExcludeRestorePackageImports)' != 'true' \">\n"
				+ "    <Import Project=\"$(NuGetPackageRoot)xunit.v3.core/3.2.2/buildTransitive/xunit.v3.core.props\" Condition=\"Exists('$(NuGetPackageRoot)xunit.v3.core/3.2.2/buildTransitive/xunit.v3.core.props')\" />\n"
				+ "  </ImportGroup>\n</Project>\n");
		WriteFile(Path.Join(obj, "App.Tests.csproj.nuget.g.targets"),
				"<?xml version=\"1.0\" encoding=\"utf-8\" standalone=\"no\"?>\n<Project>\n  <ImportGroup Condition=\" '$(ExcludeRestorePackageImports)' != 'true' \">\n"
				+ "    <Import Project=\"$(NuGetPackageRoot)microsoft.playwright/1.64.1/buildTransitive/Microsoft.Playwright.targets\" />\n  </ImportGroup>\n</Project>\n");
		WriteFile(Path.Join(obj, "App.Tests.csproj.optout.targets"), OptOut);
		WriteFile(Path.Join(obj, "Debug", "App.Tests.csproj.optout.targets"), OptOut);
		WriteFile(Path.Join(obj, "App.Tests.csproj.nuget.dgspec.json"), "{\"UsesTestEnv\": false}");
		WriteFile(Path.Join(tmp, "tests", "App.Tests", "Directory.Build.rsp.bak"), "-p:UsesTestEnv=false\n");

		Assert.Equal((true, ""), AppUsesTestEnv(tmp));
	}

	const string ImportNextTargetsUpPath = "$([MSBuild]::GetPathOfFileAbove('Directory.Build.targets', '$(MSBuildThisFileDirectory)../'))";

	const string ImportNextTargetsUp = $"<Import Project=\"{ImportNextTargetsUpPath}\" />";

	const string ImportNextPropsUp = "$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))";

	// Copilot's two at 943dbb7. The next-file-up Import is skipped only in a Directory.Build.props or .targets in the project's folder or one
	// above it, as the file it reaches is one discovery reads anyway; anywhere else, or with an Sdk, it's an Import discovery can't follow.
	// An Import that resolves into an obj/ or bin/ folder, or outside the repo, isn't read: discovery reads no obj/ (owner decision
	// 623592c9). An imported file that isn't XML is a problem, not an abort. files holds each path and its text in turn, under tmp.
	[Theory]
	// Copilot's first: build/nested/Shared.props reaches build/Directory.Build.targets, which the walk up from the project never reads.
	[InlineData(new[] { "tests/Directory.Build.props", "<Project>\n  <Import Project=\"../build/nested/Shared.props\" />\n</Project>\n",
			"build/nested/Shared.props", $"<Project>\n  {ImportNextTargetsUp}\n</Project>\n", "build/Directory.Build.targets", OptOut },
			"build/nested/Shared.props", $"can't follow the Import of \"{ImportNextTargetsUpPath}\"")]
	// The same Import with an Sdk, in a props the walk reads.
	[InlineData(new[] { "tests/Directory.Build.props", $"<Project>\n  <Import Project=\"{ImportNextPropsUp}\" Sdk=\"OptOut.Sdk\" />\n</Project>\n" },
			"tests/Directory.Build.props", $"can't follow the Import of \"{ImportNextPropsUp}\"")]
	// Copilot's second: an Import into the project's obj/.
	[InlineData(new[] { "tests/Directory.Build.props", "<Project>\n  <Import Project=\"App.Tests/obj/optout.targets\" />\n</Project>\n",
			"tests/App.Tests/obj/optout.targets", OptOut },
			"tests/Directory.Build.props", "won't read the Import of \"App.Tests/obj/optout.targets\", which is in obj/ or bin/ or outside the repo")]
	[InlineData(new[] { "tests/Directory.Build.props", "<Project>\n  <Import Project=\"../build/bin/x.props\" />\n</Project>\n", "build/bin/x.props", OptOut },
			"tests/Directory.Build.props", "won't read the Import of \"../build/bin/x.props\", which is in obj/ or bin/ or outside the repo")]
	[InlineData(new[] { "Directory.Build.props", "<Project>\n  <Import Project=\"../outside.props\" />\n</Project>\n", "../outside.props", OptOut },
			"Directory.Build.props", "won't read the Import of \"../outside.props\", which is in obj/ or bin/ or outside the repo")]
	// Transitive: a props imports a file that imports one in obj/, which isn't XML.
	[InlineData(new[] { "tests/Directory.Build.props", "<Project>\n  <Import Project=\"../build/Shared.props\" />\n</Project>\n",
			"build/Shared.props", "<Project>\n  <Import Project=\"../tests/App.Tests/OBJ/x.targets\" />\n</Project>\n", "tests/App.Tests/OBJ/x.targets", "<Project>" },
			"build/Shared.props", "won't read the Import of \"../tests/App.Tests/OBJ/x.targets\", which is in obj/ or bin/ or outside the repo")]
	// An imported file that isn't XML.
	[InlineData(new[] { "tests/Directory.Build.props", "<Project>\n  <Import Project=\"../build/Broken.props\" />\n</Project>\n", "build/Broken.props", "<Project>" },
			"build/Broken.props", "the file isn't XML")]
	public void UsesTestEnv_ImportOutsideWhatDiscoveryReads_IsFalseAndWarns(string[] files, string warnedFile, string reason)
	{
		var root = Path.Join(tmp, "repo");
		AppCsproj(root, $"<PropertyGroup>{UsesTestEnv}</PropertyGroup>");
		for (var i = 0; i < files.Length; i += 2)
			WriteFile(Path.GetFullPath(Path.Join(root, files[i])), files[i + 1]);

		var (uses, log) = AppUsesTestEnv(root);

		Assert.False(uses);
		Assert.Equal(Warning(root, warnedFile, reason), log);
	}

	// Claude's at 7d92a79: a file the walk reads itself (not through an Import) that isn't XML fails discovery, as the header says, rather
	// than turning UsesTestEnv off: MSBuild fails on it too, so the job fails loudly, naming the file, and appends no matrix. Simon's at
	// b752342 (Mal): an ancestor Directory.Build.props, the file Claude's thread names, in tests/ and at the root, and the root .targets.
	[Theory]
	[InlineData("tests/App.Tests/App.Tests.csproj.user", "--list")]
	[InlineData("tests/App.Tests/App.Tests.csproj.user", "--output")]
	[InlineData("tests/Directory.Build.props", "--list")]
	[InlineData("tests/Directory.Build.props", "--output")]
	[InlineData("Directory.Build.props", "--list")]
	[InlineData("Directory.Build.props", "--output")]
	[InlineData("tests/Directory.Build.targets", "--list")]
	[InlineData("tests/Directory.Build.targets", "--output")]
	[InlineData("Directory.Build.targets", "--list")]
	[InlineData("Directory.Build.targets", "--output")]
	[InlineData("Directory.Packages.props", "--list")]
	[InlineData("Directory.Packages.props", "--output")]
	public void Run_WalkedFileThatIsntXml_FailsNamingIt(string file, string mode)
	{
		AppCsproj(tmp, $"<PropertyGroup>{UsesTestEnv}</PropertyGroup>");
		WriteFile(Path.Join(tmp, file), "<Project>");
		var matrix = Path.Join(tmp, "github-output");
		string[] args = mode == "--list" ? ["--root", tmp, "--list"] : ["--root", tmp, "--output", matrix];
		StringWriter stdout = new(), stderr = new();

		var code = Script.Run((output, errors) => DiscoverTests.Run(args, output, errors), stdout, stderr);

		Assert.Equal(1, code);
		Assert.Equal("", stdout.ToString());
		Assert.False(File.Exists(matrix));
		Assert.StartsWith($"XmlException: {Path.GetFullPath(Path.Join(PyPath.Resolve(tmp), file))} isn't XML: ", stderr.ToString(), StringComparison.Ordinal);
	}

	// Claude's at c5df156: a file the walk reads itself fails discovery even when a file read before it imports it by a plain path, so the
	// result doesn't hang on the order the walk reaches files in. importer imports file, which isn't XML.
	[Theory]
	[InlineData("tests/App.Tests/App.Tests.csproj.user", "../Directory.Build.targets", "tests/Directory.Build.targets")]
	[InlineData("tests/App.Tests/App.Tests.csproj.user", "../Directory.Build.props", "tests/Directory.Build.props")]
	[InlineData("tests/Directory.Build.props", "../Directory.Packages.props", "Directory.Packages.props")]
	public void Run_WalkedFileThatIsntXmlImportedFirst_FailsNamingIt(string importer, string import, string file)
	{
		AppCsproj(tmp, $"<PropertyGroup>{UsesTestEnv}</PropertyGroup>");
		WriteFile(Path.Join(tmp, importer), $"<Project>\n  <Import Project=\"{import}\" />\n</Project>\n");
		WriteFile(Path.Join(tmp, file), "<Project>");
		StringWriter stdout = new(), stderr = new();

		var code = Script.Run((output, errors) => DiscoverTests.Run(["--root", tmp, "--list"], output, errors), stdout, stderr);

		Assert.Equal(1, code);
		Assert.Equal("", stdout.ToString());
		Assert.StartsWith($"XmlException: {Path.GetFullPath(Path.Join(PyPath.Resolve(tmp), file))} isn't XML: ", stderr.ToString(), StringComparison.Ordinal);
	}

	// #154: a Directory.Build.props that IsTestProject reads, before the UsesTestEnv walk ever runs, fails discovery naming it too. The
	// .csproj sets no IsTestProject, so IsTestProject reads the nearest props, and through importer's ImportParent the next one up.
	[Theory]
	[InlineData("tests/App.Tests/Directory.Build.props", "", "--list")]
	[InlineData("tests/App.Tests/Directory.Build.props", "", "--output")]
	[InlineData("tests/Directory.Build.props", "", "--list")]
	[InlineData("tests/Directory.Build.props", "", "--output")]
	[InlineData("Directory.Build.props", "", "--list")]
	[InlineData("Directory.Build.props", "", "--output")]
	[InlineData("Directory.Build.props", "tests", "--list")]
	[InlineData("Directory.Build.props", "tests", "--output")]
	public void Run_PropsIsTestProjectReadsThatIsntXml_FailsNamingIt(string file, string importer, string mode)
	{
		Project(tmp, "App.Tests");
		if (importer != "")
			PropsFile(Path.Join(tmp, importer), "", ImportParent);
		WriteFile(Path.Join(tmp, file), "<Project>");
		var matrix = Path.Join(tmp, "github-output");
		string[] args = mode == "--list" ? ["--root", tmp, "--list"] : ["--root", tmp, "--output", matrix];
		StringWriter stdout = new(), stderr = new();

		var code = Script.Run((output, errors) => DiscoverTests.Run(args, output, errors), stdout, stderr);

		Assert.Equal(1, code);
		Assert.Equal("", stdout.ToString());
		Assert.False(File.Exists(matrix));
		Assert.StartsWith($"XmlException: {Path.GetFullPath(Path.Join(PyPath.Resolve(tmp), file))} isn't XML: ", stderr.ToString(), StringComparison.Ordinal);
	}

	// #164: a .csproj under tests/ that isn't XML, the first file IsTestProject reads, fails discovery naming it too. context "after" adds
	// a test project sorted before it, so an entry already found can't reach stdout; "props" adds a tests/Directory.Build.props that sets
	// IsTestProject true, which IsTestProject never gets to. The nested path is a project in a folder under tests/.
	[Theory]
	[InlineData("tests/App.Tests/App.Tests.csproj", "", "--list")]
	[InlineData("tests/App.Tests/App.Tests.csproj", "", "--output")]
	[InlineData("tests/Unit/App.Tests/App.Tests.csproj", "", "--list")]
	[InlineData("tests/Unit/App.Tests/App.Tests.csproj", "", "--output")]
	[InlineData("tests/Zed.Tests/Zed.Tests.csproj", "after", "--list")]
	[InlineData("tests/Zed.Tests/Zed.Tests.csproj", "after", "--output")]
	[InlineData("tests/App.Tests/App.Tests.csproj", "props", "--list")]
	[InlineData("tests/App.Tests/App.Tests.csproj", "props", "--output")]
	public void Run_CsprojThatIsntXml_FailsNamingIt(string file, string context, string mode)
	{
		if (context == "after")
			Project(tmp, "App.Tests", True);
		if (context == "props")
			Props(Path.Join(tmp, "tests"), True);
		WriteFile(Path.Join(tmp, file), "<Project>");
		var matrix = Path.Join(tmp, "github-output");
		string[] args = mode == "--list" ? ["--root", tmp, "--list"] : ["--root", tmp, "--output", matrix];
		StringWriter stdout = new(), stderr = new();

		var code = Script.Run((output, errors) => DiscoverTests.Run(args, output, errors), stdout, stderr);

		Assert.Equal(1, code);
		Assert.Equal("", stdout.ToString());
		Assert.False(File.Exists(matrix));
		Assert.StartsWith($"XmlException: {Path.GetFullPath(Path.Join(PyPath.Resolve(tmp), file))} isn't XML: ", stderr.ToString(), StringComparison.Ordinal);
	}

	// Mal's at 845a374, through an Import: a file a props imports by a plain path is held to the same Sdk rule.
	[Fact]
	public void UsesTestEnv_SdkInAFileAPropsImports_IsFalseAndWarns()
	{
		AppCsproj(tmp, $"<PropertyGroup>{UsesTestEnv}</PropertyGroup>");
		WriteFile(Path.Join(tmp, "tests", "Directory.Build.props"), "<Project>\n  <Import Project=\"../build/Shared.props\" />\n</Project>\n");
		WriteFile(Path.Join(tmp, "build", "Shared.props"), OptOutSdkProject);

		var (uses, log) = AppUsesTestEnv(tmp);

		Assert.False(uses);
		Assert.Equal(Warning(tmp, "build/Shared.props", OptOutSdk), log);
	}

	// The Project's Sdk attribute names SDKs MSBuild resolves before the project's body is read. The .NET SDK's own are resolved from its
	// folder; any other name, or a version, may resolve to a package the repo controls, which can set UsesTestEnv: that makes it false.
	[Theory]
	[InlineData("Microsoft.NET.Sdk", true)]
	[InlineData("Microsoft.NET.Sdk.Web", true)]
	[InlineData("Microsoft.NET.Sdk.Razor", true)]
	[InlineData("Microsoft.NET.Sdk.Worker", true)]
	[InlineData("Microsoft.NET.Sdk.BlazorWebAssembly", true)]
	[InlineData("Microsoft.NET.Sdk.WindowsDesktop", true)]
	[InlineData(" Microsoft.NET.Sdk ", true)]
	[InlineData("OptOut.Sdk", false)]
	[InlineData("Microsoft.NET.Sdk/10.0.100", false)]
	[InlineData("microsoft.net.sdk", false)]
	[InlineData("Microsoft.NET.Sdk;OptOut.Sdk", false)]
	[InlineData("Microsoft.NET.Sdk.OptOut", false)]
	public void UsesTestEnv_ProjectSdk_IsReadOnlyForTheDotNetSdksOwn(string sdk, bool expected)
	{
		WriteFile(Path.Join(tmp, "tests", "App.Tests", "App.Tests.csproj"),
				$"<Project Sdk=\"{sdk}\">\n  <PropertyGroup>{True}</PropertyGroup>\n  <PropertyGroup>{UsesTestEnv}</PropertyGroup>\n</Project>\n");

		Assert.Equal((expected, expected ? "" : Warning(tmp, "tests/App.Tests/App.Tests.csproj", $"the Sdk \"{sdk}\" isn't one the .NET SDK ships")),
				AppUsesTestEnv(tmp));
	}

	// A Directory.Build.rsp above the root is never read, as for the other files.
	[Fact]
	public void UsesTestEnv_ResponseFileAboveTheRoot_IsNotRead()
	{
		var root = Path.Join(tmp, "repo");
		AppCsproj(root, $"<PropertyGroup>{UsesTestEnv}</PropertyGroup>");
		WriteFile(Path.Join(tmp, "Directory.Build.rsp"), "-p:UsesTestEnv=false\n");

		Assert.Equal((true, ""), AppUsesTestEnv(root));
	}

	// A file above the root is never read, as for IsTestProject.
	[Fact]
	public void UsesTestEnv_SetAboveTheRoot_IsNotRead()
	{
		var root = Path.Join(tmp, "repo");
		AppCsproj(root, $"<PropertyGroup>{UsesTestEnv}</PropertyGroup>");
		WriteFile(Path.Join(tmp, "Directory.Build.targets"), OptOut);

		Assert.Equal((true, ""), AppUsesTestEnv(root));
	}

	// Each project is judged on its own: a props setting UsesTestEnv warns for each project under it, and a project elsewhere keeps its opt-in.
	[Fact]
	public void UsesTestEnv_SetInAPropsOverSomeProjects_WarnsForEachOfThemOnly()
	{
		Project(tmp, "App.Tests", True + UsesTestEnv);
		WriteFile(Path.Join(tmp, "tests", "Live", "Directory.Build.props"), $"<Project>\n  <PropertyGroup>{UsesTestEnv}</PropertyGroup>\n</Project>\n");
		WriteFile(Path.Join(tmp, "tests", "Live", "A.Tests", "A.Tests.csproj"), $"<Project>\n  <PropertyGroup>{True}</PropertyGroup>\n</Project>\n");
		WriteFile(Path.Join(tmp, "tests", "Live", "B.Tests", "B.Tests.csproj"), $"<Project>\n  <PropertyGroup>{True}</PropertyGroup>\n</Project>\n");
		var log = new StringWriter();

		Assert.Equal(new Dictionary<string, bool> { ["App.Tests"] = true, ["A.Tests"] = false, ["B.Tests"] = false }, UsesTestEnvByName(tmp, log));
		var props = Path.Join(PyPath.Resolve(tmp), "tests", "Live", "Directory.Build.props");
		Assert.Equal($"::warning::A.Tests: {OutsideTheCsproj} in {props}; counting UsesTestEnv as false\n"
				+ $"::warning::B.Tests: {OutsideTheCsproj} in {props}; counting UsesTestEnv as false\n", log.ToString());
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
	// AppHost.Tests.Integration builds the AppHost's model but requests no page from the website: its subject is the AppHost's wiring, so
	// it doesn't opt in (owner decision 4bbec7f9). Its GET / test now lives in UI.Tests.E2E (#137). Both opt in with the one plain
	// declaration the rule honours, so discovery logs nothing for the repo (#132).
	[Fact]
	public void Repo_TestProjectsUsingTestEnv_AreTheOnesWhoseSubjectIsTheUi()
	{
		var log = new StringWriter();

		var uses = UsesTestEnvByName(Repo.Root, log);

		Assert.Equal(["UI.Tests.E2E", "UI.Tests.Integration"],
				uses.Where(entry => entry.Value).Select(entry => entry.Key).Order(StringComparer.Ordinal));
		Assert.Equal("", log.ToString());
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
