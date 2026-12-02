using System.Text;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

using YamlDotNet.RepresentationModel;

namespace Workflows.Tests;

// ci.yml's gh-repo job, which judges a PR's tree by its base branch's check_gh_repo.cs (#5). No GitHub: the job's run: steps are read out
// of the YAML and run with Steps.RunStep against throwaway git repos, a bare one as origin, as the workflow runs them. The base checker is
// built with dotnet from the base commit alone, beside the base's global.json, so they need the .NET SDK, and shfmt v3.14 or a later v3,
// on PATH; the job's shfmt install step isn't run here, only checked for its pins. A step's if: can't be evaluated here: the job's run:
// steps have none.
//
// Ported from .github/scripts/tests/test_ci_gh_repo_job.py (#5); docs/migration/pytest-map-check-gh-repo.tsv maps each case. The base
// checker the run tests use is this tree's .github/scripts/check_gh_repo.cs. The last test covers what only the port needs: a base from
// before the port, which has only the retired check_gh_repo.py, passes and says so, and the .py is never run.
//
// Only the run: steps run here. The job's setup-dotnet step (a uses: step, with the job's one if:) is left to the runner: the test's
// PATH has a dotnet that can build the base's global.json pin.
public sealed partial class GhRepoJobTests
{
	const string CheckerPath = ".github/scripts/check_gh_repo.cs";
	const string PythonCheckerPath = ".github/scripts/check_gh_repo.py";
	const string Untold = "gh pr view 1\n";
	const string Told = "export GH_REPO=o/r\ngh pr view 1\n";
	const string Repository = "acme/widget";
	const string InstallShfmt = "Install shfmt";
	const string InstallsShfmt = "sudo install -m 0755 shfmt /usr/local/bin/shfmt";

	// The base checker builds and runs in the step: a cold dotnet build takes a while.
	static readonly TimeSpan StepDeadline = TimeSpan.FromMinutes(5);

	// A checker that accepts every tree, and one that refuses every tree: what a PR's own edit could make of it.
	const string AcceptsEverything = "return 0;\n";
	const string RefusesEverything = "System.Console.WriteLine(\"refused by the head's checker\");\nreturn 1;\n";

	[GeneratedRegex(@"\$\{\{\s*([\w.]+)\s*\}\}")]
	private static partial Regex Expression();

	static YamlMappingNode Workflow() => (YamlMappingNode)WorkflowFiles.Load("ci.yml")!;

	static YamlNode? Child(YamlNode? node, string key) =>
		node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value : null;

	static string? Text(YamlNode? node, string key) => Child(node, key) is YamlScalarNode scalar ? scalar.Value : null;

	static List<YamlMappingNode> StepsOf(YamlNode job) => [.. (Child(job, "steps") as YamlSequenceNode)?.Children.OfType<YamlMappingNode>() ?? []];

	// The one job whose steps mention check_gh_repo.cs.
	static YamlMappingNode TheJob()
	{
		var jobs = ((YamlMappingNode)Child(Workflow(), "jobs")!).Children
			.Where(job => StepsOf(job.Value).Any(step => (Text(step, "run") ?? "").Contains("check_gh_repo.cs", StringComparison.Ordinal)))
			.ToList();
		Assert.True(jobs.Count == 1, $"ci.yml must have exactly one job that runs check_gh_repo.cs, not [{string.Join(", ", jobs.Select(job => job.Key))}]");
		return (YamlMappingNode)jobs[0].Value;
	}

	// Every key and scalar of node, for a search of the whole job.
	static string AllText(YamlNode? node) => node switch
	{
		YamlScalarNode scalar => scalar.Value ?? "",
		YamlSequenceNode list => string.Join('\n', list.Children.Select(AllText)),
		YamlMappingNode map => string.Join('\n', map.Children.Select(pair => AllText(pair.Key) + ": " + AllText(pair.Value))),
		_ => "",
	};

	static string RunText(YamlNode job) => string.Join('\n', StepsOf(job).Select(step => Text(step, "run") ?? ""));

	static YamlMappingNode PullRequestTrigger()
	{
		var on = Child(Workflow(), "on");
		return Child(on, "pull_request") as YamlMappingNode ?? new YamlMappingNode();
	}

	[Fact]
	public void CiYml_GhRepoJob_RunsCheckGhRepoCs() => Assert.NotEmpty(StepsOf(TheJob()));

	[Fact]
	public void GhRepoJob_If_RunsOnPullRequestsOnly() =>
		// ci.yml also runs on push to main and as a called workflow, where there is no base branch.
		Assert.Matches(@"github\.event_name\s*==\s*'pull_request'", Text(TheJob(), "if") ?? "");

	[Fact]
	public void CiYml_PullRequestTrigger_HasNoPathsOrBranchesFilter()
	{
		var trigger = PullRequestTrigger();

		Assert.Null(Child(trigger, "paths-ignore"));
		Assert.Null(Child(trigger, "paths"));
		Assert.Null(Child(trigger, "branches"));
	}

	[Fact]
	public void CiYml_LabelEvents_DontStartIt()
	{
		// A label event would start the build and tests again and report skipped required checks on the head.
		var types = (Child(PullRequestTrigger(), "types") as YamlSequenceNode)?.Children.OfType<YamlScalarNode>().Select(type => type.Value) ?? [];

		Assert.DoesNotContain("labeled", types);
		Assert.DoesNotContain("unlabeled", types);
	}

	[Fact]
	public void GhRepoJob_Checker_ComesFromTheBaseCommit()
	{
		var job = TheJob();
		var text = RunText(job);

		Assert.Matches(@"git show[^\n]*BASE_SHA[^\n]*:\.github/scripts/check_gh_repo\.cs", text);
		Assert.Matches(@"git show[^\n]*BASE_SHA[^\n]*:global\.json", text);
		Assert.Contains("github.event.pull_request.base.sha", AllText(job), StringComparison.Ordinal);
		Assert.DoesNotContain("origin/", text, StringComparison.Ordinal);
		Assert.Contains("mktemp -d", text, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_Checker_IsBuiltAloneAndRunAgainstTheWorkspace()
	{
		var text = RunText(TheJob());

		Assert.Matches(@"dotnet build ""?check_gh_repo\.cs""?", text);
		Assert.Matches(@"dotnet ""?\$\{?\w+\}?/out/check_gh_repo\.dll""? --repo ""?\$\{?GITHUB_WORKSPACE\}?""?", text);
		// Run from the temp folder, not the PR's checkout, so no program the PR holds is found in the cwd (#165's H1).
		Assert.Matches(@"\(cd ""?\$\{?tmp\}?""? && dotnet ""?\$\{?tmp\}?/out/check_gh_repo\.dll""?", text);
		// The PR's own copy of the checker must not be built or run.
		Assert.DoesNotMatch(@"dotnet[^\n]*\s\.?/?\.github/scripts/check_gh_repo\.cs", text);
		Assert.DoesNotMatch(@"python3?[^\n]*\s\.?/?\.github/scripts/check_gh_repo\.py", text);
	}

	[Fact]
	public void GhRepoJob_CheckerBuild_TakesNoPackagesFromTheWorkspace()
	{
		// The workflow's NUGET_PACKAGES is under github.workspace, the PR's checkout: the base's checker is built with a package folder of its
		// own under $tmp, so nothing the PR's tree holds feeds its restore.
		var text = RunText(TheJob());

		Assert.Matches(new Regex(@"\(cd ""?\$\{?tmp\}?""? && [^()]*?\bNUGET_PACKAGES=""?\$\{?tmp\}?/[^\s""]+""?\s[^()]*?dotnet build ""?check_gh_repo\.cs",
			RegexOptions.Singleline), text);
	}

	[Fact]
	public void GhRepoJob_Permissions_HoldNoSecretsAndNoWrite()
	{
		var job = TheJob();
		var permissions = Child(job, "permissions") as YamlMappingNode;

		Assert.DoesNotContain("secrets.", AllText(job), StringComparison.Ordinal);
		Assert.True(permissions is null || permissions.Children.Count == 0
			|| (permissions.Children.Count == 1 && Text(permissions, "contents") == "read"), $"permissions: {AllText(permissions)}");
	}

	[Fact]
	public void GhRepoJob_Checkouts_KeepNoCredentials()
	{
		var checkouts = StepsOf(TheJob()).Where(step => (Text(step, "uses") ?? "").StartsWith("actions/checkout@", StringComparison.Ordinal)).ToList();

		Assert.NotEmpty(checkouts);
		Assert.All(checkouts, step => Assert.Equal("false", Text(Child(step, "with"), "persist-credentials")));
	}

	[Fact]
	public void GhRepoJob_Shfmt_IsPinnedCheckedAndInstalledFirst()
	{
		// The checker reads each script's syntax tree from shfmt.
		var steps = StepsOf(TheJob());
		var names = steps.Select(step => Text(step, "name")).ToList();
		var checker = steps.FindIndex(step => Regex.IsMatch(Text(step, "run") ?? "", @"check_gh_repo\.dll""? --repo"));

		var install = steps[names.IndexOf(InstallShfmt)];

		// Before the checker, a version and the release's SHA-256 pinned, the download checked against it.
		Assert.InRange(names.IndexOf(InstallShfmt), 0, checker - 1);
		Assert.Matches(@"^3\.[0-9]+\.[0-9]+$", Text(Child(install, "env"), "SHFMT_VERSION"));
		Assert.Matches(@"^[0-9a-f]{64}$", Text(Child(install, "env"), "SHFMT_SHA256"));
		Assert.Contains("sha256sum -c -", Text(install, "run"), StringComparison.Ordinal);
		Assert.Contains("github.com/mvdan/sh/releases/download/", Text(install, "run"), StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_Sdk_IsTheBasesPinSetUpBeforeTheChecker()
	{
		// The SDK comes from the base commit's global.json, never the PR's.
		var steps = StepsOf(TheJob());
		var checker = steps.FindIndex(step => Regex.IsMatch(Text(step, "run") ?? "", @"check_gh_repo\.dll""? --repo"));
		var setups = steps.Select((step, index) => (step, index))
			.Where(pair => (Text(pair.step, "uses") ?? "").StartsWith("actions/setup-dotnet@", StringComparison.Ordinal)).ToList();

		var (setup, at) = Assert.Single(setups);
		Assert.InRange(at, 0, checker - 1);
		Assert.Equal("${{ runner.temp }}/base-sdk/global.json", Text(Child(setup, "with"), "global-json-file"));
		Assert.Contains(steps.Take(at), step =>
			Regex.IsMatch(Text(step, "run") ?? "", @"git show ""\$\{BASE_SHA\}:global\.json"" > ""\$RUNNER_TEMP/base-sdk/global\.json"""));
	}

	[Fact]
	public void GhRepoJob_APrsMsBuildFiles_TakeNoPart()
	{
		// Each would fail a build it took part in: an SDK pin no machine has, and props and targets that stop the build.
		const string Stops = "<Project><Target Name=\"StopIt\" BeforeTargets=\"Build;CoreCompile\"><Error Text=\"the PR's MSBuild file ran\" /></Target></Project>\n";
		var (code, output) = RunJob(new()
		{
			["global.json"] = "{ \"sdk\": { \"version\": \"1.0.0\", \"rollForward\": \"disable\" } }\n",
			["Directory.Build.props"] = Stops,
			["Directory.Build.targets"] = Stops,
			[".github/scripts/Directory.Build.props"] = Stops,
			[".github/scripts/Directory.Build.targets"] = Stops,
			["Directory.Packages.props"] = Stops,
			["scripts/new.sh"] = Untold,
		});

		// The base's checker still built and judged the tree.
		Assert.NotEqual(0, code);
		Assert.Contains("scripts/new.sh:1: gh pr view 1", output, StringComparison.Ordinal);
		Assert.DoesNotContain("the PR's MSBuild file ran", output, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_ABaseWithTheCheckerButNoGlobalJson_Fails()
	{
		var baseFiles = Base();
		baseFiles.Remove("global.json");

		var (code, output) = RunJob(new() { ["scripts/new.sh"] = Told }, baseFiles);

		Assert.NotEqual(0, code);
		Assert.Contains("::error::main has .github/scripts/check_gh_repo.cs but no global.json at ", output, StringComparison.Ordinal);
		Assert.DoesNotContain("nothing to check against", output, StringComparison.Ordinal);
	}

	// The base the run tests start from: this tree's checker and global.json, and a told script.
	static Dictionary<string, string?> Base() => new(StringComparer.Ordinal)
	{
		[CheckerPath] = File.ReadAllText(Repo.Path(".github", "scripts", "check_gh_repo.cs")),
		["global.json"] = File.ReadAllText(Repo.Path("global.json")),
		["scripts/ok.sh"] = Told,
	};

	static (int Code, string Output) RunJob(Dictionary<string, string?> head, Dictionary<string, string?>? baseFiles = null, string baseRef = "main")
	{
		using var pr = new PullRequest(baseFiles ?? Base(), head, baseRef: baseRef);
		return pr.Run();
	}

	[Fact]
	public void GhRepoJob_APrWithAnUntoldGhLine_Fails()
	{
		var (code, output) = RunJob(new() { ["scripts/new.sh"] = "echo hi\n" + Untold });

		Assert.NotEqual(0, code);
		Assert.Contains("scripts/new.sh:2: gh pr view 1", output, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_APrThatEditsTheCheckerToAcceptEverything_Fails()
	{
		var (code, output) = RunJob(new() { [CheckerPath] = AcceptsEverything, ["scripts/new.sh"] = Untold });

		Assert.NotEqual(0, code);
		Assert.Contains("scripts/new.sh:1: gh pr view 1", output, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_APrThatDeletesTheCheckerAndAddsAnUntoldLine_Fails()
	{
		var (code, output) = RunJob(new() { [CheckerPath] = null, ["scripts/new.sh"] = Untold });

		Assert.NotEqual(0, code);
		Assert.Contains("scripts/new.sh:1: gh pr view 1", output, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_APrWithOnlyToldGhLines_Passes()
	{
		var (code, output) = RunJob(new() { ["scripts/new.sh"] = Told, [".claude/skills/mine/SKILL.md"] = "`gh pr view 1 --repo o/r`\n" });

		Assert.True(code == 0, output);
	}

	[Fact]
	public void GhRepoJob_APrThatChangesTheChecker_IsJudgedByTheOldOne()
	{
		// The PR's checker would refuse everything, the base's refuses only what it should.
		var (code, output) = RunJob(new() { [CheckerPath] = RefusesEverything, ["scripts/new.sh"] = Told });

		Assert.True(code == 0, output);
		Assert.DoesNotContain("refused by the head's checker", output, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_Checkout_IsLeftAsItWasFound()
	{
		using var pr = new PullRequest(Base(), new() { ["scripts/new.sh"] = Told });

		var (code, output) = pr.Run();
		var status = pr.Git(pr.Work, "status", "--porcelain", "--ignored");

		// The base checker was written and built outside the checkout, not beside the PR's files.
		Assert.True(code == 0, output);
		Assert.Equal("", status);
	}

	[Fact]
	public void GhRepoJob_ABaseBranchOtherThanMain_GivesTheChecker()
	{
		// develop's checker refuses an untold line, and the head branch's own checker accepts it.
		var (code, output) = RunJob(new() { [CheckerPath] = AcceptsEverything, ["scripts/new.sh"] = Untold }, baseRef: "develop");

		Assert.NotEqual(0, code);
		Assert.Contains("scripts/new.sh:1: gh pr view 1", output, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_ALineBreakInAReportedFileName_IsEscaped()
	{
		// A name that would start a workflow command on its own log line.
		var (code, output) = RunJob(new() { ["scripts/x\n::error::spoofed.sh"] = Untold });

		Assert.NotEqual(0, code);
		Assert.Contains("scripts/x\\n::error::spoofed.sh:1: gh pr view 1", output, StringComparison.Ordinal);
		Assert.DoesNotContain(output.Split('\n'), line => line.StartsWith("::", StringComparison.Ordinal));
	}

	[Fact]
	public void GhRepoJob_ACarriageReturnInAReportedLineOrFileName_IsEscaped()
	{
		var (code, output) = RunJob(new() { ["scripts/new.sh"] = "gh pr view 1\r::error::spoofed\n", ["scripts/a\r::error::b.sh"] = Untold });

		Assert.NotEqual(0, code);
		Assert.DoesNotContain("\r", output, StringComparison.Ordinal);
		Assert.DoesNotContain(output.Split('\n'), line => line.StartsWith("::", StringComparison.Ordinal));
		Assert.Contains("scripts/new.sh:1: gh pr view 1\\r::error::spoofed", output, StringComparison.Ordinal);
		Assert.Contains("scripts/a\\r::error::b.sh:1: gh pr view 1", output, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_ACheckerTheBaseChangedAfterTheHeadWasCut_IsIgnored()
	{
		// The base's newer checker would refuse everything.
		using var pr = new PullRequest(Base(), new() { ["scripts/new.sh"] = Told });
		pr.AdvanceBase(new() { [CheckerPath] = RefusesEverything });

		var (code, output) = pr.Run();

		Assert.True(code == 0, output);
	}

	[Fact]
	public void GhRepoJob_ABaseWithNoChecker_PassesAndSaysSo()
	{
		// A base from before the checker was added.
		var head = Base();
		head["scripts/new.sh"] = Untold;

		var (code, output) = RunJob(head, new() { ["README.md"] = "# hi\n" });

		Assert.True(code == 0, output);
		Assert.Contains("main has no .github/scripts/check_gh_repo.cs: nothing to check against.", output, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_ABaseCommitGitCantRead_Fails()
	{
		// base.sha names a commit the checkout doesn't have.
		using var pr = new PullRequest(Base(), new() { ["scripts/new.sh"] = Told });
		pr.BaseSha = new string('1', 40);

		var (code, output) = pr.Run();

		// It fails with an error annotation, and doesn't pass as a base without the checker.
		Assert.NotEqual(0, code);
		Assert.Contains($"::error::can't read the base commit {new string('1', 40)} of main", output, StringComparison.Ordinal);
		Assert.DoesNotContain("nothing to check against", output, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_ABaseWhoseCheckerGitCantRead_Fails()
	{
		// The base's tree names check_gh_repo.cs, but its blob is gone, so the base does have a checker.
		var head = new Dictionary<string, string?> { ["scripts/new.sh"] = Told, [CheckerPath] = Base()[CheckerPath] + "// head\n" };
		using var pr = new PullRequest(Base(), head);
		pr.DeleteObject($"{pr.BaseSha}:{CheckerPath}");

		var (code, output) = pr.Run();

		Assert.NotEqual(0, code);
		Assert.Contains("::error::can't read main's .github/scripts/check_gh_repo.cs at ", output, StringComparison.Ordinal);
		Assert.DoesNotContain("nothing to check against", output, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_ABaseWhoseTreeGitCantRead_Fails()
	{
		// The base commit is there, so cat-file -e passes, but its root tree is gone, so ls-tree fails.
		using var pr = new PullRequest(Base(), new() { ["scripts/new.sh"] = Told });
		pr.DeleteObject($"{pr.BaseSha}^{{tree}}");
		pr.Git(pr.Work, "cat-file", "-e", $"{pr.BaseSha}^{{commit}}");

		var (code, output) = pr.Run();

		Assert.NotEqual(0, code);
		Assert.Contains($"::error::can't read the tree of main's commit {pr.BaseSha}", output, StringComparison.Ordinal);
		Assert.DoesNotContain("nothing to check against", output, StringComparison.Ordinal);
	}

	[Fact]
	public void GhRepoJob_ABaseWithOnlyThePythonChecker_PassesAndSaysSoWithoutRunningIt()
	{
		// A base from before the port: its check_gh_repo.py is retired, and the job never runs it, so the PR passes unjudged and says so.
		// The .py would fail the job, and leave a mark in the workspace, if it ran.
		var baseFiles = new Dictionary<string, string?>
		{
			[PythonCheckerPath] = "import sys\nopen('ran-the-python-checker', 'w').close()\nprint('judged by the base python checker')\nsys.exit(1)\n",
			["global.json"] = File.ReadAllText(Repo.Path("global.json")),
			["scripts/ok.sh"] = Told,
		};
		using var pr = new PullRequest(baseFiles, new() { ["scripts/new.sh"] = Untold });

		var (code, output) = pr.Run();

		Assert.True(code == 0, output);
		Assert.Contains("main has only the retired .github/scripts/check_gh_repo.py, which this job doesn't run: nothing to check against.", output,
			StringComparison.Ordinal);
		Assert.DoesNotContain("judged by the base python checker", output, StringComparison.Ordinal);
		Assert.False(File.Exists(Path.Join(pr.Work, "ran-the-python-checker")), "the job ran the base's check_gh_repo.py");
	}

	// A PR to run the job on: a bare origin with the base branch, and a clone on the PR's head branch, in a temp folder of its own.
	sealed class PullRequest : IDisposable
	{
		readonly TempFolder scratch = new();
		readonly Dictionary<string, string> git;
		readonly string baseRef;
		readonly string headRef;

		public PullRequest(Dictionary<string, string?> baseFiles, Dictionary<string, string?> headFiles, string headRef = "feature/344-x",
			string baseRef = "main")
		{
			this.baseRef = baseRef;
			this.headRef = headRef;
			git = GitEnvironment.Isolated(scratch.Folder("home"));
			var origin = scratch.File("origin.git");
			Work = scratch.Folder("work");
			Git(scratch.Path, "init", "-q", "--bare", "-b", baseRef, origin);
			Git(Work, "init", "-q", "-b", baseRef);
			Write(baseFiles);
			Commit("base");
			Git(Work, "remote", "add", "origin", origin);
			Git(Work, "push", "-q", "origin", baseRef);
			Git(Work, "checkout", "-q", "-b", headRef);
			BaseSha = Git(Work, "rev-parse", "HEAD").Trim();
			Write(headFiles);
			Commit("head");
			HeadSha = Git(Work, "rev-parse", "HEAD").Trim();
		}

		public string Work { get; }

		public string BaseSha { get; set; }

		public string HeadSha { get; }

		public void Dispose() => scratch.Dispose();

		public string Git(string folder, params string[] args)
		{
			var done = Processes.Run("git", ["-c", "protocol.file.allow=always", .. args], git, workingDirectory: folder);
			Assert.True(done.ExitCode == 0, $"git {string.Join(' ', args)} failed: {done.Stderr}");
			return done.Stdout;
		}

		void Write(Dictionary<string, string?> files)
		{
			foreach (var (name, content) in files)
			{
				var path = Path.Join(Work, name);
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
			Git(Work, "add", "-A");
			Git(Work, "commit", "-q", "--allow-empty", "-m", message);
		}

		// Lands a commit on the base branch after the head branch was cut: the PR's base.sha stays where it was.
		public void AdvanceBase(Dictionary<string, string?> files)
		{
			Git(Work, "checkout", "-q", baseRef);
			Write(files);
			Commit("base moves on");
			Git(Work, "push", "-q", "origin", baseRef);
			Git(Work, "checkout", "-q", headRef);
		}

		// Deletes the loose object name names in the clone; the fixture's objects are loose (nothing packs them).
		public void DeleteObject(string name)
		{
			var sha = Git(Work, "rev-parse", name).Trim();
			var path = Path.Join(Work, ".git", "objects", sha[..2], sha[2..]);
			Assert.True(File.Exists(path), $"{name} ({sha}) isn't a loose object, so it can't be deleted");
			File.Delete(path);
		}

		string Substitute(string text) => Expression().Replace(text, match =>
		{
			var values = new Dictionary<string, string>(StringComparer.Ordinal)
			{
				["github.base_ref"] = baseRef,
				["github.head_ref"] = headRef,
				["github.workspace"] = Work,
				["github.event_name"] = "pull_request",
				["github.event.pull_request.base.ref"] = baseRef,
				["github.event.pull_request.base.sha"] = BaseSha,
				["github.event.pull_request.head.ref"] = headRef,
				["github.event.pull_request.head.sha"] = HeadSha,
				["github.repository"] = Repository,
				["github.event.pull_request.head.repo.full_name"] = Repository,
			};
			var name = match.Groups[1].Value;
			Assert.True(values.ContainsKey(name), $"the job uses ${{{{ {name} }}}}, which this test can't give: use one of {string.Join(", ", values.Keys)}");
			return values[name];
		});

		// Runs the job's run: steps in order, but the shfmt install, until one fails: its exit code (0 when none did) and all they printed.
		public (int Code, string Output) Run()
		{
			var runner = scratch.Folder("runner");
			var output = new StringBuilder();
			var skipped = 0;
			foreach (var step in StepsOf(TheJob()))
			{
				if (Text(step, "run") is not { } run)
					continue;
				Assert.True(Child(step, "if") is null, $"the step \"{Text(step, "name")}\" has an if:, which this test can't evaluate");
				// It downloads shfmt and installs it with sudo; the test's PATH has shfmt already (the checker needs it), and
				// GhRepoJob_Shfmt_IsPinnedCheckedAndInstalledFirst checks its pins. Told by what it runs, so a rename can't make the harness run it.
				if (run.Contains(InstallsShfmt, StringComparison.Ordinal))
				{
					skipped++;
					continue;
				}
				var env = new Dictionary<string, string>(StringComparer.Ordinal)
				{
					["GITHUB_WORKSPACE"] = Work,
					["RUNNER_TEMP"] = runner,
					["GITHUB_BASE_REF"] = baseRef,
					["GITHUB_HEAD_REF"] = headRef,
					["GITHUB_EVENT_NAME"] = "pull_request",
					["GITHUB_OUTPUT"] = scratch.File("out"),
					["GITHUB_STEP_SUMMARY"] = scratch.File("summary"),
					["GITHUB_ENV"] = scratch.File("env"),
				};
				if (Child(step, "env") is YamlMappingNode stepEnv)
				{
					foreach (var (name, value) in stepEnv.Children)
						env[((YamlScalarNode)name).Value!] = Substitute(((YamlScalarNode)value).Value ?? "");
				}
				var stepToRun = new WorkflowStep("ci.yml", Text(step, "id"), Text(step, "name"), Substitute(run), env);
				var done = Steps.RunStep(stepToRun, env, workingDirectory: Work, deadline: StepDeadline);
				output.Append(done.Stdout).Append(done.Stderr);
				if (done.ExitCode != 0)
					return (done.ExitCode, output.ToString());
			}
			Assert.True(skipped == 1, $"the harness skipped {skipped} steps, not the one shfmt install");
			return (0, output.ToString());
		}
	}
}
