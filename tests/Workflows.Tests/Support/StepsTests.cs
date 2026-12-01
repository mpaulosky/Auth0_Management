namespace Workflows.Tests.Support;

// RunStep runs a step as the workflow does: a whole block with bash -e -o pipefail -c, a lone Python heredoc with python3 -I -. It
// runs outside the checkout, in a temp folder of its own with a temp HOME, git's hooks off, no remote transport for git and every proxy
// pointed at a closed port. The test host's environment isn't inherited. (A child running as the same user could still read it from
// /proc, so this keeps mistakes out; it isn't a sandbox.)
public class StepsTests
{
	static WorkflowStep Step(string run) => new("test.yml", "test", "Test step", run, new Dictionary<string, string>());

	static readonly Dictionary<string, string> NoEnv = [];

	static bool IsUnder(string path, string folder) =>
		path == folder || path.StartsWith(folder.TrimEnd('/') + "/", StringComparison.Ordinal);

	[Fact]
	public void RunStep_BashBlock_StopsAtTheFirstFailingCommand()
	{
		var result = Steps.RunStep(Step("false\necho after\n"), NoEnv);

		Assert.NotEqual(0, result.ExitCode);
		Assert.DoesNotContain("after", result.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void RunStep_BashBlock_FailsAPipelineWhoseFirstCommandFails()
	{
		var result = Steps.RunStep(Step("false | cat\necho after\n"), NoEnv);

		Assert.NotEqual(0, result.ExitCode);
		Assert.DoesNotContain("after", result.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void RunStep_BashBlock_ReadsStdinAndTheTestsEnv()
	{
		var result = Steps.RunStep(Step("read -r line\necho \"$line $GREETING\"\n"), new Dictionary<string, string> { ["GREETING"] = "world" }, "hello\n");

		Assert.Equal(0, result.ExitCode);
		Assert.Equal("hello world\n", result.Stdout);
	}

	[Fact]
	public void RunStep_TheTestHostsEnvironment_IsNotInherited()
	{
		Environment.SetEnvironmentVariable("WORKFLOWS_TESTS_NOT_INHERITED", "leaked");

		var result = Steps.RunStep(Step("echo \"${WORKFLOWS_TESTS_NOT_INHERITED:-unset}\"\necho \"$HOME\"\n"), NoEnv);

		var lines = result.Stdout.Split('\n');
		Assert.Equal("unset", lines[0]);
		Assert.NotEqual(Environment.GetEnvironmentVariable("HOME"), lines[1]);
	}

	[Fact]
	public void RunStep_ByDefault_HasATempHomeAndConfig()
	{
		var run = "for d in \"$HOME\" \"$XDG_CONFIG_HOME\" \"$GH_CONFIG_DIR\"; do [ -d \"$d\" ] && echo \"$d\"; done\necho \"prompt=$GIT_TERMINAL_PROMPT\"\n";

		var result = Steps.RunStep(Step(run), NoEnv);

		var lines = result.Stdout.TrimEnd('\n').Split('\n');
		Assert.Equal(4, lines.Length);
		Assert.All(lines[..3], folder =>
		{
			Assert.False(IsUnder(folder, Repo.Root), $"{folder} is in the checkout");
			Assert.True(IsUnder(folder, lines[0]), $"{folder} isn't under HOME, {lines[0]}");
		});
		Assert.Contains("workflows-tests-", lines[0], StringComparison.Ordinal);
		Assert.Equal("prompt=0", lines[3]);
	}

	[Fact]
	public void RunStep_NoWorkingDirectory_RunsOutsideTheRepo()
	{
		var result = Steps.RunStep(Step("pwd -P\nif git rev-parse --show-toplevel > /dev/null 2>&1; then echo in-repo; else echo no-repo; fi\n"), NoEnv);

		var lines = result.Stdout.TrimEnd('\n').Split('\n');
		Assert.False(IsUnder(lines[0], Repo.Root), $"it ran in {lines[0]}, in the checkout");
		Assert.Equal("no-repo", lines[1]);
	}

	[Fact]
	public void RunStep_AWorkingDirectoryInTheRepo_IsRejected() =>
		Assert.Throws<ArgumentException>(() => Steps.RunStep(Step("true\n"), NoEnv, workingDirectory: Repo.Root));

	[Fact]
	public void RunStep_AWorkingDirectoryThatLinksIntoTheRepo_IsRejected()
	{
		using var folder = new TempFolder();
		var link = folder.File("checkout");
		Directory.CreateSymbolicLink(link, Repo.Root);

		Assert.Throws<ArgumentException>(() => Steps.RunStep(Step("true\n"), NoEnv, workingDirectory: link));
	}

	[Fact]
	public void RunStep_AWorkingDirectoryUnderARepo_DoesNotFindIt()
	{
		using var folder = new TempFolder();
		var repo = folder.Folder("repo");
		Assert.Equal(0, Processes.Run("git", ["init", "-q"], GitEnvironment.Isolated(folder.Folder("home")), workingDirectory: repo).ExitCode);
		var child = folder.Folder("repo/child");

		var result = Steps.RunStep(Step("git rev-parse --show-toplevel\n"), NoEnv, workingDirectory: child);

		Assert.NotEqual(0, result.ExitCode);
	}

	// A link outside the repository to a folder under it: the ceiling is set from where the link leads, so git, which works from the
	// physical directory, still stops before the repository.
	[Fact]
	public void RunStep_AWorkingDirectoryLinkedToAFolderUnderARepo_DoesNotFindIt()
	{
		using var folder = new TempFolder();
		var repo = folder.Folder("outer/repo");
		Assert.Equal(0, Processes.Run("git", ["init", "-q"], GitEnvironment.Isolated(folder.Folder("home")), workingDirectory: repo).ExitCode);
		var child = folder.Folder("outer/repo/child");
		var alias = folder.File("alias");
		Directory.CreateSymbolicLink(alias, child);

		var result = Steps.RunStep(Step("git rev-parse --show-toplevel\n"), NoEnv, workingDirectory: alias);

		Assert.True(result.ExitCode != 0, $"git found {result.Stdout.TrimEnd('\n')} above {alias}");
	}

	[Fact]
	public void RunStep_GitInAStep_RunsNoHooks()
	{
		using var folder = new TempFolder();
		var repo = folder.Folder("repo");
		Assert.Equal(0, Processes.Run("git", ["init", "-q"], GitEnvironment.Isolated(folder.Folder("home")), workingDirectory: repo).ExitCode);
		var hook = System.IO.Path.Combine(repo, ".git", "hooks", "pre-commit");
		File.WriteAllText(hook, "#!/bin/sh\necho HOOK RAN >&2\nexit 1\n");
		File.SetUnixFileMode(hook, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

		var result = Steps.RunStep(Step("git commit -q --allow-empty -m test\n"), NoEnv, workingDirectory: repo);

		Assert.True(result.ExitCode == 0, result.Stderr);
		Assert.DoesNotContain("HOOK RAN", result.Stderr, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("GIT_CONFIG_COUNT")]
	[InlineData("GIT_CONFIG_KEY_0")]
	[InlineData("GIT_CONFIG_VALUE_0")]
	[InlineData("GIT_CONFIG_PARAMETERS")]
	[InlineData("NO_PROXY")]
	[InlineData("no_proxy")]
	[InlineData("GIT_DIR")]
	[InlineData("GIT_WORK_TREE")]
	[InlineData("GIT_EXEC_PATH")]
	[InlineData("GIT_ALLOW_PROTOCOL")]
	[InlineData("GIT_CONFIG_GLOBAL")]
	[InlineData("GIT_CONFIG_SYSTEM")]
	[InlineData("GIT_CONFIG_NOSYSTEM")]
	[InlineData("GIT_CEILING_DIRECTORIES")]
	[InlineData("GIT_COMMON_DIR")]
	[InlineData("GIT_OBJECT_DIRECTORY")]
	[InlineData("GIT_INDEX_FILE")]
	public void RunStep_ATestEnvThatWouldUndoTheIsolation_IsRejected(string name) =>
		Assert.Throws<ArgumentException>(() => Steps.RunStep(Step("true\n"), new Dictionary<string, string> { [name] = "1" }));

	[Fact]
	public void RunStep_TheNetwork_IsOffByDefault()
	{
		var run = "python3 -I -c \"import urllib.request; urllib.request.urlopen('https://api.github.com/zen', timeout=10)\"\n";

		var result = Steps.RunStep(Step(run), NoEnv);

		Assert.NotEqual(0, result.ExitCode);
		// Refused by the proxy's closed port. A machine that is merely offline would say the name couldn't be resolved instead.
		Assert.Contains("Connection refused", result.Stderr, StringComparison.Ordinal);
	}

	[Fact]
	public void RunStep_LonePythonHeredoc_RunsItsBodyWithPython3Isolated()
	{
		var run = "python3 -I - <<'PY'\nimport os, sys\nprint(sys.argv[0], sys.flags.isolated, os.environ['GREETING'])\nPY\n";

		var result = Steps.RunStep(Step(run), new Dictionary<string, string> { ["GREETING"] = "world" });

		Assert.True(result.ExitCode == 0, result.Stderr);
		Assert.Equal("- 1 world\n", result.Stdout);
	}

	[Fact]
	public void RunStep_LonePythonHeredoc_TakesNoStdinOfItsOwn()
	{
		var run = "python3 -I - <<'PY'\nprint('hi')\nPY\n";

		Assert.Throws<ArgumentException>(() => Steps.RunStep(Step(run), NoEnv, "input\n"));
	}

	[Fact]
	public void RunStep_ABlockWithAHeredocInside_RunsWithBash()
	{
		// Only a run that is the heredoc alone goes to python3; this one has a bash line first, which python would reject.
		var run = "echo first\npython3 -I - <<'PY'\nprint('second')\nPY\n";

		var result = Steps.RunStep(Step(run), NoEnv);

		Assert.True(result.ExitCode == 0, result.Stderr);
		Assert.Equal("first\nsecond\n", result.Stdout);
	}

	[Fact]
	public void RunStep_TwoHeredocsWithBashBetween_RunsWithBash()
	{
		// Starts and ends like a lone heredoc, but the first PY closes it: python given the rest would hit a SyntaxError.
		var run = "python3 -I - <<'PY'\nprint(1)\nPY\necho after\npython3 -I - <<'PY'\nprint(2)\nPY\n";

		var result = Steps.RunStep(Step(run), NoEnv);

		Assert.True(result.ExitCode == 0, result.Stderr);
		Assert.Equal("1\nafter\n2\n", result.Stdout);
	}

	[Fact]
	public void Heredoc_AHeredocInABashBlock_IsTheHeredocAloneAndRunsWithPython3()
	{
		var step = Step("echo before\npython3 -I - <<'PY'\nimport sys\nprint('in', sys.flags.isolated)\nPY\necho after\n");

		var heredoc = Steps.Heredoc(step);
		var result = Steps.RunStep(heredoc, NoEnv);

		Assert.Equal("python3 -I - <<'PY'\nimport sys\nprint('in', sys.flags.isolated)\nPY\n", heredoc.Run);
		Assert.Equal((step.Workflow, step.Id, step.Name), (heredoc.Workflow, heredoc.Id, heredoc.Name));
		Assert.True(result.ExitCode == 0, result.Stderr);
		Assert.Equal("in 1\n", result.Stdout);
	}

	[Theory]
	[InlineData("echo no heredoc\n")]
	[InlineData("python3 -I - <<'PY'\nprint(1)\nPY\npython3 -I - <<'PY'\nprint(2)\nPY\n")]
	[InlineData("python3 -I - <<'PY'\nprint(1)\n")]
	public void Heredoc_NoneTwoOrAnUnclosedOne_IsRejected(string run) =>
		Assert.Throws<ArgumentException>(() => Steps.Heredoc(Step(run)));

	[Fact]
	public void Python_ABody_RunsAsALoneHeredoc()
	{
		var step = Steps.Python("print('hi')\n");

		var result = Steps.RunStep(step, NoEnv);

		Assert.Equal("python3 -I - <<'PY'\nprint('hi')\nPY\n", step.Run);
		Assert.Equal("hi\n", result.Stdout);
	}

	[Fact]
	public void Python_ABodyWithItsOwnTerminatorLine_IsRejected() =>
		Assert.Throws<ArgumentException>(() => Steps.Python("print(1)\nPY\nprint(2)\n"));

	// RunStep requires jq, failing the test and naming it, when the step or a fake on its PATH calls jq, so a missing jq never shows
	// as a wrong output or a bare "command not found".
	[Theory]
	[InlineData("jq -r .a file\n", true)]
	[InlineData("echo '{}' | jq .\n", true)]
	[InlineData("echo '{}' | jq\n", true)]
	[InlineData("echo '{}' | jq", true)]
	[InlineData("x=\"$(jq)\"\n", true)]
	[InlineData("if true; then jq; fi\n", true)]
	[InlineData("gh api repos/o/r --jq .head.sha\n", false)]
	[InlineData("gh api repos/o/r -q .head.sha\n", false)]
	[InlineData("  # jq reads the file\n", false)]
	[InlineData("jqx --version\n", false)]
	[InlineData("cat jq.json\n", false)]
	public void CallsJq_ARunText_IsReadAsCallingJqOrNot(string run, bool calls)
	{
		Assert.Equal(calls, Steps.CallsJq(run, "", "/nonexistent/fakes"));
	}

	[Fact]
	public void CallsJq_AFakeOnPathThatCallsJq_CountsAsACall()
	{
		using var tmp = new TempFolder();
		var fake = tmp.Folder("Fakes/Gh");
		File.WriteAllText(System.IO.Path.Combine(fake, "gh"), "#!/usr/bin/env bash\njq -r .a\n");

		Assert.True(Steps.CallsJq("true\n", fake, System.IO.Path.Combine(tmp.Path, "Fakes")));
	}

	[Fact]
	public void CallsJq_AFolderWhoseNameOnlyStartsLikeTheFakes_IsNotRead()
	{
		using var tmp = new TempFolder();
		var other = tmp.Folder("FakesOld");
		File.WriteAllText(System.IO.Path.Combine(other, "gh"), "#!/usr/bin/env bash\njq -r .a\n");

		Assert.False(Steps.CallsJq("true\n", other, System.IO.Path.Combine(tmp.Path, "Fakes")));
	}

	/// <summary>A PATH of one temp folder holding bash and nothing else, so no jq.</summary>
	static string BashOnly(TempFolder tmp)
	{
		var folder = tmp.Folder("bin");
		File.CreateSymbolicLink(System.IO.Path.Combine(folder, "bash"), RequiredTools.Require("bash"));
		return folder;
	}

	[Fact]
	public void RunStep_AStepThatCallsJqWithNoJqOnPath_FailsNamingJq()
	{
		using var tmp = new TempFolder();

		var failure = Record.Exception(() => Steps.RunStep(Step("echo '{}' | jq .\n"), new Dictionary<string, string> { ["PATH"] = BashOnly(tmp) }));

		Assert.NotNull(failure);
		Assert.Contains("jq is required and isn't on PATH", failure.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void RunStep_AFakeOnPathThatCallsJqWithNoJqOnPath_FailsNamingJq()
	{
		using var tmp = new TempFolder();
		var path = Fakes.Folder("RoutedGh") + System.IO.Path.PathSeparator + BashOnly(tmp);

		var failure = Record.Exception(() => Steps.RunStep(Step("true\n"), new Dictionary<string, string> { ["PATH"] = path }));

		Assert.NotNull(failure);
		Assert.Contains("jq is required and isn't on PATH", failure.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void RunStep_AStepThatCallsNoJqWithNoJqOnPath_Runs()
	{
		using var tmp = new TempFolder();

		var result = Steps.RunStep(Step("echo ok\n"), new Dictionary<string, string> { ["PATH"] = BashOnly(tmp) });

		Assert.Equal(0, result.ExitCode);
		Assert.Equal("ok\n", result.Stdout);
	}
}
