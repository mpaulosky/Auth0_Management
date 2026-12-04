using System.Text.RegularExpressions;

using Workflows.Tests.Rules;
using Workflows.Tests.Support;

using YamlDotNet.RepresentationModel;

namespace Workflows.Tests;

// The Checks table is written by hand, so a new required check, or a new step in one, that ran `bash scripts/...` from the checkout
// would pass every test above while the PR rewrote the checker that judges it (#321, pre-push review R11 on #313). This scan reads
// every job a required check names (RequiredChecksRule.RequiredChecks, matched to a workflow job by its name) and finds each line a
// step runs that starts a program a PR can change: a line holding a runner's name (Runner: bash, dotnet, node and the like), a line
// whose command is a path (scripts/x.sh, ./x, "$GITHUB_WORKSPACE/x"), a sourced file, and a local action (uses: ./...). Each line
// found must be one the Checks table gives (a check's Run or BuildRun, which run the base's copy) or one OtherRuns lists, in order, and
// each line listed must be found: a new line fails, and so does a list entry no step runs. A step, a job or a workflow that names a
// shell other than bash fails too, since a shell is a command line of its own.
//
// What the scan can't see, as it reads lines and doesn't parse shell: a program started through a variable that holds its name
// (`"$tool" x`), by a runner the Runner list lacks, by a marketplace action's inputs, or by git itself (a hook, an alias, a filter
// the PR's .gitattributes names), by a file an env names for the shell to read first (BASH_ENV, in an env: or written to GITHUB_ENV),
// by a redirect, a case arm or a VAR=$(a b) before the command, by find -exec, by a tool that takes a script file (awk -f, sed -f,
// jq -f), or in a job's container:.
// A step that only moves a file the PR wrote onto PATH is seen only when a later line runs it by a
// path. A line found in a comment or a string is reported too: list it.
public sealed partial class BaseCheckerTests
{
	// The other lines the required jobs run. Each runs the PR's code on purpose (the build, a script's test suite, the Node tests,
	// the docs guard that Mal's ruling on #313 leaves on the PR's copy), after every check of its job in the table, which
	// OnlyTheBasesSteps_RunBeforeTheCheck holds. PR size is the exception: it takes the base's check-pr-size.sh and runs it in one
	// step, and PrSizeTests pins that step.
	static readonly Dictionary<(string Workflow, string Job, string Step), string[]> OtherRuns = new()
	{
		[("ci.yml", "build", "Restore dependencies")] = ["dotnet restore"],
		[("ci.yml", "build", "Prepare build")] = ["bash .github/ci/prepare.sh build"],
		[("ci.yml", "build", "Build solution")] = ["dotnet build \"$SOLUTION_FILE\" --configuration Release --no-restore -warnaserror"],
		[("ci.yml", "hook-tests", "Build the required-checks docs guard")] = ["dotnet build .github/scripts/check_required_checks_docs.cs"],
		[("ci.yml", "hook-tests", "Check docs/PROCESS.md names the checks main-rules requires")] =
			["dotnet run --no-build --file .github/scripts/check_required_checks_docs.cs -- --root ."],
		[("ci.yml", "hook-tests", "Run pre-push hook tests")] = ["bash .github/hooks/tests/pre-push.test.sh"],
		[("ci.yml", "hook-tests", "Run pre-push step tests")] = ["bash .github/hooks/tests/pre-push.d.test.sh"],
		[("ci.yml", "hook-tests", "Run pre-commit hook tests")] = ["bash .github/hooks/tests/pre-commit.test.sh"],
		[("ci.yml", "hook-tests", "Run the .github/ci script tests")] = ["bash .github/hooks/pre-push.d/10-repo-tests.sh"],
		[("ci.yml", "hook-tests", "Run branch-name script tests")] = ["bash scripts/tests/check-branch-name.test.sh"],
		[("ci.yml", "hook-tests", "Run PR-title script tests")] = ["bash scripts/tests/check-pr-title.test.sh"],
		[("ci.yml", "hook-tests", "Run work-issue script tests")] = ["bash scripts/tests/work-issue.test.sh"],
		[("ci.yml", "hook-tests", "Run git-hooks check script tests")] = ["bash scripts/tests/check-git-hooks.test.sh"],
		[("ci.yml", "hook-tests", "Run edit-time lint hook tests")] = ["bash scripts/tests/lint-edited-file.test.sh"],
		[("ci.yml", "hook-tests", "Run stalled-PR report script tests")] = ["bash scripts/tests/stalled-prs.test.sh"],
		[("ci.yml", "cleanup-tests", "Run cleanup script tests")] = ["bash scripts/tests/cleanup.test.sh"],
		[("ci.yml", "watch-pr-tests", "Run PR watcher script tests")] = ["bash scripts/tests/watch-pr.test.sh"],
		[("ci.yml", "automerge-tests", "Run the Node tests")] = ["node --test .github/scripts/tests/*.test.mjs"],
		// Not a run: the pattern that picks the shell files holds "|^scripts/", which reads as a command that is a path.
		[("lint-actions.yml", "shellcheck", "Run shellcheck")] =
			["mapfile -t files < <(git ls-files | grep -E '\\.sh$|^scripts/[^/.]+$|^\\.github/hooks/((pre|post)-[a-z-]+|(prepare-)?commit-msg)$')"],
		// Not the PR's code: a tool downloaded by its pinned checksum, installed as root, and a trap that removes a temp folder.
		[("ci.yml", "hook-tests", "Install shfmt")] = ["sudo install -m 0755 shfmt /usr/local/bin/shfmt"],
		[("lint-actions.yml", "actionlint", "Install actionlint")] = ["sudo install -m 0755 actionlint /usr/local/bin/actionlint"],
		[("pr-size.yml", "size", "Check the PR's size")] = ["trap 'rm -rf \"$tmp\"' EXIT", "bash \"$tmp/check-pr-size.sh\""],
	};

	// The job each required check names, in RequiredChecksRule.RequiredChecks' order. A job the scan dropped, or a check that moved to
	// another job, fails TheScan_ReadsTheJobOfEveryRequiredCheck.
	static readonly string[] RequiredJobs =
	[
		"ci.yml:branch-name", "ci.yml:build", "ci.yml:cleanup-tests", "ci.yml:hook-tests", "pr-title.yml:title", "ci.yml:watch-pr-tests",
		"ci.yml:report", "lint-actions.yml:actionlint", "lint-markdown.yml:markdownlint", "lint-actions.yml:shellcheck",
		"lint-yaml.yml:yamllint", "lint-actions.yml:zizmor", "ci.yml:automerge-tests", "pr-size.yml:size", "pr-description.yml:description",
	];

	// A program that runs the file or the project it is given, or the command after it (env, sudo, timeout and the like), as a word of
	// its own: not part of a longer word, a path or an option, but also where it is called by its path in a bin folder (/usr/bin/bash).
	[GeneratedRegex(@"(?<![\w.$-])(?<!(?<!bin)/)(?:bash|sh|zsh|dash|ksh|source|node|deno|bun|python[0-9.]*|ruby|perl|pwsh|powershell|dotnet|npx|pnpm|npm|yarn|make|exec|eval|xargs|env|sudo|command|timeout|nohup|nice|trap|uv|uvx|pipx|tsx|go)(?![\w./-])")]
	private static partial Regex Runner();

	// A command that is a path, or a sourced file, where a command starts: at the line's start or after a shell operator or keyword,
	// past any VAR=value before it. The path may start with a quoted piece or a ${{ }} expression ("$GITHUB_WORKSPACE"/x,
	// ${{ github.workspace }}/x) or a $( ) substitution ($(pwd)/x). /usr/bin and /bin hold the runner's own tools, which the take steps run by their paths.
	[GeneratedRegex(@"(?:^|[;&|(!`]|\{\s|\b(?:do|then|else|if|elif|while|until|time)\s)\s*(?:\w+=(?:""[^""]*""|'[^']*'|[^\s""'])*\s+)*(?:\.\s+\S|[""']?(?!/usr/bin/|/bin/)(?:[^\s""'=;|&<>()`]|""[^""/]*""|'[^'/]*'|\$\{\{[^}]*\}\}|\$\([^)]*\))*/)")]
	private static partial Regex PathCommand();

	[GeneratedRegex(@"\s+")]
	private static partial Regex Whitespace();

	/// <summary>A line found, or a problem with a job, at a step of a workflow's job.</summary>
	sealed record Ran(string Workflow, string Job, string Step, string Line);

	/// <summary>The lines of a run that start a program a PR can change, each trimmed, a line continued with \ joined, whitespace as one space.</summary>
	static List<string> RunLines(string? run) =>
		[.. (run ?? "").Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\\\n", " ", StringComparison.Ordinal).Split('\n', '\r')
			.Select(line => Whitespace().Replace(line, " ").Trim())
			.Where(line => Runner().IsMatch(line) || PathCommand().IsMatch(line))];

	/// <summary>The repository's workflows, file name to text.</summary>
	static Dictionary<string, string> Workflows() =>
		Directory.EnumerateFiles(Repo.Path(".github", "workflows"))
			.Where(file => file.EndsWith(".yml", StringComparison.Ordinal) || file.EndsWith(".yaml", StringComparison.Ordinal))
			.ToDictionary(file => Path.GetFileName(file), File.ReadAllText);

	/// <summary>Each required check with the jobs of that name (a job with no name goes by its id), as "file:job".</summary>
	static List<(string Check, string Workflow, string Job, YamlMappingNode Node)> JobsOfRequiredChecks(Dictionary<string, string> workflows)
	{
		List<(string, string, string, YamlMappingNode)> found = [];
		foreach (var check in RequiredChecksRule.RequiredChecks)
		{
			foreach (var (file, text) in workflows.OrderBy(workflow => workflow.Key, StringComparer.Ordinal))
			{
				if (WorkflowFiles.Parse(text) is not YamlMappingNode root || Map(root, "jobs") is not { } jobs)
					continue;
				foreach (var (id, job) in jobs.Children)
				{
					if (job is YamlMappingNode node && (Text(node, "name") ?? ((YamlScalarNode)id).Value) == check)
						found.Add((check, file, ((YamlScalarNode)id).Value!, node));
				}
			}
		}
		return found;
	}

	/// <summary>
	/// What is wrong with the required checks' jobs in these workflows: a check with no job or more than one, a job that calls another
	/// workflow, a step that runs a line neither Checks nor OtherRuns gives for it (or doesn't run one they give), and an entry of
	/// either list that names no step.
	/// </summary>
	static List<string> ScanProblems(Dictionary<string, string> workflows)
	{
		List<string> problems = [];
		var jobs = JobsOfRequiredChecks(workflows);
		foreach (var check in RequiredChecksRule.RequiredChecks)
		{
			var named = jobs.Count(job => job.Check == check);
			if (named != 1)
				problems.Add($"{named} jobs are named \"{check}\"; one must be");
		}
		HashSet<(string, string, string)> seen = [];
		foreach (var (_, workflow, job, node) in jobs)
		{
			foreach (var (where, defaults) in (IEnumerable<(string, YamlMappingNode)>)[("job", node), ("workflow", (YamlMappingNode)WorkflowFiles.Parse(workflows[workflow])!)])
			{
				if (Map(defaults, "defaults") is { } set && Map(set, "run") is { } run && Text(run, "shell") is { } shell && shell != "bash")
					problems.Add($"{workflow}'s {job} job runs under its {where}'s default shell `{shell}`, not bash");
			}
			if (node.Children.ContainsKey(new YamlScalarNode("uses")))
				problems.Add($"{workflow}'s {job} job calls another workflow, which the scan doesn't read");
			var steps = node.Children.TryGetValue(new YamlScalarNode("steps"), out var list) && list is YamlSequenceNode sequence
				? sequence.Children.OfType<YamlMappingNode>().ToList()
				: [];
			for (var index = 0; index < steps.Count; index++)
			{
				var uses = Text(steps[index], "uses") ?? "";
				var step = Text(steps[index], "name") ?? (uses.Length > 0 ? uses : $"#{index + 1}");
				var ran = RunLines(Text(steps[index], "run") ?? "");
				if (uses.StartsWith('.', StringComparison.Ordinal))
					ran.Add($"uses: {uses}");
				if (!seen.Add((workflow, job, step)))
					problems.Add($"{workflow}'s {job} job has two steps named \"{step}\"");
				var listed = Listed(workflow, job, step);
				foreach (var line in ran.Except(listed))
					problems.Add($"{workflow}'s {job} job, step \"{step}\", runs `{line}`, which neither Checks nor OtherRuns lists (#321)");
				foreach (var line in listed.Except(ran))
					problems.Add($"{workflow}'s {job} job, step \"{step}\", doesn't run `{line}`, which Checks or OtherRuns lists");
				if (!ran.SequenceEqual(listed) && !ran.Except(listed).Any() && !listed.Except(ran).Any())
					problems.Add($"{workflow}'s {job} job, step \"{step}\", runs its lines in another order or number than listed");
				if (Text(steps[index], "shell") is { } shell && shell != "bash")
					problems.Add($"{workflow}'s {job} job, step \"{step}\", runs under the shell `{shell}`, not bash");
			}
		}
		// A classifier's job (Detect Changes, Discover Test Projects, #322) is no required check's, so the scan never reads its steps: its
		// take, build and run are pinned by the theories of the Checks table and BaseCheckerTests.Classifiers.cs instead.
		foreach (var (workflow, job, step) in OtherRuns.Keys.Concat(Checks.Values.Where(check => !check.Classifier).SelectMany(TableSteps))
			.Where(key => !seen.Contains(key)))
			problems.Add($"{workflow}'s {job} job has no step \"{step}\", which Checks or OtherRuns lists, in a required check's job");
		return problems;
	}

	static IEnumerable<(string, string, string)> TableSteps(Check check) =>
		((string?[])[check.Step, check.Build]).OfType<string>().Select(step => (check.Workflow, check.Job, step));

	/// <summary>The lines Checks and OtherRuns give for a step: a check's Run at its Step and its BuildRun at its Build, then OtherRuns'.</summary>
	static List<string> Listed(string workflow, string job, string step)
	{
		List<string> lines = [];
		foreach (var check in Checks.Values.Where(check => check.Workflow == workflow && check.Job == job))
		{
			if (check.Step == step)
				lines.AddRange(RunLines(check.Run));
			if (check.Build == step)
				lines.AddRange(RunLines(check.BuildRun!));
		}
		if (OtherRuns.TryGetValue((workflow, job, step), out var other))
			lines.AddRange(other);
		return lines;
	}

	[Fact]
	public void RequiredJobs_RunOnlyTheLinesListed() => Assert.Empty(ScanProblems(Workflows()));

	[Fact]
	public void TheScan_ReadsTheJobOfEveryRequiredCheck() =>
		Assert.Equal(RequiredJobs, JobsOfRequiredChecks(Workflows()).Select(job => $"{job.Workflow}:{job.Job}"));

	// The table's lines run the base's copy and OtherRuns' don't, so a check that runs the base's copy can't be listed outside the
	// table, where no test would run it against a PR that rewrites its checker. A lint check (#314) runs a linter the runner holds,
	// with the base's config, not a script of the base's, so it has no such line: BaseCheckerTests.LintConfig.cs pins it. The lint
	// checks are named here, and only they may set Passing, so a script check can't set it to skip this.
	static readonly string[] LintChecks = ["markdownlint: lint step", "yamllint"];

	[Fact]
	public void OtherRuns_HoldNoRunOfTheBasesCopy_AndEveryTableLineRunsOne()
	{
		Assert.DoesNotContain(OtherRuns.Values.SelectMany(lines => lines), line => line.Contains("RUNNER_TEMP", StringComparison.Ordinal));
		Assert.Equal(LintChecks, Checks.Where(check => check.Value.Passing is not null || check.Value.Refusing is not null)
			.Select(check => check.Key).Order(StringComparer.Ordinal));
		Assert.All(Checks.Where(check => !LintChecks.Contains(check.Key)).Select(check => check.Value), check =>
		{
			Assert.All(RunLines(check.Run), line => Assert.Contains("\"$RUNNER_TEMP/base", line, StringComparison.Ordinal));
			Assert.NotEmpty(RunLines(check.Run));
		});
		Assert.All(OtherRuns.Values, lines => Assert.Equal(lines, lines.SelectMany(RunLines)));
	}

	static Dictionary<string, string> With(string workflow, string old, string replacement)
	{
		var workflows = Workflows();
		Assert.Contains(old, workflows[workflow], StringComparison.Ordinal);
		workflows[workflow] = workflows[workflow].Replace(old, replacement, StringComparison.Ordinal);
		return workflows;
	}

	// #321's first Done-when: a required step that runs the PR's copy of its checker.
	[Fact]
	public void TheScan_FailsARequiredStepThatRunsThePrsCopy()
	{
		var problems = ScanProblems(With("ci.yml", "bash \"$RUNNER_TEMP/base/scripts/check-branch-name.sh\"", "bash scripts/check-branch-name.sh"));

		Assert.Contains(problems, problem => problem.StartsWith(
			"ci.yml's branch-name job, step \"Check the branch name\", runs `bash scripts/check-branch-name.sh --pr", StringComparison.Ordinal));
		Assert.Contains(problems, problem => problem.Contains("doesn't run `bash \"$RUNNER_TEMP/base/scripts/check-branch-name.sh\"", StringComparison.Ordinal));
	}

	[Theory]
	[InlineData("      - name: Run it\n        run: bash scripts/check-pr-title.sh \"$TITLE\"\n", "step \"Run it\", runs `bash scripts/check-pr-title.sh \"$TITLE\"`")]
	[InlineData("      - name: Run it\n        run: |\n          echo ok\n          ./scripts/check-pr-title.sh\n", "step \"Run it\", runs `./scripts/check-pr-title.sh`")]
	[InlineData("      - name: Run it\n        run: \"\\\"$GITHUB_WORKSPACE/scripts/check-pr-title.sh\\\"\"\n", "step \"Run it\", runs `\"$GITHUB_WORKSPACE/scripts/check-pr-title.sh\"`")]
	[InlineData("      - run: dotnet run --file .github/scripts/x.cs\n", "step \"#3\", runs `dotnet run --file .github/scripts/x.cs`")]
	[InlineData("      - uses: ./.github/actions/judge\n", "step \"./.github/actions/judge\", runs `uses: ./.github/actions/judge`")]
	[InlineData("      - name: Run it\n        run: /usr/bin/bash scripts/check-pr-title.sh\n", "step \"Run it\", runs `/usr/bin/bash scripts/check-pr-title.sh`")]
	[InlineData("      - name: Run it\n        run: ${{ github.workspace }}/scripts/check-pr-title.sh\n", "step \"Run it\", runs `${{ github.workspace }}/scripts/check-pr-title.sh`")]
	[InlineData("      - name: Run it\n        run: sudo scripts/check-pr-title.sh\n", "step \"Run it\", runs `sudo scripts/check-pr-title.sh`")]
	public void TheScan_FailsANewStepThatRunsAFileFromTheCheckout(string step, string expected)
	{
		var problems = ScanProblems(With("pr-title.yml", "      - name: Check the PR title\n", step + "      - name: Check the PR title\n"));

		Assert.Single(problems);
		Assert.Contains("pr-title.yml's title job, " + expected, problems[0], StringComparison.Ordinal);
	}

	// A job the Checks table doesn't hold, so the scan is its only guard.
	[Theory]
	[InlineData("bash scripts/check-yaml.sh")]
	[InlineData("/bin/sh scripts/check-yaml.sh")]
	[InlineData("\"$GITHUB_WORKSPACE\"/scripts/check-yaml.sh")]
	[InlineData("timeout 60 scripts/check-yaml.sh")]
	public void TheScan_FailsANewStepInAJobTheTableLacks(string line)
	{
		var problems = ScanProblems(With("lint-yaml.yml", "    steps:\n", $"    steps:\n      - name: Run it\n        run: |\n          {line}\n"));

		Assert.Equal([$"lint-yaml.yml's yamllint job, step \"Run it\", runs `{line}`, which neither Checks nor OtherRuns lists (#321)"], problems);
	}

	[Fact]
	public void TheScan_FailsAListedLineNoStepRuns_AndAListedStepThatIsGone()
	{
		var line = ScanProblems(With("ci.yml", "bash scripts/tests/cleanup.test.sh", "echo skipped"));
		var step = ScanProblems(With("ci.yml", "- name: Run cleanup script tests", "- name: Run the cleanup tests"));

		Assert.Equal(["ci.yml's cleanup-tests job, step \"Run cleanup script tests\", doesn't run `bash scripts/tests/cleanup.test.sh`, which Checks or OtherRuns lists"], line);
		Assert.Contains("ci.yml's cleanup-tests job has no step \"Run cleanup script tests\", which Checks or OtherRuns lists, in a required check's job", step);
		Assert.Contains(step, problem => problem.Contains("step \"Run the cleanup tests\", runs `bash scripts/tests/cleanup.test.sh`", StringComparison.Ordinal));
	}

	[Fact]
	public void TheScan_FailsARequiredCheckWithNoJob_OrTwo_AndAJobThatCallsAWorkflow()
	{
		var none = ScanProblems(With("pr-title.yml", "    name: PR title\n", "    name: A title\n"));
		var two = ScanProblems(With("pr-size.yml", "    name: PR size\n", "    name: PR title\n"));
		var calls = ScanProblems(With("pr-title.yml", "    name: PR title\n", "    name: PR title\n    uses: ./.github/workflows/other.yml\n"));

		Assert.Contains("0 jobs are named \"PR title\"; one must be", none);
		Assert.Contains("2 jobs are named \"PR title\"; one must be", two);
		Assert.Contains("0 jobs are named \"PR size\"; one must be", two);
		Assert.Equal(["pr-title.yml's title job calls another workflow, which the scan doesn't read"], calls);
	}

	[Fact]
	public void TheScan_FailsAListedLineRunTwice_AndTwoStepsOfOneName()
	{
		var twice = ScanProblems(With("ci.yml", "        run: bash scripts/tests/cleanup.test.sh\n",
			"        run: |\n          bash scripts/tests/cleanup.test.sh\n          bash scripts/tests/cleanup.test.sh\n"));
		var named = ScanProblems(With("pr-title.yml", "      - name: Check the PR title\n", "      - name: Check the PR title\n        run: echo ok\n      - name: Check the PR title\n"));

		Assert.Equal(["ci.yml's cleanup-tests job, step \"Run cleanup script tests\", runs its lines in another order or number than listed"], twice);
		Assert.Contains("pr-title.yml's title job has two steps named \"Check the PR title\"", named);
	}

	[Theory]
	[InlineData("      - name: Check the PR title\n", "      - name: Check the PR title\n        shell: bash scripts/x.sh {0}\n",
		"pr-title.yml's title job, step \"Check the PR title\", runs under the shell `bash scripts/x.sh {0}`, not bash")]
	[InlineData("    name: PR title\n", "    name: PR title\n    defaults:\n      run:\n        shell: sh\n", "pr-title.yml's title job runs under its job's default shell `sh`, not bash")]
	[InlineData("\njobs:\n", "\ndefaults:\n  run:\n    shell: python {0}\n\njobs:\n", "pr-title.yml's title job runs under its workflow's default shell `python {0}`, not bash")]
	public void TheScan_FailsAShellOtherThanBash(string old, string replacement, string expected) =>
		Assert.Equal([expected], ScanProblems(With("pr-title.yml", old, replacement)));

	[Fact]
	public void TheScan_PassesAStepThatNamesBash() =>
		Assert.Empty(ScanProblems(With("pr-title.yml", "      - name: Check the PR title\n", "      - name: Check the PR title\n        shell: bash\n")));

	[Theory]
	[InlineData("bash x.sh")]
	[InlineData("sh -c 'x'")]
	[InlineData("if ! bash x.sh; then")]
	[InlineData("FOO=1 dotnet build")]
	[InlineData("node --test a.mjs")]
	[InlineData("python3 a.py")]
	[InlineData("pnpm run check")]
	[InlineData("echo ok | xargs rm")]
	[InlineData("eval \"$command\"")]
	[InlineData("source lib.sh")]
	[InlineData(". lib.sh")]
	[InlineData("true && . ./lib.sh")]
	[InlineData("scripts/x.sh")]
	[InlineData("./x")]
	[InlineData("../x")]
	[InlineData("\"$GITHUB_WORKSPACE/x\" --flag")]
	[InlineData("FOO=\"a b\" scripts/x.sh")]
	[InlineData("ok; scripts/x.sh")]
	[InlineData("if ! scripts/x.sh; then")]
	[InlineData("for f in *; do tools/x \"$f\"; done")]
	[InlineData("out=$(scripts/x.sh)")]
	[InlineData("{ scripts/x.sh; }")]
	[InlineData("/home/runner/work/x.sh")]
	[InlineData("/usr/bin/bash scripts/x.sh")]
	[InlineData("/bin/sh scripts/x.sh")]
	[InlineData("/usr/local/bin/python3 scripts/x.py")]
	[InlineData("/usr/bin/dotnet run --file x.cs")]
	[InlineData("/usr/bin/env scripts/x.sh")]
	[InlineData("cat scripts/x.sh | /bin/sh")]
	[InlineData("${{ github.workspace }}/scripts/x.sh")]
	[InlineData("\"${{ github.workspace }}/scripts/x.sh\"")]
	[InlineData("\"$GITHUB_WORKSPACE\"/scripts/x.sh")]
	[InlineData("'a'/x.sh")]
	[InlineData("out=`scripts/x.sh`")]
	[InlineData("echo \"`scripts/x.sh`\"")]
	[InlineData("\"${GITHUB_WORKSPACE}\"/scripts/x.sh")]
	[InlineData("\"$PWD\"/x")]
	[InlineData("$(pwd)/scripts/x.sh")]
	[InlineData("if scripts/x.sh; then")]
	[InlineData("time scripts/x.sh")]
	[InlineData("ok && then scripts/x.sh")]
	[InlineData("else scripts/x.sh")]
	[InlineData("elif scripts/x.sh; then")]
	[InlineData("while scripts/x.sh; do")]
	[InlineData("until scripts/x.sh; do")]
	[InlineData("npm test")]
	[InlineData("make check")]
	[InlineData("exec x")]
	[InlineData("zsh x")]
	[InlineData("dash x")]
	[InlineData("ksh x")]
	[InlineData("deno run x.ts")]
	[InlineData("bun x.ts")]
	[InlineData("ruby x.rb")]
	[InlineData("perl x.pl")]
	[InlineData("pwsh x.ps1")]
	[InlineData("powershell x.ps1")]
	[InlineData("npx x")]
	[InlineData("yarn test")]
	[InlineData("uvx x")]
	[InlineData("pipx run x")]
	[InlineData("tsx x.ts")]
	[InlineData("sudo scripts/x.sh")]
	[InlineData("env FOO=1 scripts/x.sh")]
	[InlineData("timeout 60 scripts/x.sh")]
	[InlineData("command scripts/x.sh")]
	[InlineData("nohup ./x &")]
	[InlineData("nice x")]
	[InlineData("trap scripts/x.sh EXIT")]
	[InlineData("uv run x.py")]
	[InlineData("go run ./cmd/x")]
	public void RunLines_FindALineThatStartsAProgram(string line) => Assert.Equal([line], RunLines("echo before\n" + line + "\necho after\n"));

	[Theory]
	[InlineData("echo ok")]
	[InlineData("git show \"${BASE_SHA}:${file}\" > \"$RUNNER_TEMP/base/$file\"")]
	[InlineData("if ! /usr/bin/git show \"${BASE_SHA}:${file}\" > \"$RUNNER_TEMP/base/$file\"; then")]
	[InlineData("for file in scripts/check-pr-title.sh; do")]
	[InlineData("mkdir -p \"$(dirname \"$RUNNER_TEMP/base/$file\")\"")]
	[InlineData("grep -qxF .github/ci/check-pr-size.sh <<< \"$listed\"")]
	[InlineData("dotnet-format --check")]
	[InlineData("cat scripts/bash.sh")]
	[InlineData("ls --root .")]
	[InlineData("/bin/mkdir -p x")]
	[InlineData("/usr/bin/git show x")]
	[InlineData("cat a/sh/b")]
	[InlineData("echo \"$GITHUB_ENV\"")]
	[InlineData("ls environment")]
	[InlineData("tmp=$(mktemp -d)")]
	[InlineData("curl -o shfmt \"https://example.com/v${VERSION}/shfmt_v${VERSION}\"")]
	[InlineData("git show \"${BASE_SHA}:.github/ci/check-pr-size.sh\" > \"$tmp/check-pr-size.sh\"")]
	public void RunLines_LeaveTheRestAlone(string line) => Assert.Empty(RunLines(line));

	[Fact]
	public void RunLines_JoinAContinuedLine_AndReadCrLf() =>
		Assert.Equal(["A=1 dotnet build x.cs -o y", "bash z.sh"], RunLines("A=1 \\\n  dotnet build x.cs \\\r\n  -o y\r\nbash z.sh\r\n"));
}
