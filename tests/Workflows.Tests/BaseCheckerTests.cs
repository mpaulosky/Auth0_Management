using System.Text;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

using YamlDotNet.RepresentationModel;

namespace Workflows.Tests;

// The required checks that judge a PR's content with a script from the repo run the base's copy of that script, never the PR's
// (#256, owner decision Q91 1, G6), so a PR can't rewrite the checker that judges it. Each job takes the checker's files from
// github.event.pull_request.base.sha with git show into RUNNER_TEMP/base, outside the checkout, in a step of its own ("Take the base's
// checker"), and the required step runs that copy over the PR's data. markdownlint also runs on a push to main and on a dispatch, where
// there is no PR: from main the commit checked out (github.sha) is the base; any other ref, and any other event, fails. A PR that changes a checker is
// judged by main's copy until it merges.
//
// A linter's config is its checker too (#314): markdownlint's lint step and yamllint take theirs from the base the same way, and a PR
// that changes one is judged by main's config until it merges. BaseCheckerTests.LintConfig.cs holds the rest of #314: the config a
// linter would find in the PR's tree is never read, and each lint step fails when its linter does.
//
// ci.yml's checks (Branch name, the C# checkers Build Solution and Hook tests run: check_central_pins.cs and check_windows_paths.cs, and
// since #322 the classifier Detect Changes runs and the discovery Discover Test Projects runs: detect_changes.cs and discover_tests.cs)
// read main's copy only. For them, main's copy is the event's base commit on a PR into main, and main's tip,
// refs/remotes/origin/main as the checkout fetched it, on anything else (a PR into another branch, a push, a dispatch). ci.yml runs
// on PRs into any branch and not on a retarget, so a pass judged by another branch's copy would stay on the head. These C# checkers
// are built from the base's files alone, with the base's global.json, in RUNNER_TEMP, and run as a dll over the PR's tree.
//
// Hook tests' docs guard, check_required_checks_docs.cs, is the exception: it runs the PR's copy, by Mal's ruling on #313, as it
// checks docs against a list the ruleset mirrors and calls no API, so a PR's own copy can only let its docs misstate the list.
//
// No step the PR controls runs before a check's own steps, and the take step runs git by its absolute path, so nothing the PR's code did
// (a fake git first on PATH, a stub written where the checker goes) can stand in for the base's checker.
//
// No GitHub: the steps are read out of the YAML and run with Steps.RunStep in a throwaway repo whose base commit holds this tree's
// checker and whose head commit is the PR. The head stands in for the merge commit a pull_request checkout (fetch-depth 0) leaves, and
// for the pushed commit on a push; refs/remotes/origin/main is the base commit unless a test moves it. Each step's env is evaluated from
// its ${{ }} expression against the event the test models, so a step that reads the wrong field of the event fails.
public sealed partial class BaseCheckerTests
{
	const string TakeStep = "Take the base's checker";
	const string BaseShaExpression = "${{ github.event.pull_request.base.sha }}";
	const string BaseRefExpression = "${{ github.event.pull_request.base.ref }}";
	const string BaseGlobalJson = "${{ runner.temp }}/base/global.json";
	const string Scripts = ".github/scripts/";
	const string NoMainTip = "::error::Can't read main's tip";
	const string Passes = "#!/usr/bin/env bash\nexit 0\n";
	const string Refuses = "#!/usr/bin/env bash\necho \"refused by the PR's checker\"\nexit 1\n";
	const string ConfigPins = ".github/ci/tests/config-pins.test.sh";
	const string NotASha = "The base commit isn't a commit SHA";
	// Split so AdrLinkTests, which wants every ADR path in the repository to name a record, doesn't read this one: only the PR adds it.
	const string Adr = "docs/adr/" + "0042-a-record-the-pr-adds.md";

	/// <summary>
	/// A required check: its workflow, job and step, the exact command the step runs, the env its take step reads the base from, the
	/// checker's files (the ones a test rewrites in the PR), and a good and a bad PR for it: the event's fields the steps read, and the
	/// files the PR adds. Support is the rest of what the take step reads for it, such as the base's global.json; a C# checker has a
	/// build step (Build, running BuildRun) between the take step and its own. Between names the other steps that may run before the
	/// check, none of them the PR's code. A lint check's Files are the linter's config (#314): Passing and Refusing are the configs a
	/// test rewrites them with in place of a script, one that passes everything and one that fails everything, printing "refused by the
	/// PR's checker". Fake names the folder under Fakes put first on each step's PATH, for a step that runs a container or calls GitHub.
	/// </summary>
	sealed record Check(string Workflow, string Job, string Step, string Run, Dictionary<string, string> TakeEnv, string[] Files,
		Input Good, Input Bad, Dictionary<string, string?>? BaseFiles = null, Base Base = Base.Event, string[]? Support = null,
		string? Build = null, string? BuildRun = null, string[]? Between = null, string? Passing = null, string? Refusing = null,
		string? Fake = null, bool Classifier = false)
	{
		public string[] Taken => [.. Files, .. Support ?? []];

		public string[] Steps => Build is null ? [TakeStep, Step] : [TakeStep, Build, Step];
	}

	/// <summary>
	/// Where a check's take step reads the checker from. Event: the event's base commit, on a PR alone. EventOrMainsPush: that, or on a
	/// push or dispatch from main the commit checked out (markdownlint). Main: main's copy only, the event's base commit on a PR into
	/// main and main's tip on anything else (ci.yml).
	/// </summary>
	enum Base { Event, EventOrMainsPush, Main }

	sealed record Input(Dictionary<string, string> Event, Dictionary<string, string?>? Files = null);

	static readonly Dictionary<string, string> DescriptionEvent = new()
	{
		["github.event.pull_request.number"] = "7",
		["github.event.pull_request.user.login"] = "someone",
		["github.event.pull_request.title"] = "fix: Good title",
		// The job's token, which the check step passes to gh for GitHub's Markdown API (#279). The fake gh answers only with it.
		["github.token"] = "the-jobs-token",
	};

	static Dictionary<string, string> Sha(string variable) => new() { [variable] = BaseShaExpression };

	static Dictionary<string, string> ShaAndRef() => new() { ["BASE_SHA"] = BaseShaExpression, ["BASE_REF"] = BaseRefExpression };

	// What MSBuild reads beside a script in .github/scripts (the folder's empty Directory.* files, which stop it looking further up),
	// and the base's global.json, which pins the SDK the base's checker is built with.
	static readonly string[] ScriptsBuild =
		[Scripts + "Directory.Build.props", Scripts + "Directory.Build.targets", Scripts + "Directory.Packages.props", "global.json"];

	const string MarkdownlintConfig = ".markdownlint-cli2.jsonc";
	const string YamllintConfig = ".yamllint.yml";

	// Lint Markdown takes its checkers and markdownlint's config in one step, so each of its checks takes the other's files too.
	static readonly string[] BlogChecker = [".github/ci/check-blog-posts.sh", ConfigPins];

	static string[] CSharpChecker(string script, params string[] includes) =>
		[Scripts + script + ".cs", Scripts + "Gh.cs", .. includes];

	static string BuildRun(string script) =>
		"cd \"$RUNNER_TEMP/base\"\n" +
		"NUGET_PACKAGES=\"$RUNNER_TEMP/base-nuget\" MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0 \\\n" +
		$"  dotnet build .github/scripts/{script}.cs -o \"$RUNNER_TEMP/base-out/{script}\" -p:UseSharedCompilation=false";

	static string DllRun(string script) =>
		"cd \"$RUNNER_TEMP/base\"\n" +
		$"dotnet \"$RUNNER_TEMP/base-out/{script}/{script}.dll\" --root \"$GITHUB_WORKSPACE\"";

	// A pin no project references, under transitive pinning: check_central_pins.cs fails it.
	const string UnreferencedPin = """
		<Project>
		  <PropertyGroup>
		    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
		    <CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>
		  </PropertyGroup>
		  <ItemGroup>
		    <PackageVersion Include="Unreferenced.Package" Version="1.0.0" />
		  </ItemGroup>
		</Project>

		""";

	static readonly Dictionary<string, string> ClassifierEvent = new()
	{
		["github.event.pull_request.user.login"] = "someone",
		["github.head_ref"] = "fix/322-a-pr",
	};

	const string DetectChangesRun = """
		if [ "$EVENT_NAME" != "pull_request" ]; then
		  echo "code=true" >> "$GITHUB_OUTPUT"
		  exit 0
		fi

		# detect_changes.cs (tested by tests/Scripts.Tests.Unit and tests/Scripts.Tests.Integration) lists the
		# changed files against the base and appends code=true|false. It runs git in its working folder, the PR's tree.
		# A Dependabot GitHub Actions bump skips them too (see the script).
		cd "$GITHUB_WORKSPACE"
		dotnet "$RUNNER_TEMP/base-out/detect_changes/detect_changes.dll" --base "$BASE_SHA" --output "$GITHUB_OUTPUT" \
		  --author "$AUTHOR" --head-ref "$HEAD_REF"
		""";

	const string DiscoverRun = """
		cd "$RUNNER_TEMP/base"
		dotnet "$RUNNER_TEMP/base-out/discover_tests/discover_tests.dll" --root "$GITHUB_WORKSPACE" --output "$GITHUB_OUTPUT"
		""";

	const string AddedTestProject = "tests/Added.Tests/Added.Tests.csproj";

	const string TestProject = """
		<Project Sdk="Microsoft.NET.Sdk">
		  <PropertyGroup>
		    <IsTestProject>true</IsTestProject>
		  </PropertyGroup>
		</Project>

		""";

	static readonly Dictionary<string, Check> Checks = new()
	{
		// The good body cites an ADR only the PR adds, so it passes only when the checker's root is the PR's tree. The checker renders
		// the description with GitHub's Markdown API (#279), which the fake gh answers, so no test calls the network.
		["PR description"] = new("pr-description.yml", "description", "Check the PR description",
			"bash \"$RUNNER_TEMP/base/.github/ci/check-pr-description.sh\" \"$GITHUB_WORKSPACE\"", Sha("BASE_SHA"),
			[".github/ci/check-pr-description.sh", ConfigPins],
			Good: new(new(DescriptionEvent)
			{
				["github.event.pull_request.body"] =
					$"## Why\n\nSee [the record](https://github.com/mpaulosky/Auth0_Management/blob/main/{Adr}).\n\n## Review rounds\n\nNone yet.\n",
			}, new() { [Adr] = "# 42. A record the PR adds\n" }),
			Bad: new(new(DescriptionEvent) { ["github.event.pull_request.body"] = "## Why\n\nA reason.\n\n## Review rounds\n\nnot a record\n" }),
			Between: ["Read the commit subjects"], Fake: "RenderingGh"),
		["PR title"] = new("pr-title.yml", "title", "Check the PR title",
			"bash \"$RUNNER_TEMP/base/scripts/check-pr-title.sh\" \"$TITLE\"", Sha("BASE_SHA"),
			["scripts/check-pr-title.sh"],
			Good: new(new() { ["github.event.pull_request.title"] = "fix: Good title" }),
			Bad: new(new() { ["github.event.pull_request.title"] = "not a title" })),
		["Branch name"] = new("ci.yml", "branch-name", "Check the branch name",
			"bash \"$RUNNER_TEMP/base/scripts/check-branch-name.sh\" --pr --author \"$PR_AUTHOR\" \"$HEAD_REF\"", ShaAndRef(),
			["scripts/check-branch-name.sh"],
			Good: new(new() { ["github.head_ref"] = "fix/256-good", ["github.event.pull_request.user.login"] = "someone" }),
			Bad: new(new() { ["github.head_ref"] = "not-a-branch", ["github.event.pull_request.user.login"] = "someone" }),
			Base: Base.Main),
		["markdownlint"] = new("lint-markdown.yml", "markdownlint", "Check the release blog posts",
			"bash \"$RUNNER_TEMP/base/.github/ci/check-blog-posts.sh\" \"$GITHUB_WORKSPACE\"", Sha("PR_BASE_SHA"),
			BlogChecker,
			Good: new([], new() { ["docs/blogs/2026-12-03-pr-7-x.md"] = "A post.\n" }),
			Bad: new([], new() { ["docs/blogs/2026-12-03-pr-7-x.md"] = "A [link](no-such-file.md).\n" }),
			BaseFiles: new() { ["docs/blogs/2026-12-01-pr-1-x.md"] = "A post.\n" }, Base: Base.EventOrMainsPush, Support: [MarkdownlintConfig]),
		// markdownlint's own lint step (#314): the base's config judges the PR's Markdown. The PR's config would refuse the good page
		// (MD043, a heading the page lacks) and pass the bad one (every rule off). The blog check runs before it, and the stage step
		// copies the PR's Markdown, alone, beside the base's config.
		["markdownlint: lint step"] = new("lint-markdown.yml", "markdownlint", "Run markdownlint", MarkdownlintRun, Sha("PR_BASE_SHA"),
			[MarkdownlintConfig],
			Good: new([], new() { ["docs/a-page.md"] = $"# A page\n\nA line of 120 characters, which the base's MD013 allows and the default doesn't: {new string('x', 39)}\n" }),
			Bad: new([], new() { ["docs/a-page.md"] = "# A page\n\nA line with trailing spaces.   \n" }),
			Base: Base.EventOrMainsPush, Support: BlogChecker, Build: "Stage the PR's Markdown", BuildRun: StageMarkdown,
			Between: ["Check the release blog posts"], Passing: "{ \"config\": { \"default\": false } }\n",
			Refusing: "{ \"config\": { \"MD043\": { \"headings\": [\"# refused by the PR's checker\"] } } }\n", Fake: "LocalDocker"),
		// yamllint (#314): the base's .yamllint.yml judges the PR's YAML. The PR's would pass every file (no rules), or fail to load and
		// print its marker (an extends naming no config).
		["yamllint"] = new("lint-yaml.yml", "yamllint", "Run yamllint",
			$"yamllint -f parsable -c \"$RUNNER_TEMP/base/{YamllintConfig}\" .", Sha("PR_BASE_SHA"),
			[YamllintConfig],
			Good: new([], new() { ["ok.yml"] = "---\na: 1\n" }),
			Bad: new([], new() { ["bad.yml"] = "---\na:   1\n" }),
			Base: Base.EventOrMainsPush, Passing: "---\nrules: {}\n", Refusing: "---\nextends: refused by the PR's checker\n"),
		["Build Solution: central pins"] = new("ci.yml", "build", "Check central package pins", DllRun("check_central_pins"), ShaAndRef(),
			CSharpChecker("check_central_pins", Scripts + "CheckCentralPins.cs"),
			Good: new([]),
			Bad: new([], new() { ["Directory.Packages.props"] = UnreferencedPin }),
			Base: Base.Main, Support: ScriptsBuild, Build: "Build the central package pins check", BuildRun: BuildRun("check_central_pins")),
		["Hook tests: Windows paths"] = new("ci.yml", "hook-tests", "Check every tracked path can be checked out on Windows",
			DllRun("check_windows_paths"), ShaAndRef(),
			CSharpChecker("check_windows_paths", Scripts + "CheckWindowsPaths.cs", "tests/Architecture.Tests/Rules/WindowsPathRule.cs"),
			Good: new([], new() { ["docs/a-page.md"] = "A page.\n" }),
			Bad: new([], new() { ["docs/aux.md"] = "A page.\n" }),
			Base: Base.Main, Support: ScriptsBuild, Build: "Build the Windows path check", BuildRun: BuildRun("check_windows_paths")),
		// #322: Detect Changes' code=false skips Build Solution and Test Suite, and a skipped required check passes. A docs page is docs-only
		// (code=false); a .cs file is code.
		["Detect Changes"] = new("ci.yml", "changes", "Classify changed files", DetectChangesRun, ShaAndRef(),
			CSharpChecker("detect_changes", Scripts + "DetectChanges.cs"),
			Good: new(ClassifierEvent, new() { ["docs/a-page.md"] = "A page.\n" }),
			Bad: new(ClassifierEvent, new() { ["src/A.cs"] = "class A { }\n" }),
			Base: Base.Main, Support: ScriptsBuild, Build: "Build the change detection", BuildRun: BuildRun("detect_changes"), Classifier: true),
		// #322: Discover Test Projects' matrix is what Test Suite runs. The bad PR adds a test project, which must be run.
		["Discover Test Projects"] = new("ci.yml", "discover-tests", "Discover test projects", DiscoverRun, ShaAndRef(),
			CSharpChecker("discover_tests", Scripts + "DiscoverTests.cs"),
			Good: new([], new() { ["docs/a-page.md"] = "A page.\n" }),
			Bad: new([], new() { [AddedTestProject] = TestProject }),
			Base: Base.Main, Support: ScriptsBuild, Build: "Build the test discovery", BuildRun: BuildRun("discover_tests"), Classifier: true),
	};

	// A classifier (Classifier: true) judges a PR by what it writes to GITHUB_OUTPUT, not by its exit code, so the pass-and-fail theories
	// don't fit it: it takes the theories on how the base's copy is taken, built and run (AllCheckNames), and its verdicts have tests of
	// their own (BaseCheckerTests.Classifiers.cs).
	public static TheoryData<string> CheckNames => [.. Checks.Where(check => !check.Value.Classifier).Select(check => check.Key)];

	public static TheoryData<string> AllCheckNames => [.. Checks.Keys];

	public static TheoryData<string> PushedCheckNames => [.. Checks.Where(check => check.Value.Base == Base.EventOrMainsPush).Select(check => check.Key)];

	public static TheoryData<string> MainCheckNames =>
		[.. Checks.Where(check => check.Value.Base == Base.Main && !check.Value.Classifier).Select(check => check.Key)];

	public static TheoryData<string> AllMainCheckNames => [.. Checks.Where(check => check.Value.Base == Base.Main).Select(check => check.Key)];

	static YamlMappingNode Job(Check check)
	{
		var jobs = (YamlMappingNode)((YamlMappingNode)WorkflowFiles.Load(check.Workflow)!).Children[new YamlScalarNode("jobs")];
		return (YamlMappingNode)jobs.Children[new YamlScalarNode(check.Job)];
	}

	static List<YamlMappingNode> StepsOf(YamlMappingNode job) =>
		[.. ((YamlSequenceNode)job.Children[new YamlScalarNode("steps")]).Children.Cast<YamlMappingNode>()];

	static string? Text(YamlMappingNode node, string key) =>
		node.Children.TryGetValue(new YamlScalarNode(key), out var value) && value is YamlScalarNode scalar ? scalar.Value : null;

	static YamlMappingNode? Map(YamlMappingNode node, string key) =>
		node.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value as YamlMappingNode : null;

	// The required step runs the base's copy, with the PR's tree as the root where the checker takes one, and the arguments it took
	// before #256 (a C# checker: built from the base's files in RUNNER_TEMP, and its dll run there). The take step reads the base from
	// the event's pull_request, or from main (its tip, or on a push from main the commit checked out), never from the PR's checkout.
	[Theory]
	[MemberData(nameof(AllCheckNames))]
	public void RequiredStep_RunsTheBasesCopy_NotThePrs(string name)
	{
		var check = Checks[name];
		var run = WorkflowFiles.Step(check.Workflow, check.Job, check.Step).Run;

		Assert.Equal(check.Run, run.Trim());
		if (check.Build is null)
			Assert.Equal(1, Occurrences(run, check.Files[0]));
		else
			Assert.Equal(check.BuildRun, WorkflowFiles.Step(check.Workflow, check.Job, check.Build).Run.Trim());
		Assert.Equal(check.TakeEnv, WorkflowFiles.Step(check.Workflow, check.Job, TakeStep).Env);
	}

	[Theory]
	[MemberData(nameof(AllCheckNames))]
	public void TakeStep_ComesFirst_AndTheCheckoutReadsTheBase(string name)
	{
		var check = Checks[name];
		var steps = StepsOf(Job(check));
		var take = steps.FindIndex(step => Text(step, "name") == TakeStep);
		var run = steps.FindIndex(step => Text(step, "name") == check.Step);
		var checkout = steps.FindIndex(step => (Text(step, "uses") ?? "").StartsWith("actions/checkout@", StringComparison.Ordinal));

		Assert.True(checkout >= 0 && checkout < take && take < run, $"{check.Workflow}'s {check.Job} job checks out, then takes the base's checker, then runs it");
		var with = Map(steps[checkout], "with")!;
		Assert.Equal("0", Text(with, "fetch-depth"));
		Assert.Equal("false", Text(with, "persist-credentials"));
		foreach (var step in check.Steps)
			Assert.Null(Text(steps.Single(each => Text(each, "name") == step), "if"));
	}

	// Nothing the PR controls runs before the check. Before it a job only checks out, takes the base's checker, sets up
	// the SDK the base's global.json pins, builds the base's checker, and runs the steps the check names in Between, none of them the
	// PR's code. A step that ran the PR's code first (markdownlint-cli2 reading the PR's config, whose customRules are JavaScript; an SDK
	// set up from the PR's global.json, or a build in the checkout, which reads the PR's MSBuild files) could put a fake git first on
	// PATH, or write a stub where the take step leaves the checker.
	[Theory]
	[MemberData(nameof(AllCheckNames))]
	public void OnlyTheBasesSteps_RunBeforeTheCheck(string name)
	{
		var check = Checks[name];
		var steps = StepsOf(Job(check));
		var run = steps.FindIndex(step => Text(step, "name") == check.Step);

		Assert.True(run >= 0, $"{check.Workflow}'s {check.Job} job has no \"{check.Step}\" step");
		foreach (var step in steps.Take(run))
		{
			var uses = Text(step, "uses") ?? "";
			var stepName = Text(step, "name");
			var with = Map(step, "with");
			var allowed = uses.Length == 0
				? stepName == TakeStep || stepName == check.Build || (check.Between ?? []).Contains(stepName)
				: uses.StartsWith("actions/checkout@", StringComparison.Ordinal)
					|| (check.Build is not null && uses.StartsWith("actions/setup-dotnet@", StringComparison.Ordinal) && with is not null
						&& Text(with, "global-json-file") == BaseGlobalJson && with.Children.Count == 1);
			Assert.True(allowed, $"{check.Workflow}'s {check.Job} job runs \"{stepName ?? uses}\" before \"{check.Step}\"");
		}
	}

	// The take step runs git by its absolute path, so a git an earlier step put first on PATH (or in GITHUB_PATH)
	// can't hand it a stub to leave as the base's checker, nor (ci.yml's checks, on a push) a commit to read main's checker at.
	[Theory]
	[MemberData(nameof(AllCheckNames))]
	public void TheTakeStep_RunsGitByItsPath_NotAGitOnPath(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files);
		var fake = pr.FakeGit(Passes);

		foreach (var eventName in check.Base == Base.Main ? (string[])["pull_request", "push"] : ["pull_request"])
		{
			var (code, output, runner) = pr.Take(check.Good.Event, pathFirst: fake, eventName: eventName);

			Assert.True(code == 0, $"{eventName}:\n{output}");
			foreach (var file in check.Taken)
				Assert.Equal(pr.Base(file), File.ReadAllText(Path.Join(runner, "base", file)));
		}
	}

	// Q91 S3 / #256 A5 (mutant K3: || true on the step): no step of the job, nor the job, goes on past a failure, so the checker's exit
	// code is the check's. The run tests below fail the same mutants by their behaviour; this names the forms a reader would write.
	[Theory]
	[MemberData(nameof(AllCheckNames))]
	public void NoStep_IgnoresTheChecksExitCode(string name)
	{
		var check = Checks[name];
		var job = Job(check);

		Assert.Null(Text(job, "continue-on-error"));
		Assert.All(StepsOf(job), step => Assert.Null(Text(step, "continue-on-error")));
		foreach (var step in check.Steps)
			Assert.DoesNotMatch(IgnoredExitCode(), WorkflowFiles.Step(check.Workflow, check.Job, step).Run);
	}

	[GeneratedRegex(@"\|\|\s*(true|:|exit\s+0)(?![\w-])|;\s*(true|:)\s*$|set\s+\+(e|o\s+errexit)", RegexOptions.Multiline)]
	private static partial Regex IgnoredExitCode();

	[Theory]
	[InlineData("ok || true")]
	[InlineData("ok || :")]
	[InlineData("ok ||:")]
	[InlineData("ok || : # a comment")]
	[InlineData("ok || exit 0")]
	[InlineData("ok; true")]
	[InlineData("ok; :")]
	[InlineData("set +e")]
	[InlineData("set +o errexit")]
	[InlineData("ok; true\nnext line")]
	[InlineData("ok; :\nnext")]
	[InlineData("set -e\nok || true\nmore")]
	[InlineData("ok; true  ")]
	[InlineData("ok; :  \nnext")]
	[InlineData("ok; true\r\nnext")]
	public void TheIgnoredExitCodeScan_FindsEachForm(string run) => Assert.Matches(IgnoredExitCode(), run);

	[Theory]
	[InlineData("ok || truefalse")]
	[InlineData("ok || exit 1")]
	[InlineData("a::b")]
	[InlineData("ok; true-ish thing")]
	[InlineData("a;\ntrue_thing")]
	public void TheIgnoredExitCodeScan_LeavesTheRestAlone(string run) => Assert.DoesNotMatch(IgnoredExitCode(), run);

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void TheBasesChecker_FailsABadPr(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Bad.Files);

		var (code, output) = pr.Run(check.Bad.Event);

		AssertTheCheckerRefused(check, pr, code, output);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void TheBasesChecker_PassesAGoodPr(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files);

		var (code, output) = pr.Run(check.Good.Event);

		Assert.True(code == 0, output);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void APrThatRewritesTheCheckerToPass_StillFailsWhenItsBad(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, Rewrite(check, check.Bad.Files, Passes));

		var (code, output) = pr.Run(check.Bad.Event);

		AssertTheCheckerRefused(check, pr, code, output);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void APrThatRewritesTheCheckerToRefuse_IsJudgedByTheBase(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, Rewrite(check, check.Good.Files, Refuses));

		var (code, output) = pr.Run(check.Good.Event);

		Assert.True(code == 0, output);
		Assert.DoesNotContain("refused by the PR's checker", output, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(CheckNames))]
	public void APrThatDeletesTheChecker_StillFailsWhenItsBad(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, With(check.Bad.Files, check.Files, null));

		var (code, output) = pr.Run(check.Bad.Event);

		AssertTheCheckerRefused(check, pr, code, output);
	}

	// Malformed input: a base SHA that isn't one. An empty one would make git show read the index (the PR's files), and a ref name or an
	// abbreviation would read whatever it names, so each fails on its shape before git reads anything, even for a PR whose own checker
	// passes everything. The 7- and 39-character prefixes name a real commit git would resolve; the 41-character, padded and
	// newline-ended forms fail on their shape alone. On a PR into main, ci.yml's checks don't fall back to main's tip either.
	[Theory]
	[MemberData(nameof(AllCheckNames))]
	public void AMalformedBaseSha_Fails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, Rewrite(check, check.Good.Files, Passes));

		string[] malformed =
		[
			"", "HEAD", "main", "0123abc", pr.BaseSha.ToUpperInvariant(), pr.BaseSha + "\n" + pr.HeadSha,
			pr.BaseSha[..7], pr.BaseSha[..39], pr.BaseSha + "0", pr.BaseSha + " ", " " + pr.BaseSha, pr.BaseSha + "\n",
		];
		foreach (var sha in malformed)
		{
			var (code, output) = pr.Run(check.Good.Event, baseSha: sha);

			Assert.True(code != 0, $"base SHA \"{sha}\":\n{output}");
			Assert.Contains($"::error::{NotASha}", output, StringComparison.Ordinal);
		}
	}

	// The gate failing to run: a base commit git can't read, or one without the checker, fails the check.
	[Theory]
	[MemberData(nameof(AllCheckNames))]
	public void ABaseTheCheckerCantBeReadFrom_Fails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, Rewrite(check, check.Good.Files, Passes));

		var (code, output) = pr.Run(check.Good.Event, baseSha: new string('0', 40));

		Assert.True(code != 0, output);
		Assert.Contains("::error::Can't read", output, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(AllCheckNames))]
	public void ABaseWithoutTheChecker_Fails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files, baseHasChecker: false);

		var (code, output) = pr.Run(check.Good.Event);

		Assert.True(code != 0, output);
		Assert.Contains("::error::Can't read", output, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(AllCheckNames))]
	public void TheCheckout_IsLeftAsItWasFound(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files);

		var (code, output) = pr.Run(check.Good.Event);

		Assert.True(code == 0, output);
		Assert.Equal("", pr.Git("status", "--porcelain", "--ignored"));
	}

	// ci.yml runs on a PR into any branch, and not again when the PR is retargeted, so a pass there stays on the head
	// when the PR moves to main. Its checks read main's copy (main's tip) on a PR into any other branch, never that branch's, so a branch
	// that weakened the checker can't pass a PR it would fail into main.
	[Theory]
	[MemberData(nameof(MainCheckNames))]
	public void APrIntoAnotherBranch_IsJudgedByMainsChecker(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Bad.Files);
		var release = pr.Branch("release", Rewrite(check, [], Passes));

		var (code, output) = pr.Run(check.Bad.Event, baseSha: release, baseRef: "release");

		AssertTheCheckerRefused(check, pr, code, output);
	}

	// A good PR into another branch passes on main's checker, though that branch's copy refuses everything.
	[Theory]
	[MemberData(nameof(MainCheckNames))]
	public void AGoodPrIntoAnotherBranch_PassesOnMainsChecker(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files);
		var release = pr.Branch("release", Rewrite(check, [], Refuses));

		var (code, output) = pr.Run(check.Good.Event, baseSha: release, baseRef: "release");

		Assert.True(code == 0, output);
		Assert.DoesNotContain("refused by the PR's checker", output, StringComparison.Ordinal);
	}

	// ci.yml's take step reads the event's base commit only when the PR's base is main itself, even when main has moved on since
	// the event and that base is behind main's tip (#256): the event's base is what the PR was opened against. Any other base, one
	// that only looks like main included, reads main's tip. Here main's tip is a commit past the base whose checker refuses.
	[Theory]
	[MemberData(nameof(AllMainCheckNames))]
	public void TheTakeStep_ReadsTheEventsBase_OnAPrIntoMainAlone(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, check.Good.Files);
		var tip = pr.Branch("tip", Rewrite(check, [], Refuses));
		pr.Git("update-ref", "refs/remotes/origin/main", tip);
		var file = check.Files[0];
		var tipFile = pr.Git("show", $"{tip}:{file}");
		Assert.True(tipFile != pr.Base(file), "main's tip must hold another copy of the checker than the base");

		foreach (var baseRef in (string[])["mainline", "main-x", "Main", "main/x", "refs/heads/main", " main", "main ", "main\n", ""])
		{
			var (code, output, runner) = pr.Take(check.Good.Event, pathFirst: null, baseSha: pr.BaseSha, baseRef: baseRef);

			Assert.True(code == 0, $"base \"{baseRef}\":\n{output}");
			Assert.True(tipFile == File.ReadAllText(Path.Join(runner, "base", file)), $"base \"{baseRef}\" took {file} from another commit than main's tip");
		}

		var (mainCode, mainOutput, mainRunner) = pr.Take(check.Good.Event, pathFirst: null, baseSha: pr.BaseSha, baseRef: "main");

		Assert.True(mainCode == 0, mainOutput);
		Assert.True(pr.Base(file) == File.ReadAllText(Path.Join(mainRunner, "base", file)),
			$"a PR into main whose base is behind main's tip took {file} from another commit than the event's base");
	}

	// ci.yml's checks on a push or a dispatch (or any event without a pull_request): main's tip judges, never the commit checked out.
	[Theory]
	[MemberData(nameof(MainCheckNames))]
	public void OnAnyOtherEvent_MainsTipJudges(string name)
	{
		var check = Checks[name];
		foreach (var eventName in (string[])["push", "workflow_dispatch", ""])
		{
			using (var good = new PullRequest(check, check.Good.Files))
			{
				var (code, output) = good.Run(check.Good.Event, eventName: eventName);
				Assert.True(code == 0, $"{eventName}:\n{output}");
			}

			using var bad = new PullRequest(check, Rewrite(check, check.Bad.Files, Passes));
			var (badCode, badOutput) = bad.Run(check.Bad.Event, eventName: eventName);
			AssertTheCheckerRefused(check, bad, badCode, badOutput, $"{eventName}: ");
		}
	}

	// The gate failing to run: with no main's tip to read, ci.yml's checks fail rather than read another commit's checker.
	[Theory]
	[MemberData(nameof(AllMainCheckNames))]
	public void WithoutMainsTip_TheTakeStepFails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, Rewrite(check, check.Bad.Files, Passes));
		var release = pr.Branch("release", Rewrite(check, [], Passes));
		pr.Git("update-ref", "-d", "refs/remotes/origin/main");

		foreach (var (eventName, baseRef) in (ValueTuple<string, string>[])[("pull_request", "release"), ("push", ""), ("workflow_dispatch", "")])
		{
			var (code, output) = pr.Run(check.Bad.Event, baseSha: release, baseRef: baseRef, eventName: eventName);

			Assert.True(code != 0, $"{eventName}:\n{output}");
			Assert.Contains(NoMainTip, output, StringComparison.Ordinal);
		}
	}

	// On a push to main or a dispatch from main there is no PR: the commit checked out is main's, so its own checker judges it.
	[Theory]
	[MemberData(nameof(PushedCheckNames))]
	public void OnAPushOrADispatch_TheCommitCheckedOutJudges(string name)
	{
		var check = Checks[name];
		foreach (var eventName in (string[])["push", "workflow_dispatch"])
		{
			using (var pushed = new PullRequest(check, check.Good.Files))
			{
				var (code, output) = pushed.Run(check.Good.Event, eventName: eventName);
				Assert.True(code == 0, $"{eventName}:\n{output}");
			}

			using var refused = new PullRequest(check, Rewrite(check, check.Good.Files, Refuses));
			var (refusedCode, refusedOutput) = refused.Run(check.Good.Event, eventName: eventName);
			Assert.True(refusedCode != 0, $"{eventName}:\n{refusedOutput}");
			Assert.Contains("refused by the PR's checker", refusedOutput, StringComparison.Ordinal);
		}
	}

	// A dispatch can be started on any branch, a PR's too, and its check run lands on that branch's head: there the commit checked out
	// is the PR's, so the step fails rather than let it judge itself. The push trigger is main's alone; the guard holds it all the same.
	[Theory]
	[MemberData(nameof(PushedCheckNames))]
	public void OnAPushOrADispatchFromAnotherRef_TheTakeStepFails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, Rewrite(check, check.Bad.Files, Passes));

		foreach (var eventName in (string[])["push", "workflow_dispatch"])
		{
			foreach (var gitRef in (string[])["refs/heads/fix/7-a-pr", "refs/heads/main-x", "refs/heads/mainline", "refs/tags/main",
				"refs/pull/7/merge", "main", " refs/heads/main", "refs/heads/main\n", ""])
			{
				var (code, output) = pr.Run(check.Bad.Event, eventName: eventName, gitRef: gitRef);

				Assert.True(code != 0, $"{eventName} on \"{gitRef}\":\n{output}");
				Assert.Contains($"::error::Only main's commit can judge itself, and this {eventName} run is on {gitRef}.", output,
					StringComparison.Ordinal);
			}
		}
	}

	// An event the job wasn't written for has no known base, so it fails rather than guess one: its checkout could be a PR's. A
	// pull_request_target carries the PR, base SHA and all, so only the event's own arm can refuse it.
	[Theory]
	[MemberData(nameof(PushedCheckNames))]
	public void OnAnyOtherEvent_TheTakeStepFails(string name)
	{
		var check = Checks[name];
		using var pr = new PullRequest(check, Rewrite(check, check.Bad.Files, Passes));

		foreach (var eventName in (string[])["pull_request_target", "merge_group", ""])
		{
			var (code, output) = pr.Run(check.Bad.Event, eventName: eventName);

			Assert.True(code != 0, $"event \"{eventName}\":\n{output}");
			Assert.Contains("::error::This job has no base to read the checker from", output, StringComparison.Ordinal);
		}
	}

	// A bad PR fails at the check's own step, where the base's checker judged it, not at the take or build step before it.
	static void AssertTheCheckerRefused(Check check, PullRequest pr, int code, string output, string label = "")
	{
		Assert.True(code != 0, label + output);
		Assert.True(pr.Stopped == check.Step, $"{label}stopped at \"{pr.Stopped}\", not \"{check.Step}\":\n{output}");
	}

	static int Occurrences(string text, string value)
	{
		var count = 0;
		for (var at = text.IndexOf(value, StringComparison.Ordinal); at >= 0; at = text.IndexOf(value, at + 1, StringComparison.Ordinal))
			count++;
		return count;
	}

	static Dictionary<string, string?> With(Dictionary<string, string?>? files, string[] names, string? content)
	{
		var all = new Dictionary<string, string?>(files ?? []);
		foreach (var file in names)
			all[file] = content;
		return all;
	}

	// The PR's files with the check's checker rewritten to pass everything (Passes) or refuse everything (Refuses): a bash checker's
	// files each become the script, and a C# checker's entry file becomes a program that does the same.
	static Dictionary<string, string?> Rewrite(Check check, Dictionary<string, string?>? files, string script)
	{
		if (check.Passing is not null && check.Refusing is not null)
			return With(files, check.Files, script == Passes ? check.Passing : check.Refusing);
		if (check.Build is null)
			return With(files, check.Files, script);
		var all = new Dictionary<string, string?>(files ?? [])
		{
			// PublishAot=false as the real checkers have it, so the build needs no package (ILCompiler) and runs offline.
			[check.Files[0]] = "#:property PublishAot=false\n" + (script == Passes
				? "return 0;\n"
				: "System.Console.WriteLine(\"refused by the PR's checker\");\nreturn 1;\n"),
		};
		return all;
	}

	// Hook tests' docs guard runs the PR's own copy, by Mal's ruling on #313: built in the checkout with the SDK the PR's global.json
	// pins, after the base's Windows path check, and its files left out of the take step. It checks docs against a list the ruleset
	// mirrors and calls no API, so a PR that guts its own copy can only let its docs misstate the list, and main-rules enforces the
	// ruleset either way; the base's copy would fail every PR that changes the list.
	[Fact]
	public void HookTests_DocsGuard_RunsThePrsCopy_AfterTheBasesCheck()
	{
		var steps = StepsOf(Job(Checks["Hook tests: Windows paths"]));
		int Index(string name) => steps.FindIndex(step => Text(step, "name") == name);
		var take = Index(TakeStep);
		var windows = Index("Check every tracked path can be checked out on Windows");
		var setup = Index("Setup .NET");
		var build = Index("Build the required-checks docs guard");
		var check = Index("Check docs/PROCESS.md names the checks main-rules requires");

		Assert.True(take >= 0 && take < windows && windows < setup && setup < build && build < check,
			$"take {take}, Windows path check {windows}, setup {setup}, build {build}, docs guard {check}");
		Assert.Equal("global.json", Text(Map(steps[setup], "with")!, "global-json-file"));
		Assert.Equal("dotnet build .github/scripts/check_required_checks_docs.cs", Text(steps[build], "run")!.Trim());
		Assert.Equal("dotnet run --no-build --file .github/scripts/check_required_checks_docs.cs -- --root .", Text(steps[check], "run")!.Trim());
		var taken = Text(steps[take], "run")!;
		Assert.DoesNotContain("required_checks_docs", taken, StringComparison.OrdinalIgnoreCase);
		Assert.DoesNotContain("RequiredChecks", taken, StringComparison.Ordinal);
	}

	// docs/PROCESS.md's bullet on the base's checker names, in bold, the job of each check this file runs, and no other job but PR size,
	// which read the base's data before #256.
	[Fact]
	public void ProcessDoc_NamesEachJobThatRunsTheBasesCopy()
	{
		const string Title = "- **The base's checker judges the PR**";
		var doc = File.ReadAllText(Repo.Path("docs", "PROCESS.md"));
		var start = doc.IndexOf(Title, StringComparison.Ordinal);
		Assert.True(start >= 0, $"docs/PROCESS.md has no bullet starting {Title}");
		var end = doc.IndexOf("\n- ", start, StringComparison.Ordinal);
		var bullet = doc[(start + Title.Length)..(end < 0 ? doc.Length : end)];

		var named = BoldText().Matches(bullet).Select(match => match.Groups["text"].Value).Order(StringComparer.Ordinal);
		var jobs = Checks.Keys.Select(key => key.Split(':')[0]).Append("PR size").Distinct().Order(StringComparer.Ordinal);

		Assert.Equal(jobs, named);
	}

	[GeneratedRegex(@"\*\*(?<text>[^*]+)\*\*")]
	private static partial Regex BoldText();

	[GeneratedRegex(@"\A\$\{\{\s*(?<path>[\w.]+)\s*\}\}\z")]
	private static partial Regex Expression();

	/// <summary>
	/// A repo whose base commit holds this tree's copy of the check's files, and whose head commit, checked out, is the PR. Its
	/// refs/remotes/origin/main, main's tip as a fetch-depth 0 checkout leaves it, is the base commit.
	/// </summary>
	sealed class PullRequest : IDisposable
	{
		readonly TempFolder scratch = new();
		readonly Dictionary<string, string> git;
		readonly Check check;
		readonly string work;
		int runs;

		public PullRequest(Check check, Dictionary<string, string?>? headFiles, bool baseHasChecker = true)
		{
			this.check = check;
			git = GitEnvironment.Isolated(scratch.Folder("home"));
			work = scratch.Folder("work");
			Git("init", "-q", "-b", "main");
			var baseFiles = new Dictionary<string, string?>(check.BaseFiles ?? []);
			if (baseHasChecker)
			{
				foreach (var file in check.Taken)
					baseFiles[file] = File.ReadAllText(Repo.Path(file));
			}
			Write(baseFiles);
			Commit("base");
			BaseSha = Git("rev-parse", "HEAD").Trim();
			Git("update-ref", "refs/remotes/origin/main", BaseSha);
			Git("checkout", "-q", "-b", "fix/256-pr");
			Write(headFiles ?? []);
			Commit("head");
			HeadSha = Git("rev-parse", "HEAD").Trim();
		}

		public string BaseSha { get; }

		public string HeadSha { get; }

		/// <summary>The checkout: the PR's head, checked out.</summary>
		public string Work => work;

		/// <summary>The step the last run stopped at, or null when every step passed.</summary>
		public string? Stopped { get; private set; }

		public void Dispose() => scratch.Dispose();

		public string Git(params string[] args)
		{
			var done = Processes.Run("git", args, git, workingDirectory: work);
			Assert.True(done.ExitCode == 0, $"git {string.Join(' ', args)} failed: {done.Stderr}");
			return done.Stdout;
		}

		/// <summary>The file's content at the base commit.</summary>
		public string Base(string file) => Git("show", $"{BaseSha}:{file}");

		/// <summary>A branch off the base commit with files on it, its commit's SHA; the PR's head stays checked out.</summary>
		public string Branch(string name, Dictionary<string, string?> files)
		{
			Git("checkout", "-q", "-b", name, BaseSha);
			Write(files);
			Commit(name);
			var sha = Git("rev-parse", "HEAD").Trim();
			Git("checkout", "-q", "fix/256-pr");
			return sha;
		}

		/// <summary>A folder holding a git that ignores its arguments and prints <paramref name="content"/>.</summary>
		public string FakeGit(string content)
		{
			var bin = scratch.Folder("fake-bin");
			var path = Path.Join(bin, "git");
			Executables.Write(path, $"#!/usr/bin/env bash\ncat <<'FAKE'\n{content}FAKE\n");
			return bin;
		}

		void Write(Dictionary<string, string?> files)
		{
			foreach (var (name, content) in files)
			{
				var path = Path.Join(work, name);
				if (content is null)
				{
					File.Delete(path);
					continue;
				}
				Directory.CreateDirectory(Path.GetDirectoryName(path)!);
				File.WriteAllText(path, content);
			}
		}

		void Commit(string message)
		{
			Git("add", "-A");
			Git("commit", "-q", "--allow-empty", "-m", message);
		}

		/// <summary>
		/// Runs the take step, the build step if the check has one, then the check's step, until one fails, for an
		/// <paramref name="eventName"/> event whose fields are <paramref name="fields"/>: its exit code (0 when none did) and all they
		/// printed. A pull_request's (and a pull_request_target's) base is the base commit (or <paramref name="baseSha"/>) on
		/// <paramref name="baseRef"/>; any other event has no pull_request. github.sha is the head commit either way, and github.ref is
		/// <paramref name="gitRef"/>, else the PR's merge ref on a PR event and main's on any other.
		/// </summary>
		public (int Code, string Output) Run(Dictionary<string, string> fields, string? baseSha = null, string eventName = "pull_request",
			string? gitRef = null, string baseRef = "main")
		{
			var (code, output, _) = Steps(check.Steps, fields, baseSha, eventName, gitRef, baseRef, pathFirst: null);
			return (code, output);
		}

		/// <summary>
		/// Runs the take step alone, as <see cref="Run"/> does, with <paramref name="pathFirst"/> (when given) first on PATH: its exit
		/// code, what it printed, and the runner's temp folder it wrote to.
		/// </summary>
		public (int Code, string Output, string Runner) Take(Dictionary<string, string> fields, string? pathFirst,
			string eventName = "pull_request", string? baseSha = null, string baseRef = "main") =>
			Steps([TakeStep], fields, baseSha, eventName, null, baseRef, pathFirst);

		(int Code, string Output, string Runner) Steps(string[] names, Dictionary<string, string> fields, string? baseSha, string eventName,
			string? gitRef, string baseRef, string? pathFirst)
		{
			var pullRequest = eventName is "pull_request" or "pull_request_target";
			var context = new Dictionary<string, string>(StringComparer.Ordinal) { ["github.sha"] = HeadSha, ["github.event_name"] = eventName };
			foreach (var (path, value) in fields)
			{
				if (pullRequest || !path.StartsWith(PullRequestField, StringComparison.Ordinal))
					context[path] = value;
			}
			if (pullRequest)
			{
				context["github.event.pull_request.base.sha"] = baseSha ?? BaseSha;
				context["github.event.pull_request.base.ref"] = baseRef;
			}
			var runner = scratch.Folder($"runner{++runs}");
			File.WriteAllText(Path.Join(runner, GithubOutput), "");
			var output = new StringBuilder();
			foreach (var name in names)
			{
				var step = WorkflowFiles.Step(check.Workflow, check.Job, name);
				Assert.DoesNotContain("${{", step.Run, StringComparison.Ordinal);
				var env = new Dictionary<string, string>(StringComparer.Ordinal)
				{
					["GITHUB_WORKSPACE"] = work,
					["RUNNER_TEMP"] = runner,
					["GITHUB_EVENT_NAME"] = eventName,
					["GITHUB_SHA"] = HeadSha,
					["GITHUB_REF"] = gitRef ?? (pullRequest ? "refs/pull/7/merge" : "refs/heads/main"),
					["GITHUB_OUTPUT"] = Path.Join(runner, GithubOutput),
				};
				// The build and the checker it builds run on the host's SDK, as setup-dotnet's would; TMPDIR keeps their temp files where
				// the test run keeps its own.
				foreach (var variable in (string[])["TMPDIR", "DOTNET_ROOT"])
				{
					if (Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value)
						env[variable] = value;
				}
				var path = Environment.GetEnvironmentVariable("PATH") ?? "";
				if (check.Fake is not null)
					path = Fakes.OnPath(check.Fake, path);
				if (pathFirst is not null || check.Fake is not null)
					env["PATH"] = pathFirst is null ? path : pathFirst + ":" + path;
				foreach (var (variable, value) in step.Env)
					env[variable] = Evaluate(name, variable, value, context, pullRequest);
				var done = global::Workflows.Tests.Support.Steps.RunStep(step with { Env = env }, env, workingDirectory: work,
					deadline: TimeSpan.FromMinutes(3));
				output.Append(done.Stdout).Append(done.Stderr);
				Stopped = done.ExitCode != 0 ? name : null;
				if (done.ExitCode != 0)
					return (done.ExitCode, output.ToString(), runner);
			}
			return (0, output.ToString(), runner);
		}

		const string PullRequestField = "github.event.pull_request.";

		/// <summary>The file a run's steps append their outputs to (GITHUB_OUTPUT), in the runner's temp folder.</summary>
		const string GithubOutput = "github_output";

		/// <summary>
		/// Runs the check's steps as <see cref="Run"/> does: its exit code, what the steps printed, and what they wrote to GITHUB_OUTPUT.
		/// </summary>
		public (int Code, string Output, string Outputs) RunForOutputs(Dictionary<string, string> fields, string eventName = "pull_request",
			string? baseSha = null, string baseRef = "main")
		{
			var (code, output, runner) = Steps(check.Steps, fields, baseSha, eventName, null, baseRef, pathFirst: null);
			return (code, output, File.ReadAllText(Path.Join(runner, GithubOutput)));
		}

		// ${{ field }}: the field's value. On an event with no pull_request its fields are empty, as GitHub does. Any other field the
		// test doesn't give fails it, so a step that reads the wrong field fails. Any other expression fails too: the pins allow none.
		string Evaluate(string step, string variable, string value, Dictionary<string, string> context, bool pullRequest)
		{
			if (!value.Contains("${{", StringComparison.Ordinal))
				return value;
			var match = Expression().Match(value);
			Assert.True(match.Success, $"{check.Workflow}'s \"{step}\" sets {variable} to {value}, an expression this test can't read");
			var path = match.Groups["path"].Value;
			if (context.TryGetValue(path, out var given))
				return given;
			if (!pullRequest && path.StartsWith(PullRequestField, StringComparison.Ordinal))
				return "";
			Assert.Fail($"{check.Workflow}'s \"{step}\" sets {variable} to {value}, which this test doesn't give");
			return "";
		}
	}
}
