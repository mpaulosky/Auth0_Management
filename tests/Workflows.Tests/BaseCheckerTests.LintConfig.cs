using System.Text.RegularExpressions;

using Workflows.Tests.Support;

using YamlDotNet.RepresentationModel;

namespace Workflows.Tests;

// #314: a lint config is a checker too. markdownlint's lint step and yamllint read the base's config (their entries in Checks run every
// test the other checks do), and actionlint, zizmor and shellcheck read a config written outside the checkout, so a PR that adds or
// changes a lint config is judged by main's config until it merges. The tests here hold the rest:
//
// - No config a linter finds in the tree is read: markdownlint-cli2 reads every .markdownlint* and .markdownlint-cli2.* in the folder it
//   runs in and in each folder it lints, whatever --config names, so the step lints a copy of the PR's Markdown files alone, beside
//   the base's config, in a container that sees nothing else. yamllint -c, actionlint -config-file, zizmor --config and shellcheck --norc
//   each read the file named, or none, and nothing in the tree.
// - Each lint step fails when its linter does. GitHub runs a run: step with bash -e and no pipefail, so a linter piped into another
//   command, or followed by || true, would pass whatever it found; the steps run here with pipefail off, as GitHub's do.
//
// The containers run on the host: the LocalDocker fake runs the image's tool in the folder the step mounts, with the arguments the step
// gives it. The FailingLinters fakes print "the linter failed" and exit 1.
public sealed partial class BaseCheckerTests
{
	// Lint Markdown's markdownlint step lints a copy of the PR's Markdown, with the base's config at its root (#314).
	const string StageMarkdown =
		"mkdir \"$RUNNER_TEMP/markdown\"\n" +
		"cd \"$GITHUB_WORKSPACE\"\n" +
		"/usr/bin/git ls-files -s -z -- '*.md' > \"$RUNNER_TEMP/markdown-index\"\n" +
		": > \"$RUNNER_TEMP/markdown-files\"\n" +
		"while IFS= read -r -d '' entry; do\n" +
		"  if [[ \"$entry\" != 100* ]]; then\n" +
		"    echo \"::error::A tracked Markdown file is a symlink or a submodule, which the copy won't follow. git ls-files -s -- '*.md' lists it.\"\n" +
		"    exit 1\n" +
		"  fi\n" +
		"  printf '%s\\0' \"${entry#*$'\\t'}\" >> \"$RUNNER_TEMP/markdown-files\"\n" +
		"done < \"$RUNNER_TEMP/markdown-index\"\n" +
		"/usr/bin/git checkout-index -z --stdin --prefix=\"$RUNNER_TEMP/markdown/\" < \"$RUNNER_TEMP/markdown-files\"\n" +
		"cp \"$RUNNER_TEMP/base/.markdownlint-cli2.jsonc\" \"$RUNNER_TEMP/markdown/.markdownlint-cli2.jsonc\"";

	// markdownlint-cli2 0.24.2, the version package.json pins, the image's digest pinned as the shellcheck job pins its own.
	const string MarkdownlintImage = "davidanson/markdownlint-cli2@sha256:c768e94d8bb161c449bde28f60656929ca1f02c3010a405f65c9cac71563a889";

	const string MarkdownlintRun =
		"docker run --rm --network none --cap-drop ALL --security-opt no-new-privileges --read-only \\\n" +
		"  -v \"$RUNNER_TEMP/markdown:/workdir:ro\" -w /workdir \\\n" +
		"  " + MarkdownlintImage + " `# v0.24.2` \\\n" +
		"  \"**/*.md\"";

	const string LinterFailed = "the linter failed";

	// A PR that turns every rule off in each config markdownlint-cli2 would find, at the root and in the folder of the page it breaks,
	// a .cjs config (JavaScript) among them, is still judged by the base's config.
	[Fact]
	public void MarkdownlintLintStep_ReadsNoConfigInThePrsTree()
	{
		var check = Checks["markdownlint: lint step"];
		const string Off = "{ \"default\": false }\n";
		var files = new Dictionary<string, string?>(check.Bad.Files!)
		{
			[MarkdownlintConfig] = check.Passing,
			[".markdownlint.json"] = Off,
			[".markdownlint.yaml"] = "default: false\n",
			["docs/.markdownlint-cli2.jsonc"] = check.Passing,
			["docs/.markdownlint-cli2.cjs"] = "module.exports = { config: { default: false } };\n",
			["docs/.markdownlint.jsonc"] = Off,
		};
		using var pr = new PullRequest(check, files);

		var (code, output) = pr.Run(check.Bad.Event);

		AssertTheCheckerRefused(check, pr, code, output);
		Assert.Contains("MD009", output, StringComparison.Ordinal);
	}

	public static TheoryData<string> PageNames => ["README.md", "-x.md", "docs/-y.md", "docs/a b.md", "docs/\u00e9.md"];

	// The copy holds every tracked page, whatever its name: one that starts with a dash, or holds a space or a non-ASCII letter, is
	// linted like any other, and a bad one fails. (A name holding a newline is staged too, but markdownlint-cli2 0.24.2 reports nothing
	// on it when the config has ignores, as the base's does, so no case here claims it.)
	[Theory]
	[MemberData(nameof(PageNames))]
	public void MarkdownlintLintStep_LintsAPageWhateverItsName(string name)
	{
		var check = Checks["markdownlint: lint step"];

		using (var good = new PullRequest(check, new() { [name] = check.Good.Files!["docs/a-page.md"] }))
		{
			var (code, output) = good.Run(check.Good.Event);
			Assert.True(code == 0, $"a good {name} failed at {good.Stopped}:\n{output}");
		}

		using var bad = new PullRequest(check, new() { [name] = check.Bad.Files!["docs/a-page.md"] });
		var (badCode, badOutput) = bad.Run(check.Bad.Event);
		Assert.True(badCode != 0 && bad.Stopped == check.Step, $"a bad {name} stopped at {bad.Stopped}:\n{badOutput}");
		Assert.Contains("MD009", badOutput, StringComparison.Ordinal);
	}

	// A tracked page that's a symlink could point the linter at a file outside the PR's Markdown, or at nothing; the copy refuses it.
	[Fact]
	public void MarkdownlintLintStep_RefusesATrackedSymlink()
	{
		var check = Checks["markdownlint: lint step"];
		using var pr = new PullRequest(check, check.Good.Files);
		File.CreateSymbolicLink(Path.Join(pr.Work, "docs", "link.md"), "../outside.txt");
		pr.Git("add", "-A");
		pr.Git("commit", "-q", "-m", "a symlink");

		var (code, output) = pr.Run(check.Good.Event);

		Assert.True(code != 0 && pr.Stopped == check.Build, $"a symlinked page stopped at {pr.Stopped}:\n{output}");
		Assert.Contains("::error::", output, StringComparison.Ordinal);
	}

	// yamllint reads .yamllint, .yamllint.yaml or .yamllint.yml from the folder it runs in when -c names none; the step names the base's.
	[Fact]
	public void Yamllint_ReadsNoConfigInThePrsTree()
	{
		RequiredTools.Require("yamllint");
		var check = Checks["yamllint"];
		var files = new Dictionary<string, string?>(check.Bad.Files!)
		{
			[".yamllint"] = check.Passing,
			[".yamllint.yaml"] = check.Passing,
			[YamllintConfig] = check.Passing,
		};
		using var pr = new PullRequest(check, files);

		var (code, output) = pr.Run(check.Bad.Event);

		AssertTheCheckerRefused(check, pr, code, output);
		Assert.Contains("bad.yml", output, StringComparison.Ordinal);
	}

	// shellcheck reads a .shellcheckrc in the folder of each script and the ones above it; --norc reads none, so a PR's disable=all
	// doesn't pass a script that breaks a rule.
	[Fact]
	public void Shellcheck_ReadsNoRcFileInThePrsTree()
	{
		RequiredTools.Require("shellcheck");
		using var scratch = new TempFolder();
		var work = LintRepo(scratch, new()
		{
			[".shellcheckrc"] = "disable=all\n",
			["scripts/sub/.shellcheckrc"] = "disable=all\n",
			["scripts/sub/unquoted.sh"] = "#!/usr/bin/env bash\necho $1\n",
		});
		var step = WorkflowFiles.Step("lint-actions.yml", "shellcheck", "Run shellcheck");

		var done = RunLintStep(step, work, scratch.Folder("runner"), Fakes.OnPath("LocalDocker"));

		Assert.True(done.ExitCode != 0, done.Stdout + done.Stderr);
		Assert.Contains("SC2086", done.Stdout + done.Stderr, StringComparison.Ordinal);
	}

	// A tracked file whose name starts with a dash is a file to lint, not an option: without -- before the names, shellcheck reads
	// -VP.sh as -V (print the version, exit 0) and -P .sh, and passes having linted nothing.
	[Fact]
	public void Shellcheck_LintsEveryFile_WhenATrackedNameStartsWithADash()
	{
		RequiredTools.Require("shellcheck");
		using var scratch = new TempFolder();
		var work = LintRepo(scratch, new()
		{
			["-VP.sh"] = "#!/usr/bin/env bash\necho $1\n",
			["scripts/unquoted.sh"] = "#!/usr/bin/env bash\necho $2\n",
		});
		var step = WorkflowFiles.Step("lint-actions.yml", "shellcheck", "Run shellcheck");

		var done = RunLintStep(step, work, scratch.Folder("runner"), Fakes.OnPath("LocalDocker"));

		Assert.True(done.ExitCode != 0, done.Stdout + done.Stderr);
		Assert.Contains("In -VP.sh line 2:", done.Stdout + done.Stderr, StringComparison.Ordinal);
		Assert.Contains("In scripts/unquoted.sh line 2:", done.Stdout + done.Stderr, StringComparison.Ordinal);
	}

	// actionlint reads .github/actionlint.yaml (or .yml) from the repo unless -config-file names another; the step names an empty one
	// it writes in RUNNER_TEMP, so the PR's (which could ignore every error, or declare any runner label) is never read.
	[Fact]
	public void Actionlint_ReadsAnEmptyConfigOutsideTheCheckout()
	{
		RequiredTools.Require("shellcheck");
		using var scratch = new TempFolder();
		var work = LintRepo(scratch, new()
		{
			[".github/actionlint.yaml"] = "paths:\n  .github/workflows/**/*.yml:\n    ignore:\n      - '.*'\n",
			[".github/actionlint.yml"] = "self-hosted-runner:\n  labels:\n    - any-label\n",
		});
		var runner = scratch.Folder("runner");
		var step = WorkflowFiles.Step("lint-actions.yml", "actionlint", "Run actionlint");

		var done = RunLintStep(step, work, runner, Fakes.OnPath("ConfigReportingActionlint"));

		Assert.True(done.ExitCode == 0, done.Stdout + done.Stderr);
		var read = ActionlintConfig().Match(done.Stdout);
		Assert.True(read.Success, $"actionlint read no config of the step's own:\n{done.Stdout}{done.Stderr}");
		Assert.StartsWith(runner + Path.DirectorySeparatorChar, read.Groups["path"].Value, StringComparison.Ordinal);
		Assert.Equal("0", read.Groups["bytes"].Value);
	}

	[GeneratedRegex(@"^actionlint config: (?<path>.+) \((?<bytes>\d+) bytes\)$", RegexOptions.Multiline)]
	private static partial Regex ActionlintConfig();

	// zizmor reads zizmor.yml or .github/zizmor.yml from the repo unless --config names another (which turns that discovery off); the
	// job writes one with no rule changed in RUNNER_TEMP before zizmor-action runs, and the action passes it as --config.
	[Fact]
	public void Zizmor_ReadsTheConfigTheJobWrites()
	{
		const string Config = "${{ runner.temp }}/zizmor.yml";
		var steps = StepsOf(Job("lint-actions.yml", "zizmor"));
		int Index(string name) => steps.FindIndex(step => Text(step, "name") == name);
		var write = Index("Write zizmor's config");
		var run = Index("Run zizmor");

		Assert.True(write >= 0 && write < run, $"the zizmor job writes its config ({write}) before it runs zizmor ({run})");
		var with = Map(steps[run], "with")!;
		Assert.Equal(Config, Text(with, "config"));
		Assert.StartsWith("zizmorcore/zizmor-action@", Text(steps[run], "uses"), StringComparison.Ordinal);

		using var scratch = new TempFolder();
		var runner = scratch.Folder("runner");
		var done = RunLintStep(WorkflowFiles.Step("lint-actions.yml", "zizmor", "Write zizmor's config"), scratch.Folder("work"), runner,
			Environment.GetEnvironmentVariable("PATH") ?? "");

		Assert.True(done.ExitCode == 0, done.Stdout + done.Stderr);
		Assert.Equal("rules: {}\n", File.ReadAllText(Path.Join(runner, "zizmor.yml")));
	}

	// zizmor-action exits with zizmor's code: its findings fail the job only with advanced-security off (on, they're uploaded to code
	// scanning instead), and fail-on-no-inputs false would pass a run that audited nothing.
	[Fact]
	public void Zizmor_FailsTheJobOnAFinding()
	{
		var with = Map(StepsOf(Job("lint-actions.yml", "zizmor")).Single(step => Text(step, "name") == "Run zizmor"), "with")!;

		Assert.Equal("false", Text(with, "advanced-security"));
		Assert.Equal("medium", Text(with, "min-severity"));
		Assert.Null(Text(with, "fail-on-no-inputs"));
	}

	// zizmor's default collection honours .gitignore, which a PR writes: a line naming a tracked workflow would hide it from the audit
	// while GitHub still runs it. collect: all (--collect=all) walks every file. The step's text is all this pins: no test runs zizmor.
	[Fact]
	public void Zizmor_CollectsEveryInput_WhateverGitignoreNames()
	{
		var with = Map(StepsOf(Job("lint-actions.yml", "zizmor")).Single(step => Text(step, "name") == "Run zizmor"), "with")!;

		Assert.Equal("all", Text(with, "collect"));
	}

	public static TheoryData<string, string, string> LintSteps => new()
	{
		{ "lint-markdown.yml", "markdownlint", "Run markdownlint" },
		{ "lint-yaml.yml", "yamllint", "Run yamllint" },
		{ "lint-actions.yml", "actionlint", "Run actionlint" },
		{ "lint-actions.yml", "shellcheck", "Run shellcheck" },
	};

	// A lint step fails when its linter does, run as GitHub runs it: bash -e, no pipefail.
	[Theory]
	[MemberData(nameof(LintSteps))]
	public void ALintStep_FailsWhenItsLinterDoes(string workflow, string job, string name)
	{
		using var scratch = new TempFolder();
		var work = LintRepo(scratch, new() { ["scripts/a.sh"] = "#!/usr/bin/env bash\necho a\n", ["a.md"] = "# A\n", ["a.yml"] = "---\na: 1\n" });
		var runner = scratch.Folder("runner");
		Directory.CreateDirectory(Path.Join(runner, "markdown"));
		var step = WorkflowFiles.Step(workflow, job, name);

		var done = RunLintStep(step with { Run = "set +o pipefail\n" + step.Run }, work, runner, Fakes.OnPath("FailingLinters"));

		Assert.True(done.ExitCode != 0, $"{workflow}'s \"{name}\" passed though its linter failed:\n{done.Stdout}{done.Stderr}");
		Assert.Contains(LinterFailed, done.Stdout + done.Stderr, StringComparison.Ordinal);
	}

	public static TheoryData<string, string> LintJobs => new()
	{
		{ "lint-markdown.yml", "markdownlint" },
		{ "lint-yaml.yml", "yamllint" },
		{ "lint-actions.yml", "actionlint" },
		{ "lint-actions.yml", "zizmor" },
		{ "lint-actions.yml", "shellcheck" },
	};

	// No lint job, nor any of its steps, goes on past a failure, and no run ignores an exit code in a form a reader would write.
	[Theory]
	[MemberData(nameof(LintJobs))]
	public void NoLintJob_IgnoresItsLintersExitCode(string workflow, string job)
	{
		var node = Job(workflow, job);

		Assert.Null(Text(node, "continue-on-error"));
		Assert.Null(Text(node, "if"));
		foreach (var step in StepsOf(node))
		{
			Assert.Null(Text(step, "continue-on-error"));
			Assert.Null(Text(step, "if"));
			Assert.DoesNotMatch(IgnoredExitCode(), Text(step, "run") ?? "");
		}
	}

	static YamlMappingNode Job(string workflow, string job)
	{
		var jobs = (YamlMappingNode)((YamlMappingNode)WorkflowFiles.Load(workflow)!).Children[new YamlScalarNode("jobs")];
		return (YamlMappingNode)jobs.Children[new YamlScalarNode(job)];
	}

	// A git repo holding files, committed, as a checkout leaves it.
	static string LintRepo(TempFolder scratch, Dictionary<string, string> files)
	{
		var work = scratch.Folder("work");
		var git = GitEnvironment.Isolated(scratch.Folder("home"));
		foreach (var (name, content) in files)
		{
			var path = Path.Join(work, name);
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(path, content);
		}
		foreach (var args in (string[][])[["init", "-q", "-b", "main"], ["add", "-A"], ["commit", "-q", "-m", "files"]])
		{
			var done = Processes.Run("git", args, git, workingDirectory: work);
			Assert.True(done.ExitCode == 0, $"git {string.Join(' ', args)} failed: {done.Stderr}");
		}
		return work;
	}

	static ProcessResult RunLintStep(WorkflowStep step, string work, string runner, string path)
	{
		var env = new Dictionary<string, string>(StringComparer.Ordinal)
		{
			["GITHUB_WORKSPACE"] = work,
			["RUNNER_TEMP"] = runner,
			["PATH"] = path,
		};
		return global::Workflows.Tests.Support.Steps.RunStep(step with { Env = env }, env, workingDirectory: work, deadline: TimeSpan.FromMinutes(2));
	}
}
