using System.Diagnostics;

namespace Workflows.Tests.Support;

// RunStep runs a step as the workflow does: a whole block with bash -e -o pipefail -c, a lone Python heredoc with python3 -I -,
// in an environment of PATH and the test's env only, killed with every child at its deadline.
public class StepsTests
{
	static WorkflowStep Step(string run) => new("test.yml", "test", "Test step", run, new Dictionary<string, string>());

	static readonly Dictionary<string, string> NoEnv = [];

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

		var result = Steps.RunStep(Step("echo \"${WORKFLOWS_TESTS_NOT_INHERITED:-unset} ${HOME:-no-home}\"\n"), NoEnv);

		Assert.Equal("unset no-home\n", result.Stdout);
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
	public void RunStep_PastItsDeadline_FailsAndKillsTheStepAndItsChildren()
	{
		var folder = Directory.CreateTempSubdirectory("workflows-tests-");
		try
		{
			var pidFile = System.IO.Path.Combine(folder.FullName, "child.pid");
			var env = new Dictionary<string, string> { ["PID_FILE"] = pidFile };
			var watch = Stopwatch.StartNew();

			var failure = Record.Exception(() => Steps.RunStep(Step("sleep 300 &\necho $! > \"$PID_FILE\"\nwait\n"), env, deadline: TimeSpan.FromSeconds(2)));

			Assert.NotNull(failure);
			Assert.Contains("deadline", failure.Message, StringComparison.Ordinal);
			Assert.True(watch.Elapsed < TimeSpan.FromSeconds(60), $"it took {watch.Elapsed} to stop");
			var child = int.Parse(File.ReadAllText(pidFile).Trim(), System.Globalization.CultureInfo.InvariantCulture);
			Assert.False(IsRunning(child), $"the step's child {child} is still running");
		}
		finally
		{
			folder.Delete(recursive: true);
		}
	}

	static bool IsRunning(int pid)
	{
		try
		{
			using var process = Process.GetProcessById(pid);
			return !process.WaitForExit(TimeSpan.FromSeconds(5));
		}
		catch (ArgumentException)
		{
			return false;
		}
	}
}
